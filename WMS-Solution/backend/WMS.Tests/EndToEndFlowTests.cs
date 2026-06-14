using FluentAssertions;
using WMS.Application.DTOs;
using WMS.Application.Services;
using WMS.Domain.Entities;
using WMS.Domain.Enums;
using WMS.Infrastructure.Persistence;
using Xunit;

namespace WMS.Tests;

/// <summary>
/// Simulates the mandated final system test end-to-end: create item -> receive -> issue,
/// no-negative-stock enforcement, transfer, asset assignment, and the approval workflow.
/// </summary>
public class EndToEndFlowTests
{
    private readonly WmsDbContext _db;
    private readonly FakeCurrentUser _user = new();
    private readonly ItemService _items;
    private readonly InventoryService _inventory;
    private readonly AssetService _assets;
    private readonly ApprovalService _approvals;

    private Guid _warehouseA;
    private Guid _warehouseB;
    private Guid _employeeId;

    public EndToEndFlowTests()
    {
        _db = TestDb.Create();
        _user.CompanyId = Guid.NewGuid();
        _user.UserId = Guid.NewGuid();
        Seed();

        _items = new ItemService(_db, _user, new FakeBarcode(), new FakeAudit());
        _inventory = new InventoryService(_db, _user, new FakeAudit());
        _assets = new AssetService(_db, _user, new FakeBarcode(), new FakeAudit());
        _approvals = new ApprovalService(_db, _user, _inventory, _assets, new FakeAudit());
    }

    private void Seed()
    {
        var cid = _user.CompanyId!.Value;
        _db.Companies.Add(new Company { Id = cid, Name = "Test", Code = "T" });
        var whA = new Warehouse { CompanyId = cid, Name = "A", Code = "A" };
        var whB = new Warehouse { CompanyId = cid, Name = "B", Code = "B" };
        var emp = new Employee { CompanyId = cid, EmployeeCode = "E1", FirstName = "Jane", LastName = "Doe" };
        _db.Warehouses.AddRange(whA, whB);
        _db.Employees.Add(emp);
        _db.SaveChanges();
        _warehouseA = whA.Id; _warehouseB = whB.Id; _employeeId = emp.Id;
    }

    [Fact]
    public async Task Consumable_Receive_Issue_And_NoNegativeStock()
    {
        var item = (await _items.CreateAsync(new CreateItemRequest("SKU1", "Pen", null, ItemType.Consumable, "EA", 10, 5))).Data!;

        (await _inventory.ReceiveAsync(new ReceiveStockRequest(item.Id, _warehouseA, 100, null, null))).Succeeded.Should().BeTrue();
        var issue = await _inventory.IssueAsync(new IssueStockRequest(item.Id, _warehouseA, 40, null, null));
        issue.Succeeded.Should().BeTrue();
        issue.Data!.ResultingBalance.Should().Be(60);

        // Over-issue must be rejected (no negative stock).
        var over = await _inventory.IssueAsync(new IssueStockRequest(item.Id, _warehouseA, 1000, null, null));
        over.Succeeded.Should().BeFalse();
        over.Error.Should().Contain("Negative stock");
    }

    [Fact]
    public async Task Transfer_Moves_Stock_Between_Warehouses()
    {
        var item = (await _items.CreateAsync(new CreateItemRequest("SKU2", "Box", null, ItemType.Consumable, "EA", 1, 1))).Data!;
        await _inventory.ReceiveAsync(new ReceiveStockRequest(item.Id, _warehouseA, 50, null, null));

        (await _inventory.TransferAsync(new TransferStockRequest(item.Id, _warehouseA, _warehouseB, 20, null))).Succeeded.Should().BeTrue();

        var levels = await _inventory.GetStockLevelsAsync(null);
        levels.Single(l => l.WarehouseId == _warehouseA).Quantity.Should().Be(30);
        levels.Single(l => l.WarehouseId == _warehouseB).Quantity.Should().Be(20);
    }

    [Fact]
    public async Task Asset_Create_Assign_And_Return()
    {
        var assetItem = (await _items.CreateAsync(new CreateItemRequest("AST1", "Laptop", null, ItemType.Asset, "EA", 1, 1))).Data!;
        var asset = (await _assets.CreateAsync(new CreateAssetRequest(assetItem.Id, "SN-001", _warehouseA, null))).Data!;
        asset.State.Should().Be(AssetLifecycleState.InStock);

        var assigned = await _assets.AssignAsync(new AssignAssetRequest(asset.Id, _employeeId));
        assigned.Succeeded.Should().BeTrue();
        assigned.Data!.State.Should().Be(AssetLifecycleState.Assigned);

        var returned = await _assets.ReturnAsync(new ReturnAssetRequest(asset.Id, _warehouseA));
        returned.Data!.State.Should().Be(AssetLifecycleState.Returned);
    }

    [Fact]
    public async Task Cannot_Create_Asset_For_Consumable()
    {
        var consumable = (await _items.CreateAsync(new CreateItemRequest("SKU3", "Glue", null, ItemType.Consumable, "EA", 1, 1))).Data!;
        var result = await _assets.CreateAsync(new CreateAssetRequest(consumable.Id, "SN-X", _warehouseA, null));
        result.Succeeded.Should().BeFalse();
    }

    [Fact]
    public async Task Approval_Workflow_Issues_Stock_On_Approve()
    {
        var item = (await _items.CreateAsync(new CreateItemRequest("SKU4", "Cable", null, ItemType.Consumable, "EA", 1, 1))).Data!;
        await _inventory.ReceiveAsync(new ReceiveStockRequest(item.Id, _warehouseA, 30, null, null));

        var req = (await _approvals.CreateIssueRequestAsync(new CreateIssueApprovalRequest(item.Id, _warehouseA, 10, "need it"))).Data!;
        req.Status.Should().Be(ApprovalStatus.Pending);

        var approved = await _approvals.ApproveAsync(req.Id, new ApprovalDecisionRequest("ok"));
        approved.Succeeded.Should().BeTrue();
        approved.Data!.Status.Should().Be(ApprovalStatus.Executed);

        var levels = await _inventory.GetStockLevelsAsync(_warehouseA);
        levels.Single(l => l.ItemId == item.Id).Quantity.Should().Be(20);
    }

    [Fact]
    public async Task Approval_Reject_Does_Not_Move_Stock()
    {
        var item = (await _items.CreateAsync(new CreateItemRequest("SKU5", "Tape", null, ItemType.Consumable, "EA", 1, 1))).Data!;
        await _inventory.ReceiveAsync(new ReceiveStockRequest(item.Id, _warehouseA, 5, null, null));

        var req = (await _approvals.CreateIssueRequestAsync(new CreateIssueApprovalRequest(item.Id, _warehouseA, 3, null))).Data!;
        var rejected = await _approvals.RejectAsync(req.Id, new ApprovalDecisionRequest("no"));
        rejected.Data!.Status.Should().Be(ApprovalStatus.Rejected);

        var levels = await _inventory.GetStockLevelsAsync(_warehouseA);
        levels.Single(l => l.ItemId == item.Id).Quantity.Should().Be(5);
    }
}

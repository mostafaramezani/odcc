using Microsoft.EntityFrameworkCore;
using WMS.Application.Common;
using WMS.Application.DTOs;
using WMS.Application.Interfaces;
using WMS.Domain.Entities;
using WMS.Domain.Enums;

namespace WMS.Application.Services;

/// <summary>
/// Approval workflow engine: Request -> Approver decision -> Execution.
/// On approval the underlying action (stock issue / asset assignment) is executed atomically.
/// </summary>
public class ApprovalService : IApprovalService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _user;
    private readonly IInventoryService _inventory;
    private readonly IAssetService _assets;
    private readonly IAuditService _audit;

    public ApprovalService(IApplicationDbContext db, ICurrentUserService user, IInventoryService inventory, IAssetService assets, IAuditService audit)
    {
        _db = db; _user = user; _inventory = inventory; _assets = assets; _audit = audit;
    }

    private Guid CompanyId => _user.CompanyId ?? throw new InvalidOperationException("No tenant context.");
    private Guid UserId => _user.UserId ?? throw new InvalidOperationException("No user context.");

    public async Task<Result<ApprovalRequestDto>> CreateIssueRequestAsync(CreateIssueApprovalRequest r, CancellationToken ct = default)
    {
        if (r.Quantity <= 0) return Result<ApprovalRequestDto>.Failure("Quantity must be positive.");
        var item = await _db.Items.FirstOrDefaultAsync(i => i.Id == r.ItemId && i.CompanyId == CompanyId, ct);
        if (item is null) return Result<ApprovalRequestDto>.Failure("Item not found.");
        var wh = await _db.Warehouses.FirstOrDefaultAsync(w => w.Id == r.WarehouseId && w.CompanyId == CompanyId, ct);
        if (wh is null) return Result<ApprovalRequestDto>.Failure("Warehouse not found.");

        var req = NewRequest(ApprovalRequestType.InventoryIssue, r.Justification);
        req.ItemId = r.ItemId;
        req.WarehouseId = r.WarehouseId;
        req.Quantity = r.Quantity;
        _db.ApprovalRequests.Add(req);
        await _db.SaveChangesAsync(ct);
        await _audit.WriteAsync(nameof(ApprovalRequest), req.Id.ToString(), AuditActionType.Create, null, req.RequestNumber, ct);
        return Result<ApprovalRequestDto>.Success(req.ToDto());
    }

    public async Task<Result<ApprovalRequestDto>> CreateAssetAssignmentRequestAsync(CreateAssetAssignmentApprovalRequest r, CancellationToken ct = default)
    {
        var asset = await _db.AssetInstances.FirstOrDefaultAsync(a => a.Id == r.AssetInstanceId && a.CompanyId == CompanyId, ct);
        if (asset is null) return Result<ApprovalRequestDto>.Failure("Asset not found.");
        var emp = await _db.Employees.FirstOrDefaultAsync(e => e.Id == r.TargetEmployeeId && e.CompanyId == CompanyId, ct);
        if (emp is null) return Result<ApprovalRequestDto>.Failure("Employee not found.");

        var req = NewRequest(ApprovalRequestType.AssetAssignment, r.Justification);
        req.AssetInstanceId = r.AssetInstanceId;
        req.TargetEmployeeId = r.TargetEmployeeId;
        _db.ApprovalRequests.Add(req);
        await _db.SaveChangesAsync(ct);
        await _audit.WriteAsync(nameof(ApprovalRequest), req.Id.ToString(), AuditActionType.Create, null, req.RequestNumber, ct);
        return Result<ApprovalRequestDto>.Success(req.ToDto());
    }

    public async Task<Result<ApprovalRequestDto>> ApproveAsync(Guid id, ApprovalDecisionRequest r, CancellationToken ct = default)
    {
        var req = await Load(id, ct);
        if (req is null) return Result<ApprovalRequestDto>.Failure("Request not found.");
        if (req.Status != ApprovalStatus.Pending) return Result<ApprovalRequestDto>.Failure($"Request is not pending (status {req.Status}).");

        req.ApproverUserId = UserId;
        req.Status = ApprovalStatus.Approved;
        req.DecidedAtUtc = DateTime.UtcNow;
        _db.ApprovalActions.Add(new ApprovalAction
        {
            CompanyId = CompanyId, ApprovalRequestId = req.Id, ActorUserId = UserId,
            ActionType = ApprovalActionType.Approve, Comment = r.Comment
        });
        await _db.SaveChangesAsync(ct);

        // Execution stage.
        var exec = await ExecuteAsync(req, ct);
        if (!exec.Succeeded)
        {
            // Keep approval but surface execution failure; status stays Approved (not Executed).
            return Result<ApprovalRequestDto>.Failure($"Approved but execution failed: {exec.Error}");
        }

        req.Status = ApprovalStatus.Executed;
        req.ExecutedAtUtc = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
        await _audit.WriteAsync(nameof(ApprovalRequest), req.Id.ToString(), AuditActionType.Update, "Pending", "Executed", ct);
        return Result<ApprovalRequestDto>.Success((await Load(id, ct))!.ToDto());
    }

    public async Task<Result<ApprovalRequestDto>> RejectAsync(Guid id, ApprovalDecisionRequest r, CancellationToken ct = default)
    {
        var req = await Load(id, ct);
        if (req is null) return Result<ApprovalRequestDto>.Failure("Request not found.");
        if (req.Status != ApprovalStatus.Pending) return Result<ApprovalRequestDto>.Failure($"Request is not pending (status {req.Status}).");
        req.ApproverUserId = UserId;
        req.Status = ApprovalStatus.Rejected;
        req.DecidedAtUtc = DateTime.UtcNow;
        _db.ApprovalActions.Add(new ApprovalAction
        {
            CompanyId = CompanyId, ApprovalRequestId = req.Id, ActorUserId = UserId,
            ActionType = ApprovalActionType.Reject, Comment = r.Comment
        });
        await _db.SaveChangesAsync(ct);
        await _audit.WriteAsync(nameof(ApprovalRequest), req.Id.ToString(), AuditActionType.Update, "Pending", "Rejected", ct);
        return Result<ApprovalRequestDto>.Success((await Load(id, ct))!.ToDto());
    }

    public async Task<Result<ApprovalRequestDto>> GetAsync(Guid id, CancellationToken ct = default)
    {
        var req = await Load(id, ct);
        return req is null ? Result<ApprovalRequestDto>.Failure("Request not found.") : Result<ApprovalRequestDto>.Success(req.ToDto());
    }

    public async Task<PagedResult<ApprovalRequestDto>> ListAsync(ApprovalStatus? status, int page, int pageSize, CancellationToken ct = default)
    {
        page = Math.Max(1, page); pageSize = Math.Clamp(pageSize, 1, 200);
        var q = _db.ApprovalRequests.AsNoTracking().Include(a => a.Actions).Where(a => a.CompanyId == CompanyId);
        if (status.HasValue) q = q.Where(a => a.Status == status.Value);
        var total = await q.CountAsync(ct);
        var rows = await q.OrderByDescending(a => a.CreatedAtUtc).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        return new PagedResult<ApprovalRequestDto>
        {
            Items = rows.Select(a => a.ToDto()).ToList(),
            TotalCount = total, Page = page, PageSize = pageSize
        };
    }

    private async Task<Result> ExecuteAsync(ApprovalRequest req, CancellationToken ct)
    {
        switch (req.Type)
        {
            case ApprovalRequestType.InventoryIssue:
                var issue = await _inventory.IssueAsync(
                    new IssueStockRequest(req.ItemId!.Value, req.WarehouseId!.Value, req.Quantity!.Value, req.RequestNumber, "Approval execution"), ct);
                return issue.Succeeded ? Result.Success() : Result.Failure(issue.Error!);
            case ApprovalRequestType.AssetAssignment:
                var assign = await _assets.AssignAsync(new AssignAssetRequest(req.AssetInstanceId!.Value, req.TargetEmployeeId!.Value), ct);
                return assign.Succeeded ? Result.Success() : Result.Failure(assign.Error!);
            default:
                return Result.Failure("Unknown request type.");
        }
    }

    private Task<ApprovalRequest?> Load(Guid id, CancellationToken ct) =>
        _db.ApprovalRequests.Include(a => a.Actions).FirstOrDefaultAsync(a => a.Id == id && a.CompanyId == CompanyId, ct);

    private ApprovalRequest NewRequest(ApprovalRequestType type, string? justification) => new()
    {
        CompanyId = CompanyId,
        RequestNumber = $"REQ-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}",
        Type = type,
        Status = ApprovalStatus.Pending,
        RequestedByUserId = UserId,
        Justification = justification
    };
}

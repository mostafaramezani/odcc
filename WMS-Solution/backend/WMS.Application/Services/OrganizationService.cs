using Microsoft.EntityFrameworkCore;
using WMS.Application.Common;
using WMS.Application.DTOs;
using WMS.Application.Interfaces;
using WMS.Domain.Entities;
using WMS.Domain.Enums;

namespace WMS.Application.Services;

public class OrganizationService : IOrganizationService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _user;
    private readonly IAuditService _audit;

    public OrganizationService(IApplicationDbContext db, ICurrentUserService user, IAuditService audit)
    {
        _db = db; _user = user; _audit = audit;
    }

    private Guid CompanyId => _user.CompanyId ?? throw new InvalidOperationException("No tenant context.");

    public async Task<Result<BuildingDto>> CreateBuildingAsync(CreateBuildingRequest r, CancellationToken ct = default)
    {
        var e = new Building { CompanyId = CompanyId, Name = r.Name.Trim(), Code = r.Code.Trim(), Address = r.Address };
        _db.Buildings.Add(e);
        await _db.SaveChangesAsync(ct);
        await _audit.WriteAsync(nameof(Building), e.Id.ToString(), AuditActionType.Create, null, e.Name, ct);
        return Result<BuildingDto>.Success(e.ToDto());
    }

    public async Task<IReadOnlyList<BuildingDto>> ListBuildingsAsync(CancellationToken ct = default) =>
        (await _db.Buildings.AsNoTracking().Where(b => b.CompanyId == CompanyId).OrderBy(b => b.Name).ToListAsync(ct))
            .Select(b => b.ToDto()).ToList();

    public async Task<Result<DepartmentDto>> CreateDepartmentAsync(CreateDepartmentRequest r, CancellationToken ct = default)
    {
        var e = new Department { CompanyId = CompanyId, Name = r.Name.Trim(), Code = r.Code.Trim(), BuildingId = r.BuildingId };
        _db.Departments.Add(e);
        await _db.SaveChangesAsync(ct);
        await _audit.WriteAsync(nameof(Department), e.Id.ToString(), AuditActionType.Create, null, e.Name, ct);
        return Result<DepartmentDto>.Success(e.ToDto());
    }

    public async Task<IReadOnlyList<DepartmentDto>> ListDepartmentsAsync(CancellationToken ct = default) =>
        (await _db.Departments.AsNoTracking().Where(d => d.CompanyId == CompanyId).OrderBy(d => d.Name).ToListAsync(ct))
            .Select(d => d.ToDto()).ToList();

    public async Task<Result<SectionDto>> CreateSectionAsync(CreateSectionRequest r, CancellationToken ct = default)
    {
        var dept = await _db.Departments.AnyAsync(d => d.Id == r.DepartmentId && d.CompanyId == CompanyId, ct);
        if (!dept) return Result<SectionDto>.Failure("Department not found.");
        var e = new Section { CompanyId = CompanyId, Name = r.Name.Trim(), Code = r.Code.Trim(), DepartmentId = r.DepartmentId };
        _db.Sections.Add(e);
        await _db.SaveChangesAsync(ct);
        await _audit.WriteAsync(nameof(Section), e.Id.ToString(), AuditActionType.Create, null, e.Name, ct);
        return Result<SectionDto>.Success(e.ToDto());
    }

    public async Task<IReadOnlyList<SectionDto>> ListSectionsAsync(CancellationToken ct = default) =>
        (await _db.Sections.AsNoTracking().Where(s => s.CompanyId == CompanyId).OrderBy(s => s.Name).ToListAsync(ct))
            .Select(s => s.ToDto()).ToList();

    public async Task<Result<WarehouseDto>> CreateWarehouseAsync(CreateWarehouseRequest r, CancellationToken ct = default)
    {
        var e = new Warehouse { CompanyId = CompanyId, Name = r.Name.Trim(), Code = r.Code.Trim(), BuildingId = r.BuildingId };
        _db.Warehouses.Add(e);
        await _db.SaveChangesAsync(ct);
        await _audit.WriteAsync(nameof(Warehouse), e.Id.ToString(), AuditActionType.Create, null, e.Name, ct);
        return Result<WarehouseDto>.Success(e.ToDto());
    }

    public async Task<IReadOnlyList<WarehouseDto>> ListWarehousesAsync(CancellationToken ct = default) =>
        (await _db.Warehouses.AsNoTracking().Where(w => w.CompanyId == CompanyId).OrderBy(w => w.Name).ToListAsync(ct))
            .Select(w => w.ToDto()).ToList();

    public async Task<Result<EmployeeDto>> CreateEmployeeAsync(CreateEmployeeRequest r, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(r.EmployeeCode)) return Result<EmployeeDto>.Failure("Employee code is required.");
        var dup = await _db.Employees.AnyAsync(e => e.CompanyId == CompanyId && e.EmployeeCode == r.EmployeeCode, ct);
        if (dup) return Result<EmployeeDto>.Failure($"Employee code '{r.EmployeeCode}' already exists.");
        var e = new Employee
        {
            CompanyId = CompanyId,
            EmployeeCode = r.EmployeeCode.Trim(),
            FirstName = r.FirstName.Trim(),
            LastName = r.LastName.Trim(),
            MobileNumber = r.MobileNumber,
            Email = r.Email,
            DepartmentId = r.DepartmentId,
            SectionId = r.SectionId
        };
        _db.Employees.Add(e);
        await _db.SaveChangesAsync(ct);
        await _audit.WriteAsync(nameof(Employee), e.Id.ToString(), AuditActionType.Create, null, e.FullName, ct);
        return Result<EmployeeDto>.Success(e.ToDto());
    }

    public async Task<IReadOnlyList<EmployeeDto>> ListEmployeesAsync(CancellationToken ct = default) =>
        (await _db.Employees.AsNoTracking().Where(e => e.CompanyId == CompanyId).OrderBy(e => e.FirstName).ToListAsync(ct))
            .Select(e => e.ToDto()).ToList();

    public async Task<DashboardSummaryDto> GetDashboardAsync(CancellationToken ct = default)
    {
        var cid = CompanyId;
        var itemCount = await _db.Items.CountAsync(i => i.CompanyId == cid, ct);
        var assetCount = await _db.AssetInstances.CountAsync(a => a.CompanyId == cid, ct);
        var assignedAssets = await _db.AssetInstances.CountAsync(a => a.CompanyId == cid && a.State == AssetLifecycleState.Assigned, ct);
        var warehouseCount = await _db.Warehouses.CountAsync(w => w.CompanyId == cid, ct);
        var employeeCount = await _db.Employees.CountAsync(e => e.CompanyId == cid, ct);
        var pending = await _db.ApprovalRequests.CountAsync(a => a.CompanyId == cid && a.Status == ApprovalStatus.Pending, ct);

        var totals = await _db.StockLevels.AsNoTracking().Where(s => s.CompanyId == cid)
            .GroupBy(s => s.ItemId).Select(g => new { g.Key, Total = g.Sum(x => x.Quantity) }).ToListAsync(ct);
        var map = totals.ToDictionary(x => x.Key, x => x.Total);
        var items = await _db.Items.AsNoTracking().Where(i => i.CompanyId == cid && i.IsActive).ToListAsync(ct);
        var lowStock = items.Count(i => (map.TryGetValue(i.Id, out var t) ? t : 0m) <= i.ReorderPoint);

        return new DashboardSummaryDto(itemCount, assetCount, assignedAssets, warehouseCount, employeeCount, pending, lowStock);
    }
}

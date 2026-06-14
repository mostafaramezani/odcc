using Microsoft.EntityFrameworkCore;
using WMS.Application.Common;
using WMS.Application.DTOs;
using WMS.Application.Interfaces;
using WMS.Domain.Entities;
using WMS.Domain.Enums;

namespace WMS.Application.Services;

/// <summary>Manages serialized asset instances and their lifecycle state machine.</summary>
public class AssetService : IAssetService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _user;
    private readonly IBarcodeService _barcode;
    private readonly IAuditService _audit;

    public AssetService(IApplicationDbContext db, ICurrentUserService user, IBarcodeService barcode, IAuditService audit)
    {
        _db = db; _user = user; _barcode = barcode; _audit = audit;
    }

    private Guid CompanyId => _user.CompanyId ?? throw new InvalidOperationException("No tenant context.");

    public async Task<Result<AssetInstanceDto>> CreateAsync(CreateAssetRequest r, CancellationToken ct = default)
    {
        var item = await _db.Items.FirstOrDefaultAsync(i => i.Id == r.ItemId && i.CompanyId == CompanyId, ct);
        if (item is null) return Result<AssetInstanceDto>.Failure("Item not found.");
        if (item.ItemType != ItemType.Asset) return Result<AssetInstanceDto>.Failure("Asset instances can only be created for Asset-type items.");
        if (string.IsNullOrWhiteSpace(r.SerialNumber)) return Result<AssetInstanceDto>.Failure("Serial number is required.");

        var dup = await _db.AssetInstances.AnyAsync(a => a.CompanyId == CompanyId && a.SerialNumber == r.SerialNumber, ct);
        if (dup) return Result<AssetInstanceDto>.Failure($"Serial number '{r.SerialNumber}' already exists.");

        var asset = new AssetInstance
        {
            CompanyId = CompanyId,
            ItemId = r.ItemId,
            SerialNumber = r.SerialNumber.Trim(),
            AssetTag = string.IsNullOrWhiteSpace(r.AssetTag) ? _barcode.GenerateBarcodeValue("AST") : r.AssetTag!.Trim(),
            State = AssetLifecycleState.InStock,
            WarehouseId = r.WarehouseId,
        };
        asset.Barcode = _barcode.GenerateBarcodeValue("ASB");
        asset.QrCodePayload = $"WMS:ASSET:{asset.Id}:{asset.SerialNumber}";

        _db.AssetInstances.Add(asset);
        await _db.SaveChangesAsync(ct);
        await _audit.WriteAsync(nameof(AssetInstance), asset.Id.ToString(), AuditActionType.Create, null, asset.SerialNumber, ct);
        return Result<AssetInstanceDto>.Success((await LoadAsync(asset.Id, ct))!.ToDto());
    }

    public async Task<Result<AssetInstanceDto>> AssignAsync(AssignAssetRequest r, CancellationToken ct = default)
    {
        var asset = await LoadAsync(r.AssetInstanceId, ct);
        if (asset is null) return Result<AssetInstanceDto>.Failure("Asset not found.");
        if (asset.State is not (AssetLifecycleState.InStock or AssetLifecycleState.Returned))
            return Result<AssetInstanceDto>.Failure($"Asset cannot be assigned from state {asset.State}.");
        var employee = await _db.Employees.FirstOrDefaultAsync(e => e.Id == r.EmployeeId && e.CompanyId == CompanyId, ct);
        if (employee is null) return Result<AssetInstanceDto>.Failure("Employee not found.");

        var before = asset.State.ToString();
        asset.State = AssetLifecycleState.Assigned;
        asset.AssignedEmployeeId = employee.Id;
        asset.AssignedAtUtc = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
        await _audit.WriteAsync(nameof(AssetInstance), asset.Id.ToString(), AuditActionType.Update, before, $"Assigned to {employee.FullName}", ct);
        return Result<AssetInstanceDto>.Success((await LoadAsync(asset.Id, ct))!.ToDto());
    }

    public async Task<Result<AssetInstanceDto>> ReturnAsync(ReturnAssetRequest r, CancellationToken ct = default)
    {
        var asset = await LoadAsync(r.AssetInstanceId, ct);
        if (asset is null) return Result<AssetInstanceDto>.Failure("Asset not found.");
        if (asset.State != AssetLifecycleState.Assigned)
            return Result<AssetInstanceDto>.Failure("Only assigned assets can be returned.");
        var before = asset.State.ToString();
        asset.State = AssetLifecycleState.Returned;
        asset.AssignedEmployeeId = null;
        asset.AssignedAtUtc = null;
        if (r.WarehouseId.HasValue) asset.WarehouseId = r.WarehouseId;
        await _db.SaveChangesAsync(ct);
        await _audit.WriteAsync(nameof(AssetInstance), asset.Id.ToString(), AuditActionType.Update, before, "Returned", ct);
        return Result<AssetInstanceDto>.Success((await LoadAsync(asset.Id, ct))!.ToDto());
    }

    public async Task<Result<AssetInstanceDto>> ChangeStateAsync(ChangeAssetStateRequest r, CancellationToken ct = default)
    {
        var asset = await LoadAsync(r.AssetInstanceId, ct);
        if (asset is null) return Result<AssetInstanceDto>.Failure("Asset not found.");
        if (!IsValidTransition(asset.State, r.NewState))
            return Result<AssetInstanceDto>.Failure($"Invalid transition {asset.State} -> {r.NewState}.");
        var before = asset.State.ToString();
        asset.State = r.NewState;
        if (r.NewState is AssetLifecycleState.Lost or AssetLifecycleState.Disposed)
        {
            asset.AssignedEmployeeId = null;
            asset.AssignedAtUtc = null;
        }
        await _db.SaveChangesAsync(ct);
        await _audit.WriteAsync(nameof(AssetInstance), asset.Id.ToString(), AuditActionType.Update, before, r.NewState.ToString(), ct);
        return Result<AssetInstanceDto>.Success((await LoadAsync(asset.Id, ct))!.ToDto());
    }

    public async Task<Result<AssetInstanceDto>> GetAsync(Guid id, CancellationToken ct = default)
    {
        var asset = await LoadAsync(id, ct);
        return asset is null ? Result<AssetInstanceDto>.Failure("Asset not found.") : Result<AssetInstanceDto>.Success(asset.ToDto());
    }

    public async Task<PagedResult<AssetInstanceDto>> ListAsync(string? search, AssetLifecycleState? state, int page, int pageSize, CancellationToken ct = default)
    {
        page = Math.Max(1, page); pageSize = Math.Clamp(pageSize, 1, 200);
        var q = _db.AssetInstances.AsNoTracking().Include(a => a.Item).Include(a => a.Warehouse).Include(a => a.AssignedEmployee)
            .Where(a => a.CompanyId == CompanyId);
        if (state.HasValue) q = q.Where(a => a.State == state.Value);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim();
            q = q.Where(a => a.SerialNumber.Contains(s) || a.AssetTag.Contains(s));
        }
        var total = await q.CountAsync(ct);
        var rows = await q.OrderByDescending(a => a.CreatedAtUtc).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        return new PagedResult<AssetInstanceDto>
        {
            Items = rows.Select(a => a.ToDto()).ToList(),
            TotalCount = total, Page = page, PageSize = pageSize
        };
    }

    private Task<AssetInstance?> LoadAsync(Guid id, CancellationToken ct) =>
        _db.AssetInstances.Include(a => a.Item).Include(a => a.Warehouse).Include(a => a.AssignedEmployee)
            .FirstOrDefaultAsync(a => a.Id == id && a.CompanyId == CompanyId, ct);

    private static bool IsValidTransition(AssetLifecycleState from, AssetLifecycleState to) => (from, to) switch
    {
        (AssetLifecycleState.InStock, AssetLifecycleState.Assigned) => true,
        (AssetLifecycleState.InStock, AssetLifecycleState.Lost) => true,
        (AssetLifecycleState.InStock, AssetLifecycleState.Disposed) => true,
        (AssetLifecycleState.Assigned, AssetLifecycleState.Returned) => true,
        (AssetLifecycleState.Assigned, AssetLifecycleState.Lost) => true,
        (AssetLifecycleState.Returned, AssetLifecycleState.Assigned) => true,
        (AssetLifecycleState.Returned, AssetLifecycleState.Disposed) => true,
        (AssetLifecycleState.Returned, AssetLifecycleState.Lost) => true,
        _ => false
    };
}

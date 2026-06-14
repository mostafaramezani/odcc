using Microsoft.EntityFrameworkCore;
using WMS.Application.Common;
using WMS.Application.DTOs;
using WMS.Application.Interfaces;
using WMS.Domain.Entities;
using WMS.Domain.Enums;
using WMS.Domain.Exceptions;

namespace WMS.Application.Services;

/// <summary>
/// The inventory engine. Owns the stock ledger and enforces the no-negative-stock invariant.
/// All operations are tenant-scoped via <see cref="ICurrentUserService.CompanyId"/>.
/// </summary>
public class InventoryService : IInventoryService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _user;
    private readonly IAuditService _audit;

    public InventoryService(IApplicationDbContext db, ICurrentUserService user, IAuditService audit)
    {
        _db = db;
        _user = user;
        _audit = audit;
    }

    private Guid CompanyId => _user.CompanyId ?? throw new DomainException("No tenant context.");

    public async Task<Result<InventoryTransactionDto>> ReceiveAsync(ReceiveStockRequest r, CancellationToken ct = default)
    {
        if (r.Quantity <= 0) return Result<InventoryTransactionDto>.Failure("Quantity must be positive.");
        var (item, warehouse) = await ResolveItemWarehouseAsync(r.ItemId, r.WarehouseId, ct);

        var level = await GetOrCreateLevelAsync(r.ItemId, r.WarehouseId, ct);
        level.Quantity += r.Quantity;

        var txn = CreateTxn(r.ItemId, r.WarehouseId, InventoryTransactionType.Receive, r.Quantity, level.Quantity, r.Reference, r.Notes);
        _db.InventoryTransactions.Add(txn);
        await _db.SaveChangesAsync(ct);
        await _audit.WriteAsync(nameof(InventoryTransaction), txn.Id.ToString(), AuditActionType.Create, null, $"Receive {r.Quantity} of {item.Sku}", ct);
        return Result<InventoryTransactionDto>.Success(txn.ToDto(item.Name, warehouse.Name));
    }

    public async Task<Result<InventoryTransactionDto>> IssueAsync(IssueStockRequest r, CancellationToken ct = default)
    {
        if (r.Quantity <= 0) return Result<InventoryTransactionDto>.Failure("Quantity must be positive.");
        var (item, warehouse) = await ResolveItemWarehouseAsync(r.ItemId, r.WarehouseId, ct);

        var level = await GetOrCreateLevelAsync(r.ItemId, r.WarehouseId, ct);
        if (level.Quantity - r.Quantity < 0)
            return Result<InventoryTransactionDto>.Failure(
                $"Insufficient stock. Available {level.Quantity}, requested {r.Quantity}. Negative stock is not allowed.");

        level.Quantity -= r.Quantity;
        var txn = CreateTxn(r.ItemId, r.WarehouseId, InventoryTransactionType.Issue, r.Quantity, level.Quantity, r.Reference, r.Notes);
        _db.InventoryTransactions.Add(txn);
        await _db.SaveChangesAsync(ct);
        await _audit.WriteAsync(nameof(InventoryTransaction), txn.Id.ToString(), AuditActionType.Create, null, $"Issue {r.Quantity} of {item.Sku}", ct);
        return Result<InventoryTransactionDto>.Success(txn.ToDto(item.Name, warehouse.Name));
    }

    public async Task<Result> TransferAsync(TransferStockRequest r, CancellationToken ct = default)
    {
        if (r.Quantity <= 0) return Result.Failure("Quantity must be positive.");
        if (r.FromWarehouseId == r.ToWarehouseId) return Result.Failure("Source and destination warehouses must differ.");
        var (item, fromWh) = await ResolveItemWarehouseAsync(r.ItemId, r.FromWarehouseId, ct);
        var toWh = await _db.Warehouses.FirstOrDefaultAsync(w => w.Id == r.ToWarehouseId && w.CompanyId == CompanyId, ct);
        if (toWh is null) return Result.Failure("Destination warehouse not found.");

        var fromLevel = await GetOrCreateLevelAsync(r.ItemId, r.FromWarehouseId, ct);
        if (fromLevel.Quantity - r.Quantity < 0)
            return Result.Failure($"Insufficient stock in source. Available {fromLevel.Quantity}.");

        var toLevel = await GetOrCreateLevelAsync(r.ItemId, r.ToWarehouseId, ct);
        fromLevel.Quantity -= r.Quantity;
        toLevel.Quantity += r.Quantity;

        var outTxn = CreateTxn(r.ItemId, r.FromWarehouseId, InventoryTransactionType.TransferOut, r.Quantity, fromLevel.Quantity, null, r.Notes);
        outTxn.RelatedWarehouseId = r.ToWarehouseId;
        var inTxn = CreateTxn(r.ItemId, r.ToWarehouseId, InventoryTransactionType.TransferIn, r.Quantity, toLevel.Quantity, null, r.Notes);
        inTxn.RelatedWarehouseId = r.FromWarehouseId;
        _db.InventoryTransactions.AddRange(outTxn, inTxn);
        await _db.SaveChangesAsync(ct);
        await _audit.WriteAsync(nameof(InventoryTransaction), outTxn.Id.ToString(), AuditActionType.Custom, null,
            $"Transfer {r.Quantity} of {item.Sku} from {fromWh.Code} to {toWh.Code}", ct);
        return Result.Success();
    }

    public async Task<Result<InventoryTransactionDto>> AdjustAsync(AdjustStockRequest r, CancellationToken ct = default)
    {
        if (r.NewQuantity < 0) return Result<InventoryTransactionDto>.Failure("Adjusted quantity cannot be negative.");
        var (item, warehouse) = await ResolveItemWarehouseAsync(r.ItemId, r.WarehouseId, ct);
        var level = await GetOrCreateLevelAsync(r.ItemId, r.WarehouseId, ct);
        var delta = r.NewQuantity - level.Quantity;
        level.Quantity = r.NewQuantity;
        var txn = CreateTxn(r.ItemId, r.WarehouseId, InventoryTransactionType.Adjustment, delta, level.Quantity, "ADJUST", r.Reason);
        _db.InventoryTransactions.Add(txn);
        await _db.SaveChangesAsync(ct);
        await _audit.WriteAsync(nameof(InventoryTransaction), txn.Id.ToString(), AuditActionType.Custom, null,
            $"Adjust {item.Sku} to {r.NewQuantity}: {r.Reason}", ct);
        return Result<InventoryTransactionDto>.Success(txn.ToDto(item.Name, warehouse.Name));
    }

    public async Task<IReadOnlyList<StockLevelDto>> GetStockLevelsAsync(Guid? warehouseId, CancellationToken ct = default)
    {
        var q = _db.StockLevels.AsNoTracking().Include(s => s.Item).Include(s => s.Warehouse)
            .Where(s => s.CompanyId == CompanyId);
        if (warehouseId.HasValue) q = q.Where(s => s.WarehouseId == warehouseId.Value);
        return await q.Select(s => new StockLevelDto(s.ItemId, s.Item!.Name, s.WarehouseId, s.Warehouse!.Name, s.Quantity))
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<LowStockAlertDto>> GetLowStockAlertsAsync(CancellationToken ct = default)
    {
        var totals = await _db.StockLevels.AsNoTracking().Where(s => s.CompanyId == CompanyId)
            .GroupBy(s => s.ItemId)
            .Select(g => new { ItemId = g.Key, Total = g.Sum(x => x.Quantity) })
            .ToListAsync(ct);
        var totalMap = totals.ToDictionary(x => x.ItemId, x => x.Total);

        var items = await _db.Items.AsNoTracking().Where(i => i.CompanyId == CompanyId && i.IsActive).ToListAsync(ct);
        var alerts = new List<LowStockAlertDto>();
        foreach (var i in items)
        {
            var total = totalMap.TryGetValue(i.Id, out var t) ? t : 0m;
            if (total <= i.ReorderPoint || total <= i.MinimumStock)
                alerts.Add(new LowStockAlertDto(i.Id, i.Sku, i.Name, total, i.ReorderPoint, i.MinimumStock));
        }
        return alerts;
    }

    public async Task<PagedResult<InventoryTransactionDto>> GetTransactionsAsync(Guid? itemId, int page, int pageSize, CancellationToken ct = default)
    {
        page = Math.Max(1, page); pageSize = Math.Clamp(pageSize, 1, 200);
        var q = _db.InventoryTransactions.AsNoTracking().Include(t => t.Item).Include(t => t.Warehouse)
            .Where(t => t.CompanyId == CompanyId);
        if (itemId.HasValue) q = q.Where(t => t.ItemId == itemId.Value);
        var total = await q.CountAsync(ct);
        var rows = await q.OrderByDescending(t => t.CreatedAtUtc)
            .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        return new PagedResult<InventoryTransactionDto>
        {
            Items = rows.Select(t => t.ToDto(t.Item!.Name, t.Warehouse!.Name)).ToList(),
            TotalCount = total, Page = page, PageSize = pageSize
        };
    }

    // ---- helpers ----

    private async Task<(Item item, Warehouse warehouse)> ResolveItemWarehouseAsync(Guid itemId, Guid warehouseId, CancellationToken ct)
    {
        var item = await _db.Items.FirstOrDefaultAsync(i => i.Id == itemId && i.CompanyId == CompanyId, ct)
                   ?? throw new NotFoundException("Item not found.");
        var warehouse = await _db.Warehouses.FirstOrDefaultAsync(w => w.Id == warehouseId && w.CompanyId == CompanyId, ct)
                        ?? throw new NotFoundException("Warehouse not found.");
        return (item, warehouse);
    }

    private async Task<StockLevel> GetOrCreateLevelAsync(Guid itemId, Guid warehouseId, CancellationToken ct)
    {
        var level = await _db.StockLevels.FirstOrDefaultAsync(s => s.ItemId == itemId && s.WarehouseId == warehouseId && s.CompanyId == CompanyId, ct);
        if (level is null)
        {
            level = new StockLevel { CompanyId = CompanyId, ItemId = itemId, WarehouseId = warehouseId, Quantity = 0 };
            _db.StockLevels.Add(level);
        }
        return level;
    }

    private InventoryTransaction CreateTxn(Guid itemId, Guid warehouseId, InventoryTransactionType type, decimal qty, decimal balance, string? reference, string? notes) => new()
    {
        CompanyId = CompanyId,
        ItemId = itemId,
        WarehouseId = warehouseId,
        Type = type,
        Quantity = qty,
        ResultingBalance = balance,
        Reference = reference,
        Notes = notes
    };
}

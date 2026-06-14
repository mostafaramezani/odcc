using Microsoft.EntityFrameworkCore;
using WMS.Application.Common;
using WMS.Application.DTOs;
using WMS.Application.Interfaces;
using WMS.Domain.Entities;
using WMS.Domain.Enums;

namespace WMS.Application.Services;

public class ItemService : IItemService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _user;
    private readonly IBarcodeService _barcode;
    private readonly IAuditService _audit;

    public ItemService(IApplicationDbContext db, ICurrentUserService user, IBarcodeService barcode, IAuditService audit)
    {
        _db = db; _user = user; _barcode = barcode; _audit = audit;
    }

    private Guid CompanyId => _user.CompanyId ?? throw new InvalidOperationException("No tenant context.");

    public async Task<Result<ItemDto>> CreateAsync(CreateItemRequest r, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(r.Sku)) return Result<ItemDto>.Failure("SKU is required.");
        var exists = await _db.Items.AnyAsync(i => i.CompanyId == CompanyId && i.Sku == r.Sku, ct);
        if (exists) return Result<ItemDto>.Failure($"An item with SKU '{r.Sku}' already exists.");

        var item = new Item
        {
            CompanyId = CompanyId,
            Sku = r.Sku.Trim(),
            Name = r.Name.Trim(),
            Description = r.Description,
            ItemType = r.ItemType,
            Unit = string.IsNullOrWhiteSpace(r.Unit) ? "EA" : r.Unit,
            ReorderPoint = r.ReorderPoint,
            MinimumStock = r.MinimumStock,
        };
        item.Barcode = _barcode.GenerateBarcodeValue("ITM");
        item.QrCodePayload = $"WMS:ITEM:{item.Id}:{item.Sku}";

        _db.Items.Add(item);
        await _db.SaveChangesAsync(ct);
        await _audit.WriteAsync(nameof(Item), item.Id.ToString(), AuditActionType.Create, null, item.Sku, ct);
        return Result<ItemDto>.Success(item.ToDto(0));
    }

    public async Task<Result<ItemDto>> UpdateAsync(Guid id, UpdateItemRequest r, CancellationToken ct = default)
    {
        var item = await _db.Items.FirstOrDefaultAsync(i => i.Id == id && i.CompanyId == CompanyId, ct);
        if (item is null) return Result<ItemDto>.Failure("Item not found.");
        item.Name = r.Name.Trim();
        item.Description = r.Description;
        item.Unit = r.Unit;
        item.ReorderPoint = r.ReorderPoint;
        item.MinimumStock = r.MinimumStock;
        item.IsActive = r.IsActive;
        await _db.SaveChangesAsync(ct);
        await _audit.WriteAsync(nameof(Item), item.Id.ToString(), AuditActionType.Update, null, item.Name, ct);
        var total = await TotalStockAsync(item.Id, ct);
        return Result<ItemDto>.Success(item.ToDto(total));
    }

    public async Task<Result<ItemDto>> GetAsync(Guid id, CancellationToken ct = default)
    {
        var item = await _db.Items.AsNoTracking().FirstOrDefaultAsync(i => i.Id == id && i.CompanyId == CompanyId, ct);
        if (item is null) return Result<ItemDto>.Failure("Item not found.");
        var total = await TotalStockAsync(item.Id, ct);
        return Result<ItemDto>.Success(item.ToDto(total));
    }

    public async Task<PagedResult<ItemDto>> ListAsync(string? search, int page, int pageSize, CancellationToken ct = default)
    {
        page = Math.Max(1, page); pageSize = Math.Clamp(pageSize, 1, 200);
        var q = _db.Items.AsNoTracking().Where(i => i.CompanyId == CompanyId);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim();
            q = q.Where(i => i.Sku.Contains(s) || i.Name.Contains(s));
        }
        var total = await q.CountAsync(ct);
        var items = await q.OrderBy(i => i.Name).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);

        var ids = items.Select(i => i.Id).ToList();
        var totals = await _db.StockLevels.AsNoTracking()
            .Where(s => s.CompanyId == CompanyId && ids.Contains(s.ItemId))
            .GroupBy(s => s.ItemId).Select(g => new { g.Key, Total = g.Sum(x => x.Quantity) })
            .ToListAsync(ct);
        var map = totals.ToDictionary(x => x.Key, x => x.Total);

        return new PagedResult<ItemDto>
        {
            Items = items.Select(i => i.ToDto(map.TryGetValue(i.Id, out var t) ? t : 0)).ToList(),
            TotalCount = total, Page = page, PageSize = pageSize
        };
    }

    private async Task<decimal> TotalStockAsync(Guid itemId, CancellationToken ct) =>
        await _db.StockLevels.AsNoTracking().Where(s => s.ItemId == itemId && s.CompanyId == CompanyId)
            .SumAsync(s => (decimal?)s.Quantity, ct) ?? 0m;
}

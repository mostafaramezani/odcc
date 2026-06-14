using WMS.Domain.Enums;

namespace WMS.Application.DTOs;

public record CreateItemRequest(
    string Sku,
    string Name,
    string? Description,
    ItemType ItemType,
    string Unit,
    decimal ReorderPoint,
    decimal MinimumStock);

public record UpdateItemRequest(
    string Name,
    string? Description,
    string Unit,
    decimal ReorderPoint,
    decimal MinimumStock,
    bool IsActive);

public record ItemDto(
    Guid Id,
    string Sku,
    string Name,
    string? Description,
    ItemType ItemType,
    string Unit,
    decimal ReorderPoint,
    decimal MinimumStock,
    string? Barcode,
    string? QrCodePayload,
    bool IsActive,
    decimal TotalStock,
    bool IsBelowReorder);

public record StockLevelDto(Guid ItemId, string ItemName, Guid WarehouseId, string WarehouseName, decimal Quantity);

public record ReceiveStockRequest(Guid ItemId, Guid WarehouseId, decimal Quantity, string? Reference, string? Notes);
public record IssueStockRequest(Guid ItemId, Guid WarehouseId, decimal Quantity, string? Reference, string? Notes);
public record TransferStockRequest(Guid ItemId, Guid FromWarehouseId, Guid ToWarehouseId, decimal Quantity, string? Notes);
public record AdjustStockRequest(Guid ItemId, Guid WarehouseId, decimal NewQuantity, string Reason);

public record InventoryTransactionDto(
    Guid Id,
    Guid ItemId,
    string ItemName,
    Guid WarehouseId,
    string WarehouseName,
    InventoryTransactionType Type,
    decimal Quantity,
    decimal ResultingBalance,
    string? Reference,
    DateTime CreatedAtUtc);

public record LowStockAlertDto(Guid ItemId, string Sku, string ItemName, decimal TotalStock, decimal ReorderPoint, decimal MinimumStock);

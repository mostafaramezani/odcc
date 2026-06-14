using WMS.Domain.Common;
using WMS.Domain.Enums;

namespace WMS.Domain.Entities;

/// <summary>A catalog item. May be a Consumable (quantity tracked) or an Asset (serial tracked).</summary>
public class Item : TenantEntity
{
    public string Sku { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public ItemType ItemType { get; set; } = ItemType.Consumable;
    public string Unit { get; set; } = "EA";

    /// <summary>Reorder point: when total stock falls to/below this a minimum-stock alert is raised.</summary>
    public decimal ReorderPoint { get; set; }
    public decimal MinimumStock { get; set; }

    public string? Barcode { get; set; }
    public string? QrCodePayload { get; set; }
    public bool IsActive { get; set; } = true;

    public Company? Company { get; set; }
    public ICollection<StockLevel> StockLevels { get; set; } = new List<StockLevel>();
    public ICollection<AssetInstance> AssetInstances { get; set; } = new List<AssetInstance>();
    public ICollection<InventoryTransaction> Transactions { get; set; } = new List<InventoryTransaction>();
}

/// <summary>On-hand quantity of an item in a specific warehouse. Enforces the no-negative-stock invariant.</summary>
public class StockLevel : TenantEntity
{
    public Guid ItemId { get; set; }
    public Guid WarehouseId { get; set; }
    public decimal Quantity { get; set; }

    public Item? Item { get; set; }
    public Warehouse? Warehouse { get; set; }
}

/// <summary>Immutable ledger entry recording every stock movement.</summary>
public class InventoryTransaction : TenantEntity
{
    public Guid ItemId { get; set; }
    public Guid WarehouseId { get; set; }
    public InventoryTransactionType Type { get; set; }
    public decimal Quantity { get; set; }
    public decimal ResultingBalance { get; set; }
    public Guid? RelatedWarehouseId { get; set; }
    public Guid? AssetInstanceId { get; set; }
    public Guid? ApprovalRequestId { get; set; }
    public string? Reference { get; set; }
    public string? Notes { get; set; }

    public Item? Item { get; set; }
    public Warehouse? Warehouse { get; set; }
}

/// <summary>A single serialized asset unit of an Item with ItemType == Asset.</summary>
public class AssetInstance : TenantEntity
{
    public Guid ItemId { get; set; }
    public string SerialNumber { get; set; } = string.Empty;
    public string AssetTag { get; set; } = string.Empty;
    public string Barcode { get; set; } = string.Empty;
    public string QrCodePayload { get; set; } = string.Empty;
    public AssetLifecycleState State { get; set; } = AssetLifecycleState.InStock;
    public Guid? WarehouseId { get; set; }
    public Guid? AssignedEmployeeId { get; set; }
    public DateTime? AssignedAtUtc { get; set; }

    public Item? Item { get; set; }
    public Warehouse? Warehouse { get; set; }
    public Employee? AssignedEmployee { get; set; }
}

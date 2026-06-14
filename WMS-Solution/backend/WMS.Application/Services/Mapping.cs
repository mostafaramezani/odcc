using WMS.Application.DTOs;
using WMS.Domain.Entities;

namespace WMS.Application.Services;

/// <summary>Hand-written entity -> DTO mappers (no reflection-based mapper dependency).</summary>
internal static class Mapping
{
    public static ItemDto ToDto(this Item item, decimal totalStock) => new(
        item.Id, item.Sku, item.Name, item.Description, item.ItemType, item.Unit,
        item.ReorderPoint, item.MinimumStock, item.Barcode, item.QrCodePayload, item.IsActive,
        totalStock, totalStock <= item.ReorderPoint);

    public static InventoryTransactionDto ToDto(this InventoryTransaction t, string itemName, string warehouseName) => new(
        t.Id, t.ItemId, itemName, t.WarehouseId, warehouseName, t.Type, t.Quantity, t.ResultingBalance, t.Reference, t.CreatedAtUtc);

    public static AssetInstanceDto ToDto(this AssetInstance a) => new(
        a.Id, a.ItemId, a.Item?.Name ?? string.Empty, a.SerialNumber, a.AssetTag, a.Barcode, a.QrCodePayload,
        a.State, a.WarehouseId, a.Warehouse?.Name, a.AssignedEmployeeId,
        a.AssignedEmployee != null ? a.AssignedEmployee.FullName : null, a.AssignedAtUtc);

    public static ApprovalRequestDto ToDto(this ApprovalRequest r) => new(
        r.Id, r.RequestNumber, r.Type, r.Status, r.RequestedByUserId, r.ApproverUserId,
        r.ItemId, r.WarehouseId, r.Quantity, r.AssetInstanceId, r.TargetEmployeeId, r.Justification,
        r.CreatedAtUtc, r.DecidedAtUtc, r.ExecutedAtUtc,
        r.Actions.OrderBy(a => a.ActionAtUtc).Select(a => a.ToDto()).ToList());

    public static ApprovalActionDto ToDto(this ApprovalAction a) =>
        new(a.Id, a.ActorUserId, a.ActionType, a.Comment, a.ActionAtUtc);

    public static EmployeeDto ToDto(this Employee e) => new(
        e.Id, e.EmployeeCode, e.FirstName, e.LastName, e.FullName, e.MobileNumber, e.Email,
        e.DepartmentId, e.SectionId, e.IsActive);

    public static BuildingDto ToDto(this Building b) => new(b.Id, b.Name, b.Code, b.Address);
    public static DepartmentDto ToDto(this Department d) => new(d.Id, d.Name, d.Code, d.BuildingId);
    public static SectionDto ToDto(this Section s) => new(s.Id, s.Name, s.Code, s.DepartmentId);
    public static WarehouseDto ToDto(this Warehouse w) => new(w.Id, w.Name, w.Code, w.BuildingId, w.IsActive);
}

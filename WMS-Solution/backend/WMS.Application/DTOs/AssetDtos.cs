using WMS.Domain.Enums;

namespace WMS.Application.DTOs;

public record CreateAssetRequest(Guid ItemId, string SerialNumber, Guid? WarehouseId, string? AssetTag);

public record AssetInstanceDto(
    Guid Id,
    Guid ItemId,
    string ItemName,
    string SerialNumber,
    string AssetTag,
    string Barcode,
    string QrCodePayload,
    AssetLifecycleState State,
    Guid? WarehouseId,
    string? WarehouseName,
    Guid? AssignedEmployeeId,
    string? AssignedEmployeeName,
    DateTime? AssignedAtUtc);

public record AssignAssetRequest(Guid AssetInstanceId, Guid EmployeeId);
public record ReturnAssetRequest(Guid AssetInstanceId, Guid? WarehouseId);
public record ChangeAssetStateRequest(Guid AssetInstanceId, AssetLifecycleState NewState);

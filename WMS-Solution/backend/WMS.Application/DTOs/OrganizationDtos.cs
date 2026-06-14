namespace WMS.Application.DTOs;

public record CreateBuildingRequest(string Name, string Code, string? Address);
public record BuildingDto(Guid Id, string Name, string Code, string? Address);

public record CreateDepartmentRequest(string Name, string Code, Guid? BuildingId);
public record DepartmentDto(Guid Id, string Name, string Code, Guid? BuildingId);

public record CreateSectionRequest(string Name, string Code, Guid DepartmentId);
public record SectionDto(Guid Id, string Name, string Code, Guid DepartmentId);

public record CreateWarehouseRequest(string Name, string Code, Guid? BuildingId);
public record WarehouseDto(Guid Id, string Name, string Code, Guid? BuildingId, bool IsActive);

public record CreateEmployeeRequest(
    string EmployeeCode,
    string FirstName,
    string LastName,
    string? MobileNumber,
    string? Email,
    Guid? DepartmentId,
    Guid? SectionId);

public record EmployeeDto(
    Guid Id,
    string EmployeeCode,
    string FirstName,
    string LastName,
    string FullName,
    string? MobileNumber,
    string? Email,
    Guid? DepartmentId,
    Guid? SectionId,
    bool IsActive);

public record DashboardSummaryDto(
    int ItemCount,
    int AssetCount,
    int AssignedAssetCount,
    int WarehouseCount,
    int EmployeeCount,
    int PendingApprovals,
    int LowStockCount);

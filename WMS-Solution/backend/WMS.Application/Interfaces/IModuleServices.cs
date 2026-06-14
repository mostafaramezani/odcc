using WMS.Application.Common;
using WMS.Application.DTOs;
using WMS.Domain.Enums;

namespace WMS.Application.Interfaces;

public interface IAuthService
{
    Task<Result<RequestOtpResponse>> RequestOtpAsync(RequestOtpRequest request, CancellationToken ct = default);
    Task<Result<AuthTokenResponse>> VerifyOtpAsync(VerifyOtpRequest request, CancellationToken ct = default);
    Task<Result<UserProfileDto>> GetProfileAsync(CancellationToken ct = default);
}

public interface IItemService
{
    Task<Result<ItemDto>> CreateAsync(CreateItemRequest request, CancellationToken ct = default);
    Task<Result<ItemDto>> UpdateAsync(Guid id, UpdateItemRequest request, CancellationToken ct = default);
    Task<Result<ItemDto>> GetAsync(Guid id, CancellationToken ct = default);
    Task<PagedResult<ItemDto>> ListAsync(string? search, int page, int pageSize, CancellationToken ct = default);
}

public interface IInventoryService
{
    Task<Result<InventoryTransactionDto>> ReceiveAsync(ReceiveStockRequest request, CancellationToken ct = default);
    Task<Result<InventoryTransactionDto>> IssueAsync(IssueStockRequest request, CancellationToken ct = default);
    Task<Result> TransferAsync(TransferStockRequest request, CancellationToken ct = default);
    Task<Result<InventoryTransactionDto>> AdjustAsync(AdjustStockRequest request, CancellationToken ct = default);
    Task<IReadOnlyList<StockLevelDto>> GetStockLevelsAsync(Guid? warehouseId, CancellationToken ct = default);
    Task<IReadOnlyList<LowStockAlertDto>> GetLowStockAlertsAsync(CancellationToken ct = default);
    Task<PagedResult<InventoryTransactionDto>> GetTransactionsAsync(Guid? itemId, int page, int pageSize, CancellationToken ct = default);
}

public interface IAssetService
{
    Task<Result<AssetInstanceDto>> CreateAsync(CreateAssetRequest request, CancellationToken ct = default);
    Task<Result<AssetInstanceDto>> AssignAsync(AssignAssetRequest request, CancellationToken ct = default);
    Task<Result<AssetInstanceDto>> ReturnAsync(ReturnAssetRequest request, CancellationToken ct = default);
    Task<Result<AssetInstanceDto>> ChangeStateAsync(ChangeAssetStateRequest request, CancellationToken ct = default);
    Task<Result<AssetInstanceDto>> GetAsync(Guid id, CancellationToken ct = default);
    Task<PagedResult<AssetInstanceDto>> ListAsync(string? search, AssetLifecycleState? state, int page, int pageSize, CancellationToken ct = default);
}

public interface IApprovalService
{
    Task<Result<ApprovalRequestDto>> CreateIssueRequestAsync(CreateIssueApprovalRequest request, CancellationToken ct = default);
    Task<Result<ApprovalRequestDto>> CreateAssetAssignmentRequestAsync(CreateAssetAssignmentApprovalRequest request, CancellationToken ct = default);
    Task<Result<ApprovalRequestDto>> ApproveAsync(Guid id, ApprovalDecisionRequest request, CancellationToken ct = default);
    Task<Result<ApprovalRequestDto>> RejectAsync(Guid id, ApprovalDecisionRequest request, CancellationToken ct = default);
    Task<Result<ApprovalRequestDto>> GetAsync(Guid id, CancellationToken ct = default);
    Task<PagedResult<ApprovalRequestDto>> ListAsync(ApprovalStatus? status, int page, int pageSize, CancellationToken ct = default);
}

public interface IOrganizationService
{
    Task<Result<BuildingDto>> CreateBuildingAsync(CreateBuildingRequest request, CancellationToken ct = default);
    Task<IReadOnlyList<BuildingDto>> ListBuildingsAsync(CancellationToken ct = default);
    Task<Result<DepartmentDto>> CreateDepartmentAsync(CreateDepartmentRequest request, CancellationToken ct = default);
    Task<IReadOnlyList<DepartmentDto>> ListDepartmentsAsync(CancellationToken ct = default);
    Task<Result<SectionDto>> CreateSectionAsync(CreateSectionRequest request, CancellationToken ct = default);
    Task<IReadOnlyList<SectionDto>> ListSectionsAsync(CancellationToken ct = default);
    Task<Result<WarehouseDto>> CreateWarehouseAsync(CreateWarehouseRequest request, CancellationToken ct = default);
    Task<IReadOnlyList<WarehouseDto>> ListWarehousesAsync(CancellationToken ct = default);
    Task<Result<EmployeeDto>> CreateEmployeeAsync(CreateEmployeeRequest request, CancellationToken ct = default);
    Task<IReadOnlyList<EmployeeDto>> ListEmployeesAsync(CancellationToken ct = default);
    Task<DashboardSummaryDto> GetDashboardAsync(CancellationToken ct = default);
}

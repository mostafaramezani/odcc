using WMS.Domain.Enums;

namespace WMS.Application.DTOs;

public record CreateIssueApprovalRequest(Guid ItemId, Guid WarehouseId, decimal Quantity, string? Justification);
public record CreateAssetAssignmentApprovalRequest(Guid AssetInstanceId, Guid TargetEmployeeId, string? Justification);
public record ApprovalDecisionRequest(string? Comment);

public record ApprovalRequestDto(
    Guid Id,
    string RequestNumber,
    ApprovalRequestType Type,
    ApprovalStatus Status,
    Guid RequestedByUserId,
    Guid? ApproverUserId,
    Guid? ItemId,
    Guid? WarehouseId,
    decimal? Quantity,
    Guid? AssetInstanceId,
    Guid? TargetEmployeeId,
    string? Justification,
    DateTime CreatedAtUtc,
    DateTime? DecidedAtUtc,
    DateTime? ExecutedAtUtc,
    IReadOnlyList<ApprovalActionDto> Actions);

public record ApprovalActionDto(Guid Id, Guid ActorUserId, ApprovalActionType ActionType, string? Comment, DateTime ActionAtUtc);

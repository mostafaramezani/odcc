using WMS.Domain.Common;
using WMS.Domain.Enums;

namespace WMS.Domain.Entities;

/// <summary>An approval request: Request -> Approver -> Execution.</summary>
public class ApprovalRequest : TenantEntity
{
    public string RequestNumber { get; set; } = string.Empty;
    public ApprovalRequestType Type { get; set; }
    public ApprovalStatus Status { get; set; } = ApprovalStatus.Pending;

    public Guid RequestedByUserId { get; set; }
    public Guid? ApproverUserId { get; set; }

    // Payload — interpreted according to Type.
    public Guid? ItemId { get; set; }
    public Guid? WarehouseId { get; set; }
    public decimal? Quantity { get; set; }
    public Guid? AssetInstanceId { get; set; }
    public Guid? TargetEmployeeId { get; set; }
    public string? Justification { get; set; }

    public DateTime? DecidedAtUtc { get; set; }
    public DateTime? ExecutedAtUtc { get; set; }

    public ICollection<ApprovalAction> Actions { get; set; } = new List<ApprovalAction>();
}

public class ApprovalAction : TenantEntity
{
    public Guid ApprovalRequestId { get; set; }
    public Guid ActorUserId { get; set; }
    public ApprovalActionType ActionType { get; set; }
    public string? Comment { get; set; }
    public DateTime ActionAtUtc { get; set; } = DateTime.UtcNow;

    public ApprovalRequest? ApprovalRequest { get; set; }
}

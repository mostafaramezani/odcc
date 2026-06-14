namespace WMS.Domain.Enums;

public enum ItemType
{
    Consumable = 1,
    Asset = 2
}

public enum AssetLifecycleState
{
    InStock = 1,
    Assigned = 2,
    Returned = 3,
    Lost = 4,
    Disposed = 5
}

public enum InventoryTransactionType
{
    Receive = 1,
    Issue = 2,
    TransferOut = 3,
    TransferIn = 4,
    Adjustment = 5,
    Return = 6
}

public enum ApprovalRequestType
{
    InventoryIssue = 1,
    AssetAssignment = 2
}

public enum ApprovalStatus
{
    Pending = 1,
    Approved = 2,
    Rejected = 3,
    Executed = 4,
    Cancelled = 5
}

public enum ApprovalActionType
{
    Approve = 1,
    Reject = 2
}

public enum NotificationChannel
{
    Sms = 1,
    Email = 2
}

public enum NotificationStatus
{
    Pending = 1,
    Sent = 2,
    Failed = 3
}

public enum OtpPurpose
{
    Login = 1
}

public enum AuditActionType
{
    Create = 1,
    Update = 2,
    Delete = 3,
    Login = 4,
    Custom = 5
}

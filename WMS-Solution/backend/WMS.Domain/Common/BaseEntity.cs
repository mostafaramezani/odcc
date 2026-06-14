namespace WMS.Domain.Common;

/// <summary>
/// Base class for all persistent entities. Uses GUID keys for distributed-friendly identity.
/// </summary>
public abstract class BaseEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
}

/// <summary>
/// Adds creation/modification auditing columns. Populated automatically by the audit interceptor.
/// </summary>
public abstract class AuditableEntity : BaseEntity
{
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public Guid? CreatedByUserId { get; set; }
    public DateTime? UpdatedAtUtc { get; set; }
    public Guid? UpdatedByUserId { get; set; }
    public bool IsDeleted { get; set; }
}

/// <summary>
/// Auditable entity that also belongs to a tenant (Company). All tenant-scoped data derives from this.
/// </summary>
public abstract class TenantEntity : AuditableEntity
{
    public Guid CompanyId { get; set; }
}

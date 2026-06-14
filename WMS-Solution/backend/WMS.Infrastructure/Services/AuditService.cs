using WMS.Application.Interfaces;
using WMS.Domain.Entities;
using WMS.Domain.Enums;

namespace WMS.Infrastructure.Services;

/// <summary>Writes explicit, business-level audit entries (in addition to the EF interceptor trail).</summary>
public class AuditService : IAuditService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _user;

    public AuditService(IApplicationDbContext db, ICurrentUserService user)
    {
        _db = db; _user = user;
    }

    public async Task WriteAsync(string entityName, string? entityId, AuditActionType action, string? before, string? after, CancellationToken ct = default)
    {
        _db.AuditLogs.Add(new AuditLog
        {
            CompanyId = _user.CompanyId,
            UserId = _user.UserId,
            EntityName = entityName,
            EntityId = entityId,
            ActionType = action,
            BeforeValue = before,
            AfterValue = after,
            IpAddress = _user.IpAddress,
            TimestampUtc = DateTime.UtcNow
        });
        await _db.SaveChangesAsync(ct);
    }
}

public class SystemDateTimeProvider : IDateTimeProvider
{
    public DateTime UtcNow => DateTime.UtcNow;
}

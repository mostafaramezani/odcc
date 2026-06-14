using WMS.Domain.Entities;
using WMS.Domain.Enums;

namespace WMS.Application.Interfaces;

/// <summary>Resolves the authenticated user + tenant from the current request.</summary>
public interface ICurrentUserService
{
    Guid? UserId { get; }
    Guid? CompanyId { get; }
    string? IpAddress { get; }
    IReadOnlyList<string> Roles { get; }
    bool IsAuthenticated { get; }
}

public interface IDateTimeProvider
{
    DateTime UtcNow { get; }
}

public record JwtResult(string AccessToken, DateTime ExpiresAtUtc);

public interface IJwtTokenService
{
    JwtResult CreateToken(User user, IEnumerable<string> roles);
}

/// <summary>Generic outbound message sender. Implemented per channel (SMS, Email).</summary>
public interface INotificationSender
{
    NotificationChannel Channel { get; }
    Task<bool> SendAsync(string recipient, string? subject, string body, CancellationToken ct = default);
}

public interface INotificationDispatcher
{
    Task DispatchAsync(Guid companyId, NotificationChannel channel, string recipient, string? subject, string body, CancellationToken ct = default);
}

public interface IFileStorageService
{
    Task<(string storedPath, long size)> SaveAsync(string company, string entity, Guid entityId, string fileName, Stream content, CancellationToken ct = default);
    Task<Stream?> OpenReadAsync(string storedPath, CancellationToken ct = default);
    void Delete(string storedPath);
}

public interface IBarcodeService
{
    /// <summary>Returns a PNG QR code as a base64 data URI for the given payload.</summary>
    string GenerateQrPngBase64(string payload);
    string GenerateBarcodeValue(string prefix);
}

public interface IAuditService
{
    Task WriteAsync(string entityName, string? entityId, AuditActionType action, string? before, string? after, CancellationToken ct = default);
}

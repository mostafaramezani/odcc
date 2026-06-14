using Microsoft.EntityFrameworkCore;
using WMS.Application.Interfaces;
using WMS.Domain.Entities;
using WMS.Domain.Enums;
using WMS.Infrastructure.Persistence;

namespace WMS.Tests;

internal sealed class FakeCurrentUser : ICurrentUserService
{
    public Guid? UserId { get; set; }
    public Guid? CompanyId { get; set; }
    public string? IpAddress => "127.0.0.1";
    public IReadOnlyList<string> Roles { get; set; } = new List<string> { "Admin" };
    public bool IsAuthenticated => UserId is not null;
}

internal sealed class FakeAudit : IAuditService
{
    public Task WriteAsync(string entityName, string? entityId, AuditActionType action, string? before, string? after, CancellationToken ct = default)
        => Task.CompletedTask;
}

internal sealed class FakeBarcode : IBarcodeService
{
    public string GenerateQrPngBase64(string payload) => "data:image/png;base64,FAKE";
    public string GenerateBarcodeValue(string prefix) => prefix + Guid.NewGuid().ToString("N")[..10];
}

internal sealed class FakeClock : IDateTimeProvider
{
    public DateTime UtcNow => DateTime.UtcNow;
}

internal sealed class FakeNotifications : INotificationDispatcher
{
    public string? LastBody { get; private set; }
    public Task DispatchAsync(Guid companyId, NotificationChannel channel, string recipient, string? subject, string body, CancellationToken ct = default)
    {
        LastBody = body;
        return Task.CompletedTask;
    }
}

internal sealed class FakeJwt : IJwtTokenService
{
    public JwtResult CreateToken(User user, IEnumerable<string> roles) => new("fake.jwt.token", DateTime.UtcNow.AddHours(1));
}

internal static class TestDb
{
    public static WmsDbContext Create()
    {
        var options = new DbContextOptionsBuilder<WmsDbContext>()
            .UseInMemoryDatabase($"wms-test-{Guid.NewGuid()}")
            .Options;
        return new WmsDbContext(options);
    }
}

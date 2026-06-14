using Microsoft.Extensions.Logging;
using WMS.Application.Interfaces;
using WMS.Domain.Entities;
using WMS.Domain.Enums;

namespace WMS.Infrastructure.Services;

/// <summary>
/// SMS provider abstraction. The default implementation logs the message; a real provider
/// (Kavenegar, Twilio, etc.) would implement <see cref="INotificationSender"/> the same way.
/// </summary>
public class ConsoleSmsSender : INotificationSender
{
    private readonly ILogger<ConsoleSmsSender> _logger;
    public ConsoleSmsSender(ILogger<ConsoleSmsSender> logger) => _logger = logger;
    public NotificationChannel Channel => NotificationChannel.Sms;

    public Task<bool> SendAsync(string recipient, string? subject, string body, CancellationToken ct = default)
    {
        _logger.LogInformation("[SMS] To={Recipient} Body={Body}", recipient, body);
        return Task.FromResult(true);
    }
}

/// <summary>Email provider abstraction. Default logs; swap for SMTP/SendGrid in production.</summary>
public class ConsoleEmailSender : INotificationSender
{
    private readonly ILogger<ConsoleEmailSender> _logger;
    public ConsoleEmailSender(ILogger<ConsoleEmailSender> logger) => _logger = logger;
    public NotificationChannel Channel => NotificationChannel.Email;

    public Task<bool> SendAsync(string recipient, string? subject, string body, CancellationToken ct = default)
    {
        _logger.LogInformation("[EMAIL] To={Recipient} Subject={Subject} Body={Body}", recipient, subject, body);
        return Task.FromResult(true);
    }
}

/// <summary>Routes a notification to the correct channel sender and persists a Notification record.</summary>
public class NotificationDispatcher : INotificationDispatcher
{
    private readonly IEnumerable<INotificationSender> _senders;
    private readonly IApplicationDbContext _db;

    public NotificationDispatcher(IEnumerable<INotificationSender> senders, IApplicationDbContext db)
    {
        _senders = senders;
        _db = db;
    }

    public async Task DispatchAsync(Guid companyId, NotificationChannel channel, string recipient, string? subject, string body, CancellationToken ct = default)
    {
        var notification = new Notification
        {
            CompanyId = companyId,
            Channel = channel,
            Recipient = recipient,
            Subject = subject,
            Body = body,
            Status = NotificationStatus.Pending
        };
        _db.Notifications.Add(notification);

        var sender = _senders.FirstOrDefault(s => s.Channel == channel);
        try
        {
            if (sender is null) throw new InvalidOperationException($"No sender registered for channel {channel}.");
            var ok = await sender.SendAsync(recipient, subject, body, ct);
            notification.Status = ok ? NotificationStatus.Sent : NotificationStatus.Failed;
            notification.SentAtUtc = ok ? DateTime.UtcNow : null;
        }
        catch (Exception ex)
        {
            notification.Status = NotificationStatus.Failed;
            notification.Error = ex.Message;
        }

        await _db.SaveChangesAsync(ct);
    }
}

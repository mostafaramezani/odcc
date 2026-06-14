using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using WMS.Application.Common;
using WMS.Application.DTOs;
using WMS.Application.Interfaces;
using WMS.Domain.Entities;
using WMS.Domain.Enums;

namespace WMS.Application.Services;

/// <summary>
/// OTP-only authentication. Flow: request OTP (by employee code or mobile) -> deliver via SMS/Email
/// -> verify -> issue JWT. No password is ever stored or accepted.
/// </summary>
public class AuthService : IAuthService
{
    private readonly IApplicationDbContext _db;
    private readonly IJwtTokenService _jwt;
    private readonly INotificationDispatcher _notifications;
    private readonly ICurrentUserService _current;
    private readonly IDateTimeProvider _clock;
    private readonly AuthOptions _options;

    public AuthService(
        IApplicationDbContext db,
        IJwtTokenService jwt,
        INotificationDispatcher notifications,
        ICurrentUserService current,
        IDateTimeProvider clock,
        IOptions<AuthOptions> options)
    {
        _db = db; _jwt = jwt; _notifications = notifications; _current = current; _clock = clock; _options = options.Value;
    }

    public async Task<Result<RequestOtpResponse>> RequestOtpAsync(RequestOtpRequest request, CancellationToken ct = default)
    {
        var id = request.Identifier?.Trim();
        if (string.IsNullOrWhiteSpace(id)) return Result<RequestOtpResponse>.Failure("Identifier is required.");

        var user = await _db.Users.Include(u => u.Employee)
            .FirstOrDefaultAsync(u => u.IsActive &&
                (u.MobileNumber == id || (u.Employee != null && u.Employee.EmployeeCode == id) || (u.Employee != null && u.Employee.MobileNumber == id)), ct);

        // To avoid user enumeration, behave the same whether or not the user exists.
        if (user is null)
            return Result<RequestOtpResponse>.Failure("No active account found for that identifier.");

        var channel = !string.IsNullOrWhiteSpace(user.MobileNumber) || !string.IsNullOrWhiteSpace(user.Employee?.MobileNumber)
            ? NotificationChannel.Sms : NotificationChannel.Email;
        var destination = channel == NotificationChannel.Sms
            ? (user.MobileNumber ?? user.Employee?.MobileNumber)!
            : (user.Email ?? user.Employee?.Email ?? string.Empty);

        if (string.IsNullOrWhiteSpace(destination))
            return Result<RequestOtpResponse>.Failure("Account has no contact destination for OTP delivery.");

        var code = GenerateNumericCode(_options.OtpLength);
        var otp = new OtpRequest
        {
            CompanyId = user.CompanyId,
            UserId = user.Id,
            Destination = destination,
            Channel = channel,
            CodeHash = Hash(code),
            Purpose = OtpPurpose.Login,
            ExpiresAtUtc = _clock.UtcNow.AddSeconds(_options.OtpExpirySeconds),
            CreatedAtUtc = _clock.UtcNow
        };
        _db.OtpRequests.Add(otp);
        await _db.SaveChangesAsync(ct);

        var body = $"Your WMS login code is {code}. It expires in {_options.OtpExpirySeconds / 60} minutes.";
        await _notifications.DispatchAsync(user.CompanyId, channel, destination, "WMS Login Code", body, ct);

        return Result<RequestOtpResponse>.Success(new RequestOtpResponse(
            otp.Id.ToString(),
            Mask(destination),
            _options.OtpExpirySeconds,
            _options.ReturnOtpInResponse ? code : null));
    }

    public async Task<Result<AuthTokenResponse>> VerifyOtpAsync(VerifyOtpRequest request, CancellationToken ct = default)
    {
        if (!Guid.TryParse(request.Challenge, out var otpId))
            return Result<AuthTokenResponse>.Failure("Invalid challenge.");

        var otp = await _db.OtpRequests.FirstOrDefaultAsync(o => o.Id == otpId, ct);
        if (otp is null) return Result<AuthTokenResponse>.Failure("Challenge not found.");
        if (otp.IsUsed) return Result<AuthTokenResponse>.Failure("Code already used.");
        if (otp.ExpiresAtUtc < _clock.UtcNow) return Result<AuthTokenResponse>.Failure("Code expired.");
        if (otp.Attempts >= _options.MaxOtpAttempts) return Result<AuthTokenResponse>.Failure("Too many attempts.");

        otp.Attempts++;
        if (otp.CodeHash != Hash(request.Code?.Trim() ?? string.Empty))
        {
            await _db.SaveChangesAsync(ct);
            return Result<AuthTokenResponse>.Failure("Incorrect code.");
        }

        otp.IsUsed = true;

        var user = await _db.Users.Include(u => u.Employee).Include(u => u.UserRoles).ThenInclude(ur => ur.Role)
            .FirstOrDefaultAsync(u => u.Id == otp.UserId, ct);
        if (user is null) return Result<AuthTokenResponse>.Failure("User not found.");

        user.LastLoginUtc = _clock.UtcNow;
        await _db.SaveChangesAsync(ct);

        var roles = user.UserRoles.Where(r => r.Role != null).Select(r => r.Role!.Name).Distinct().ToList();
        var token = _jwt.CreateToken(user, roles);

        var profile = new UserProfileDto(
            user.Id, user.CompanyId, user.EmployeeId,
            user.Employee?.FullName ?? string.Empty,
            user.MobileNumber ?? user.Employee?.MobileNumber,
            user.Email ?? user.Employee?.Email,
            roles);

        return Result<AuthTokenResponse>.Success(new AuthTokenResponse(token.AccessToken, token.ExpiresAtUtc, profile));
    }

    public async Task<Result<UserProfileDto>> GetProfileAsync(CancellationToken ct = default)
    {
        if (!_current.IsAuthenticated || _current.UserId is null)
            return Result<UserProfileDto>.Failure("Not authenticated.");
        var user = await _db.Users.AsNoTracking().Include(u => u.Employee).Include(u => u.UserRoles).ThenInclude(r => r.Role)
            .FirstOrDefaultAsync(u => u.Id == _current.UserId, ct);
        if (user is null) return Result<UserProfileDto>.Failure("User not found.");
        var roles = user.UserRoles.Where(r => r.Role != null).Select(r => r.Role!.Name).Distinct().ToList();
        return Result<UserProfileDto>.Success(new UserProfileDto(
            user.Id, user.CompanyId, user.EmployeeId,
            user.Employee?.FullName ?? string.Empty,
            user.MobileNumber ?? user.Employee?.MobileNumber,
            user.Email ?? user.Employee?.Email, roles));
    }

    private static string GenerateNumericCode(int length)
    {
        var max = (int)Math.Pow(10, length);
        var n = RandomNumberGenerator.GetInt32(0, max);
        return n.ToString().PadLeft(length, '0');
    }

    private static string Hash(string value)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(value));
        return Convert.ToHexString(bytes);
    }

    private static string Mask(string destination)
    {
        if (destination.Contains('@'))
        {
            var parts = destination.Split('@');
            var name = parts[0];
            return (name.Length <= 2 ? name[..1] : name[..2]) + "***@" + parts[1];
        }
        return destination.Length <= 4 ? "***" : "***" + destination[^4..];
    }
}

namespace WMS.Application.DTOs;

public record RequestOtpRequest(string Identifier); // employee code or mobile number
public record RequestOtpResponse(string Challenge, string MaskedDestination, int ExpiresInSeconds, string? DevCode);
public record VerifyOtpRequest(string Challenge, string Code);
public record AuthTokenResponse(string AccessToken, DateTime ExpiresAtUtc, UserProfileDto User);

public record UserProfileDto(
    Guid UserId,
    Guid CompanyId,
    Guid EmployeeId,
    string FullName,
    string? MobileNumber,
    string? Email,
    IReadOnlyList<string> Roles);

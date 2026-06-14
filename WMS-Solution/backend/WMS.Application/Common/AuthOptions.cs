namespace WMS.Application.Common;

public class AuthOptions
{
    public const string SectionName = "Auth";
    public int OtpLength { get; set; } = 6;
    public int OtpExpirySeconds { get; set; } = 180;
    public int MaxOtpAttempts { get; set; } = 5;
    /// <summary>When true, the OTP code is returned in the API response (development only).</summary>
    public bool ReturnOtpInResponse { get; set; } = true;
}

public class JwtOptions
{
    public const string SectionName = "Jwt";
    public string Issuer { get; set; } = "WMS";
    public string Audience { get; set; } = "WMS.Client";
    public string SigningKey { get; set; } = "CHANGE_ME_super_secret_signing_key_at_least_32_chars_long!!";
    public int AccessTokenMinutes { get; set; } = 480;
}

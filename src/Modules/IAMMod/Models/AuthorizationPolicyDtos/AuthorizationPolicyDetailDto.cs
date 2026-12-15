namespace IAMMod.Models.AuthorizationPolicyDtos;

public sealed class AuthorizationPolicyDetailDto
{
    public int ConsentDays { get; set; } = 30;
    public int AccessTokenMinutes { get; set; } = 60;
    public int RefreshTokenDays { get; set; } = 30;
    public int AuthorizationCodeMinutes { get; set; } = 10;
    public int SessionMinutes { get; set; } = 120;
    public int RememberMeDays { get; set; } = 30;
    public bool RequireConsent { get; set; } = true;
    public bool AllowPermanentConsent { get; set; } = true;
}

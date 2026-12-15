namespace IAMMod.Models.AuthorizationPolicyDtos;

public sealed class AuthorizationPolicyUpdateDto
{
    public int? ConsentDays { get; set; }
    public int? AccessTokenMinutes { get; set; }
    public int? RefreshTokenDays { get; set; }
    public int? AuthorizationCodeMinutes { get; set; }
    public int? SessionMinutes { get; set; }
    public int? RememberMeDays { get; set; }
    public bool? RequireConsent { get; set; }
    public bool? AllowPermanentConsent { get; set; }
}

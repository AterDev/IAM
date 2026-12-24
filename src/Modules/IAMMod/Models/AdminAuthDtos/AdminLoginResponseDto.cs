namespace IAMMod.Models.AdminAuthDtos;

/// <summary>
/// Admin login response DTO
/// </summary>
public class AdminLoginResponseDto
{
    /// <summary>
    /// JWT access token
    /// </summary>
    public required string AccessToken { get; set; }

    /// <summary>
    /// Token type (Bearer)
    /// </summary>
    public string TokenType { get; set; } = "Bearer";

    /// <summary>
    /// Token expiration in seconds
    /// </summary>
    public int ExpiresIn { get; set; }

    /// <summary>
    /// Unified session identifier
    /// </summary>
    public required string SessionId { get; set; }

    /// <summary>
    /// User information
    /// </summary>
    public required AdminUserInfo User { get; set; }
}

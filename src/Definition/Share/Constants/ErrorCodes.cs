namespace Share.Constants;

/// <summary>
/// OAuth 2.0 error codes
/// </summary>
public static class ErrorCodes
{
    public const string InvalidClient = "invalid_client";
    public const string InvalidRequest = "invalid_request";
    public const string UnsupportedResponseType = "unsupported_response_type";
    public const string InvalidScope = "invalid_scope";
    public const string InvalidGrant = "invalid_grant";
    public const string UnsupportedGrantType = "unsupported_grant_type";
    public const string ServerError = "server_error";
    public const string AuthorizationPending = "authorization_pending";
    public const string AccessDenied = "access_denied";
    public const string ExpiredToken = "expired_token";
    public const string InvalidUser = "invalid_user";
}

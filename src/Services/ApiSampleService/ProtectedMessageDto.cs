namespace ApiSampleService;

internal sealed record ProtectedMessageDto(string Message, string? RequestedBy, string[] Roles, DateTime Timestamp);

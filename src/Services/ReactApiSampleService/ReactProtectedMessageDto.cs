namespace ReactApiSampleService;

internal sealed record ReactProtectedMessageDto(
    string Message,
    string? Subject,
    string? DisplayName,
    DateTime Timestamp);

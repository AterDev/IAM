namespace ApiService.OpenApi;

internal sealed record EnumInfo(bool Flags, IReadOnlyList<EnumMember> Members);

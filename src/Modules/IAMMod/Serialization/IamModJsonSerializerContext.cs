using System.Text.Json.Serialization;

namespace IAMMod.Serialization;

/// <summary>
/// Source-generated metadata for IAM module payloads persisted in token and audit records.
/// </summary>
[JsonSerializable(typeof(IAMMod.Models.SysConfigDtos.WebsiteSettingsDto))]
[JsonSerializable(typeof(Dictionary<string, string>))]
[JsonSerializable(typeof(AuthorizationCodeProperties))]
[JsonSerializable(typeof(AuthorizationCodeTokenPayload))]
[JsonSerializable(typeof(MfaTotpSecretPayload))]
[JsonSerializable(typeof(List<MfaRecoveryCodeEntry>))]
[JsonSerializable(typeof(PasswordResetTokenPayload))]
[JsonSerializable(typeof(PermissionSeedDefinition))]
[JsonSerializable(typeof(List<PermissionSeedDefinition>))]
[JsonSerializable(typeof(RiskControlOption))]
[JsonSerializable(typeof(LoginRiskAssessment))]
[JsonSerializable(typeof(LoginFailureTrackingResult))]
[JsonSerializable(typeof(DevicePollingAssessment))]
[JsonSerializable(typeof(IamAuditPayload))]
internal partial class IamModJsonSerializerContext : JsonSerializerContext;

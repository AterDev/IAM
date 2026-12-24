using System.Text.Json;

namespace IAMMod.Serialization;

internal static class IamJson
{
    public static string Serialize(IamAuditPayload payload) =>
        JsonSerializer.Serialize(payload, IamModJsonSerializerContext.Default.IamAuditPayload);

    public static string Serialize(Dictionary<string, string> payload) =>
        JsonSerializer.Serialize(payload, IamModJsonSerializerContext.Default.DictionaryStringString);

    public static Dictionary<string, string>? DeserializeDictionary(string json) =>
        JsonSerializer.Deserialize(json, IamModJsonSerializerContext.Default.DictionaryStringString);

    public static PasswordResetTokenPayload? DeserializePasswordReset(string json) =>
        JsonSerializer.Deserialize(json, IamModJsonSerializerContext.Default.PasswordResetTokenPayload);

    public static string Serialize(PasswordResetTokenPayload payload) =>
        JsonSerializer.Serialize(payload, IamModJsonSerializerContext.Default.PasswordResetTokenPayload);
}

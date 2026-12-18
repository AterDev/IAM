using System.Globalization;
using System.Resources;

namespace Share;

public partial class Localizer
{
    private static readonly ResourceManager Chinese = new("Share.MessagesZh", typeof(Localizer).Assembly);
    private static readonly ResourceManager English = new("Share.MessagesEn", typeof(Localizer).Assembly);

    public string Get(string key, params object[] arguments) => Message(key, arguments);

    public static string Message(string key, params object[] arguments)
    {
        var resources = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "en" ? English : Chinese;
        var message = resources.GetString(key, CultureInfo.InvariantCulture);
        if (string.IsNullOrWhiteSpace(message))
        {
            return key;
        }

        return arguments.Length == 0 ? message : string.Format(CultureInfo.CurrentCulture, message, arguments);
    }
}

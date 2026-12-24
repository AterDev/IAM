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
        var english = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "en";
        var resources = english ? English : Chinese;
        var message = resources.GetString(key, CultureInfo.InvariantCulture);
        if (string.IsNullOrWhiteSpace(message))
        {
            return english ? "Unable to process the request. Please try again later." : "无法处理请求，请稍后重试。";
        }

        return arguments.Length == 0 ? message : string.Format(CultureInfo.CurrentCulture, message, arguments);
    }
}

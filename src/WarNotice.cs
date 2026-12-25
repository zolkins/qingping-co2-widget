using System.Diagnostics;
using Windows.System.UserProfile;

namespace QingpingWidget;

/// While Russian is selected on a PC set up for Russia, opens the UN News page about the war in Ukraine
/// on every start and when the language is picked.
/// Everything is decided locally from Windows settings: no IP lookup, nothing is sent or stored, nothing is blocked.
public static class WarNotice
{
    const string Url = "https://news.un.org/ru/tags/ukraina";

    static readonly HashSet<string> RussianZones =
    [
        "Kaliningrad Standard Time", "Russian Standard Time", "Volgograd Standard Time", "Saratov Standard Time", "Astrakhan Standard Time",
        "Russia Time Zone 3", "Ekaterinburg Standard Time", "Omsk Standard Time", "N. Central Asia Standard Time", "Altai Standard Time",
        "Tomsk Standard Time", "North Asia Standard Time", "North Asia East Standard Time", "Transbaikal Standard Time", "Yakutsk Standard Time",
        "Vladivostok Standard Time", "Sakhalin Standard Time", "Magadan Standard Time", "Russia Time Zone 10", "Russia Time Zone 11",
    ];

    /// All signs must agree; any trace of Ukrainian (interface or keyboard) means "no".
    public static bool Applies(string? language, string region, string timeZone, IEnumerable<string> languages) =>
        language == "ru" && region == "RU" && RussianZones.Contains(timeZone) && !languages.Any(l => l.StartsWith("uk", StringComparison.OrdinalIgnoreCase));

    public static void Show(string? language)
    {
        if (language != "ru") return;               // do not even look at the Windows settings
        try
        {
            var keyboards = System.Windows.Forms.InputLanguage.InstalledInputLanguages.Cast<System.Windows.Forms.InputLanguage>().Select(l => l.Culture.Name);
            if (Applies(language, GlobalizationPreferences.HomeGeographicRegion, TimeZoneInfo.Local.Id, GlobalizationPreferences.Languages.Concat(keyboards)))
                Process.Start(new ProcessStartInfo(Url) { UseShellExecute = true });
        }
        catch (Exception) { }                       // the widget must work even if Windows refuses to answer
    }
}

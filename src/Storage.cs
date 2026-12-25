using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace QingpingWidget;

public record Sample(DateTime Time, double? Co2, double? Temp, double? Humidity);

public class Settings
{
    public double? Left { get; set; }
    public double? Top { get; set; }
    public bool Docked { get; set; }            // sits on the taskbar
    public bool Topmost { get; set; } = true;
    public bool Alerts { get; set; } = true;
    public int MaxHumidity { get; set; } = 70;  // %, 0 = never warn
    public int MaxTemp { get; set; } = 30;      // °C, 0 = never warn
    public bool HideInFullscreen { get; set; } = true;
    public bool Locked { get; set; }
    public string View { get; set; } = "full";      // full, mid, ring, row
    public string SmallView { get; set; } = "row";  // what the full view collapses to
    public double Opacity { get; set; } = 0.9;
    public double WindowOpacity { get; set; } = 1;  // the whole widget including text
    public double Scale { get; set; } = 1;
    public string Theme { get; set; } = "auto";
    public string? Language { get; set; }       // null = not chosen yet, English
    public int ChartHours { get; set; } = 24;
    public int Warn { get; set; } = 1000;       // ppm, same defaults as Aranet4
    public int Bad { get; set; } = 1400;
    public string? Mac { get; set; }

    public string? CloudKey { get; set; }
    public string? CloudSecret { get; set; }    // DPAPI, readable only by this Windows user

    public void SetSecret(string s) =>
        CloudSecret = Convert.ToBase64String(ProtectedData.Protect(Encoding.UTF8.GetBytes(s), null, DataProtectionScope.CurrentUser));
    public CloudClient? CreateCloud()
    {
        if (CloudKey is null || CloudSecret is null) return null;
        try { return new CloudClient(CloudKey, Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String(CloudSecret), null, DataProtectionScope.CurrentUser))); }
        catch (Exception e) when (e is CryptographicException or FormatException) { return null; }
    }

    static string FilePath => Path.Combine(Store.Dir, "settings.json");
    public static Settings Load()
    {
        try
        {
            return JsonSerializer.Deserialize<Settings>(File.ReadAllText(FilePath)) ?? new();
        }
        catch { return new(); }
    }
    public void SetLanguage(string id) { Language = id; Strings.Use(id); }
    public void SetView(string v) { View = v; if (v != "full") SmallView = v; }
    public void Save()
    {
        try
        {
            // through a temporary file: a power cut will not ruin settings and keys
            File.WriteAllText(FilePath + ".tmp", JsonSerializer.Serialize(this));
            File.Move(FilePath + ".tmp", FilePath, true);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
    }
}

/// History: at most one row a minute, one CSV file per month.
public static class Store
{
    // QINGPING_DIR is a separate folder for tests, so that real settings stay untouched
    public static readonly string Dir = Directory.CreateDirectory(Environment.GetEnvironmentVariable("QINGPING_DIR") ?? Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "QingpingWidget")).FullName;

    static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
    static string FileFor(DateTime t) => Path.Combine(Dir, $"history-{t:yyyy-MM}.csv");

    public const int Days = 7;

    public static void Append(IReadOnlyList<Sample> samples)
    {
        foreach (var month in samples.GroupBy(s => FileFor(s.Time)))
            try
            {
                var rows = month.Select(s => string.Join(",", s.Time.ToString("yyyy-MM-ddTHH:mm:ss", Inv),
                    s.Co2?.ToString("0", Inv), s.Temp?.ToString("0.0", Inv), s.Humidity?.ToString("0.0", Inv)));
                File.AppendAllLines(month.Key, File.Exists(month.Key) ? rows : rows.Prepend("time,co2_ppm,temp_c,humidity_pct"));
            }
            catch (IOException) { } // open in Excel: the sample stays on the chart but not in the file
    }

    public static List<Sample> LoadRecent()
    {
        var from = DateTime.Now.AddDays(-Days);
        var list = new List<Sample>();
        foreach (var f in new[] { FileFor(from), FileFor(DateTime.Now) }.Distinct().Where(File.Exists))
        {
            try
            {
                using var r = new StreamReader(new FileStream(f, FileMode.Open, FileAccess.Read, FileShare.ReadWrite));
                while (r.ReadLine() is { } line)
                {
                    var c = line.Split(',');
                    if (c.Length == 4 && DateTime.TryParse(c[0], Inv, DateTimeStyles.None, out var t) && t >= from)
                        list.Add(new Sample(t, Num(c[1]), Num(c[2]), Num(c[3])));
                }
            }
            catch (IOException) { }
        }
        return [.. list.OrderBy(s => s.Time)];      // cloud samples are appended out of order
    }
    static double? Num(string s) => double.TryParse(s, NumberStyles.Float, Inv, out var v) ? v : null;
}

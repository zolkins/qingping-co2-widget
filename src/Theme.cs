using System.Windows;
using System.Windows.Media;
using Microsoft.Win32;

namespace QingpingWidget;

public enum Level { None, Good, Warn, Bad }

/// Colours of one theme, for both the window and the menu.
public record Palette(string Id, bool Light, string Bg, string Hover, string Line, string Text, string Sub, string Accent);

/// Brushes are frozen: WPF does not redraw what has not changed.
static class Theme
{
    public static readonly Palette[] All =
    [
        new("dark", false, "#1B1E24", "#323843", "#3A404B", "#F2F4F7", "#A9B1BD", "#6FB1FF"),
        new("black", false, "#000000", "#262626", "#333333", "#F5F5F5", "#A3A3A3", "#7FB8FF"),
        new("midnight", false, "#14213D", "#243559", "#304269", "#EEF3FF", "#A8B6D6", "#7DB4FF"),
        new("forest", false, "#14261F", "#22392F", "#2E4A3E", "#EDF7F1", "#A3BFB0", "#5FD3A0"),
        new("light", true, "#F8F9FB", "#E3E8EF", "#CDD3DB", "#1A1D23", "#555D6A", "#1F6FD6"),
        new("sand", true, "#F6F0E4", "#E9DFCB", "#D8CBB2", "#2B2419", "#675B47", "#A85B1F"),
    ];

    public static readonly Dictionary<Level, SolidColorBrush> LevelBrush = new()
    {
        [Level.None] = Brush("#808996"), [Level.Good] = Brush("#2FBF71"), [Level.Warn] = Brush("#F0AE2B"), [Level.Bad] = Brush("#F0524A"),
    };

    static bool SystemIsLight => Registry.GetValue(
        @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "AppsUseLightTheme", 0) is 1;

    public static Palette Current(Settings s) =>
        All.FirstOrDefault(p => p.Id == s.Theme) ?? All.First(p => p.Id == (SystemIsLight ? "light" : "dark"));

    /// glass = almost transparent background: captions become as contrasty as the numbers.
    public static void Apply(ResourceDictionary r, Palette p, bool glass)
    {
        r["Bg"] = Brush(p.Bg);
        r["Edge"] = Brush(p.Line);
        r["Text"] = Brush(p.Text);
        r["Sub"] = Brush(glass ? p.Text : p.Sub);
        r["Accent"] = Brush(p.Accent);
    }

    public static SolidColorBrush Brush(string s)
    {
        var b = (SolidColorBrush)new BrushConverter().ConvertFromString(s)!;
        b.Freeze();
        return b;
    }
}

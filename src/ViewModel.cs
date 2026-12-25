using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Media;

namespace QingpingWidget;

/// Everything the window shows. Notifies only when a value really changes.
public class ViewModel : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;
    void Set<T>(ref T field, T value, [CallerMemberName] string? name = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return;
        field = value;
        PropertyChanged?.Invoke(this, new(name));
    }

    /// Captions in the current language.
    public Strings T { get; set => Set(ref field, value); } = Strings.Current;

    public string Co2 { get; set => Set(ref field, value); } = "—";
    public string Temp { get; set => Set(ref field, value); } = "—";
    public string Rh { get; set => Set(ref field, value); } = "—";
    public string Battery { get; set => Set(ref field, value); } = "—";
    public string Status { get; set => Set(ref field, value); } = "";
    /// Only what the dot colour cannot tell: no connection, old data.
    public string Problem { get; set => Set(ref field, value); } = "";
    public string Details { get; set => Set(ref field, value); } = "";
    public string Trend { get; set => Set(ref field, value); } = "";
    public string TrendArrow { get; set => Set(ref field, value); } = "";
    public string Age { get; set => Set(ref field, value); } = "";
    public string ChartTitle { get; set => Set(ref field, value); } = "";
    public string ChartRange { get; set => Set(ref field, value); } = "";
    public string ChartStart { get; set => Set(ref field, value); } = "";
    public string ChartEmpty { get; set => Set(ref field, value); } = "";
    public string Today { get; set => Set(ref field, value); } = "";
    public string Yesterday { get; set => Set(ref field, value); } = "";
    public double ValueOpacity { get; set => Set(ref field, value); } = 1;
    public double Co2Opacity { get; set => Set(ref field, value); } = 1;
    public double Co2Part { get; set => Set(ref field, value); }
    public Brush Dot { get; set => Set(ref field, value); } = Theme.LevelBrush[Level.None];
}

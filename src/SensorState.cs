namespace QingpingWidget;

/// Latest readings from Bluetooth and the cloud plus a week of history. Knows nothing about the window.
public class SensorState(Settings settings, List<Sample> history, Action<IReadOnlyList<Sample>>? persist)
{
    public double? Temp { get; private set; }
    public double? Humidity { get; private set; }
    public int? Co2 { get; private set; }
    public int? Battery { get; private set; }
    public DateTime Last { get; private set; }
    public DateTime LastCo2 { get; private set; }
    public IReadOnlyList<Sample> History => history;

    public TimeSpan? ReportInterval { get; private set; }       // how often the sensor uploads to the cloud
    public bool Offline { get; private set; }
    TimeSpan Interval => ReportInterval ?? TimeSpan.FromMinutes(5);
    DateTime _lastFlush = DateTime.Now;
    readonly Alarm _co2Alarm = new(TimeSpan.FromMinutes(30)), _humidAlarm = new(TimeSpan.FromHours(3)), _hotAlarm = new(TimeSpan.FromHours(3));
    bool _newTemp, _newCo2;

    public TimeSpan Stale => Interval * 2 + TimeSpan.FromMinutes(5);
    public TimeSpan Gap => Interval * 2 + TimeSpan.FromMinutes(10);
    public bool Fresh => DateTime.Now - Last < Stale;
    public bool Co2Fresh => DateTime.Now - LastCo2 < Stale;     // CO2 arrives in separate packets

    /// After a restart show the last known values at once instead of dashes.
    public void RestoreLast()
    {
        if (history.Count == 0) return;
        Last = history[^1].Time;
        if (history.FindLast(s => s.Temp != null) is { } t) (Temp, Humidity) = (t.Temp, t.Humidity);
        if (history.FindLast(s => s.Co2 != null) is { } c) { Co2 = (int)c.Co2!.Value; LastCo2 = c.Time; }
    }

    public Level Level => Co2 is not { } c || !Co2Fresh ? Level.None : c < settings.Warn ? Level.Good : c < settings.Bad ? Level.Warn : Level.Bad;

    /// CO2 change over the last ~15 minutes, if there is something to compare with.
    public int? Trend
    {
        get
        {
            var now = DateTime.Now;
            var old = history.Where(s => s.Co2 != null && now - s.Time is { TotalMinutes: > 12 and < 20 }).Select(s => s.Co2!.Value).ToList();
            return Co2 is { } c && Co2Fresh && old.Count > 0 ? c - (int)old.Average() : null;
        }
    }

    /// Returns true when the sensor is seen for the first time and its address must be saved.
    public bool Add(Reading r)
    {
        var learned = settings.Mac is null;
        settings.Mac ??= r.Mac;
        if (r.Mac != settings.Mac) return false;    // a neighbour's sensor of the same model
        Last = DateTime.Now;
        if (r.Co2 is { } c) { Co2 = c; LastCo2 = Last; _newCo2 = true; }
        if (r.Temp != null) { Temp = r.Temp; Humidity = r.Humidity; _newTemp = true; }
        Battery = r.Battery ?? Battery;
        return learned;
    }

    public void Add(CloudReading r)
    {
        ReportInterval = r.ReportInterval;
        Offline = r.Offline;
        Battery ??= r.Battery;
        if (r.Time <= Last) return;                 // Bluetooth has already brought something newer
        Last = r.Time;
        if (r.Co2 is { } c) { Co2 = c; LastCo2 = r.Time; }
        Temp = r.Temp ?? Temp; Humidity = r.Humidity ?? Humidity; Battery = r.Battery ?? Battery;
        Merge([new Sample(r.Time, r.Co2, r.Temp, r.Humidity)]);
    }

    /// Adds cloud samples that are not there yet: one within 30 s of a stored sample is a duplicate.
    public void Merge(List<Sample> samples)
    {
        var times = history.Select(s => s.Time).ToList();
        var fresh = samples.Where(s => s.Time >= DateTime.Now.AddDays(-Store.Days)).Where(s =>
        {
            var i = times.BinarySearch(s.Time);
            if (i >= 0) return false;
            i = ~i;
            var near = TimeSpan.FromSeconds(30);
            return !(i < times.Count && times[i] - s.Time < near || i > 0 && s.Time - times[i - 1] < near);
        }).OrderBy(s => s.Time).ToList();
        if (fresh.Count == 0) return;
        history.AddRange(fresh);
        history.Sort((a, b) => a.Time.CompareTo(b.Time));
        persist?.Invoke(fresh);
    }

    /// Once a minute moves Bluetooth readings into the history. Returns true when it is time to redraw.
    public bool Flush()
    {
        var now = DateTime.Now;
        if (now - _lastFlush < TimeSpan.FromMinutes(1)) return false;
        _lastFlush = now;
        history.RemoveAll(s => s.Time < now.AddDays(-Store.Days));
        if (_newCo2 || _newTemp) Save(new Sample(now, _newCo2 ? Co2 : null, _newTemp ? Temp : null, _newTemp ? Humidity : null));
        _newCo2 = _newTemp = false;
        return true;
    }
    void Save(Sample s) { history.Add(s); persist?.Invoke([s]); }

    public bool TooHumid => Fresh && settings.MaxHumidity > 0 && Humidity >= settings.MaxHumidity;
    public bool TooHot => Fresh && settings.MaxTemp > 0 && Temp >= settings.MaxTemp;

    /// Alerts that are due right now.
    public IEnumerable<(string Title, string Text)> Alerts()
    {
        var now = DateTime.Now;
        var t = Strings.Current;
        if (_co2Alarm.Check(settings.Alerts && Level == Level.Bad, now)) yield return ($"CO₂ {Co2} ppm", t.AlertStuffy);
        if (_humidAlarm.Check(TooHumid, now)) yield return ($"{t.Humidity} {Humidity:0} %", t.AlertHumid);
        if (_hotAlarm.Check(TooHot, now)) yield return ($"{t.Temperature} {Temp:0.0} °C", t.AlertHot);
    }
}

namespace QingpingWidget;

/// Fires when the condition holds for 2 minutes, at most once per repeat.
public class Alarm(TimeSpan repeat)
{
    DateTime _since, _last;
    public bool Check(bool on, DateTime now)
    {
        if (!on) { _since = default; return false; }
        if (_since == default) _since = now;
        if (now - _since < TimeSpan.FromMinutes(2) || now - _last < repeat) return false;
        _last = now;
        return true;
    }
}

public record DayStats(double Average, double Max, TimeSpan Above)
{
    /// CO2 summary of a day, weighted by time because samples are uneven (every minute or every 20).
    public static DayStats? For(IEnumerable<Sample> history, DateTime day, int limit, DateTime now)
    {
        var end = day.AddDays(1) < now ? day.AddDays(1) : now;
        var p = history.Where(s => s.Co2 != null && s.Time >= day && s.Time < end).ToList();
        double seconds = 0, sum = 0, above = 0;
        for (var i = 0; i < p.Count; i++)
        {
            // a sample before a long gap counts for 30 minutes at most
            var dt = Math.Min(((i + 1 < p.Count ? p[i + 1].Time : end) - p[i].Time).TotalSeconds, 1800);
            seconds += dt; sum += dt * p[i].Co2!.Value;
            if (p[i].Co2 >= limit) above += dt;
        }
        return seconds > 0 ? new(sum / seconds, p.Max(s => s.Co2!.Value), TimeSpan.FromSeconds(above)) : null;
    }
}

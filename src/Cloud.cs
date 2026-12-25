using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace QingpingWidget;

public record CloudReading(string Mac, DateTime Time, double? Temp, double? Humidity, int? Co2, int? Battery, TimeSpan ReportInterval, bool Offline);

/// Official Qingping API (developer.qingping.co): the same cloud the phone app uses.
public sealed class CloudClient(string key, string secret, string? testUrl = null)
{
    static readonly HttpClient Http = new(new HttpClientHandler { AutomaticDecompression = DecompressionMethods.All }) { Timeout = TimeSpan.FromSeconds(20) };
    readonly string _oauth = testUrl ?? "https://oauth.cleargrass.com", _api = testUrl ?? "https://apis.cleargrass.com";
    string? _token;
    DateTime _expires;

    async Task<string> Token()
    {
        if (_token != null && DateTime.UtcNow < _expires) return _token;
        using var req = new HttpRequestMessage(HttpMethod.Post, _oauth + "/oauth2/token");
        req.Headers.Authorization = new AuthenticationHeaderValue("Basic", Convert.ToBase64String(Encoding.UTF8.GetBytes($"{key}:{secret}")));
        req.Content = new FormUrlEncodedContent(new Dictionary<string, string> { ["grant_type"] = "client_credentials", ["scope"] = "device_full_access" });
        using var resp = await Http.SendAsync(req);
        if (resp.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.BadRequest or HttpStatusCode.Forbidden)
            throw new InvalidOperationException(Strings.Current.BadKeys);
        resp.EnsureSuccessStatusCode();
        using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync());
        var life = doc.RootElement.TryGetProperty("expires_in", out var x) && x.TryGetInt32(out var s) ? s : 3600;
        _expires = DateTime.UtcNow.AddSeconds(Math.Max(60, life - 300));
        return _token = doc.RootElement.GetProperty("access_token").GetString()!;
    }

    /// Latest reading of the sensor with this address (learned over Bluetooth) or of the first one that measures CO2.
    public async Task<CloudReading> Read(string? mac)
    {
        var all = ParseDevices(await Call(HttpMethod.Get, "/devices", "offset=0&limit=50"));
        var want = mac?.Replace(":", "");
        return all.FirstOrDefault(d => d.Mac.Equals(want, StringComparison.OrdinalIgnoreCase))
            ?? all.FirstOrDefault(d => d.Co2 != null)
            ?? throw new InvalidOperationException(Strings.Current.NoSensor);
    }

    /// Measurements, including those made while the computer was off.
    public async Task<List<Sample>> History(string mac, DateTime from)
    {
        const int page = 200;
        var list = new List<Sample>();
        long start = new DateTimeOffset(from).ToUnixTimeSeconds(), end = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        for (var offset = 0; ; offset += page)
        {
            using var doc = JsonDocument.Parse(await Call(HttpMethod.Get, "/devices/data", $"mac={mac}&start_time={start}&end_time={end}&offset={offset}&limit={page}"));
            if (!doc.RootElement.TryGetProperty("data", out var data) || data.ValueKind != JsonValueKind.Array) return list;
            foreach (var d in data.EnumerateArray())
                if (Value(d, "timestamp") is { } ts)
                    list.Add(new Sample(Local(ts), Value(d, "co2"), Value(d, "temperature"), Value(d, "humidity")));
            if (data.GetArrayLength() == 0 || !doc.RootElement.TryGetProperty("total", out var total) || offset + page >= total.GetInt32()) return list;
        }
    }

    /// How often the sensor uploads. It measures at least every 20 minutes; the API wants the upload interval to be a multiple of that.
    public Task SetInterval(string mac, int seconds) => Call(HttpMethod.Put, "/devices/settings", "", new()
    {
        ["mac"] = new[] { mac }, ["report_interval"] = seconds, ["collect_interval"] = seconds switch { <= 1200 => seconds, 1800 => 900, _ => 1200 },
    });

    async Task<string> Call(HttpMethod method, string path, string query, Dictionary<string, object>? body = null)
    {
        for (var attempt = 0; ; attempt++)
        {
            var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();   // required in every request
            using var req = new HttpRequestMessage(method, $"{_api}/v1/apis{path}" + (body is null ? $"?{query}&timestamp={now}" : ""));
            if (body != null)
            {
                body["timestamp"] = now;
                req.Content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json");
            }
            req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", await Token());
            using var resp = await Http.SendAsync(req);
            if (resp.StatusCode == HttpStatusCode.Unauthorized && attempt == 0) { _token = null; continue; }
            resp.EnsureSuccessStatusCode();
            return await resp.Content.ReadAsStringAsync();
        }
    }

    static DateTime Local(double unix) => DateTimeOffset.FromUnixTimeSeconds((long)unix).LocalDateTime;

    static List<CloudReading> ParseDevices(string json)
    {
        using var doc = JsonDocument.Parse(json);
        var list = new List<CloudReading>();
        if (!doc.RootElement.TryGetProperty("devices", out var devices) || devices.ValueKind != JsonValueKind.Array) return list;
        foreach (var d in devices.EnumerateArray())
        {
            if (!d.TryGetProperty("info", out var info) || !d.TryGetProperty("data", out var data) || data.ValueKind != JsonValueKind.Object) continue;
            if (!info.TryGetProperty("mac", out var m) || Value(data, "timestamp") is not { } ts) continue;
            double sec = info.TryGetProperty("setting", out var set) && set.ValueKind == JsonValueKind.Object
                && set.TryGetProperty("report_interval", out var ri) && ri.TryGetDouble(out var v) && v > 0 ? v : 3600;
            var offline = info.TryGetProperty("status", out var st) && st.ValueKind == JsonValueKind.Object && st.TryGetProperty("offline", out var off) && off.ValueKind == JsonValueKind.True;
            list.Add(new CloudReading(m.GetString() ?? "", Local(ts),
                Value(data, "temperature"), Value(data, "humidity"), (int?)Value(data, "co2"), (int?)Value(data, "battery"), TimeSpan.FromSeconds(sec), offline));
        }
        return list;
    }

    static double? Value(JsonElement data, string name)
    {
        if (!data.TryGetProperty(name, out var e) || e.ValueKind != JsonValueKind.Object) return null;
        // status 1 is a sensor error, 2 is warming up; for the battery it is the charging state
        if (name is not ("battery" or "timestamp") && e.TryGetProperty("status", out var s) && s.TryGetInt32(out var st) && st != 0) return null;
        return e.TryGetProperty("value", out var v) && v.TryGetDouble(out var r) ? r : null;
    }
}

using System.Buffers.Binary;
using System.Runtime.InteropServices.WindowsRuntime;
using Windows.Devices.Bluetooth.Advertisement;

namespace QingpingWidget;

/// One Bluetooth message: CO2 and temperature arrive in different packets.
public record Reading(string Mac, double? Temp, double? Humidity, int? Co2, int? Battery);

public static class Parser
{
    /// data is the service data of UUID 0xFDCD: [flags][type][6 bytes of MAC reversed][TLV...]
    public static Reading? Parse(ReadOnlySpan<byte> data)
    {
        // 0x33 and 0x5D are variants of CGP22C (CO2 & Temp & RH Monitor)
        if (data.Length < 10 || data[1] is not (0x33 or 0x5D)) return null;
        var mac = string.Join(":", data.Slice(2, 6).ToArray().Reverse().Select(b => b.ToString("X2")));
        double? temp = null, rh = null; int? co2 = null, bat = null;
        for (var p = 8; p + 2 <= data.Length;)
        {
            int id = data[p], len = data[p + 1];
            p += 2;
            if (p + len > data.Length) break;
            var x = data.Slice(p, len);
            p += len;
            if (id == 0x01 && len == 4)
            {
                var t = BinaryPrimitives.ReadInt16LittleEndian(x) / 10.0;
                var h = BinaryPrimitives.ReadUInt16LittleEndian(x[2..]) / 10.0;
                if (t is > -40 and < 85 && h is >= 0 and <= 100) { temp = t; rh = h; }
            }
            else if (id == 0x02 && len == 1)
            {
                if (x[0] == 0xFF) bat = 100; // on mains power
                else if (x[0] <= 100) bat = x[0];
            }
            else if (id == 0x13 && len == 2)
            {
                int c = BinaryPrimitives.ReadUInt16LittleEndian(x);
                if (c is >= 100 and <= 9999) co2 = c; // 0 is sent while warming up
            }
        }
        return temp is null && co2 is null && bat is null ? null : new Reading(mac, temp, rh, co2, bat);
    }
}

public sealed class SensorListener : IDisposable
{
    BluetoothLEAdvertisementWatcher? _watcher;

    public event Action<Reading>? Received;
    public string? Error { get; private set; }

    /// Called periodically: restarts listening after Bluetooth was turned off.
    public void EnsureRunning()
    {
        if (_watcher?.Status is BluetoothLEAdvertisementWatcherStatus.Started) { Error = null; return; }
        Dispose();
        try
        {
            var w = new BluetoothLEAdvertisementWatcher { ScanningMode = BluetoothLEScanningMode.Active };
            // Windows drops all other devices itself: listening costs almost no CPU
            w.AdvertisementFilter.BytePatterns.Add(new(0x16, 0, new byte[] { 0xCD, 0xFD }.AsBuffer()));
            w.Received += OnReceived;
            w.Stopped += (_, e) => Error = e.Error.ToString();
            _watcher = w;
            w.Start();
        }
        catch (Exception ex) { Dispose(); Error = ex.Message; }
    }

    void OnReceived(BluetoothLEAdvertisementWatcher s, BluetoothLEAdvertisementReceivedEventArgs e)
    {
        foreach (var section in e.Advertisement.GetSectionsByType(0x16))
        {
            var raw = section.Data.ToArray();
            if (raw.Length < 2 || raw[0] != 0xCD || raw[1] != 0xFD) continue;
            Error = null;
            if (Parser.Parse(raw.AsSpan(2)) is { } r) Received?.Invoke(r);
        }
    }

    public void Dispose()
    {
        if (_watcher is null) return;
        _watcher.Received -= OnReceived;
        try { _watcher.Stop(); } catch { }
        _watcher = null;
    }
}

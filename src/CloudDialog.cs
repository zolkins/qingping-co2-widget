using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;

namespace QingpingWidget;

public class CloudDialog : Window
{
    readonly TextBox _key = new() { Padding = new Thickness(5), Margin = new Thickness(0, 3, 0, 10) };
    readonly PasswordBox _secret = new() { Padding = new Thickness(5), Margin = new Thickness(0, 3, 0, 10) };
    readonly TextBlock _status = new() { TextWrapping = TextWrapping.Wrap, MinHeight = 36 };
    readonly Button _ok = new() { Content = Strings.Current.CheckAndSave, Padding = new Thickness(14, 6, 14, 6), IsDefault = true };

    public CloudDialog(Settings settings)
    {
        var t = Strings.Current;
        Title = t.DialogTitle; Width = 430; SizeToContent = SizeToContent.Height;
        ResizeMode = ResizeMode.NoResize; WindowStartupLocation = WindowStartupLocation.CenterScreen; Topmost = true;
        _key.Text = settings.CloudKey ?? "";
        var site = new Button { Content = t.OpenSite, Padding = new Thickness(10, 6, 10, 6), Margin = new Thickness(0, 8, 0, 12), HorizontalAlignment = HorizontalAlignment.Left };
        site.Click += (_, _) => Process.Start(new ProcessStartInfo("https://developer.qingping.co/personal/permissionApply") { UseShellExecute = true });
        _ok.Click += async (_, _) =>
        {
            string k = _key.Text.Trim(), s = _secret.Password.Trim();
            if (k == "" || s == "") { _status.Text = t.FillBoth; return; }
            _ok.IsEnabled = false; _status.Text = t.Checking;
            try
            {
                await new CloudClient(k, s).Read(settings.Mac);
                if (!IsVisible) return;             // closed before the check finished
                settings.CloudKey = k; settings.SetSecret(s); settings.Save();
                DialogResult = true;
            }
            catch (Exception ex) { _status.Text = ex.Message; }
            finally { _ok.IsEnabled = true; }
        };
        var p = new StackPanel { Margin = new Thickness(18) };
        p.Children.Add(new TextBlock { TextWrapping = TextWrapping.Wrap, Text = t.DialogHelp });
        p.Children.Add(site);
        p.Children.Add(new TextBlock { Text = "App Key" }); p.Children.Add(_key);
        p.Children.Add(new TextBlock { Text = "App Secret" }); p.Children.Add(_secret);
        p.Children.Add(_status); p.Children.Add(_ok);
        Content = p;

        var c = Theme.Current(settings);
        Background = Theme.Brush(c.Bg); Foreground = Theme.Brush(c.Text);
        foreach (var box in new Control[] { _key, _secret, site, _ok })
            (box.Background, box.Foreground, box.BorderBrush) = (Theme.Brush(c.Hover), Theme.Brush(c.Text), Theme.Brush(c.Line));
        _key.CaretBrush = _secret.CaretBrush = Foreground;
        SourceInitialized += (_, _) => Native.DarkTitleBar(new System.Windows.Interop.WindowInteropHelper(this).Handle, !c.Light);
    }
}

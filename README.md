<div align="center">

<img src="docs/icon.png" width="64" alt="">

# Qingping CO₂ Widget

**See the air in your room without picking up the phone.**<br>
A light Windows desktop and taskbar widget for the Qingping CO₂ & Temp & RH Monitor (CGP22C).

[![Release](https://img.shields.io/github/v/release/zolkins/qingping-co2-widget)](https://github.com/zolkins/qingping-co2-widget/releases/latest)
[![Build](https://github.com/zolkins/qingping-co2-widget/actions/workflows/build.yml/badge.svg)](https://github.com/zolkins/qingping-co2-widget/actions/workflows/build.yml)
[![License: MIT](https://img.shields.io/github/license/zolkins/qingping-co2-widget)](LICENSE)

[**Download**](https://github.com/zolkins/qingping-co2-widget/releases/latest/download/QingpingWidget-Setup.exe) · [Setup](#getting-started) · [Report a bug](https://github.com/zolkins/qingping-co2-widget/issues/new/choose)

<img src="docs/hero.png" alt="The widget on a Windows desktop: ring view, full view with a chart, light theme, and a row on the taskbar">

</div>

## Features

- **All readings at a glance:** CO₂, temperature, humidity and battery. The dot is green, yellow or red depending on CO₂
- **Lives on the taskbar:** click to expand, click elsewhere or press <kbd>Esc</kbd> to collapse
- **History:** 1 hour, 6 hours, 24 hours or 7 days, plus a daily summary. Also saved as CSV
- **Alerts** for stuffy air, high humidity and heat, with your own limits
- **Bluetooth and Wi-Fi:** Bluetooth needs no pairing, Wi-Fi goes through the official Qingping API
- **Stays out of the way:** about 0.1% of one CPU core, hides in full-screen games and video
- **Five languages:** English, 中文, Tiếng Việt, Українська, руцкий

## Looks

### Four views

<img src="docs/views.png" alt="Four views: full with a chart, without the chart, ring, and row">

### Six themes

<img src="docs/themes.png" alt="Six themes: dark, black, midnight, forest, light and sand">

The widget can also follow the light or dark mode of Windows.

### Any transparency

<img src="docs/transparency.png" width="640" alt="The same widget with a solid and with a fully transparent background">

### Everything in one menu

<img src="docs/menu.png" alt="Right-click menu with its submenus: view, theme, transparency, alerts, sensor, behaviour and language">

## Getting started

**You need** Windows 10 version 2004 or newer, 64-bit. No administrator rights, nothing else to install.

1. Download [QingpingWidget-Setup.exe](https://github.com/zolkins/qingping-co2-widget/releases/latest/download/QingpingWidget-Setup.exe) and run it.
2. Keep the sensor near the PC with Bluetooth on. The first reading can take a few minutes, because the sensor transmits in short bursts.
3. Right-click the widget for settings. Drag it anywhere, including the taskbar.

> [!NOTE]
> The installer is not signed, so SmartScreen may warn about an unknown publisher: **More info → Run anyway**.

<details>
<summary><b>Get data over Wi-Fi</b>: works at any distance and fills in the time the PC was off</summary>

1. Add the sensor to the Qingping phone app.
2. Sign in to [developer.qingping.co](https://developer.qingping.co/personal/permissionApply) with the same account and copy the App Key and App Secret.
3. Right-click the widget → **Sensor** → **Qingping keys…**

The sensor uploads once an hour by default. **Sensor → Send data** changes that; more often uses more battery.

</details>

<details>
<summary><b>Mouse shortcuts</b></summary>

| Action | Result |
| --- | --- |
| Click the small view | Expand |
| Double-click the full view | Collapse |
| Click CO₂, temperature or humidity | Show it on the chart |
| Click the chart title | Change the period |
| <kbd>Ctrl</kbd> + wheel | Background transparency |
| <kbd>Ctrl</kbd> + <kbd>Shift</kbd> + wheel | Transparency of the whole widget |

</details>

<details>
<summary><b>Verify the download</b></summary>

[GitHub Actions](.github/workflows/build.yml) builds every release from the code in this repository. Check it with the [GitHub CLI](https://cli.github.com):

```powershell
gh attestation verify QingpingWidget-Setup.exe --repo zolkins/qingping-co2-widget
```

</details>

## Privacy

- No telemetry. The widget talks only to the sensor and, if you enter keys, to the Qingping cloud.
- Settings and history stay in `%LOCALAPPDATA%\QingpingWidget`. The App Secret is encrypted for your Windows user.
- Uninstalling keeps that folder so that your history is not lost. Delete it by hand if you do not need it.

## Contributing

Bug reports, fixes and better translations are welcome: see [CONTRIBUTING.md](CONTRIBUTING.md).
Please report vulnerabilities privately, as described in [SECURITY.md](SECURITY.md).

To build it, install the .NET 10 SDK and [Inno Setup](https://jrsoftware.org/isinfo.php) 6.5 or newer, then run `./build.ps1`.

## Political notice

The author is against Russia's war in Ukraine, and the program says so in two ways:

- Russian is listed as «руцкий». This is deliberate.
- While that language is selected on a PC set up for Russia, the browser opens the
  [UN News page about Ukraine](https://news.un.org/ru/tags/ukraina) every time the widget starts, including the start with
  Windows, and when the language is picked. Choosing any other language stops it.

## License

[MIT](LICENSE). Not affiliated with Qingping. The Chinese and Vietnamese installer texts come from [Inno Setup](https://github.com/jrsoftware/issrc).

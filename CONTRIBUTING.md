# Contributing

- **Bugs and ideas:** open an [issue](https://github.com/zolkins/qingping-co2-widget/issues). Never post your App Key or App Secret.
- **Translations:** every text is one line in [src/Strings.cs](src/Strings.cs) with all languages side by side. Fix the line and open a pull request.
- **Code:** for anything bigger than a small fix, please open an issue first.

## Before a pull request

```powershell
dotnet run --project tests          # logic
dotnet run --project tests -- ui    # window on the real taskbar, if you changed it
```

Snapshots with sample data, without a sensor:

```powershell
dotnet run --project src -- --shot full.png lang=en theme=dark view=full   # view: full, mid, ring, row
dotnet run --project src -- --shot menu.png menu
```

Set `QINGPING_DIR` to another folder to keep your real settings untouched while testing.

## Release

1. Set `Version` in `src/QingpingWidget.csproj` and add a section to `CHANGELOG.md`.
2. Push a tag such as `v1.1.0`. GitHub Actions tests, builds, attests and publishes the installer.

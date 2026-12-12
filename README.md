# tka-AudioSwitcher

A portable tray app for Windows 11 x64 that switches the default speaker and microphone with one click. It also handles favorites, a priority order, custom device names, level meters and volume.

**[Download the latest Windows x64 release](https://github.com/7081k472/tka-AudioSwitcher/releases/latest)**

## Screenshots

![Popup with speakers and microphone, favorites and level meters](Source/Manual/Published/images/devices-english.png)

<details>
<summary>Settings</summary>

![Settings window with color scheme, appearance, spacing, language and switching options](Source/Manual/Published/images/settings-english.png)

</details>

The screenshots show sample devices.

## Features

- Click the tray icon, then click a device to make it the Windows default. The communications device can follow it.
- Star favorites and order them. If you turn on automatic use, a higher favorite takes over when it connects.
- Rename devices, mute them, set the volume and see live level meters.
- Optionally undo microphone mutes made by other apps.
- Two color schemes in light, dark or the Windows setting. Normal or compact spacing.
- Seven languages: German, English, Spanish, French, Portuguese, Chinese and Japanese. The offline manual and the changelog are in each language.

## Run

Extract the ZIP to a writable folder and run `Portable/tka-AudioSwitcher.exe`. Nothing is installed and no administrator rights are needed. The app bundles the .NET runtime. Your settings are saved in `tka-AudioSwitcher.json` next to the EXE.

The executable is not code-signed. Windows SmartScreen may ask once before it runs. Compare the `.sha256` file of the release if in doubt.

## Updates

**Check for updates** sits next to the version number at the bottom right of the popup. When a newer release exists, the button shows **Update to v…**. One click then:

1. downloads the `-Update.zip` asset;
2. checks it against the SHA-256 digest that GitHub publishes;
3. lets the app exit normally;
4. replaces only the program files;
5. starts the app again.

Your settings, log and startup shortcut stay as they are. If the update fails, the previous files are put back.

The app checks automatically at most once a day, when the popup opens. You can turn this off under Settings › Startup and data. The check is the app's only network connection. It sends no personal data.

## Build from source

On Windows x64, open PowerShell 7 and run `pwsh -NoProfile -File ./Build.ps1`. If the pinned .NET SDK is missing, the build downloads it and checks its SHA-512 first. The build then publishes a self-contained executable to `artifacts/Portable`.

`--verify <folder>` runs the built-in self-test with synthetic devices. It writes `verification.json` and screenshots to that folder.

## License

The app is under the MIT license, see [LICENSE](LICENSE). [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md) covers the bundled .NET runtime. This is an independent implementation and contains no code or images from other audio switcher products.

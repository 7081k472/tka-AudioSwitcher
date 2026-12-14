# tka-AudioSwitcher

A tray app for Windows 11 x64 that switches the default speaker and microphone with one click. It also handles favorites, a priority order, custom device names, level meters and volume.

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

## Install or run portable

The release page has two downloads. Both bundle the .NET runtime and need no administrator rights.

- **Installer** (`…-Setup-x64.exe`): installs for the current user to `%LOCALAPPDATA%\Programs\tka-AudioSwitcher` and adds a Start menu entry (optionally a desktop icon). Uninstall it in Windows Settings › Apps. If the app is running, Setup asks you to exit it first.
- **Portable** (`…-Portable-x64.zip`): extract it to a writable folder and run `Portable/tka-AudioSwitcher.exe`. Nothing is installed.

Your settings are saved in `tka-AudioSwitcher.json` next to the EXE. Reinstalling, updating and uninstalling keep this file.

Installer and executable are not code-signed. Windows SmartScreen may ask once before they run. If in doubt, compare the file with the SHA-256 that GitHub shows next to each download.

## Updates

**Check for updates** sits next to the version number at the bottom right of the popup. When a newer release exists, the button shows **Update to v…**. One click then:

1. downloads the `-Portable-x64.zip` of the new release;
2. checks it against the SHA-256 digest that GitHub publishes;
3. lets the app exit normally;
4. replaces only the program files;
5. starts the app again.

Your settings, log and startup shortcut stay as they are. If the update fails, the previous files are put back.

The app checks automatically at most once a day, when the popup opens. You can turn this off under Settings › Startup and data. The check is the app's only network connection. It sends no personal data.

## Build from source

On Windows x64, open PowerShell 7 and run `pwsh -NoProfile -File ./Build.ps1`. If the pinned .NET SDK is missing, the build downloads it and checks its SHA-512 first. The build then publishes a self-contained executable to `artifacts/Portable`.

The installer is built from that Portable folder with [Inno Setup 7](https://jrsoftware.org/isinfo.php): `ISCC.exe /DAppVersion=<version> /DPortableDir=<Portable folder> Source/Installer/tka-AudioSwitcher.iss`.

`--verify <folder>` runs the built-in self-test with synthetic devices. It writes `verification.json` and screenshots to that folder.

## Privacy

The app works offline. Its only network connection is the update check, which asks GitHub for the latest release, at most once a day or when you click **Check for updates**. No account, telemetry, advertising or personal data is sent anywhere, and settings stay on your PC.

## Code signing policy

Free code signing provided by [SignPath.io](https://about.signpath.io), certificate by [SignPath Foundation](https://signpath.org).

Code signing for tka-AudioSwitcher has been applied for with SignPath Foundation; until it is approved, the downloads are not code-signed. Once it is, only the installer and the program files built from this repository by GitHub Actions are signed, and every release signing is approved manually.

- **Committers and reviewers:** [7081k472](https://github.com/7081k472)
- **Approvers:** [7081k472](https://github.com/7081k472) (owner)
- **Privacy:** tka-AudioSwitcher transfers no information to other networked systems except as described under [Privacy](#privacy).

## License

The app is under the MIT license, see [LICENSE](LICENSE). [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md) covers the bundled .NET runtime. This is an independent implementation and contains no code or images from other audio switcher products.

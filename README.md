<h1><img src="Source/AudioSwitcher/Assets/App-classic.svg" width="40" height="40" alt="" align="top"> tka-AudioSwitcher</h1>

A tray app for Windows 11 that switches the default speaker and microphone with one click.

[![Latest release](https://img.shields.io/github/v/release/7081k472/tka-AudioSwitcher?label=release)](https://github.com/7081k472/tka-AudioSwitcher/releases/latest)
![Platform: Windows 11 x64](https://img.shields.io/badge/platform-Windows%2011%20x64-0078D4)
[![License: MIT](https://img.shields.io/badge/license-MIT-green)](LICENSE)

![The popup: speakers and microphones with favorites, level meters and volume](Source/Manual/Published/images/devices-english.png)

*The popup in the default light theme. All pictures show sample devices.*

## Download

Get both files from the [latest release](https://github.com/7081k472/tka-AudioSwitcher/releases/latest):

| File | |
|---|---|
| **`tka-AudioSwitcher-v<version>-Setup-x64.exe`** (recommended) | Installs to `C:\Program Files\tka-AudioSwitcher` for all users. Windows asks once for administrator rights; you can pick another folder. Adds a Start menu entry and, if you like, a desktop icon. Uninstall in Windows Settings › Apps. |
| **`tka-AudioSwitcher-v<version>-Portable-x64.zip`** | Extract to a writable folder and run `Portable\tka-AudioSwitcher.exe`. Nothing is installed. |

**System requirements:** Windows 11 x64. The .NET runtime is included, so nothing else needs to be installed. Setup and the app are available in English, German, Spanish, French, Portuguese, Chinese and Japanese.

Installer and program are not code-signed. Windows SmartScreen may ask once before they run (*More info › Run anyway*). GitHub shows the SHA-256 checksum of each file on the release page.

## Features

### Switch with one click

Click the tray icon and then a device: it becomes the Windows default for media and, if you like, for communications too. Speakers and microphones are listed separately, each with a live level meter, mute and volume. Right-click the tray icon for the settings, the manual, **Check for updates** and **Exit app**.

### Favorites and automatic order

Star the devices you use and drag them into your order. With **Use favorites automatically by order** turned on, a favorite higher in the list takes over as soon as it connects, for example a headset. If the active device disconnects, the top connected favorite is used. Every automatic switch is listed with its reason under **Recent automatic actions** in the settings.

### Microphone mute guard

Some apps (and headset buttons) mute the microphone for every app at once. The optional guard undoes such mutes immediately and restores the volume. A mute you set in the AudioSwitcher stays.

### Your look, your language

Two color schemes, light, dark or the Windows setting, normal or compact spacing, larger text and custom device names. The interface, the offline manual and the changelog are available in seven languages.

## Screenshots

| | |
|---|---|
| ![Settings with color scheme, appearance, spacing, language and switching options](Source/Manual/Published/images/settings-english.png) | ![The popup in the dark theme](Source/Manual/Published/images/devices-english-dark.png) |
| Settings: appearance, switching, automation and updates | Dark theme |
| ![Settings in the dark theme](Source/Manual/Published/images/settings-english-dark.png) | ![The popup with compact spacing](Source/Manual/Published/images/devices-english-compact.png) |
| Settings in the dark theme | Compact spacing |
| ![The changelog window](Source/Manual/Published/images/changelog-english.png) | ![The built-in manual](Source/Manual/Published/images/manual-english.png) |
| Changelog (click the version number) | Built-in offline manual (logo button) |

## Updates

**Check for updates** sits next to the version number at the bottom of the popup and in the tray menu. When a newer release exists, the button shows **Update to v…**. One click shows what is new and then:

1. downloads the new release file: the portable copy downloads the Portable ZIP, the installed copy downloads the installer;
2. checks it against the SHA-256 checksum that GitHub publishes, and refuses a broken or foreign file;
3. lets the app exit normally, replaces only the program files and the manual, and starts the app again.

The update goes straight from any older version to the newest one. Settings, favorites, names, the log and the startup shortcut are kept. If something fails, the previous version stays.

## Privacy

- The app works offline. Its only network connection is the update check, which asks GitHub for the latest version. It runs at most once a day when the popup opens, or when you click **Check for updates**, and you can turn it off under Settings › Startup and data.
- No account, telemetry, advertising or personal data is sent anywhere.
- Settings and the log stay on your PC. The portable copy keeps them next to the EXE (`tka-AudioSwitcher.json`, `tka-AudioSwitcher.log`). The installed copy keeps them in `%LOCALAPPDATA%\tka-AudioSwitcher`.
- The app changes audio settings only when you click something, or when you have turned on one of the automatic options.

## Build from source

On Windows x64, open PowerShell 7 in `Source` and run:

```powershell
pwsh -NoProfile -File .\Build-FromSource.ps1 -Verify
```

If the pinned .NET SDK is missing, the script first downloads it into `Source\.tools` and checks its official SHA-512. It then publishes a self-contained executable to `Source\out\Portable` and, with `-Verify`, runs the built-in self-test with synthetic devices.

The installer is built from a Portable folder with [Inno Setup 7](https://jrsoftware.org/isinfo.php):

```powershell
ISCC.exe /DAppVersion=<version> /DPortableDir=<Portable folder> Installer\tka-AudioSwitcher.iss
```

## License

MIT, see [LICENSE](LICENSE). [Source/THIRD-PARTY-NOTICES.md](Source/THIRD-PARTY-NOTICES.md) covers the bundled .NET runtime. This is an independent implementation and contains no code or images from other audio switcher products.

[Changelog](Source/CHANGELOG.en.txt) · [Manual (English)](Source/Manual/Published/index.html)

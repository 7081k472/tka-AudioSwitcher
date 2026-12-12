# Third-party notices

The self-contained Windows executable bundles the Microsoft .NET runtime and the Windows Desktop runtime (WPF, Windows Forms). Both are under the MIT license. Every release ZIP carries the license and notice files in `Portable/Licenses`:

- `NET-LICENSE.txt` and `NET-THIRD-PARTY-NOTICES.txt` — Microsoft .NET runtime
- `WindowsDesktop-LICENSE.txt` — Windows Desktop runtime
- `AudioSwitcher-MIT.txt` — this app

The build copies these files from the official runtime packages, `microsoft.netcore.app.runtime.win-x64` and `microsoft.windowsdesktop.app.runtime.win-x64`, at the version pinned in `Source/BuildDependencies.json`.

The app uses the Windows system fonts and ships no font files. It loads no web fonts, CDNs or other online resources.

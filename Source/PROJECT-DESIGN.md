# tka-AudioSwitcher design profile

Windows x64, WPF on .NET 10. Design basis: tka App-Designspezifikation 1.6.22 (`Design/tka/DESIGN-SPEC.md`; 1.6.2 plus the decisions below), built on tka Design Guidelines 1.3.0. Deviations: `EXCEPTIONS.md`.

## tka App-Designspezifikation 1.6.2 / 1.6.3 (v0.3.8.0, 07.12.2026)

- Tokens 1.6.1 (23 roles, 8 grey steps per mode, one base color per scheme: A `#026FA9`, B `#3E7273`). Removed roles were replaced: text-secondary → text-muted, border-subtle → bg-active, border-strong → border-default.
- Tool states are fixed grey steps (ToolGroup = bg-elevated, ToolHover = bg-active, ToolPressed = border-default); only the header uses alpha (HeaderGroup 7 %, HeaderHover 14 %, HeaderPressed 26 % of header-text).
- Default scheme A · Orange / Blue (missing or invalid values → A; a saved choice is kept), listed first with "(Standard)". The header is neutral in A and B (header-bg = bg-surface, line border-default); the former orange header and its exception are gone.
- All controls 30 high (Height and MinHeight, vertical padding 0); header tools 28 × 26 inside the 30 bar. Drop-downs "D1": ToolGroup surface without border, hover ToolHover, open border accent (EX-13). Changelog version header in `accent`.
- Title bars of manual, changelog and dialogs show only the program name, flush left (WTNCA_NODRAWICON | WTNCA_NOSYSMENU); one logo per window.
- Design review 07.12.2026 (user decisions, proposals rendered from the real app):
  - Layout proposal 2: flat sections with a dividing line (no cards), device rows as ghost rows (active row tinted), peak meter as a 24-segment line in the base color (`action-primary`, top two segments `attention`, held peak `text-muted`), no box.
  - Logo (since 0.3.11.0, "icon proposal 2" from the user template, spec 1.6.10 9.13): speaker as one path with a trapezoid cone in the base color plus two vertical sound bars (rects, radius 6, the outer one taller) as the one accent, no background, filling the width (A `#026FA9` + `#D9530F`, B `#3E7273` + `#92601F`). Before: logo 3 with bracket wave. Master SVG `AudioSwitcher/Assets/App-<variant>.svg`; `Release/Export-Icons.ps1` renders `rect` and `path` (absolute M/L/H/V/C/Z) into ICO 16–256 with alpha and the 128 PNG. The in-app logo is drawn from the SVG.
- Function icons (since spec 1.6.21, v0.3.14.0): the 73 tka outline icons in `Design/tka/icons`, filled variants in `Design/tka/icons/filled`, used only for switched-on toggles (pin when kept open, mute when muted), chosen rows (active device) and set favorites (star). The former app supplement set `Design/app-icons` is retired. Icons are drawn on their 24 artboard (no bounding-box normalization).
- Spec 1.6.21 / 1.6.22 (v0.3.14.0): one UI font (Segoe UI Variable Text) in 20/14/12, weights 400/600, no capitals or tracking, build identity in the UI font (BuildButton 24 high, grey ToolHover on hover); "Abstände" Normal/Kompakt after scheme and appearance; header logo hover = grey HeaderHover surface like the header tools, no frame, ring only on keyboard focus (1.6.22, 9.11).
- Languages (user decision 2026-12-12): German (default), English, Spanish, French, Portuguese, Chinese (Simplified), Japanese for interface, tray, messages, manual and changelog. Code keeps T(de, en); `Strings.json` (embedded) holds es/fr/pt/zh/ja keyed by the English text; a missing entry falls back to English and fails the self-test. Manual sources `Manual/<lang>.html` (published as `index.html` for English, `index-<lang>.html` otherwise) with captures per language; `CHANGELOG.<lang>.txt`. Settings choice fields share one column that widens for longer translations.
- Spec 1.6.3 (written back from this review, package `tka-Design-Spec-v1.6.3-20261207.zip`): tray-popup rules 6.5, segment-line level meter, shared filled audio icons, transfer of existing logos 9.13 with tka-AudioSwitcher as reference, `success-muted` in appendix B.
- Spec 1.6.4 (v0.3.9.0, package `tka-Design-Spec-v1.6.4-20261207.zip`): settings without a changelog button (the build identity opens it), "Handbuch öffnen" next to "Reihenfolge zurücksetzen …"; "Letzte automatische Aktionen" as a collapsible group (ghost row 30 with capital title, count and chevron; collapsed by default, state until exit); favorite star 24 in its 30 button, rank number 11 bold.
- Spec 1.6.12 (v0.3.13.0, package `tka-Design-Spec-v1.6.12-20261208.zip`): manual captures are rendered at 2x (192 DPI); Build-Manual writes each `<img>` width/height in CSS px from the PNG DPI and the native viewer limits images to their DIP width with DownOnly/HighQuality, so pictures are never enlarged. Companion windows (settings, manual, changelog) are placed in `SourceInitialized` before they become visible (settings height measured first); after the first frame they only move if they would leave the work area. Disconnected rows and their stars use 55 % opacity; the favorite star uses `attention` (logo orange). Header logo margins give equal visible gaps (ink inset 16.5/256) to the top frame, header line and left frame. Embedded manual images now resolve (resource names keep the `images\` separator).
- Spec 1.6.11 (v0.3.12.0, package `tka-Design-Spec-v1.6.11-20261208.zip`): a mouse click on the header logo opens the manual; the LogoButton template has a transparent background because the logo image is not hit-testable (test: real hit-test at every popup button center). All manual screenshots use scheme A (light; dark example also A); `Build-Manual.ps1` copies only A captures and removes old B pictures; test checks the image list and that no capture contains a B color.
- Spec 1.6.10 (v0.3.11.0, package `tka-Design-Spec-v1.6.10-20261208.zip`, on top of 1.6.8 from tka-Scribe and 1.6.9 from tka-DiskMap): settings as a separate window beside the popup (live, Apply closes), active row accent/attention instead of green, new speaker logo "icon proposal 2" as a narrow exception to the rectangle rule, popup header 48 / logo 36 with bottom-aligned tools.
- Spec 1.6.6 (v0.3.10.0, package `tka-Design-Spec-v1.6.6-20261207.zip`, on top of 1.6.5 from tka-ClipTranslate): EXE default icon A (classic, `ApplicationIcon` = App-classic.ico); B (quiet) is a second icon group in the same EXE, added to the intermediate apphost after `_CreateAppHost` by `Release/Add-IconGroup.ps1` with a higher group ID, so Explorer shows A first and B is index 1 under shortcut properties → "Change Icon". Favorite star 26 (padding 2 in the 30 button); the rank number is drawn as glyph geometry whose ink bounds are centered on the star body (inner pentagon centroid 12 / 12.72 on the 24 grid), not on the bounding box.
- Tests: 23 palette roles, fixed tool steps, neutral header in all palettes, toolbar 30 with 28 × 26 buttons, standard buttons 30, borderless drop-down surface + focus ring, scheme A first/default, logo geometry/colors/no tile/contrast and ICO sizes with transparent corners.

## tka App-Designspezifikation 1.4.0 (v0.3.7.0, 06.12.2026; partly superseded by 1.6.x above)

- Theme (`Theme.cs`): every token as a DynamicResource; derived roles only as alpha steps (ToolGroup 5 %, ToolHover 9 %, ToolPressed 16 % of text-primary; HeaderGroup 7 % B / 20 % A, HeaderHover 14 %, HeaderPressed 26 % of header-text; HeaderInk = header-text in B, white in A; HeaderLine; Signal; OnAccent). Every window gets the DWM caption (dark flag, border, caption and text color, small corners) on load and on every scheme/mode change.
- Controls (`App.xaml`): soft standard buttons, primary, ghost/icon, header icon, logo and link buttons without outlines; one focus ring (2, accent; HeaderInk in the header; text-on-action on primary). Drop-down field 30 high with the shared chevron, menu bg-surface radius 8 with check mark rows; context menu, tooltip (bg-surface, line, radius 8, no shadow), scrollbar 12, switches for all settings (they apply immediately), text box, volume slider.
- Popup: header 48 / logo 36 with equal visible gaps top, bottom and left (compact 44 / 36), header tools in one HeaderGroup bar aligned to the bottom with 5 DIP above the header line; neutral header with line in A and B. Section titles in capitals with tracking. Device rows are ghost rows; the active device is a tinted row (accent = automatic / "by priority", attention = "manual choice"; since 0.3.11.0 no green); disconnected rows use text-muted. Build identity `v<Version> <date> <time> <zone>` in mono, bottom right, opens the changelog.
- Settings stay in the popup (user decision): sections Oberfläche, Gerätewechsel, Automatik, Letzte automatische Aktionen, Start und Daten, Gerätelisten und Hilfe; option rows with label (14 regular) left and drop-down right; explanation with default below every option; defaults marked "(Standard)".
- Changelog: `CHANGELOG.<lang>.txt` for all seven languages in the strict spec format (converted once from the former JSON history without shortening). New entries collect in `Release/next-changes.<lang>.txt`; `Build-Manual.ps1` writes the release block (replacing a block of the same version on rebuilds), `Build.ps1 -Complete` empties next-changes after publishing. Changelog window: title 20, card with version headers 14 SemiBold in the UI font, bullets 14 / line height 21, Close (primary, Esc).
- Manual: "Kurzvorstellung & Anleitung" restructured per spec 12.2 (start cards, table of contents, how it works with flow diagrams, quick start, window overview table, one chapter per function, settings, files, FAQ, advanced, terms, limits and privacy, changes). Native viewer renders cards, flow diagrams, tables, hint boxes, inline code and in-document links in the app theme; window ≈ 960 × 90 % with header "tka-AudioSwitcher · build identity" + Close.
- Tests (Verification): measured WCAG contrast of all approved pairs in all four palettes incl. header exception A, no outlined buttons, tinted tool groups without border, drop-down height/chevron/check rows, switches, scheme switch without mode/window loss, strict changelog format (and rejection of broken samples), manual build identity.

- Default classic/Orange-Blue (since 0.3.8.0; before quiet) and System. Classic and Light/Dark/System independently selectable and persisted before showing the app.
- All owned surface/text/focus roles originate from embedded `Design/tka/tokens/tka.tokens.json`. Since 0.3.7.0 drop-downs and menus are own themed controls (no native light ComboBox anymore); high-contrast resources take priority. All own controls are flat.
- 380 DIP base popup width, compact 40-DIP device rows, minimum 30-DIP buttons. Font scaling to 200% additionally follows Windows TextScaleFactor. Scrollable content and pinned footer. A long device name is available through a full tooltip and UI Automation name.
- Native borderless popup is a tray surface rather than a normal document window. Manual uses native window chrome. The compact popup has no draggable fake caption or decorative blur/shadow. First launch opens it; subsequent tray clicks toggle it. The popup anchors at the work-area bottom-right of the cursor monitor; an icon-exact anchor and arbitrary taskbar positions are not claimed.
- Original tka 24-unit filled action SVGs (star, pin, settings) are embedded, geometry retained, colored through semantic roles. Speaker logo since 0.3.8.0 without container (see 1.6.x section); both variants share geometry.
- German default; English, Spanish, French, Portuguese, Chinese and Japanese supported. Tab order follows display order; named buttons and sliders; active/disconnected state conveyed by text as well as color. Window pin and device stars are distinct actions. F1/F5/Escape follow manual instructions.
- Version/build time appear outside the scroll area. The native manual displays the same HTML and embedded PNGs as the external offline manual, matching build identity.
- Endpoint polling runs only when visible and pauses during user slider input. All roles are confirmed after a switch. The Communications role can be preserved by preference.
- Human hardware, high-contrast, screen-reader and physical mixed-DPI QA limitations remain explicit in ReleaseEvidence; screenshots do not establish accessibility conformance.

DiskMap supplies the release/process pattern, not scanner window sizes, sidebar, chart or filesystem features. The latest request adds a separate private visible-chat Development History ZIP and removes the main ZIP's Portable suffix. The main ZIP now includes Source together with Portable and Description und Manual; only the private history remains separate. Exactly two ZIPs are generated.

## 0.2 interaction updates

Device rows are 36 DIP minimum, with a fixed 20-DIP device motif and a 26-DIP
icon column, then a star and six-dot grip (28 DIP targets). Labels use available
width directly; arbitrary left whitespace and fixed label MaxWidth are removed.
Known Windows form factors take precedence over name hints; uncertain devices
have a neutral motif. The new device/grip motifs are minimal code-native
functional extensions to the supplied palette; existing palette SVGs stay intact.
Each grip supports drag/drop, a named native menu and Alt+Up/Down. The menu
provides movement, alias editing/restoration and alphabetical reset. Favorites
stay first, with ordering inside each group and separate lists by data flow.
Disconnected favorites retain their order and alias.

ComboBox selection/item content is explicitly vertically centered with minimum
30-DIP dropdown rows; native text colors remain readable. Header adds a clearly
named complete-exit action. The footer version is a keyboard-accessible changelog
button; complete local release history is embedded. New alias/reset dialogs use
native caption frames and semantic surfaces. Startup is opt-in via a per-user
managed .lnk, tray-only on login, with explicit repair after EXE relocation.

References: https://learn.microsoft.com/en-us/windows/win32/coreaudio/pkey-audioendpoint-formfactor
and https://learn.microsoft.com/en-us/windows/win32/api/shobjidl_core/nn-shobjidl_core-ishelllinkw

## Peak meters and companion-window stability

Compact read-only endpoint peak bars at the right of the section headings, 100-ms polling
only in the visible device view, short peak hold, clear signal/muted/unavailable
labels, no audio recording or frequency-spectrum claim. Settings open in their own
window beside the popup (live, X, Escape and primary "Übernehmen" close it); no exit controls. Changelog has grouped bullet lists.
Companion placement uses physical coordinates and logical dimensions, remembered
per manual/changelog. The popup's monitor anchor is stable across child-window
activity; close restores the owner's exact pixel frame and invalidates its border.
Positioning and visibility suspension are covered by regression checks; physical
mixed-DPI movement and screen-reader behavior still need human verification.


## Standard and compact density

Standard preserves the existing spacing and is the default. Compact reduces row
padding, button margins, heading and section gaps without changing fonts, scale,
window width or minimum 28/30-DIP interactive targets. Both modes are persisted.
Favorites retain endpoint IDs as primary keys. A missing favorite ID can only be reassigned explicitly from the connected device grip, with a review/confirmation step. Names alone never authorize a transfer. Aliases and order migrate within the same direction; no audio writes occur.
Already matching audio roles are not rewritten. For six seconds after an explicit
switch, visible-view polling detects later external role changes and reports them
without background writes. Teams-specific routing and cross-PC reproduction still
require manual checks; an independent fixed app endpoint cannot be forced by a
Windows-default switch.

Updates ship only tka-AudioSwitcher.default.json as an example, never the runtime
user JSON. Real extraction regressions preserve personal, malformed and future
files. Settings reject malformed favorite names, retain a separate persistent
warning and reject stale writers using a loaded-file fingerprint and short lock.
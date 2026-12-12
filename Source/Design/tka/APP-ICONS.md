# Programmicon und Logo

Version 1.3.0 · 06.11.2026 · Verbindliches tka-Modul

## 0. Programmicon ohne Hintergrund (seit 1.6.0, MUSS · ersetzt den Container aus Abschnitt 2)

Nutzerentscheidung 2026-12-07, Referenz tka-Scribe 0.12.9.10 („Variante C“). Gilt für Programmicon (EXE, Taskleiste, Startmenü, Desktopverknüpfung, Tray) **und** das App-Logo in der App. Die Familienlogos unter `assets/logos/` bleiben als 1.3.0-Referenz bytegleich, werden aber bei der nächsten Überarbeitung einer App nach diesen Regeln neu gezeichnet.

1. **Kein Hintergrund.** Keine Kachel, kein Container, kein Rahmen, keine Plakette. Das Motiv steht auf transparentem Grund.
2. **Fläche ausnutzen.** Zeichenfläche 256 × 256. Das Motiv berührt alle vier Ränder (0 px Rand); Lücken innerhalb des Motivs sind erlaubt und nötig.
3. **Rundung = Fensterrundung.** Alle Formen sind Rechtecke bzw. Quadrate mit Eckradius `radius.md` (6) im 256er-Raster – derselbe Radius wie die Fenster/Panels und Karten innerhalb der App (Panelradius 6). Keine Kreise oder Kapseln, keine gemischten Radien.
4. **Genau zwei Farben:** tragende Formen in der Grundfarbe des Schemas (`action-primary`), **genau ein** Element in der Akzentfarbe (`attention` des Hellmodus). A: `#026FA9` + `#D9530F`; B: `#3E7273` + `#92601F`. Token: `appIcon`.
5. **Überall gleiche Farben.** Programmicon, Taskleiste, Desktop und Logo in der App (hell und dunkel) verwenden exakt dieselben zwei Werte; keine hellere Dunkelmodus-Stufe im Logo.
6. **Kontrast:** beide Farben ≥ 3:1 gegen `#F3F3F3`, `#FFFFFF`, `#1A1A1A`, `#121212` (automatisch in `validate.mjs`). Dunkle Taskleiste `#202020`: Grundfarben 2,99:1 – dokumentierte Ausnahme der Referenz-App (EX-012).
7. **Strichstärke:** tragende Formen mindestens 40/256 breit (bei 16 px ≥ 2,5 px), Lücken ≥ 14/256.
8. **Zustände ohne neue Farben:** ein Arbeitszustand (z. B. Diktat läuft) tauscht Grund- und Akzentfarbe, statt eine dritte Farbe einzuführen.
9. **Keine Effekte:** keine Schatten, Verläufe, Konturen, Transparenzstufen.
10. **Prüfung:** 16, 20, 24, 32, 48, 64, 256 px auf heller und dunkler Taskleiste; das Akzentelement muss bei 16 px erkennbar bleiben.

**Referenzgeometrie tka-Scribe (Wellenform, zwei Gipfel):** fünf Balken, Breite 40, Abstand 14 (x = 0, 54, 108, 162, 216), vertikal zentriert, Höhen 120 · 232 · 160 · 256 · 96; Akzentquadrat 40 × 40 bei x = 216, y = 26 (Abstand 14 über dem letzten Balken). Dateien: `src/assets/tka-Scribe.svg` (B), `src/assets/tka-Scribe-classic.svg` (A).

**Für neue Apps:** Motiv aus der Kernaufgabe ableiten (wie Abschnitt 6), aus Rechtecken/Quadraten mit Radius 6 aufbauen, Fläche bis an die Ränder füllen, genau ein Akzentelement setzen, das einen funktionalen Sinn hat (nächster Ton, Fokus, Cursor, Treffer). Asymmetrie ist erwünscht, wenn sie das Motiv natürlicher macht; Wiedererkennung entsteht über Radius, Farbpaar und Akzentlogik.

## 1. Zweck und Begriffe

Jede App erhält ein eigenständiges, einfaches Funktionsmotiv innerhalb der erkennbaren tka-Familie. Das Motiv soll die Kernaufgabe vermitteln und neben anderen tka-Apps unterscheidbar bleiben. Wiedererkennung entsteht durch dieselbe Grundform und Farbverteilung, nicht durch identische Motive.

| Verwendung | Ausführung |
| --- | --- |
| Programmicon | Betriebssystemsymbol in Taskleiste, Dock, Startmenü, Launcher und Dateieigenschaften |
| App-Logo | Dasselbe Motiv innerhalb der App, etwa im Header, in „Über …“ und Anleitung |
| Wort-Bild-Marke | App-Logo mit daneben gesetztem App-Namen; Text bleibt außerhalb des Symbols |
| Funktionsicon | Ein Werkzeug wie Speichern oder Suchen; hierfür gilt die separate Action-Palette |

Programmicon und Headerlogo MÜSSEN als dieselbe App erkennbar sein. Ein Logo darf nicht durch ein beliebiges Action-Icon ersetzt werden. Die gelieferte Action-Palette enthält keine fertigen Programmicons.

## 2. Verbindliche Familienmerkmale

- Dunkler quadratischer Container mit kleinen, klaren Rundungen und innenliegendem Rahmen.
- Ein geometrisches Hauptmotiv, das sich aus der Aufgabe der App ableitet.
- Primäre und unterstützende Motivteile folgen dem gewählten Farbschema: Blau/Navy in A, helles/dunkles Petrol in B.
- Genau ein zusammenhängendes Fokuselement: Orange in A, Amber in B. Es kann Punkt, Griff, Pfeilteil oder eine andere funktional begründete Form sein.
- Flache, klar abgegrenzte Formen; keine eingebauten Schatten, Verläufe, Glasflächen, Glanzkanten, Texturen oder 3D-Abschrägungen.
- Keine Versionsnummer, Jahreszahl, Statusanzeige, Miniatur-Screenshots oder längeren Texte im Icon. App-Namen außerhalb setzen.

**Programmicons und Logos folgen der Farbschemaauswahl der App.** A erhält die bisherige blau-orange Gestaltung. B verwendet Petrol als Motivfarbe und Amber als Fokus. Container, Motiv, Proportionen und Fokusposition bleiben gleich. Innerhalb eines Schemas sind die Logofarben in Hell und Dunkel identisch. Ohne gespeicherte Auswahl gilt B.

| Rolle | A · Blau/Orange | B · Petrol/Amber | Verwendung |
| --- | --- | --- | --- |
| container | `#1C1C1C` | `#1C1C1C` | Dunkler Container |
| border | `#333333` | `#333333` | Zurückhaltender Rahmen |
| primary | `#0284C7` | `#82B8B8` | Prägendes Motiv, in B ruhiges helles Petrol |
| secondary | `#152C6B` | `#386768` | Unterstützende Struktur, in B dunkleres Petrol |
| focus | `#D9530F` | `#D5AC70` | Genau ein Fokus, in B gedämpftes Amber |

Die Rollen stehen unter `logoVariants.classic` und `logoVariants.quiet` in `tokens/tka.tokens.json`. Die bisherigen `logo`-Werte bleiben als kompatible A-Quellpalette für die Originalreferenzen erhalten. Die eigene tka-Konstruktion ist in `assets/logos/logo-rules.json` beschrieben; sie ist keine Plattformvorgabe.

Generierte SVGs liegen in `assets/logos/classic/` und `assets/logos/quiet/`. Sie unterscheiden sich ausschließlich in ihren Farbwerten. Originaldateien unter `assets/logos/` bleiben bytegleich erhalten. Ein Schemawechsel wählt eine vorbereitete Fassung; keine unkontrollierte Live-Umfärbung beliebiger SVG-Inhalte.

## 3. Konstruktion neuer Logos

Die folgenden Werte sind der verbindliche Entwurfsrahmen für **neue** Motive. Vorhandene Logos bleiben als Bestand erhalten; gezielte Anpassungen erfolgen erst bei einer beauftragten Logoüberarbeitung.

| Merkmal | tka-Vorgabe |
| --- | --- |
| Master | SVG mit quadratischer `viewBox="0 0 64 64"`, sRGB; keine externen Fonts oder Bildverweise |
| Container | Sichtbare Begrenzung innerhalb der Zeichenfläche; Rahmen nach innen, nicht abgeschnitten |
| Außenradius | Richtwert 11,5 auf 64, entsprechend etwa 18 %; optisch an Familienreferenzen ausrichten |
| Rahmen | Richtwert 1 auf 64; bei kleinen Exporten nach Pixelraster prüfen |
| Motivbereich | Kernform bevorzugt innerhalb x/y = 8–56; begründete optische Ausläufer zulässig |
| Strich-/Balkenbreite | Richtwert 4–6 auf 64; gewichtige, einfach lesbare Geometrie bevorzugen |
| Farbiger Fokus | Punktdurchmesser typischerweise 8–12 auf 64 oder optisch gleichwertige zusammenhängende Form |
| Ausrichtung | Geometrisch und optisch zentrieren; Gewicht von Kreisen, Diagonalen und Pfeilen ausgleichen |
| Details | So wenige wie möglich; keine Details, die nur in großen Exporten die App unterscheidbar machen |

Der 8er-Innenabstand ist keine zusätzliche transparente Umrandung der gesamten Datei. Der Container nutzt die Zeichenfläche; das Motiv hat innen Platz. Toolbar-Padding und Asset-Padding dürfen nicht versehentlich addiert werden.

**Kleinvarianten:** Bei 16/20/24 Pixeln darf die Geometrie gezielt vereinfacht und aufs Raster ausgerichtet werden. Wesentliche Stege und Zwischenräume müssen getrennt erkennbar bleiben; Ziel sind mindestens 1–1,5 sichtbare Pixel für tragende Formen und 2 Pixel für ein farbiges Punktmotiv bei 16 Pixeln. Das sind tka-Prüfziele, keine pauschale Vergrößerung aller Formen. Wenn der Fokus eine andere Form besitzt, muss er eine vergleichbare erkennbare Fläche behalten.

Navy ist auf dem dunklen Container bewusst zurückhaltend. Die App darf nicht ausschließlich durch eine sehr dunkle Navy-Detailform erkennbar sein. Bei der Kleinsichtprüfung zuerst Geometrie vereinfachen oder primäre Motivteile stärken, statt die Familienfarben beliebig zu ändern. Im monochromen Export müssen Hauptmotiv und Wiedererkennung ohne Farbcodierung bestehen.

## 4. Motive und bestehende Referenzen

| App | Vorhandenes Motiv | Übertragbares Prinzip |
| --- | --- | --- |
| tka-Dpl2 | Gegenläufige Pfeile und orangefarbener Fokus | Austausch/Richtung als einfache Metapher |
| tka-Live2 | Geometrische Audiobalken mit Fokuspunkt | Aufnahme/Audio durch Rhythmus und Silhouette |
| tka-Scn2 | Konzentrische Kreis-/Ringstruktur mit Fokuspunkt | Analyse und Flächenverteilung |
| tka-3vrythng | Suchlupe, Listenteile und orangefarbener Griff | Auffinden/Indexieren als gemeinsame Hauptidee |

Bytegleiche SVG-Kopien dieser vier Referenzen liegen unter `assets/logos/`. Sie sind Anschauungsmaterial und keine neuen Logos für andere Apps. Unterschiedliche ViewBox-Größen im Bestand sind zulässig; sie werden nicht ungefragt umgeschrieben. Herkunft und SHA-256 stehen in `assets/logos/source-manifest.json`.

Für eine neue App zuerst den Hauptnutzen in einem Satz festhalten, dann ein Motiv auswählen. Bestehende Familienmotive nicht nur spiegeln oder mit einem zusätzlichen Punkt versehen. Ein gemeinsamer Container allein reicht zur Unterscheidung der Produkte nicht aus. Ein Motiv darf aus mehreren zusammengehörigen Grundformen bestehen, aber keine Sammlung unabhängiger Mini-Icons werden.

## 5. In-App-Verwendung und Wortmarke

- Standarddarstellung 24 × 24; vorhandene Markenheader dürfen 48 × 48 nutzen. Keine App muss wegen des Logos einen großen Header bekommen.
- Logo unverzerrt und mit transparentem Umfeld setzen. Den dunklen Container nicht noch einmal in eine dunkle Logo-Kachel einbetten.
- Neben dem Namen einen Abstand von mindestens einem Viertel der Logobreite vorsehen, z. B. 8 bei 32. Text in der UI-Schrift, keine nachgezeichneten Schriftzüge im SVG.
- App-Namen korrekt schreiben, etwa `tka-Live2`. Keine neue Wortmarke je Theme erfinden. Der Text neben dem Logo verwendet die passende lesbare UI-Textfarbe.
- Logo auf Hell/Dunkel und beiden Farbschemata prüfen. Logo folgt dem Schema; Umgebung und Wortmarke passen sich an das aktive Theme an.
- Ist das Logo eine Schaltfläche, benötigt es einen eindeutigen Namen wie „Anleitung öffnen“, Tooltip, sichtbaren Fokus und die normale plattformgerechte Trefferfläche. Die Bildgröße allein ist keine Trefferfläche.
- Der Orange- beziehungsweise Amberfokus gehört zum Markenzeichen. Er blinkt nicht und zeigt weder Aufnahme noch Fehler oder Benachrichtigungen an. Echte Zustände stehen separat und verständlich im UI.
- Für ein nicht interaktives Logo neben ausgeschriebenem App-Namen dekorative Bildsemantik nutzen; alleinstehende informative Logos sinnvoll benennen.

## 6. Dateien und Plattformexporte

Eine editierbare Vektorquelle ist die maßgebliche Grundlage. Exporte werden daraus erzeugt; kleine Größen bei Bedarf separat optisch korrigieren. Keine Rasterdatei hochskalieren, um größere Quellen vorzutäuschen.

| Ziel | tka-Lieferumfang / Regel |
| --- | --- |
| Windows klassisch / Portable | Mehrgrößen-ICO, mindestens 16/20/24/32/48/64/128/256, plus Master-SVG; tatsächliche EXE-, Taskleisten- und Shortcutdarstellung prüfen |
| Windows paketiert | Zusätzlich die vom konkreten Packagingwerkzeug angeforderten Assets; keine ICO-Datei als vollständigen MSIX-Assetkatalog ausgeben |
| macOS | Icon-/Assetkatalog gemäß Ziel-Xcode und Anwendungspaket; Dock, Finder und native Maskierung prüfen |
| Linux | Skalierbares SVG und bei Bedarf PNGs für die tatsächlich ausgelieferten Desktopgrößen; Desktopdatei und Iconname müssen zusammenpassen |
| Web / Tauri | SVG-In-App-Logo; Favicon/Manifesticons nur soweit die App sie benötigt; für PWA-Nutzung eigene maskierbare Variante prüfen |
| iOS / iPadOS | Assetkatalog bzw. aktueller Icon-Workflow des Ziel-SDK; unmaskierte quadratische Quellen/Layers und native Maskierung berücksichtigen; keinen Desktopcontainer mit transparenten Außenecken blind übernehmen |
| Android | Adaptive Vorder-/Hintergrundebenen; bei unterstützt gewählten Themed Icons zusätzlich monochrome Ebene. Hauptmotiv in der sicheren Zone halten; vorgerundete Desktopkachel nicht blind als adaptive Vorlage einsetzen |

Die Windows-Größenliste ist ein tka-Lieferstandard und keine Aussage, dass jedes Betriebssystem alle Größen an jedem Ort verwendet. Native Zielwerkzeuge bestimmen zusätzlich benötigte Formate und Auflösungen. Diese Version erzeugt keine fertigen plattformübergreifenden Exportpakete aus den Referenzlogos.

Android beschreibt zwei adaptive Farbebenen sowie eine monochrome Ebene für eigene Theming-Unterstützung; für das adaptive Layout gelten plattformspezifische Masken und Sicherheitszonen. [Android: Adaptive icons](https://developer.android.com/develop/ui/compose/system/icon_design_adaptive)

Windows empfiehlt eine verständliche Metapher und eine auch klein erkennbare Silhouette. Die tka-Farben und das Effektverbot sind eigene ergänzende Markenregeln. [Microsoft: App icon design](https://learn.microsoft.com/en-us/windows/apps/design/iconography/app-icon-design)

Für Apple-Ziele den aktuellen [App-Icon-Leitfaden](https://developer.apple.com/design/human-interface-guidelines/app-icons) und die Anforderungen des konkreten Xcode-Workflows vor dem Export prüfen. Die inhaltliche Referenz aus dem Apple Design Skill wurde ergänzend gelesen; der tka-Master ist nicht als fertig abgenommenes Apple-App-Icon zu bezeichnen.

Native Maskierung, monochrome/tinted Systemdarstellung und systemseitige Effekte dürfen die Plattformdarstellung verändern. Solche Darstellungen ändern nicht die Original-Vektorquelle und rechtfertigen keine eingebauten Glanz-/Schatteneffekte in In-App-Logos.

### Schemawechsel und native Programmsymbole

In-App-Logos MÜSSEN sofort mit der Schemaauswahl wechseln und beim Neustart passend zur gespeicherten Auswahl erscheinen. Für Fenster-, Taskleisten-, Dock- oder Launchericons beide Farbexporte vorbereiten und die verfügbaren Plattformmechanismen verwenden. Eine statisch eingebettete EXE-Ressource oder ein vom System gecachter Shortcut lässt sich nicht durch bloßen Austausch des In-App-Bildes umstellen. Solche statischen Symbole verwenden standardmäßig A (seit 1.6.6; vorher B) und enthalten B als zweite Symbolgruppe, die Nutzer über die Verknüpfung wählen können; eine native Umschaltung wird im App-Profil mit unterstützten Einsatzorten und möglichen Neustart-/Cachegrenzen dokumentiert. Keine Systemdateien oder fremden Verknüpfungen für einen kosmetischen Wechsel verändern.

Die Referenz zeigt den Farbwechsel der SVG-Logos; sie behauptet keinen Laufzeitwechsel realer Launcher-/EXE-Icons. Betriebssystemseitige monochrome oder eingefärbte Fassungen bleiben zusätzliche Plattformvarianten.

## 7. Abnahme

- [ ] Eigenständiges Motiv; die App bleibt neben den vier Familienreferenzen unterscheidbar.
- [ ] Container, Schemafarben, genau ein farbiger Fokus und flache Form eingehalten.
- [ ] Kein Text/Build/Status als notwendiger Bestandteil des Symbols.
- [ ] Master sauber, quadratisch, ohne externe Ressourcen; wichtige Geometrie nicht abgeschnitten.
- [ ] Echtdarstellung bei 16/20/24/32/48/64 sowie großer Ansicht geprüft, nicht nur gezoomter Editor.
- [ ] Wesentliche Formen und Fokus bei 16/24 erkennbar; Kleinstexport bei Bedarf gezielt vereinfacht.
- [ ] Monochrome Silhouette verständlich; wichtige Identität hängt nicht allein von Navy gegen Carbon ab.
- [ ] In beiden UI-Farbschemata und beiden Themes geprüft; App-Logo wechselt beim Schemawechsel passend zwischen A und B.
- [ ] Native Masken, volle/maskierbare Hintergründe und tatsächliche Launcher-/Taskleistendarstellung nach Zielplattform geprüft.
- [ ] App-Name, Headerlogo, Programmicon und gegebenenfalls Tray-Fassung gehören erkennbar zusammen.
- [ ] Exportmanifest nennt Quelle, Variante, Zweck, Maße, Format und Freigabestand. Keine fehlenden Exporte als geprüft markieren.

Für neue App-Aufträge das Briefing in `templates/APP-ICON-BRIEF.md` ausfüllen. Bestehende Referenzen sind visuelle Anker; diese Ergänzung behauptet keine nachträgliche native Abnahme ihrer Exportformate.

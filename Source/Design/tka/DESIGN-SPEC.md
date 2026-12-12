# tka App-Designspezifikation

Version 1.6.22 · 12.12.2026 · abgeleitet aus tka-Scribe 0.12.9.18 und tka-AudioSwitcher 0.3.14.0 (Versionshinweise am Ende) · Grundlage: tka Design-System 1.3.0 (`base/`)

Diese Spezifikation beschreibt, **wie eine tka-App aussieht, aufgebaut ist und sich anfühlt**. Sie ist aus mehreren
Verfeinerungsrunden einer realen App (tka-Scribe, WPF/.NET, Windows 11) entstanden und so verallgemeinert, dass sie auf
andere Apps übertragbar ist. Fachliche Funktionen von tka-Scribe (Transkription, Diktat, Sprecher usw.) sind **nicht**
Teil der Vorgabe; sie erscheinen nur als Beispiele.

**Normsprache:** **MUSS** = verbindlich. **SOLL** = Standard, Abweichung begründen und dokumentieren. **KANN** = optional.
Bei Widerspruch zwischen dieser Spezifikation und `base/docs/*.md` (1.3.0) gilt diese Spezifikation; alles, was hier nicht
geregelt ist, gilt weiter aus 1.3.0.

**Prioritäten** (aus 1.3.0, unverändert): 1. aktueller Produktauftrag und Plattformzwang · 2. Bedienbarkeit, Datenerhalt,
Barrierefreiheit · 3. Plattformkonventionen · 4. dieser tka-Kern · 5. dokumentierte App-Ausnahmen.

---

## Inhalt

1. Haltung und Gestaltungsprinzipien
2. Farbsystem: zwei Schemata, drei Erscheinungen, Tokens
3. Dunkelmodus, Systemanbindung und Fensterrahmen (Windows)
4. Typografie
5. Geometrie, Abstände, Radien, Höhen
6. Fensteraufbau und Layout
7. Bedienelemente und ihre Zustände
8. Funktionsicons
9. App-Logo und Programmicon
10. Texte, Tooltips, Hilfe und Begriffe
11. Einstellungsfenster
12. Handbuch (Kurzvorstellung & Anleitung)
13. Changelog
14. Offline-KI-Modelle: Präsentation und Auswahl
15. Status, Fortschritt, Live-Zustände und Lastanzeige
16. Windows-Verhalten: Tray, Fenster, Start, Monitore
17. Buildkennung, Versionen, Releases
18. Bewegung und Effekte
19. Qualitätssicherung und Tests
20. Abweichungen (Ausnahmen) dokumentieren
Anhang A: Tokentabellen · Anhang B: abgeleitete Tönungen · Anhang C: Maßtabelle · Anhang D: Referenz-Snippets (WPF) ·
Anhang E: vollständiges Farbinventar (`COLOR-INVENTORY.md`) · Anhang F: Icon-Dateien und Icon-Regeln (`icons/`)

---

## 1. Haltung und Gestaltungsprinzipien

tka-Apps sind **ruhige, präzise, lokale Arbeitswerkzeuge** für lange Sitzungen. Sie laufen portabel und offline; Daten
bleiben auf dem Rechner.

- **Arbeitsinhalt zuerst.** Der fachliche Inhalt (Text, Liste, Ergebnis) bekommt die größte ruhige Fläche. Werkzeuge
  gruppieren sich am Rand; seltene Optionen liegen in Einstellungen oder Menüs.
- **Layout ist Bestand, Design ist Oberfläche.** Wo eine App bereits ein durchdachtes Layout hat, wird bei einer
  Designanpassung **nicht** das Layout umgebaut. Elemente bleiben, wo sie sind; es ändern sich Farben, Formen, Zustände,
  Abstände und Gruppierung. Layoutänderungen nur mit ausdrücklichem Auftrag.
- **Eine erkennbare Hauptaktion** je Ablauf (gefüllter Primärbutton). Alles andere ist leiser.
- **Flach und rahmenarm.** Werkzeuge und Buttons haben **keine sichtbaren Umrandungen**; sie werden durch weiche
  Tönungen und Gruppierung erkennbar. Rahmen tragen nur Eingabefelder (Erkennbarkeit als Eingabe) und Panels.
- **Zustand als Text.** Farbe ergänzt, ersetzt aber nie Text: „● Live“, „Paused“, „not installed“, „ready“.
- **Ehrlich.** Keine erfundenen Prozentwerte, Restzeiten oder Messwerte. Schätzungen heißen Schätzungen
  („relative guidance, not a benchmark“). Nicht Geprüftes wird als nicht geprüft benannt.
- **Erklären, wo es gebraucht wird.** Jedes Werkzeug hat einen Tooltip; jede Option eine kurze Erklärung; es gibt ein
  vollständiges Offline-Handbuch und ein Changelog.
- **Kontrolle behalten.** Abbrechen, Pausieren, Fortsetzen; kein Theme- oder Ansichtswechsel stoppt laufende Arbeit oder
  verliert Eingaben.

---

## 2. Farbsystem

### 2.1 Zwei Achsen, ein Standard

| Achse | Werte | Standard |
| --- | --- | --- |
| Farbschema (`variant`) | **A · Orange/Blau** (`classic`), **B · Petrol/Amber** (`quiet`) | **A** (seit 1.6.1; bis 1.6.0 B) – auch bei fehlendem/ungültigem gespeichertem Wert; eine gespeicherte Wahl (A oder B) bleibt erhalten |
| Erscheinung (`theme`) | Windows-Einstellung (System), Hell, Dunkel | **System** |

- Beide Schemata MÜSSEN in den Einstellungen wählbar sein, Anzeigename exakt `B · Petrol / Amber` und `A · Orange / Blue`
  (bzw. deutsche Fassung, wenn die UI deutsch ist). Der Standard trägt den Zusatz „(default)“ und steht in der Liste oben (A vor B).
- Auswahl wird gespeichert und **vor dem ersten sichtbaren Rendern** wiederhergestellt (kein Aufblitzen).
- Ein Wechsel wirkt sofort in allen offenen Fenstern, ohne Fenster neu zu erzeugen, ohne Fokus-, Eingabe- oder
  Arbeitsverlust.
- Im Systemmodus folgt die App Änderungen der Windows-Einstellung **zur Laufzeit**.

### 2.2 Charakter der Schemata

| Rolle | A · Orange/Blau | B · Petrol/Amber |
| --- | --- | --- |
| Fenster, Flächen | neutrales Grau/Anthrazit (R=G=B) | identisch |
| Header | neutral wie B (seit 1.6.0; vorher Orange `#D9530F`) | neutral (Hell: Weiß, Dunkel: `#1A1A1A`) mit Trennlinie |
| Grundfarbe (Logo, Programmicon, Primäraktion, Helfer) | Blau `#026FA9` | Petrol `#3E7273` |
| Auswahl, Fokus, Häkchen, Links | dieselbe Grundfarbe; im Dunkelmodus helle Stufe `#55B5E7` | dieselbe Grundfarbe; im Dunkelmodus helle Stufe `#82B8B8` |
| Aufmerksamkeit/Warnung, Modell „geladen“ | Orange `#D9530F` (ein Ton für Punkte in Hell und Dunkel, = Logo-Akzent) | Amber (Hell `#92601F` = Logo-Akzent, Dunkel `#D5AC70`) |
| Signalfarbe (z. B. Aufnahmepunkt) | **Orange** (`attention`, seit 1.6.8; vorher Blau) | **Amber** (`attention`) |
| Fehler / Erfolg | Rot / Grün nur für echte Zustände | identisch |

Signalfarbe: Ein Live-/Aufnahmezeichen verwendet **die Aufmerksamkeitsfarbe des Schemas** (`attention`: A Orange, B Amber) neben der Grundfarbe, kein eigenes Rot – im Diktatfenster, an Taskleiste und Tray (seit 1.6.8).

### 2.3 Tokens

Alle Farben stammen aus `tokens/tka.tokens.json` (vier Paletten: `classic-light`, `classic-dark`, `quiet-light`,
`quiet-dark`). Vollständige Tabelle: Anhang A.

- Komponenten MÜSSEN semantische Rollen verwenden, **keine Hexwerte**. Neue Farbwerte entstehen nur als
  **Alphastufen vorhandener Tokens** (Anhang B) – das ist die einzige erlaubte Ableitung.
- Komponenten raten nie anhand einer Hintergrundfarbe, welcher Modus aktiv ist; der Modus ist Zustand der App.
- In der App wird jeder Token als benannte Ressource bereitgestellt (WPF: `DynamicResource`, Web: CSS-Variable), damit
  ein Schema-/Moduswechsel ohne Neuaufbau greift.

Empfohlene Ressourcennamen (Alias → Token), wie in der Referenz-App:

| Ressource | Token | Ressource | Token |
| --- | --- | --- | --- |
| `Bg` | bg-base | `Accent` | accent |
| `Card` | bg-surface | `Selection` | accent-muted |
| `Control` | bg-elevated | `AccentLabel` | accent-text |
| `Hover`/`Active` | bg-active | `Orange`/`Warning` | attention |
| `Subtle` (Alias seit 1.5.0) | bg-active | `OrangeMuted` | attention-muted |
| `Line` | border-default | `AttentionText` | attention-text |
| `Strong` (Alias seit 1.5.0) | border-default | `Ink` | text-primary |
| `ControlLine` | border-control | `Secondary` (Alias seit 1.5.0) | text-muted |
| `Navy` (Name historisch; Grundfarbe) | action-primary | `Muted` | text-muted |
| `NavyHover` | action-hover | `Success`/`SuccessText` | success/success-text |
| `ToolGroup` (fest seit 1.5.0) | bg-elevated | `Error`/`ErrorText` | error/error-text |
| `AccentText` | text-on-action | `HeaderBg`/`HeaderText` | header-bg/header-text |
| `ToolHover` / `ToolPressed` | bg-active / border-default | | |

### 2.4 Kontrast (gemessen, nicht geschätzt)

- Text MUSS ≥ 4,5:1 erreichen (einheitlich, auch für großen Text). Nichttextliche Grenzen/Fokus ≥ 3:1.
- Weiß steht nur auf `action-primary`/`action-hover` (seit 1.6.0 keine Ausnahme mehr im Header, 2.6).
- Kleine farbige Statusschrift nur über die `*-text`-Rollen.
- Jede neue Farbpaarung wird **gemessen** (WCAG-Luminanzformel) und als automatischer Test hinterlegt.

### 2.5 Eine Grundfarbe je Schema (seit 1.4.1, MUSS)

Je Schema gibt es für die Primärfarbe **genau drei Stufen**; weitere Blau- bzw. Petroltöne sind unzulässig:

| Stufe | A · Orange/Blau | B · Petrol/Amber | verwendet für |
| --- | --- | --- | --- |
| **Grundfarbe** (kräftig) | `#026FA9` | `#3E7273` | Logo-Balken, Programmicon (Titelleiste, Taskleiste, EXE, Tray; ohne Hintergrund, 9), Primärbutton/Start, Helferfigur, Pegel, Modellpunkt „nicht geladen“; im Hellmodus auch Akzent, Häkchen, Fokus, Schalter „an“ |
| **Tönung** | Hell `#E0F2FE` · Dunkel `#0D2538` | Hell `#E2EEEE` · Dunkel `#1C3030` | `accent-muted`: Chips, gewählte Zeilen, eingeschaltete Werkzeuge |
| **Helle Stufe** (nur Dunkelmodus; seit 1.6.0 nicht mehr im Logo) | `#55B5E7` | `#82B8B8` | Akzentschrift, Häkchen, Fokus, Schalter „an“ im Dunkelmodus – keine Grundfarbe trägt Weiß und erreicht zugleich 3:1 auf `#242424` |

Abgeleitet, keine eigene Stufe: **Hover** der Grundfarbe (A `#025E90`, B `#356162`, ≈ 85 % der Kanalwerte). Im Hellmodus
ist der Hoverton zugleich `accent-text`, weil keine Grundfarbe 4,5:1 auf `bg-active` `#E0E0E0` **und** 3:1 als Logobalken
auf dunklen Flächen erreicht.

Regeln:
- Logo, Programmicon und Primärbutton zeigen **denselben Hexwert**. Wer die Grundfarbe ändert, ändert Tokens,
  Logo-SVGs und ICO-Dateien in einem Schritt (Kapitel 9) und misst neu.
- Gemessen (WCAG): Weiß auf Grundfarbe A 5,46 · B 5,44; Grundfarbe auf `#1A1A1A` (dunkle Karte, Logo im Dunkelmodus) A 3,19 · B 3,20; auf `#EBEBEB`
  A 4,58 · B 4,56; auf `#F5F5F5` A 5,00 · B 4,99; Hoverton als Schrift auf `bg-active` A 5,29 · B 5,24; helle Stufe auf
  `#242424` A 6,76 · B 7,02; Grundfarbe als Grafik auf `#1A1A1A` A 3,33 · B 3,20.

### 2.6 Header (seit 1.6.0 in beiden Schemata neutral, MUSS)

Nutzerentscheidung 2026-12-07: Kopf- und Titelzeile sind in **A und B** neutral – Hell Weiß `#FFFFFF`, Dunkel `#1A1A1A`
(`header-bg` = `bg-surface`), Schrift und Icons `header-text` = `text-primary`, darunter eine Linie `border-default`.
Werkzeugleisten im Header: 7 % `header-text` (`HeaderGroup`). Das Schema zeigt sich über Grundfarbe (Start, Logo,
Auswahl) und Akzent, nicht über eine farbige Kopfzeile. Damit entfallen die frühere Orange-Kopfzeile von A
(`#D9530F`), die weiße Werkzeugleiste auf abgedunkeltem Orange und die zugehörige Ausnahme. Automatisch geprüft:
`header-bg` = `bg-surface` in allen vier Paletten (`validate.mjs`, `DesignTests`).

### 2.7 Graustufen und zusammengelegte Töne (seit 1.5.0, MUSS)

Je Modus gibt es **genau 8 Graustufen**; Zwischentöne (Alpha-Tönungen, Fast-Duplikate) sind unzulässig. In A und B gleich.

| Stufe | Hell | Dunkel | Rollen | Verwendung |
| --- | --- | --- | --- | --- |
| 1 Karte | `#FFFFFF` | `#1A1A1A` | bg-surface = header-bg | Panels, Karten, Menüs, Header (A und B, seit 1.6.0) |
| 2 Fenster | `#F5F5F5` | `#121212` | bg-base | Fensterhintergrund |
| 3 Feld | `#EBEBEB` | `#242424` | bg-elevated = ToolGroup | Textfelder, Werkzeugleisten, weiche Buttons, Auswahllisten, Lastanzeige, 2. Spalte |
| 4 Aktiv | `#E0E0E0` | `#2E2E2E` | bg-active = ToolHover = Menütrenner | Hover, aktive Zeile, Trennlinien in Menüs |
| 5 Linie | `#D4D4D4` | `#333333` | border-default = ToolPressed = HeaderLine | Rahmen, Trennlinien, gedrückt, Splitter, leere Bewertung, Linie unter dem Header |
| 6 Steuerrahmen | `#767676` | `#808080` | border-control | Rahmen Textfeld, Checkbox, Schalter aus (≥ 3:1) |
| 7 Nebenschrift | `#595959` | `#A0A0A0` | text-muted | Nebentexte, Icons in Ruhe, Hinweise, Chevrons |
| 8 Text | `#141414` | `#F0F0F0` | text-primary | Haupttext |

Farbige Töne: Primärfarbe wie 2.5; Orange in A ein Ton `#D9530F` für Logo-Akzent und Warnpunkte (Hell und
Dunkel), Warnschrift `#9A3412` / `#F0AC82`; Amber in B Punkt Hell `#92601F`, Schrift Hell `#754B19`, Dunkel Punkt und
Schrift `#D5AC70`; Erfolg Dunkel Punkt und Schrift `#10B981`. Getrennt bleiben Punkt- und Schrifttöne nur, wo ein
gemeinsamer Ton 4,5:1 (Schrift) bzw. 3:1 (Punkt) verfehlen würde (Rot, Grün hell, Amber hell, Orange-Schrift).
Gemessen: `text-muted` ≥ 5,19:1 auf allen Flächen 1–4, `border-control` ≥ 3,44:1, Orange-Punkt ≥ 3,06:1 hell / 3,36:1
dunkel, Amber dunkel ≥ 6,44:1; insgesamt 208 Paare (seit 1.6.0 mit Programmicon) im Tokenprüfer `validate.mjs` bestanden.
Vollständiges Inventar aller Werte, Ressourcen, Verwendungen und Kontraste: **Anhang E / `COLOR-INVENTORY.md`**.
---

## 3. Dunkelmodus, Systemanbindung und Fensterrahmen (Windows)

- **Systemmodus lesen:** `HKCU\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize\AppsUseLightTheme` (0 = dunkel).
  Änderungen über System-Broadcast (`WM_SETTINGCHANGE` / `SystemEvents.UserPreferenceChanged`) live übernehmen.
- **Native Titelleiste einfärben** (DWM, Windows 11), passend zu Schema und Modus:
  - Attribut 20 `DWMWA_USE_IMMERSIVE_DARK_MODE` = Modus,
  - 34 `DWMWA_BORDER_COLOR` = `border-default`,
  - 35 `DWMWA_CAPTION_COLOR` = `header-bg`,
  - 36 `DWMWA_TEXT_COLOR` = `header-text`,
  - 33 `DWMWA_WINDOW_CORNER_PREFERENCE` = 3 (kleine Rundung).
  So verschmelzen Titelleiste und App-Header (seit 1.6.0 in beiden Schemata neutral).
- **Titelleiste nur mit Programmnamen, ganz linksbündig (seit 1.6.1, MUSS):** kein kleines Logo und kein freier Platz
  dafür; der Name beginnt am linken Rand der Titelleiste. Das Logo steht groß im App-Header darunter. Umsetzung:
  `SetWindowThemeAttribute(hwnd, WTA_NONCLIENT, {WTNCA_NODRAWICON | WTNCA_NOSYSMENU})` (uxtheme; nur `NODRAWICON` lässt
  die Lücke des Symbols stehen). `Window.Icon` bleibt gesetzt, damit Taskleiste, Alt+Tab und Tray das Programmicon zeigen.
  Das Fenstermenü bleibt über Alt+Leertaste erreichbar (geprüft). Grundsatz dahinter: ein Logo je Fenster (9.12).
- Fensterrahmen, Systemdialoge und Dateiauswahl bleiben **nativ**.
- Jedes Fenster der App (Haupt-, Einstellungs-, Handbuch-, Changelog-, Hilfsfenster, Overlays) wendet beim Öffnen und bei
  jedem Wechsel dieselbe Theme-Funktion an (`AppTheme.Apply(window, mode)`).
- Windows-Kontrastthemes: haben laut 1.3.0 Vorrang. Wenn nicht umgesetzt, als offene Lücke dokumentieren (nicht still).

---

## 4. Typografie (neu seit 1.6.21, MUSS)

**Eine Schrift, drei Größen, zwei Gewichte.** Andere Größen, Gewichte oder Schriftarten kommen in der Oberfläche nicht vor.

| Größe | Gewicht | Verwendung |
| --- | --- | --- |
| **20** | 600 | Fenster- und Dialogtitel |
| **14** | 600 | Abschnitts- und Paneltitel, Schaltflächen, Namen in Karten und Chips, gewählter Eintrag |
| **14** | 400 | alles Übrige: Arbeitsinhalt, Felder, Listen, Menüs, Optionen |
| **12** | 400 | Nebentext in `text-muted`: Hilfetexte, Metadaten, Tooltips, Statuszeile, Buildkennung, Lastanzeige |
| **12** | 600 | nur Badges, Tabellenköpfe, Gruppennamen in Seitenlisten, Tooltip-Titel, Zustandszeilen und Kachelnummern/-titel (22.3) |

- Schrift: `Segoe UI Variable Text, Segoe UI` (in Windows enthalten, nichts mitliefern). Andere Plattformen: Systemschrift.
  Keine Webfonts und keine externen Dienste.
- **Keine zweite Schriftart.** Auch Buildkennung, Pfade, Prüfsummen und Changelog-Versionen stehen in der UI-Schrift.
- **Keine Versalien und keine Sperrung.** Abschnittstitel in normaler Schreibweise, 14 SemiBold, `text-primary`.
  Feste Abkürzungen (AC, CPU, RAM) bleiben.
- Zeilenhöhe im Fließtext 21 (kompakt 19, 5.1). Arbeitsinhalt per A−/A+ vom Nutzer skalierbar; nur dort sind andere Größen erlaubt.
- Zahlen in Zeiten, Zählern, Messwerten: **tabellarische Ziffern**.
- Kursiv/Grau kennzeichnen vorläufige Inhalte zusätzlich zu einem Textmarker („in progress“).
---

## 5. Geometrie, Abstände, Radien, Höhen

Abstandsreihe 4 · 8 · 12 · 16 · 24 · 32. Dichte: Desktop compact (Standard). Vollständige Maßtabelle: Anhang C.

| Element | Radius | Höhe | Rahmen |
| --- | --- | --- | --- |
| Panel/Karte (Arbeitsbereiche) | 6 | – | 1 `border-default` (`Line`) |
| Dialog/Popup/Menüfläche | 8 | – | 1 `Line` |
| Standardbutton (weich) | 6 | **30** | **keiner** |
| Primärbutton | 6 | **30** (Padding 12,0) | **keiner** |
| Iconbutton (Ghost), einzeln | 6 | **30 × 30** (Icon 18–20) | **keiner** |
| Iconbutton in Werkzeugleiste | 6 | **26** (Breite 28) | **keiner** |
| Werkzeugleiste (Gruppe) | 8, Innenabstand 2, Abstand 4 zwischen Buttons | **30** außen (26 + 2 × 2) | **keiner** (getönt) |
| Segmentierter Schalter | Spur 8, Segmente 6 | Segment 26, Spur **30** | keiner |
| Eingabefeld (Text) | 6 | **30** | 1 `border-control` |
| Schalter (Switch) inkl. Label | – | Zeile **30** | – |
| Auswahlliste (Dropdown-Feld) | 6 | **30** | **keiner** – getönte Fläche (seit 1.4.1, 7.6) |
| Chip (Modell/Status) | 8 | **30** | keiner (Tönung) |
| Menüzeile (Dropdown/Kontextmenü) | 6 | ≥ 30 | keiner |
| Badge | 8 (Pille) | ~18 | keiner |
| Fokusring | wie Element | – | 2 `accent` (in Header: `header-text`/Weiß, auf Primär: `text-on-action`) |
| Header | – | 48 (seit 1.6.8; vorher 60) | Trennlinie 1 |
| Logo im Header | – | 44 breiter Button, sichtbares Motiv 39 (seit 1.6.20), je 8 sichtbarer Abstand links, unten und zum Titeltext (6.1); Tray-Popups 36 (6.5) | – |

Regel (seit 1.4.1 MUSS): **Alle** Bedienelemente – Buttons einschließlich Primärbutton/Start, Textfelder, Auswahllisten,
Chips, Lastanzeige, Werkzeugleisten, Segmentschalter – sind **30 hoch**; nur Buttons **innerhalb** einer getönten Leiste
sind 26, damit die Leiste außen 30 misst. Damit stehen alle Elemente einer Reihe bündig, und keine Unterlänge („g“) wird
abgeschnitten. In WPF: `Height` **und** `MinHeight` setzen (MinHeight gewinnt sonst), Padding vertikal 0.
Ausnahmen nur für Elemente mit eigener Rolle (Logo 44, Buildkennung 24, schwebende Overlays).

### 5.1 Abstände Normal und Kompakt (seit 1.6.20, MUSS)

Jede App bietet unter Einstellungen › Allgemein, nach Farbschema und Erscheinung, die Auswahl **„Abstände“** mit **Normal (Standard)**
und **Kompakt**. Kompakt verkleinert nur die Lücken. Es ist unabhängig von der Dichte (`density`) aus Kapitel 6 der Grundrichtlinie.

| Normal | 4 | 6 | 8 | 10 | 12 | 16 | 20 | 24 |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| **Kompakt** | 3 | 4 | 5 | 8 | 8 | 12 | 14 | 16 |

| Element | Normal | Kompakt |
| --- | --- | --- |
| Menü-, Listen- und Navigationszeilen, Checkbox- und Schalterzeilen | 30 | 26 |
| Tabellenzeilen | 32 | 28 |
| Zeilenhöhe in Changelog und Handbuch (Schrift 14) | 21 | 19 |

- **Unverändert bleiben:** Schriftgrößen, Icons, Buttons, Felder, Chips und Werkzeuggruppen (30 bzw. 26), Header mit Logo, Radien, der
  seitliche Fensterrand 8 und feste Maße von Inhalten (z. B. Prompt-Kachel 68).
- Nichts wird abgeschnitten oder ausgeblendet; Trefferflächen bleiben ≥ 26.
- Der Wechsel wirkt sofort in allen Fenstern ohne Verlust von Eingaben, Fokus oder laufender Arbeit; die Wahl wird gespeichert.
- Werte maschinenlesbar in `tokens/derived-tints.json` (`sizes.spacingCompact`, `rowMinHeightCompact`, `tableRowCompact`); Web: `data-spacing="compact"`.

---

## 6. Fensteraufbau und Layout

### 6.1 Hauptfenster (Schema)

```
┌──────────────────────────────────────────────────────────────────────────┐
│ [Logo 44]             [Figur][Simple|Extended]  [⌂ ▤ ⚙ ⏻] ← Header 48   │  Logo öffnet Handbuch
├──────────────────────────────────────────────────────────────────────────┤
│ [Sekundäre Schalter / Felder …]               [▶ Primäraktion] [Status]   │  Steuerzeile
│ ┌ Quelle/Eingabe A ─────────┐  ┌ Quelle/Eingabe B ─────────┐             │  optionale Eingabepanels
│ └───────────────────────────┘  └───────────────────────────┘             │
│ ┌ TITEL ────────────────── [Dropdown] [Werkzeuggruppe] [Zum Neuesten] ┐  │  Arbeitspanel
│ │  Arbeitsinhalt (größte Fläche, ruhig, scrollt intern)               │  │
│ └─────────────────────────────────────────────────────────────────────┘  │
│ [● Rolle Modell ⌄] [● Rolle Modell ⌄]              [CPU ~ 12 % · GPU … ] │  Chip-Zeile
│ Status · nächster Schritt                                                │  Fußzeile
│ ◌ Hintergrundtätigkeit …                         v1.2.3 2026-12-06 … CET │
└──────────────────────────────────────────────────────────────────────────┘
```

- **Header (48, seit 1.6.8; vorher 60):** links Logo 44 (seit 1.6.19, 21.2; 1.6.8–1.6.18: 36; Button „Open manual“/„Anleitung öffnen“). Seit 1.6.20 hat die sichtbare Logofläche (Ink-Bounds, 39 hoch) **auf drei Seiten denselben Abstand von 8**: links zum Fensterrahmen (bündig mit den Arbeitsflächen, 22.2), unten zur Header-Linie und oben zur **Unterkante des Titeltexts** (nicht zur Titelleiste; das Motiv beginnt dafür direkt an der Header-Oberkante). Abnahme ± 1 px per Pixeltest am echten Fenster. Ansichtsschalter und Werkzeuggruppe stehen **am unteren Rand, 5 über der Header-Linie** (wie 6.5), nicht auf der Mitte des Logos. Rechts der Ansichtsschalter (falls es
  Ansichten gibt) und **eine Werkzeuggruppe globaler Aktionen** (z. B. Datenordner, Sonderfunktion, Einstellungen,
  Beenden). Kein App-Name im Header nötig (steht im Fenstertitel). In A und B neutral mit Trennlinie (2.6).
- **Steuerzeile:** sekundäre Schalter/Felder links, die **Primäraktion** rechts (gefüllt, mit Text-Label, z. B.
  „▶ Start recording“), daneben ein Status-Chip. Laufzeitbuttons (Pause/Stop) erscheinen nur, wenn sie sinnvoll sind,
  als eigene Werkzeuggruppe.
- **Arbeitspanel:** Karte mit Radius 6; Kopfzeile mit Abschnittstitel (4) links und lokalen Werkzeugen rechts (eine getönte
  Werkzeuggruppe, davor ggf. ein Dropdown, danach „Jump to latest“ in einer eigenen Werkzeuggruppe, 8 abgesetzt, so hoch wie die Gruppe davor und mit Schrift wie deren Textknopf „AC“ (14 SemiBold, Icon-Button-Farbe; seit 1.6.8, 1.6.1 Standardbutton mit `accent-text`, davor Text-Link). Inhalt ohne zweiten
  Rahmen. Bei Zwei-Spalten-Ansichten (z. B. Original | Übersetzung) bekommt die zweite Spalte eine leichte Fläche
  (`bg-elevated`) statt einer Trennlinie.
- **Chip-Zeile:** Modell-/Ressourcen-Chips links (Kapitel 14), rechtsbündig in derselben Zeile die **Lastanzeige** als
  getönte Gruppe (Kapitel 15). Die Mindestbreite des Fensters wächst so weit, dass beides in eine Zeile passt.
- **Fußzeile:** links oben die Statuszeile („Ready · Start begins recording“), darunter die Aktivitätszeile mit
  drehendem Kreis während Hintergrundarbeit; rechts unten die **Buildkennung als Button → Changelog**.
- **Seitliche Spalten/Drawer** (z. B. Zusammenfassung) öffnen sich **links** oder rechts des Arbeitspanels, verbreitern das
  Fenster statt den Inhalt zu quetschen; im maximierten Fenster wird stattdessen die Arbeitsspalte schmaler. Ein
  Spaltentrenner ist mit Maus und Pfeiltasten verstellbar, Doppelklick setzt zurück.


### Arbeitsfenster tka-ClipTranslate (seit 1.6.13)

- Die Mindestbreite des Windows-Hauptfensters beträgt 536 DIP, abgeleitet aus der bestätigten Referenz. Bestehende größere Fenstermaße werden wiederhergestellt.
- Die Kopfzeile ist 48 DIP hoch, das vollständig anklickbare Logo hat einen 36-DIP-Button (app-spezifische Ausnahme von 6.1). Das sichtbare Motiv wird oben, unten und links mit demselben Abstand gesetzt. Die Kopfwerkzeuge liegen auf der einheitlichen 7-Prozent-Tönung. Die native Titelleiste zeigt den Programmnamen.
- Quellsprache `Auto`; automatische Zielsprache `Auto (ENG)` ohne Erkennung oder bei anderen Ausgangssprachen, `Auto (GER)` bei erkanntem oder gewähltem Englisch. Der Kopf des Ausgabefelds zeigt denselben Zielcode. Eine explizite Zielauswahl wird direkt angezeigt.
- Quell- und Ausgabefeld teilen die Fläche `bg-surface` (weiß in Hell, Anthrazit in Dunkel). Die Trennlinie mit ihrer Maus- und Tastaturfläche belegt die linke Seite der mittleren Zeile. Übersetzen/Abbrechen und die Textwerkzeuge stehen zusammen rechts.
- Die Fußzeile hat regulär zwei Zeilen. Der Modellchip steht mit mindestens 2 DIP Abstand unter dem Ausgabefeld. `attention` kennzeichnet ein geladenes Modell, bei einem installierten Modell nennt der Chip das Laden bei Bedarf. Tätigkeit, Fortschrittsdauer und allgemeine Meldungen verwenden dieselbe Statuszeile neben der Buildkennung.
- Einstellungen öffnen als eigenständiges, wiederverwendetes Windows-Fenster nahe dem Hauptfenster auf dessen Monitor. Die Rubriken Allgemein, Ablauf und Modelle sowie der Changelog-Zugang bleiben verfügbar. „Übernehmen“ speichert und schließt. Die Arbeitsansicht bleibt bis zur Übernahme bedienbar.
- Die Handbuchaufnahmen zeigen A in Hell und Dunkel bei 2× und werden höchstens in ihrer Originalgröße in DIP abgebildet. Designprüfungen decken weiterhin A und B ab. Das Windows-EXE-Standardsymbol ist A, B ist die zweite Ressource. Das Tray-Icon folgt der aktuellen Farbauswahl.
### 6.2 Ansichten „Simple / Extended“ (KANN, empfohlen bei vielen Funktionen)

- Segmentierter Schalter im Header. **Simple** zeigt den Kernablauf mit wenigen Werkzeugen, **Extended** alles.
- Der Wechsel ändert nur die Sichtbarkeit, **stoppt nie laufende Arbeit**; in Simple laufende Extended-Funktionen werden in
  der Fußzeile benannt. Gewählte Ansicht wird gespeichert; Neuinstallationen starten in Simple, Bestandsinstallationen
  behalten ihre bisherige Ansicht.

### 6.3 Nebenfenster

- Einstellungen, Handbuch, Changelog, Dateidialoge der App öffnen **neben dem auslösenden Button auf dem Monitor des
  Hauptfensters** (nie ungefragt auf dem Primärmonitor).
- **Ohne Springen** (seit 1.6.12, MUSS): Position und Größe werden berechnet, bevor das Fenster sichtbar wird (WPF:
  `SourceInitialized`, Höhe nach Inhalt vorab gemessen), und das Fenster erscheint direkt an seinem Platz. Kein
  Verschieben nach dem ersten Frame; Korrekturen danach nur, wenn das Fenster sonst den Arbeitsbereich verließe.
  Abnahme: Rahmen unmittelbar nach dem Anzeigen = Rahmen nach dem Einschwingen = geplanter Platz.
- Fenstergröße/-position des Hauptfensters wird gespeichert und nur wiederhergestellt, wenn der Monitor noch existiert.
- Nebenfenster: Titel „Name · App-Name“, Inhalt mit Rand 16, Inhaltskarte Radius 6 mit Linie, Schließen/Primäraktion unten
  rechts.

### 6.4 Leer- und Hinweiszustände

- Leerer Arbeitsbereich: zentrierter kurzer Satz mit nächstem Schritt („Ready when you are · press Start“), bei
  Zwei-Spalten nur über der ersten Spalte.
- Hinweisleiste (z. B. Audioproblem): `attention-muted`-Fläche, 1 `attention`-Rahmen, Text `attention-text`, Schließen-X.

### 6.5 Tray-Popup-Apps (seit 1.6.3, MUSS für Apps, deren Hauptfläche ein Tray-Popup ist)

Entschieden am 07.12.2026 aus drei gerenderten Varianten (tka-AudioSwitcher). Ersetzt für solche Apps die
Fensterregeln aus 6.1 und 11; was hier nicht steht, gilt unverändert.

- **Breite 380 DIP**, Header 48 mit Logo 36 und gleichem sichtbarem Abstand oben/unten/links (seit 1.6.12; Ausnahme von 6.1, dort Logo 44; Kompakt: Header 44, Logo 36), Header-Werkzeuggruppe
  unten-bündig mit 5 Abstand zur Header-Linie (nicht vertikal zentriert), darunter die Bereiche, unten die Fußzeile (Status links,
  Buildkennung rechts → Changelog, 13.1). Kein X; Klick außerhalb oder Escape blendet aus; Anheften als Umschaltbutton
  in der Header-Werkzeuggruppe.
- **Bereiche flach** untereinander auf `bg-base`: Abschnittstitel (4), Inhalt, darunter eine 1-px-Linie `border-default`.
  **Keine Karten/Panels** im Popup (eine Karte je Bereich wirkte bei 380 DIP eingeengt).
- **Listenzeilen als Ghost-Zeilen:** Ruhe transparent, Hover `ToolHover`, gedrückt `ToolPressed`, gewählt/aktiv
  `accent-muted` + `accent-text` + Name SemiBold (auch „automatisch/nach Priorität“; manuell abweichend
  `attention-muted` + `attention-text`, seit 1.6.10); nicht verfügbare Einträge (z. B. getrennte Geräte) in `text-muted` mit **55 % Deckkraft** für Symbol, Name, Detail und Zeilenstern (seit 1.6.12; vorher nur `text-muted`, kaum vom Normalzustand zu unterscheiden). **Keine getönten
  Kachelzeilen** (`ToolGroup` je Zeile) – sie konkurrieren mit Standardbuttons. Zeilenwerkzeuge (Stern, Griff) als
  Iconbuttons 30 × 30 rechts.
- **Pegel** im Bereichstitel rechts als Segmentlinie (15, Pegelanzeige).
- **Einstellungen als eigenes Fenster neben dem Popup** (seit 1.6.10; 1.6.3–1.6.9 Seite im Popup mit Zurückpfeil):
  normales Fenster mit Titelleiste und X, Titel „Einstellungen · App-Name“, einspaltig ohne Seitenleiste, Breite 420,
  Höhe nach Inhalt (scrollt bei Bedarf), geöffnet direkt links neben dem Popup (rechts, wenn links kein Platz ist),
  ohne gespeicherte Position. Das Popup bleibt mit der Geräteauswahl sichtbar und schließt nicht, solange das
  Einstellungsfenster aktiv ist. Inhalt: Abschnitte mit Abschnittstiteln, Optionszeilen Label links / Auswahlliste
  rechts (Breite 216), Schalter für sofort wirkende Optionen, Erklärtext unter jeder Option. **Alles wirkt live** und
  wird sofort gespeichert; Fußzeile mit Trennlinie: links „Änderungen wirken sofort und werden gespeichert.“
  (12, `text-muted`), rechts **„Übernehmen“** als Primär- und Standardbutton, der das Fenster schließt (Escape und X
  ebenso). Kein „Abbrechen“, da nichts zurückzunehmen ist.
  Die Buildkennung bleibt in der Fußzeile des Popups (keine zweite Kennung im Einstellungsfenster) und ist der **einzige**
  Changelog-Zugang – kein Button „Versionsverlauf anzeigen“ in den Einstellungen (seit 1.6.4; 13.1 zweiter Zugang
  entfällt für Popups). „Handbuch öffnen“ steht als weicher Button im letzten Abschnitt **in derselben Zeile** wie die
  übrigen Aktionen (z. B. „Reihenfolge zurücksetzen …“).
- **Verlaufs- und Protokollabschnitte** (z. B. „Letzte automatische Aktionen“) sind seit 1.6.4 eine **einklappbare
  Gruppe**: Kopfzeile als Ghost-Zeile 30 hoch mit Abschnittstitel links, Anzahl (12, `text-muted`) und gemeinsamem Chevron
  (7.6) rechts; standardmäßig **eingeklappt**, aufgeklappt Chevron 180°; der Zustand gilt bis Programmende und wird
  nicht gespeichert; zugänglicher Status „Eingeklappt“/„Ausgeklappt“, Tooltip „Titel · anzeigen“ mit Anzahl.
- Handbuch und Changelog öffnen als Nebenfenster (6.3) neben dem Popup auf dessen Monitor.

---

## 7. Bedienelemente und ihre Zustände

### 7.1 Zustandsprinzip

Seit 1.5.0 sind die Zustandsflächen **feste Graustufen** aus 2.7 (vorher Alphastufen der Textfarbe, die je nach
Untergrund zusätzliche, kaum unterscheidbare Grautöne erzeugten). Nur der Header nutzt weiter Alpha (Anhang B):

| Zustand | Darstellung |
| --- | --- |
| Ruhe (weicher Button, Gruppe) | `ToolGroup` = `bg-elevated` (seit 1.5.0 feste Graustufe statt 5 % Alpha) |
| Hover | `ToolHover` = `bg-active`, Vordergrund `text-primary` |
| Gedrückt | `ToolPressed` = `border-default` |
| Ausgewählt / eingeschaltet | `accent-muted` (Fläche) + `accent-text` (Vordergrund), Labels SemiBold |
| Tastaturfokus | Ring 2 in `accent` (eigenständig, nicht mit Auswahl verwechselbar) |
| Deaktiviert | Vordergrund `text-muted`; Fläche bleibt Ruhe-Tönung; Tooltip erklärt den Grund (ToolTip auch im deaktivierten Zustand zeigen) |

Kein Element ändert beim Hover seine Größe. Keine Schatten.

### 7.2 Buttons

| Typ | Aussehen | Einsatz |
| --- | --- | --- |
| **Standardbutton (weich)** | Fläche `ToolGroup`, kein Rahmen, Radius 6, Text 14 SemiBold `text-primary`, Padding ≈ 12,6 | alle normalen Aktionen („Choose …“, „Open folder“, „Close“) |
| **Primärbutton** | Fläche `action-primary`, Hover `action-hover`, Text `text-on-action`, kein Rahmen, Radius 6; optional Icon links | genau eine Hauptaktion je Ablauf („Start recording“, „Apply“) |
| **Iconbutton (Ghost)** | einzeln 30 × 30, in Leisten 28 × 26, Icon 20, transparent, Vordergrund `text-muted`; Hover/Gedrückt wie 7.1 | Werkzeuge in Gruppen |
| **Header-Iconbutton** | wie Ghost, aber `HeaderInk` (header-text, seit 1.6.0 in A und B) mit `HeaderHover` 14 % / `HeaderPressed` 26 % von header-text | globale Aktionen |
| **Umschaltbutton** | Ghost; eingeschaltet `accent-muted` + `accent-text` | z. B. Übersetzung an/aus, Seitenspalte offen |
| **Text-Link-Button** | ohne Fläche, `accent-text` | nur für Verweise im Fließtext (nicht für „Jump to latest“, das seit 1.6.8 ein Textknopf in einer eigenen Werkzeuggruppe ist, 6.1) |
| **Navigationszeile** | Ghost, linksbündig, volle Breite; aktiv `accent-muted` + `accent-text` + SemiBold | Seitenliste der Einstellungen |
| **Destruktiv** | neutral (weich) mit klarer Benennung; Bestätigungsdialog nennt Umfang | Löschen, Alles leeren |

Kurze Textkürzel als Iconersatz sind erlaubt, wenn sie besser verstanden werden (z. B. „AC“ für „Clear all“, mit
Tooltip „AC · Clear all · start a new meeting“).

### 7.3 Werkzeuggruppen (Toolbars)

- Fachlich zusammengehörige Iconbuttons stehen in **einer getönten Leiste** (`ToolGroup`, Radius 8, Innenabstand 2,
  4 zwischen Buttons, kein Rahmen). Zwischen Gruppen 8–12.
- Gruppen im Header: `HeaderGroup` aus 7 % `header-text` in A und B, siehe 2.6.
- Eine Gruppe pro Funktionsbereich: z. B. Header-Aktionen · Pause/Stop · Inhaltswerkzeuge (Übersetzen, A−, A+, Kopieren,
  Ordner, Sprecher, AC) · Ergebnis-Werkzeuge.

### 7.4 Segmentierter Schalter (Ansichtswahl)

Spur = getönte Leiste (Radius 8, Innenabstand 2), Segmente transparent (Radius 6, Padding 10,0); Hover = Header-Hover;
**gewähltes Segment erhaben**: Fläche `bg-surface` (Card), Schrift `accent-text` SemiBold. Radio-Semantik.

### 7.5 Eingaben

- **Textfeld:** Fläche `bg-elevated`, Rahmen 1 `border-control` (bleibt – Erkennbarkeit als Eingabe), Radius 6, Höhe 30, Padding 8,0; Hover Rahmen
  `text-muted`; Fokus Ring 2 `accent`. Platzhalter nur als Beispiel; Löschen-X im Feld, wenn sinnvoll.
- **Checkbox:** 16 × 16, Radius 3, Rahmen `border-control`; an: Fläche `accent` + Häkchen in `OnAccent` (automatisch
  Schwarz/Weiß nach Kontrast).
- **Schalter (Switch):** Spur 32 × 20 Radius 10; aus: `bg-elevated` + `border-control`, Knopf `text-muted`; an: Spur `accent`,
  Knopf `OnAccent`. Für sofort wirkende Optionen; Label rechts.
- **Schieberegler/Splitter:** Griff `border-default`, Hover `text-muted`, Ziehen `accent`.

### 7.6 Dropdowns – eine Familie, zwei Rollen

| | Auswahlliste (Feld) | Modell-/Ressourcen-Chip |
| --- | --- | --- |
| Zweck | Wert wählen (Gerät, Sprache, Option) | eine fachliche Ressource wählen (KI-Modell), mit Status |
| Fläche (seit 1.4.1, „D1“) | Fläche `ToolGroup` (= `bg-elevated`), **kein Rahmen**; Hover `ToolHover`; offen Rahmen 1 `accent` | `accent-muted`, **kein Rahmen** (Rahmen `accent` nur bei Hover/Fokus) |
| Radius / Höhe | 6 / 30 | 8 / 30 |
| Inhalt | Wert, Padding 10,4,26,4 | Statuspunkt 8 · Rolle (`text-muted`) · **Name SemiBold** · Zusatz („· not installed“) |
| Chevron | **gemeinsam**: Pfad `M0,0 L4,4 L8,0`, 8 × 4, Strich 1,75 rund, `text-muted`, rechts 10 | identisch |
| Offen | Chevron dreht 180°, Rahmen `accent` | Chevron dreht 180° |

D1 begründet: Der graue 1-px-Rahmen wirkte altmodisch und war das einzige gerahmte Bedienelement neben Textfeldern.
Erkennbar bleibt die Auswahlliste über Tönung, Chevron und Wert; da die 1.3.0-Regel „Steuerelementgrenze ≥ 3:1“ damit
nicht erfüllt ist, MUSS jede App das als Ausnahme führen (Referenz: EX-009) und den Fokusring (2 `accent`) behalten.

**Aufgeklapptes Menü (für beide gleich):** Fläche `bg-surface`, Rahmen 1 `Line`, Radius 8, Innenabstand 4, 4 Abstand zum
Auslöser, max. Höhe ~280 mit Scrollen. **Zeilen:** Radius 6, keine Rahmen, Höhe ≥ 30, Padding 6,4,10,4; Hover `ToolHover`;
gewählter Eintrag `accent-muted` + `accent-text` + **Häkchen** links (Spalte 20). Gruppentrenner als 1-px-Linie
`bg-active`. Der Standardwert trägt „(default)“.

Kontextmenüs verwenden dieselbe Fläche und Zeilenform. Popups ohne Systemschatten.

### 7.7 Chips und Badges

- **Status-Chip** (z. B. Aufnahmezustand): Pille/Radius 8, transparent in Ruhe; bei aktivem Live-Zustand
  `attention-muted` mit `attention-text` und Punkt („● Live“).
- **Badges** in Karten: Radius 8, Padding 7,0,7,1, 12 SemiBold. Rollen: **Active** = `action-primary`/`text-on-action`;
  **Recommended** = `attention-muted`/`attention-text`; **Included/Installed** = `bg-elevated`/`text-muted`.

### 7.8 Tooltips

Fläche `bg-surface`, Rahmen 1 `Line`, Radius 8, Padding 12,8, max. Breite 420–520, Schrift 12 `text-muted`, kein
Schatten. Inhaltsregeln: Kapitel 10.

### 7.9 Scrollbars, Fortschritt

- Scrollbar 12 breit, Spur = Fläche, Griff `border-default` Radius 3 mit Rand 4; Hover `text-muted`, Ziehen `accent`.
- Fortschrittsbalken: Spur `bg-elevated` + Linie, Füllung `accent`, Radius 3; unbestimmt = gleitender Abschnitt.
- Rückstandsbalken (Warteschlangen): 3 hoch, Spur `Line`, Füllung `accent`, nur sichtbar, solange etwas wartet; Tooltip mit
  exakter Menge. Seit 1.6.2 (MUSS): jeder Balken nimmt nur das **erste Drittel** seiner Spalte ein (linksbündig) und läuft
  nie durch Elemente am Rahmenrand (Helferfigur, Buttons); der Füllgrad bezieht sich auf diese kurze Spur.

---

## 8. Funktionsicons (neu seit 1.6.21, MUSS)

**In Ruhe Kontur, eingeschaltet gefüllt.** Ein gemeinsamer Satz aus 73 Icons ersetzt das frühere gefüllte Basisset und alle
Ergänzungsordner. Dateien und Regeln: **`icons/` (Anhang F)**.

- `icons/base/<name>.svg` ist die Kontur (Strich 1,75 im 24er-Raster, runde Enden und Ecken), `icons/base/filled/<name>.svg`
  die gefüllte Fassung (Formen ausgefüllt, reine Linien auf 2,1 verstärkt). Jede App bindet die Dateien unverändert ein.
- Jede Datei enthält **einen gefüllten Pfad** in `currentColor` mit `evenodd`. Kontur-SVGs lassen sich deshalb ohne
  Strich-Unterstützung zeichnen.
- **Wann gefüllt:** ausschließlich bei eingeschalteten Umschaltern, gewählten Zeilen und gesetzten Favoriten. Hover, Druck,
  Primärbutton und laufende Vorgänge ändern nur Farbe und Fläche.
- Darstellung **einfarbig getönt** (Vordergrund des Buttons): `text-muted` in Ruhe, `text-primary` bei Hover,
  `accent-text` wenn eingeschaltet, `HeaderInk` im Header, Weiß auf dem Primärbutton; deaktiviert 55 % Deckkraft.
- Größe: 20 in 28er-/30er-Button (zentriert); 16 in dichten Zeilen und Menüs. Icons werden auf ihrer 24er-Zeichenfläche
  dargestellt, nie auf die Bounding Box gestreckt.
- **Favoritenstern:** gesetzt = gefüllt in `attention` (A Orange `#D9530F`, B Amber), nicht gesetzt = Kontur in `text-muted`;
  nicht verfügbares Gerät 55 % Deckkraft. Mit eingeschriebener Rangzahl **26** im 30er-Button, Zahl 12 SemiBold in `bg-base`,
  ihre Glyphenfläche optisch auf die Sternmitte (12 / 12 im 24er-Raster) zentriert.
- Gleiche Bedeutung = gleiches Icon in allen Apps; die Zuordnung steht in `icons/base/icon-map.json`. Stumm = Symbol mit X bzw.
  Querstrich. Löschen und Entfernen verwenden `trash-clear`.
- Fehlt ein Symbol: erst den Satz prüfen, dann nach `ICON-RULES.md` Abschnitt 4 in **beiden** Fassungen ergänzen; keine Emoji.
  Kurze Buchstabenkürzel (A−, A+, AC) sind zulässig.
- Jedes reine Iconwerkzeug MUSS einen zugänglichen Namen (AutomationProperties.Name / `aria-label`) und einen Tooltip haben.
---

## 9. App-Logo und Programmicon (seit 1.6.0 ohne Hintergrund, MUSS)

Verbindlich: `base/docs/APP-ICONS.md` Abschnitt 0 (ersetzt den dunklen Container aus 1.3.0–1.5.0). Kurzfassung:

1. **Kein Hintergrund** – keine Kachel, kein Container, kein Rahmen, keine Plakette; transparenter Grund überall
   (EXE, Taskleiste, Startmenü, Desktopverknüpfung, Tray, Logo in der App). Die Titelleiste zeigt seit 1.6.1 **kein**
   Logo, nur den Programmnamen (3); das Logo steht groß im App-Header.
2. **Fläche ausnutzen** – Zeichenfläche 256 × 256; das Motiv berührt alle vier Ränder (auch eine runde Form darf das übernehmen).
3. **Baukasten aus Rechtecken** – wenige massive Rechtecke/Quadrate mit Eckradius `radius.md` (6) im 256er-Raster, wie
   Fenster, Panels und Karten; **höchstens sechs Teile**. **Eine runde Form ist erlaubt (seit 1.6.21)**, wenn sie die Aussage
   besser trägt als ein Rechteck (z. B. Lupe, Uhr, Datenträger, Zielpunkt). Dann gilt: genau **eine** runde Form je Logo,
   als Kreis, Ring oder Kreissegment; Ringstärke ≥ 40/256; alle übrigen Formen bleiben Rechtecke mit Radius 6. Keine runde
   Form nur zur Zierde. Nicht erlaubt: Schrägen, Kapseln, gemischte Eckradien, Buchstaben, Verläufe (Ausnahmen in 9.13).
4. **Genau zwei Farben** – tragende Formen in der Grundfarbe (`action-primary`), **genau ein** Element in der
   Akzentfarbe (`attention` des Hellmodus): A `#026FA9` + `#D9530F`, B `#3E7273` + `#92601F` (Token `appIcon`).
5. **Überall gleiche Farben** – Programmicon und App-Logo zeigen in Hell und Dunkel dieselben zwei Werte; keine helle
   Dunkelmodus-Stufe im Logo.
6. **Kontrast** – beide Farben ≥ 3:1 auf `#F3F3F3`, `#FFFFFF`, `#1A1A1A`, `#121212` (automatisch geprüft). Dunkle
   Windows-Taskleiste `#202020`: Grundfarben 2,99:1 – in der Referenz-App als Ausnahme EX-012 dokumentiert.
7. **Strich und Lücke** – tragende Formen ≥ 40/256 breit, Lücken ≥ 14/256 (bei 16 px noch ≥ 2,5 px bzw. ≈ 1 px).
8. **Zustände ohne neue Farbe** – ein Arbeitszustand (z. B. Diktat) **tauscht** Grund- und Akzentfarbe. Der Laufpunkt
   an Taskleiste/Tray bleibt in der Signalfarbe (2.2) und erscheint seit 1.6.8 **auch** auf dem getauschten Diktat-Icon
   (wie bei einer laufenden Aufnahme); der Akzent des Logos blinkt nie.
9. **Asymmetrie ist erwünscht**, wenn sie das Motiv natürlicher macht; Wiedererkennung der Familie entsteht über Radius,
   Farbpaar, Flächenfüllung und genau einen Akzent – nicht über einen gemeinsamen Container.
10. **Mehrgrößen-ICO** 16/20/24/32/40/48/64/128/256 mit Alphakanal aus der Master-SVG erzeugen (Script im Build);
    statische OS-Ressourcen (EXE, Verknüpfung) verwenden seit 1.6.6 das **Standardschema A** als erste Icongruppe
    (Index 0, Windows-Standard); **B liegt als zweite Icongruppe (Index 1) in derselben EXE** und ist über
    Verknüpfung → Eigenschaften → „Anderes Symbol“ wählbar. Weitere Gruppen-IDs größer als die der Standardgruppe,
    damit Explorer A zuerst zeigt. Fenster-/Taskleistenicon und Tray folgen dem gewählten Schema zur Laufzeit.
11. **Logo im Header ist der Hilfe-Einstieg (MUSS):** ein Klick mit der Maus auf das Logo oben links öffnet das Handbuch
    (wie F1). Button so groß wie das Logo (44, seit 1.6.19; Tray-Popups 36), Name „Open manual“ (bzw. „Handbuch öffnen“), Tooltip, Fokus,
    Hover-/Druckzustand. Die **gesamte Logofläche ist Trefferfläche** (seit 1.6.11): das Logobild selbst ist nicht
    trefferfähig, daher braucht die Button-Vorlage einen transparenten Hintergrund (`Transparent`, nicht `null`), sonst
    kommt der Klick nie an. Abnahme per echtem Treffertest (Hit-Test in der Logomitte trifft den Button), nicht nur per
    ausgelöstem Click-Ereignis.
    **Hover und Druck wie die Header-Iconbuttons (seit 1.6.22, MUSS):** bei Hover wird die Logofläche nur **grau
    hinterlegt** (`HeaderHover`, Radius 6), beim Drücken `HeaderPressed` – genau wie die Werkzeuge rechts im Header (7.2).
    **Kein Rahmen und keine Kontur** um das Logo bei Hover oder Druck (vor 1.6.22 erschien in einer Umsetzung ein
    schwarzer 2-px-Rahmen in `HeaderInk`). Ein Ring erscheint nur bei **Tastaturfokus** (Fokusring wie 7.1). Abnahme:
    die Vorlage setzt bei Hover/Druck nur die Fläche; ein Rahmen-Element ist in Ruhe und bei Hover unsichtbar.
12. **Ein Logo je Fenster (Grundsatz, seit 1.6.2 MUSS):** Ist ein großes Logo Bestandteil der App-Oberfläche (Header),
    steht darüber und daneben **kein weiteres Logo** – die Titelleiste trägt nur den Programmnamen, ganz linksbündig,
    ohne Lücke für ein Icon (3). Das Logo wird auch nicht in Fußzeile, Statuszeile oder als Wasserzeichen wiederholt; die
    Helferfigur ist kein Logo. Das Programmicon bleibt, wo das System es braucht (Taskleiste, Alt+Tab, Startmenü, Tray,
    EXE). Nebenfenster ohne eigenes großes Logo zeigen in der Titelleiste ebenfalls nur den Namen.

13. **Bestehendes Logo übertragen (seit 1.6.3, MUSS):** Hat die App schon ein Logo, bleibt dessen **Motiv und
    Silhouette** erhalten (kein neues Motiv ohne Auftrag); übertragen wird nur in die Formensprache aus 1–9:
    - Schrägen und Dreiecke (z. B. Lautsprechertrichter) werden **ein hohes, massives Rechteck** – keine Treppe aus
      schmalen Stufen (wirkt in 16–32 px wie ein Pegel).
    - Ist der Bogen selbst die Aussage, darf er die eine runde Form aus 3 sein. Sonst werden Bögen und Wellen eine **Klammer aus drei Rechtecken** (oben, außen, unten; Stärke 40). Gleichfarbige,
      überlappende Rechtecke gelten als **eine** Form; die Klammer kann so das eine Akzentelement sein.
    - Kein Motiv, das in kleinen Größen wie ein Buchstabe, Möbel oder Gebäude gelesen wird (z. B. Bügel + Ohrmuscheln
      → „T“/Tor); im Zweifel die alte Silhouette näher nachbilden.
    - Auswahl aus **drei gerenderten Entwürfen** (je 16/24/32/48/96 px auf `#F3F3F3` und `#202020`, A und B, dazu der
      Header in der App); das alte Logo zum Vergleich daneben.

**Bestehende Wechselpfeile im App-Logo (seit 1.6.5, MUSS bei Übertragung):**
Die Pfeilspitzen nutzen die klassische schräge Silhouette. Ausschließlich dafür
gilt eine Ausnahme von der Rechteckvorgabe aus Absatz 3 und der Übertragungsregel aus Absatz 13.
Zwei gleich große, waagerechte Pfeile stehen um 180° gegeneinander. Sie bleiben getrennt.
Ein Pfeil trägt die Grundfarbe, der andere den einzigen Akzent aus `appIcon`.
Bei tka-ClipTranslate gilt ausschließlich Variante 3B. Zeichengrund 256 × 256,
Schaftstärke 68, Kopfhöhe 144, Kopfansatz x = 152, zweiter Pfeil um (128, 128) gedreht.
Die Master-SVGs unter `examples/app-logo/tka-ClipTranslate*.svg` sind für dieses Motiv maßgeblich.
App-Header und Programmicon verwenden dieselben Master. Die EXE verwendet bei ClipTranslate A als Standard und B als zweite Symbolgruppe. Das Tray folgt der aktiven App-Variante.

**Referenz tka-DiskMap (seit 1.6.9, „Entwurf 1“, Viertelring):** Transparenter Kreisring ohne Nabe mit separat gezeichnetem Akzentviertel oben rechts. Feste Zeichengrundlage 256 × 256, Mittelpunkt (128, 128), Außenradius 121, Innenradius 66, Ringstärke 55. Zwei gerade Schnitte im Abstand von je 9 Einheiten beiderseits der senkrechten und waagerechten Mittellinie trennen die Segmente oben und rechts durch 18 Einheiten transparente Fläche. Genau zwei deckende Farbflächen und kein Hintergrund. Dies ist die auf DiskMap und seine beiden Master begrenzte Ausnahme von der randfüllenden Geometrie; der Ring selbst ist seit 1.6.21 die in 9.3 erlaubte runde Form. Die Entwurfsvorschau zeigt das Zeichen ab 16 px. Maßgebliche Master sind die Dateien tka-DiskMap-classic.svg (A, Blau–Orange) und tka-DiskMap.svg (B, Petrol–Amber) in examples/app-logo. App-Logo und beide neunfach aufgelösten Windows-Icon-Gruppen stammen aus denselben Mastern. Die EXE liefert A auf Index 0 und B auf Index 1. Für eine Verknüpfung ist B direkt aus derselben EXE wählbar. Im laufenden Programm folgt das Logo dem aktiven Farbschema.

**Referenz tka-AudioSwitcher (seit 1.6.10, „Icon-Vorschlag 2“, Lautsprecher mit zwei Schallbalken; 1.6.3–1.6.9 „Logo 3“
mit Klammer-Welle):** Nach der Vorlage der tka-Icon-Familie (Nutzerentscheidung aus drei gerenderten Vorschlägen).
Ausnahme von Absatz 3 und 13 ausschließlich für dieses Motiv: Korpus und Trichter sind **eine** Pfadform in der
Grundfarbe mit echter Schräge (Trichter als Trapez), alle Ecken mit Radius 6:
`M6,76 H52 L122,18 C126,15 128,17 128,22 V234 C128,239 126,241 122,238 L52,180 H6 C2,180 0,178 0,174 V82 C0,78 2,76 6,76 Z`
(Korpus 52 × 104 bei y = 76, Trichter bis x = 128 über fast die volle Höhe). Akzent: zwei senkrechte Schallbalken
als Rechtecke `rx` 6, Breite 42, Abstand 22: 42 × 112 bei (150, 72) und 42 × 184 bei (214, 36) – der äußere höher.
Das Motiv füllt die Breite 0…256 und ist vertikal zentriert. Dateien: `examples/app-logo/tka-AudioSwitcher.svg` (B)
und `tka-AudioSwitcher-classic.svg` (A); dieselben Master speisen Headerlogo 36, Tray und beide ICO-Gruppen
(EXE: A Index 0, B Index 1). Export-Skripte müssen dafür neben `rect` auch `path` (absolute M/L/H/V/C/Z) rendern.

**Referenz tka-Scribe („Variante C“, Wellenform mit zwei Gipfeln):** fünf Balken 40 breit, Abstand 14
(x = 0, 54, 108, 162, 216), vertikal zentriert, Höhen 120 · 232 · 160 · 256 · 96; Akzentquadrat 40 × 40 bei
x = 216, y = 26 – mit demselben Abstand 14 über dem letzten Balken. Alle `rx` = 6. Dateien:
`examples/app-logo/tka-Scribe.svg` (B) und `tka-Scribe-classic.svg` (A).

```svg
<svg xmlns="http://www.w3.org/2000/svg" width="256" height="256" viewBox="0 0 256 256">
  <rect x="0" y="68" width="40" height="120" rx="6" fill="#3E7273"/>
  <rect x="54" y="12" width="40" height="232" rx="6" fill="#3E7273"/>
  <rect x="108" y="48" width="40" height="160" rx="6" fill="#3E7273"/>
  <rect x="162" y="0" width="40" height="256" rx="6" fill="#3E7273"/>
  <rect x="216" y="80" width="40" height="96" rx="6" fill="#3E7273"/>
  <rect x="216" y="26" width="40" height="40" rx="6" fill="#92601F"/>
</svg>
```

**Neue App:** Motiv aus der Kernaufgabe ableiten, aus Rechtecken/Quadraten mit Radius 6 und höchstens einer begründeten runden Form (9.3) bauen, bis an die Ränder füllen,
genau ein Akzentelement mit funktionalem Sinn (nächster Ton, Cursor, Treffer, Fokus) setzen, in 16/24/32/48 px auf
heller und dunkler Taskleiste prüfen.

---

## 10. Texte, Tooltips, Hilfe und Begriffe

### 10.1 Sprache und Ton

- UI-Sprache je App festlegen (Referenz: Englisch; Dokumentation Deutsch oder Englisch – konsistent je App).
- **Mehrsprachige Apps (seit 1.6.22, KANN; Referenz tka-AudioSwitcher mit Deutsch, Englisch, Spanisch, Französisch,
  Portugiesisch, Chinesisch vereinfacht und Japanisch):** Wenn eine App mehrere Sprachen anbietet, gilt die gewählte Sprache
  **für alles darunter** – Oberfläche, Tray-Menü, Tooltips, Bildschirmleser-Namen, Meldungen, Handbuch und Changelog. Die
  Sprachauswahl (Einstellungen › Interface, nach „Abstände“) nennt jede Sprache in ihrer eigenen Schreibweise („Deutsch“,
  „English“, „Español“, „Français“, „Português“, „中文（简体）“, „日本語“); die Standardsprache trägt den Standard-Zusatz.
  Fehlt eine Übersetzung, erscheint Englisch, und der Selbsttest meldet die Lücke (Abnahme: jede Sprache einmal durch Popup
  und Einstellungen schalten, keine fehlenden Texte). Platzhalter wie `{0}` bleiben in allen Sprachen gleich. Felder und
  Auswahllisten dürfen für längere Übersetzungen breiter werden (gemeinsame Spaltenbreite, Text nie abgeschnitten).
  Chinesisch und Japanisch nutzen die Windows-Schriftrückfälle `Microsoft YaHei UI` bzw. `Yu Gothic UI` hinter der
  UI-Schrift (4); es gibt dafür keine zweite gestaltende Schriftart.
- Knapp, sachlich, freundlich, ohne Anrede; Buttons benennen die Handlung („Start recording“, „Open folder“, „Apply“).
- Mittelpunkt `·` trennt Teilinformationen in einer Zeile: „Ready · Start begins recording“,
  „Not installed · click to download 714 MB“.
- Auslassungspunkte „…“ nur für Vorgänge in Arbeit oder Buttons, die einen Dialog öffnen („Choose …“).
- Einheitliche Begriffe: ein Begriff je Sache in UI, Tray, Tooltip, Handbuch und Changelog. Das Handbuch hat einen
  Abschnitt „Terms“ mit diesen Begriffen.

### 10.2 Tooltips (überall)

**Jedes** interaktive Element, das nicht vollständig selbsterklärend beschriftet ist, hat einen Tooltip. Aufbau:

```
Kurzname · Aktion            ← erste Zeile: was es ist / tut
Ein bis drei Sätze Detail:   ← was passiert genau, was bleibt erhalten,
Bedingungen, Folgen, wo.       wann es wirkt, wo Daten landen
```

Beispiele aus der Referenz:
- „AC · Clear all · start a new meeting\nStops and saves a running recording, then clears transcript, translation and
  summary. Saved recordings are kept.“
- „Drag to resize the summary column · arrow keys resize · double-click resets“
- Modellbewertung: „Quality: 4 of 5 (relative guidance, not a benchmark)“

Regeln: Tooltips auch bei Tastaturfokus und an **deaktivierten** Elementen (Grund der Sperre, z. B. „Recording · model
switching is locked“). Keine Pflichtinformation nur im Tooltip. Lange Tooltips umbrechen (max. Breite 420–520).

### 10.3 Erklärtexte in Einstellungen

Unter jeder Option steht dauerhaft eine kurze Erklärung (12, `text-muted`): was die Option bewirkt, Standardwert
„(default: off)“, Folgen, wann sie wirkt („Takes effect with the next recording“). Kein Umschalter „Erklärungen
anzeigen“ – Erklärungen sind immer sichtbar.

### 10.4 Status- und Fehlermeldungen

- Statuszeile: Zustand · nächster Schritt. Fehler: was ist passiert · was bleibt erhalten · was tun.
- Technische Details separat (Log/Diagnose), nicht als einzige Erklärung.
- Keine modalen Erfolgsdialoge für Routineaktionen.

### 10.5 Eingebaute Hilfe (KANN)

- Hilfenotizen als strukturierte Datei (eine Notiz je Thema/Einstellung) – Quelle für Tooltips, Handbuch und
  einen optionalen In-App-Assistenten.
- Optionaler Hilfeassistent: kleine, ruhige Figur in der Grundfarbe des Schemas (2.5). **Platz (seit 1.4.1, „H1“):**
  Die Figur läuft seit 1.6.8 im **Header links vor dem Ansichtsschalter** (seit 1.6.20 mit 8 Abstand, vorher bündig) auf der
  **Trennlinie zwischen Header und Fenster** (Füße auf der Linie, transparenter Hintergrund, keine eigene Bodenlinie);
  1.5.0–1.6.7 lief sie rechts auf der unteren Rahmenlinie des Arbeitspanels, davor in der Fußzeile. Sie verdeckt keinen
  Inhalt. Klick öffnet ein Hilfe-Panel direkt unter der Figur (rechte Kante bündig mit der Figur); Antworten nur aus den
  eingebauten Hilfenotizen, mit „Show the help note“ und „Go to setting“. Animation nur, wenn Windows-Animationen aktiv.

---

## 11. Einstellungsfenster

```
┌ Settings ─────────────────────────────────────────── v1.2.3 2026-12-06 CET ┐
│ PROGRAM          │ COLOR SCHEME            [A · Orange / Blue (default) ⌄] │
│ ▌General         │ APPEARANCE              [Windows setting           ⌄] │
│ RECORDING        │ WINDOWS STARTUP & TRAY                                 │
│  Recording       │ ☐ Start with Windows · current user (default: off)     │
│  …               │ Erklärung in text-muted …                              │
│ MODELS           │ SHARED FOLDER …          [Feld……………………]               │
│  Models          │ [Choose …] [Open folder]                               │
│ [View changelog] │                                              [Apply]   │
└──────────────────┴────────────────────────────────────────────────────────┘
```

- **Seitenleiste** links (~200–280): Gruppen mit Überschriften (12 SemiBold, `text-muted`, normale Schreibweise), darunter Seiten als
  Ghost-Navigationszeilen (MinHeight 30); offene Seite `accent-muted` + `accent-text` + SemiBold. Jede Seite ist immer
  gelistet (keine versteckten Seiten). Reihenfolge nach Arbeitsablauf.
- **Erste Seite „General“** beginnt mit Farbschema, Erscheinung und Abständen (5.1; Vorschau wirkt sofort im ganzen Programm).
- **Optionszeilen:** Label (14 SemiBold) links, Auswahl rechts (Dropdown 30); oder Abschnitt mit Abschnittstitel, Optionen
  darunter, Erklärtext immer sichtbar.
- **Unterreiter** innerhalb einer Seite (z. B. Modellrollen): getönte Ghost-Buttons, aktiver Reiter `accent-muted` +
  `accent-text`.
- **Fußzeile:** links „View changelog“ (weicher Button), rechts **Apply** (Primär). Seiten, die sofort wirken, sagen das
  ausdrücklich („Changes on this page take effect immediately“). Verhalten einheitlich.
- **Buildkennung** oben rechts (12, `text-muted`).
- Standardwerte in Listen sind mit „(default)“ markiert.

---

## 12. Handbuch („Introduction & Manual“ / „Kurzvorstellung & Anleitung“)

### 12.1 Grundsätze

- **Offline und vollständig mitgeliefert**: als HTML-Ordner neben der App (`Manual/index.html` mit lokalen Bildern, ohne
  externe Fonts/Links-Abhängigkeit) **und** als eingebettete Fassung in der App (Fallback).
- **Eine Quelle**, aus der beim Release HTML und die In-App-Fassung (z. B. JSON-Knotenbaum für einen nativen Viewer)
  generiert werden. Die Buildkennung steht im Handbuch und MUSS zur App passen (sonst eingebettete Fassung verwenden).
- **Öffnen:** Klick auf das Logo im Header; eigenes Fenster „Introduction & Manual · App“ (≈ 960 breit, 90 % Höhe),
  Kopfzeile „App · Buildkennung“ + Close; Inhalt als Karte (Radius 6, Linie), App-Theme (Hell/Dunkel, Schema).
- Aus der Nutzersicht geschrieben, aufgabenorientiert, knapp; Englisch oder Deutsch (eine Sprache je App). Mehrsprachige
  Apps (10.1) liefern Handbuch und Changelog in **jeder** UI-Sprache (`index.html` Englisch, `index-<code>.html` sonst,
  `CHANGELOG.<code>.txt`) mit Screenshots in der jeweiligen Sprache; die App öffnet die Fassung der gewählten Sprache.
- **Echte Screenshots** der aktuellen App, beim Release automatisch erzeugt (Vorschau-Modus, 2 Schemata × 2 Modi
  verfügbar), mit kurzer Bildunterschrift; nie fremde oder veraltete Versionen als aktuell zeigen.
- **Alle Handbuch-Screenshots im Standardschema A** (Blau/Orange, seit 1.6.11, MUSS): einheitliches Bild, standardmäßig
  im hellen Modus; ein Beispiel für den dunklen Modus ebenfalls in A. Schema B wird im Text beschrieben, aber nicht
  abgebildet. Das gilt auch für die englische Fassung, Einstellungen, Changelog und Detailbilder. Abnahme: die
  Bild-Liste des Handbuchs enthält nur A-Aufnahmen, und keine Aufnahme enthält die Grund- oder Akzentfarbe von B.

### 12.2 Aufbau (Reihenfolge, je App anpassen)

1. **Startseite:** Titel + ein Satz Nutzen; 2–4 **Karten nebeneinander** mit den Hauptanwendungen (je Überschrift + ein
   Satz + Button „zum Kapitel“); darunter eine **Inhaltszeile** mit Trennern (`·`) zu allen Kapiteln.
2. *Warum der Name?* (KANN, kurz)
3. **So funktioniert es** – Ablauf mit einem durchgehenden **Beispiel** und 1–3 **Flussdiagrammen** (volle Breite).
4. **In 5 Minuten starten** – nummerierte Schritte.
5. **Ansichten** (falls Simple/Extended).
6. **Das Fenster im Überblick** – Screenshot + Tabelle „Bereich → was er tut“ (Header, Steuerzeile, Arbeitsbereich,
   Chip-Zeile und Fußzeile, Tray/Taskleiste, Fensterposition und Beenden).
7. **Ein Kapitel je Hauptfunktion** – Zweck, Schritte, „Good to know“, Grenzen.
8. **Modelle: welches wofür?** – Tabelle der Modelle (Rolle, Stärke, Größe, mitgeliefert/optional), Herunterladen und
   Löschen, Prüfung per SHA-256, Speicherbedarf.
9. **Einstellungen im Überblick** – Seite → wichtigste Optionen.
10. **Wo liegen meine Dateien?** – Ordner, Dateinamen, lange Vorgänge, Aktualisieren und Verschieben (portabel).
11. **Häufige Fragen (FAQ).**
12. **Für Fortgeschrittene / Technik** – Modelle, Laufzeiten, Diagnose.
13. **Hilfeassistent** (falls vorhanden).
14. **Begriffe (Terms)** – die einheitlichen UI-Begriffe.
15. **Grenzen und Datenschutz** – was lokal bleibt, was nicht geprüft ist, Messwerte vs. Erwartungen.
16. Fußzeile: Buildkennung · Zeitzone · „Offline document without external fonts …“

### 12.3 Gestaltung

Gleiche Tokens und Schrift wie die App; Hell/Dunkel; Hinweisboxen getönt (`accent-muted` bzw. `attention-muted`) ohne
Schatten; Tabellen schlicht; Bilder max. 420 breit (Diagramme/Fensterbilder volle Breite ≤ 900); Codes/Pfade in der UI-Schrift auf `bg-elevated`.
**Bilder nie vergrößern** (seit 1.6.12, MUSS): Screenshots werden in **doppelter Auflösung** (2×, 192 DPI) aufgenommen und
in ihrer **Originalgröße in DIP/CSS-px** gezeigt, nur verkleinert (scharf bis 200 % Anzeigeskalierung). HTML: jedes `<img>`
erhält beim Build `width`/`height` = DIP-Größe aus dem PNG; nativer Viewer: `MaxWidth` = DIP-Breite,
`StretchDirection=DownOnly`, `BitmapScalingMode=HighQuality`. Abnahme: Aufnahme 2×, Bild nie breiter als seine DIP-Größe.

---

## 13. Changelog

### 13.1 Zugang

- **Buildkennung rechts unten im Hauptfenster** ist ein Button (volle Trefferfläche, Name „Version and build date – view
  changelog“, Tooltip „View changelog“). Seit 1.6.20: Höhe 24, Innenabstand 8,0, Radius 6; bei Hover **graue Fläche `ToolHover`**
  und Schrift `text-primary`, gedrückt `ToolPressed`. **Keine Unterstreichung.**
- Zweiter Zugang: **„View changelog“** links unten im Einstellungsfenster.
- Kein eigener Changelog-Button im Header.

### 13.2 Dateiformat (MUSS, automatisch getestet)

```
v0.12.9.6 2026-12-06 17:44 CET
                                        ← genau eine Leerzeile
- Drop-downs: lists and model chips share height, corners and chevron
- Load display: CPU, GPU, SSD, RAM as tinted group at the end of the chip row
                                        ← genau zwei Leerzeilen vor der nächsten Version

v0.12.9.2 2026-12-06 09:35 CET

- …
```

- Neueste Version oben. Kopfzeile `v<Version> <JJJJ-MM-TT> <HH:MM> <CET|CEST>` (Europe/Berlin, Buildzeit).
- Danach **nur „- “-Stichpunkte**, kein Fließtext, keine Unterüberschriften, keine Tabs, LF-Zeilenenden.
- Stil: kurze Stichwortzeilen, Bereich vorweg: „Bereich: Änderung“ („Fix: …“, „Settings: …“, „New: …“). Eine Zeile je
  Änderung, keine Prosa, keine internen Klassennamen. Gemessenes von Erwartetem trennen („not yet measured“).
- Alte Historie bleibt erhalten (ggf. einmalig in dieses Format überführen, Inhalt nicht kürzen).
- **Arbeitsablauf:** Während der Entwicklung sammeln sich Einträge in `release/next-changes.txt`; das Release-Skript setzt
  Kopfzeile + Einträge oben in `CHANGELOG.txt` ein, normalisiert das Format und leert `next-changes.txt`. Gescheiterte
  Releases entfernen ihren Block wieder.

### 13.3 Changelog-Fenster

Titel „Changelog“ (20 SemiBold), darunter Karte (Radius 6, Linie, Fläche `bg-surface`) mit scrollendem Text; unten rechts
„Close“ (Primär, Esc schließt). Darstellung: Versionskopf in **14 SemiBold `accent`**, oben 20 / unten 6 Abstand;
Stichpunkte als Liste mit Punkt, hängender Einzug (umgebrochene Zeilen unter dem Text), Zeilenhöhe 21, Schrift 14.
Fenster ≈ 600 × 640, max. 90 % des Arbeitsbereichs, öffnet neben dem auslösenden Button.

---

## 14. Offline-KI-Modelle: Präsentation und Auswahl

### 14.1 Katalogdaten je Modell (MUSS)

| Feld | Beispiel / Regel |
| --- | --- |
| `id`, Anzeigename | „Parakeet Ultra“ |
| Rolle | Transcription · Summary · Translation · … |
| Zweckzeile (1 Satz) | „25 languages · original language · Moondream post-trained Parakeet TDT v3“ |
| Qualität, Geschwindigkeit | je **1–5**, relative Einordnung mit Quellen und Datum (offline hinterlegt) |
| Größe | Downloadgröße („714 MB“, „2.5 GB“) |
| mitgeliefert / optional, empfohlen | steuert Badges |
| exakte Identität | Datei, Variante, Quantisierung, Lizenz, Quelle (gepinnte URL), **SHA-256** |
| Speicherbedarf | für Hinweis „large for the memory of this PC“ |
| Prozessor | Auto / CPU / GPU (falls relevant) |

### 14.2 Modell-Chip (Auswahl im Arbeitsfenster)

- Steht in der **Chip-Zeile** unter dem Arbeitspanel (eine je Rolle; Rollen, die gerade nicht genutzt werden, sind
  ausgeblendet). Aussehen: 7.6 (accent-muted, 30 hoch, Radius 8, Chevron).
- Inhalt: **Statuspunkt** – seit 1.5.0 zeigt er, ob das Modell **im Arbeitsspeicher** ist: `action-primary` (A Dunkelblau,
  B Dunkelpetrol) = installiert, nicht geladen (auch während Download und Laden); `attention` (A Orange, B Amber) = geladen;
  `text-muted` = nicht installiert. Tooltip und zugänglicher Name nennen den Zustand („Loaded in memory“, „Installed · not
  loaded yet (loads when needed)“, „Not installed“). Geladen heißt: der Modellprozess hat „bereit“ gemeldet und läuft; er
  wird freigegeben, wenn der Prozess endet. Danach
  Rolle in `text-muted`, **Modellname SemiBold**, Zusatz „· not installed“ / „· downloading“ / „· loading“.
- Gesperrt (z. B. während einer Aufnahme): deaktiviert mit Tooltip-Grund.

### 14.3 Modellmenü (aufgeklappt)

- Popup über/unter dem Chip, Fläche `bg-surface`, Radius 8, Breite ≈ 380–520. **Installierte Modelle zuerst**, Trennlinie,
  dann herunterladbare.
- **Je Modell eine Karte als Zeile** (rahmenlos, Hover `ToolHover`, gewählt `accent-muted`):
  - Zeile 1: **Name** (14 SemiBold) + Badges **Active** / **Recommended** / **Included** bzw. **Installed**.
  - Zeile 2: Zweckzeile (12, `text-muted`).
  - Zeile 3: **Quality ▮▮▮▮▯ · Speed ▮▮▮▮▮ · Größe** – je 5 Segmente (56 × 4, Abstand 2, Radius 2) in `attention`, leere
    Segmente `Line`; Tooltip „Quality: 4 of 5 (relative guidance, not a benchmark)“.
  - optional: Speicherhinweis (`attention-text`).
  - Zustandszeile (12 SemiBold `attention-text`), nur wenn nicht installiert: „Not installed · click to download 714 MB“ /
    „Downloading 42 % · 300 MB of 714 MB · click to pause“ / „<Fehler> · click to continue“.
  - Papierkorb rechts (Ghost) für löschbare Modelle; Bestätigung nennt Größe; Modell in Verwendung und Standardmodell
    geschützt (Tooltip nennt den Grund); von anderen Modellen geteilte Dateien bleiben.
  - Tooltip der Zeile: exakte Identität inkl. SHA-256.
- **Klick:** installiertes Modell → wählen und Menü schließen. Nicht installiertes → Download starten (bzw. pausieren),
  **niemals** auswählen, solange es nicht geprüft vorhanden ist.
- Fußbereich: Hinweis „Quality and speed are relative guidance · speed = processing, not first-text delay“ und Button
  „About ratings & exact model files“ (Belege, Quellen, Datum, Hashes, Lizenzen).

### 14.4 Download und Verwaltung

- Downloads fortsetzbar, mit Pause; **SHA-256-Prüfung vor Verwendung**; klare Meldung bei Stillstand (z. B. 60 s ohne
  Daten), Teildatei bleibt erhalten.
- Einstellungen › **Models**: eine Seite mit Unterreitern je Rolle (gleiche Karten), Speicherbelegung, Prozessorwahl;
  Löschen und Herunterladen auch dort.
- Vor dem Laden: Speicherprüfung; bei Knappheit Warnung in der Statuszeile mit Tipp (Programme schließen, kleineres Modell).
- Bestehende Modelle und Nutzerwahl bleiben bei Updates erhalten.

---

## 15. Status, Fortschritt, Live-Zustände und Lastanzeige

- **Laufzustand** immer als Text + Symbol: Status-Chip „● Live“ (`attention-muted`), „Paused“, „Finishing …“.
  Nachbearbeitung wird nie als laufende Aufnahme dargestellt.
- **Signalpunkt** (Aufnahme) in der Signalfarbe (2.2; A Orange, B Amber), auch als Overlay an Taskleiste und Tray.
- **Schwebende Aufnahme-Pille** (KANN, z. B. Diktat; seit 1.6.8): Aktionsknöpfe als gleich große Kreise (30) ohne Ring,
  6 Abstand, 18er Linienicons aus der App-Ikonografie; Hauptaktion in der Grundfarbe, die übrigen auf `bg-elevated`. Die
  Pille wird erst sichtbar, wenn sie für den neuen Inhalt gemessen und platziert ist (nie mit Bild oder Größe der letzten
  Anzeige).
- **Pegelanzeige (seit 1.6.3 Standardform):** Segmentlinie 120 × 10 aus 24 Segmenten, rechts im Bereichs-/Paneltitel mit
  Label „Pegel“ (11, `text-muted`). Gefüllt `action-primary` (Grundfarbe, 2.5), die letzten zwei Segmente `attention`,
  leer `border-default`, gehaltene Spitze 2 breit `text-muted` (≈ 0,5 s halten, dann abfallen); logarithmisch −60…0 dBFS;
  ohne Signal, stumm oder nicht verfügbar 40 % Deckkraft, Zustand als Tooltip/zugänglicher Status („Kein Signal“,
  „Stumm“). Nur lesend, nur während sichtbar abgetastet. Die 7-Balken-Form nur bei < 60 DIP Platz.
- **Aktivitätszeile** in der Fußzeile: drehender Kreis + Tätigkeit + verstrichene Zeit, nur während Arbeit.
- **Live-Inhalt:** neue Inhalte erscheinen unten; beim Lesen älterer Teile kein Zwangs-Scrollen; „Jump to latest“
  erscheint. Vorläufiger Text ist als „in progress“ gekennzeichnet (nicht nur grau).
- **Rückstandsbalken** (3 hoch) unter dem Arbeitspanel nur, solange etwas wartet; Tooltip mit Menge; je Spalte nur das
  erste Drittel (7.9), damit nichts am Rahmenrand verdeckt wird.
- **Abgeleitete Live-Inhalte** (z. B. Übersetzung, Zusammenfassung) folgen der Primärverarbeitung in **kleinen Blöcken**
  (Richtwert höchstens drei Sätze, auch bei nur einem Sprecher), damit sie zeitnah erscheinen. Die Primärverarbeitung
  (z. B. Transkription) hat Vorrang; ein Rückstand dort pausiert die abgeleitete Arbeit sichtbar (Tooltip „paused …“).
- **Lastanzeige (KANN, nur in der Ansicht Extended):** CPU · GPU · SSD · RAM als **Werkzeuggruppe** (`ToolGroup`); **Klick, Enter oder
  Leertaste öffnen den Task-Manager des Systems** (Hover `ToolHover`, Handcursor, Fokusring, Tooltip „· click opens Task
  Manager“), in Simple ausgeblendet, am rechten Ende der Chip-Zeile, Höhe **exakt** wie
  die Chips (30, oben bündig, seit 1.4.1 getestet), Kurven bleiben sichtbar, Radius 8, Padding 8,0. Je Wert: Label (11,5 `text-muted`) · Mini-Kurve der letzten 60 s (28 × 12, Strich
  1,2 `text-muted`, Grundlinie `Line`) · Wert (11,5 Medium `text-muted`, tabellarisch, „12 %“, SSD in MiB/s).
  Chips und Lastanzeige stehen in **einer Zeile**; die Mindestbreite des Fensters hält dafür Platz frei. Platzmangel: zuerst Zustandswörter („· not installed“) weglassen, dann Modellnamen **in der Mitte kürzen** („Whisp…Turbo“, Anfang und Ende bleiben, voller Name als Tooltip), dann Kurven weglassen, zuletzt eigene rechtsbündige Zeile. Wert direkt (3) hinter der Kurve, linksbündig. Tooltip erklärt die Werte. Abtastung 1 s nur sichtbar.

---

## 16. Windows-Verhalten

- **Portabel:** App-Ordner enthält Programm, Daten, Einstellungen (`<App>.json`), Modelle; Pfade relativ zum App-Ordner;
  verschiebbar. Einstellungen werden bei Beschädigung gesichert (`.corrupt-<Zeit>.json`), nie still überschrieben.
- **Tray:** X versteckt in den Tray (laufende Arbeit geht weiter) – das wird erklärt; Doppelklick öffnet; Tray-Menü mit
  Hauptaktionen und „Fully quit application“; der Ein/Aus-Button im Header beendet wirklich (speichert vorher).
- **Start mit Windows** optional (aktueller Benutzer, Standard aus), startet minimiert im Tray ohne schwarzes Fenster.
- **Eine Instanz:** zweiter Start holt das vorhandene Fenster; Befehle über einen nur für den Benutzer zugänglichen Kanal.
- **Taskleiste:** Sprungliste mit Hauptaktionen; Overlay-Punkt bei laufender Arbeit.
- **Monitore:** siehe 6.3.
- Nie fremde Prozesse/Systemdateien verändern; das laufende Programm wird von Build-/Aufräumschritten nicht beendet.

---

## 17. Buildkennung, Versionen, Releases

- Kennung rechts unten, 12, `text-muted`: `v<Version> <JJJJ-MM-TT> <HH:MM> <CET|CEST>` (Buildzeit Europe/Berlin aus
  zentralen Buildmetadaten, nie Startzeit). Kleingeschriebenes „v“.
- Dieselbe Kennung im Einstellungsfenster (oben rechts), im Handbuch und als erste Changelog-Zeile.
- Releases als eindeutig benannte, unveränderliche ZIPs (`<App>-v<Version>-<JJJJMMTT-HHMM>-<Zone>.zip`), Build erst nach
  bestandenen Tests (Unit, UI, Paketprüfung), dann Bereitstellung.

---

## 18. Bewegung und Effekte

Keine Schatten, Verläufe, Glas- oder 3D-Effekte in eigenen Controls; Popups ohne Schatten. Übergänge funktional
100–150 ms. Dauerschleifen nur fachlich (Fortschritt, Pegel) oder dezent (Hilfefigur) und nur bei aktivierten
Windows-Animationen. Reduzierte Bewegung respektieren.

---

## 19. Qualitätssicherung und Tests

- **Vorschau-Modus** der App, der jede Ansicht/jeden Dialog in Schema × Modus als PNG rendert (für Review, Handbuch,
  Regressionsvergleich).
- **Automatische UI-Tests** (jede Release):
  - keine sichtbar umrandeten Buttons/Iconbuttons (Rahmen-Alpha 0),
  - Werkzeuggruppen getönt (Alpha > 0 und klein), ohne Rahmen,
  - gemessener Kontrast aller freigegebenen Textpaare in allen vier Paletten (inkl. Header-Ausnahme A),
  - Dropdown-Feld und Chip: gleiche Höhe, gleicher Chevron, Radien 6/8; Menüzeilen mit Häkchen,
  - seit 1.4.1: jedes sichtbare Button/Feld/Auswahlliste 30 hoch, Buttons in Leisten 26, Leisten 30; Chip und
    Lastanzeige gleich hoch und oben bündig; Auswahlliste mit `ToolGroup`-Fläche und transparentem Rahmen;
  - seit 1.5.0: Paletten haben genau die 23 Rollen aus Anhang A (zusammengelegte fehlen); Leisten = `bg-elevated`;
    Lastanzeige nur in Extended, Klick öffnet den Task-Manager; Pegel ohne Kasten; Modellpunkt Primärfarbe/Aufmerksamkeit
    je nach „geladen“; Hilfekasten bündig rechts;
    Helferfigur vor dem Ansichtsschalter auf der Header-Linie; Logo-/Icon-Balken = `action-primary` (gleicher Hexwert),
  - Einstellungen: genau eine aktive Seite, Seitenzeilen als Navigation,
  - Schemawechsel ohne Moduswechsel/Arbeitsverlust,
  - Changelog-Format (Kapitel 13.2),
  - Handbuch- und App-Buildkennung identisch,
  - seit 1.6.3: Logo-SVG aus Rechtecken `rx` 6 und höchstens einer runden Form (9.3), füllt 0…256 in beiden Achsen, genau Grundfarbe + Akzent (= Tokens), keine
    Kachel, ≥ 3:1 auf den vier Prüfflächen; ICO 16–256 mit transparenten Ecken; DiskMap-Viertelring gemäß 9.13 statt Rechteckform und randfüllender Geometrie; tka-AudioSwitcher-Lautsprecherpfad gemäß 9.13 (seit 1.6.10) statt Rechteckform, füllt nur die Breite; Leisten 30 mit Buttons 28 × 26;
    Standardbuttons 30; Schema A zuerst und als Standard markiert.
- Abnahme: beide Schemata × beide Modi, Tastaturbedienung, vergrößerte Schrift, relevante Betriebszustände
  (leer, laufend, pausiert, Fehler). Nicht Geprüftes wird ausdrücklich benannt.
- Jeder nachgewiesene Fehler bekommt einen Regressionstest.

---

## 20. Abweichungen dokumentieren

Jede bewusste Abweichung steht in `EXCEPTIONS.md` der App:

| ID | Kernregel | Ersatzregel / Bereich | Warum | Prüfung / Nachweis | Gültig bis / verantwortlich |
| --- | --- | --- | --- | --- | --- |

Bei Konflikt mit einer Designregel: Regel konkret nennen, gezielte Lösung vorschlagen, nicht still überschreiben.
Typische Ausnahmen aus der Referenz: (bis 1.6.7 Markenheader 60 statt 48, seit 1.6.8 regulär 48); nur Desktop-compact; EXE-Icon
statisch A mit B als zweiter Gruppe; (bis 1.5.0: Header A weiß auf abgedunkelter Leiste, seit 1.6.0 aufgehoben); Programmicon-Grundfarbe auf dunkler Taskleiste 2,99:1 (EX-012); eigene Hilfefigur ohne Paletten-Icon; Kontrastthemes noch offen; seit 1.4.1 Auswahllisten ohne 3:1-Rahmen (D1) und die Farbregel 2.5 als Ersatz der 1.3.0-Logo- und Aktionsfarben; seit 1.5.0 feste Graustufen statt Alpha-Tönungen und die zusammengelegten Rollen (2.7).

---

## Anhang A · Tokens (sRGB)

| Token | classic-light | classic-dark | quiet-light | quiet-dark |
| --- | --- | --- | --- | --- |
| bg-base | #F5F5F5 | #121212 | #F5F5F5 | #121212 |
| bg-surface | #FFFFFF | #1A1A1A | #FFFFFF | #1A1A1A |
| bg-elevated | #EBEBEB | #242424 | #EBEBEB | #242424 |
| bg-active | #E0E0E0 | #2E2E2E | #E0E0E0 | #2E2E2E |
| border-default | #D4D4D4 | #333333 | #D4D4D4 | #333333 |
| border-control | #767676 | #808080 | #767676 | #808080 |
| text-primary | #141414 | #F0F0F0 | #141414 | #F0F0F0 |
| text-muted | #595959 | #A0A0A0 | #595959 | #A0A0A0 |
| action-primary | #026FA9 | #026FA9 | #3E7273 | #3E7273 |
| action-hover | #025E90 | #025E90 | #356162 | #356162 |
| text-on-action | #FFFFFF | #FFFFFF | #FFFFFF | #FFFFFF |
| accent | #026FA9 | #55B5E7 | #3E7273 | #82B8B8 |
| accent-muted | #E0F2FE | #0D2538 | #E2EEEE | #1C3030 |
| accent-text | #025E90 | #55B5E7 | #356162 | #82B8B8 |
| attention | #D9530F | #D9530F | #92601F | #D5AC70 |
| attention-muted | #FFEDD5 | #2E160B | #F4EBDD | #332A1D |
| attention-text | #9A3412 | #F0AC82 | #754B19 | #D5AC70 |
| success / success-text | #059669 / #046444 | #10B981 / #10B981 | #059669 / #046444 | #10B981 / #10B981 |
| error / error-text | #DC2626 / #A91C1C | #EF4444 / #FCA5A5 | #DC2626 / #A91C1C | #EF4444 / #FCA5A5 |
| header-bg | #FFFFFF | #1A1A1A | #FFFFFF | #1A1A1A |
| header-text | #141414 | #F0F0F0 | #141414 | #F0F0F0 |

Seit 1.4.1 enthalten die Primärfarbzeilen nur noch die drei Stufen aus 2.5 (Grundfarbe, Tönung, helle Stufe) plus den abgeleiteten Hoverton. Seit 1.6.0 Programmicon/App-Logo (`appIcon`): A `#026FA9` + `#D9530F`, B `#3E7273` + `#92601F`, kein Hintergrund, Radius 6; `logoVariants` (mit Container `#1A1A1A`) gilt nur noch für die Familienlogos 1.3.0. Header in A seit 1.6.0 neutral. Seit 1.5.0: 23 Rollen je Palette; entfallen sind `border-subtle` (→ bg-active), `border-strong` (→ border-default), `text-secondary` (→ text-muted), `border-brand` (= action-primary), `chart-*` und `overlay` (ungenutzt).

Maschinenlesbar: `tokens/tka.tokens.json` (maßgeblich) und `tokens/derived-tints.json`.

## Anhang B · Abgeleitete Tönungen (nur Alpha vorhandener Tokens)

| Ressource | Formel | Verwendung |
| --- | --- | --- |
| `ToolGroup` | **bg-elevated** (fest, seit 1.5.0) | Werkzeugleisten, weiche Buttons, Auswahllisten, Lastanzeige |
| `ToolHover` | **bg-active** (fest) | Hover von Buttons, Menüzeilen, Modellzeilen, Lastanzeige |
| `ToolPressed` | **border-default** (fest) | Gedrückt |
| `HeaderGroup` | header-text · 7 % (seit 1.6.0 in A und B) | Leisten im Header |
| `HeaderHover` | header-text · 14 % | Hover im Header |
| `HeaderPressed` | header-text · 26 % | Gedrückt im Header |
| `HeaderTrack` | header-text · 35 % | Spur-/Trennelemente im Header |
| `HeaderInk` | header-text | Icons und Schrift im Header |
| `HeaderLine` | border-default (A und B) | Linie unter dem Header |
| `Signal` | attention (A Orange, B Amber) | Aufnahme-/Live-Punkt |
| `OnAccent` | Schwarz `#121212` oder Weiß, je höherer Kontrast zu accent | Häkchen/Knopf auf accent |
| `Clear` | transparent | rahmenlose Zeilen |
| `success-muted` | success · 14 % (seit 1.6.3) | Fläche einer aktiven Zeile im Zustand „Erfolg“; Schrift `success-text`. Seit 1.6.10 **nicht** für automatische Auswahl: eine automatisch bzw. nach Priorität gewählte aktive Zeile ist `accent-muted` mit `accent-text` (A hellblau, B petrol), eine manuell abweichende `attention-muted` mit `attention-text` (A orange, B amber) |

## Anhang C · Maße (DIP)

| Element | Wert |
| --- | --- |
| Header | 48 (seit 1.6.8); Logo-Button 44, sichtbar 39, Abstand 8 auf drei Seiten; Werkzeuge 5 über der Header-Linie (seit 1.6.20); Tray-Popups Logo 36 |
| Bedienelement-Höhe (alle) | **30** (Button, Primär/Start, Textfeld, Auswahlliste, Chip, Lastanzeige, Leiste, Segmentspur) |
| Iconbutton | einzeln 30 × 30 (Padding 6); in Leiste 28 × 26 (Padding 5,4), Icon 20 |
| Button-Padding | 12,0 (Primär), vertikal immer 0 |
| Dropdown-Feld / Chip | 30 |
| Menüzeile | ≥ 30 |
| Werkzeugleiste | Radius 8, Innenabstand 2, 4 zwischen Buttons, 8–12 zwischen Gruppen |
| Panel | Radius 6, Rahmen 1, Innenabstand 16 |
| Fenster-Innenrand (Dialoge) | 16 |
| Popup/Menü/Tooltip | Radius 8, Innenabstand 4 (Menü) bzw. 12,8 (Tooltip) |
| Seitenleiste Einstellungen | 200–280, Zeilen ≥ 30 |
| Fokusring | 2 |
| Bewertungssegmente | 5 × (≈10 × 4), Abstand 2, Radius 2, Gesamtbreite 56 |
| Lastanzeige | Höhe = Chip (30), oben bündig · Label 27 · Kurve 28 · 3 · Wert 32 (linksbündig) · Abstand 10 · Innenabstand 8 |
| Helferfigur | im Header links vor dem Ansichtsschalter, Abstand 8 (seit 1.6.20), Füße auf der Header-Trennlinie (seit 1.6.8); Hilfe-Panel öffnet darunter, rechtsbündig mit der Figur |
| Pegelanzeige | **Standard seit 1.6.3:** Segmentlinie 120 × 10, 24 Segmente (Abstand 2), ohne Hintergrundkasten; nur wo < 60 DIP frei sind: 7 Balken 3 breit, Abstand 4, Höhe 18 (Referenz-App) |

## Anhang D · Referenz-Snippets (WPF)

Vollständige Referenzimplementierung in `reference-wpf/` (aus tka-Scribe, nur als Vorlage – an die Ziel-App anpassen,
nicht ungeprüft kopieren):

Schrift und Icons in diesen Auszügen sind noch auf dem Stand vor 1.6.21; maßgeblich sind Kapitel 4 und 8.

- `AppTheme.cs` – Tokens laden, Ressourcen setzen, abgeleitete Tönungen, DWM-Titelleiste, Kontrastfunktionen.
- `Iconography.cs` – Funktionsicons aus SVG laden, App-Logo aus der Master-SVG zeichnen (Diktat: Farbtausch).
- `make-icon.ps1` – Mehrgrößen-ICO mit Alphakanal aus der Logo-SVG.
- `PrecisionStyles.cs` – alle Control-Templates (Buttons, Ghost, Gruppen, Segment, ComboBox, Menüzeilen, Textfeld,
  Checkbox, Switch, Scrollbar, Tooltip, Fortschritt).
- `ModelCards.cs` – Modell-Chip, Karte, Badges, Bewertungssegmente, gemeinsamer Chevron.
- `ChangelogWindow.cs` – Changelog-Darstellung.
- `ResourceMeter.cs` – Lastanzeige.

Kernformel der Tönung (C#):

```csharp
static Color Alpha(Color c,double opacity)=>Color.FromArgb((byte)Math.Round(255*opacity),c.R,c.G,c.B);
// seit 1.5.0: Werkzeugflächen sind feste Graustufen, nur der Header nutzt Alpha (seit 1.6.0 in A und B gleich)
Resources["ToolGroup"]=Brush(p["bg-elevated"]);Resources["ToolHover"]=Brush(p["bg-active"]);Resources["ToolPressed"]=Brush(p["border-default"]);
Resources["HeaderGroup"]=Brush(Alpha(p["header-text"],.07));   // seit 1.6.0 in A und B
Resources["HeaderInk"]=Brush(p["header-text"]);Resources["HeaderLine"]=Brush(p["border-default"]);
```

Web-Entsprechung (CSS): `--tool-group: var(--bg-elevated); --tool-hover: var(--bg-active); --tool-pressed: var(--border-default);` Header: `color-mix(in srgb, var(--header-text) 7%, transparent)`.

---

## Anhang E · Vollständiges Farbinventar

`COLOR-INVENTORY.md` (maschinenlesbar `color-inventory.json`), generiert aus den Tokens durch `make-color-inventory.mjs`:
alle 23 Rollen × 4 Paletten mit Hex, RGB, HSL, WPF-Ressourcen und Verwendung; aufgelöste abgeleitete Ressourcen;
Programmicon-Farben mit Kontrast auf hellen/dunklen Flächen und Taskleisten; Kontrastmatrizen Text (4,5:1) und Grafik
(3:1) auf allen vier Flächen; nicht freigegebene Paare sind mit ✗ markiert.

## Anhang F · Icon-Dateien

`icons/` – `base/` (73 Konturicons, `icon-map.json`, `icon-manifest.json` mit SHA-256), `base/filled/` (dieselben 73 gefüllt),
`icons-source.json` (Zeichenquelle beider Fassungen), `ICON-RULES.md`, `icon-usage.json`.

## Versionshinweise

- **1.6.22 (12.12.2026):** Logo im Header bei Hover nur grau hinterlegt wie die Header-Iconbuttons, ohne Rahmen; Ring nur bei
  Tastaturfokus (9.11). Mehrsprachige Apps: gewählte Sprache gilt für Oberfläche, Handbuch und Changelog, Sprachnamen in
  eigener Schreibweise, Rückfall Englisch mit Selbsttest, Schriftrückfall für Chinesisch/Japanisch (10.1, 12.1).
- **1.6.21 (11.12.2026):** Funktionsicons neu: 73 Icons, in Ruhe Kontur, eingeschaltet gefüllt, ein gemeinsamer Ordner (8, Anhang F);
  Schrift: nur Segoe UI Variable in 12/14/20, keine Versalien, keine zweite Schriftart (4); Logo: höchstens sechs Teile, eine
  begründete runde Form erlaubt (9.3). `reference-wpf/` und `examples/` zeigen noch den früheren Stand von Icons und Schrift.
- **1.6.20 (11.12.2026):** Abstände Normal/Kompakt als Pflichtoption (5.1); Logo mit gleichem Abstand links, unten und zum Titeltext,
  Header-Werkzeuge am unteren Rand (6.1); Helferfigur mit 8 Abstand (10.5); Buildkennung bei Hover grau hinterlegt (13.1).

- **1.6.19 (11.12.2026):** Widersprüche bereinigt. Schema A ist überall Standard und Rückfall, auch in Web-Themes, Richtlinie und Abnahme
  (2.1); EXE-Icon A mit B als zweiter Gruppe (9.10, 21.8); Logo im Header 44 statt 36, Tray-Popups und tka-ClipTranslate bleiben bei 36
  (5, 6.1, 6.5, 9.11, 21.2, Anhang C); Signalfarbe in A und B `attention` (Anhang B wie 2.2);
  eine gespeicherte Schemawahl bleibt bei neuem Standard erhalten (22.1 wie 2.1). Farbwerte unverändert.

- **1.6.15 (08.12.2026):** maschinenlesbare Kopfzeilenmaße und Tönungswerte an den bestätigten Text aus 1.6.13 angeglichen. Der ClipTranslate-Arbeitsfenstervertrag aus 1.6.13 gilt unverändert.

- **1.6.13 (08.12.2026, tka-ClipTranslate):** bestätigte Hauptfenster-Regeln für Mindestbreite, Zielanzeige, Arbeitsflächen, Trennlinie, Modellchip und separates Einstellungsfenster. Header-Tönung in beiden Varianten vereinheitlicht und Logo-Abstände präzisiert.

- **1.6.12 (08.12.2026, tka-AudioSwitcher 0.3.13.0):** Handbuchbilder als 2×-Aufnahmen in Originalgröße, nie vergrößert (12);
  Nebenfenster öffnen ohne Springen direkt an ihrem Platz (6.3); nicht verfügbare Zeilen mit 55 % Deckkraft (6.5);
  Favoritenstern in `attention` (Logo-Orange), bei nicht verfügbarem Gerät blass (8); Headerlogo mit gleichem
  sichtbarem Abstand oben, unten und links (6.1). Tokens unverändert.
- **1.6.11 (08.12.2026, tka-AudioSwitcher 0.3.12.0):** Logo-Klick öffnet das Handbuch als MUSS mit voller Trefferfläche
  und Abnahme per Hit-Test (9.11); alle Handbuch-Screenshots im Standardschema A (12.1). Tokens unverändert.
- **1.6.10 (08.12.2026, tka-AudioSwitcher 0.3.11.0):** Tray-Popup-Einstellungen als eigenes Fenster neben dem Popup,
  live wirkend, mit X und Primärbutton „Übernehmen“ (6.5); aktive Gerätezeile automatisch/nach Priorität in
  `accent-muted`, manuell in `attention-muted` statt Grün (Anhang B); neues tka-AudioSwitcher-Logo „Icon-Vorschlag 2“
  (Lautsprecher als Pfad mit Trapez-Trichter + zwei Schallbalken) als eng begrenzte Ausnahme der Rechteckregel (9.13);
  Popup-Header 48 mit Logo 36 und unten-bündiger Werkzeuggruppe (6.5). Tokens unverändert.
- **1.6.9 (08.12.2026, tka-DiskMap):** Der runde Viertelring (Entwurf 1) ersetzt das quadratische Radarlogo. Die Ausnahme und die beiden Master sind in 9.13 festgelegt. EXE-Symbolreihenfolge und Farbwerte bleiben gleich.
- **1.6.8 (08.12.2026, tka-Scribe 0.12.9.18):** Header 48 statt 60 mit Logo 36 statt 48, links-/unten-bündig (5, 6.1,
  Anhang C); Helferfigur im Header direkt vor dem Ansichtsschalter auf der Header-Linie, Hilfe-Panel rechtsbündig darunter
  (6.1, 10.5, Anhang C); „Jump to latest“ in eigener Werkzeuggruppe, so hoch wie die Leiste davor, Schrift wie „AC“
  (6.1, 7.2); Signalfarbe auch in A die Aufmerksamkeitsfarbe Orange (2.2, 15), Diktat-Icon an Taskleiste und Tray
  zusätzlich mit Signalpunkt (9.8); schwebende Aufnahme-Pille: drei gleich große runde Knöpfe (30) ohne Ring, 6 Abstand,
  18er Linienicons, Einblenden erst nach dem ersten Layout (15). Tokens unverändert.
- **1.6.7 (07.12.2026, tka-DiskMap):** Radar-Entwurf 1 und seine Master-SVGs verbindlich festgelegt (9.13). DiskMap verwendet den Dual-Icon-Standard A zuerst, B als zweite Ressource (9.10). Die Farbwerte bleiben gleich.
- **1.6.6 (07.12.2026, tka-AudioSwitcher 0.3.10.0):** EXE-Standardicon ist Schema A (blau/orange); B als zweite,
  wählbare Icongruppe in derselben EXE (9.10). Favoritenstern mit Rangzahl 26 statt 24, Zahl optisch auf den
  Sternkörper zentriert (8). Tokens unverändert.
- **1.6.5 (07.12.2026, tka-ClipTranslate):** Variante 3B für bestehende Wechselpfeile. Die klassische Pfeilspitze ist als eng begrenzte Ausnahme festgeschrieben. Alle anderen Farb- und Logoregeln bleiben bestehen.

- **1.6.4 (07.12.2026, tka-AudioSwitcher 0.3.9.0):** Tray-Popup-Einstellungen ohne Changelog-Button (Zugang nur über die
  Buildkennung), „Handbuch öffnen“ in der Aktionszeile; Verlaufsabschnitte als einklappbare Gruppe, standardmäßig
  eingeklappt (6.5); Favoritenstern mit Rangzahl 24 statt 20 (8). Tokens unverändert.
- **1.6.3 (07.12.2026, tka-AudioSwitcher 0.3.8.0):** Entscheidungen aus der Designrunde mit drei gerenderten Varianten
  festgeschrieben: Tray-Popup-Apps (6.5: flache Bereiche ohne Karten, Ghost-Listenzeilen statt Kachelzeilen,
  Einstellungen als Seite im Popup ohne Apply, Buildkennung nur in der Fußzeile); Pegel standardmäßig als Segmentlinie
  in der Grundfarbe (15, Anhang C); Audio-Ergänzungsicons gefüllt als gemeinsamer Bestand (8, `icons/app-supplement-audio/`);
  bestehende Logos übertragen statt neu erfinden – massiver Trichter statt Treppe, Klammer statt Bogen, Auswahl aus drei
  Entwürfen (9.13, Referenz tka-AudioSwitcher); `success-muted` als erlaubte Alphastufe (Anhang B). Tokens unverändert.
- **1.6.2 (07.12.2026, tka-Scribe 0.12.9.14):** Logo-Grundsatz „ein Logo je Fenster“ – großes Logo im Header, darüber nur
  der Programmname (9.12, 3); Rückstandsbalken nur im ersten Drittel ihrer Spalte, nie durch die Helferfigur (7.9, 15);
  abgeleitete Live-Inhalte in kleinen Blöcken (≤ 3 Sätze) mit Vorrang der Primärverarbeitung (15). Tokens unverändert (1.6.1).
- **1.6.1 (07.12.2026, tka-Scribe 0.12.9.12):** Standardschema ist A · Orange/Blau (2.1, Token `defaults.variant` =
  `classic`; gespeicherte Wahl bleibt); Titelleiste ohne kleines Logo, nur Programmname ganz linksbündig (3, 9); „Jump to latest“ ist ein
  Standardbutton (weich) statt eines Textlinks (7).
- **1.6.0 (07.12.2026, tka-Scribe 0.12.9.10):** Programmicon und App-Logo ohne Hintergrund, randfüllend, Radius 6 wie
  die Fenster, genau Grundfarbe + ein Akzent, überall gleiche Farben, Diktat tauscht die Farben (9, Token `appIcon`);
  Header in A neutral wie B (2.2, 2.6, Anhang A/B); Funktionsicons als SVG-Dateien mit gemessenen Konstruktionsregeln
  (8, Anhang F); vollständiges Farbinventar (Anhang E).

- **1.5.0 (07.12.2026, tka-Scribe 0.12.9.9):** Farbtöne zusammengelegt (8 Graustufen je Modus, feste Werkzeugflächen statt
  Alpha, 23 statt 31 Rollen, ein Orange in A, Logo-Container `#1A1A1A`) – 2.7, Anhang A/B; Modellpunkt zeigt „im Speicher“
  (14.2); Lastanzeige nur in Extended, Klick öffnet den Task-Manager (15); Pegel ohne Kasten (Anhang C); Hilfekasten
  bündig rechts (10.5).
- **1.4.1 (07.12.2026, tka-Scribe 0.12.9.8):** eine Grundfarbe je Schema für Logo, Programmicon, Start und Helfer (2.5,
  9); alle Bedienelemente 30 hoch (5); Auswahllisten getönt ohne Rahmen „D1“ (7.6); Lastanzeige so hoch wie der Chip (15);
  Hilfefigur auf der Rahmenlinie „H1“ (10.5).
- **1.4.0 (06.12.2026, tka-Scribe 0.12.9.6):** erste vollständige App-Designspezifikation.
## 21. Übertragung auf bestehende Apps: Programmelemente erhalten (ab 1.6.15)

Quelle: Entscheidungen zu tka-10Prompts3 vom 08.12.2026 (Mock-up 2). Ziel: Bei ähnlicher Ausgangslage entsteht ein ähnliches
Ergebnis. Die Spezifikation **MUSS** auf eine bestehende App angewendet werden, **ohne ihre wesentlichen Programmelemente
wegzuoptimieren**.

21.1 **Erhaltungsregel.** Vor der Umsetzung wird eine Liste der wesentlichen Elemente der App erstellt (Beispiel 10Prompts3: zehn
Prompt-Felder, Eingabe-/Ergebnisbereich mit Schriftgrößen- und Kopier-Werkzeugen, Modellzeile, Verlauf/Einstellungen/Beenden,
Fortschritts- und Statusanzeige, Zeichenzähler, Abbrechen, Versionsstempel). Jedes Element bleibt sichtbar und an seiner
funktionalen Stelle; es darf kompakter werden, aber **nicht** in Menüs, Tooltips oder Einstellungen verschwinden. Entfernen,
Zusammenlegen oder Verstecken ist eine dokumentierte Abweichung (Kapitel 20).

21.2 **Titelleiste.** Native Windows-Titelleiste mit Minimieren/Maximieren/Schließen, Anzeige nur des **Programmnamens**, ohne
Symbol in der Titelleiste (genau ein Logo pro Fenster). Das Programmlogo steht links im Kopfbereich, **linksbündig mit den
Arbeitsflächen darunter** (22.2), und ist **44 DIP** groß (seit 1.6.19 allgemein, 6.1).

21.3 **Prompt-Feldraster (Beispiel für Kachelreihen mit Nummern).** Nummer, Titel (halbfett), Anfang des Prompts in
ein bis zwei Zeilen, Stift-Symbol zum Bearbeiten; neutrale graue Kacheln; die Sonderkachel (manueller Prompt) steht unten
rechts in der Programmfarbe. Kompakte Höhe ist erlaubt.

21.4 **Eingabe- und Modellzeile.** Panel-Titel (z. B. „Quelltext/Bild“) mit Schriftgröße −/+ und Kopieren bleiben erhalten.
Modellzeile: Modell, Segment Auto/CPU/GPU, Stufe (z. B. Mittel), Thinking-Schalter, „Alles löschen“ rechts.

21.5 **Fußzeile (wie tka-Scribe).** Von unten nach oben: (a) ganz unten Statuszeile; links „Bereit · lokale Verarbeitung“, ganz
rechts mit kleinem Rand zu Rand und Unterkante der Versionsstempel `vx.y.z.w yyyy-mm-dd hh:mm CET/CEST` **ohne Klammern**;
(b) darüber in einer Zeile links der Zeichenzähler, rechts die Lastanzeigen **CPU, GPU, Disk, RAM** (ResourceMeter-Gruppe)
unmittelbar neben dem Abbrechen-Knopf mit dezentem Abstand. Der Abbrechen-Knopf hat – wie „Alles löschen“ – einen sichtbaren
Abstand zum Ergebnisfeld darüber.

21.6 **Ergebnis-Werkzeugzeile.** Reihenfolge: Markdown bearbeiten, Leeren (Papierkorb), Schrift kleiner, Schrift größer,
Kopieren. Ein im Mock-up unklares Symbol ist vor der Umsetzung zu erfragen oder – bei ausdrücklicher Freigabe – als
Ordner-Symbol („Ordner öffnen“) umzusetzen; die vorhandene Funktion (Leeren) bleibt erhalten.

21.7 **Ordner-Spalte.** Dateilisten (Verlauf, Modellliste) erhalten am Zeilenende eine Spalte mit Ordner-öffnen-Symbol; Klick
öffnet den Ordner der Datei im Explorer (Datei markiert) und ist mit Tooltip und Tastatur bedienbar.

21.8 **Logo.** Neues App-Logo aus der vom Nutzer gelieferten Vorlage (drei Quadrate plus Akzent-Stern/Plus in `appIcon`-Farben,
Radius 6 auf 256er Raster); die Logo-Datei wird aus einem Skript erzeugt (`Generate-Logo.ps1`), das EXE-Icon zeigt
Variante A, B liegt als zweite Icongruppe bei (9.10).

21.9 **Rückfrage-Regel.** Bei Mock-ups mit unbekannten Symbolen oder fehlenden Zuständen fragt der Agent nach oder dokumentiert
die Annahme; Entscheidungen des Nutzers werden in dieser Spezifikation und in `EXCEPTIONS.md` festgehalten.

- **1.6.15 (08.12.2026):** Kapitel 21 (Übertragung auf bestehende Apps, Erhaltung wesentlicher Programmelemente, Titelleiste ohne Symbol, Fußzeilen-Anordnung, Prompt-Feldraster, Ordner-Spalte, Logo-Größe) aus den 10Prompts3-Entscheidungen.

## 22. Verfeinerungen aus 10Prompts3 (ab 1.6.16)

Quelle: Nutzerentscheidungen vom 08.12.2026 nach dem ersten Umsetzungsdurchlauf von Kapitel 21.

22.1 **Schema-Standard und Programmicon.** Hat eine App kein ausdrückliches Nutzervotum, ist Schema **A (Blau/Orange)** Standard – auch
für Fenster-, Taskleisten-, Tray- und EXE-Icon. Schema **B (Petrol/Amber)** bleibt in den Einstellungen wählbar (Beschriftung „A · Blau/Orange“,
„B · Petrol/Amber“). Beim Wechsel des Standards bleibt eine gültige gespeicherte Auswahl **immer erhalten** (2.1, seit 1.6.19); der neue Standard
gilt nur ohne gültige gespeicherte Auswahl.

22.2 **Titelleiste und Logo.** Das Symbol der nativen Titelleiste wird entfernt (leeres Klein-Icon über einen `WM_SETICON`-Hook, damit WPF es
nicht zurücksetzt; `WS_EX_DLGMODALFRAME` entfernt den Symbolplatz), damit das Logo nicht doppelt über dem Kopfbereich steht. Das Logo links im
Kopfbereich steht **linksbündig mit den Arbeitsflächen/Kacheln darunter**, die Werkzeuggruppe rechts **rechtsbündig mit deren rechter Kante**
(Kopfbereich-Innenabstand links/rechts = Kachel-Außenabstand).

22.3 **Prompt-Kachel (Karte mit Nummer).** Zwei Spalten: Nummer (22 DIP) | Titel und Prompt-Text **bündig in einer Spalte**; alles **oben links**,
nie kursiv. Titel 12 SemiBold, Text 12 Regular in `text-muted`, feste Zeilenhöhe 16; Titel + zwei Zeilen Text ergeben 50 DIP Inhalt,
Kachelhöhe 68 DIP, **Abstand oben = unten** (je ca. 9 DIP). Leere Kachel: Hinweistext („Click to Add Prompt“) in hellerem Grau (`text-muted`,
Deckkraft ≈ 0,65), nicht kursiv. Eine einzige Schriftgröße (12) für Kacheltexte.

22.4 **Statuspunkt.** Der Punkt der Statuszeile folgt den App-Farben: Normal und Erfolg = `accent`, Warnung = `attention`, Fehler = `error`; kein eigenes Grün.

22.5 **Lastanzeige.** Ein Klick auf die Lastanzeige (CPU, GPU, Disk, RAM) öffnet den Windows-Task-Manager (`taskmgr.exe`); Zeiger Hand, Tooltip
nennt Werte und Aktion.

22.6 **Modellkarten überall gleich.** Auswahlmenü (Chip) **und** Einstellungen › Modell & Verarbeitung zeigen **dieselben Karten** wie tka-Scribe
(14.3): Name 14 SemiBold + Badges (Active, Recommended, Included/Installed) · Zweckzeile 12 `text-muted` · **Quality ▬▬▬▬▬ Speed ▬▬▬▬▬ · Größe**
(Segmente 14 × 4, Radius 2, `attention`/`border-default`) · Zustandszeile in `attention-text` (Nicht installiert · Klick lädt …) · rechts
Papierkorb und Ordner-Symbol; in den Einstellungen zusätzlich ein Button **Download** an nicht installierten Karten. Gewählte Karte `accent-muted`
(im Menü rahmenlos, in den Einstellungen mit 1-DIP-Rahmen `accent`); Fuß: Hinweis „Quality and speed are relative guidance …“ und Button
„About ratings & exact model files“ (Dateiname, Größe, SHA-256, Quelle). Eine App mit **einer** Modellrolle zeigt die Liste ohne Unterreiter. Eine
Auswahlliste (Combo) ersetzt die Karten nicht; sie darf nur als verdeckter Entwurfszustand dienen.

- **1.6.16 (08.12.2026):** Kapitel 22 (Schema-Standard A, Titelleiste/Logo-Ausrichtung, Prompt-Kachel, Statuspunkt, Lastanzeige öffnet Task-Manager, Modellkarten in Menü und Einstellungen wie tka-Scribe).


## Ergänzungen 1.6.18 · 09.12.2026

### Quellenverwaltung und Scan-Zustände

Gilt für Apps mit manuell aktualisierten Quellen (Referenz: tka-FileFind, bestätigter Tabellenentwurf 1).
- Quellen in einer vergleichbaren Tabelle: Pfad/Auswahl, letzter vollständiger Scan, letzte Teilaktualisierung, nächste geschätzte Dauer, Einträge/Indexgröße und Aktionen. Bei schmalem Fenster darf nur der Tabellenbereich horizontal scrollen; Pfade dürfen umbrechen.
- Auswahlcheckboxen steuern ausschließlich die manuelle Aktualisierung. Hauptaktion „Auswahl aktualisieren“. Eine Zusammenfassung nennt Anzahl und geschätzte Gesamtdauer der Auswahl; Quellen werden sequenziell verarbeitet.
- Datenalter als relative Zeit plus absoluter Zeitstempel. Letzter Vollscan und neuere Teilaktualisierung sind getrennt zu führen. Dateimodifikationsdatum ist kein Prüfzeitpunkt. Ein Teilscan darf die Quelle nicht als vollständig aktuell darstellen.
- Nach regulärem Abbruch: beobachtete Metadaten und neue Dateien übernehmen, alte Einträge aus ungelesenen Bereichen erhalten. Fehlende Einträge nur in sicher vollständig gelesenen Bereichen entfernen. In temporärer Datenbank speichern, validieren und atomar veröffentlichen; Fehler erhalten den vorherigen Index. Keine dauerhafte Vollkopie pro Scan.
- Ohne gespeicherte Prüfzeitpunkte je Datei keine erfundenen Zeitpunkte oder Aktualitätsprozente. Aktuelle FileFind-Anzeige nutzt den letzten Vollscan und die letzte Teilaktualisierung; genaue historische Prüfzeitpunkte je Datei sind noch nicht verfügbar.
- Pro Quelle höchstens fünf vollständige, erfolgreiche Scandauern als Schätzbasis. Abgebrochene/fehlgeschlagene Läufe nicht als Vollscan-Proben verwenden. FileFind nutzt 80 % des kürzesten bis 125 % des längsten dieser Läufe; dies ist eine Heuristik, kein statistisches Konfidenzintervall.
- Ohne Vorlauf „Noch keine Schätzung“. Auswahlgesamtzeit aus bekannten Spannen addieren; unbekannte Quellen separat nennen. Laufende Restdauer ausdrücklich als grobe Schätzung bezeichnen. Netzwerk und Änderungen der Dateimenge können zu Überschreitungen führen.

### Changelog und Abstände

Die Nutzerreferenz vom 09.12.2026 ist maßgeblich: neutraler Fensterhintergrund, Titel „Changelog“ 20 SemiBold, inset Scrollpanel mit Fläche bg-surface, Linie und Radius 6. Versionszeilen blau/accent, 14 SemiBold in der UI-Schrift (seit 1.6.21), oben 20/unten 6; Listen 14/21, hängender Einzug. Schließen unten rechts als Primärbutton außerhalb der Scrollfläche; Esc schließt. Im hellen Modus ist das Panel weiß, im dunklen Modus themegerecht.

FileFind-spezifisch: Suchfeld-Abstände zum Header und zur Ergebnisliste um jeweils 2 px erhöhen (Toolbar oben 14, unten 10). Bestätigte Lupe 48 px und unterkantenbündige Werkzeuggruppe bleiben erhalten.

### Bildschirmabbildungen

Neue veröffentlichte Bildschirmabbildungen ausschließlich Schema A · Blau/Orange (classic), hell oder dunkel. Schema B bleibt auswählbar und funktional in Hell/Dunkel zu prüfen; Screenshots von B oder Schema-Vergleichstafeln nicht in neue Dokumentationspakete aufnehmen. Vorhandene historische ZIPs unverändert erhalten.

Neue App-Abbildungen direkt in mindestens 2× der logischen Fensterauflösung aus dem Renderer aufnehmen. PNG-Metadaten gegen die angeforderte Größe prüfen. Nicht nachträglich hochskalieren, nicht weichzeichnen; Darstellung höchstens in der vorgesehenen logischen Größe. Referenzbilder in Originalauflösung erhalten, niemals vergrößern. Beispiele und Testdaten als solche kennzeichnen.

Neue hochauflösende FileFind-Beispiele: `examples/tka-FileFind/`.


## FileFind: bestätigte Quellen- und Scanregeln · 09.12.2026

- Quellen zeigen getrennt den letzten beendeten Durchlauf und die neueste Teilaktualisierung. Last Complete umfasst bis zum Ende gelaufene Traversierungen mit Zugriffsfehlern; Zusatz „with errors“. Abbruch ersetzt den Abschlusszeitpunkt nicht. Vollständig verifizierter Datenstand bleibt eine eigene Angabe. Keine exakten Prüfalter je Datei behaupten, wenn sie nicht gespeichert werden.
- Dauerschätzung aus bis zu fünf beendeten Durchläufen, auch mit Zugriffsfehlern; abgebrochene/fehlgeschlagene Läufe ausschließen. Auswahlgesamtzeit und grobe Restdauer, unbekannte Anteile ausdrücklich kennzeichnen.
- Autoaktualisierung je Quelle opt-in mit Minuten/Stunden/Tagen (Tag = 24 h). Vorlauf erforderlich; obere Schätzung >30 s verlangt ausdrückliche Bestätigung. Tatsächlicher Lauf >30 s: Hinweis, kein erzwungener Abbruch. Läuft im Tray, nur solange die App läuft. Intervall ab Versuchende, auch nach Abbruch; keine Parallelität und keine Nachholserie nach Ruhezustand.
- Scan-Details beim Start automatisch aufklappen, Inhalt etwa zehn Zeilen mit innerer Scrollleiste, nach Ende einklappen. Dateien, Ordner und Laufzeit in Zusammenfassung. Manuelles Einklappen während des Scans erhalten. Fehler zurückhaltend zeigen; keine dominante Fehlerquote.
- Quellenaktionen einheitliche Konturicons (Kap. 8) mit 20 px Motiv in 30 px Schaltfläche: Aktualisieren, Datenbankordner, Entfernen. Datenbankordner mit unterscheidbarem Ordner-/Datenbankmotiv.
- Letzte Ergebnisspalte behält rechten Größenanfasser; Path bleibt auch am rechten Ende mit Maus/Tastatur skalierbar. Suchleistenabstand gegenüber 1.6.17 weitere +3 px oben/unten.
- Neue Haupt- und Nebenfenster vor Sichtbarkeit innerhalb der Monitorarbeitsfläche mit Rand einpassen, einschließlich kleinem Display, hoher DPI und negativen Monitorkoordinaten.
- Speicherpflege nur bei sicher erkannter Eigentümerschaft und inaktiven temporären Dateien. Abbruch aktualisiert gelesene Metadaten, behält alte ungelesene Bereiche. Keine pauschale Löschung älterer Scaninformationen.
- Neue Beispiele ausschließlich Blau/Orange (Schema A), direkt in 2× Auflösung gerendert. Bestehende ZIPs bleiben unverändert.

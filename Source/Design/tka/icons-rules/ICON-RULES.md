# Funktionsicons · Regeln und Dateien

Version 1.6.21 · 11.12.2026 · gilt für alle tka-Apps

**In Ruhe Kontur, eingeschaltet gefüllt.** Programmicon und App-Logo sind keine Funktionsicons (siehe `DESIGN-SPEC.md` Kapitel 9).

| Pfad | Inhalt |
| --- | --- |
| `base/` | 73 Icons als Kontur, dazu `icon-map.json` (Bedeutung, deutsche Beschriftung) und `icon-manifest.json` (SHA-256) |
| `base/filled/` | dieselben 73 Icons in gefüllter Fassung, gleicher Dateiname |
| `icons-source.json` | Zeichenquelle beider Fassungen; die SVG-Dateien werden daraus erzeugt und nicht von Hand geändert |
| `icon-usage.json` | wo welches Icon in tka-Scribe steht |

## 1. Gemeinsamer Satz (MUSS)

- Gleiche Aktion = gleiches Icon in allen Apps. Die Dateien werden unverändert eingebunden (Prüfsumme in `icon-manifest.json`).
- Ein Icon steht nie für zwei verschiedene Aktionen in derselben App.
- Bis 1.6.20 gab es ein gefülltes Basisset und drei Ergänzungsordner. Alle Namen gelten weiter, nur `trash` ist entfallen:
  dafür `trash-clear` verwenden.

## 2. Konstruktion

| Merkmal | Kontur | Gefüllt |
| --- | --- | --- |
| Zeichenfläche | `viewBox="0 0 24 24"`, ohne `width`/`height` | gleich |
| Strich | 1,75, runde Enden und Ecken | reine Linien 2,1 |
| Flächen | leer | geschlossene Formen ausgefüllt, Innendetails ausgespart |
| Datei | ein gefüllter Pfad, `currentColor`, `evenodd` | gleich |
| Nutzfläche | etwa 2 … 22 | gleich |

Keine eigenen Farben, Verläufe, Schatten, Transparenzen oder Texte.

## 3. Darstellung in der App (MUSS)

- **Gefüllt** nur bei: eingeschaltetem Umschalter, gewählter Zeile, gesetztem Favoriten. Sonst immer Kontur.
- Reine Linienicons (z. B. Suchen, Zurück) werden eingeschaltet nur kräftiger. Der Zustand ist zusätzlich an Fläche und Farbe
  erkennbar, nie allein am Icon.
- Größe: **20 DIP** im 28er/30er-Iconbutton, **16 DIP** in dichten Zeilen und Menüs. Einzige Ausnahme: Favoritenstern mit Rangzahl 26.
- Einfarbig in der Vordergrundfarbe des Buttons: Ruhe `text-muted`, Hover/gedrückt `text-primary`, eingeschaltet `accent-text`
  auf `accent-muted`, deaktiviert 55 % Deckkraft, im Header `HeaderInk`, auf dem Primärbutton `text-on-action`.
  Ausnahme: gesetzter Favoritenstern in `attention`.
- Jedes reine Iconwerkzeug hat einen zugänglichen Namen und einen Tooltip mit demselben Text.
- Iconbuttons sind rahmenlos; erkennbar über Tönung bei Hover und Gruppierung in Werkzeugleisten (Kapitel 7.3).

## 4. Neue Icons gestalten (MUSS)

1. **Erst suchen, dann zeichnen.** Kurze Textkürzel (A−, A+, AC) sind zulässig, wenn ein Symbol nicht eindeutig wäre.
2. **Eine Idee pro Icon**, Zusätze (Plus, Pfeil, Haken) in der Form oder unten rechts.
3. **In `icons-source.json` ergänzen.** Teile und ihre Klasse: `f` füllbare Form, `l` Linie, `d` Detail (gefüllt ausgespart),
   `o` Punkt, `e` Punkt (gefüllt ausgespart), `g` Freiraum um eine querende Linie. Reihenfolge = Zeichenreihenfolge.
4. **Beide Fassungen erzeugen** mit `make-icons.ps1` der App tka-DesignSpec. Das aktualisiert auch Zuordnung und Prüfsummen.
5. **Kleinsicht:** bei 16 und 20 DIP, hell und dunkel, 100/125/150 % prüfen; nichts darf zu einem Fleck verlaufen.
6. **Benennung:** `kebab-case`, englisch, nach der Aktion (`translate`, nicht `globe`).

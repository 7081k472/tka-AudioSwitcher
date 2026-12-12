# Farbinventar · tka 1.6.1

Generiert am 2026-12-07 aus `tokens/tka.tokens.json` durch `make-color-inventory.mjs` – nicht von Hand ändern.
Kontrast nach WCAG 2.x (relative Luminanz, ungerundet geprüft, hier auf zwei Stellen gerundet). Referenz-App: tka-Scribe.

## 1. Alle Rollen je Palette

| Rolle | A hell (classic-light) | A dunkel (classic-dark) | B hell (quiet-light) | B dunkel (quiet-dark) | WPF-Ressourcen | Verwendung |
| --- | --- | --- | --- | --- | --- | --- |
| `bg-base` | `#F5F5F5` | `#121212` | `#F5F5F5` | `#121212` | Bg | Fensterhintergrund (Graustufe 2) |
| `bg-surface` | `#FFFFFF` | `#1A1A1A` | `#FFFFFF` | `#1A1A1A` | Card | Panels, Karten, Menüs, Popups, Tooltips; seit 1.6.0 Header in A und B (Graustufe 1) |
| `bg-elevated` | `#EBEBEB` | `#242424` | `#EBEBEB` | `#242424` | Control, ToolGroup | Textfelder, Werkzeugleisten, weiche Buttons, Auswahllisten, Lastanzeige, zweite Spalte (Graustufe 3) |
| `bg-active` | `#E0E0E0` | `#2E2E2E` | `#E0E0E0` | `#2E2E2E` | Hover, Active, Subtle, ToolHover | Hover, aktive Zeile, Trennlinien in Menüs (Graustufe 4) |
| `border-default` | `#D4D4D4` | `#333333` | `#D4D4D4` | `#333333` | Line, Strong, ToolPressed, HeaderLine | Rahmen, Trennlinien, gedrückter Zustand, Splitter, Linie unter dem Header, Fensterrahmen (DWM 34) (Graustufe 5) |
| `text-primary` | `#141414` | `#F0F0F0` | `#141414` | `#F0F0F0` | Ink, Foreground | Haupttext, Icons bei Hover, Werte (Graustufe 8) |
| `text-muted` | `#595959` | `#A0A0A0` | `#595959` | `#A0A0A0` | Muted, Secondary | Nebentexte, Icons in Ruhe, Hinweise, Chevrons, deaktiviert (Graustufe 7) |
| `border-control` | `#767676` | `#808080` | `#767676` | `#808080` | ControlLine | Rahmen von Textfeld, Checkbox, Schalter „aus“ (≥ 3:1) (Graustufe 6) |
| `action-primary` | `#026FA9` | `#026FA9` | `#3E7273` | `#3E7273` | Navy | Grundfarbe: Primärbutton/Start, Helferfigur, Pegel, Modellpunkt „nicht geladen“, App-Logo-Balken |
| `action-hover` | `#025E90` | `#025E90` | `#356162` | `#356162` | NavyHover | Hover/gedrückt des Primärbuttons; im Hellmodus zugleich accent-text |
| `text-on-action` | `#FFFFFF` | `#FFFFFF` | `#FFFFFF` | `#FFFFFF` | AccentText | Schrift und Icons auf dem Primärbutton (Weiß) |
| `accent` | `#026FA9` | `#55B5E7` | `#3E7273` | `#82B8B8` | Accent | Fokusring, Häkchen, Schalter „an“, gewählter Segmentrand, offenes Dropdown |
| `accent-muted` | `#E0F2FE` | `#0D2538` | `#E2EEEE` | `#1C3030` | Selection | Tönung: gewählte Zeilen, eingeschaltete Werkzeuge, Chips |
| `accent-text` | `#025E90` | `#55B5E7` | `#356162` | `#82B8B8` | AccentLabel | Akzentschrift, Links, Icons eingeschalteter Werkzeuge |
| `attention` | `#D9530F` | `#D9530F` | `#92601F` | `#D5AC70` | Orange, Warning | Aufmerksamkeit, Modellpunkt „im Speicher“, Warnpunkte; Signalfarbe in A und B (seit 1.6.8); App-Logo-Akzent (Hellwert) |
| `attention-muted` | `#FFEDD5` | `#2E160B` | `#F4EBDD` | `#332A1D` | OrangeMuted | Tönung für Hinweise/Warnflächen |
| `attention-text` | `#9A3412` | `#F0AC82` | `#754B19` | `#D5AC70` | AttentionText | Warnschrift |
| `success` | `#059669` | `#10B981` | `#059669` | `#10B981` | Success | Erfolgspunkt |
| `success-text` | `#046444` | `#10B981` | `#046444` | `#10B981` | SuccessText | Erfolgsschrift |
| `error` | `#DC2626` | `#EF4444` | `#DC2626` | `#EF4444` | Error | Fehlerpunkt, Fehlerrand |
| `error-text` | `#A91C1C` | `#FCA5A5` | `#A91C1C` | `#FCA5A5` | ErrorText | Fehlerschrift |
| `header-bg` | `#FFFFFF` | `#1A1A1A` | `#FFFFFF` | `#1A1A1A` | HeaderBg | Header und native Titelleiste (DWM 35); seit 1.6.0 = bg-surface in A und B |
| `header-text` | `#141414` | `#F0F0F0` | `#141414` | `#F0F0F0` | HeaderText, HeaderInk | Schrift und Icons im Header, Titeltext (DWM 36) |

## 2. Farbwerte im Detail (RGB, HSL)

| Rolle | Palette | Hex | RGB | HSL |
| --- | --- | --- | --- | --- |
| `bg-base` | A hell | `#F5F5F5` | 245, 245, 245 | 0° 0 % 96 % |
| `bg-base` | A dunkel | `#121212` | 18, 18, 18 | 0° 0 % 7 % |
| `bg-base` | B hell | `#F5F5F5` | 245, 245, 245 | 0° 0 % 96 % |
| `bg-base` | B dunkel | `#121212` | 18, 18, 18 | 0° 0 % 7 % |
| `bg-surface` | A hell | `#FFFFFF` | 255, 255, 255 | 0° 0 % 100 % |
| `bg-surface` | A dunkel | `#1A1A1A` | 26, 26, 26 | 0° 0 % 10 % |
| `bg-surface` | B hell | `#FFFFFF` | 255, 255, 255 | 0° 0 % 100 % |
| `bg-surface` | B dunkel | `#1A1A1A` | 26, 26, 26 | 0° 0 % 10 % |
| `bg-elevated` | A hell | `#EBEBEB` | 235, 235, 235 | 0° 0 % 92 % |
| `bg-elevated` | A dunkel | `#242424` | 36, 36, 36 | 0° 0 % 14 % |
| `bg-elevated` | B hell | `#EBEBEB` | 235, 235, 235 | 0° 0 % 92 % |
| `bg-elevated` | B dunkel | `#242424` | 36, 36, 36 | 0° 0 % 14 % |
| `bg-active` | A hell | `#E0E0E0` | 224, 224, 224 | 0° 0 % 88 % |
| `bg-active` | A dunkel | `#2E2E2E` | 46, 46, 46 | 0° 0 % 18 % |
| `bg-active` | B hell | `#E0E0E0` | 224, 224, 224 | 0° 0 % 88 % |
| `bg-active` | B dunkel | `#2E2E2E` | 46, 46, 46 | 0° 0 % 18 % |
| `border-default` | A hell | `#D4D4D4` | 212, 212, 212 | 0° 0 % 83 % |
| `border-default` | A dunkel | `#333333` | 51, 51, 51 | 0° 0 % 20 % |
| `border-default` | B hell | `#D4D4D4` | 212, 212, 212 | 0° 0 % 83 % |
| `border-default` | B dunkel | `#333333` | 51, 51, 51 | 0° 0 % 20 % |
| `text-primary` | A hell | `#141414` | 20, 20, 20 | 0° 0 % 8 % |
| `text-primary` | A dunkel | `#F0F0F0` | 240, 240, 240 | 0° 0 % 94 % |
| `text-primary` | B hell | `#141414` | 20, 20, 20 | 0° 0 % 8 % |
| `text-primary` | B dunkel | `#F0F0F0` | 240, 240, 240 | 0° 0 % 94 % |
| `text-muted` | A hell | `#595959` | 89, 89, 89 | 0° 0 % 35 % |
| `text-muted` | A dunkel | `#A0A0A0` | 160, 160, 160 | 0° 0 % 63 % |
| `text-muted` | B hell | `#595959` | 89, 89, 89 | 0° 0 % 35 % |
| `text-muted` | B dunkel | `#A0A0A0` | 160, 160, 160 | 0° 0 % 63 % |
| `border-control` | A hell | `#767676` | 118, 118, 118 | 0° 0 % 46 % |
| `border-control` | A dunkel | `#808080` | 128, 128, 128 | 0° 0 % 50 % |
| `border-control` | B hell | `#767676` | 118, 118, 118 | 0° 0 % 46 % |
| `border-control` | B dunkel | `#808080` | 128, 128, 128 | 0° 0 % 50 % |
| `action-primary` | A hell | `#026FA9` | 2, 111, 169 | 201° 98 % 34 % |
| `action-primary` | A dunkel | `#026FA9` | 2, 111, 169 | 201° 98 % 34 % |
| `action-primary` | B hell | `#3E7273` | 62, 114, 115 | 181° 30 % 35 % |
| `action-primary` | B dunkel | `#3E7273` | 62, 114, 115 | 181° 30 % 35 % |
| `action-hover` | A hell | `#025E90` | 2, 94, 144 | 201° 97 % 29 % |
| `action-hover` | A dunkel | `#025E90` | 2, 94, 144 | 201° 97 % 29 % |
| `action-hover` | B hell | `#356162` | 53, 97, 98 | 181° 30 % 30 % |
| `action-hover` | B dunkel | `#356162` | 53, 97, 98 | 181° 30 % 30 % |
| `text-on-action` | A hell | `#FFFFFF` | 255, 255, 255 | 0° 0 % 100 % |
| `text-on-action` | A dunkel | `#FFFFFF` | 255, 255, 255 | 0° 0 % 100 % |
| `text-on-action` | B hell | `#FFFFFF` | 255, 255, 255 | 0° 0 % 100 % |
| `text-on-action` | B dunkel | `#FFFFFF` | 255, 255, 255 | 0° 0 % 100 % |
| `accent` | A hell | `#026FA9` | 2, 111, 169 | 201° 98 % 34 % |
| `accent` | A dunkel | `#55B5E7` | 85, 181, 231 | 201° 75 % 62 % |
| `accent` | B hell | `#3E7273` | 62, 114, 115 | 181° 30 % 35 % |
| `accent` | B dunkel | `#82B8B8` | 130, 184, 184 | 180° 28 % 62 % |
| `accent-muted` | A hell | `#E0F2FE` | 224, 242, 254 | 204° 94 % 94 % |
| `accent-muted` | A dunkel | `#0D2538` | 13, 37, 56 | 207° 62 % 14 % |
| `accent-muted` | B hell | `#E2EEEE` | 226, 238, 238 | 180° 26 % 91 % |
| `accent-muted` | B dunkel | `#1C3030` | 28, 48, 48 | 180° 26 % 15 % |
| `accent-text` | A hell | `#025E90` | 2, 94, 144 | 201° 97 % 29 % |
| `accent-text` | A dunkel | `#55B5E7` | 85, 181, 231 | 201° 75 % 62 % |
| `accent-text` | B hell | `#356162` | 53, 97, 98 | 181° 30 % 30 % |
| `accent-text` | B dunkel | `#82B8B8` | 130, 184, 184 | 180° 28 % 62 % |
| `attention` | A hell | `#D9530F` | 217, 83, 15 | 20° 87 % 45 % |
| `attention` | A dunkel | `#D9530F` | 217, 83, 15 | 20° 87 % 45 % |
| `attention` | B hell | `#92601F` | 146, 96, 31 | 34° 65 % 35 % |
| `attention` | B dunkel | `#D5AC70` | 213, 172, 112 | 36° 55 % 64 % |
| `attention-muted` | A hell | `#FFEDD5` | 255, 237, 213 | 34° 100 % 92 % |
| `attention-muted` | A dunkel | `#2E160B` | 46, 22, 11 | 19° 61 % 11 % |
| `attention-muted` | B hell | `#F4EBDD` | 244, 235, 221 | 37° 51 % 91 % |
| `attention-muted` | B dunkel | `#332A1D` | 51, 42, 29 | 35° 28 % 16 % |
| `attention-text` | A hell | `#9A3412` | 154, 52, 18 | 15° 79 % 34 % |
| `attention-text` | A dunkel | `#F0AC82` | 240, 172, 130 | 23° 79 % 73 % |
| `attention-text` | B hell | `#754B19` | 117, 75, 25 | 33° 65 % 28 % |
| `attention-text` | B dunkel | `#D5AC70` | 213, 172, 112 | 36° 55 % 64 % |
| `success` | A hell | `#059669` | 5, 150, 105 | 161° 94 % 30 % |
| `success` | A dunkel | `#10B981` | 16, 185, 129 | 160° 84 % 39 % |
| `success` | B hell | `#059669` | 5, 150, 105 | 161° 94 % 30 % |
| `success` | B dunkel | `#10B981` | 16, 185, 129 | 160° 84 % 39 % |
| `success-text` | A hell | `#046444` | 4, 100, 68 | 160° 92 % 20 % |
| `success-text` | A dunkel | `#10B981` | 16, 185, 129 | 160° 84 % 39 % |
| `success-text` | B hell | `#046444` | 4, 100, 68 | 160° 92 % 20 % |
| `success-text` | B dunkel | `#10B981` | 16, 185, 129 | 160° 84 % 39 % |
| `error` | A hell | `#DC2626` | 220, 38, 38 | 0° 72 % 51 % |
| `error` | A dunkel | `#EF4444` | 239, 68, 68 | 0° 84 % 60 % |
| `error` | B hell | `#DC2626` | 220, 38, 38 | 0° 72 % 51 % |
| `error` | B dunkel | `#EF4444` | 239, 68, 68 | 0° 84 % 60 % |
| `error-text` | A hell | `#A91C1C` | 169, 28, 28 | 0° 72 % 39 % |
| `error-text` | A dunkel | `#FCA5A5` | 252, 165, 165 | 0° 94 % 82 % |
| `error-text` | B hell | `#A91C1C` | 169, 28, 28 | 0° 72 % 39 % |
| `error-text` | B dunkel | `#FCA5A5` | 252, 165, 165 | 0° 94 % 82 % |
| `header-bg` | A hell | `#FFFFFF` | 255, 255, 255 | 0° 0 % 100 % |
| `header-bg` | A dunkel | `#1A1A1A` | 26, 26, 26 | 0° 0 % 10 % |
| `header-bg` | B hell | `#FFFFFF` | 255, 255, 255 | 0° 0 % 100 % |
| `header-bg` | B dunkel | `#1A1A1A` | 26, 26, 26 | 0° 0 % 10 % |
| `header-text` | A hell | `#141414` | 20, 20, 20 | 0° 0 % 8 % |
| `header-text` | A dunkel | `#F0F0F0` | 240, 240, 240 | 0° 0 % 94 % |
| `header-text` | B hell | `#141414` | 20, 20, 20 | 0° 0 % 8 % |
| `header-text` | B dunkel | `#F0F0F0` | 240, 240, 240 | 0° 0 % 94 % |

## 3. Abgeleitete Ressourcen (aufgelöst)

Nur feste Rollen oder Alphastufen vorhandener Tokens; die Alphastufen sind hier als sichtbarer Mischwert über dem Header angegeben.

| Ressource | Formel | A hell | A dunkel | B hell | B dunkel |
| --- | --- | --- | --- | --- | --- |
| `ToolGroup` | bg-elevated | `#EBEBEB` | `#242424` | `#EBEBEB` | `#242424` |
| `ToolHover` | bg-active | `#E0E0E0` | `#2E2E2E` | `#E0E0E0` | `#2E2E2E` |
| `ToolPressed` | border-default | `#D4D4D4` | `#333333` | `#D4D4D4` | `#333333` |
| `HeaderGroup` | header-text · 7 % | `#EFEFEF` | `#292929` | `#EFEFEF` | `#292929` |
| `HeaderHover` | header-text · 14 % | `#DEDEDE` | `#383838` | `#DEDEDE` | `#383838` |
| `HeaderPressed` | header-text · 26 % | `#C2C2C2` | `#525252` | `#C2C2C2` | `#525252` |
| `HeaderTrack` | header-text · 35 % | `#ADADAD` | `#656565` | `#ADADAD` | `#656565` |
| `HeaderInk` | header-text | `#141414` | `#F0F0F0` | `#141414` | `#F0F0F0` |
| `HeaderLine` | border-default | `#D4D4D4` | `#333333` | `#D4D4D4` | `#333333` |
| `Signal` | attention (A Orange, B Amber; seit 1.6.8) | `#D9530F` | `#D9530F` | `#92601F` | `#D5AC70` |
| `OnAccent` | #121212 oder #FFFFFF, höherer Kontrast zu accent | `#FFFFFF` | `#121212` | `#FFFFFF` | `#121212` |

## 4. Programmicon und App-Logo (Token `appIcon`, seit 1.6.0)

Kein Hintergrund; genau zwei Farben je Schema, in App, Taskleiste und Desktop identisch, in Hell und Dunkel gleich. Beim Diktat tauschen die beiden Farben.

| Schema | Grundfarbe | Akzent | auf `#F3F3F3` | auf `#FFFFFF` | auf `#1A1A1A` | auf `#121212` | auf `#202020` (dunkle Taskleiste) |
| --- | --- | --- | --- | --- | --- | --- | --- |
| A · Orange/Blau | `#026FA9` | `#D9530F` | 4,92 / 3,64 | 5,46 / 4,04 | 3,19 / 4,31 | 3,43 / 4,63 | 2,99 / 4,03 |
| B · Petrol/Amber | `#3E7273` | `#92601F` | 4,90 / 4,83 | 5,44 / 5,36 | 3,20 / 3,24 | 3,44 / 3,49 | 2,99 / 3,04 |

Werte je Zelle: Grundfarbe / Akzent. Mindestwert 3:1. Dunkle Windows-Taskleiste #202020: Grundfarben 2,99:1 (A und B), Akzent >= 3. Dokumentierte Ausnahme EX-012; Grundfarben sind Schemaentscheidung.

Abgelöst (nur noch Familienlogos 1.3.0 unter `base/assets/logos/`): `logoVariants` mit dunklem Container `#1A1A1A`, Rahmen `#333333`.

## 5. Kontrastmatrix Text auf Flächen (Ziel 4,5:1)

| Palette | Text | `bg-surface` | `bg-base` | `bg-elevated` | `bg-active` |
| --- | --- | --- | --- | --- | --- |
| A hell | `text-primary` | 18,42 | 16,90 | 15,45 | 13,96 |
| A hell | `text-muted` | 7,00 | 6,42 | 5,88 | 5,31 |
| A hell | `accent-text` | 6,99 | 6,41 | 5,86 | 5,29 |
| A hell | `attention-text` | 7,31 | 6,70 | 6,13 | 5,54 |
| A hell | `success-text` | 7,21 | 6,62 | 6,05 | 5,46 |
| A hell | `error-text` | 7,32 | 6,71 | 6,14 | 5,54 |
| A dunkel | `text-primary` | 15,27 | 16,44 | 13,62 | 11,92 |
| A dunkel | `text-muted` | 6,66 | 7,16 | 5,94 | 5,19 |
| A dunkel | `accent-text` | 7,58 | 8,16 | 6,76 | 5,92 |
| A dunkel | `attention-text` | 9,06 | 9,75 | 8,08 | 7,07 |
| A dunkel | `success-text` | 6,86 | 7,39 | 6,12 | 5,35 |
| A dunkel | `error-text` | 9,17 | 9,87 | 8,18 | 7,15 |
| B hell | `text-primary` | 18,42 | 16,90 | 15,45 | 13,96 |
| B hell | `text-muted` | 7,00 | 6,42 | 5,88 | 5,31 |
| B hell | `accent-text` | 6,91 | 6,34 | 5,80 | 5,24 |
| B hell | `attention-text` | 7,56 | 6,94 | 6,34 | 5,73 |
| B hell | `success-text` | 7,21 | 6,62 | 6,05 | 5,46 |
| B hell | `error-text` | 7,32 | 6,71 | 6,14 | 5,54 |
| B dunkel | `text-primary` | 15,27 | 16,44 | 13,62 | 11,92 |
| B dunkel | `text-muted` | 6,66 | 7,16 | 5,94 | 5,19 |
| B dunkel | `accent-text` | 7,87 | 8,47 | 7,02 | 6,14 |
| B dunkel | `attention-text` | 8,26 | 8,89 | 7,37 | 6,44 |
| B dunkel | `success-text` | 6,86 | 7,39 | 6,12 | 5,35 |
| B dunkel | `error-text` | 9,17 | 9,87 | 8,18 | 7,15 |

## 6. Kontrastmatrix Grafik/Markierung auf Flächen (Ziel 3:1, `border-default` ist Trennlinie ohne Ziel)

| Palette | Rolle | `bg-surface` | `bg-base` | `bg-elevated` | `bg-active` |
| --- | --- | --- | --- | --- | --- |
| A hell | `action-primary` | 5,46 | 5,00 | 4,58 | 4,13 |
| A hell | `accent` | 5,46 | 5,00 | 4,58 | 4,13 |
| A hell | `attention` | 4,04 | 3,71 | 3,39 | 3,06 |
| A hell | `success` | 3,77 | 3,46 | 3,16 | 2,85 ✗ |
| A hell | `error` | 4,83 | 4,43 | 4,05 | 3,66 |
| A hell | `border-control` | 4,54 | 4,17 | 3,81 | 3,44 |
| A hell | `border-default` | 1,48 | 1,36 | 1,24 | 1,12 |
| A dunkel | `action-primary` | 3,19 | 3,43 | 2,85 ✗ | 2,49 ✗ |
| A dunkel | `accent` | 7,58 | 8,16 | 6,76 | 5,92 |
| A dunkel | `attention` | 4,31 | 4,63 | 3,84 | 3,36 |
| A dunkel | `success` | 6,86 | 7,39 | 6,12 | 5,35 |
| A dunkel | `error` | 4,62 | 4,98 | 4,13 | 3,61 |
| A dunkel | `border-control` | 4,41 | 4,74 | 3,93 | 3,44 |
| A dunkel | `border-default` | 1,38 | 1,48 | 1,23 | 1,07 |
| B hell | `action-primary` | 5,44 | 4,99 | 4,56 | 4,12 |
| B hell | `accent` | 5,44 | 4,99 | 4,56 | 4,12 |
| B hell | `attention` | 5,36 | 4,92 | 4,50 | 4,06 |
| B hell | `success` | 3,77 | 3,46 | 3,16 | 2,85 ✗ |
| B hell | `error` | 4,83 | 4,43 | 4,05 | 3,66 |
| B hell | `border-control` | 4,54 | 4,17 | 3,81 | 3,44 |
| B hell | `border-default` | 1,48 | 1,36 | 1,24 | 1,12 |
| B dunkel | `action-primary` | 3,20 | 3,44 | 2,85 ✗ | 2,50 ✗ |
| B dunkel | `accent` | 7,87 | 8,47 | 7,02 | 6,14 |
| B dunkel | `attention` | 8,26 | 8,89 | 7,37 | 6,44 |
| B dunkel | `success` | 6,86 | 7,39 | 6,12 | 5,35 |
| B dunkel | `error` | 4,62 | 4,98 | 4,13 | 3,61 |
| B dunkel | `border-control` | 4,41 | 4,74 | 3,93 | 3,44 |
| B dunkel | `border-default` | 1,38 | 1,48 | 1,23 | 1,07 |

## 7. Weitere freigegebene Paare

| Palette | Vordergrund | Hintergrund | Kontrast |
| --- | --- | --- | --- |
| A hell | `text-on-action` | `action-primary` | 5,46 |
| A hell | `text-on-action` | `action-hover` | 6,99 |
| A hell | `header-text` | `header-bg` | 18,42 |
| A hell | `accent-text` | `accent-muted` | 6,09 |
| A hell | `attention-text` | `attention-muted` | 6,38 |
| A hell | `text-primary` | `accent-muted` | 16,06 |
| A hell | `text-primary` | `attention-muted` | 16,08 |
| A dunkel | `text-on-action` | `action-primary` | 5,46 |
| A dunkel | `text-on-action` | `action-hover` | 6,99 |
| A dunkel | `header-text` | `header-bg` | 15,27 |
| A dunkel | `accent-text` | `accent-muted` | 6,83 |
| A dunkel | `attention-text` | `attention-muted` | 8,84 |
| A dunkel | `text-primary` | `accent-muted` | 13,76 |
| A dunkel | `text-primary` | `attention-muted` | 14,91 |
| B hell | `text-on-action` | `action-primary` | 5,44 |
| B hell | `text-on-action` | `action-hover` | 6,91 |
| B hell | `header-text` | `header-bg` | 18,42 |
| B hell | `accent-text` | `accent-muted` | 5,83 |
| B hell | `attention-text` | `attention-muted` | 6,40 |
| B hell | `text-primary` | `accent-muted` | 15,53 |
| B hell | `text-primary` | `attention-muted` | 15,59 |
| B dunkel | `text-on-action` | `action-primary` | 5,44 |
| B dunkel | `text-on-action` | `action-hover` | 6,91 |
| B dunkel | `header-text` | `header-bg` | 15,27 |
| B dunkel | `accent-text` | `accent-muted` | 6,27 |
| B dunkel | `attention-text` | `attention-muted` | 6,69 |
| B dunkel | `text-primary` | `accent-muted` | 12,16 |
| B dunkel | `text-primary` | `attention-muted` | 12,37 |

✗ = Paar ist nicht freigegeben (Wert unter dem Ziel); solche Kombinationen dürfen nicht verwendet werden.

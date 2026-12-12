# tka Design-Guideline

Version 1.3.0 · 06.11.2026 · Normative Grundlage

## 1. Zweck und Geltung

Die tka-Familie besteht aus ruhigen, präzisen Arbeitswerkzeugen. Inhalt, Arbeitsfortschritt und nächste sinnvolle Handlung stehen im Vordergrund. Wiedererkennung entsteht durch neutrale Carbon-Flächen, kleine Radien, klare Ausrichtung, die gemeinsame Icon-Palette und die bestehenden App-Logos.

Das System gilt für private Nutzung und den künftigen produktiven Einsatz durch Kollegen. Es muss ohne Vorwissen über die Implementierung verständlich sein. Neue Apps übernehmen den Kern vollständig; bestehende werden nach `MIGRATION.md` schrittweise angepasst. Ein Designauftrag allein erweitert keinen fachlichen Funktionsumfang.

**MUSS** ist eine verbindliche Anforderung. **SOLL** ist der Standard mit dokumentierter Abweichungsmöglichkeit. **KANN** ist optional. Nicht verwendete Komponenten müssen nicht eingebaut werden. Individuelle Fenstermaße, Audiomodelle, Scannerabläufe und Suchfunktionen werden nicht zu allgemeinen tka-Pflichten.

## 2. Priorität und Konflikte

1. Expliziter aktueller Produktauftrag und zwingende Anforderungen der Zielplattform.
2. Bedienbarkeit, Datenerhalt und die anwendbaren Barrierefreiheitsanforderungen.
3. Plattformkonventionen für Navigation, Eingabe, Fenster, Dialoge und assistive Technik.
4. Gemeinsamer tka-Kern und gewählte Farbvariante dieser Guideline.
5. Dokumentierte App-Erweiterungen.

Die tka-Identität bestimmt selbst gestaltete Oberflächen. Native Fensterrahmen, Systemdialoge, Menüs und Eingabehilfen SOLLEN nativ bleiben. Betriebssystemmaterialien werden nicht künstlich nachgebaut. Selbst gestaltete Komponenten bleiben flach; Systemkomponenten dürfen die native Darstellung behalten. Das ist eine bewusste Präzisierung gegenüber dem pauschalen Effektverbot der alten Spezifikation.

Eine bestehende projektspezifische Anweisung wird durch Kopieren dieses Pakets nicht stillschweigend aufgehoben. Konflikte werden im Projektprofil benannt und im konkreten Änderungsauftrag entschieden. Insbesondere bleiben Scn2-spezifische Header-, Startgrößen- und Iconregeln bis zu einem entsprechenden Änderungsauftrag erhalten.

## 3. Gestaltungsprinzipien

- **Arbeitsinhalt zuerst:** Werkzeuge gruppieren, seltene Optionen schrittweise zugänglich machen. Keine dekorativen Dashboardkarten ohne fachlichen Nutzen.
- **Eine erkennbare Hauptaktion:** Navy oder Petrol kennzeichnet die zentrale Handlung eines zusammenhängenden Ablaufs. Auswahlfarbe ist keine zweite beliebige Aktionsfarbe.
- **Zustand erklären:** Text und Symbol ergänzen Farbe. „Offline“ ist bei lokaler Verarbeitung ein normaler Betriebsmodus.
- **Kontrolle erhalten:** Abbruch, Rückgängig und Wiederaufnahme anbieten, sofern fachlich möglich. Kein Themewechsel verliert Eingaben oder Fokus.
- **Vertraute Bedienung:** Betriebssystemkürzel, erwartete Rücknavigation und native Auswahldialoge verwenden.
- **Kompakt, skalierbar:** Dichte spart Raum; sie darf nicht zu abgeschnittenen Texten oder zu kleinen Trefferflächen führen.
- **Sparsame Marke:** Ein Logo und gezielte Akzentflächen genügen. Logo, Header und Status müssen nicht gleichzeitig Aufmerksamkeit beanspruchen.

Diese Auswahl ist eine tka-Synthese. Sie nutzt die Reviewperspektiven des [Apple Design Skill](https://github.com/dickwu/apple-design-skill/blob/main/SKILL.md), übernimmt aber keine pauschale Apple-Optik für Windows oder Android.

## 4. Farbarchitektur

Es gibt zwei unabhängige Achsen: `variant = classic | quiet` und `theme = light | dark | system`. Die Dichte ist eine dritte Achse. Die App-Einstellungen MÜSSEN beide Farbschemata anbieten: A · Orange/Blau (`classic`) und B · Petrol/Amber (`quiet`). **Standard ist A · Orange/Blau** (seit 1.6.1; bis 1.6.0 B · Petrol/Amber). Für jedes Schema stehen „Hell“, „Dunkel“ und „Wie System“ zur Verfügung; Standard der Erscheinung bleibt System. Ein Schemawechsel erhält den Modus, Fokus und Arbeitszustand. Schema und Erscheinung werden gespeichert und vor dem ersten sichtbaren Rendern wiederhergestellt. Ohne gültige gespeicherte Schemaauswahl gilt B, auch bei älteren Einstellungen ohne Schemafeld. Eine gültige Nutzerauswahl hat Vorrang; im Systemmodus wirken Änderungen der Betriebssystempräferenz während der Laufzeit für beide Schemata.

Alle Farben kommen aus `tokens/tka.tokens.json`. Komponenten verwenden semantische Rollen, keine Kopien von Hexwerten. Neutrale Flächen haben R=G=B. Akzent-, Status-, Diagramm- und Logofarben dürfen davon abweichen. Komponenten dürfen nicht anhand der tatsächlichen Hintergrundfarbe erraten, welches Theme aktiv ist.

| Rolle | A · Orange/Blau | B · Petrol/Amber |
| --- | --- | --- |
| Fenster und Inhalt | Neutrales Grau/Anthrazit | Identische neutrale Basis |
| Header | Seit 1.6.0 neutral wie B (vorher Orange) | Neutrale Oberfläche mit Trennlinie |
| Primäre Handlung | Navy | Gedämpftes dunkles Petrol |
| Auswahl/Fokus | Blau | Gedämpftes Petrol |
| Laufend | Blau mit Tätigkeitstext | Petrol mit Tätigkeitstext |
| Warnung | Orange mit Erklärung | Amber mit Erklärung |
| Fehler/Erfolg | Rot/Grün nur für echte Zustände | Gleiche Bedeutung |

**A bewahrt die bisherige Farbidentität, korrigiert aber problematische Anwendungen.** Seit 1.6.0 ist der Header auch in A neutral (Weiß bzw. `#1A1A1A`, Text `text-primary`); Orange bleibt Akzent- und Aufmerksamkeitsfarbe. Das Motiv des App-Logos wird nicht umgefärbt. Kräftiges Orange kennzeichnet im übrigen UI echten Aufmerksamkeitsbedarf, nicht jede laufende Tätigkeit.

**B ist die neue Empfehlung für lange Arbeitssitzungen:** neutrale Header, Primäraktion `#315F60`, Auswahl im hellen Theme `#386768`, im dunklen `#82B8B8`, gedämpfte Aufmerksamkeitsfarbe. Die Logos folgen der Schemaauswahl: A verwendet Blau/Orange, B Petrol/Amber bei identischer Geometrie.

### Rollen und erlaubte Anwendungen

| Token | Zweck |
| --- | --- |
| `bg-base`, `bg-surface`, `bg-elevated`, `bg-active` | Fenster, Inhalt, neutrale Controls, Hover/Pressed |
| `border-subtle`, `border-default` | Dekorative Trennlinien und Gruppenrahmen |
| `border-control` | Erforderliche erkennbare Grenzen von Eingaben und Controls |
| `border-brand` | Erkennbare Grenze dunkler Primärbuttons |
| `action-primary`, `action-hover`, `text-on-action` | Primärbutton und seine Beschriftung |
| `accent`, `accent-muted`, `accent-text` | Indikator/Fokus, Auswahlfläche, lesbarer Link-/Auswahltext |
| `attention`, `attention-muted`, `attention-text` | Symbol, Hinweisfläche, lesbarer Hinweistext |
| `text-primary`, `text-secondary`, `text-muted` | Drei abgestufte Texthierarchien |
| `success`, `error`, `success-text`, `error-text` | Statusmarken und separate lesbare Statusbeschriftungen |
| `header-bg`, `header-text` | Variantenabhängiger Header |

`bg-elevated` ist nur ein historischer Name für eine Helligkeitsstufe. Schatten oder räumliche Elevation entstehen dadurch nicht. `border-default` ist **nicht** automatisch eine ausreichende Eingabegrenze. Niedrig kontrastierende Trennlinien sind ausschließlich dekorativ; notwendige Feldgrenzen verwenden `border-control`.

Textfarben sind für neutrale Flächen und die ausgewiesenen gedämpften Flächen bestimmt. Weiß darf nur auf `action-primary` und `action-hover` stehen. Für kleine farbige Statusbeschriftungen gelten ausschließlich die `*-text`-Rollen. Beliebiges Kombinieren der Palette ist nicht freigegeben. Neue Paarungen müssen gemessen werden; siehe `evidence/contrast-report.md`.

## 5. Kontrast und Zugänglichkeit

Weboberflächen zielen auf WCAG 2.2 AA; native Oberflächen übernehmen die passenden Anforderungen und ergänzen ihre Plattformtests. Das Paket ist keine Konformitätserklärung.

Normaler Text MUSS mindestens 4,5:1 erreichen. Großer Text darf 3:1 verwenden; nach WCAG beginnt er bei 18 pt regulär oder 14 pt fett, entsprechend etwa 24 bzw. 18,67 CSS-Pixel. „Fett“ allein erlaubt keine pauschale Reduktion. Die tka-Farbprüfungen verlangen für alle freigegebenen Textpaare einheitlich 4,5:1. [W3C: Textkontrast](https://www.w3.org/WAI/WCAG22/Understanding/contrast-minimum.html)

Erforderliche Controlgrenzen, Fokus- und Zustandsmerkmale müssen gegen angrenzende Farben erkennbar sein; für die relevanten nichttextlichen Merkmale gilt 3:1. Dekorative Linien unterliegen diesem Zweck nicht. [W3C: Nichttextkontrast](https://www.w3.org/WAI/WCAG22/Understanding/non-text-contrast.html)

Jede Funktion ist mit Tastatur erreichbar. Reihenfolge folgt dem Arbeitsablauf. Komplexe Tabellen und Werkzeugleisten benötigen ein konsistentes Pfeiltasten-/Tabmodell. Dialoge setzen Fokus sinnvoll, halten ihn bei Modalität im Dialog und geben ihn beim Schließen zurück. [W3C: Tastatur](https://www.w3.org/WAI/WCAG22/Understanding/keyboard.html)

Weitere verbindliche tka-Regeln:

- Textvergrößerung bis 200 % ohne Verlust von Inhalt oder Funktionen; keine willkürliche Sperre bei 32 px für vergrößerte Systemschrift.
- Icons erhalten zugängliche Funktionsnamen; sichtbare Beschriftung und zugänglicher Name stimmen in ihrer Bedeutung überein.
- Fokus bleibt sichtbar und wird nicht von Header, Footer oder Overlay verdeckt. Eigene Fokusmarke: 2 logische Einheiten, 2 Abstand; bei farbigem Untergrund kontrastierende innere/äußere Markierung.
- Fehler bleiben beim Feld oder in einer erreichbaren Zusammenfassung sichtbar. Farbe und Tooltip allein genügen nicht.
- Statusmeldungen werden bedarfsgerecht angekündigt, nicht jeder einzelne Fortschrittswert oder jedes Transkriptwort.
- Betriebssystemoptionen für reduzierte Bewegung, erhöhten Kontrast und reduzierte Transparenz werden berücksichtigt. Windows-Kontrastthemes haben Vorrang vor Markenfarben.
- Keine ausschließlich per Drag-and-drop oder Hover erreichbare Funktion. Für Spaltensortierung, Umordnung und Splitter gibt es alternative Bedienung.
- Wesentliche Audiomeldungen erhalten visuelle Entsprechungen. Für Aufzeichnungen und Transkripte sind die anwendbaren Medienanforderungen im App-Profil festzulegen.

## 6. Geometrie und Dichte

Maße sind logische Einheiten: CSS-Pixel, WPF-DIP bzw. native Punkte/dp. Es sind keine physischen Pixel. Rahmen SOLLEN auf dem Plattformpixelraster liegen.

| Grundlage | Wert |
| --- | --- |
| Abstandsreihe | 4, 8, 12, 16, 24, 32 |
| Radien | 3 für kleinste Formen, 4 für Controls, 6 für Panels, 8 für Dialoge |
| Rahmen | 1; Fokus 2 |
| Icongröße | 16 regulär, 20 für gewichtige Werkzeuge, 24 für große/touchnahe Darstellung |
| Desktoptoolbar | mindestens 48; Markenheader 48 mit Logo 36 (seit 1.6.8, vorher 60) |
| Panelkopf | mindestens 36; wächst bei vergrößerter Schrift |
| Sidebar | Richtwert 200–280, verstellbar wo sinnvoll; Scn2-Bestand 300 |

| Dichte | Compact · Desktop | Comfortable · Desktop | Touch |
| --- | --- | --- | --- |
| Control-Trefferfläche | mindestens 28 × 28 | mindestens 36 × 36 | iOS 44 × 44 pt, Android 48 × 48 dp |
| Einzeilige Zeile | mindestens 32 | mindestens 40 | mindestens 48, ggf. größer |
| Panelpadding | 12 | 16 | 16 |
| Controlabstand | 4–8 | 8 | 8 |

Die sichtbare Icongröße ist unabhängig von der Trefferfläche. Desktop-Compact ist der Standard für diese Arbeitswerkzeuge; Touch verwendet seine eigenen Mindestwerte. Automatische Anpassung an grobe Zeiger darf eine größere Oberfläche wählen, aber nicht plötzlich während einer Aktion das Layout verschieben. Explizite Dichtepräferenz erhalten.

Die Web-Mindestanforderung für Pointerziele beträgt nach WCAG 24 × 24 CSS-Pixel mit definierten Ausnahmen. Die tka-Desktopwerte liegen darüber; Touch erhält eine bewusst größere Produktvorgabe. [W3C: Zielgröße](https://www.w3.org/WAI/WCAG22/Understanding/target-size-minimum.html)

Höhen sind grundsätzlich Mindesthöhen. Inhalt und bevorzugte Textgröße dürfen Controls und Zeilen wachsen lassen. Virtualisierte Tabellen müssen veränderte Zeilenhöhen in ihrer Positionsberechnung berücksichtigen.

## 7. Typografie

| Rolle | Desktop | Mobil | Gewicht / Zeilenhöhe |
| --- | --- | --- | --- |
| Arbeitsinhalt | 14 | iOS 17 pt / Android 16 sp | 400 / 1,5 |
| UI-Label, Liste | 13–14 | 16–17 | 400–500 / mindestens 1,4 |
| Hilfstext, Metadaten | 12 | 13–14 | 400 / 1,5 |
| Paneltitel | 12 | 13–14 | 600 / 1,4 |
| Dialogtitel | 18 | 20 | 600 / 1,3 |
| Ansichtstitel | 18–20 | 22 | 600 / 1,3 |
| Fachliche Kennzahl | 22–28 | 24–28 | 600 / 1,2 |
| Buildkennung | 12 Monospace | 12–13, skalierend | 400 / 1,5 |

Windows/Linux/Web dürfen Inter nutzen, wenn lokal mitgeliefert und lizenziert; sonst Systemfallback. Apple-native Oberflächen SOLLEN Systemschrift und native Textstile einsetzen. Keine Apple-Schriftdateien für andere Plattformen kopieren. CSS-Stack: `Inter, -apple-system, BlinkMacSystemFont, "Segoe UI Variable", "Segoe UI", Cantarell, Ubuntu, sans-serif`.

Monospace ist für Logs, Code, Hashes, IPs, Pfade bei technischem Bedarf und Zeit-/Buildkennungen bestimmt. Namen und Fließtext bleiben proportional. Zahlenkolonnen verwenden tabellarische Ziffern. Keine externen Fontdienste für portable/offline Apps.

Paneltitel verwenden standardmäßig normale deutsche Schreibweise. Kurze bestehende Versaltitel können erhalten bleiben; keine langen Absätze in Großbuchstaben. Nicht alle Labels werden automatisch transformiert. In Web-Themes sind Schriftgrößen in `rem` angelegt; eine skalierende Basis und Zoom bleiben möglich.

## 8. Layout und Navigation

Arbeitsfenster bestehen bei Bedarf aus Header/Toolbar, flexiblem Arbeitsbereich und Footer. Navigation wird nur eingeführt, wenn die Produktstruktur sie benötigt. Dpl2 braucht keine Pflichtsidebar; Scn2 braucht keine mobile Desktopkopie.

Die Anordnung folgt verfügbarer Fläche und Inhalt, nicht einem bestimmten Gerätenamen. Richtwerte für die Referenz: unter 640 eine Spalte, 640–959 adaptive Aufteilung, ab 960 Sidebar und mehrere Panels, sofern funktional sinnvoll. Diese Grenzen sind Startwerte; die App muss ihre echten Inhalte prüfen.

Bei kleiner Breite: seltene Werkzeuge in ein benanntes Menü, sekundäre Panels als eigene Ansicht oder aufklappbaren Bereich, Hauptaktionen und Einstellungen weiter erreichbar. Keine Funktion verschwindet ersatzlos. Lange Pfade dürfen umbrechen oder in einem erreichbaren Detailbereich vollständig angezeigt werden.

Web-Fließinhalte müssen bei 320 CSS-Pixel Breite funktionieren. Echte Tabellen oder Diagramme dürfen ihren erforderlichen zweidimensionalen Bereich intern scrollen; die gesamte App bekommt deshalb keine horizontale Scrollpflicht. [W3C: Reflow](https://www.w3.org/WAI/WCAG22/Understanding/reflow.html)

Panels verwenden eine klare Außenbegrenzung und innere Abstände. Keine Verschachtelung gerahmter Karten ohne Informationsgewinn. Integrierte Texteditoren benötigen nicht noch einen zweiten Außenrahmen. Splitter sind erreichbar, per Tastatur verstellbar und zurücksetzbar.

## 9. Icons und App-Logos

**Die gelieferte Palette mit 24 gefüllten SVGs ist die Standardquelle.** Sie hat Vorrang vor der älteren pauschalen Forderung nach Linienicons. Bytegleiche Originale liegen in `assets/icons/`; `assets/icon-map.json` ordnet ihnen Funktionen zu. Die ursprüngliche 24er-Zeichenfläche bleibt erhalten. Kein automatisches Vergrößern jeder Silhouette auf dieselbe Bounding Box; dadurch würden optische Proportionen verloren gehen.

Funktionsicons verwenden im UI eine semantische, einfarbige Tönung. Originaldateien nicht pauschal per CSS auf `fill:none; stroke:currentColor` umstellen. Die gelieferten SVGs enthalten eigene Füllwerte; der Webadapter setzt die Tönung per Maske um. Für native Vektorrenderer darf eine abgeleitete Themefassung erzeugt werden, deren Herkunft dokumentiert bleibt.

Fehlende Funktionen dürfen durch ein zurückhaltendes, konsistentes Ergänzungsset abgedeckt werden. Keine Emoji als Werkzeuge. System-Dateiicons und Dokumentvorschauen sind Inhaltskennzeichnungen und dürfen ihre originale Darstellung behalten. Auf Apple-Plattformen sind native Systemzeichen für Systemnavigation eine begründete Ausnahme; keine SF-Symbol-Dateien ungeprüft auf andere Plattformen übertragen.

Jedes reine Iconwerkzeug MUSS einen Funktionsnamen und auf Desktop einen Tooltip haben. Tooltips erscheinen auch bei Tastaturfokus; wichtige Informationen bleiben zusätzlich anders erreichbar. Ein Logo, das Hilfe öffnet, wird ausdrücklich als „Anleitung öffnen“ benannt. **Ein Logo je Fenster (seit 1.6.2):** Steht das Logo groß im App-Header, zeigt die Titelleiste darüber kein weiteres Logo, nur den Programmnamen ganz linksbündig; das Programmicon bleibt für Taskleiste, Alt+Tab und Tray.

App-Logos folgen dem ausgewählten Farbschema: A verwendet die bisherigen blauen/Navy-Motivteile mit Orangefokus, B verwendet helle und dunkle Petrol-Motivteile mit Amberfokus. Dunkler Container `#1C1C1C`, Rahmen `#333333`, Geometrie und genau ein zusammenhängendes Fokuselement bleiben gleich. Die Rollen stehen in `logoVariants`; innerhalb eines Schemas bleibt das Logo bei Hell/Dunkel unverändert. Keine Effekte. Sichtprüfung in 16/24/48 und Plattformexporten; native äußere Maskierung respektieren. Die Action-Icon-Palette ist keine Logo-Palette.

Die vollständigen verbindlichen Regeln für Konstruktion, Kleinstvarianten, Wortmarke, Plattformexporte und Abnahme stehen in [Programmicon und Logo](APP-ICONS.md). Neue Logo-Aufträge verwenden `templates/APP-ICON-BRIEF.md`. Die Designreferenz zeigt die vier Bestandsmotive mit automatisch wechselnden Schemafarben.

## 10. Verhalten und Rückmeldung

Komponentenverträge stehen in `COMPONENTS.md`. Jede interaktive Komponente benötigt Default, Hover (falls vorhanden), Pressed, Focus und Disabled; Auswahl und fachliche Zustände kommen hinzu, wo sinnvoll. Fokus, Auswahl und Hover sind unabhängig.

Fehlerbenennung: Was ist fehlgeschlagen? Was bleibt erhalten? Was kann der Nutzer tun? Beispiel: „Die Datei konnte nicht gespeichert werden. Der Text bleibt geöffnet. Anderen Ordner wählen.“ Keine internen Exceptionnamen als alleinige Erklärung; technische Details separat kopierbar anbieten.

Lange Vorgänge reagieren sofort sichtbar, zeigen die aktuelle Tätigkeit und erlauben Abbruch, wenn technisch möglich. Prozentangaben nur bei messbarem Gesamtumfang. Bei unbekannter Dauer unbestimmten Fortschritt mit Tätigkeitstext verwenden. Keine erfundenen Restzeiten. Abbruch unterscheidet sich von Erfolg und Fehler.

Für Live-Text: neue Inhalte sichtbar ankündigen, aber beim Lesen älterer Abschnitte nicht zwangsweise ans Ende scrollen. „Zum neuesten Abschnitt“ anbieten. Aufnahmezustand zusätzlich als Text zeigen; Stoppen und Pausieren unterscheiden. Nachbearbeitung darf keine neue Aufnahme vortäuschen.

Rückgängig ist bei reversiblen Änderungen zu bevorzugen. Irreversible Löschung braucht klare Benennung, betroffenen Umfang und Abbrechen. Standardfokus liegt nicht auf der destruktiven Aktion. Betriebssystemweite Papierkorbleerung wird nicht zu einer harmlosen „Aufräumen“-Aktion umbenannt.

## 11. Sprache und Inhalte

Dokumentation und Standardbeispiele sind Deutsch; Token- und technische Funktionsnamen Englisch. Apps SOLLEN Deutsch und Englisch unterstützen, wenn dies im Bestand bereits vorgesehen ist. Texte zentral lokalisieren; keine Satzfragmente zusammenbauen. Layouts mit deutlich längeren Übersetzungen prüfen.

Standardton: knapp, sachlich, freundlich, bevorzugt ohne Anrede. Falls Anrede nötig ist, standardmäßig „du“; ein Unternehmensprofil kann einheitlich „Sie“ festlegen. Deutsche Groß-/Kleinschreibung, keine englische Title Case auf deutsche Beschriftungen übertragen.

Buttons benennen die Handlung: „Änderungen speichern“, „Ordner wählen“, „Aufnahme starten“. „OK“ nur für reine Bestätigung ohne weitere Handlung. „Schließen“, „Im Hintergrund weiterlaufen“ und „App beenden“ sind unterschiedliche Aktionen. Trayverhalten muss erklärt werden und eine echte Beendenfunktion besitzen.

Leerer Zustand: kurze Erklärung plus nächster Schritt. Keine Treffer: Suchbegriff/Filter prüfen lassen, keine Datenlöschung empfehlen. Erfolgsmeldungen bleiben kurz; keine modalen Standard-Erfolgsmeldungen bei jeder Routineaktion.

## 12. Footer und Buildkennung

Auf jeder Hauptansicht stehen Status und eigene Buildkennung außerhalb des scrollenden Arbeitsinhalts. Rechts unten: `v<VERSION> · <lokales Builddatum>, <Uhrzeit> <CET/CEST>`. Das App-Profil darf für bestehende Projekte deren exaktes Kennungsformat erhalten. Version und Buildzeit stammen aus zentralen Buildmetadaten; Startzeit oder aktuelle Uhrzeit ersetzen sie nicht.

Zeitstempel eindeutig mit Offset/UTC speichern, für die Anzeige `Europe/Berlin` verwenden. Kein pauschales CET im Sommer. Unbekannte Daten ehrlich anzeigen. Die Referenzkennungen sind ausdrücklich Muster und keine echten App-Builds.

Die Kennung darf als changelogöffnender Button dienen, muss dann die volle Trefferfläche und einen Namen erhalten. Lange Kennungen dürfen vollständig in eine eigene rechtsbündige Zeile wechseln. Mobile Safe Areas, Navigation und Bildschirmtastatur berücksichtigen; Schriftvergrößerung hat Vorrang vor starrer Footerhöhe.

## 13. Bewegung und Effekte

Selbst gestaltete Controls: keine Schatten, Farbverläufe, Glas-/Blurflächen oder künstlichen 3D-Kanten. Dialogabdunklung ist eine gleichmäßige transparente Fläche. Funktionale Übergänge SOLLEN 100–150 ms dauern; keine dekorativen Dauerschleifen. Reduzierte Bewegung entfernt Verschiebung und Rotation; Tätigkeit bleibt als Text erkennbar. Echte Audiometer und Fortschrittsanzeigen dürfen fachliche Echtzeitänderungen zeigen.

## 14. Anpassung, Qualität und Weiterentwicklung

Das Projektprofil definiert Plattformen, die verpflichtende Schemaauswahl mit Standard A (seit 1.6.1), Dichte, Kernabläufe, Datenrisiken und Spezialkomponenten. App-Akzente dürfen Logo/Inhalt und benannte fachliche Darstellungen ergänzen; sie ersetzen nicht spontan Primär-, Fokus- oder Fehlerrollen. Jede Abweichung nennt Zweck, betroffene Regel, Ersatzlösung und Prüfung.

Qualität wird anhand realer Aufgaben beurteilt: Übersetzen, Aufnahme pausieren/fortsetzen, Suchergebnis öffnen, Verzeichnis untersuchen. Zuerst Zugänglichkeit und Datenerhalt, dann Plattformbedienung, Konsistenz und Feinschliff. Der [Apple Design Skill](https://github.com/dickwu/apple-design-skill/blob/main/SKILL.md) dient als Reviewstruktur; tka-Ausnahmen sind hier bewusst dokumentiert.

Neue Quellenstände werden vor Übernahme geprüft. Keine automatische Aktualisierung externer HIG-Kopien in produktiven Projekten. Änderungen am Kern benötigen Versionsänderung, Änderungsnotiz und gegebenenfalls Migrationshinweis.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Controls;
using ZusiMeterGaugesLib.CompoundGauges;

namespace ZusiMeter
{
  // 3.13 - 18.08.2024
  // Korrekturen:
  // - Fehler ´"Die Sequenz hat keine Elemente" behoben
  // - Anpassung an Zusi 3.5.x

  // 6.2 - 19.09.2024
  // Änderungen:
  // - Umstellung auf.net6
  // Korrekturen:
  // - Roadrunner piept wieder
  // Neu:
  // - Solldruck der Hauptluftleitung als horizontale und vertikale Anzeige.

  // 6.2.1 - 21.09.2024
  // Korrekturen:
  // - Titel und About-Inhalt stimmen wieder
  // - Vorschau geht im Konfigurator auch wieder
  // Neu:
  // - Solldruck der Hauptluftleitung in Manometer und Digitalanzeige

  // 6.3 - 23.09.2024
  // Korrekturen:
  // - Icons werden wieder richtig angezeigt
  // Neu:
  // - Im ZusiMeter Layout gibt es eine neuen Button "Zu ZUSI-Autostart hinzufügen" (hinter dem Button "Layout-Auswahl")
  //   Dieser Button ermöglicht es, das gerade aktive Layout automatisch mit einem Zugstart von ZUSI starten zu lassen.
  // - ZusiMeter wird nach dem ersten Start in das ZUSI-Menu Konfiguration eingetragen (Hinter ZUSI Display)
  //   Bei Auswahl des Menu-Punktes "ZusiMeter" wird automatisch das letzte aktive Layout geladen.
  //

  // 6.4 - 24.09.2024
  // Korrekturen:
  // - TextAnzeigen mit mehr als 4 Nachkommastellen werden jetzt vollständig angezeigt (inklusive "-")
  // Änderungen:
  // - Die ZusiMeterLayouts werden jetzt standardmäßig im öffentlichen Zusi-Datenverzeichnis gespeichert:
  //   %Daten%\_Tools\ZusiMeter\ZusiMeterLayouts
  //   Aus Kompatibilitätsgründen wird das bisherige Verzeichnis "Dokumente/ZusiMeterLayouts" weitervendet, wenn es existiert.

  // 6.4.1 - 25.09.2024
  // Korrekturen:
  // - Verbindung mit ZUSI geht wieder
  // Änderungen:
  // - Angezeigte Version von ZusiMeter 6.4.1

  // 6.5.0 - 29.09.2024
  // Änderungen:
  // - XCEED Extended WPF toolkit ersetzt durch DotNetProjects.Extended.Wpf.Toolkit (Lizenzänderung bei XCEED für freie Lizenz erlaubte nur noch 10 User)
  // - ZusiMeter: Hintergrund kann jetzt auf einen beliebiges Hintergrund, eine Farbe oder Transparent eingestellt werden.

  // 6.5.1 - 08.10.2024
  // Änderungen:
  // - ZusiMeterKonfigurator in ZusiMeter integriert
  // - Neues Hauptmenu - Datei, Einstellungen, Info
  // - Zusi-Verbindungseinstellungen über Einstellungsmenu - Einstellungen->Optionen->Verbindungen
  // - Dokumentation kann über Info->Dokumentation erreicht werden. Dokumentations ist in Arbeit...
  // - Kontext-Menu für Layout in der Layoutauswahl: "Layout anzeigen","Layout Bearbeiten","Layout zu ZUSI-Autostart hinzufügen"
  // - Mit Rechtsklick auf Verbidnungsicon rechts, kann in die Verbindugseinstellungen gewechselt werden.
  // - Aus Layoutanzeige oder Layoutbearbeiten zurück zur Layoutauswahl über Menü-Datei-Zurück zur Layoutauswahl.

  // 8.0.1 - 10.1.2026
  // Änderungen:
  // - update auf Net 8.0
  // - added Tracking Component with OSM-Gmap and Routegraph

  // 8.0.2 - 18.1.2026
  // Änderungen:
  // - componenttracking -> componentcontrol (removes display parameters)
  // - Component PZB/LZB: new Displaymode 3 for Indusi I60 variants

  // 8.1.0 - 08.12.2026
  // Änderungen:
  // - Oberfläche, Layoutauswahl, Anzeige, Editor und Optionen kommen aus der gemeinsamen Bibliothek ZusiMeterLib (wie in ZusiStart);
  //   ZusiMeter.exe ist nur noch die Hülle darum (Fenster, Start-Layout von der Kommandozeile, Zusi-Menü, Tracking-Fenster)
  // - Tracking-Fenster bleibt in der exe (Data/TrackingDaten.cs)
  // - Streckenplan: derselbe Routegraph wie in ZusiStart (Bibliothek Routegraph2Lib) mit allen Funktionen von dort,
  //   z.B. OpenStreetMap als Hintergrund, Zusi-Netz, Visualisierungen, Zug folgen; Einstellungen in Temp\ZusiMeter\routegraph.json
  // - Die eigene OSM-Karte im Tracking-Fenster entfaellt (OSM ist als Hintergrund im Streckenplan verfuegbar)
  // - Tracking-Fenster ohne AvalonDock: der Streckenplan liegt direkt im Fenster (der innere Reiter liess sich schliessen und
  //   dann nicht wieder einblenden); Vollbild maximiert das Fenster randlos; kein Betriebsstellen-Kontextmenue (nur ZusiStart)
  // - Tracking funktioniert auch, wenn das Tracking-Fenster erst waehrend einer laufenden Zugfahrt geoeffnet wird

  // 8.1.1 - 09.12.2026
  // Neu:
  // - Klappbare Abschnitte im Layout (ZusiMeterLib 8.0.5-8.0.7): Kopfzeile mit Pfeil klappt die Zeilen darunter ein oder aus,
  //   Zustand wird pro Layout gemerkt; im Editor unter "Abschnitte (ein-/ausklappbar)"; auch in der Layout-Vorschau
  // - Versionsnummer in der Titelzeile und im Fenster "Über ZusiMeter" (dort zusaetzlich die Version von ZusiMeterLib)

  // 8.1.2 - 09.12.2026
  // Fehlerbehebung (ZusiMeterLib 8.0.9):
  // - Option "Fenstergröße automatisch an Layout anpassen": bei schmalen Layouts blieb das Fenster breiter als das Layout
  //   (Mindestgröße 400x300 der Layoutauswahl) und ließ sich auch von Hand nicht kleiner ziehen. Während der Anzeige gilt
  //   jetzt eine kleinere Mindestgröße; die Statusleiste bricht bei schmalem Fenster in eine zweite Zeile um.
  //   Layoutauswahl und Editor bekommen wieder die vom Anwender eingestellte Fenstergröße.
  // - Nach Zurück war die Layoutauswahl um die Breite des zuletzt angezeigten Layouts nach rechts verschoben.
  // - Beim ersten Anzeigen nach dem Programmstart konnte das Fenster auf Menü und Statusleiste zusammenschrumpfen (Layout leer),
  //   wenn das Layout noch nicht fertig aufgebaut war. Die Größe wird jetzt aus dem Layoutraster berechnet.
  // - Layoutanzeige: Hintergrund des Layouts (z.B. Holzoptik) und Zoom fehlten, weil die Bindungen ihr Ziel nicht fanden
  // Wieder wie in früheren Versionen:
  // - Statusleiste mit Symbolen statt Textknöpfen: Fenster immer im Vordergrund, Zurück (schwarzer Punkt), Ohne Rand (Quadrat),
  //   Tracking-Fenster öffnen (T)
  // - Fenster ohne Rand: oben rechts Verschieben (graues Quadrat) und Schließen (rotes X); ausblendbar mit der Option
  //   "Layoutanzeige ohne Rahmen: Verstecke Verschiebe- und Schließenicon"
  // Neu:
  // - Menü Info: "Logdatei öffnen" und "Log-Ordner öffnen" (wie in ZusiStart)
  // - Option "Fenstergröße automatisch an Layout anpassen" ist ab Werk eingeschaltet (z.B. für eine neu entpackte ZusiMeter.exe)

  // 8.1.3 - 09.12.2026
  // Änderungen (ZusiMeterLib 8.1.0):
  // - Alle Einstellungen stehen jetzt in einer Datei: %LOCALAPPDATA%\ZusiMeter\ZusiMeter.json
  //   (Verbindung, Layout-Ordner, Optionen, Hintergründe, Lautstärke, Position und Größe von Hauptfenster und Tracking-Fenster,
  //   eingeklappte Abschnitte, Einstellungen des Streckenplans).
  //   Bisher lagen sie in den Windows-Benutzereinstellungen, die für jede Programmversion und jeden Programmordner getrennt
  //   gespeichert werden. Nach einem Update oder mit einer ZusiMeter.exe an einem anderen Ort waren die Einstellungen weg.
  //   Das ist jetzt behoben.
  // - Beim ersten Start werden die bisherigen Einstellungen einmal übernommen (Benutzereinstellungen aller früheren Versionen,
  //   window.ini, abschnitte.txt, routegraph.json). Die alten Dateien bleiben unverändert liegen.

  // 8.1.4 - 10.12.2026
  // Änderungen (ZusiMeterLib 8.1.1):
  // - Layout-Abschnitte wirken nur noch auf die Spalten, die ihre Kopfzeile breit ist. Zwei Abschnitte nebeneinander
  //   (z.B. "Allgemein" links und "E-Lok" rechts) lassen sich jetzt getrennt ein- und ausklappen.
  //   Eine Zeile verschwindet ganz (alles darunter rückt nach oben), wenn sie in allen Spalten eingeklappt oder leer ist.
  //   Eine Kopfzeile über die volle Layoutbreite wirkt wie bisher.
  // - Editor: Der blau markierte Bereich eines Abschnitts reicht nur noch über die Breite der Kopfzeile.

  // 8.1.5 - 10.12.2026
  // Neu im Layout-Editor (ZusiMeterLib 8.1.2):
  // - Wird die Kopfzeile eines Abschnitts verschoben, wandern alle Elemente im Abschnitt mit.
  // - Mehrfachauswahl: Strg+Klick wählt Elemente aus oder ab (orange umrandet). Zieht man eines davon,
  //   werden alle ausgewählten Elemente gemeinsam verschoben. Klick auf eine freie Stelle hebt die Auswahl auf.
  // - Abschnitt vergrößern/verkleinern: am unteren Rand des blauen Bereichs (Mauszeiger ↕) mit der Maus ziehen.

  // 8.1.6 - 10.12.2026
  // Korrektur (ZusiMeterLib 8.1.3):
  // - Eingeklappte Abschnitte: Jede Spalte rückt jetzt für sich nach oben. Was unter einem eingeklappten Abschnitt liegt
  //   (z.B. die Uhr unter "Allgemein" oder der Abschnitt "Diesel-Lok" unter "E-Lok"), rutscht in seiner Spalte hoch,
  //   auch wenn daneben noch Anzeigen stehen.

  // 8.1.7 - 10.12.2026
  // Neu im Layout-Editor (ZusiMeterLib 8.1.4):
  // - Jedes Element zeigt oben links klein den Namen, unter dem es in der Werkzeugleiste steht
  //   (z.B. "Zugbeeinflussung (LZB)", "Bremse (+)"); derselbe Name erscheint als Tooltip.
  // - Ein-/ausschalten mit "Komponentennamen anzeigen" rechts über dem Zoom-Regler; die Einstellung wird gemerkt.

  // 8.1.8 - 10.12.2026
  // Korrektur (ZusiMeterLib 8.1.5):
  // - "Komponentennamen anzeigen" wird für Grafik- und Text-Layouts getrennt gemerkt. Bei Text-Layouts ist es
  //   ab Werk aus, weil das Etikett dort die niedrige Anzeige verdeckt.

  // 8.1.9 - 10.12.2026
  // Neu (ZusiMeterLib 8.1.9, ZusiMeterGaugesLib 8.0.4):
  // - Design der Instrumente pro Layout wählbar: im Layout-Editor unter den Layout-Einstellungen "Design" =
  //   Standard (bisheriges Aussehen) oder A "Führerstand" (flach und dunkel, farbiger Wertebogen, Digitalwert in der Mitte).
  //   Design A gilt zunächst für die Rundinstrumente; weitere Instrumente und die Designs B und C folgen.
  // - Neue Hintergründe: Anthrazit Karbon, Nachtblau Verlauf, Gebürstetes Metall, Pult hellgrau
  //   (Hintergrund einstellen > Textur verwenden > Auswahlliste).

  // 8.1.10 - 10.12.2026
  // Neu (ZusiMeterLib 8.1.10, ZusiMeterGaugesLib 8.0.5):
  // - Design A "Führerstand" jetzt auch für Balkenanzeigen (waagerecht/senkrecht, Tacho), Digitalanzeigen,
  //   Meldeleuchten (eckig, rund, EL, mehrfarbig), LED, Taster, Dreh- und Schiebeschalter, Uhr (analog und digital),
  //   Bremsmanometer und Fahrschalter.
  // Korrektur:
  // - Digital-Zusammenbauten (z.B. Zugkraft digital) bekamen in Design A fälschlich das Rundinstrument-Aussehen.

  // 8.1.11 - 10.12.2026
  // Neu (ZusiMeterLib 8.1.11, ZusiMeterGaugesLib 8.0.6):
  // - Design A "Führerstand" auch für die Baugruppen: PZB, LZB, ETCS, PZB/LZB(/ETCS), ZBS, Zugbeeinflussung A, Türen,
  //   Sifa, Fahrsperre, Notbremssystem, Stromabnehmer, Fahrtrichtung, Tracking (flacher dunkler Rahmen, helle Schrift).

  // 8.1.12 - 10.12.2026
  // Neu (ZusiMeterLib 8.1.12, ZusiMeterGaugesLib 8.0.7):
  // - Designs B "Glas" (dunkelblau, leuchtender cyanfarbener Zeiger) und C "Hell" (helles Zifferblatt, dunkle Schrift,
  //   roter Zeiger) im Layout-Editor unter "Design" wählbar; sie gelten für alle Instrumente und Baugruppen.

  // 8.1.13 - 12.12.2026
  // Korrektur (ZusiMeterLib 8.1.13), Option "Layoutanzeige immer ohne Rahmen":
  // - Das Hauptfenster wird ausgeblendet, solange das Layout im Fenster ohne Rand angezeigt wird, und beim Schließen
  //   des Fensters ohne Rand wieder gezeigt (Layoutauswahl, Verbindung zu Zusi wird wieder aufgebaut).
  // - Der Verbindungspunkt zeigt den Zustand der Verbindung des Fensters ohne Rand (wird grün).
  // - Position und "Immer im Vordergrund" des Fensters ohne Rand werden gespeichert (ZusiMeter.json, Fenster "OhneRand").
  // - Ein beim Start übergebenes Layout (Kommandozeile, Zusi-Menü) wird bei gesetzter Option ohne Rahmen geöffnet.

  // 8.1.14 - 13.12.2026
  // Änderungen (ZusiMeterLib 8.1.14), Layoutanzeige ohne Rahmen:
  // - Der rote Schließen-Knopf zeigt zugleich den Zustand der Verbindung zu Zusi (rot = keine Verbindung,
  //   gelb = Verbindung wird aufgebaut, grün = verbunden), wie der Verbindungspunkt in der Statusleiste.
  //   Der Tooltip nennt die Verbindung.
  // - Das Schließen des Layouts (Knopf, Esc, Kontextmenü) beendet das Programm.
  // - Neue Option "Beim Layoutschließen zurück zur Layoutauswahl": dann wird wie bisher die Layoutauswahl gezeigt.

  // 8.1.15 - 13.12.2026
  // Änderungen (ZusiMeterLib 8.1.15, ZusiMeterGaugesLib 8.0.8):
  // - Der Railrunner-Ton ("miep-miep") wurde beim Programmstart ausgelöst, wenn ein Layout mit Railrunner
  //   in der Vorschau stand. Der Probeton klingt jetzt nur noch, wenn die Lautstärke am Regler (Mausrad)
  //   geändert wird; der Ablaufton am Ende der Zuglänge bleibt unverändert. Gilt auch für die Anzeige
  //   "Nächster Halt" (Gong).

}

# ZusiMeterLib

ZusiMeter als WPF-Control für Zusi 3. Wird von der eigenständigen ZusiMeter-App und von ZusiStart verwendet, damit der Code nur noch an einer Stelle gepflegt wird.

## Inhalt

- `ZusiMeterControl`: Anzeige-Modus. Lädt beim Anzeigen das Standardlayout und zeigt die Daten von Zusi an.
- `ZusiMeterAppControl`: App-Modus mit Menü, Layoutauswahl, Layouteditor, Optionen und Info.
- Start- und Editorseite, Dialoge (Optionen, Info, Hilfe), Themes und Bilder (als WPF-Ressourcen).
- Datendateien: `GaugePool.xml`, `zusimeter.xsd`, Beispiel-Layouts und Dokumentation. Sie werden im Ausgabeordner der Anwendung unter `ZusiMeter\` abgelegt. `zusimeter.xsd` liegt zusätzlich im Programmordner, weil ZusiMeterGaugesLib die Datei dort sucht.

Abhängigkeiten: ZusiMeterGaugesLib 8.0.6, ZusiFahrpultLib 8.0.5, Sovoma, Zusisuplib, DotNetProjects.Extended.Wpf.Toolkit, WebView2.

## Anbindung an die Anwendung

Die Anwendung trägt vor dem Erzeugen des ersten Controls ihre Implementierung von `IZusiMeterHost` ein:

```csharp
ZusiMeter.ZusiMeterHost.Current = new MeinZusiMeterHost();
```

| Mitglied | Bedeutung |
|---|---|
| `EinstellungenGeladen` | `false`: Das Control baut sich erst beim ersten Anzeigen auf. |
| `ZusiMeterEingeschaltet` | Anzeige-Modus ist eingeschaltet (in ZusiStart die Option „ZusiMeter-Daten anzeigen“). |
| `StandardLayoutDatei` | Layout für den Anzeige-Modus; leer bedeutet `ZusiMeter\ZusiMeterLayouts\Zusimeter_Standard_Layout.zmlf`. |
| `ZusiMeterOrdner` | Ordner mit den Datendateien, Vorgabe `<Programmordner>\ZusiMeter`. |
| `InfoText` | Zusatzzeile in „Über ZusiMeter“. |
| `AutostartMoeglich` | Ob „Layout zu ZUSI-Autostart hinzufügen“ angeboten wird. |
| `FensterAnpassbar` | Ob die Option „Fenstergröße automatisch an Layout anpassen“ angeboten wird. |
| `FensterAnpassbarFuer(fenster)` | Ab 8.1.7: ob genau dieses Fenster an das Layout angepasst werden darf (Vorgabe `FensterAnpassbar`; ZusiStart: nur das eigene ZusiMeter-Fenster). |
| `LayoutAktivierenText`, `LayoutAktivieren(datei)` | Ab 8.1.8: Text und Aktion für „Aktuelles Layout aktivieren“ in der Layoutauswahl (null = wie bisher „Aktuelles Layout anzeigen“). ZusiStart merkt das Layout als Standardlayout. |
| `ControlAktiv(control)` | Wird aufgerufen, sobald das Control im Anzeige-Modus Daten verarbeitet. |

Ohne eigene Implementierung gilt `StandardZusiMeterHost`. Davon kann man ableiten und nur das Nötige überschreiben.

Die Baugruppe Tracking aus ZusiMeterGaugesLib wird getrennt davon über `ZusiMeterGaugesLib.Interfaces.TrackingHost.Current` angebunden.

## Klappbare Abschnitte (ab 8.0.5)

Ein Abschnitt ist eine Kopfzeile im Layout, die die Rasterzeilen direkt darunter ein- und ausklappt:

```xml
<Abschnitt col="0" row="4" sizeX="4" sizeY="1" Titel="Zugkraft … Vmax" Zeilen="8" Eingeklappt="false"/>
```

- Ein Abschnitt umfasst die `Zeilen` Rasterzeilen unter der Kopfzeile, und zwar nur in den Spalten der Kopfzeile (ab 8.1.1, vorher immer alle Spalten). So lassen sich nebeneinander liegende Abschnitte (z.B. „Allgemein“ links, „E-Lok“ rechts) getrennt einklappen. Eine Kopfzeile über die volle Layoutbreite wirkt wie bisher.
- Anzeige-Modus: Klick auf die Kopfzeile klappt ein oder aus. Die Anzeigen, die im Bereich des Abschnitts beginnen, werden versteckt. Ab 8.1.3 rückt jede Spalte für sich nach oben: eine Anzeige wandert um so viele Zeilen hoch, wie in ihren Spalten über ihr eingeklappt sind (reicht sie über mehrere Spalten, um das Minimum). Unten frei gewordene Zeilen bekommen die Höhe 0. Mit „Fenster an Layout anpassen“ schrumpft das Fenster mit.
- `Eingeklappt` ist nur der Anfangszustand. Danach gilt der zuletzt gewählte Zustand pro Layoutdatei und Abschnitt aus `%LOCALAPPDATA%\zusimeter\abschnitte.txt`.
- Editor: Werkzeugleiste „Abschnitte (ein-/ausklappbar)“ in mehreren Breiten. Der Bereich eines Abschnitts (Zeilen darunter, Breite der Kopfzeile) ist blau markiert, Anzeigen, die nur teilweise im Abschnitt liegen, rot.
- Editor ab 8.1.2: Wer eine Abschnitts-Kopfzeile verschiebt, verschiebt alle Elemente mit, die im Bereich des Abschnitts beginnen. Strg+Klick wählt mehrere Elemente aus (orange umrandet), die sich dann gemeinsam verschieben lassen; Klick auf eine freie Stelle oder ein nicht ausgewähltes Element hebt die Auswahl auf. Am unteren Rand des blauen Bereichs (Mauszeiger ↕) lässt sich der Abschnitt mit der Maus vergrößern oder verkleinern.
- Abschnitte kennt nur ZusiMeterLib (`AbschnittControl`, `AbschnittTemplate`, `LayoutTemplateFactory`). ZusiMeterGaugesLib bleibt unverändert. Ältere ZusiMeter-Versionen können Layouts mit Abschnitten nicht laden, weil ihr `zusimeter.xsd` das Element nicht kennt.

## Komponentennamen im Editor (ab 8.1.4)

- Der Layout-Editor schreibt auf jedes Element oben links klein den Namen, unter dem es in der Werkzeugleiste steht (`displayName` aus `GaugePool.xml`, sonst `Name`/`caption`/`type`), und zeigt ihn auch als Tooltip.
- Bei geladenen Layouts wird der Eintrag in `GaugePool.xml` über das Layout-Element gesucht (`type`, `FtdID`, `id` müssen passen, `Name`, `style`, `Unit`, `caption` geben Zusatzpunkte); ohne Treffer gelten die Angaben im Layout-Element (`KomponentenNamen`).
- Schalter „Komponentennamen anzeigen“ über dem Zoom-Regler (`LayoutGrid.NamenAnzeigen`), gemerkt in `ZusiMeterEinstellungen.EditorKomponentenNamen` (Grafik-Layouts, ab Werk an) bzw. ab 8.1.5 `EditorKomponentenNamenText` (Text-Layouts, ab Werk aus, weil das Etikett dort die Anzeige verdeckt).

## Paket bauen

```
dotnet pack -c Release -o D:\Development\NuGet-Packages
```

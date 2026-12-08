# ZusiMeterLib

ZusiMeter als WPF-Control für Zusi 3. Wird von der eigenständigen ZusiMeter-App und von ZusiStart verwendet, damit der Code nur noch an einer Stelle gepflegt wird.

## Inhalt

- `ZusiMeterControl`: Anzeige-Modus. Lädt beim Anzeigen das Standardlayout und zeigt die Daten von Zusi an.
- `ZusiMeterAppControl`: App-Modus mit Menü, Layoutauswahl, Layouteditor, Optionen und Info.
- Start- und Editorseite, Dialoge (Optionen, Info, Hilfe), Themes und Bilder (als WPF-Ressourcen).
- Datendateien: `GaugePool.xml`, `zusimeter.xsd`, Beispiel-Layouts und Dokumentation. Sie werden im Ausgabeordner der Anwendung unter `ZusiMeter\` abgelegt. `zusimeter.xsd` liegt zusätzlich im Programmordner, weil ZusiMeterGaugesLib die Datei dort sucht.

Abhängigkeiten: ZusiMeterGaugesLib 8.0.3, ZusiFahrpultLib 8.0.5, Sovoma, Zusisuplib, DotNetProjects.Extended.Wpf.Toolkit, WebView2.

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
| `ControlAktiv(control)` | Wird aufgerufen, sobald das Control im Anzeige-Modus Daten verarbeitet. |

Ohne eigene Implementierung gilt `StandardZusiMeterHost`. Davon kann man ableiten und nur das Nötige überschreiben.

Die Baugruppe Tracking aus ZusiMeterGaugesLib wird getrennt davon über `ZusiMeterGaugesLib.Interfaces.TrackingHost.Current` angebunden.

## Paket bauen

```
dotnet pack -c Release -o D:\Development\NuGet-Packages
```

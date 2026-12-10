// ZusiMeterRoutegraphHost.cs - neu (V8.1.0): Anbindung des Streckenplans (Bibliothek Routegraph2Lib aus ZusiStart) an ZusiMeter.
// V8.1.3: Die Routegraph-Einstellungen stehen in den JSON-Einstellungen von ZusiMeter (Bereich "Streckenplan")
// statt in <Zusi-Temp>\ZusiMeter\routegraph.json; die alte Datei wird beim ersten Mal uebernommen.
using System.IO;
using System.Text.Json;
using System.Windows;
using ZusiCLIProject.Routegraph2;
using ZusiMeter.Data;

namespace ZusiMeter.Miscellaneous
{
  public class ZusiMeterRoutegraphHost : StandardRoutegraphHost
  {
    private const string Bereich = "Streckenplan";

    private readonly IRoutegraphEinstellungen _einstellungen = EinstellungenLaden();

    /// <summary>Speichert in den ZusiMeter-Einstellungen statt in einer eigenen Datei.</summary>
    private class ZusiMeterRoutegraphEinstellungen : StandardRoutegraphEinstellungen
    {
      public override void Save()
      {
        ZusiMeterEinstellungen.Aktuell.BereichSchreiben<StandardRoutegraphEinstellungen>(Bereich, this);
      }
    }

    private static IRoutegraphEinstellungen EinstellungenLaden()
    {
      ZusiMeterRoutegraphEinstellungen e = ZusiMeterEinstellungen.Aktuell.BereichLesen<ZusiMeterRoutegraphEinstellungen>(Bereich);
      if (e != null)
        return e;

      // erstes Mal: bisherige routegraph.json uebernehmen
      string datei = FileHelper.GetTempFilePath(@"ZusiMeter\routegraph.json");
      if (File.Exists(datei))
      {
        StandardRoutegraphEinstellungen alt = StandardRoutegraphEinstellungen.Laden(datei);
        e = JsonSerializer.Deserialize<ZusiMeterRoutegraphEinstellungen>(JsonSerializer.Serialize(alt));
      }
      if (e == null)
      {
        e = new ZusiMeterRoutegraphEinstellungen();
        // In ZusiMeter oeffnet man das Tracking-Fenster gezielt: Streckenplan fuer den gefahrenen Fahrplan dann gleich erstellen
        // (in ZusiStart ist das abschaltbar und standardmaessig aus).
        e.RG_AutoErzeugen = true;
      }
      e.Save();
      return e;
    }

    public override IRoutegraphEinstellungen Einstellungen => _einstellungen;

    public override Window HauptFenster => (Window)TrackingDaten.Instance.trackingWindow ?? Application.Current?.MainWindow;

    // DockManager: keiner - der Streckenplan liegt direkt im Tracking-Fenster (V8.1.0)
    // BetriebsstellenMenue: aus (Standard) - Zugliste, Gleisbelegung usw. gibt es nur in ZusiStart

    public override string Uebersetze(string text) => LocalizationManager.Translate(text);
  }
}

// ZusiMeterRoutegraphHost.cs - neu (V8.1.0): Anbindung des Streckenplans (Bibliothek Routegraph2Lib aus ZusiStart) an ZusiMeter.
// Die Routegraph-Einstellungen speichert ZusiMeter in <Zusi-Temp>\ZusiMeter\routegraph.json.
using System.Windows;
using ZusiCLIProject.Routegraph2;
using ZusiMeter.Data;

namespace ZusiMeter.Miscellaneous
{
  public class ZusiMeterRoutegraphHost : StandardRoutegraphHost
  {
    private readonly IRoutegraphEinstellungen _einstellungen = EinstellungenLaden();

    private static IRoutegraphEinstellungen EinstellungenLaden()
    {
      string datei = FileHelper.GetTempFilePath("ZusiMeter\\routegraph.json");
      bool neu = !System.IO.File.Exists(datei);
      var e = StandardRoutegraphEinstellungen.Laden(datei);
      // In ZusiMeter oeffnet man das Tracking-Fenster gezielt: Streckenplan fuer den gefahrenen Fahrplan dann gleich erstellen
      // (in ZusiStart ist das abschaltbar und standardmaessig aus).
      if (neu)
        e.RG_AutoErzeugen = true;
      return e;
    }

    public override IRoutegraphEinstellungen Einstellungen => _einstellungen;

    public override Window HauptFenster => (Window)TrackingDaten.Instance.trackingWindow ?? Application.Current?.MainWindow;

    // DockManager: keiner - der Streckenplan liegt direkt im Tracking-Fenster (V8.1.0)
    // BetriebsstellenMenue: aus (Standard) - Zugliste, Gleisbelegung usw. gibt es nur in ZusiStart

    public override string Uebersetze(string text) => LocalizationManager.Translate(text);
  }
}

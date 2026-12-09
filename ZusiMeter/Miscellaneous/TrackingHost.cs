// TrackingHost.cs - neu (V6.5.4): Anbindung der Baugruppe Tracking aus ZusiMeterGaugesLib 8.0.3 an Karte, Streckenplan und Tracking-Fenster von ZusiMeter.
// Die Logik stand vorher direkt in der eingebetteten Kopie von ComponentTracking.
// V8.1.0: Streckenplan aus Routegraph2Lib (Zugmarker in RoutegraphDaten), OSM-Karte entfaellt.
// V8.1.0: Tracking auch, wenn das Fenster erst waehrend der Fahrt geoeffnet wird (UTM-Bezugspunkt nicht mehr verworfen).
using System.IO;
using ZusiCLIProject.Routegraph2;
using ZusiMeter.Data;
using ZusiMeterGaugesLib.Interfaces;

namespace ZusiMeter.Miscellaneous
{
  public class ZusiMeterTrackingHost : ITrackingHost
  {
    //public bool IsTrackingAvailable => TrackingDaten.Instance.routeGraph2Control != null; // V8.1.0
    // V8.1.0: immer true - die Baugruppe verwirft sonst alle Daten, solange das Tracking-Fenster zu ist. Zusi schickt den
    // UTM-Bezugspunkt (UTM_RefX/RefY/Zone) aber nur einmal beim Start der Fahrt; ging er verloren, lag der Zug nach dem
    // spaeteren Oeffnen des Fensters weit ausserhalb des Plans (Fadenkreuz verschwand). UpdatePosition prueft selbst auf null.
    public bool IsTrackingAvailable => true;

    public void UpdatePosition(double utmX, double utmY, int utmZone, double drehwinkelZ)
    {
      //int southhemi = 0;                                                                         // V8.1.0: OSM-Karte entfaellt
      //UTM.UtmToLatLon(utmX * 1000, utmY * 1000, utmZone, southhemi, out double lat, out double lon); // V8.1.0
      //TrackingDaten.Instance.osmGmapControl?.UpdateMarkerPosition(lat, lon);                     // V8.1.0
      //TrackingDaten.Instance.routeGraph2Control?.UpdateRGMarkerPosition(utmX, utmY, drehwinkelZ); // V8.1.0
      RoutegraphDaten.Instance.rg_trackingItem?.UpdateMarkerPosition(utmX, utmY, drehwinkelZ); // V8.1.0 wie in ZusiStart
    }

    public void ZugdateiChanged(string zugDatei)
    {
      if (zugDatei.StartsWith(@"Temp\ZusiStart\TempTimetable\ZusiStartTempTimeTable"))
        return;

      if (zugDatei.StartsWith("Temp"))
        zugDatei = zugDatei.Replace("Temp\\", "Timetables\\");

      string filePath = Zusi.DataPath[DataPathType.DataDir] + zugDatei;
      if (!File.Exists(filePath))
        filePath = Zusi.DataPath[DataPathType.Official] + zugDatei;

      // Verzeichnis der Zugdatei = Name des Fahrplans; der Fahrplan (.fpn) liegt im uebergeordneten Verzeichnis
      DirectoryInfo dirInfo = new DirectoryInfo(Path.GetDirectoryName(filePath));
      string fpnFile = dirInfo.Parent.FullName + "\\" + dirInfo.Name + ".fpn";

      RoutegraphDaten.Instance.routeGraphOpenFile = fpnFile; // V8.1.0
      TrackingDaten.Instance.UpdateRouteGraph2(fpnFile);
    }

    public void OpenTrackingWindow()
    {
      TrackingDaten.Instance.OpenTrackingWindow();
    }
  }
}

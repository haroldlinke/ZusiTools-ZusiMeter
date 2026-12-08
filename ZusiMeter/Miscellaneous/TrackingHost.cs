// TrackingHost.cs - neu (V6.5.4): Anbindung der Baugruppe Tracking aus ZusiMeterGaugesLib 8.0.3 an Karte, Streckenplan und Tracking-Fenster von ZusiMeter.
// Die Logik stand vorher direkt in der eingebetteten Kopie von ComponentTracking.
using System.IO;
using ZusiMeter.Data;
using ZusiMeterGaugesLib.Interfaces;

namespace ZusiMeter.Miscellaneous
{
  public class ZusiMeterTrackingHost : ITrackingHost
  {
    public bool IsTrackingAvailable => DataManager.Instance.routeGraph2Control != null;

    public void UpdatePosition(double utmX, double utmY, int utmZone, double drehwinkelZ)
    {
      int southhemi = 0;
      UTM.UtmToLatLon(utmX * 1000, utmY * 1000, utmZone, southhemi, out double lat, out double lon);
      DataManager.Instance.osmGmapControl?.UpdateMarkerPosition(lat, lon);
      DataManager.Instance.routeGraph2Control?.UpdateRGMarkerPosition(utmX, utmY, drehwinkelZ);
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

      DataManager.Instance.routeGraphOpenFile = fpnFile;
      DataManager.Instance.main_window?.UpdateRouteGraph2(fpnFile);
    }

    public void OpenTrackingWindow()
    {
      DataManager.Instance.main_window?.OnOpenTrackingWindow(null, null);
    }
  }
}

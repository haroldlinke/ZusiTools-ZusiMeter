// TrackingDaten.cs - neu (V8.1.0): Zustand von Tracking-Fenster und Streckenplan (RouteGraph2).
// Diese Teile gibt es nur in der eigenstaendigen ZusiMeter-App; sie standen vorher im DataManager und im MainWindow,
// die jetzt aus der gemeinsamen Bibliothek ZusiMeterLib kommen.
// V8.1.0: Streckenplan kommt aus der Bibliothek Routegraph2Lib (gemeinsam mit ZusiStart); dessen Zustand (Zugmarker,
// UTM-/Canvas-Grenzen, zu oeffnender Fahrplan) liegt dort in RoutegraphDaten. Die OSM-Karte entfaellt.
using System;
using System.Windows;
using ZusiCLIProject.Routegraph2;
using ZusiMeter.Miscellaneous;
using ZusiMeter.pages;

#nullable disable
namespace ZusiMeter.Data
{
  //public record UtmBounds(double MinE, double MinN, double MaxE, double MaxN);     // V8.1.0: jetzt in Routegraph2Lib
  //public record CanvasBounds(double MinX, double MinY, double MaxX, double MaxY);  // V8.1.0: jetzt in Routegraph2Lib

  public class TrackingDaten
  {
    private static readonly log4net.ILog _log = log4net.LogManager.GetLogger(typeof(TrackingDaten));
    private static TrackingDaten __instance;

    public static TrackingDaten Instance => __instance ??= new TrackingDaten();

    public TrackingWindow trackingWindow;

    // routegraph related
    //public RouteGraph2Control routeGraph2Control;       // V8.1.0
    //public OSMGmap.OSMGmapControl osmGmapControl;       // V8.1.0: OSM-Karte entfaellt
    //public TrackingItem rg_trackingItem = null;         // V8.1.0: RoutegraphDaten.Instance.rg_trackingItem
    //public int utm_dx = 0;                              // V8.1.0: RoutegraphDaten
    //public int utm_dy = 0;                              // V8.1.0: RoutegraphDaten
    //public UtmBounds utmBounds = new UtmBounds(0, 0, 0, 0);          // V8.1.0: RoutegraphDaten
    //public CanvasBounds canvasBounds = new CanvasBounds(0, 0, 0, 0); // V8.1.0: RoutegraphDaten
    //public string routeGraphOpenFile = "";              // V8.1.0: RoutegraphDaten

    /// <summary>Streckenplan im Tracking-Fenster (null, solange es noch nicht geoeffnet wurde).</summary>
    public RouteGraph2Control routeGraph2Control => RouteGraph2Control.Aktiv; // V8.1.0

    // bisher MainWindow.OnOpenTrackingWindow
    public void OpenTrackingWindow()
    {
      try
      {
        // V8.1.2: schon offen (z.B. ueber das Symbol "T" in der Statusleiste) - nur nach vorne holen statt ein zweites Fenster
        if (this.trackingWindow != null && this.trackingWindow.IsLoaded)
        {
          if (this.trackingWindow.WindowState == WindowState.Minimized)
            this.trackingWindow.WindowState = WindowState.Normal;
          this.trackingWindow.Activate();
          return;
        }
        this.trackingWindow = new TrackingWindow();
        this.trackingWindow.Show();
      }
      catch (Exception ex)
      {
        _log.Fatal("Show Tracking Window" + ex.ToString());
        MessageBox.Show(ex.ToString(), "Fehler beim Öffnen des Tracking Fensters", MessageBoxButton.OK);
      }
    }

    // bisher MainWindow.UpdateRouteGraph2
    public async void UpdateRouteGraph2(string filename)
    {
      try
      {
        var rg = this.routeGraph2Control;
        if (rg != null)
        {
          await rg.Dispatcher.InvokeAsync(() =>
          {
            rg.ModulOeffnen([filename]);
            RoutegraphDaten.Instance.routeGraphOpenFile = ""; // V8.1.0
          });
        }
      }
      catch (Exception ex)
      {
        LogHelper.LogException(ex, "Something went wrong updating routegraph");
      }
    }

    // beim Beenden der App
    public void TrackingFensterSchliessen()
    {
      try
      {
        this.trackingWindow?.Close();
      }
      catch (Exception ex)
      {
        _log.Error("Tracking-Fenster schliessen: " + ex.Message);
      }
    }
  }
}

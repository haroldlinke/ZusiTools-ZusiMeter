// TrackingDaten.cs - neu (V8.1.0): Zustand von Tracking-Fenster, Streckenplan (RouteGraph2) und OSM-Karte.
// Diese Teile gibt es nur in der eigenstaendigen ZusiMeter-App; sie standen vorher im DataManager und im MainWindow,
// die jetzt aus der gemeinsamen Bibliothek ZusiMeterLib kommen.
using System;
using System.Windows;
using ZusiCLIProject.Routegraph2;
using ZusiMeter.Miscellaneous;
using ZusiMeter.pages;

#nullable disable
namespace ZusiMeter.Data
{
  public record UtmBounds(double MinE, double MinN, double MaxE, double MaxN);
  public record CanvasBounds(double MinX, double MinY, double MaxX, double MaxY);

  public class TrackingDaten
  {
    private static readonly log4net.ILog _log = log4net.LogManager.GetLogger(typeof(TrackingDaten));
    private static TrackingDaten __instance;

    public static TrackingDaten Instance => __instance ??= new TrackingDaten();

    public TrackingWindow trackingWindow;

    // routegraph related
    public RouteGraph2Control routeGraph2Control;
    public OSMGmap.OSMGmapControl osmGmapControl;

    public TrackingItem rg_trackingItem = null;

    public int utm_dx = 0;
    public int utm_dy = 0;
    public UtmBounds utmBounds = new UtmBounds(0, 0, 0, 0);
    public CanvasBounds canvasBounds = new CanvasBounds(0, 0, 0, 0);
    public string routeGraphOpenFile = "";

    // bisher MainWindow.OnOpenTrackingWindow
    public void OpenTrackingWindow()
    {
      try
      {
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
        if (this.routeGraph2Control != null)
        {
          await this.routeGraph2Control.Dispatcher.InvokeAsync(() =>
          {
            this.routeGraph2Control.ModulOeffnen([filename]);
            this.routeGraphOpenFile = "";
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

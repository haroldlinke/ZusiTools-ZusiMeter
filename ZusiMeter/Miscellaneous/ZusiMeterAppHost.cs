// ZusiMeterAppHost.cs - neu (V8.1.2): Anbindung von ZusiMeterLib an die eigenstaendige ZusiMeter-App.
// Bisher galten die Vorgaben von StandardZusiMeterHost; neu ist nur das Tracking-Fenster (Symbol "T" in der Statusleiste).
using ZusiMeter.Data;

#nullable disable
namespace ZusiMeter.Miscellaneous
{
  public class ZusiMeterAppHost : StandardZusiMeterHost
  {
    public override bool TrackingMoeglich => true;

    public override void TrackingFensterOeffnen() => TrackingDaten.Instance.OpenTrackingWindow();
  }
}

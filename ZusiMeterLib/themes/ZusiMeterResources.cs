// ZusiMeterResources.cs - ZusiMeterLib 8.0.0 (2026-12-08) - neu: Ressourcen, die auf Ebene der Anwendung vorhanden sein muessen
using System;
using System.Linq;
using System.Windows;

namespace ZusiMeter
{
  public static class ZusiMeterResources
  {
    private const string GaugesInclude = "pack://application:,,,/ZusiMeterGaugesLib;component/Themes/Generic.Include.xaml";

    /// <summary>
    /// ZusiMeterGaugesLib sucht ihre Farben (GaugeColors) mit Application.Current.FindResource.
    /// Fehlt Generic.Include.xaml in den Ressourcen der Anwendung, wird es hier ergaenzt.
    /// Anwendungen, die es bereits in App.xaml einbinden (ZusiMeter, ZusiStart), sind nicht betroffen.
    /// </summary>
    public static void AnwendungsRessourcenSicherstellen()
    {
      Application app = Application.Current;
      if (app == null)
        return;
      bool vorhanden = app.Resources.MergedDictionaries.Any(d => d.Source != null
        && d.Source.OriginalString.IndexOf("ZusiMeterGaugesLib;component/Themes/Generic.Include.xaml", StringComparison.OrdinalIgnoreCase) >= 0);
      if (!vorhanden)
        app.Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri(GaugesInclude, UriKind.Absolute) });
    }
  }
}

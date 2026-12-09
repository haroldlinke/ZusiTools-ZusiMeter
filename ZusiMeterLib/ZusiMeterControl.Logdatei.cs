// ZusiMeterControl.Logdatei.cs - ZusiMeterLib 8.0.9 (2026-12-09) - neu: Menue Info > "Logdatei öffnen", "Log-Ordner öffnen"
// nach dem Vorbild von ZusiStart (MainWindow.Logdatei.cs). Geoeffnet wird die Logdatei der Anwendung, in der das Control laeuft
// (ZusiMeter: %LOCALAPPDATA%\zusimeter\zusimeter.log; im ZusiMeterApp-Reiter von ZusiStart die Logdatei von ZusiStart).
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows;

#nullable disable
namespace ZusiMeter
{
  public partial class ZusiMeterControl
  {
    /// <summary>Pfad der Logdatei, in die log4net gerade schreibt (null, wenn keine Datei konfiguriert ist).</summary>
    private static string AktuelleLogdatei()
    {
      try
      {
        var repo = log4net.LogManager.GetRepository(System.Reflection.Assembly.GetEntryAssembly() ?? typeof(ZusiMeterControl).Assembly);
        return repo.GetAppenders()
                   .OfType<log4net.Appender.FileAppender>()
                   .Select(a => a.File)
                   .FirstOrDefault(f => !string.IsNullOrEmpty(f));
      }
      catch (Exception ex)
      {
        ZusiMeterControl._log.Error("Logdatei ermitteln fehlgeschlagen", ex);
        return null;
      }
    }

    private void LogdateiOeffnen_Click(object sender, RoutedEventArgs e)
    {
      Window besitzer = Window.GetWindow(this);
      string datei = AktuelleLogdatei();
      if (datei == null || !File.Exists(datei))
      {
        MessageBox.Show(besitzer, "Die Logdatei wurde nicht gefunden." + (datei != null ? "\r\n" + datei : ""), "Logdatei öffnen",
                        MessageBoxButton.OK, MessageBoxImage.Information);
        return;
      }
      try
      {
        ZusiMeterControl._log.Info("Logdatei öffnen: " + datei);
        Process.Start(new ProcessStartInfo(datei) { UseShellExecute = true });
      }
      catch (Exception)
      {
        // keine Verknuepfung fuer .log vorhanden: mit Notepad oeffnen
        try { Process.Start(new ProcessStartInfo("notepad.exe", "\"" + datei + "\"") { UseShellExecute = true }); }
        catch (Exception ex2)
        {
          ZusiMeterControl._log.Error("Logdatei öffnen fehlgeschlagen", ex2);
          MessageBox.Show(besitzer, "Die Logdatei konnte nicht geöffnet werden:\r\n" + ex2.Message, "Logdatei öffnen",
                          MessageBoxButton.OK, MessageBoxImage.Warning);
        }
      }
    }

    private void LogOrdnerOeffnen_Click(object sender, RoutedEventArgs e)
    {
      string datei = AktuelleLogdatei();
      string ordner = datei != null ? Path.GetDirectoryName(datei) : null;
      if (string.IsNullOrEmpty(ordner) || !Directory.Exists(ordner))
      {
        MessageBox.Show(Window.GetWindow(this), "Der Log-Ordner wurde nicht gefunden.", "Log-Ordner öffnen",
                        MessageBoxButton.OK, MessageBoxImage.Information);
        return;
      }
      try
      {
        // Explorer oeffnen und die aktuelle Logdatei markieren
        string args = File.Exists(datei) ? "/select,\"" + datei + "\"" : "\"" + ordner + "\"";
        Process.Start(new ProcessStartInfo("explorer.exe", args) { UseShellExecute = true });
      }
      catch (Exception ex)
      {
        ZusiMeterControl._log.Error("Log-Ordner öffnen fehlgeschlagen", ex);
      }
    }
  }
}

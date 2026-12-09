using log4net;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

#nullable disable
namespace ZusiMeter.Miscellaneous
{
  /// <summary>
  /// ZusiMeterLib 8.0.5: merkt sich pro Layoutdatei und Abschnitt, ob er eingeklappt ist.
  /// Datei: %LOCALAPPDATA%\zusimeter\abschnitte.txt, je Zeile "Schluessel&lt;TAB&gt;0|1".
  /// ZusiMeter und ZusiStart teilen sich die Datei.
  /// </summary>
  internal static class AbschnittZustaende
  {
    private static readonly ILog _log = LogManager.GetLogger(typeof(AbschnittZustaende));
    private static readonly object _sperre = new object();
    private static Dictionary<string, bool> _zustaende;

    private static string DateiName => Path.Combine(
      Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "zusimeter", "abschnitte.txt");

    public static string Schluessel(string layoutDatei, int zeile, string titel)
    {
      string datei = string.IsNullOrEmpty(layoutDatei) ? string.Empty : Path.GetFullPath(layoutDatei).ToLowerInvariant();
      string text = (titel ?? string.Empty).Replace('\t', ' ').Replace('\r', ' ').Replace('\n', ' ');
      return $"{datei}|{zeile}|{text}";
    }

    public static bool? Lesen(string schluessel)
    {
      lock (_sperre)
      {
        Laden();
        return _zustaende.TryGetValue(schluessel, out bool eingeklappt) ? eingeklappt : (bool?)null;
      }
    }

    public static void Schreiben(string schluessel, bool eingeklappt)
    {
      lock (_sperre)
      {
        Laden();
        if (_zustaende.TryGetValue(schluessel, out bool bisher) && bisher == eingeklappt)
          return;
        _zustaende[schluessel] = eingeklappt;
        try
        {
          Directory.CreateDirectory(Path.GetDirectoryName(DateiName));
          File.WriteAllLines(DateiName, _zustaende.Select(z => z.Key + "\t" + (z.Value ? "1" : "0")));
        }
        catch (Exception ex)
        {
          _log.Error("ZusiMeter: Zustand der Abschnitte nicht gespeichert: " + ex.Message);
        }
      }
    }

    private static void Laden()
    {
      if (_zustaende != null)
        return;
      _zustaende = new Dictionary<string, bool>();
      try
      {
        if (!File.Exists(DateiName))
          return;
        foreach (string zeile in File.ReadAllLines(DateiName))
        {
          int tab = zeile.LastIndexOf('\t');
          if (tab > 0)
            _zustaende[zeile.Substring(0, tab)] = zeile.Substring(tab + 1).Trim() == "1";
        }
      }
      catch (Exception ex)
      {
        _log.Error("ZusiMeter: Zustand der Abschnitte nicht gelesen: " + ex.Message);
      }
    }
  }
}

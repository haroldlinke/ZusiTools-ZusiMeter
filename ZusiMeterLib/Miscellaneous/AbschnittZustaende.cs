// AbschnittZustaende.cs - ZusiMeterLib 8.1.0 (2026-12-09): Zustaende in den JSON-Einstellungen (Abschnitt "Abschnitte")
// statt in %LOCALAPPDATA%\zusimeter\abschnitte.txt (wird beim ersten Start einmal uebernommen).
using System.IO;

#nullable disable
namespace ZusiMeter.Miscellaneous
{
  /// <summary>
  /// ZusiMeterLib 8.0.5: merkt sich pro Layoutdatei und Abschnitt, ob er eingeklappt ist.
  /// </summary>
  internal static class AbschnittZustaende
  {
    private static readonly object _sperre = new object();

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
        return ZusiMeterEinstellungen.Aktuell.Abschnitte.TryGetValue(schluessel, out bool eingeklappt) ? eingeklappt : (bool?)null;
      }
    }

    public static void Schreiben(string schluessel, bool eingeklappt)
    {
      ZusiMeterEinstellungen e = ZusiMeterEinstellungen.Aktuell;
      lock (_sperre)
      {
        if (e.Abschnitte.TryGetValue(schluessel, out bool bisher) && bisher == eingeklappt)
          return;
        e.Abschnitte[schluessel] = eingeklappt;
      }
      e.Save();
    }
  }
}

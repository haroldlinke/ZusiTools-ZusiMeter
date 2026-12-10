// Settings.cs - ZusiMeterLib 8.1.0 (2026-12-09) - Die Einstellungen liegen nicht mehr in den .NET-Benutzereinstellungen (user.config,
// je Programmversion und Programmpfad), sondern in einer JSON-Datei (siehe Miscellaneous/ZusiMeterEinstellungen.cs).
// Settings.Default bleibt als kurzer Name fuer den bisherigen Code erhalten.

#nullable disable
namespace ZusiMeter.Properties
{
  internal static class Settings
  {
    public static ZusiMeterEinstellungen Default => ZusiMeterEinstellungen.Aktuell;
  }
}

// ZusiMeterHost.cs - ZusiMeterLib 8.1.8 (2026-12-10) - IZusiMeterHost.LayoutAktivierenText/LayoutAktivieren: Anwendung kann "Aktuelles Layout aktivieren" anbieten (ZusiStart)
// ZusiMeterHost.cs - ZusiMeterLib 8.1.7 (2026-12-10) - IZusiMeterHost.FensterAnpassbarFuer(fenster): Groessenanpassung je Fenster (ZusiStart: eigenes ZusiMeter-Fenster ja, Reiter nein)
// ZusiMeterHost.cs - ZusiMeterLib 8.1.0 (2026-12-09) - IZusiMeterHost.EinstellungsDatei (JSON-Einstellungen)
// ZusiMeterHost.cs - ZusiMeterLib 8.0.0 (2026-12-08) - neu: Schnittstelle zwischen ZusiMeterControl und der Anwendung (ZusiMeter, ZusiStart).
// Ersetzt die direkten Zugriffe der ZusiStart-Fassung auf ZusiStart.Data.DataManager und ZusiStart.Properties.
using System;
using System.IO;
using System.Windows;

namespace ZusiMeter
{
  /// <summary>
  /// Wird von der Anwendung implementiert, die ZusiMeterControl einbettet, und vor dem Erzeugen
  /// des ersten Controls in <see cref="ZusiMeterHost.Current"/> eingetragen.
  /// </summary>
  public interface IZusiMeterHost
  {
    /// <summary>
    /// false: die Einstellungen der Anwendung sind noch nicht geladen. Das Control baut sich dann
    /// erst beim ersten Anzeigen auf.
    /// </summary>
    bool EinstellungenGeladen { get; }

    /// <summary>Anzeige-Modus (nicht App-Modus): ZusiMeter ist eingeschaltet.</summary>
    bool ZusiMeterEingeschaltet { get; }

    /// <summary>Layoutdatei, die im Anzeige-Modus geladen wird; leer = Standardlayout aus dem Datenordner.</summary>
    string StandardLayoutDatei { get; }

    /// <summary>
    /// Ordner mit GaugePool.xml, zusimeter.xsd, ZusiMeterLayouts und help
    /// (das NuGet-Paket legt diese Dateien im Ausgabeordner unter "ZusiMeter" ab).
    /// </summary>
    string ZusiMeterOrdner { get; }

    /// <summary>Zusatzzeile fuer "Ueber ZusiMeter", z.B. "In ZusiStart 8.8.6 integriert."; null = keine.</summary>
    string InfoText { get; }

    /// <summary>true: "Layout zu ZUSI-Autostart hinzufuegen" ist moeglich (nur in der eigenstaendigen ZusiMeter-App sinnvoll).</summary>
    bool AutostartMoeglich { get; }

    /// <summary>
    /// ZusiMeterLib 8.0.4: true, wenn das Fenster, in dem das Control steht, ihm allein gehoert und an das Layout
    /// angepasst werden darf (Option "Beim Anzeigen Fenstergroesse automatisch an Layout anpassen").
    /// false z.B. als Reiter in ZusiStart.
    /// </summary>
    bool FensterAnpassbar { get; }

    /// <summary>
    /// ZusiMeterLib 8.1.7: true, wenn genau dieses Fenster an das Layout angepasst werden darf.
    /// Vorgabe: <see cref="FensterAnpassbar"/>. ZusiStart erlaubt es nur fuer sein eigenes ZusiMeter-Fenster,
    /// nicht fuer den Reiter im Hauptfenster. <see cref="FensterAnpassbar"/> entscheidet weiter, ob die Option angeboten wird.
    /// </summary>
    bool FensterAnpassbarFuer(Window fenster) => FensterAnpassbar;

    /// <summary>
    /// ZusiMeterLib 8.1.8: Text fuer "Aktuelles Layout aktivieren" (Schaltflaeche der Layoutauswahl, Menue Datei, Kontextmenue).
    /// null = nicht anbieten; dann gibt es wie bisher "Aktuelles Layout anzeigen".
    /// </summary>
    string LayoutAktivierenText => null;

    /// <summary>ZusiMeterLib 8.1.8: das in der Layoutauswahl gewaehlte Layout aktivieren (z.B. als Standardlayout der Anwendung merken).</summary>
    void LayoutAktivieren(string layoutDatei) { }

    /// <summary>Das Control hat im Anzeige-Modus sein Layout geladen und verarbeitet ab jetzt Daten.</summary>
    void ControlAktiv(ZusiMeterControl control);

    /// <summary>ZusiMeterLib 8.0.9: true, wenn die Anwendung ein Tracking-Fenster hat (Symbol "T" in der Statusleiste).</summary>
    bool TrackingMoeglich => false;

    /// <summary>ZusiMeterLib 8.0.9: Tracking-Fenster der Anwendung oeffnen bzw. nach vorne holen.</summary>
    void TrackingFensterOeffnen() { }

    /// <summary>
    /// ZusiMeterLib 8.1.0: JSON-Datei mit den Einstellungen von ZusiMeter (Verbindung, Ordner, Optionen, Fenster, ...).
    /// null = %LOCALAPPDATA%\&lt;Anwendung&gt;\ZusiMeter.json (unabhaengig von Programmversion und Programmordner).
    /// </summary>
    string EinstellungsDatei => null;
  }

  /// <summary>Anmeldung der Anwendung. Ohne Anmeldung gelten die Vorgaben von <see cref="StandardZusiMeterHost"/>.</summary>
  public static class ZusiMeterHost
  {
    private static IZusiMeterHost _current = new StandardZusiMeterHost();

    public static IZusiMeterHost Current
    {
      get => _current;
      set => _current = value ?? new StandardZusiMeterHost();
    }

    /// <summary>Datei im ZusiMeter-Ordner der Anwendung.</summary>
    public static string Datei(params string[] teile)
    {
      string[] alle = new string[teile.Length + 1];
      alle[0] = Current.ZusiMeterOrdner;
      Array.Copy(teile, 0, alle, 1, teile.Length);
      return Path.Combine(alle);
    }
  }

  /// <summary>Vorgaben fuer eine Anwendung ohne eigene Einstellungen (z.B. die eigenstaendige ZusiMeter-App).</summary>
  public class StandardZusiMeterHost : IZusiMeterHost
  {
    public virtual bool EinstellungenGeladen => true;
    public virtual bool ZusiMeterEingeschaltet => true;
    public virtual string StandardLayoutDatei => "";
    public virtual string ZusiMeterOrdner => Path.Combine(AppContext.BaseDirectory, "ZusiMeter");
    public virtual string InfoText => null;
    public virtual bool AutostartMoeglich => true;
    public virtual bool FensterAnpassbar => true; // ZusiMeterLib 8.0.4
    public virtual bool FensterAnpassbarFuer(Window fenster) => this.FensterAnpassbar; // ZusiMeterLib 8.1.7
    public virtual void ControlAktiv(ZusiMeterControl control) { }
    public virtual bool TrackingMoeglich => false; // ZusiMeterLib 8.0.9
    public virtual void TrackingFensterOeffnen() { } // ZusiMeterLib 8.0.9
    public virtual string EinstellungsDatei => null; // ZusiMeterLib 8.1.0
    public virtual string LayoutAktivierenText => null; // ZusiMeterLib 8.1.8
    public virtual void LayoutAktivieren(string layoutDatei) { } // ZusiMeterLib 8.1.8
  }
}

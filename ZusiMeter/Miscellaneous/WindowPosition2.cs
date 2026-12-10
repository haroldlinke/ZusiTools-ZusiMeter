// WindowPosition2.cs - V8.1.3 (2026-12-09): Position und Groesse der Fenster (MainWindow, TrackingWindow) stehen jetzt in den
// JSON-Einstellungen von ZusiMeter (%LOCALAPPDATA%\ZusiMeter\ZusiMeter.json, Abschnitt "Fenster") statt in <Zusi-Temp>\ZusiMeter\window.ini.
// Die window.ini wird beim ersten Start einmal uebernommen (EinstellungenUebernehmen).
// Urspruenglich: Decompiled with JetBrains decompiler, Type: ZusiMeter.Miscellaneous.WindowPosition, Assembly: ZusiMeter 3.13.0.2

using log4net;
using System;
using System.IO;

#nullable disable
namespace ZusiMeter.Miscellaneous
{
  internal class WindowPosition2
  {
    private static readonly ILog _log = LogManager.GetLogger(typeof (WindowPosition2));
    private readonly string _section;

    public WindowPosition2(string section)
    {
      _section = section;
    }

    /// <summary>
    /// V8.1.3: Beim ersten Start mit JSON-Einstellungen die bisherige window.ini aus dem Zusi-Temp-Ordner uebernehmen
    /// (die window.ini unter %LOCALAPPDATA%\ZusiMeter uebernimmt ZusiMeterLib selbst).
    /// </summary>
    public static void EinstellungenUebernehmen()
    {
      try
      {
        ZusiMeterEinstellungen e = ZusiMeterEinstellungen.Aktuell;
        if (!ZusiMeterEinstellungen.NeuAngelegt)
          return;
        string ini = FileHelper.GetTempFilePath(@"ZusiMeter\window.ini");
        // In der Temp-window.ini stehen MainWindow und TrackingWindow; ein dort ebenfalls vorhandener Abschnitt "ZusiMeter"
        // ist neuer als der aus %LOCALAPPDATA% nur, wenn es den dort nicht gab - FensterAusIniUebernehmen ueberschreibt nichts.
        if (e.FensterAusIniUebernehmen(ini))
        {
          e.Uebernommen = (e.Uebernommen ?? DateTime.Now.ToString("yyyy-MM-dd HH:mm") + ":") + ", " + ini;
          e.Save();
          _log.Info("Fensterpositionen uebernommen aus " + ini);
        }
      }
      catch (Exception ex)
      {
        _log.Error("Fensterpositionen nicht uebernommen: " + ex.Message);
      }
    }

    private FensterPosition Position => ZusiMeterEinstellungen.Aktuell.FensterLesen(_section);

    public void Initialize()
    {
    }

    public bool IsValid => Position.IsValid;

    public double Left
    {
      get => Position.Left ?? int.MinValue;
      set { if (double.IsFinite(value) && Position.Left != value) { Position.Left = value; ZusiMeterEinstellungen.Aktuell.SpaeterSpeichern(); } }
    }

    public double Top
    {
      get => Position.Top ?? int.MinValue;
      set { if (double.IsFinite(value) && Position.Top != value) { Position.Top = value; ZusiMeterEinstellungen.Aktuell.SpaeterSpeichern(); } }
    }

    public double Width
    {
      get => Position.Width ?? int.MinValue;
      set { if (double.IsFinite(value) && Position.Width != value) { Position.Width = value; ZusiMeterEinstellungen.Aktuell.SpaeterSpeichern(); } }
    }

    public double Height
    {
      get => Position.Height ?? int.MinValue;
      set { if (double.IsFinite(value) && Position.Height != value) { Position.Height = value; ZusiMeterEinstellungen.Aktuell.SpaeterSpeichern(); } }
    }

    public bool Topmost
    {
      get => Position.Topmost;
      set { if (Position.Topmost != value) { Position.Topmost = value; ZusiMeterEinstellungen.Aktuell.SpaeterSpeichern(); } }
    }
  }
}

// WindowPosition.cs - ZusiMeterLib 8.1.0 (2026-12-09) - Position des ZusiMeter-Fensters in den JSON-Einstellungen (Fenster "ZusiMeter")
// statt in %LOCALAPPDATA%\ZusiMeter\window.ini. Die window.ini wird beim ersten Start einmal uebernommen (ZusiMeterEinstellungen).
// Urspruenglich: Decompiled with JetBrains decompiler, Type: ZusiMeter.Miscellaneous.WindowPosition, Assembly: ZusiMeter 3.13.0.2

using Sovoma;

#nullable disable
namespace ZusiMeter.Miscellaneous
{
  internal class WindowPosition : Singleton<WindowPosition>, ISingletonBase
  {
    private const string Section = "ZusiMeter";

    private static FensterPosition Position => ZusiMeterEinstellungen.Aktuell.FensterLesen(Section);

    public void Initialize()
    {
    }

    public static bool IsValid => Position.IsValid;

    public static double Left
    {
      get => Position.Left ?? int.MinValue;
      set
      {
        if (!double.IsFinite(value) || Position.Left == value)
          return;
        Position.Left = value;
        ZusiMeterEinstellungen.Aktuell.SpaeterSpeichern();
      }
    }

    public static double Top
    {
      get => Position.Top ?? int.MinValue;
      set
      {
        if (!double.IsFinite(value) || Position.Top == value)
          return;
        Position.Top = value;
        ZusiMeterEinstellungen.Aktuell.SpaeterSpeichern();
      }
    }

    public static bool Topmost
    {
      get => Position.Topmost;
      set
      {
        if (Position.Topmost == value)
          return;
        Position.Topmost = value;
        ZusiMeterEinstellungen.Aktuell.SpaeterSpeichern();
      }
    }
  }
}

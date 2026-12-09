using System;
using System.Globalization;
using System.Windows.Media;
using System.Xml;
using System.Xml.Linq;
using ZusiMeterGaugesLib.GaugeTemplates;
using ZusiMeterGaugesLib.Interfaces;

#nullable disable
namespace ZusiMeter.Controls
{
  /// <summary>
  /// ZusiMeterLib 8.0.5: Vorlage für die Kopfzeile eines klappbaren Abschnitts.
  /// Im Layout: &lt;Abschnitt col="0" row="4" sizeX="4" sizeY="1" Titel="Zugkraft … Vmax" Zeilen="8" Eingeklappt="false"/&gt;
  /// </summary>
  public class AbschnittTemplate : GaugeTemplateBase
  {
    public const string ElementName = "Abschnitt";

    private readonly string _titel;
    private readonly int _zeilen;
    private readonly bool _eingeklappt;
    private readonly Color? _hintergrund;
    private readonly Color? _schrift;

    public AbschnittTemplate(XNamespace ns, XElement x, float version)
      : base(ns, x, version)
    {
      this._titel = (string)x.Attribute("Titel") ?? AbschnittControl.StandardTitel;
      this._zeilen = AttributInt(x, "Zeilen", AbschnittControl.StandardZeilen);
      this._eingeklappt = AttributBool(x, "Eingeklappt", false);
      this._hintergrund = AttributFarbe(x, "Background");
      this._schrift = AttributFarbe(x, "Foreground");
    }

    /// <summary>Vorlage für die Werkzeugleiste des Editors.</summary>
    public static AbschnittTemplate FuerWerkzeugleiste(XNamespace ns, int spalten)
    {
      XElement x = new XElement(ns + ElementName,
        new XAttribute("sizeX", spalten),
        new XAttribute("sizeY", 1),
        new XAttribute("displayName", $"Abschnitt ({spalten} Spalten breit)"));
      return new AbschnittTemplate(ns, x, 1.3f);
    }

    public override object GetGauge()
    {
      AbschnittControl abschnitt = new AbschnittControl
      {
        Titel = this._titel,
        Zeilen = this._zeilen,
        Eingeklappt = this._eingeklappt
      };
      if (this._hintergrund.HasValue)
        abschnitt.Background = new SolidColorBrush(this._hintergrund.Value);
      if (this._schrift.HasValue)
        abschnitt.Foreground = new SolidColorBrush(this._schrift.Value);
      GaugeTemplateBase.SetGaugeTemplate(abschnitt, this);
      return abschnitt;
    }

    protected override IGauge CreateGauge() => throw new NotSupportedException();

    protected override void BeginSave(XmlWriter writer) => writer.WriteStartElement(ElementName);

    protected override void WriteAttributes(XmlWriter writer, IGaugeControl gc)
    {
      base.WriteAttributes(writer, gc);
      if (!(gc is AbschnittControl abschnitt))
        return;
      writer.WriteAttributeString("Titel", abschnitt.Titel ?? string.Empty);
      writer.WriteAttributeString("Zeilen", abschnitt.Zeilen.ToString(CultureInfo.InvariantCulture));
      if (abschnitt.Eingeklappt)
        writer.WriteAttributeString("Eingeklappt", "true");
      if (abschnitt.Background is SolidColorBrush hintergrund && hintergrund.Color != AbschnittControl.StandardHintergrund)
        writer.WriteAttributeString("Background", hintergrund.Color.ToString(CultureInfo.InvariantCulture));
      if (abschnitt.Foreground is SolidColorBrush schrift && schrift.Color != AbschnittControl.StandardSchrift)
        writer.WriteAttributeString("Foreground", schrift.Color.ToString(CultureInfo.InvariantCulture));
    }

    private static int AttributInt(XElement x, string name, int vorgabe)
    {
      return int.TryParse((string)x.Attribute(name), NumberStyles.Integer, CultureInfo.InvariantCulture, out int wert) ? wert : vorgabe;
    }

    private static bool AttributBool(XElement x, string name, bool vorgabe)
    {
      string text = (string)x.Attribute(name);
      if (string.IsNullOrEmpty(text))
        return vorgabe;
      return text == "1" || text.Equals("true", StringComparison.OrdinalIgnoreCase);
    }

    private static Color? AttributFarbe(XElement x, string name)
    {
      string text = (string)x.Attribute(name);
      if (string.IsNullOrEmpty(text))
        return null;
      try
      {
        return (Color)ColorConverter.ConvertFromString(text);
      }
      catch
      {
        return null;
      }
    }
  }

  /// <summary>
  /// ZusiMeterLib 8.0.5: erzeugt die Vorlagen für ein Layout-Element.
  /// Abschnitte kennt nur ZusiMeterLib, alles andere kommt aus ZusiMeterGaugesLib.
  /// </summary>
  public static class LayoutTemplateFactory
  {
    public static IGaugeTemplate CreateTemplate(XNamespace ns, XElement x, float version)
    {
      if (x.Name.LocalName == AbschnittTemplate.ElementName)
        return new AbschnittTemplate(ns, x, version);
      return GaugeTemplateFactory.CreateTemplate(ns, x, version);
    }
  }
}

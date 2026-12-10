// KomponentenNamen.cs - ZusiMeterLib 8.1.4 (2026-12-10)
// Ermittelt fuer jedes Element im Layout-Editor den Namen, unter dem es in der Werkzeugleiste steht
// (displayName aus GaugePool.xml), damit der Editor ihn auf dem Element anzeigen kann.

using log4net;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Xml.Linq;
using ZusiMeter.Data;

#nullable disable
namespace ZusiMeter.Classes
{
  public static class KomponentenNamen
  {
    private static readonly ILog Log = LogManager.GetLogger(typeof (KomponentenNamen));
    private static XDocument _pool;
    private static bool _poolGelesen;

    /// <summary>Name des Elements, wie er in der Werkzeugleiste steht (nur im Editor gesetzt).</summary>
    public static readonly DependencyProperty NameProperty = DependencyProperty.RegisterAttached("Name", typeof (string), typeof (KomponentenNamen), new PropertyMetadata((object) null));

    public static string GetName(DependencyObject d) => (string) d.GetValue(KomponentenNamen.NameProperty);

    public static void SetName(DependencyObject d, string value) => d.SetValue(KomponentenNamen.NameProperty, (object) value);

    // Layout-Element -> Bereich in GaugePool.xml
    private static readonly Dictionary<string, string> _bereiche = new Dictionary<string, string>()
    {
      { "RoundGauge", "AnalogGauges" },
      { "HorzGauge", "HorizontalGauges" },
      { "VertGauge", "VerticalGauges" },
      { "DigitalGauge", "DigitalGauges" },
      { "TextGauge", "TextGauges" },
      { "ControlLamp", "ControlLamps" },
      { "TextControlLamp", "TextControlLamps" },
      { "Component", "Components" },
      { "TextComponent", "TextComponents" },
      { "Operator", "Operators" }
    };

    // Merkmale, an denen ein Pool-Eintrag erkannt wird; die ersten drei muessen passen, wenn der Pool-Eintrag sie hat
    private static readonly (string Name, int Gewicht, bool Pflicht)[] _merkmale = new (string, int, bool)[]
    {
      ("type", 4, true),
      ("FtdID", 4, true),
      ("id", 4, true),
      ("Name", 2, false),
      ("style", 1, false),
      ("Unit", 1, false),
      ("caption", 1, false)
    };

    private static XDocument Pool
    {
      get
      {
        if (!KomponentenNamen._poolGelesen)
        {
          KomponentenNamen._poolGelesen = true;
          try
          {
            using (PoolFile poolFile = new PoolFile())
              KomponentenNamen._pool = XDocument.Load(poolFile.Stream);
          }
          catch (Exception ex)
          {
            KomponentenNamen.Log.Warn((object) ("GaugePool.xml fuer Komponentennamen nicht lesbar: " + ex.Message));
          }
        }
        return KomponentenNamen._pool;
      }
    }

    /// <summary>Name fuer ein Element einer Layoutdatei: Eintrag aus GaugePool.xml, sonst die Angaben im Element selbst.</summary>
    public static string AusLayoutElement(XElement element)
    {
      if (element == null)
        return (string) null;
      try
      {
        XElement eintrag = KomponentenNamen.PoolEintrag(element);
        if (eintrag != null)
        {
          string name = KomponentenNamen.Erster(eintrag, "displayName", "Name", "caption", "type", "id", "FtdID");
          if (!string.IsNullOrEmpty(name))
            return name;
        }
      }
      catch (Exception ex)
      {
        KomponentenNamen.Log.Warn((object) ("Komponentenname nicht ermittelbar: " + ex.Message));
      }
      return KomponentenNamen.Erster(element, "Name", "caption", "type", "FtdID", "id") ?? element.Name.LocalName;
    }

    private static XElement PoolEintrag(XElement element)
    {
      XDocument pool = KomponentenNamen.Pool;
      if (pool?.Root == null || !KomponentenNamen._bereiche.TryGetValue(element.Name.LocalName, out string bereichName))
        return (XElement) null;
      XElement bereich = pool.Root.Elements().FirstOrDefault<XElement>((Func<XElement, bool>) (x => x.Name.LocalName == bereichName));
      if (bereich == null)
        return (XElement) null;
      XElement besterEintrag = (XElement) null;
      int besteWertung = 0;
      foreach (XElement eintrag in bereich.Elements())
      {
        int wertung = 0;
        bool passt = true;
        foreach ((string Name, int Gewicht, bool Pflicht) merkmal in KomponentenNamen._merkmale)
        {
          string soll = (string) eintrag.Attribute((XName) merkmal.Name);
          if (string.IsNullOrEmpty(soll))
            continue;
          string ist = (string) element.Attribute((XName) merkmal.Name);
          if (string.Equals(soll, ist, StringComparison.OrdinalIgnoreCase))
            wertung += merkmal.Gewicht;
          else if (merkmal.Name == "FtdID" && !string.IsNullOrEmpty(ist) && eintrag.Elements().Any<XElement>((Func<XElement, bool>) (x => x.Name.LocalName == "AltID" && string.Equals(x.Value.Trim(), ist, StringComparison.OrdinalIgnoreCase))))
            wertung += merkmal.Gewicht - 1; // z.B. Steuerwagen-Variante (AltID)
          else if (merkmal.Pflicht)
          {
            passt = false;
            break;
          }
        }
        if (passt && wertung > besteWertung)
        {
          besteWertung = wertung;
          besterEintrag = eintrag;
        }
      }
      return besterEintrag;
    }

    private static string Erster(XElement element, params string[] attribute)
    {
      foreach (string attribut in attribute)
      {
        string wert = (string) element.Attribute((XName) attribut);
        if (!string.IsNullOrWhiteSpace(wert))
          return wert.Trim();
      }
      return (string) null;
    }
  }
}

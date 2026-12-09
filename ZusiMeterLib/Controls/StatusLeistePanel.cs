// StatusLeistePanel.cs - ZusiMeterLib 8.0.9 (2026-12-09)
// Anordnung der Eintraege in der Statusleiste: von links nach rechts, Eintraege mit HorizontalAlignment="Right"
// am rechten Rand (wie bisher im DockPanel der StatusBar). Ist das Fenster schmaler als die Statusleiste, brechen
// die Eintraege in eine weitere Zeile um, statt abgeschnitten zu werden.
// Die Statusleiste verlangt dabei nur die Breite ihres breitesten Eintrags. So bestimmt bei der Option
// "Beim Anzeigen Fenstergroesse automatisch an Layout anpassen" das Layout die Fensterbreite und nicht die Statusleiste.
using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;

#nullable disable
namespace ZusiMeter.Controls
{
  public class StatusLeistePanel : Panel
  {
    protected override Size MeasureOverride(Size availableSize)
    {
      Size unbegrenzt = new Size(double.PositiveInfinity, availableSize.Height);
      double breitester = 0.0;
      foreach (UIElement kind in this.InternalChildren)
      {
        kind.Measure(unbegrenzt);
        breitester = Math.Max(breitester, kind.DesiredSize.Width);
      }
      double hoehe = 0.0;
      foreach (List<UIElement> zeile in this.Zeilen(availableSize.Width))
        hoehe += ZeilenHoehe(zeile);
      return new Size(breitester, hoehe);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
      double oben = 0.0;
      foreach (List<UIElement> zeile in this.Zeilen(finalSize.Width))
      {
        double hoehe = ZeilenHoehe(zeile);
        double links = 0.0;
        double rechts = finalSize.Width;
        // rechtsbuendige Eintraege von rechts nach links, die uebrigen von links nach rechts
        for (int i = zeile.Count - 1; i >= 0; --i)
        {
          UIElement kind = zeile[i];
          if (!IstRechts(kind))
            continue;
          rechts -= kind.DesiredSize.Width;
          kind.Arrange(new Rect(rechts, oben, kind.DesiredSize.Width, hoehe));
        }
        foreach (UIElement kind in zeile)
        {
          if (IstRechts(kind))
            continue;
          kind.Arrange(new Rect(links, oben, kind.DesiredSize.Width, hoehe));
          links += kind.DesiredSize.Width;
        }
        oben += hoehe;
      }
      return finalSize;
    }

    // Eintraege in Zeilen aufteilen, die jeweils hoechstens die verfuegbare Breite belegen
    private List<List<UIElement>> Zeilen(double breite)
    {
      List<List<UIElement>> zeilen = new List<List<UIElement>>();
      List<UIElement> zeile = new List<UIElement>();
      double belegt = 0.0;
      foreach (UIElement kind in this.InternalChildren)
      {
        if (kind == null || kind.Visibility == Visibility.Collapsed)
          continue;
        double w = kind.DesiredSize.Width;
        if (zeile.Count > 0 && belegt + w > breite + 0.5)
        {
          zeilen.Add(zeile);
          zeile = new List<UIElement>();
          belegt = 0.0;
        }
        zeile.Add(kind);
        belegt += w;
      }
      if (zeile.Count > 0)
        zeilen.Add(zeile);
      return zeilen;
    }

    private static double ZeilenHoehe(List<UIElement> zeile)
    {
      double hoehe = 0.0;
      foreach (UIElement kind in zeile)
        hoehe = Math.Max(hoehe, kind.DesiredSize.Height);
      return hoehe;
    }

    private static bool IstRechts(UIElement kind)
    {
      return kind is FrameworkElement fe && fe.HorizontalAlignment == HorizontalAlignment.Right;
    }
  }
}

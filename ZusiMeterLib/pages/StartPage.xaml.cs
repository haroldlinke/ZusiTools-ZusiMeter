// StartPage.xaml.cs - Version: 8.8.6-osm.104 (2026-12-06) - Doppelklick auf ein Layout: Befehl an den eigenen ZusiMeter-Reiter senden
// Decompiled with JetBrains decompiler
// Type: ZusiMeter.Pages.StartPage
// Assembly: ZusiMeter, Version=3.13.0.2, Culture=neutral, PublicKeyToken=null
// MVID: A0F120AF-B357-4240-A6C3-9D75D75958B8
// Assembly location: D:\data\Development\ZUSI-Tools\ZusiMeter\ZusiMeter_decomp\ZusiMeter.exe

using System;
using System.CodeDom.Compiler;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using ZusiMeterGaugesLib.Common;
using ZusiMeterGaugesLib.Controls;
using System.Xml.Linq;
using ZusiMeter.Controls;

#nullable disable
namespace ZusiMeter.Pages
{
  public partial class StartPage : UserControl, IComponentConnector
  {
   public StartPage() => this.InitializeComponent();

    private void LayoutItem_DoubleClick(object sender, MouseButtonEventArgs e)
    {
      //ZusiMeterControl.CommandLoadLayout.Execute((object) null, (IInputElement) null); // 8.8.6-osm.104
      ZusiMeterControl.CommandLoadLayout.Execute((object) null, (IInputElement) this); // 8.8.6-osm.104
    }

    private void LvLayoutFiles_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
      if (e.AddedItems.Count <= 0)
        return;
      this.preview.ShowPreview((string) e.AddedItems[0]);
      this.AbschnitteInVorschau((string) e.AddedItems[0]); // ZusiMeterLib 8.0.7
    }

    // ZusiMeterLib 8.0.7: Die Vorschau aus ZusiMeterGaugesLib kennt keine Abschnitte; Kopfzeilen hier nachtragen (immer aufgeklappt)
    private void AbschnitteInVorschau(string layoutDatei)
    {
      try
      {
        XElement layout = XDocument.Load(layoutDatei).Root?.Elements().FirstOrDefault(x => x.Name.LocalName == "Layout");
        if (layout == null)
          return;
        bool textModus = this.preview.LayoutBackground.BackgroundMode == BackgroundMode.Text;
        float version = textModus ? 1.1f : (float.TryParse((string) layout.Attribute("version"), NumberStyles.Float, CultureInfo.InvariantCulture, out float v) ? v : 0.0f);
        double zeilenHoehe = textModus ? 20.0 : 50.0;
        double spaltenBreite = textModus ? 75.0 : 50.0;
        foreach (XElement x in layout.Elements().Where(x => x.Name.LocalName == AbschnittTemplate.ElementName))
        {
          AbschnittTemplate vorlage = new AbschnittTemplate(x.Name.Namespace, x, version);
          if (!(vorlage.GetGauge() is AbschnittControl abschnitt))
            continue;
          while (this.preview.RowDefinitions.Count < vorlage.Row + vorlage.SizeY)
            this.preview.RowDefinitions.Add(new RowDefinition() { Height = new GridLength(zeilenHoehe) });
          while (this.preview.ColumnDefinitions.Count < vorlage.Column + vorlage.SizeX)
            this.preview.ColumnDefinitions.Add(new ColumnDefinition() { Width = new GridLength(spaltenBreite) });
          Grid.SetRow(abschnitt, vorlage.Row);
          Grid.SetRowSpan(abschnitt, vorlage.SizeY);
          Grid.SetColumn(abschnitt, vorlage.Column);
          Grid.SetColumnSpan(abschnitt, vorlage.SizeX);
          this.preview.Children.Add(abschnitt);
        }
      }
      catch
      {
        // Vorschau ohne Abschnitte ist kein Fehler
      }
    }
   
  }
}

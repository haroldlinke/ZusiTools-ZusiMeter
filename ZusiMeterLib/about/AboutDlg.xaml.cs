// Decompiled with JetBrains decompiler
// Type: ZusiMeter.About.AboutDlg
// Assembly: ZusiMeter, Version=3.13.0.2, Culture=neutral, PublicKeyToken=null
// MVID: A0F120AF-B357-4240-A6C3-9D75D75958B8
// Assembly location: D:\data\Development\ZUSI-Tools\ZusiMeter\ZusiMeter_decomp\ZusiMeter.exe

using System;
using System.CodeDom.Compiler;
using System.ComponentModel;
using System.Diagnostics;
using System.Reflection;
using System.Windows;
using System.Windows.Input;
using System.Windows.Markup;

#nullable disable
namespace ZusiMeter.About
{
  public partial class AboutDlg : Window, IComponentConnector
  {
    public static readonly RoutedUICommand CommandClose = new RoutedUICommand("Schließen", nameof (CommandClose), typeof (AboutDlg));

    public AboutDlg()
    {
      this.InitializeComponent();
      this.versionText.Text = AboutDlg.VersionsText(); // ZusiMeterLib 8.0.8
      this.CommandBindings.Add(new CommandBinding((ICommand) AboutDlg.CommandClose, (ExecutedRoutedEventHandler) ((s, e) => this.DialogResult = new bool?(true)), (CanExecuteRoutedEventHandler) ((s, e) => e.CanExecute = true)));
    }
  

    /// <summary>ZusiMeterLib 8.0.8: Versionsnummer dreistellig, z.B. "8.1.1".</summary>
    public static string KurzeVersion(Assembly assembly)
    {
      Version v = assembly?.GetName().Version;
      return v == null ? "?" : $"{v.Major}.{v.Minor}.{Math.Max(0, v.Build)}";
    }

    /// <summary>
    /// ZusiMeterLib 8.0.8: "Version 8.1.1 (ZusiMeterLib 8.0.8)" in ZusiMeter.exe,
    /// in einer anderen Anwendung (z.B. ZusiStart) "ZusiMeterLib 8.0.8 in ZusiStart 8.8.6".
    /// </summary>
    public static string VersionsText()
    {
      string lib = "ZusiMeterLib " + AboutDlg.KurzeVersion(typeof (AboutDlg).Assembly);
      Assembly app = Assembly.GetEntryAssembly();
      string appName = app?.GetName().Name ?? string.Empty;
      if (appName.Equals("ZusiMeter", StringComparison.OrdinalIgnoreCase))
        return $"Version {AboutDlg.KurzeVersion(app)} ({lib})";
      return app == null ? lib : $"{lib} in {appName} {AboutDlg.KurzeVersion(app)}";
    }
  }
}

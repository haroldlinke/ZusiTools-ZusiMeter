// MainWindow.xaml.cs - V8.1.0: duenne Huelle um ZusiMeterAppControl aus ZusiMeterLib.
// Frueher stand hier die ganze App-Logik (gleicher Code wie in ZusiStart kopiert). Jetzt bleibt in der exe nur,
// was es nur in der eigenstaendigen App gibt: Start-Layout von der Kommandozeile, Fensterposition,
// Eintraege im Zusi-Menue beim Schliessen und das Tracking-Fenster (Streckenplan).
// Das Fenster hat eine feste, vom Anwender einstellbare Groesse; Position und Groesse werden beim Beenden gespeichert.
using log4net;
using System;
using System.ComponentModel;
using System.IO;
using System.Windows;
using ZusiMeter.Data;
using ZusiMeter.Miscellaneous;

#nullable disable
namespace ZusiMeter
{
  public partial class MainWindow : Window
  {
    private static readonly ILog _log = LogManager.GetLogger(typeof(MainWindow));

    private readonly ZusiMeterAppControl _zusiMeter;
    private readonly WindowPosition2 _windowPosition = new WindowPosition2("MainWindow");

    public MainWindow()
    {
      this.InitializeComponent();
      // V8.1.1: Versionsnummer in der Titelzeile
      string version = global::ZusiMeter.About.AboutDlg.KurzeVersion(typeof (MainWindow).Assembly);
      this.Title = global::Sovoma.AsmInfo.Product + " (Version " + version + ")";

      // V8.1.2: ZusiMeterLib an die App anbinden (Tracking-Fenster ueber das Symbol "T" in der Statusleiste)
      ZusiMeterHost.Current = new ZusiMeterAppHost();
      // V8.1.3: Einstellungen in %LOCALAPPDATA%\ZusiMeter\ZusiMeter.json; beim ersten Start die alte window.ini aus dem Zusi-Temp-Ordner uebernehmen
      WindowPosition2.EinstellungenUebernehmen();
      // Baugruppe Tracking aus ZusiMeterGaugesLib an Tracking-Fenster und Streckenplan anbinden
      ZusiMeterGaugesLib.Interfaces.TrackingHost.Current = new ZusiMeterTrackingHost();
      // V8.1.0: Streckenplan (Routegraph2Lib, gemeinsam mit ZusiStart) an ZusiMeter anbinden
      ZusiCLIProject.Routegraph2.RoutegraphHost.Current = new ZusiMeterRoutegraphHost();

      // Kommandozeile: ZusiMeter.exe <Layoutdatei.zmlf> startet direkt mit diesem Layout (z.B. aus dem Zusi-Menue)
      string startLayout = null;
      string[] args = Environment.GetCommandLineArgs();
      if (args.Length == 2 && File.Exists(args[1]))
        startLayout = args[1];

      this._zusiMeter = startLayout != null ? new ZusiMeterAppControl(startLayout) : new ZusiMeterAppControl();
      this.zusiMeterHost.Content = this._zusiMeter;

      this.PositionLaden();
      this.Closing += new CancelEventHandler(this.MainWindow_Closing);
      this.Closed += new EventHandler(this.MainWindow_Closed);
    }

    private void MainWindow_Closing(object sender, CancelEventArgs e)
    {
      // ungespeicherte Aenderungen im Layout-Editor?
      if (!this._zusiMeter.BeendenErlaubt())
      {
        e.Cancel = true;
        return;
      }
      this._zusiMeter.FenstergroesseZuruecksetzen(); // vom Anwender eingestellte Groesse speichern, nicht die an das Layout angepasste
      this.PositionSpeichern();
      this._zusiMeter.ZusiMenueEintraegeSetzen();
    }

    private void MainWindow_Closed(object sender, EventArgs e)
    {
      this._zusiMeter.Beenden();
      TrackingDaten.Instance.TrackingFensterSchliessen();
      Application.Current?.Shutdown();
    }

    private void PositionLaden()
    {
      try
      {
        this._windowPosition.Initialize();
        if (!this._windowPosition.IsValid)
          return;
        double left = this._windowPosition.Left;
        double top = this._windowPosition.Top;
        // nur uebernehmen, wenn die Position auf einem der Bildschirme liegt
        if (left < SystemParameters.VirtualScreenLeft || top < SystemParameters.VirtualScreenTop
            || left > SystemParameters.VirtualScreenLeft + SystemParameters.VirtualScreenWidth - 50
            || top > SystemParameters.VirtualScreenTop + SystemParameters.VirtualScreenHeight - 50)
          return;
        this.WindowStartupLocation = WindowStartupLocation.Manual;
        this.Left = left;
        this.Top = top;
        this.Topmost = this._windowPosition.Topmost;
        // gespeicherte Fenstergroesse (vom Anwender eingestellt)
        double width = this._windowPosition.Width;
        double height = this._windowPosition.Height;
        if (width >= this.MinWidth && height >= this.MinHeight)
        {
          this.Width = Math.Min(width, SystemParameters.VirtualScreenWidth);
          this.Height = Math.Min(height, SystemParameters.VirtualScreenHeight);
        }
      }
      catch (Exception ex)
      {
        _log.Error("Fensterposition laden: " + ex.Message);
      }
    }

    private void PositionSpeichern()
    {
      try
      {
        // bei maximiertem/minimiertem Fenster die normale Position und Groesse speichern
        Rect r = this.WindowState == WindowState.Normal ? new Rect(this.Left, this.Top, this.ActualWidth, this.ActualHeight) : this.RestoreBounds;
        if (r.IsEmpty || r.Width <= 0 || r.Height <= 0)
          return;
        this._windowPosition.Left = r.Left;
        this._windowPosition.Top = r.Top;
        this._windowPosition.Width = r.Width;
        this._windowPosition.Height = r.Height;
        this._windowPosition.Topmost = this.Topmost;
      }
      catch (Exception ex)
      {
        _log.Error("Fensterposition speichern: " + ex.Message);
      }
    }
  }
}

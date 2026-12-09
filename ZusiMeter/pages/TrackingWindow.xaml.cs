//using AvalonDock.Layout.Serialization; // V8.1.0
using log4net;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using ZusiMeter.Data;
using ZusiMeter.Miscellaneous;

namespace ZusiMeter.pages
{
  /// <summary>
  /// Interaktionslogik für TrackingWindow.xaml
  /// </summary>
  public partial class TrackingWindow : Window, INotifyPropertyChanged
  {
    private WindowPosition2 _windowposition=new("TrackingWindow");

    private static readonly ILog _log = LogManager.GetLogger(typeof(WindowPosition2));

    static TrackingWindow()
    {
      Window.LeftProperty.AddOwner(typeof(TrackingWindow), (PropertyMetadata)new FrameworkPropertyMetadata((object)double.NaN, new PropertyChangedCallback(TrackingWindow.OnLeftChanged)));
      Window.TopProperty.AddOwner(typeof(TrackingWindow), (PropertyMetadata)new FrameworkPropertyMetadata((object)double.NaN, new PropertyChangedCallback(TrackingWindow.OnTopChanged)));
      Window.WidthProperty.AddOwner(typeof(TrackingWindow), (PropertyMetadata)new FrameworkPropertyMetadata((object)double.NaN, new PropertyChangedCallback(TrackingWindow.OnWidthChanged)));
      Window.HeightProperty.AddOwner(typeof(TrackingWindow), (PropertyMetadata)new FrameworkPropertyMetadata((object)double.NaN, new PropertyChangedCallback(TrackingWindow.OnHeightChanged)));
      Window.TopmostProperty.AddOwner(typeof(TrackingWindow), (PropertyMetadata)new FrameworkPropertyMetadata((object)false, new PropertyChangedCallback(TrackingWindow.OnTopMostChanged)));
    }


    public TrackingWindow()
    {
      InitializeComponent();
      DataContext = this; // Bind to self
      TrackingDaten.Instance.trackingWindow = this;

      //if (Properties.Settings.Default.TrackingWindowWidth > 0)
      //{
      //  this.Left = Properties.Settings.Default.TrackingWindowLeft;
      //  this.Top = Properties.Settings.Default.TrackingWindowTop;
      //  this.Width = Properties.Settings.Default.TrackingWindowWidth;
      //  this.Height = Properties.Settings.Default.TrackingWindowHeight;
      //  this.WindowState = Properties.Settings.Default.TrackingWindowState;

      //}
      //LoadDockLayout(); // V8.1.0: kein AvalonDock mehr
      _windowposition.Initialize();

      if (_windowposition.IsValid)
      {
        this.Left = _windowposition.Left;
        this.Top = _windowposition.Top;
        if (_windowposition.Width > 0 && _windowposition.Height > 0) // V8.1.3: Groesse fehlt evtl. in den Einstellungen
        {
          this.Width = _windowposition.Width;
          this.Height = _windowposition.Height;
        }
        this.Topmost = _windowposition.Topmost;
        TrackingWindow._log.Debug((object)string.Format("window pos applied: {0} --> {1} | {2} --> {3} | {4} --> {5}", (object)_windowposition.Left, (object)this.Left, (object)_windowposition.Top, (object)this.Top, (object)_windowposition.Topmost, (object)this.Topmost));
      }
      else
        TrackingWindow._log.Debug((object)"no window pos applied");
    }

    // V8.1.0: Anordnung von AvalonDock wird nicht mehr gespeichert (Streckenplan liegt direkt im Fenster)
    //private void SaveDockLayout()
    //{
    //  var serializer = new XmlLayoutSerializer(DockManager);
    //  serializer.Serialize(FileHelper.GetTempFilePath("ZusiMeter\\trackingwindow.layout"));
    //}


    //private void LoadDockLayout()
    //{
    //  var file = FileHelper.GetTempFilePath("ZusiMeter\\trackingwindow.layout");

    //  if (File.Exists(file))
    //  {
    //    var serializer = new XmlLayoutSerializer(DockManager);
    //    // V8.1.0: die OSM-Karte gibt es nicht mehr - in alten gespeicherten Anordnungen ueberspringen
    //    serializer.LayoutSerializationCallback += (s, args) =>
    //    {
    //      if (args.Model?.ContentId == "OSMMap")
    //        args.Cancel = true;
    //    };
    //    try
    //    {
    //      serializer.Deserialize(file);
    //    }
    //    catch (Exception ex)
    //    {
    //      _log.Warn("Anordnung des Tracking-Fensters konnte nicht geladen werden: " + ex.Message);
    //    }
    //  }
    //}


    protected override void OnClosing(CancelEventArgs e)
    {
      //SaveDockLayout(); // V8.1.0: kein AvalonDock mehr
      //SaveWindowPosition();
      base.OnClosing(e);
    }

    public event PropertyChangedEventHandler PropertyChanged;
    protected void OnPropertyChanged(string propertyName)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));

    private static void OnLeftChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
      if (!(d is TrackingWindow trackingwindow))
        return;
      trackingwindow.OnLeftChanged((double)e.NewValue);
    }

    private void OnLeftChanged(double value)
    {
      _windowposition.Left = value;
    }

    private static void OnTopChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
      if (!(d is TrackingWindow trackingWindow))
        return;
      trackingWindow.OnTopChanged((double)e.NewValue);
    }

    private void OnTopChanged(double value)
    {
      _windowposition.Top = value;
    }

    private static void OnWidthChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
      if (!(d is TrackingWindow trackingwindow))
        return;
      trackingwindow.OnWidthChanged((double)e.NewValue);
    }

    private void OnWidthChanged(double value)
    {
      _windowposition.Width = value;
    }

    private static void OnHeightChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
      if (!(d is TrackingWindow trackingWindow))
        return;
      trackingWindow.OnHeightChanged((double)e.NewValue);
    }

    private void OnHeightChanged(double value)
    {
      _windowposition.Height = value;
    }

    private static void OnTopMostChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
      (d as TrackingWindow).OnTopMostChanged((bool)e.NewValue);
    }

    private void OnTopMostChanged(bool value)
    {
      _windowposition.Topmost = value;
    }
  }
}

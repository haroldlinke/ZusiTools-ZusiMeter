// ZusiMeterControl.xaml.cs - ZusiMeterLib 8.1.16 (2026-12-16) - Beenden() schliesst auch das Fenster ohne Rand (ZusiStart: randloses Layout schliesst sich mit dem ZusiMeter-Fenster bei Zugende)
// ZusiMeterControl.xaml.cs - ZusiMeterLib 8.1.8 (2026-12-10) - "Aktuelles Layout aktivieren" (CommandActivateLayout, ueber IZusiMeterHost); StandardLayoutNeuLaden()
// ZusiMeterControl.xaml.cs - Version: 8.8.6-osm.107 (2026-12-06) - App-Modus: Hintergrundbild der ZusiMeter-App (bkgnd.png) aus dem ZusiMeter-Ordner von ZusiStart
// ZusiMeterControl.xaml.cs - Version: 8.8.6-osm.104 (2026-12-06) - App-Modus fuer den Reiter "ZusiMeterApp": Menue, Layoutauswahl, Editor, Zurueck, Anzeige ohne Rand im eigenen Fenster, Info/Doku, Speichern-Rueckfrage beim Beenden
// ZusiMeterControl.xaml.cs - Version: 8.8.6-osm.103 (2026-12-06) - Anzeigen, die sich erst beim Sichtbarwerden des Reiters anmelden, nachtraeglich bei Zusi anfordern (vorher 0 Anzeigen -> keine Daten); Anzeigen nicht doppelt anmelden
// ZusiMeterControl.xaml.cs - Version: 8.8.6-osm.103 (2026-12-06) - eigenes Neuverbinden wieder entfernt (der FahrpultClient versucht es selbst alle 4 s; das Entsorgen in seiner Warteschleife fuehrte zu ObjectDisposedException), Diagnose-Log fuer Anzeigen und erste Daten
// ZusiMeterControl.xaml.cs - Version: 8.8.6-osm.103 (2026-12-06) - Fahrpult: nach Trennung durch Zusi (z.B. beim Start von Zusi) automatisch neu verbinden
// ZusiMeterControl.xaml.cs - Version: 8.8.6-osm.103 (2026-12-06) - als Reiter in ZusiStart: Laden nur einmal ausfuehren, Hinweis wenn ZusiMeter ausgeschaltet ist; Aufbau erst beim ersten Anzeigen, wenn die Optionen beim Erzeugen des Hauptfensters noch nicht geladen sind (NullReferenceException)
using log4net;
using Microsoft.Win32;
using Sovoma;
using Sovoma.WPF.Converter;
using Sovoma.WPF;
using Sovoma.WPF.Network;
using System;
using System.CodeDom.Compiler;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using System.Timers;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Threading;
using System.Xml.Linq;
using ZusiFahrpultLib;
//using ZusiKlassenLib2;
using ZusiMeter.Miscellaneous;
using ZusiMeter.Properties;
using ZusiMeter.About;
using ZusiMeter.Options;
using ZusiMeterGaugesLib.Common;
using ZusiMeterGaugesLib.Components;
using ZusiMeterGaugesLib.Controls;
using ZusiMeterGaugesLib.Editors;
using ZusiMeterGaugesLib.DigitalGauges;
using ZusiMeterGaugesLib.GaugeTemplates;
using ZusiMeterGaugesLib.Interfaces;
using ZusiMeterGaugesLib.Managers;
using ZusiMeterGaugesLib.TheRailRunner;
using ZusiMeterGaugesLib.Utils;
using System.Windows.Media;
using ZusiMeter.Data;
using ZusiMeter.Pages;
using Zusisuplib;
using System.Windows.Interop;
using System.Net.Sockets;
//using System.Windows.Forms;
//using System.Windows.Forms;
//using System.Windows.Forms;
using CheckListBox = Xceed.Wpf.Toolkit.CheckListBox;
using System.Runtime.CompilerServices;
using ZusiFahrpultLib.Miscellaneous;
using System.Text;
using System.Reflection.Metadata;
using Microsoft.VisualBasic.Logging;
//using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata; // ZusiMeterLib: ungenutzt, braucht ASP.NET Core

namespace ZusiMeter
{
  public partial class ZusiMeterControl : UserControl, IComponentConnector  //**HLI
  {
    private static bool _generateFahrpultDump = false;
    private static readonly ILog _log = LogManager.GetLogger(typeof(ZusiMeterControl));
    private static readonly string? _defaultTitle = AsmInfo.Product;
    private static Brush? _Windowbackground = null;
    private readonly ObservableCollection<string> _layoutFiles = new ObservableCollection<string>();
    private BeaconReceiver _beaconReceiver = new();
    private readonly List<IGauge> _gauges = new();
    private readonly List<ZFtdID> _gaugeIds = new();
    private readonly List<ZProgID> _gaugeProgIds = new();
    private FahrpultClient _fahrpult;
    //private ZusiStart.Connection.Fahrpult _fahrpult;
    //private readonly LayoutBackground _background; // 8.8.6-osm.103
    private LayoutBackground _background; // wird ggf. erst beim ersten Anzeigen gesetzt // 8.8.6-osm.103
    //private readonly bool _initialized; // 8.8.6-osm.103
    private bool _initialized; // 8.8.6-osm.103
    private bool _geladen; // Loaded kommt im Dock-Reiter mehrfach // 8.8.6-osm.103
    private bool _aufgebaut; // Aufbauen() ist mit eingeschaltetem ZusiMeter gelaufen // 8.8.6-osm.103
    private System.Windows.Threading.DispatcherTimer _wiederverbindenTimer; // 8.8.6-osm.103
    private volatile bool _ersteDatenGemeldet; // je Verbindung einmal ins Log // 8.8.6-osm.103
    private System.Windows.Threading.DispatcherTimer _anzeigenTimer; // nachtraeglich angemeldete Anzeigen sammeln // 8.8.6-osm.103
    private bool _mustReconnect;
    private double _colWidth;
    private double _rowHeight;
    private WindowState _oldstate;

    private readonly System.Timers.Timer _timerZusiMelderConf = new System.Timers.Timer(2000.0);
    private readonly System.Timers.Timer _timerGracePeriod = new System.Timers.Timer(3000.0);
    private bool _willIPBoardSwitchVisible;
    private bool _beaconDetected;
    private readonly ConcurrentQueue<EventArgs> _dataQueue = new ConcurrentQueue<EventArgs>();
    private readonly AutoResetEvent _dataWakeUp = new AutoResetEvent(false);
    //private readonly bool _dataCancellation; // 8.8.6-osm.104
    private volatile bool _dataCancellation; // beim Schliessen des Fensters ohne Rand beenden // 8.8.6-osm.104
    private bool _trackWindow;
    // 8.8.6-osm.104: App-Modus (Reiter "ZusiMeterApp" und Fenster ohne Rand)
    public bool AppModus { get; private set; } // 8.8.6-osm.104
    private readonly string _startLayout; // Fenster ohne Rand: dieses Layout sofort anzeigen // 8.8.6-osm.104
    private readonly bool _ohneRand; // Steuerelement liegt in einem Fenster ohne Rand // 8.8.6-osm.104
    private Window _ohneRandFenster; // 8.8.6-osm.104
    public bool MenueSichtbar => this.AppModus && !this._ohneRand; // 8.8.6-osm.104
    public bool TrackingSichtbar => this.MenueSichtbar && ZusiMeterHost.Current.TrackingMoeglich; // ZusiMeterLib 8.0.9: Symbol "T" in der Statusleiste
    public bool RandlosSymboleSichtbar => this._ohneRand && !IsOptionSet("ShowNoMoveCloseIcons"); // ZusiMeterLib 8.0.9: Verschieben/Schliessen oben im Fenster ohne Rand
    private string? _curentlayoutfile = null;
    private static string? _selectedOptions = null;
    private static string? _currentlayoutfolder = null;
    private static string? _currentexamplelayoutfolder = null;
    private static readonly DependencyPropertyKey _keyCanActivate = DependencyProperty.RegisterReadOnly(nameof(CanActivate), typeof(bool), typeof(ZusiMeterControl), new PropertyMetadata((object)true));
    public static readonly DependencyProperty CanActivateProperty = ZusiMeterControl._keyCanActivate.DependencyProperty;
    public static readonly DependencyProperty HostProperty = DependencyProperty.Register(nameof(Host), typeof(string), typeof(ZusiMeterControl), new PropertyMetadata((object)null, new PropertyChangedCallback(ZusiMeterControl.OnHostChanged)));
    private static readonly DependencyPropertyKey _keyIsIPBoardSwitchVisible = DependencyProperty.RegisterReadOnly(nameof(IsIPBoardSwitchVisible), typeof(bool), typeof(ZusiMeterControl), new PropertyMetadata((object)false));
    public static readonly DependencyProperty IsIPBoardSwitchVisibleProperty = ZusiMeterControl._keyIsIPBoardSwitchVisible.DependencyProperty;
    public static readonly DependencyProperty IsZusiMelderConfVisibleProperty = DependencyProperty.Register(nameof(IsZusiMelderConfVisible), typeof(bool), typeof(ZusiMeterControl), new PropertyMetadata((object)false));
    private static readonly DependencyPropertyKey _missingConfigurationKey = DependencyProperty.RegisterReadOnly(nameof(MissingConfiguration), typeof(bool), typeof(ZusiMeterControl), new PropertyMetadata((object)false));
    public static readonly DependencyProperty MissingConfigurationProperty = ZusiMeterControl._missingConfigurationKey.DependencyProperty;
    public static readonly DependencyProperty PortProperty = DependencyProperty.Register(nameof(Port), typeof(int), typeof(ZusiMeterControl), new PropertyMetadata((object)0, new PropertyChangedCallback(ZusiMeterControl.OnPortChanged)));
    private static readonly DependencyPropertyKey _selectLayoutKey = DependencyProperty.RegisterReadOnly(nameof(SelectLayout), typeof(bool), typeof(ZusiMeterControl), new PropertyMetadata((object)true));
    public static readonly DependencyProperty SelectLayoutProperty = ZusiMeterControl._selectLayoutKey.DependencyProperty;
    private static readonly DependencyPropertyKey _showMainMenuKey = DependencyProperty.RegisterReadOnly(nameof(ShowMainMenu), typeof(bool), typeof(ZusiMeterControl), new PropertyMetadata((object)true));
    public static readonly DependencyProperty ShowMainMenuProperty = ZusiMeterControl._showMainMenuKey.DependencyProperty;
    private static readonly DependencyPropertyKey _showStatusBarKey = DependencyProperty.RegisterReadOnly(nameof(ShowStatusBar), typeof(bool), typeof(ZusiMeterControl), new PropertyMetadata((object)true));
    public static readonly DependencyProperty ShowStatusBarProperty = ZusiMeterControl._showStatusBarKey.DependencyProperty;
    private static readonly DependencyPropertyKey _showNoMoveCloseIconsKey = DependencyProperty.RegisterReadOnly(nameof(ShowNoMoveCloseIcons), typeof(bool), typeof(ZusiMeterControl), new PropertyMetadata((object)true));
    public static readonly DependencyProperty ShowNoMoveCloseIconsProperty = ZusiMeterControl._showNoMoveCloseIconsKey.DependencyProperty;
    private static readonly DependencyPropertyKey _zoomKey = DependencyProperty.RegisterReadOnly(nameof(Zoom), typeof(double), typeof(ZusiMeterControl), new PropertyMetadata((object)1.0));
    public static readonly DependencyProperty ZoomProperty = ZusiMeterControl._zoomKey.DependencyProperty;
    public static readonly DependencyProperty ZusiConfigurationProperty = DependencyProperty.Register(nameof(ZusiConfiguration), typeof(ZusiConfigurationMode), typeof(ZusiMeterControl), new PropertyMetadata((object)(ZusiConfigurationMode)Settings.Default.ZusiConfiguration, new PropertyChangedCallback(OnZusiConfigurationChanged)));
    private static readonly DependencyPropertyKey _keyZusiConnectionState = DependencyProperty.RegisterReadOnly(nameof(ZusiConnectionState), typeof(int), typeof(ZusiMeterControl), new PropertyMetadata((object)0, (PropertyChangedCallback)((d, e) => CommandManager.InvalidateRequerySuggested())));
    public static readonly DependencyProperty ZusiConnectionStateProperty = ZusiMeterControl._keyZusiConnectionState.DependencyProperty;
    private static readonly DependencyPropertyKey _keyZusiConnectionString = DependencyProperty.RegisterReadOnly(nameof(ZusiConnectionString), typeof(string), typeof(ZusiMeterControl), new PropertyMetadata((PropertyChangedCallback)null));

    public static readonly DependencyProperty ZusiConnectionStringProperty = ZusiMeterControl._keyZusiConnectionString.DependencyProperty;

    public static readonly DependencyProperty PrivateLayoutFolderProperty = DependencyProperty.Register(nameof(PrivateLayoutFolder), typeof(string), typeof(ZusiMeterControl), new PropertyMetadata((object)"", new PropertyChangedCallback(OnPrivateLayoutFolderChanged)));
    public static readonly DependencyProperty ExampleLayoutFolderProperty = DependencyProperty.Register(nameof(ExampleLayoutFolder), typeof(string), typeof(ZusiMeterControl), new PropertyMetadata((object)"", new PropertyChangedCallback(OnExampleLayoutFolderChanged)));

    public static readonly RoutedUICommand CommandLoadLayout = new RoutedUICommand("Aktuelles _Layout anzeigen", nameof(CommandLoadLayout), typeof(ZusiMeterControl));
    public static readonly RoutedUICommand CommandLoadOtherLayout = new RoutedUICommand("_Anderes Layout anzeigen", nameof(CommandLoadOtherLayout), typeof(ZusiMeterControl));
    public static readonly RoutedUICommand CommandQuit = new RoutedUICommand("_Beenden", nameof(CommandQuit), typeof(ZusiMeterControl), CommandKey.Alt_F(Key.F4));
    public static readonly RoutedUICommand CommandAbout = new RoutedUICommand("Über _ZusiMeter", nameof(CommandAbout), typeof(ZusiMeterControl));
    public static readonly RoutedUICommand CommandHelp = new RoutedUICommand("_Dokumentation", nameof(CommandHelp), typeof(ZusiMeterControl));
    public static readonly RoutedUICommand CommandExtDocu = new RoutedUICommand("Dokumentation mit _externem Programm öffnen", nameof(CommandExtDocu), typeof(ZusiMeterControl));
    public static readonly RoutedUICommand CommandOptions = new RoutedUICommand("Options", nameof(CommandOptions), typeof(ZusiMeterControl));
    public static readonly RoutedUICommand CommandWillNewLayout = new RoutedUICommand("_zur Layoutauswahl", nameof(CommandWillNewLayout), typeof(ZusiMeterControl), new InputGestureCollection((IList)new InputGesture[1]
        {
        (InputGesture) new KeyGesture(Key.N, ModifierKeys.Control)
        }));
    public static readonly RoutedUICommand CommandNewGraphicLayout = new RoutedUICommand("Neues _Grafiklayout anlegen", nameof(CommandNewGraphicLayout), typeof(ZusiMeterControl));
    public static readonly RoutedUICommand CommandNewTextLayout = new RoutedUICommand("Neues _Textlayout anlegen", nameof(CommandNewTextLayout), typeof(ZusiMeterControl));
    public static readonly RoutedUICommand CommandOpenLayout = new RoutedUICommand("Anderes Layout bearbeiten", nameof(CommandOpenLayout), typeof(ZusiMeterControl), new InputGestureCollection((IList)new InputGesture[1]
        {
    (InputGesture) new KeyGesture(Key.O, ModifierKeys.Control)
        }));
    public static readonly RoutedUICommand CommandLoadLayoutEdit = new RoutedUICommand("Aktuelles Layout _bearbeiten", nameof(CommandLoadLayoutEdit), typeof(ZusiMeterControl));
    public static readonly RoutedUICommand CommandAppHelper = new RoutedUICommand("_", nameof(CommandAppHelper), typeof(ZusiMeterControl), new InputGestureCollection((IList)new InputGesture[1]
    {
      (InputGesture) new KeyGesture(Key.Z, ModifierKeys.Control | ModifierKeys.Shift)
    }));
    public static readonly RoutedUICommand CommandPause = new RoutedUICommand("", nameof(CommandPause), typeof(ZusiMeterControl));
    public static readonly RoutedUICommand CommandTimejump = new RoutedUICommand("", nameof(CommandTimejump), typeof(ZusiMeterControl));
    public static readonly RoutedUICommand CommandTimelapse = new RoutedUICommand("", nameof(CommandTimelapse), typeof(ZusiMeterControl));
    public static readonly RoutedUICommand CommandBack = new RoutedUICommand("Zurück zur Layoutauswahl", nameof(CommandBack), typeof(ZusiMeterControl));
    public static readonly RoutedUICommand CommandExitApp = new RoutedUICommand("", nameof(CommandExitApp), typeof(ZusiMeterControl), CommandKey.Alt_F(Key.F4));
    public static readonly RoutedUICommand CommandMinimizeApp = new RoutedUICommand("", nameof(CommandMinimizeApp), typeof(ZusiMeterControl));
    public static readonly RoutedUICommand CommandSendToAutoStart = new RoutedUICommand("Layout zu ZUSI-Autostart hinzufügen", nameof(CommandSendToAutoStart), typeof(ZusiMeterControl));
    public static readonly RoutedUICommand CommandFullScreen = new RoutedUICommand("Anzeige Ohne Rand", nameof(CommandFullScreen), typeof(ZusiMeterControl));
    // ZusiMeterLib 8.1.8: gewaehltes Layout aktivieren (nur wenn die Anwendung es anbietet, IZusiMeterHost.LayoutAktivierenText)
    public static readonly RoutedUICommand CommandActivateLayout = new RoutedUICommand("Aktuelles Layout _aktivieren", nameof(CommandActivateLayout), typeof(ZusiMeterControl)); // ZusiMeterLib 8.1.8
    public static bool LayoutAktivierenMoeglich => ZusiMeterHost.Current.LayoutAktivierenText != null; // ZusiMeterLib 8.1.8
    public static Visibility AktivierenSichtbarkeit => LayoutAktivierenMoeglich ? Visibility.Visible : Visibility.Collapsed; // ZusiMeterLib 8.1.8
    public static Visibility AnzeigenSichtbarkeit => LayoutAktivierenMoeglich ? Visibility.Collapsed : Visibility.Visible; // ZusiMeterLib 8.1.8: "Aktuelles Layout anzeigen" als Schaltflaeche/Menuepunkt
    public static readonly RoutedUICommand CommandTracking = new RoutedUICommand("Tracking-Fenster öffnen", nameof(CommandTracking), typeof(ZusiMeterControl)); // ZusiMeterLib 8.0.9
    public static readonly RoutedUICommand CommandOpenIPConnConf = new RoutedUICommand("TCP/IP Verbindung einstellen", nameof(CommandOpenIPConnConf), typeof(ZusiMeterControl));
    public static readonly RoutedUICommand CommandEditFullScreen = new RoutedUICommand("EDitor in FullScreenMode", nameof(CommandEditFullScreen), typeof(ZusiMeterControl));

    // public ObservableCollection<string> OptionItems { get; }



    public ObservableCollection<OptionItem> OptionItems
    {
      get;
      set;
    }

    public class OptionItem
    {
      public string Key
      {
        get;
        set;
      }
      public string Text
      {
        get;
        set;
      }
    }

    public bool CanActivate
    {
      get => (bool)this.GetValue(ZusiMeterControl.CanActivateProperty);
      private set => this.SetValue(ZusiMeterControl._keyCanActivate, (object)value);
    }

    public string Host
    {
      get => (string)this.GetValue(ZusiMeterControl.HostProperty);
      set => this.SetValue(ZusiMeterControl.HostProperty, (object)value);
    }

    public bool IsIPBoardSwitchVisible
    {
      get => (bool)this.GetValue(ZusiMeterControl.IsIPBoardSwitchVisibleProperty);
      private set => this.SetValue(ZusiMeterControl._keyIsIPBoardSwitchVisible, (object)value);
    }

    public bool IsZusiMelderConfVisible
    {
      get => (bool)this.GetValue(ZusiMeterControl.IsZusiMelderConfVisibleProperty);
      set => this.SetValue(ZusiMeterControl.IsZusiMelderConfVisibleProperty, (object)value);
    }

    public bool MissingConfiguration
    {
      get => (bool)this.GetValue(ZusiMeterControl.MissingConfigurationProperty);
      private set => this.SetValue(ZusiMeterControl._missingConfigurationKey, (object)value);
    }

    public int Port
    {
      get => (int)this.GetValue(ZusiMeterControl.PortProperty);
      set => this.SetValue(ZusiMeterControl.PortProperty, (object)value);
    }

    public string PrivateLayoutFolder
    {
      get => (string)this.GetValue(ZusiMeterControl.PrivateLayoutFolderProperty);
      set => this.SetValue(ZusiMeterControl.PrivateLayoutFolderProperty, (object)value);
    }

    public string ExampleLayoutFolder
    {
      get => (string)this.GetValue(ZusiMeterControl.ExampleLayoutFolderProperty);
      set => this.SetValue(ZusiMeterControl.ExampleLayoutFolderProperty, (object)value);
    }

    public static string GetCurrentLayoutFolder()
    {
      return _currentlayoutfolder;
    }

    public static string GetCurrentExampleLayoutFolder()
    {
      return _currentexamplelayoutfolder;
    }

    public bool ShowMainMenu
    {
      get => (bool)this.GetValue(ZusiMeterControl.ShowMainMenuProperty);
      private set => this.SetValue(ZusiMeterControl._showMainMenuKey, (object)value);
    }

    public bool ShowStatusBar
    {
      get => (bool)this.GetValue(ZusiMeterControl.ShowStatusBarProperty);
      private set => this.SetValue(ZusiMeterControl._showStatusBarKey, (object)value);
    }

    public bool ShowNoMoveCloseIcons
    {
      get => (bool)this.GetValue(ZusiMeterControl.ShowNoMoveCloseIconsProperty);
      private set => this.SetValue(ZusiMeterControl._showNoMoveCloseIconsKey, (object)value);
    }

    public bool SelectLayout
    {
      get => (bool)this.GetValue(ZusiMeterControl.SelectLayoutProperty);
      private set => this.SetValue(ZusiMeterControl._selectLayoutKey, (object)value);
    }

    public double Zoom
    {
      get => (double)this.GetValue(ZusiMeterControl.ZoomProperty);
      private set => this.SetValue(ZusiMeterControl._zoomKey, (object)value);
    }

    public ZusiConfigurationMode ZusiConfiguration
    {
      get => (ZusiConfigurationMode)this.GetValue(ZusiMeterControl.ZusiConfigurationProperty);
      set => this.SetValue(ZusiMeterControl.ZusiConfigurationProperty, (object)value);
    }

    public int ZusiConnectionState
    {
      get => (int)this.GetValue(ZusiMeterControl.ZusiConnectionStateProperty);
      private set => this.SetValue(ZusiMeterControl._keyZusiConnectionState, (object)value);
    }

    public string ZusiConnectionString
    {
      get => (string)this.GetValue(ZusiMeterControl.ZusiConnectionStringProperty);
      private set => this.SetValue(ZusiMeterControl._keyZusiConnectionString, (object)value);
    }

    public ObservableCollection<string> LayoutFiles => this._layoutFiles;

    public LayoutBackground LayoutBackground => this._background;

    public static string GetZusiMeterLayoutFileDir()
    {
      if (string.IsNullOrEmpty(_currentlayoutfolder))
      {
        string folderpath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Personal), "ZusiMeterLayouts");

        if (!Directory.Exists(folderpath))
        {
          string zusifolderpath = Zusi.DataPath[2]; // public data zusi folder
          folderpath = Path.Combine(zusifolderpath, "_Tools\\ZusiMeter\\ZusiMeterLayouts");

          if (!Directory.Exists(folderpath))
          {
            try
            {
              Directory.CreateDirectory(folderpath);
            }
            catch
            {
              folderpath = "";
            }
            if (folderpath == "" || !Directory.Exists(folderpath))
            { // Zusi Public folder does not exist ordireectory cannot be created. Create ZusiMeterLayouts folder in Personal documnets folder 
              folderpath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Personal), "ZusiMeterLayouts");
              Directory.CreateDirectory(folderpath);
            }
          }
        }
        _currentlayoutfolder = folderpath;
      }
      return _currentlayoutfolder;
    }

    public static string GetZusiMeterExampleFileDir()
    {
      if (string.IsNullOrEmpty(_currentexamplelayoutfolder))
      {
        try
        {
          string? executablePath = Path.GetDirectoryName(Process.GetCurrentProcess().MainModule?.FileName);

          if (executablePath != null)
          {
            //string folderpath = Path.Combine(executablePath, "ZusiMeterExampleLayouts");
            string folderpath = ZusiMeterHost.Datei("ZusiMeterLayouts"); // ZusiMeterLib: Beispiellayouts aus dem ZusiMeter-Ordner der Anwendung
            // 8.8.6-osm.104: in ZusiStart liegen die Beispiellayouts unter ZusiMeter\ZusiMeterLayouts
            string zusiStartBeispiele = Path.Combine(executablePath, "ZusiMeter", "ZusiMeterLayouts"); // 8.8.6-osm.104
            if (!Directory.Exists(folderpath) && Directory.Exists(zusiStartBeispiele)) // 8.8.6-osm.104
              folderpath = zusiStartBeispiele; // 8.8.6-osm.104
            if (!Directory.Exists(folderpath))
            {
              try
              {
                Directory.CreateDirectory(folderpath);
              }
              catch
              {
                _currentexamplelayoutfolder = "";
              }

            }
            _currentexamplelayoutfolder = folderpath;
          }
          else
          {
            _currentexamplelayoutfolder = "";
          }
        }
        catch
        {
          _currentexamplelayoutfolder = "";
        }
      }
      return _currentexamplelayoutfolder;

    }

    private static readonly string _defaultSavePrompt = "Soll das aktuelle Layout schnell noch gespeichert werden?";
    private static readonly string _defaultSavePrompt2 = "Das aktuelle Layout ist leer. Soll dieses Layout gelöscht werden?";
    //private static string? _currentlayoutfolder = null;

    public event RoutedEventHandler DefaultDialBackgroundSettingsChanged
    {
      add
      {
        this.AddHandler(BrushEditor.DefaultDialBackgroundSettingsChangedEvent, (Delegate)value);
      }
      remove
      {
        this.RemoveHandler(BrushEditor.DefaultDialBackgroundSettingsChangedEvent, (Delegate)value);
      }
    }

    public event RoutedEventHandler DefaultTextBackgroundSettingsChanged
    {
      add
      {
        this.AddHandler(BrushEditor.DefaultTextBackgroundSettingsChangedEvent, (Delegate)value);
      }
      remove
      {
        this.RemoveHandler(BrushEditor.DefaultTextBackgroundSettingsChangedEvent, (Delegate)value);
      }
    }


    static ZusiMeterControl()
    {
      //Window.LeftProperty.AddOwner(typeof(ZusiMeterControl), (PropertyMetadata)new FrameworkPropertyMetadata((object)double.NaN, new PropertyChangedCallback(ZusiMeterControl.OnLeftChanged)));
      //Window.TopProperty.AddOwner(typeof(ZusiMeterControl), (PropertyMetadata)new FrameworkPropertyMetadata((object)double.NaN, new PropertyChangedCallback(ZusiMeterControl.OnTopChanged)));
      //Window.TopmostProperty.AddOwner(typeof(ZusiMeterControl), (PropertyMetadata)new FrameworkPropertyMetadata((object)false, new PropertyChangedCallback(ZusiMeterControl.OnTopMostChanged)));
    }

    //public ZusiMeterControl() // 8.8.6-osm.104
    public ZusiMeterControl() : this(false, null, false) // 8.8.6-osm.104
    { // 8.8.6-osm.104
    } // 8.8.6-osm.104

    // 8.8.6-osm.104: App-Modus - volle ZusiMeter-App (Reiter "ZusiMeterApp", siehe ZusiMeterAppControl)
    protected ZusiMeterControl(bool appModus, string startLayout, bool ohneRand) // 8.8.6-osm.104
    { // 8.8.6-osm.103
      ZusiMeterResources.AnwendungsRessourcenSicherstellen(); // ZusiMeterLib: ZusiMeterGaugesLib sucht ihre Farben in den Ressourcen der Anwendung
      this.AppModus = appModus; // 8.8.6-osm.104
      this._startLayout = startLayout; // 8.8.6-osm.104
      this._ohneRand = ohneRand; // 8.8.6-osm.104
      // Als Reiter im Hauptfenster entsteht das Steuerelement, bevor die Optionen geladen sind (options == null): // 8.8.6-osm.103
      // dann erst beim ersten Anzeigen aufbauen. Kopien fuer Vollbild/Rahmenlos werden wie bisher sofort aufgebaut. // 8.8.6-osm.103
      if (ZusiMeterHost.Current.EinstellungenGeladen) // ZusiMeterLib: statt ZusiStart.Data.DataManager.Instance.options != null
        this.Aufbauen(); // 8.8.6-osm.103
      else // 8.8.6-osm.103
        this.Loaded += new RoutedEventHandler(this.ZusiMeterControl_ErstesAnzeigen); // 8.8.6-osm.103
    } // 8.8.6-osm.103

    // 8.8.6-osm.103: verzoegerter Aufbau beim ersten Anzeigen des Reiters
    private void ZusiMeterControl_ErstesAnzeigen(object sender, RoutedEventArgs e) // 8.8.6-osm.103
    { // 8.8.6-osm.103
      if (this._aufgebaut) // 8.8.6-osm.103
        return; // 8.8.6-osm.103
      this.Aufbauen(); // 8.8.6-osm.103
      // der in Aufbauen() angemeldete Loaded-Handler laeuft fuer dieses Loaded nicht mehr mit // 8.8.6-osm.103
      if (this._aufgebaut) // 8.8.6-osm.103
        this.ZusiMeterControl_Loaded(this, e); // 8.8.6-osm.103
    } // 8.8.6-osm.103

    //public ZusiMeterControl() // 8.8.6-osm.103
    private void Aufbauen() // bisheriger Konstruktor // 8.8.6-osm.103
    {

      //if (ZusiStart.Data.DataManager.Instance.options.Show_ZusiMeter_Data) // 8.8.6-osm.103
      //if (ZusiStart.Data.DataManager.Instance.options?.Show_ZusiMeter_Data == true) // 8.8.6-osm.103 // 8.8.6-osm.104
      if (this.AppModus || ZusiMeterHost.Current.ZusiMeterEingeschaltet) // App-Modus unabhaengig von der Option // 8.8.6-osm.104 // ZusiMeterLib
      {
        this._aufgebaut = true; // 8.8.6-osm.103
        this.DataContext = this;

        //OptionItems = new ObservableCollection<string> { "First", "Second", "Third" };
        //if (Settings.Default.VintageBackground) // **HLI
        //  BackgroundSettings.SetVintageBackground(); // **HLI
        this._background = new LayoutBackground();
        this.OptionItems = new ObservableCollection<OptionItem>()
      {
        new OptionItem() { Key = "DoNotShowExamples", Text = "Zeige Beispiellayouts nicht an" },
        new OptionItem() { Key = "Modeframeless", Text = "Layoutanzeige immer ohne Rahmen/Kopfzeile, mit transparentem Hintergrund" },
        new OptionItem() { Key = "ShowNoMoveCloseIcons", Text = "Layoutanzeige ohne Rahmen: Verstecke Verschiebe- und Schließenicon" },
        new OptionItem() { Key = "EditorExtendedMode", Text = "Layouteditor: Erweiterungsmodus einschalten" },
      };
      if (ZusiMeterHost.Current.FensterAnpassbar) // ZusiMeterLib 8.0.4
        this.OptionItems.Add(new OptionItem() { Key = OptionFensterAnLayout, Text = "Beim Anzeigen Fenstergröße automatisch an Layout anpassen" }); // ZusiMeterLib 8.0.4
      this.OptionItems.Add(new OptionItem() { Key = OptionZurueckZurLayoutauswahl, Text = "Beim Layoutschließen zurück zur Layoutauswahl (sonst wird das Programm beendet)" }); // ZusiMeterLib 8.1.14
        this.ReadOptions();

        this.ObtainLayoutFiles();
        this.InitializeComponent();

        this._initialized = true;
        this._timerZusiMelderConf.AutoReset = false;
        this._timerZusiMelderConf.Elapsed += new ElapsedEventHandler(this.TimerZusiMelderConf_Elapsed);
        this._timerGracePeriod.AutoReset = false;
        this._timerGracePeriod.Elapsed += new ElapsedEventHandler(this.TimerGracePeriod_Elapsed);

        this.CommandBindings.Add(new CommandBinding((ICommand)ZusiMeterControl.CommandNewGraphicLayout, new ExecutedRoutedEventHandler(this.OnNewGraphicLayout)));
        this.CommandBindings.Add(new CommandBinding((ICommand)ZusiMeterControl.CommandNewTextLayout, new ExecutedRoutedEventHandler(this.OnNewTextLayout)));
        this.CommandBindings.Add(new CommandBinding((ICommand)ZusiMeterControl.CommandLoadLayoutEdit, new ExecutedRoutedEventHandler(this.OnLoadLayoutEdit), new CanExecuteRoutedEventHandler(this.OnCanLoadLayout)));
        this.CommandBindings.Add(new CommandBinding((ICommand)ZusiMeterControl.CommandOpenLayout, new ExecutedRoutedEventHandler(this.OnOpenLayout)));
        this.CommandBindings.Add(new CommandBinding((ICommand)ZusiMeterControl.CommandLoadLayout, new ExecutedRoutedEventHandler(this.OnLoadLayout), new CanExecuteRoutedEventHandler(this.OnCanLoadLayout)));
        this.CommandBindings.Add(new CommandBinding((ICommand)ZusiMeterControl.CommandLoadOtherLayout, new ExecutedRoutedEventHandler(this.OnLoadOtherLayout)));
        if (LayoutAktivierenMoeglich) // ZusiMeterLib 8.1.8
          ZusiMeterControl.CommandActivateLayout.Text = ZusiMeterHost.Current.LayoutAktivierenText; // ZusiMeterLib 8.1.8
        this.CommandBindings.Add(new CommandBinding((ICommand)ZusiMeterControl.CommandActivateLayout, new ExecutedRoutedEventHandler(this.OnActivateLayout), new CanExecuteRoutedEventHandler(this.OnCanLoadLayout))); // ZusiMeterLib 8.1.8
        this.CommandBindings.Add(new CommandBinding((ICommand)ZusiMeterControl.CommandAppHelper, new ExecutedRoutedEventHandler(this.OnAppHelper)));
        //this.CommandBindings.Add(new CommandBinding((ICommand)ZusiMeterControl.CommandPause, new ExecutedRoutedEventHandler(this.OnPause), (CanExecuteRoutedEventHandler)((s, e) => e.CanExecute = this.ZusiConnectionState == 2)));
        //this.CommandBindings.Add(new CommandBinding((ICommand)ZusiMeterControl.CommandTimejump, new ExecutedRoutedEventHandler(this.OnTimejump), (CanExecuteRoutedEventHandler)((s, e) => e.CanExecute = this.ZusiConnectionState == 2)));
        //this.CommandBindings.Add(new CommandBinding((ICommand)ZusiMeterControl.CommandTimelapse, new ExecutedRoutedEventHandler(this.OnTimelapse), (CanExecuteRoutedEventHandler)((s, e) => e.CanExecute = this.ZusiConnectionState == 2)));
        this.CommandBindings.Add(new CommandBinding((ICommand)ZusiMeterControl.CommandBack, new ExecutedRoutedEventHandler(this.OnBack), (CanExecuteRoutedEventHandler)((s, e) => e.CanExecute = !this.SelectLayout)));
        //this.CommandBindings.Add(new CommandBinding((ICommand)ZusiMeterControl.CommandExitApp, (ExecutedRoutedEventHandler)((s, e) => this.Close())));
        this.CommandBindings.Add(new CommandBinding((ICommand)ZusiMeterControl.CommandMinimizeApp, new ExecutedRoutedEventHandler(this.OnMinimize), new CanExecuteRoutedEventHandler(this.OnCanMinimize)));
        //this.CommandBindings.Add(new CommandBinding((ICommand)ZusiMeterControl.CommandSendToAutoStart, new ExecutedRoutedEventHandler(this.OnSendToAutoStart), new CanExecuteRoutedEventHandler(this.OnCanLoadLayout))); // 8.8.6-osm.104
        this.CommandBindings.Add(new CommandBinding((ICommand)ZusiMeterControl.CommandSendToAutoStart, new ExecutedRoutedEventHandler(this.OnSendToAutoStart), (CanExecuteRoutedEventHandler)((s, e) => { if (ZusiMeterHost.Current.AutostartMoeglich) this.OnCanLoadLayout(s, e); else e.CanExecute = false; }))); // ZusiMeterLib: ueber ZusiMeterHost; in ZusiStart nicht moeglich (der Eintrag wuerde ZusiStart statt ZusiMeter starten) // 8.8.6-osm.104
        this.CommandBindings.Add(new CommandBinding((ICommand)ZusiMeterControl.CommandFullScreen, new ExecutedRoutedEventHandler(this.OnFullScreen)));
        this.CommandBindings.Add(new CommandBinding((ICommand)ZusiMeterControl.CommandTracking, (ExecutedRoutedEventHandler)((s, e) => ZusiMeterHost.Current.TrackingFensterOeffnen()), (CanExecuteRoutedEventHandler)((s, e) => e.CanExecute = ZusiMeterHost.Current.TrackingMoeglich))); // ZusiMeterLib 8.0.9
        this.CommandBindings.Add(new CommandBinding((ICommand)ZusiMeterControl.CommandOpenIPConnConf, new ExecutedRoutedEventHandler(this.OnOpenIPConnConf)));
        this.CommandBindings.Add(new CommandBinding((ICommand)ZusiMeterControl.CommandEditFullScreen, new ExecutedRoutedEventHandler(this.OnEditFullScreen)));
        //this.CommandBindings.Add(new CommandBinding((ICommand)ZusiMeterControl.CommandQuit, (ExecutedRoutedEventHandler)((s, e) => this.Close())));
        this.CommandBindings.Add(new CommandBinding((ICommand)ZusiMeterControl.CommandAbout, new ExecutedRoutedEventHandler(this.OnAbout)));
        this.CommandBindings.Add(new CommandBinding((ICommand)ZusiMeterControl.CommandHelp, new ExecutedRoutedEventHandler(this.OnHelp)));
        this.CommandBindings.Add(new CommandBinding((ICommand)ZusiMeterControl.CommandExtDocu, new ExecutedRoutedEventHandler(this.OnExtDocu)));
        this.CommandBindings.Add(new CommandBinding((ICommand)ZusiMeterControl.CommandOptions, new ExecutedRoutedEventHandler(this.OnOptions)));
        this.AddHandler(GaugeEventsManager.RegisterGaugeEvent, (Delegate)new RoutedEventHandler(this.ZusiMeterControl_RegisterGauge));
        this.AddHandler(global::ZusiMeter.Controls.AbschnittControl.UmgeschaltetEvent, (Delegate)new RoutedEventHandler(this.Abschnitt_Umgeschaltet)); // ZusiMeterLib 8.0.5
        this.CommandBindings.Add(new CommandBinding((ICommand)ZusiMeterControl.CommandPause, new ExecutedRoutedEventHandler(this.OnPause)));
        this.CommandBindings.Add(new CommandBinding((ICommand)ZusiMeterControl.CommandTimejump, new ExecutedRoutedEventHandler(this.OnTimejump)));
        this.CommandBindings.Add(new CommandBinding((ICommand)ZusiMeterControl.CommandTimelapse, new ExecutedRoutedEventHandler(this.OnTimelapse)));


        //this.Closing += new CancelEventHandler(this.ZusiMeterControl_Closing);
        this.Loaded += new RoutedEventHandler(this.ZusiMeterControl_Loaded);
        this._beaconReceiver.BeaconSignalReceived += new BeaconSignalReceivedEventHandler(this.BeaconReceiver_BeaconSignalReceived);
        this.IsIPBoardSwitchVisible = this.ZusiConfiguration == ZusiConfigurationMode.Manual;
        this._willIPBoardSwitchVisible = this.IsIPBoardSwitchVisible;
      }
      else // 8.8.6-osm.103
      { // 8.8.6-osm.103
        this.Content = new TextBlock // 8.8.6-osm.103
        { // 8.8.6-osm.103
          Text = "ZusiMeter ist ausgeschaltet.\nEinschalten unter Optionen: \"Zugdaten beim Tracking anzeigen - ZusiMeter-Layout-Datei\", danach den Reiter erneut öffnen.", // 8.8.6-osm.103
          TextWrapping = TextWrapping.Wrap, // 8.8.6-osm.103
          Foreground = Brushes.White, // 8.8.6-osm.103
          Margin = new Thickness(12) // 8.8.6-osm.103
        }; // 8.8.6-osm.103
      } // 8.8.6-osm.103
    }

    private void ZusiMeterControl_Closing(object sender, CancelEventArgs e)
    {
      e.Cancel = !this.SavePropmt((string)null);
      Disposable.Dispose<BeaconReceiver>(ref this._beaconReceiver);
      //this.DisconnectFahrpult();
      Zusiaccess.CreateZUSIMenuEntry(Bezeichnertext: "ZusiMeter (Layoutauswahl)", Vatermenu: "SpTBXSubmenuItemKonfiguration", MenuIndex: 17);
      Zusiaccess.CreateZUSIMenuEntry(Bezeichnertext: "ZusiMeter (Letztes Layout)", Vatermenu: "SpTBXSubmenuItemKonfiguration", MenuIndex: 18, Params: _curentlayoutfile);
    }

    private void ZusiMeterControl_Loaded(object sender, RoutedEventArgs e)
    {
      if (this.AppModus) // 8.8.6-osm.104
      { // 8.8.6-osm.104
        if (this._aufgebaut && !this._geladen) // 8.8.6-osm.104
        { // 8.8.6-osm.104
          this._geladen = true; // 8.8.6-osm.104
          this.AppModusLaden(); // 8.8.6-osm.104
        } // 8.8.6-osm.104
        return; // 8.8.6-osm.104
      } // 8.8.6-osm.104
      //if (ZusiStart.Data.DataManager.Instance.options.Show_ZusiMeter_Data) // 8.8.6-osm.103
      if (ZusiMeterHost.Current.ZusiMeterEingeschaltet && !this._geladen) // 8.8.6-osm.103 // ZusiMeterLib
      {
        this._geladen = true; // 8.8.6-osm.103
        this.DataProcessor();
        ZusiMeterHost.Current.ControlAktiv(this); // ZusiMeterLib: statt ZusiStart.Data.DataManager.Instance.zusiMeterControl = this
        string[] commandLineArgs = Environment.GetCommandLineArgs();
        BackgroundSettings.ApplyUserSettings(Settings.Default.DefaultDialBackground, Settings.Default.DefaultTextBackground);
        this.ZusiConfiguration = ZusiConfigurationMode.LocalHost;
        this.CheckConfiguration();
        // ZusiMeterLib: Standardlayout ueber ZusiMeterHost statt ZusiStart-Optionen und festem Pfad neben der exe
        string Standard_Layoutfilename = ZusiMeterHost.Current.StandardLayoutDatei;
        if (string.IsNullOrEmpty(Standard_Layoutfilename) || !System.IO.File.Exists(Standard_Layoutfilename))
          Standard_Layoutfilename = ZusiMeterHost.Datei("ZusiMeterLayouts", "Zusimeter_Standard_Layout.zmlf");
        /*
        if (string.IsNullOrEmpty(ZusiStart.Data.DataManager.Instance.options.ZusiMeter_Standard_Layoutfile))
        {
          Standard_Layoutfilename = executablepath + "\\ZusiMeter\\ZusiMeterLayouts\\Zusimeter_Standard_Layout.zmlf";
          //Standard_Layoutfilename = "D:\\Development\\ZUSI-Tools\\_updated_sources\\_net8\\ZusiStart\\ZusiStart\\bin\\Debug\\net8.0-windows\\win-x64\\ZusiMeterLayouts\\Zusimeter_Standard_Layout.zmlf";
        }
        else
        {
          Standard_Layoutfilename = ZusiStart.Data.DataManager.Instance.options.ZusiMeter_Standard_Layoutfile;
          if (!System.IO.File.Exists(Standard_Layoutfilename))
          {
            Standard_Layoutfilename = executablepath + "\ZusiMeter\ZusiMeterLayouts\Zusimeter_Standard_Layout.zmlf";
          }
        }
        */
        //string filename = "D:\\Development\\ZUSI-Tools\\_updated_sources\\_net8\\ZusiStart\\ZusiStart\\bin\\Debug\\net8.0-windows\\win-x64\\ZusiMeterLayouts\\Example01.zmlf";
        this.Dispatcher.BeginInvoke(new Action<string>(s => this.LoadLayout(s)), DispatcherPriority.Loaded, (object)Standard_Layoutfilename);
        //LoadLayout2(Standard_Layoutfilename);
      }
    }

    // 8.8.6-osm.104: Start im App-Modus wie in der eigenstaendigen ZusiMeter-App (MainWindow_Loaded)
    // 8.8.6-osm.107: Hintergrundbild wie in der eigenstaendigen App (dort aus Themes/Generic.xaml, das in ZusiStart nicht eingebunden ist)
    private void HintergrundSetzen() // 8.8.6-osm.107
    { // 8.8.6-osm.107
      try // 8.8.6-osm.107
      { // 8.8.6-osm.107
        //string datei = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ZusiMeter", "images", "bkgnd.png"); // 8.8.6-osm.107
        string datei = "pack://application:,,,/ZusiMeterLib;component/images/bkgnd.png"; // ZusiMeterLib: Bild ist Ressource der Bibliothek
        var bild = new System.Windows.Media.Imaging.BitmapImage(); // 8.8.6-osm.107
        bild.BeginInit(); // 8.8.6-osm.107
        bild.CacheOption = System.Windows.Media.Imaging.BitmapCacheOption.OnLoad; // 8.8.6-osm.107
        bild.UriSource = new Uri(datei, UriKind.Absolute); // 8.8.6-osm.107
        bild.EndInit(); // 8.8.6-osm.107
        bild.Freeze(); // 8.8.6-osm.107
        var pinsel = new System.Windows.Media.ImageBrush(bild); // 8.8.6-osm.107
        pinsel.Freeze(); // 8.8.6-osm.107
        this.Resources["NewBackgroundBrush"] = pinsel; // 8.8.6-osm.107
      } // 8.8.6-osm.107
      catch (Exception ex) // 8.8.6-osm.107
      { // 8.8.6-osm.107
        ZusiMeterControl._log.Error("ZusiMeter: Hintergrundbild: " + ex.Message); // 8.8.6-osm.107
      } // 8.8.6-osm.107
    } // 8.8.6-osm.107

    private void AppModusLaden() // 8.8.6-osm.104
    { // 8.8.6-osm.104
      this.HintergrundSetzen(); // 8.8.6-osm.107
      this.DataProcessor(); // 8.8.6-osm.104
      BackgroundSettings.ApplyUserSettings(Settings.Default.DefaultDialBackground, Settings.Default.DefaultTextBackground); // 8.8.6-osm.104
      switch (this.ZusiConfiguration) // 8.8.6-osm.104
      { // 8.8.6-osm.104
        case ZusiConfigurationMode.AutoDetect: // 8.8.6-osm.104
          if (!this._beaconReceiver.IsListening) // 8.8.6-osm.104
            this._beaconReceiver.ReceiveAsync(); // 8.8.6-osm.104
          this._timerGracePeriod.Start(); // 8.8.6-osm.104
          break; // 8.8.6-osm.104
        case ZusiConfigurationMode.Manual: // 8.8.6-osm.104
          this._beaconReceiver.ShutDown(); // 8.8.6-osm.104
          this.CheckConfiguration(); // 8.8.6-osm.104
          break; // 8.8.6-osm.104
      } // 8.8.6-osm.104
      if (this._ohneRand) // 8.8.6-osm.104
        this.statusBar.Visibility = Visibility.Collapsed; // 8.8.6-osm.104
      if (!string.IsNullOrEmpty(this._startLayout)) // 8.8.6-osm.104
        // ZusiMeterLib 8.1.13: Start-Layout (Kommandozeile, Zusi-Menue) beachtet die Option "Layoutanzeige immer ohne Rahmen"
        this.Dispatcher.BeginInvoke(new Action<string>(s => { if (this._ohneRand) this.LoadLayout2(s); else this.LoadLayout(s); }), DispatcherPriority.Loaded, this._startLayout); // 8.8.6-osm.104, ZusiMeterLib 8.1.13
      else // 8.8.6-osm.104
      { // ZusiMeterLib 8.0.3
        this.ZurLayoutauswahl(); // 8.8.6-osm.104
        this.VerbindungOhneLayoutAufbauen(); // ZusiMeterLib 8.0.3
      } // ZusiMeterLib 8.0.3
      ZusiMeterControl._log.Info("ZusiMeter: App-Modus gestartet" + (this._ohneRand ? " (Fenster ohne Rand)" : "")); // 8.8.6-osm.104
    } // 8.8.6-osm.104

    // ZusiMeterLib 8.0.3: In der Layoutauswahl schon mit Zusi verbinden (ohne Anzeigen), damit der Verbindungspunkt
    // den Zustand zeigt - wie "Verbindung testen" in den Optionen. Der FahrpultClient versucht es weiter, bis Zusi laeuft.
    // Beim Laden eines Layouts wird die Verbindung mit den Werten des Layouts neu aufgebaut.
    private void VerbindungOhneLayoutAufbauen()
    {
      try
      {
        if (this.MissingConfiguration)
          return;
        this._gaugeIds.Clear();
        this._gaugeProgIds.Clear();
        this.DisconnectFahrpult();
        this.CreateFahrpult();
        this.ZusiConnectionState = 0;
        this.ConnectFahrpult();
      }
      catch (Exception ex)
      {
        ZusiMeterControl._log.Error("ZusiMeter: Verbindung in der Layoutauswahl: " + ex.Message);
      }
    }

    // 8.8.6-osm.104: Startseite mit Layoutauswahl anzeigen (wie OnBack der eigenstaendigen App)
    private void ZurLayoutauswahl() // 8.8.6-osm.104
    { // 8.8.6-osm.104
      this.SelectLayout = true; // 8.8.6-osm.104
      this.ShowMainMenu = true; // 8.8.6-osm.104
      this.ShowStatusBar = true; // 8.8.6-osm.104
      this.ShowNoMoveCloseIcons = IsOptionSet("ShowNoMoveCloseIcons"); // 8.8.6-osm.104
      this.startPage.Visibility = Visibility.Visible; // 8.8.6-osm.104
      this.editorPage.Visibility = Visibility.Collapsed; // 8.8.6-osm.104
      this.ClearLayout(); // 8.8.6-osm.104
      this._trackWindow = false; // 8.8.6-osm.104
      this.CheckConfiguration(); // 8.8.6-osm.104
      this.AnzeigeVerlassen(); // ZusiMeterLib 8.0.4, 8.0.9
    } // 8.8.6-osm.104

    // 8.8.6-osm.104: Layout in einem eigenen Fenster ohne Rand anzeigen (eigene Verbindung zu Zusi);
    // der Reiter kehrt zur Layoutauswahl zurueck. Verschieben mit der Maus, Schliessen mit Esc oder Kontextmenue.
    private void OhneRandOeffnen(string layoutFileName) // 8.8.6-osm.104
    { // 8.8.6-osm.104
      if (string.IsNullOrEmpty(layoutFileName) || !File.Exists(layoutFileName)) // 8.8.6-osm.104
        return; // 8.8.6-osm.104
      try // 8.8.6-osm.104
      { // 8.8.6-osm.104
        this.DisconnectFahrpult(); // 8.8.6-osm.104
        this.ZurLayoutauswahl(); // 8.8.6-osm.104
        ZusiMeterControl inhalt = new ZusiMeterAppControl(layoutFileName, true); // 8.8.6-osm.104
        inhalt.Background = Brushes.Transparent; // 8.8.6-osm.104
        Window fenster = new Window // 8.8.6-osm.104
        { // 8.8.6-osm.104
          Title = "ZusiMeter - " + Path.GetFileNameWithoutExtension(layoutFileName), // 8.8.6-osm.104
          WindowStyle = WindowStyle.None, // 8.8.6-osm.104
          AllowsTransparency = true, // 8.8.6-osm.104
          Background = Brushes.Transparent, // 8.8.6-osm.104
          ResizeMode = ResizeMode.NoResize, // 8.8.6-osm.104
          SizeToContent = SizeToContent.WidthAndHeight, // 8.8.6-osm.104
          WindowStartupLocation = WindowStartupLocation.CenterScreen, // 8.8.6-osm.104
          Topmost = true, // 8.8.6-osm.104
          Content = inhalt // 8.8.6-osm.104
        }; // 8.8.6-osm.104
        inhalt._ohneRandFenster = fenster; // 8.8.6-osm.104
        // ZusiMeterLib 8.1.13: gespeicherte Position (und Vordergrund) des Fensters ohne Rand uebernehmen
        FensterPosition position = ZusiMeterEinstellungen.Aktuell.FensterLesen(FensterOhneRandName);
        if (position.IsValid && PositionAufBildschirm(position.Left.Value, position.Top.Value))
        {
          fenster.WindowStartupLocation = WindowStartupLocation.Manual;
          fenster.Left = position.Left.Value;
          fenster.Top = position.Top.Value;
          fenster.Topmost = position.Topmost;
        }
        ContextMenu menue = new ContextMenu(); // 8.8.6-osm.104
        MenuItem vordergrund = new MenuItem { Header = "Immer im Vordergrund", IsCheckable = true, IsChecked = fenster.Topmost }; // 8.8.6-osm.104, ZusiMeterLib 8.1.13
        vordergrund.Click += (s, a) => fenster.Topmost = vordergrund.IsChecked; // 8.8.6-osm.104
        MenuItem schliessen = new MenuItem { Header = "Schließen (Esc)" }; // 8.8.6-osm.104
        schliessen.Click += (s, a) => fenster.Close(); // 8.8.6-osm.104
        menue.Items.Add(vordergrund); // 8.8.6-osm.104
        menue.Items.Add(schliessen); // 8.8.6-osm.104
        fenster.ContextMenu = menue; // 8.8.6-osm.104
        fenster.MouseLeftButtonDown += (s, a) => // 8.8.6-osm.104
        { // 8.8.6-osm.104
          try { fenster.DragMove(); } catch { } // 8.8.6-osm.104
        }; // 8.8.6-osm.104
        fenster.KeyDown += (s, a) => // 8.8.6-osm.104
        { // 8.8.6-osm.104
          if (a.Key == Key.Escape) // 8.8.6-osm.104
            fenster.Close(); // 8.8.6-osm.104
        }; // 8.8.6-osm.104
        // ZusiMeterLib 8.1.13: Verbindungsanzeige dieses Controls zeigt den Zustand der Verbindung des Fensters ohne Rand
        // (sonst bleibt der Verbindungspunkt grau, obwohl das Fenster ohne Rand verbunden ist)
        DependencyPropertyDescriptor verbindung = DependencyPropertyDescriptor.FromProperty(ZusiMeterControl.ZusiConnectionStateProperty, typeof(ZusiMeterControl));
        EventHandler verbindungGeaendert = (s, a) => this.ZusiConnectionState = inhalt.ZusiConnectionState;
        verbindung?.AddValueChanged(inhalt, verbindungGeaendert);
        // erst nach dem Zuruecksetzen durch DisconnectFahrpult (laeuft ueber den Dispatcher) uebernehmen
        this.Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() => { if (this._ohneRandOffen == fenster) this.ZusiConnectionState = inhalt.ZusiConnectionState; }));
        // ZusiMeterLib 8.1.13: Hauptfenster ausblenden, solange das Fenster ohne Rand offen ist (wie frueher in ZusiMeter);
        // nur wenn das Fenster diesem Control allein gehoert (eigenstaendige App, eigenes ZusiMeter-Fenster in ZusiStart), nicht als Reiter
        Window haupt = Window.GetWindow(this);
        bool hauptAusgeblendet = false;
        bool hauptGeschlossen = false;
        if (haupt != null && haupt != fenster && ZusiMeterHost.Current.FensterAnpassbarFuer(haupt))
        {
          hauptAusgeblendet = true;
          haupt.Closed += (s, a) => hauptGeschlossen = true;
        }
        fenster.Closed += (s, a) => // 8.8.6-osm.104
        { // ZusiMeterLib 8.1.13
          try
          {
            // Position speichern
            if (fenster.WindowState == WindowState.Normal && double.IsFinite(fenster.Left) && double.IsFinite(fenster.Top))
            {
              position.Left = fenster.Left;
              position.Top = fenster.Top;
              position.Topmost = fenster.Topmost;
              ZusiMeterEinstellungen.Aktuell.SpaeterSpeichern();
            }
          }
          catch (Exception ex)
          {
            ZusiMeterControl._log.Error("ZusiMeter: Position des Fensters ohne Rand speichern: " + ex.Message);
          }
          verbindung?.RemoveValueChanged(inhalt, verbindungGeaendert);
          inhalt.Beenden(); // 8.8.6-osm.104
          if (this._ohneRandOffen == fenster)
            this._ohneRandOffen = null;
          //if (hauptGeschlossen || Application.Current == null || Application.Current.Dispatcher.HasShutdownStarted) // ZusiMeterLib 8.1.16
          if (hauptGeschlossen || this._beendet || Application.Current == null || Application.Current.Dispatcher.HasShutdownStarted) // ZusiMeterLib 8.1.16: von Beenden() geschlossen - nichts wieder anzeigen oder verbinden
            return;
          // Hauptfenster wieder zeigen und in der Layoutauswahl wieder mit Zusi verbinden
          Action zurLayoutauswahl = () =>
          {
            //if (hauptGeschlossen || Application.Current == null || Application.Current.Dispatcher.HasShutdownStarted) // ZusiMeterLib 8.1.16
            if (hauptGeschlossen || this._beendet || Application.Current == null || Application.Current.Dispatcher.HasShutdownStarted) // ZusiMeterLib 8.1.16
              return;
            try
            {
              if (hauptAusgeblendet)
              {
                haupt.ContentRendered -= this.HauptfensterNachStartAusblenden;
                haupt.Show();
                haupt.Activate();
              }
              this.VerbindungOhneLayoutAufbauen();
            }
            catch (Exception ex)
            {
              ZusiMeterControl._log.Error("ZusiMeter: Hauptfenster wieder anzeigen: " + ex.Message);
            }
          };
          // ZusiMeterLib 8.1.14: Schliessen des Layouts beendet das Programm (bzw. schliesst das eigene ZusiMeter-Fenster in ZusiStart),
          // ausser die Option "Beim Layoutschliessen zurueck zur Layoutauswahl" ist gesetzt. Als Reiter (Hauptfenster nicht ausgeblendet)
          // geht es wie bisher zur Layoutauswahl zurueck.
          if (hauptAusgeblendet && !IsOptionSet(OptionZurueckZurLayoutauswahl))
          {
            this.Dispatcher.BeginInvoke(new Action(() =>
            {
              try
              {
                ZusiMeterControl._log.Info("ZusiMeter: Layout ohne Rand geschlossen - Programm wird beendet");
                haupt.Close();
              }
              catch (Exception ex)
              {
                ZusiMeterControl._log.Error("ZusiMeter: Hauptfenster schliessen: " + ex.Message);
              }
              zurLayoutauswahl(); // nur falls das Schliessen abgebrochen wurde (z.B. Rueckfrage)
            }));
            return;
          }
          zurLayoutauswahl();
        }; // ZusiMeterLib 8.1.13, 8.1.14
        this._ohneRandOffen = fenster; // ZusiMeterLib 8.1.13
        fenster.Show(); // 8.8.6-osm.104
        if (hauptAusgeblendet) // ZusiMeterLib 8.1.13
        {
          if (haupt.IsVisible)
            haupt.Hide();
          else // beim Programmstart mit Layout ist das Hauptfenster evtl. noch nicht angezeigt
            haupt.ContentRendered += this.HauptfensterNachStartAusblenden;
        }
      } // 8.8.6-osm.104
      catch (Exception ex) // 8.8.6-osm.104
      { // 8.8.6-osm.104
        ZusiMeterControl._log.Error("ZusiMeter: Fenster ohne Rand: " + ex); // 8.8.6-osm.104
      } // 8.8.6-osm.104
    } // 8.8.6-osm.104

    // ZusiMeterLib 8.1.13: Name der gespeicherten Position des Fensters ohne Rand (Abschnitt "Fenster" der Einstellungsdatei)
    public const string FensterOhneRandName = "OhneRand";
    // ZusiMeterLib 8.1.14: Option "Beim Layoutschliessen zurueck zur Layoutauswahl" (sonst beendet das Schliessen das Programm)
    public const string OptionZurueckZurLayoutauswahl = "BackToLayoutSelection";
    private Window _ohneRandOffen; // ZusiMeterLib 8.1.13: von diesem Control geoeffnetes Fenster ohne Rand
    private bool _beendet; // ZusiMeterLib 8.1.16: Beenden() wurde aufgerufen (Hauptfenster/ZusiMeter-Fenster wird geschlossen)

    // ZusiMeterLib 8.1.13: true, wenn die Position auf einem der Bildschirme liegt
    private static bool PositionAufBildschirm(double left, double top)
    {
      return double.IsFinite(left) && double.IsFinite(top)
        && left >= SystemParameters.VirtualScreenLeft && top >= SystemParameters.VirtualScreenTop
        && left <= SystemParameters.VirtualScreenLeft + SystemParameters.VirtualScreenWidth - 50
        && top <= SystemParameters.VirtualScreenTop + SystemParameters.VirtualScreenHeight - 50;
    }

    // ZusiMeterLib 8.1.13: Hauptfenster ausblenden, sobald es beim Programmstart zum ersten Mal angezeigt wurde
    private void HauptfensterNachStartAusblenden(object sender, EventArgs e)
    {
      Window haupt = sender as Window;
      if (haupt == null)
        return;
      haupt.ContentRendered -= this.HauptfensterNachStartAusblenden;
      if (this._ohneRandOffen != null && this._ohneRandOffen.IsVisible)
      {
        haupt.Hide();
        this._ohneRandOffen.Activate();
      }
    }

    // 8.8.6-osm.104: Verbindung und Datenverarbeitung beenden (Fenster ohne Rand geschlossen)
    public void Beenden() // 8.8.6-osm.104
    { // 8.8.6-osm.104
      this._beendet = true; // ZusiMeterLib 8.1.16
      // ZusiMeterLib 8.1.16: ein von diesem Control geoeffnetes Fenster ohne Rand mit schliessen (sonst bleibt es offen,
      // wenn das ausgeblendete Hauptfenster geschlossen wird, z.B. das ZusiMeter-Fenster von ZusiStart bei Zugende)
      try // ZusiMeterLib 8.1.16
      { // ZusiMeterLib 8.1.16
        Window ohneRand = this._ohneRandOffen; // ZusiMeterLib 8.1.16
        this._ohneRandOffen = null; // ZusiMeterLib 8.1.16
        if (ohneRand != null) // ZusiMeterLib 8.1.16
        { // ZusiMeterLib 8.1.16
          ZusiMeterControl._log.Info("ZusiMeter: Beenden - Fenster ohne Rand wird geschlossen"); // ZusiMeterLib 8.1.16
          ohneRand.Close(); // ZusiMeterLib 8.1.16
        } // ZusiMeterLib 8.1.16
      } // ZusiMeterLib 8.1.16
      catch (Exception ex) // ZusiMeterLib 8.1.16
      { // ZusiMeterLib 8.1.16
        ZusiMeterControl._log.Error("ZusiMeter: Beenden - Fenster ohne Rand schliessen: " + ex.Message); // ZusiMeterLib 8.1.16
      } // ZusiMeterLib 8.1.16
      try // 8.8.6-osm.104
      { // 8.8.6-osm.104
        this.DisconnectFahrpult(); // 8.8.6-osm.104
        this._beaconReceiver?.ShutDown(); // 8.8.6-osm.104
        this._dataCancellation = true; // 8.8.6-osm.104
        this._dataWakeUp.Set(); // 8.8.6-osm.104
      } // 8.8.6-osm.104
      catch (Exception ex) // 8.8.6-osm.104
      { // 8.8.6-osm.104
        ZusiMeterControl._log.Error("ZusiMeter: Beenden: " + ex.Message); // 8.8.6-osm.104
      } // 8.8.6-osm.104
    } // 8.8.6-osm.104

    // 8.8.6-osm.104: beim Beenden von ZusiStart nach ungespeicherten Aenderungen im Layout-Editor fragen
    public bool BeendenErlaubt() // 8.8.6-osm.104
    { // 8.8.6-osm.104
      if (!this.AppModus || !this._aufgebaut) // 8.8.6-osm.104
        return true; // 8.8.6-osm.104
      try // 8.8.6-osm.104
      { // 8.8.6-osm.104
        return this.SavePropmt((string)null); // 8.8.6-osm.104
      } // 8.8.6-osm.104
      catch (Exception ex) // 8.8.6-osm.104
      { // 8.8.6-osm.104
        ZusiMeterControl._log.Error("ZusiMeter: BeendenErlaubt: " + ex.Message); // 8.8.6-osm.104
        return true; // 8.8.6-osm.104
      } // 8.8.6-osm.104
    } // 8.8.6-osm.104

    // ZusiMeterLib 8.0.4: Option "Beim Anzeigen Fenstergroesse automatisch an Layout anpassen"
    public const string OptionFensterAnLayout = "FitWindowToLayout";
    private Size? _fenstergroesseVorAnpassung;
    private Size? _mindestgroesseVorAnpassung; // ZusiMeterLib 8.0.9
    private const double KleinsteFensterbreite = 120.0; // ZusiMeterLib 8.0.9: Mindestgroesse des Fensters bei der Anzeige
    private const double KleinsteFensterhoehe = 100.0; // ZusiMeterLib 8.0.9

    // ZusiMeterLib 8.0.4: Fenster an das angezeigte Layout anpassen (nur App-Modus, nur wenn die Anwendung es erlaubt).
    // Hoechstens so gross wie der Arbeitsbereich des Bildschirms; was dann nicht passt, ist ueber die Bildlaufleisten erreichbar.
    private void FensterAnLayoutAnpassen()
    {
      try
      {
        //if (!this.AppModus || this._ohneRand || !ZusiMeterHost.Current.FensterAnpassbar || !IsOptionSet(OptionFensterAnLayout)) // ZusiMeterLib 8.1.7
        if (!this.AppModus || this._ohneRand || !IsOptionSet(OptionFensterAnLayout)) // ZusiMeterLib 8.1.7
          return;
        Window fenster = Window.GetWindow(this);
        if (fenster == null || fenster.WindowState != WindowState.Normal)
          return;
        if (!ZusiMeterHost.Current.FensterAnpassbarFuer(fenster)) // ZusiMeterLib 8.1.7: die Anwendung entscheidet je Fenster
          return; // ZusiMeterLib 8.1.7
        if (this._fenstergroesseVorAnpassung == null)
          this._fenstergroesseVorAnpassung = new Size(fenster.ActualWidth, fenster.ActualHeight);
        // ZusiMeterLib 8.0.9: Mindestgroesse der Anwendung (fuer Layoutauswahl und Editor, z.B. 400x300 in ZusiMeter.exe)
        // waehrend der Anzeige herabsetzen - sonst bleibt das Fenster bei schmalen Layouts breiter als das Layout
        // und laesst sich auch von Hand nicht kleiner ziehen
        if (this._mindestgroesseVorAnpassung == null)
        {
          this._mindestgroesseVorAnpassung = new Size(fenster.MinWidth, fenster.MinHeight);
          fenster.MinWidth = Math.Min(fenster.MinWidth, KleinsteFensterbreite);
          fenster.MinHeight = Math.Min(fenster.MinHeight, KleinsteFensterhoehe);
        }
        // ZusiMeterLib 8.0.9: Groesse aus dem Layoutraster berechnen statt ueber SizeToContent. SizeToContent hing davon ab,
        // dass WPF das Layout schon fertig gemessen hatte - beim ersten Anzeigen nach einem neuen Build (langsamer Start)
        // war es das manchmal noch nicht, und das Fenster schrumpfte auf Menue und Statusleiste zusammen.
        fenster.SizeToContent = SizeToContent.Manual;
        this.Dispatcher.BeginInvoke(DispatcherPriority.ContextIdle, new Action(() => this.FenstergroesseBerechnen(fenster)));
      }
      catch (Exception ex)
      {
        ZusiMeterControl._log.Error("ZusiMeter: Fenster an Layout anpassen: " + ex.Message);
      }
    }

    // ZusiMeterLib 8.0.9: Fenstergroesse = Layoutraster (Spalten/Zeilen mal Zoom, eingeklappte Abschnitte mit Hoehe 0)
    // + Menue + Statusleiste (bei dieser Breite, ggf. umgebrochen) + Fensterrahmen; hoechstens der Arbeitsbereich.
    private void FenstergroesseBerechnen(Window fenster)
    {
      try
      {
        if (fenster == null || fenster.WindowState != WindowState.Normal || this.SelectLayout || this.ActualWidth <= 0)
          return;
        double zoom = this.Zoom > 0.0 ? this.Zoom : 1.0;
        double layoutBreite = this.layoutGrid.ColumnDefinitions.Sum(c => c.Width.IsAbsolute ? c.Width.Value : c.ActualWidth) * zoom;
        double layoutHoehe = this.layoutGrid.RowDefinitions.Sum(r => r.Height.IsAbsolute ? r.Height.Value : r.ActualHeight) * zoom;
        if (layoutBreite <= 0.0 || layoutHoehe <= 0.0)
          return;
        double rahmenBreite = Math.Max(0.0, fenster.ActualWidth - this.ActualWidth);
        double rahmenHoehe = Math.Max(0.0, fenster.ActualHeight - this.ActualHeight);
        Rect bereich = ArbeitsbereichDesFensters(fenster);
        double breite = Math.Min(layoutBreite + rahmenBreite, bereich.Width);
        double innen = Math.Max(0.0, breite - rahmenBreite);
        double menue = this.hauptMenue.Visibility == Visibility.Visible ? this.hauptMenue.ActualHeight : 0.0;
        double statusleiste = 0.0;
        if (this.statusBar.Visibility == Visibility.Visible)
        {
          this.statusBar.Measure(new Size(innen, double.PositiveInfinity));
          statusleiste = this.statusBar.DesiredSize.Height;
        }
        double hoehe = layoutHoehe + menue + statusleiste + rahmenHoehe;
        if (breite < layoutBreite + rahmenBreite) // zu breit fuer den Bildschirm: waagerechte Bildlaufleiste
          hoehe += SystemParameters.HorizontalScrollBarHeight;
        if (hoehe > bereich.Height) // zu hoch: senkrechte Bildlaufleiste neben dem Layout
        {
          hoehe = bereich.Height;
          breite = Math.Min(breite + SystemParameters.VerticalScrollBarWidth, bereich.Width);
        }
        fenster.Width = Math.Max(breite, fenster.MinWidth);
        fenster.Height = Math.Max(hoehe, fenster.MinHeight);
        if (fenster.Left + fenster.Width > bereich.Right)
          fenster.Left = Math.Max(bereich.Left, bereich.Right - fenster.Width);
        if (fenster.Top + fenster.Height > bereich.Bottom)
          fenster.Top = Math.Max(bereich.Top, bereich.Bottom - fenster.Height);
      }
      catch (Exception ex)
      {
        ZusiMeterControl._log.Error("ZusiMeter: Fenstergroesse berechnen: " + ex.Message);
      }
    }
    // ZusiMeterLib 8.0.4: Groesse vor der automatischen Anpassung wiederherstellen (zurueck zur Layoutauswahl,
    // und vor dem Speichern der Fenstergroesse beim Beenden der Anwendung)
    // ZusiMeterLib 8.0.9: beim Wechsel von der Anzeige zu Layoutauswahl oder Editor. Der Anzeigebereich wird ausgeblendet,
    // sonst behaelt er links die Breite des zuletzt angezeigten Layouts und schiebt die Layoutauswahl nach rechts.
    private void AnzeigeVerlassen()
    {
      this.anzeigeScroller.Visibility = Visibility.Collapsed;
      this.FenstergroesseZuruecksetzen();
    }

    public void FenstergroesseZuruecksetzen()
    {
      try
      {
        if (this._fenstergroesseVorAnpassung == null && this._mindestgroesseVorAnpassung == null)
          return;
        Size? groesse = this._fenstergroesseVorAnpassung;
        Size? mindest = this._mindestgroesseVorAnpassung;
        this._fenstergroesseVorAnpassung = null;
        this._mindestgroesseVorAnpassung = null;
        Window fenster = Window.GetWindow(this);
        if (fenster == null)
          return;
        fenster.SizeToContent = SizeToContent.Manual;
        if (groesse.HasValue && fenster.WindowState == WindowState.Normal)
        {
          fenster.Width = groesse.Value.Width;
          fenster.Height = groesse.Value.Height;
        }
        if (mindest.HasValue) // ZusiMeterLib 8.0.9: Mindestgroesse der Anwendung wiederherstellen
        {
          fenster.MinWidth = mindest.Value.Width;
          fenster.MinHeight = mindest.Value.Height;
        }
      }
      catch (Exception ex)
      {
        ZusiMeterControl._log.Error("ZusiMeter: Fenstergroesse zuruecksetzen: " + ex.Message);
      }
    }

    // Arbeitsbereich (ohne Taskleiste) des Bildschirms, auf dem das Fenster steht, in WPF-Einheiten
    private static Rect ArbeitsbereichDesFensters(Window fenster)
    {
      try
      {
        IntPtr hwnd = new System.Windows.Interop.WindowInteropHelper(fenster).Handle;
        IntPtr monitor = MonitorFromWindow(hwnd, 2 /* MONITOR_DEFAULTTONEAREST */);
        MONITORINFO info = new MONITORINFO { cbSize = System.Runtime.InteropServices.Marshal.SizeOf(typeof(MONITORINFO)) };
        if (monitor != IntPtr.Zero && GetMonitorInfo(monitor, ref info))
        {
          PresentationSource quelle = PresentationSource.FromVisual(fenster);
          System.Windows.Media.Matrix umrechnung = quelle?.CompositionTarget?.TransformFromDevice ?? System.Windows.Media.Matrix.Identity;
          Point obenLinks = umrechnung.Transform(new Point(info.rcWork.Left, info.rcWork.Top));
          Point untenRechts = umrechnung.Transform(new Point(info.rcWork.Right, info.rcWork.Bottom));
          return new Rect(obenLinks, untenRechts);
        }
      }
      catch
      {
      }
      return SystemParameters.WorkArea;
    }

    [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
    private struct RECT { public int Left, Top, Right, Bottom; }

    [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
    private struct MONITORINFO { public int cbSize; public RECT rcMonitor; public RECT rcWork; public int dwFlags; }

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern IntPtr MonitorFromWindow(IntPtr hwnd, int flags);

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern bool GetMonitorInfo(IntPtr monitor, ref MONITORINFO info);

    // ZusiMeterLib 8.0.1: zuletzt geladenes Layout (z.B. fuer den Eintrag "ZusiMeter (Letztes Layout)" im Zusi-Menue)
    public string AktuelleLayoutDatei => this._curentlayoutfile;

    // ZusiMeterLib 8.0.1: Eintraege im Zusi-Menue setzen, wie beim Schliessen der eigenstaendigen ZusiMeter-App
    public void ZusiMenueEintraegeSetzen()
    {
      try
      {
        Zusiaccess.CreateZUSIMenuEntry(Bezeichnertext: "ZusiMeter (Layoutauswahl)", Vatermenu: "SpTBXSubmenuItemKonfiguration", MenuIndex: 17);
        Zusiaccess.CreateZUSIMenuEntry(Bezeichnertext: "ZusiMeter (Letztes Layout)", Vatermenu: "SpTBXSubmenuItemKonfiguration", MenuIndex: 18, Params: this._curentlayoutfile);
      }
      catch (Exception ex)
      {
        ZusiMeterControl._log.Error("ZusiMeter: Zusi-Menue: " + ex.Message);
      }
    }

    // 8.8.6-osm.104: Pfad der ZusiMeter-Dokumentation (liegt in ZusiStart unter ZusiMeter\help)
    public static string DokuPfad() // 8.8.6-osm.104
    { // 8.8.6-osm.104
      string exeOrdner = Path.GetDirectoryName(Process.GetCurrentProcess().MainModule?.FileName) ?? ""; // 8.8.6-osm.104
      string[] kandidaten = // 8.8.6-osm.104
      { // 8.8.6-osm.104
        ZusiMeterHost.Datei("help", "ZusiMeter_Docu_Deutsch.pdf"), // ZusiMeterLib
        Path.Combine(exeOrdner, "ZusiMeter", "help", "ZusiMeter_Docu_Deutsch.pdf"), // 8.8.6-osm.104
        Path.Combine(exeOrdner, "help", "ZusiMeter_Docu_Deutsch.pdf"), // 8.8.6-osm.104
        Path.GetFullPath("help/ZusiMeter_Docu_Deutsch.pdf") // 8.8.6-osm.104
      }; // 8.8.6-osm.104
      foreach (string k in kandidaten) // 8.8.6-osm.104
        if (File.Exists(k)) // 8.8.6-osm.104
          return k; // 8.8.6-osm.104
      return kandidaten[0]; // 8.8.6-osm.104
    } // 8.8.6-osm.104

    private void ZusiMeterControl_RegisterGauge(object sender, RoutedEventArgs e)
    {
      e.Handled = true;
      if (this.SelectLayout || !(e.OriginalSource is IGauge originalSource))
        return;
      if (this._gauges.Contains(originalSource)) // Reiter erneut angezeigt: schon angemeldet // 8.8.6-osm.103
        return; // 8.8.6-osm.103
      this._gauges.Add(originalSource);
      if (this._fahrpult != null && this._trackWindow) // Layout war schon fertig und verbunden // 8.8.6-osm.103
        this.AnzeigenNachmeldenPlanen(); // 8.8.6-osm.103
      switch (originalSource)
      {
        case RailRunner railRunner:
          railRunner.VolumeChanged += (EventHandler)((s, a) =>
          {
            Settings.Default.RailRunnerVolume = ((RailRunner)s).Volume;
            Settings.Default.Save();
          });
          if (railRunner.Volume != 0.5)
            break;
          railRunner.Volume = Settings.Default.RailRunnerVolume;
          break;
        case DigitalNextStopGauge digitalNextStopGauge:
          digitalNextStopGauge.VolumeChanged += (EventHandler)((s, a) =>
          {
            Settings.Default.RailRunnerVolume = ((DigitalNextStopGauge)s).Volume;
            Settings.Default.Save();
          });
          break;
        case ComponentTueren componentTueren:
          componentTueren.DoorButton += new DoorButtonEventHandler(this.ComponentTueren_DoorButton);
          componentTueren.DoorSideSwitchPositionChanged += new DoorSideSwitchPositionChangedEventHandler(this.ComponentTueren_DoorSideSwitchPositionChanged);
          break;
      }
    }

    private void ComponentTueren_DoorButton(object sender, DoorButtonEventArgs e)
    {
      if (e.ButtonType == DoorButtonType.DoorRelease)
      {
        if (e.IsPressed)
          this._fahrpult?.SendKeyboardCommand(new KeyboardCommand(KbdAssignment.Türen, KbdAction.Down, KbdCommand.TuerenTasterDown));
        else
          this._fahrpult?.SendKeyboardCommand(new KeyboardCommand(KbdAssignment.Türen, KbdAction.Up, KbdCommand.TuerenTasterUp));
      }
      else
      {
        if (e.ButtonType != DoorButtonType.ForceClosing)
          return;
        if (e.IsPressed)
          this._fahrpult?.SendKeyboardCommand(new KeyboardCommand(KbdAssignment.Türen, KbdAction.Down, KbdCommand.TuerenZuDown));
        else
          this._fahrpult?.SendKeyboardCommand(new KeyboardCommand(KbdAssignment.Türen, KbdAction.Up, KbdCommand.TuerenZuUp));
      }
    }

    private void ComponentTueren_DoorSideSwitchPositionChanged(
      object sender,
      DoorSideSwitchPositionEventArg e)
    {
      if (this._fahrpult == null)
        return;
      int num = e.DesiredPosition - e.CurrentPosition;
      switch (num)
      {
        case -3:
          num = 1;
          break;
        case 0:
          return;
        case 3:
          num = -1;
          break;
      }
      for (int index = 0; index < Math.Abs(num); ++index)
      {
        this._fahrpult.SendKeyboardCommand(new KeyboardCommand(KbdAssignment.Türen, KbdAction.Down, num > 0 ? KbdCommand.TuerenReDown : KbdCommand.TuerenLiDown));
        this._fahrpult.SendKeyboardCommand(new KeyboardCommand(KbdAssignment.Türen, KbdAction.Up, num > 0 ? KbdCommand.TuerenReUp : KbdCommand.TuerenLiUp));
      }
    }

    private void Fahrpult_ClientConnected(object sender, ClientConnectedEventArgs e)
    {
      //this.Dispatcher.BeginInvoke((Delegate) ((v, i) =>  **HLI
      //{ **HLI
      //  this.ZusiConnectionState = e.ClientAccepted ? (e.NeededDataAccepted ? 2 : 1) : 0; **HLI
      //  this.ZusiConnectionString = "Zusi-Version " + v + "/[" + i + "]"; **HLI
      //}), (object) e.ZusiVersion, (object) e.ZusiConnectionInfo); **HLI
      this.Dispatcher.BeginInvoke(new Action<object, object>((v, i) => //**HLI
      { //**HLI
        this.ZusiConnectionState = e.ClientAccepted ? (e.NeededDataAccepted ? 2 : 1) : 0; //**HLI
        this._ersteDatenGemeldet = false; // 8.8.6-osm.103
        ZusiMeterControl._log.Info($"ZusiMeter: Fahrpult verbunden - Client akzeptiert {e.ClientAccepted}, Daten akzeptiert {e.NeededDataAccepted}, {v} [{i}]"); // 8.8.6-osm.103
        this.ZusiConnectionString = "Zusi-Version " + v + "/[" + i + "]"; //**HLI
      }), DispatcherPriority.Loaded, (object)e.ZusiVersion, (object)e.ZusiConnectionInfo); // **HLI
    }

    private void Fahrpult_FtdDataReceived(object sender, FtdDataReceivedEventArgs e)
    {
      if (!this._ersteDatenGemeldet) // 8.8.6-osm.103
      { // 8.8.6-osm.103
        this._ersteDatenGemeldet = true; // 8.8.6-osm.103
        ZusiMeterControl._log.Info($"ZusiMeter: erste Fuehrerstandsdaten empfangen, {this._gauges.Count} Anzeigen im Layout"); // 8.8.6-osm.103
      } // 8.8.6-osm.103
      this._dataQueue.Enqueue((EventArgs)e);
      this._dataWakeUp.Set();
    }

    private void Fahrpult_ProgDataReceived(object sender, ProgDataReceivedEventArgs e)
    {
      this._dataQueue.Enqueue((EventArgs)e);
      this._dataWakeUp.Set();
    }

    private void Fahrpult_Dump(object sender, DumpEventArgs e)
    {

      using (StreamWriter writer = new StreamWriter("dumpoutput.txt", true))
      {

        writer.AutoFlush = true; // Ensure AutoFlush is true so that output is written to the console immediately
        ZusiFahrpultLib.Miscellaneous.Utils.Dump(e.Data, writer, 5);
        //using (MemoryStream stream = new MemoryStream(e.Data))
        //{
        //  // Create a BinaryReader from the MemoryStream
        //  using (BinaryReader binaryReader = new BinaryReader(stream))
        //  {
        //    ZusiFahrpultLib.Miscellaneous.BinaryReaderEx.Dump(binaryReader, writer, 5, 5);

        //  }
        //}
      }
    }

    private void Fahrpult_Disconnected(object sender, EventArgs e)
    {
      ZusiMeterControl._log.Debug((object)"Fahrpult getrennt");
      // sender == null: Trennung durch DisconnectFahrpult() selbst; sonst hat Zusi die Verbindung beendet // 8.8.6-osm.103
      //if (sender != null) // 8.8.6-osm.103
      //  this.Dispatcher.BeginInvoke(new Action(this.WiederverbindenPlanen)); // 8.8.6-osm.103
      // kein eigenes Neuverbinden: der FahrpultClient (WaitLoopTime) verbindet selbst neu // 8.8.6-osm.103
      this.Dispatcher.BeginInvoke((() =>
      {
        this.ZusiConnectionState = 0;
        this.ZusiConnectionString = (string)null;
        do
          ;
        while (this._dataQueue.TryDequeue(out EventArgs _));
        this._gauges.ForEach((Action<IGauge>)(g => g.ResetValue()));
      }));
    }

    // 8.8.6-osm.103: Der FahrpultClient versucht es nach einer Trennung nicht erneut (z.B. wenn Zusi beim Starten
    // die erste Verbindung wieder schliesst) - deshalb nach kurzer Pause selbst neu verbinden.
    private void WiederverbindenPlanen() // 8.8.6-osm.103
    { // 8.8.6-osm.103
      if (this._wiederverbindenTimer == null) // 8.8.6-osm.103
      { // 8.8.6-osm.103
        this._wiederverbindenTimer = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromSeconds(5) }; // 8.8.6-osm.103
        this._wiederverbindenTimer.Tick += (s, a) => // 8.8.6-osm.103
        { // 8.8.6-osm.103
          this._wiederverbindenTimer.Stop(); // 8.8.6-osm.103
          if (this._fahrpult == null || this.ZusiConnectionState != 0) // 8.8.6-osm.103
            return; // 8.8.6-osm.103
          ZusiMeterControl._log.Info("ZusiMeter: Fahrpult wird neu verbunden"); // 8.8.6-osm.103
          this.ReconnectFahrpult(); // 8.8.6-osm.103
        }; // 8.8.6-osm.103
      } // 8.8.6-osm.103
      this._wiederverbindenTimer.Stop(); // 8.8.6-osm.103
      this._wiederverbindenTimer.Start(); // 8.8.6-osm.103
    } // 8.8.6-osm.103

    private void CbxIPBoard_Checked(object sender, RoutedEventArgs e)
    {
      bool? isChecked = ((ToggleButton)sender).IsChecked;
      bool flag = false;
      if (!(isChecked.GetValueOrDefault() == flag & isChecked.HasValue) || !this._mustReconnect)
        return;
      this.ReconnectFahrpult();
    }

    private void StatusBar_MouseRightButtonDown(object sender, MouseButtonEventArgs e)
    {
      if (!this.SelectLayout || (Keyboard.Modifiers & ModifierKeys.Control) != ModifierKeys.Control)
        return;
      this._timerGracePeriod.Stop();
      //this.cbxIPBoard.IsChecked = new bool?(false);
      this.IsZusiMelderConfVisible = true;
      this._timerZusiMelderConf.Start();
    }

    private void TimerGracePeriod_Elapsed(object sender, ElapsedEventArgs e)
    {
      this.Dispatcher.BeginInvoke((() => this.CheckConfiguration()));
    }

    private void TimerZusiMelderConf_Elapsed(object sender, ElapsedEventArgs e)
    {
      this.Dispatcher.BeginInvoke((() =>
      {
        this.IsZusiMelderConfVisible = false;
        this.IsIPBoardSwitchVisible = this._willIPBoardSwitchVisible;
      }));
    }

    private void ZusiMelderConf_MouseEnter(object sender, MouseEventArgs e)
    {
      this._timerZusiMelderConf.Stop();
    }

    private void ZusiMelderConf_MouseLeave(object sender, MouseEventArgs e)
    {
      this._timerZusiMelderConf.Start();
      //if (this.ZusiConfiguration == ZusiConfigurationMode.Manual)
      //    this.cbxIPBoard.IsChecked = true;
      //else
      //    this.cbxIPBoard.IsChecked = false;
    }

    private void OnAbout(object sender, ExecutedRoutedEventArgs e)
    {
      // 8.8.6-osm.104: einfacher Info-Text (der Dialog der eigenstaendigen App braucht deren Ressourcen)
      System.Windows.MessageBox.Show("ZusiMeter - Führerstandsanzeigen und Fahrpulte für Zusi 3\n\nCopyright © 2017-2024 Holger Maaß, Harold Linke" + (string.IsNullOrEmpty(ZusiMeterHost.Current.InfoText) ? "" : "\n\n" + ZusiMeterHost.Current.InfoText), "Über ZusiMeter", MessageBoxButton.OK, MessageBoxImage.Information); // 8.8.6-osm.104
      //AboutDlg aboutDlg = new AboutDlg();
      //aboutDlg.Owner = (Window)this;
      //aboutDlg.ShowDialog();
    }

    private void OnHelp(object sender, ExecutedRoutedEventArgs e)
    {
      HelpDlg helpDlg = new HelpDlg();
      helpDlg.ShowDialog();
    }

    private void OnExtDocu(object sender, ExecutedRoutedEventArgs e)
    {
      try
      {
        //string relativePath = "help/ZusiMeter_Docu_Deutsch.pdf"; // 8.8.6-osm.104
        //string absolutePath = Path.GetFullPath(relativePath); // 8.8.6-osm.104
        string absolutePath = DokuPfad(); // 8.8.6-osm.104
        Process.Start("cmd.exe", $"/c start \"\" \"{absolutePath}\"");
        //Process.Start(absolutePath);
      }
      catch (Exception ex)
      {
        int num = (int)System.Windows.MessageBox.Show(ex.ToString(), "Fehler beim Öffnen der Dokumentation", MessageBoxButton.OK);

      }
    }

    public static bool IsOptionSet(string option)
    {
      if (string.IsNullOrEmpty(option)) return false;
      //if (_selectedOptions.Contains(option)) return true; // 8.8.6-osm.104
      if (_selectedOptions != null && _selectedOptions.Contains(option)) return true; // 8.8.6-osm.104
      return false;
    }

    private void ReadOptions()
    {
      this.Host = Settings.Default.HostOrIP;
      this.Port = Settings.Default.Port;
      this.PrivateLayoutFolder = Settings.Default.PrivateLayoutFolder;

      if (string.IsNullOrEmpty(this.PrivateLayoutFolder) || !Directory.Exists(this.PrivateLayoutFolder)) // ZusiMeterLib 8.1.0
      {
        this.PrivateLayoutFolder = GetZusiMeterLayoutFileDir();
      }
      _currentlayoutfolder = this.PrivateLayoutFolder;


      this.ExampleLayoutFolder = Settings.Default.ExampleLayoutFolder;
      // ZusiMeterLib 8.1.0: die Einstellungen gelten fuer jeden Programmordner - einen nicht (mehr) vorhandenen Ordner nicht verwenden
      if (string.IsNullOrEmpty(this.ExampleLayoutFolder) || !Directory.Exists(this.ExampleLayoutFolder))
      {
        this.ExampleLayoutFolder = GetZusiMeterExampleFileDir();
      }
      _currentexamplelayoutfolder = this.ExampleLayoutFolder;

      _selectedOptions = Properties.Settings.Default.OptionListSelectedItems;

      if (IsOptionSet("NoMoveCloseIcons"))
      {

      }
    }

    private void OnOptions(object sender, ExecutedRoutedEventArgs e)
    {
      OptionsDlg optionsDlg = new OptionsDlg(this);
      //optionsDlg.Owner = Application.Current.MainWindow; // 8.8.6-osm.104
      optionsDlg.Owner = Window.GetWindow(this) ?? Application.Current.MainWindow; // 8.8.6-osm.104


      optionsDlg.OptionsListBox.SelectedValue = _selectedOptions;
      bool? result = optionsDlg.ShowDialog();
      if (result == true)
      {
        _selectedOptions = optionsDlg.OptionsListBox.SelectedValue;
        Properties.Settings.Default.OptionListSelectedItems = _selectedOptions;
        Properties.Settings.Default.Save();
        ReadOptions();
        DataManager.Instance.RefreshLayouts();
      }
    }

    private static void OnHostChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
      (d as ZusiMeterControl).OnHostChanged((string)e.NewValue);
    }

    private void OnHostChanged(string host)
    {
      if (!this._initialized)
        return;
      this.CheckConfiguration();
      Settings.Default.HostOrIP = host;
      Settings.Default.Save();
      this.DisconnectFahrpult();
      this._mustReconnect = true;
    }

    private static void OnLeftChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
      if (!(d is ZusiMeterControl ZusiMeterControl))
        return;
      ZusiMeterControl.OnLeftChanged((double)e.NewValue);
    }

    private void OnLeftChanged(double value)
    {
      if (!this._trackWindow)
        return;
      WindowPosition.Left = value;
    }

    private static void OnPortChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
      (d as ZusiMeterControl).OnPortChanged((int)e.NewValue);
    }

    private void OnPortChanged(int port)
    {
      if (!this._initialized)
        return;
      Settings.Default.Port = port;
      Settings.Default.Save();
      this.DisconnectFahrpult();
      this._mustReconnect = true;
    }

    private static void OnPrivateLayoutFolderChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
      (d as ZusiMeterControl).OnPrivateLayoutFolderChanged((string)e.NewValue);
    }

    private void OnPrivateLayoutFolderChanged(string PrivateLayoutFolder)
    {
      if (!this._initialized)
        return;
      Settings.Default.PrivateLayoutFolder = PrivateLayoutFolder;
      Settings.Default.Save();
      _currentlayoutfolder = PrivateLayoutFolder;
    }

    private static void OnExampleLayoutFolderChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
      (d as ZusiMeterControl).OnExampleLayoutFolderChanged((string)e.NewValue);
    }

    private void OnExampleLayoutFolderChanged(string ExampleLayoutFolder)
    {
      if (!this._initialized)
        return;
      // ZusiMeterLib 8.1.0: die Beispiellayouts der Anwendung nicht mit festem Pfad speichern (leer = Vorgabe),
      // sonst zeigt eine ZusiMeter.exe an anderem Ort auf die Beispiele der alten
      Settings.Default.ExampleLayoutFolder = IstStandardBeispielOrdner(ExampleLayoutFolder) ? "" : ExampleLayoutFolder;
      Settings.Default.Save();
      _currentexamplelayoutfolder = ExampleLayoutFolder;
    }


    // ZusiMeterLib 8.1.0
    private static bool IstStandardBeispielOrdner(string ordner)
    {
      if (string.IsNullOrEmpty(ordner))
        return true;
      try
      {
        string voll = Path.TrimEndingDirectorySeparator(Path.GetFullPath(ordner));
        string standard = Path.TrimEndingDirectorySeparator(Path.GetFullPath(ZusiMeterHost.Datei("ZusiMeterLayouts")));
        string exe = Path.GetDirectoryName(Process.GetCurrentProcess().MainModule?.FileName) ?? "";
        string zusiStart = Path.TrimEndingDirectorySeparator(Path.GetFullPath(Path.Combine(exe, "ZusiMeter", "ZusiMeterLayouts")));
        return string.Equals(voll, standard, StringComparison.OrdinalIgnoreCase) || string.Equals(voll, zusiStart, StringComparison.OrdinalIgnoreCase);
      }
      catch
      {
        return false;
      }
    }

    private static void OnTopChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
      if (!(d is ZusiMeterControl ZusiMeterControl))
        return;
      ZusiMeterControl.OnTopChanged((double)e.NewValue);
    }

    private void OnTopChanged(double value)
    {
      if (!this._trackWindow)
        return;
      WindowPosition.Top = value;
    }

    private static void OnTopMostChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
      (d as ZusiMeterControl).OnTopMostChanged((bool)e.NewValue);
    }

    private void OnTopMostChanged(bool value)
    {
      if (!this._trackWindow)
        return;
      WindowPosition.Topmost = value;
    }

    public static void OnZusiConfigurationChanged(
      DependencyObject d,
      DependencyPropertyChangedEventArgs e)
    {
      if (!(d is ZusiMeterControl ZusiMeterControl))
        return;
      ZusiMeterControl.OnZusiConfigurationChanged((ZusiConfigurationMode)e.NewValue);
    }

    public void OnZusiConfigurationChanged(ZusiConfigurationMode value)
    {
      Settings.Default.ZusiConfiguration = (int)value;
      Settings.Default.Save();
      this._willIPBoardSwitchVisible = this.SelectLayout && value == ZusiConfigurationMode.Manual;
      switch (value)
      {
        case ZusiConfigurationMode.LocalHost:
          this.MissingConfiguration = false;
          this._beaconReceiver.ShutDown();
          break;
        case ZusiConfigurationMode.AutoDetect:
          this.MissingConfiguration = false;
          if (!this._beaconReceiver.IsListening)
            this._beaconReceiver.ReceiveAsync();
          this._timerGracePeriod.Start();
          break;
        case ZusiConfigurationMode.Manual:
          this._beaconReceiver.ShutDown();
          this.CheckConfiguration();
          break;
      }
    }

    private void LvLayoutFiles_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
      if (e.AddedItems.Count <= 0)
        return;
      //this.startPage.preview?.ShowPreview((string) e.AddedItems[0]); **HLI
    }

    private void OnCanLoadLayout(object sender, CanExecuteRoutedEventArgs e)
    {
      e.CanExecute = this.startPage.lvLayoutFiles.SelectedItem != null;
    }

    private void OnLoadLayout(object sender, ExecutedRoutedEventArgs e)
    {
      //this.HideIPBoard();
      //this.Dispatcher.BeginInvoke((Delegate) (s => this.LoadLayout(s)), DispatcherPriority.Loaded, (object) (string) this.lvLayoutFiles.SelectedItem); **HLI
      this.Dispatcher.BeginInvoke(new Action<string>(s => this.LoadLayout(s)), DispatcherPriority.Loaded, (string)this.startPage.lvLayoutFiles.SelectedItem);
    }

    // ZusiMeterLib 8.1.8: gewaehltes Layout an die Anwendung geben (ZusiStart: wird Standardlayout fuer Zugstart und Reiter "ZusiMeter")
    private void OnActivateLayout(object sender, ExecutedRoutedEventArgs e)
    {
      string datei = (string)this.startPage.lvLayoutFiles.SelectedItem;
      if (string.IsNullOrEmpty(datei))
        return;
      try
      {
        ZusiMeterControl._log.Info($"ZusiMeter: Layout aktivieren '{datei}'");
        ZusiMeterHost.Current.LayoutAktivieren(datei);
      }
      catch (Exception ex)
      {
        ZusiMeterControl._log.Error("ZusiMeter: Layout aktivieren: " + ex.Message);
      }
    }

    // ZusiMeterLib 8.1.8: Anzeige-Modus - Standardlayout der Anwendung neu laden (z.B. nachdem ein anderes Layout aktiviert wurde).
    // Ist das Control noch nicht geladen, nimmt es das neue Layout beim ersten Anzeigen ohnehin.
    public void StandardLayoutNeuLaden()
    {
      if (this.AppModus || !this._geladen)
        return;
      string datei = ZusiMeterHost.Current.StandardLayoutDatei;
      if (string.IsNullOrEmpty(datei) || !System.IO.File.Exists(datei))
        datei = ZusiMeterHost.Datei("ZusiMeterLayouts", "Zusimeter_Standard_Layout.zmlf");
      ZusiMeterControl._log.Info($"ZusiMeter: Standardlayout neu laden '{datei}'");
      this.Dispatcher.BeginInvoke(new Action<string>(s => this.LoadLayout(s)), DispatcherPriority.Loaded, (object)datei);
    }

    private void OnLoadOtherLayout(object sender, ExecutedRoutedEventArgs e)
    {
      //this.HideIPBoard();
      //string path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Personal), "ZusiMeterLayouts");
      string path = Path.Combine(GetZusiMeterLayoutFileDir());
      if (!Directory.Exists(path))
        Directory.CreateDirectory(path);
      OpenFileDialog openFileDialog1 = new OpenFileDialog();
      openFileDialog1.DefaultExt = "zmlf";
      openFileDialog1.Filter = "ZusiMeter-Layoutdateien|*.zmlf|Alle Dateien|*.*";
      openFileDialog1.InitialDirectory = path;
      openFileDialog1.Multiselect = false;
      openFileDialog1.Title = "Layout laden";
      OpenFileDialog openFileDialog2 = openFileDialog1;
      bool? nullable = openFileDialog2.ShowDialog();
      bool flag = true;
      if (!(nullable.GetValueOrDefault() == flag & nullable.HasValue))
        return;
      this.LoadLayout(openFileDialog2.FileName);
    }

    private void OnAppHelper(object sender, ExecutedRoutedEventArgs e)
    {
      AppHelper.CanBringZusiToFront = !AppHelper.CanBringZusiToFront;
      //this.Title = AppHelper.CanBringZusiToFront ? ZusiMeterControl._defaultTitle : ZusiMeterControl._defaultTitle + " (*)";
    }

    private void OnBack(object sender, ExecutedRoutedEventArgs e)
    {
      // 8.8.6-osm.104: App-Modus - im Fenster ohne Rand schliessen, sonst zur Layoutauswahl
      if (this.AppModus) // 8.8.6-osm.104
      { // 8.8.6-osm.104
        if (this._ohneRandFenster != null) // 8.8.6-osm.104
        { // 8.8.6-osm.104
          this._ohneRandFenster.Close(); // 8.8.6-osm.104
          return; // 8.8.6-osm.104
        } // 8.8.6-osm.104
        if (!this.SavePropmt("Soll das aktuelle Layout schnell noch gespeichert werden?")) // 8.8.6-osm.104
          return; // 8.8.6-osm.104
        this.DisconnectFahrpult(); // 8.8.6-osm.104
        this.ZurLayoutauswahl(); // 8.8.6-osm.104
        this.VerbindungOhneLayoutAufbauen(); // ZusiMeterLib 8.0.3
        return; // 8.8.6-osm.104
      } // 8.8.6-osm.104
      //if (WindowStyle == WindowStyle.None)
      //{
      //  //Fullscreenmode was on
      //  LoadLayoutFrameless(false);
      //}
      //else
      //{
      //  if (!this.SavePropmt("Soll das aktuelle Layout schnell noch gespeichert werden?"))
      //    return;
      //  this.SelectLayout = true;
      //  this.ShowMainMenu = true;
      //  this.ShowStatusBar = true;
      //  this.ShowNoMoveCloseIcons = IsOptionSet("ShowNoMoveCloseIcons");
      //   this.startPage.Visibility = Visibility.Visible;
      //  this.editorPage.Visibility = Visibility.Collapsed;
      //  Task.Run((Action)(() =>
      //  {
      //    //this.DisconnectFahrpult();
      //    this.Dispatcher.Invoke((Action)(() => this.ClearLayout()));
      //  }));
      //  //this._willIPBoardSwitchVisible = this.IsIPBoardSwitchVisible = Settings.Default.ZusiConfiguration == 2;
      //  this._trackWindow = false;
      //  this.Topmost = false;
      //}
    }

    private void BeaconReceiver_BeaconSignalReceived(object sender, BeaconSignalReceivedEventArgs e)
    {
      string[] strArray = e.SignalData.Split('/');
      int result;
      if (strArray.Length != 2 || !(strArray[0] == "ZusiSim") || !int.TryParse(strArray[1], out result))
        return;
      e.RemoteEndPoint = new IPEndPoint(e.Source, result);
      e.IsValid = true;
      this.Dispatcher.Invoke((Action)(() =>
      {
        this._beaconDetected = true;
        if (this.ZusiConfiguration != ZusiConfigurationMode.AutoDetect)
          return;
        this.MissingConfiguration = false;
        if (this.AppModus && this.SelectLayout && this._fahrpult == null) // ZusiMeterLib 8.0.3: Zusi gefunden - in der Layoutauswahl gleich verbinden
          this.VerbindungOhneLayoutAufbauen(); // ZusiMeterLib 8.0.3
      }));
    }

    private void OnPause(object sender, ExecutedRoutedEventArgs e)
    {
      this._fahrpult.SendControlCommand(ControlCommand.Pause, (object)ControlCommandValue.Toggle);
      AppHelper.BringZusiToFront();
    }

    private void OnTimejump(object sender, ExecutedRoutedEventArgs e)
    {
      this._fahrpult.SendControlCommand(ControlCommand.TimeJump, (object)ControlCommandValue.Toggle);
      AppHelper.BringZusiToFront();
    }

    private void OnTimelapse(object sender, ExecutedRoutedEventArgs e)
    {
      this._fahrpult.SendControlCommand(ControlCommand.TimeLapse, (object)ControlCommandValue.Toggle);
      AppHelper.BringZusiToFront();
    }

    private void OnSendToAutoStart(object sender, ExecutedRoutedEventArgs e)
    {
      string msg = "Wollen Sie dieses Layout in ZUSI AutoStart eintragen?";

      switch (System.Windows.MessageBox.Show(msg, "Nachfrage", MessageBoxButton.YesNo))
      {
        case MessageBoxResult.Cancel:
          return;
        case MessageBoxResult.Yes:
          string? executablePath = Process.GetCurrentProcess().MainModule?.FileName;
          Zusiaccess.CreateZUSIAutoStartEntry(executablePath, (string)this.startPage.lvLayoutFiles.SelectedItem);

          return;

        case MessageBoxResult.No:
          return;
      }
    }

    private void LoadLayoutFrameless(bool fullscreen, bool editlayout = false, string layoutfilename = null)
    {
      if (fullscreen == false)
      {
        // Create a new instance of the original window
        var originalWindow = new ZusiMeterControl
        {
          //AllowsTransparency = false,
          //WindowStyle = WindowStyle.ToolWindow,
          //Background = Brushes.White, // or whatever the original background was
          //WindowState = WindowState.Normal,
          //ResizeMode = ResizeMode.NoResize,
          //SizeToContent = SizeToContent.WidthAndHeight
        };
        this.DisconnectFahrpult();

        // Show the new window
        //originalWindow.Show();
        if (_Windowbackground != null)
          originalWindow.Background = _Windowbackground;
        originalWindow.SelectLayout = true;
        originalWindow.ShowMainMenu = true;
        originalWindow.ShowStatusBar = true;
        originalWindow.ShowNoMoveCloseIcons = IsOptionSet("ShowNoMoveCloseIcons");
        originalWindow.startPage.Visibility = Visibility.Visible;
        originalWindow.editorPage.Visibility = Visibility.Collapsed;

        // Close the current full-screen window
        //this.Close();
      }
      else
      {
        _Windowbackground = Background;

        // Create a new window instance
        var fullScreenWindow = new ZusiMeterControl
        {
          // Enter fullscreen
          //ResizeMode = ResizeMode.NoResize,
          //WindowStyle = WindowStyle.None,
          //AllowsTransparency = true,
          //Background = Brushes.Transparent, // Set the background to transparent
          //SizeToContent = SizeToContent.WidthAndHeight
        };
        // Show the new window
        this.DisconnectFahrpult();
        if (layoutfilename != null)
        {
          _curentlayoutfile = layoutfilename;
        }

        if (editlayout == true)
        {
          fullScreenWindow.editorPage.Dispatcher.BeginInvoke(new Action(() =>
          {
            fullScreenWindow.editorPage.LoadLayout((string)_curentlayoutfile);
          }), DispatcherPriority.Loaded);
        }
        else
        {

          fullScreenWindow.LoadLayout2(_curentlayoutfile);
          fullScreenWindow.MouseDown += new MouseButtonEventHandler(Window_MouseDown);
        }

        // Maximize after setting position and size
        //fullScreenWindow.WindowState = WindowState.Maximized;

        //fullScreenWindow.Show();
        //fullScreenWindow.SelectLayout = false;
        //fullScreenWindow.ShowMainMenu = false;
        //fullScreenWindow.ShowStatusBar = false;
        //fullScreenWindow.ShowNoMoveCloseIcons = IsOptionSet("ShowNoMoveCloseIcons");
        //fullScreenWindow.startPage.Visibility = Visibility.Collapsed;
        //fullScreenWindow.editorPage.Visibility = Visibility.Collapsed;


        //SizeToContent = SizeToContent.WidthAndHeight;

        // Close the current window
        //this.Close();

      }
    }

    // ZusiMeterLib 8.0.9: Symbole oben im Fenster ohne Rand (wie in frueheren ZusiMeter-Versionen)
    private void Rectangle_MouseDown(object sender, MouseButtonEventArgs e)
    {
      if (e.ChangedButton != MouseButton.Left)
        return;
      e.Handled = true;
      try { Window.GetWindow(this)?.DragMove(); } catch { }
    }

    private void RandlosSchliessen_Click(object sender, RoutedEventArgs e) // ZusiMeterLib 8.0.9
    {
      Window.GetWindow(this)?.Close();
    }

    private void Window_MouseDown(object sender, MouseButtonEventArgs e)
    {
      //if (e.ChangedButton == MouseButton.Left)
      //{
      //  this.DragMove();
      //}
    }

    private void OnFullScreen(object sender, ExecutedRoutedEventArgs e)
    {
      // 8.8.6-osm.104: App-Modus - angezeigtes Layout im Fenster ohne Rand oeffnen
      if (this.AppModus) // 8.8.6-osm.104
      { // 8.8.6-osm.104
        if (this._ohneRandFenster != null) // 8.8.6-osm.104
          this._ohneRandFenster.Close(); // 8.8.6-osm.104
        else if (!this.SelectLayout && this.editorPage.Visibility != Visibility.Visible) // 8.8.6-osm.104
          this.OhneRandOeffnen(this._curentlayoutfile); // 8.8.6-osm.104
        return; // 8.8.6-osm.104
      } // 8.8.6-osm.104
      //if (this.WindowStyle == WindowStyle.None)
      //{
      //  this.LoadLayoutFrameless(false);
      //}
      //else
      //{
      //  this.LoadLayoutFrameless(true);

      //}
    }

    private void OnEditFullScreen(object sender, ExecutedRoutedEventArgs e)
    {
      //if (this.WindowStyle == WindowStyle.None)
      //{
      //  this.LoadLayoutFrameless(false);
      //  this.SelectLayout = false;
      //  this.ShowMainMenu = true;
      //  this.ShowStatusBar = true;
      //  this.startPage.Visibility = Visibility.Collapsed;
      //  this.editorPage.Visibility = Visibility.Visible;
      //}
      //else
      //{
      //  this.LoadLayoutFrameless(true,true);
      //  this.SelectLayout = false;
      //  this.ShowMainMenu = true;
      //  this.ShowStatusBar = true;
      //  this.startPage.Visibility = Visibility.Collapsed;
      //  this.editorPage.Visibility = Visibility.Visible;
      //}
    }


    private void ZusiMeterControl_SizeChanged(object sender, SizeChangedEventArgs e)
    {
      this.Width = SystemParameters.PrimaryScreenWidth;
      this.Height = SystemParameters.PrimaryScreenHeight;
    }


    private void OnOpenIPConnConf(object sender, ExecutedRoutedEventArgs e)
    {
      this._timerGracePeriod.Stop();
      //this.cbxIPBoard.IsChecked = new bool?(false);
      this.IsZusiMelderConfVisible = true;
      this._timerZusiMelderConf.Start();
      return;
    }

    public void OnCheckConnection(object sender, ExecutedRoutedEventArgs e)
    {
      try
      {

        this.DisconnectFahrpult();
        this.CreateFahrpult();

        if (Settings.Default.ZusiConfiguration == 2)
        {
          IPHostEntry entry = Dns.GetHostEntry(string.IsNullOrEmpty(this.Host) ? "localhost" : this.Host);
          //IEnumerable<IPAddress> ipv4s = entry.AddressList.Where(a => a.AddressFamily == AddressFamily.InterNetwork);
          //if (ipv4s.Any())
          //{

          //}
          //else
          //{

          //}
        }
        this.ConnectFahrpult();
        this._mustReconnect = false;
      }

      catch
      { }
    }

    private void OnCanMinimize(object sender, CanExecuteRoutedEventArgs e)
    {
      e.CanExecute = true; // this.WindowState != WindowState.Minimized;
    }

    public void OnDefinePrivateLayoutFolder(object sender, ExecutedRoutedEventArgs e)
    {
      try
      {
        Debug.Print("OnDefinePrivateLayoutFolder");
        System.Windows.Forms.FolderBrowserDialog fbd = new System.Windows.Forms.FolderBrowserDialog();
        //fbd.RootFolder = Environment.SpecialFolder.MyDocuments;
        fbd.ShowNewFolderButton = true;
        fbd.Description = "Privates Layoutverzeichnis auswählen";

        if (fbd.ShowDialog() == System.Windows.Forms.DialogResult.OK)
          PrivateLayoutFolder = fbd.SelectedPath;
      }

      catch
      { }
    }

    public void OnDefineExampleLayoutFolder(object sender, ExecutedRoutedEventArgs e)
    {
      try
      {
        Debug.Print("OnDefineExampleLayoutFolder");
        System.Windows.Forms.FolderBrowserDialog fbd = new System.Windows.Forms.FolderBrowserDialog();
        //fbd.RootFolder = Environment.SpecialFolder.MyDocuments;
        fbd.ShowNewFolderButton = true;
        fbd.Description = "Beispiellayoutverzeichnis auswählen";

        if (fbd.ShowDialog() == System.Windows.Forms.DialogResult.OK)
          ExampleLayoutFolder = fbd.SelectedPath;

      }

      catch
      { }
    }

    private void OnMinimize(object sender, ExecutedRoutedEventArgs e)
    {
      //this.WindowState = WindowState.Minimized;
    }

    private void LayoutItem_DoubleClick(object sender, MouseButtonEventArgs e)
    {
      ZusiMeterControl.CommandLoadLayout.Execute((object)null, (IInputElement)null);
    }

    private async void DataProcessor()
    {
      await Task.Run((Action)(() =>
      {
        while (!this._dataCancellation)
        {
          this._dataWakeUp.WaitOne();
          if (this._dataCancellation)
            break;
          this.Dispatcher.Invoke((Action)(() =>
          {
            EventArgs result;
            while (this._dataQueue.TryDequeue(out result))
            {
              FtdDataReceivedEventArgs f = result as FtdDataReceivedEventArgs;
              if (f != null)
              {
                this._gauges.ForEach((Action<IGauge>)(g => g.SetFtdData(f)));
              }
              else
              {
                ProgDataReceivedEventArgs p = result as ProgDataReceivedEventArgs;
                if (p != null)
                  this._gauges.ForEach((Action<IGauge>)(g => g.SetProgData(p)));
              }
            }
          }));
        }
      }));
    }

    public void ZusiMeter_DataProcessor(EventArgs result)
    {
      FtdDataReceivedEventArgs f = result as FtdDataReceivedEventArgs;
      if (f != null)
      {
        this._gauges.ForEach((Action<IGauge>)(g => g.SetFtdData(f)));
      }
      else
      {
        ProgDataReceivedEventArgs p = result as ProgDataReceivedEventArgs;
        if (p != null)
          this._gauges.ForEach((Action<IGauge>)(g => g.SetProgData(p)));
      }
    }

    //private void HideIPBoard() => this.cbxIPBoard.IsChecked = new bool?(false);

    private void LoadLayout(string layoutFileName)
    {
      if (this.AppModus && !this._ohneRand) // 8.8.6-osm.104
      { // 8.8.6-osm.104
        if (IsOptionSet("Modeframeless")) // 8.8.6-osm.104
          this.OhneRandOeffnen(layoutFileName); // 8.8.6-osm.104
        else // 8.8.6-osm.104
          this.LoadLayout2(layoutFileName); // 8.8.6-osm.104
        return; // 8.8.6-osm.104
      } // 8.8.6-osm.104
      if (IsOptionSet("Modeframeless")) // load layout in frameless mode
      {
        if (!DataManager.Instance.framelesswindow_already_loaded)
        {
          DataManager.Instance.framelesswindow_already_loaded = true;
          LoadLayoutFrameless(true, false, layoutFileName);
        }
      }
      else
      {
        this.LoadLayout2(layoutFileName);
      }
    }

    private void LoadLayout2(string layoutFileName)
    {
      this._willIPBoardSwitchVisible = this.IsIPBoardSwitchVisible = false;
      this.DisconnectFahrpult();
      this.SelectLayout = false;
      this.ShowMainMenu = false;
      this.ShowStatusBar = true;
      this.startPage.Visibility = Visibility.Collapsed;
      this.editorPage.Visibility = Visibility.Collapsed;
      this.anzeigeScroller.Visibility = Visibility.Visible; // ZusiMeterLib 8.0.9


      Visibility = Visibility.Visible;

      this._curentlayoutfile = layoutFileName;
      //if (!this.MissingConfiguration)
      //  this._beaconReceiver.ShutDown();
      this.ClearLayout();
      ZMLFile zmlFile = new ZMLFile(layoutFileName);
      zmlFile.ParseCompleted += (EventHandler)((s, e) =>
      {
        this.DisconnectFahrpult();
        this.CreateFahrpult();
        this.Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(() =>
        {
          //this._gaugeIds.Clear(); // 8.8.6-osm.103
          //this._gaugeProgIds.Clear(); // 8.8.6-osm.103
          //foreach (IGauge gauge in this._gauges) // 8.8.6-osm.103
          //{ // 8.8.6-osm.103
          //  if (gauge.FtdID != ZFtdID.None) // 8.8.6-osm.103
          //    this._gaugeIds.Add(gauge.FtdID); // 8.8.6-osm.103
          //  if (gauge.GetAdditionalIDs().Count<ZFtdID>() > 0) // 8.8.6-osm.103
          //  { // 8.8.6-osm.103
          //    foreach (ZFtdID additionalId in gauge.GetAdditionalIDs()) // 8.8.6-osm.103
          //      this._gaugeIds.Add(additionalId); // 8.8.6-osm.103
          //  } // 8.8.6-osm.103
          //  if (gauge.GetProgIDs().Count<ZProgID>() > 0) // 8.8.6-osm.103
          //  { // 8.8.6-osm.103
          //    foreach (ZProgID progId in gauge.GetProgIDs()) // 8.8.6-osm.103
          //      this._gaugeProgIds.Add(progId); // 8.8.6-osm.103
          //  } // 8.8.6-osm.103
          //} // 8.8.6-osm.103
          this.AnzeigenIdsSammeln(); // 8.8.6-osm.103
          this.ConnectFahrpult();
          this.AbschnitteAnwenden(); // ZusiMeterLib 8.0.5
          this.FensterAnLayoutAnpassen(); // ZusiMeterLib 8.0.4
          //if (WindowPosition.IsValid)
          //{
          //  this.Left = WindowPosition.Left;
          //  this.Top = WindowPosition.Top;
          //  this.Topmost = WindowPosition.Topmost;
          //  ZusiMeterControl._log.Debug((object)string.Format("window pos applied: {0} --> {1} | {2} --> {3} | {4} --> {5}", (object)WindowPosition.Left, (object)this.Left, (object)WindowPosition.Top, (object)this.Top, (object)WindowPosition.Topmost, (object)this.Topmost));
          //}
          //else
          //  ZusiMeterControl._log.Debug((object)"no window pos applied");
          this._trackWindow = true;
        }));
      });
      zmlFile.ParseDocument += (ZMLReadDocumentEventHandler)((s, e) =>
      {
        float version = XElementEx.GetAttrValue(e.Layout, (XName)"version", 0.0f);
        XElement x = e.Layout.Element((XName)"Background");
        if (x != null)
          this._background.Initialize(x);
        else
        {
          this._background.BackgroundMode = XElementEx.GetAttrValue(e.Layout, (XName)"displayMode", "").ToLower() == "text" ? BackgroundMode.Text : BackgroundMode.Burlwood;
          this._background.Design = ZusiMeterGaugesLib.Enumerations.GaugeDesign.Standard; // ZusiMeterLib 8.1.9
        }
        DesignManager.SetDesign(this.layoutGrid, this._background.Design); // ZusiMeterLib 8.1.9: Design der Instrumente
        if (this._background.BackgroundMode == BackgroundMode.Text)
        {
          this._colWidth = 75.0;
          this._rowHeight = 20.0;
          version = 1.1f;
        }
        else
        {
          this._colWidth = 50.0;
          this._rowHeight = 50.0;
        }
        this.Zoom = (double)XElementEx.GetAttrValue(e.Layout, (XName)"zoom", 1f);
        foreach (XElement element in e.Layout.Elements())
        {
          if (!(element.Name.LocalName == "Background"))
            this.InsertGauge(global::ZusiMeter.Controls.LayoutTemplateFactory.CreateTemplate(e.Namespace, element, version)); // ZusiMeterLib 8.0.5: auch Abschnitte
        }
      });
      zmlFile.Parse();
    }

    // 8.8.6-osm.103: benoetigte Werte aller angemeldeten Anzeigen sammeln (bisher direkt in LoadLayout2)
    private void AnzeigenIdsSammeln() // 8.8.6-osm.103
    { // 8.8.6-osm.103
      this._gaugeIds.Clear(); // 8.8.6-osm.103
      this._gaugeProgIds.Clear(); // 8.8.6-osm.103
      foreach (IGauge gauge in this._gauges) // 8.8.6-osm.103
      { // 8.8.6-osm.103
        if (gauge.FtdID != ZFtdID.None) // 8.8.6-osm.103
          this._gaugeIds.Add(gauge.FtdID); // 8.8.6-osm.103
        foreach (ZFtdID additionalId in gauge.GetAdditionalIDs()) // 8.8.6-osm.103
          this._gaugeIds.Add(additionalId); // 8.8.6-osm.103
        foreach (ZProgID progId in gauge.GetProgIDs()) // 8.8.6-osm.103
          this._gaugeProgIds.Add(progId); // 8.8.6-osm.103
      } // 8.8.6-osm.103
    } // 8.8.6-osm.103

    // 8.8.6-osm.103: Im Dock-Reiter melden sich die Anzeigen erst an, wenn der Reiter sichtbar wird - dann ist die
    // Verbindung zu Zusi schon mit den bis dahin bekannten Werten (oft keinen) aufgebaut. Kurz sammeln und neu anfordern.
    private void AnzeigenNachmeldenPlanen() // 8.8.6-osm.103
    { // 8.8.6-osm.103
      if (this._anzeigenTimer == null) // 8.8.6-osm.103
      { // 8.8.6-osm.103
        this._anzeigenTimer = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) }; // 8.8.6-osm.103
        this._anzeigenTimer.Tick += (s, a) => // 8.8.6-osm.103
        { // 8.8.6-osm.103
          this._anzeigenTimer.Stop(); // 8.8.6-osm.103
          List<ZFtdID> alteIds = this._gaugeIds.Distinct<ZFtdID>().OrderBy(i => i).ToList(); // 8.8.6-osm.103
          List<ZProgID> alteProgIds = this._gaugeProgIds.Distinct<ZProgID>().OrderBy(i => i).ToList(); // 8.8.6-osm.103
          this.AnzeigenIdsSammeln(); // 8.8.6-osm.103
          if (alteIds.SequenceEqual(this._gaugeIds.Distinct<ZFtdID>().OrderBy(i => i)) && alteProgIds.SequenceEqual(this._gaugeProgIds.Distinct<ZProgID>().OrderBy(i => i))) // 8.8.6-osm.103
            return; // 8.8.6-osm.103
          ZusiMeterControl._log.Info($"ZusiMeter: {this._gauges.Count} Anzeigen nachtraeglich angemeldet - Werte bei Zusi neu anfordern"); // 8.8.6-osm.103
          this.ReconnectFahrpult(); // 8.8.6-osm.103
        }; // 8.8.6-osm.103
      } // 8.8.6-osm.103
      this._anzeigenTimer.Stop(); // 8.8.6-osm.103
      this._anzeigenTimer.Start(); // 8.8.6-osm.103
    } // 8.8.6-osm.103

    private void ClearLayout()
    {
      this._gauges.Clear();
      this.layoutGrid.Children.Clear();
      this.layoutGrid.RowDefinitions.Clear();
      this.layoutGrid.ColumnDefinitions.Clear();
    }

    private void InsertGauge(IGaugeTemplate gt)
    {
      if (!(gt is DependencyObject))
        return;
      int column = gt.Column;
      int row = gt.Row;
      int sizeX = gt.SizeX;
      int sizeY = gt.SizeY;
      this.PrepareGrid(column, row, sizeX, sizeY);
      if (!(gt.GetGauge() is Control gauge))
        return;
      Grid.SetColumn((UIElement)gauge, column);
      Grid.SetColumnSpan((UIElement)gauge, sizeX);
      Grid.SetRow((UIElement)gauge, row);
      Grid.SetRowSpan((UIElement)gauge, sizeY);
      gauge.SetValue(OriginalZeileProperty, row); // ZusiMeterLib 8.1.3
      this.layoutGrid.Children.Add((UIElement)gauge);
      if (gauge is global::ZusiMeter.Controls.AbschnittControl abschnitt) // ZusiMeterLib 8.0.5: gemerkten Zustand wiederherstellen
      {
        bool? gemerkt = AbschnittZustaende.Lesen(AbschnittZustaende.Schluessel(this._curentlayoutfile, row, abschnitt.Titel));
        this._abschnitteLaden = true;
        try
        {
          if (gemerkt.HasValue)
            abschnitt.Eingeklappt = gemerkt.Value;
          abschnitt.Klappbar = true;
        }
        finally
        {
          this._abschnitteLaden = false;
        }
      }
    }

    // ZusiMeterLib 8.0.5: klappbare Abschnitte ------------------------------------------------
    private bool _abschnitteLaden;

    // Markiert Anzeigen, die nur wegen eines eingeklappten Abschnitts unsichtbar sind
    private static readonly DependencyProperty VonAbschnittVerstecktProperty = DependencyProperty.RegisterAttached(
      "VonAbschnittVersteckt", typeof(bool), typeof(ZusiMeterControl), new PropertyMetadata(false));

    private void Abschnitt_Umgeschaltet(object sender, RoutedEventArgs e)
    {
      e.Handled = true;
      if (this._abschnitteLaden || !(e.OriginalSource is global::ZusiMeter.Controls.AbschnittControl abschnitt) || !abschnitt.Klappbar)
        return;
      AbschnittZustaende.Schreiben(AbschnittZustaende.Schluessel(this._curentlayoutfile, OriginalZeile(abschnitt), abschnitt.Titel), abschnitt.Eingeklappt);
      this.AbschnitteAnwenden();
      this.FensterAnLayoutAnpassen();
    }

    /// <summary>
    /// ZusiMeterLib 8.1.3: Ein eingeklappter Abschnitt versteckt die Anzeigen, die in seinen Zeilen und innerhalb
    /// seiner Breite (Spalten der Kopfzeile) beginnen. Danach rueckt jede Spalte fuer sich nach oben: eine sichtbare
    /// Anzeige wandert um so viele Zeilen nach oben, wie in ihren Spalten oberhalb von ihr eingeklappt sind
    /// (bei mehreren Spalten um das Minimum, damit sie nichts ueberdeckt). Unten frei gewordene Zeilen bekommen
    /// die Hoehe 0, so dass das Fenster mitschrumpft. Die Positionen aus dem Layout bleiben in OriginalZeile.
    /// </summary>
    private void AbschnitteAnwenden()
    {
      try
      {
        int zeilen = this.layoutGrid.RowDefinitions.Count;
        int spalten = this.layoutGrid.ColumnDefinitions.Count;
        bool[,] eingeklappt = new bool[zeilen, spalten];
        // Reihenfolge von oben nach unten, damit ein Abschnitt in einem eingeklappten Abschnitt mit verschwindet
        foreach (global::ZusiMeter.Controls.AbschnittControl abschnitt in this.layoutGrid.Children.OfType<global::ZusiMeter.Controls.AbschnittControl>().OrderBy(a => OriginalZeile(a)).ThenBy(a => Grid.GetColumn(a)))
        {
          int kopf = OriginalZeile(abschnitt);
          int links = Grid.GetColumn(abschnitt);
          if (!abschnitt.Eingeklappt || (kopf < zeilen && links < spalten && eingeklappt[kopf, links]))
            continue;
          int rechts = Math.Min(spalten, links + Math.Max(1, Grid.GetColumnSpan(abschnitt)));
          for (int r = kopf + 1; r <= kopf + abschnitt.Zeilen && r < zeilen; ++r)
            for (int c = links; c < rechts; ++c)
              eingeklappt[r, c] = true;
        }
        // je Spalte: Anzahl eingeklappter Zeilen oberhalb von Zeile r
        int[,] wegDarueber = new int[zeilen + 1, spalten];
        for (int c = 0; c < spalten; ++c)
          for (int r = 0; r < zeilen; ++r)
            wegDarueber[r + 1, c] = wegDarueber[r, c] + (eingeklappt[r, c] ? 1 : 0);
        int unterkante = 0;
        foreach (UIElement element in this.layoutGrid.Children)
        {
          int oben = OriginalZeile(element);
          int links = Grid.GetColumn(element);
          bool verstecken = oben < zeilen && links < spalten && eingeklappt[oben, links];
          bool vonUnsVersteckt = (bool)element.GetValue(VonAbschnittVerstecktProperty);
          if (verstecken && !vonUnsVersteckt && element.Visibility == Visibility.Visible)
          {
            element.Visibility = Visibility.Hidden;
            element.SetValue(VonAbschnittVerstecktProperty, true);
          }
          else if (!verstecken && vonUnsVersteckt)
          {
            element.Visibility = Visibility.Visible;
            element.ClearValue(VonAbschnittVerstecktProperty);
          }
          int hoch = 0;
          if (!verstecken && oben <= zeilen && links < spalten)
          {
            int rechts = Math.Min(spalten, links + Math.Max(1, Grid.GetColumnSpan(element)));
            hoch = int.MaxValue;
            for (int c = links; c < rechts; ++c)
              hoch = Math.Min(hoch, wegDarueber[oben, c]);
          }
          Grid.SetRow(element, oben - hoch);
          if (element.Visibility == Visibility.Visible)
            unterkante = Math.Max(unterkante, oben - hoch + Math.Max(1, Grid.GetRowSpan(element)));
        }
        bool etwasEingeklappt = this.layoutGrid.Children.OfType<global::ZusiMeter.Controls.AbschnittControl>().Any(a => a.Eingeklappt);
        for (int r = 0; r < zeilen; ++r)
          this.layoutGrid.RowDefinitions[r].Height = new GridLength(etwasEingeklappt && r >= unterkante ? 0.0 : this._rowHeight);
      }
      catch (Exception ex)
      {
        ZusiMeterControl._log.Error("ZusiMeter: Abschnitte ein-/ausklappen: " + ex.Message);
      }
    }

    // ZusiMeterLib 8.1.3: Zeile aus dem Layout (Grid.Row kann durch eingeklappte Abschnitte kleiner sein)
    private static readonly DependencyProperty OriginalZeileProperty = DependencyProperty.RegisterAttached(
      "OriginalZeile", typeof(int), typeof(ZusiMeterControl), new PropertyMetadata(-1));

    private static int OriginalZeile(UIElement element)
    {
      int zeile = (int)element.GetValue(OriginalZeileProperty);
      return zeile >= 0 ? zeile : Grid.GetRow(element);
    }

    private void PrepareGrid(int col, int row, int sizeX, int sizeY)
    {
      int num1 = col + sizeX;
      GridLength gridLength1 = new GridLength(this._colWidth);
      while (this.layoutGrid.ColumnDefinitions.Count < num1)
        this.layoutGrid.ColumnDefinitions.Add(new ColumnDefinition()
        {
          Width = gridLength1
        });
      int num2 = row + sizeY;
      GridLength gridLength2 = new GridLength(this._rowHeight);
      while (this.layoutGrid.RowDefinitions.Count < num2)
        this.layoutGrid.RowDefinitions.Add(new RowDefinition()
        {
          Height = gridLength2
        });
    }

    private void ObtainLayoutFiles()
    {
      //string path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Personal), "ZusiMeterLayouts");
      string path = _currentexamplelayoutfolder;

      if (!Directory.Exists(path))
        return;
      foreach (string enumerateFile in Directory.EnumerateFiles(path, "*.zmlf", SearchOption.TopDirectoryOnly))
      {
        if (!enumerateFile.Contains<char>('~'))
          this._layoutFiles.Add(enumerateFile);
      }

      path = _currentlayoutfolder; //Path.Combine(GetZusiMeterLayoutFileDir());

      if (!Directory.Exists(path))
        return;
      foreach (string enumerateFile in Directory.EnumerateFiles(path, "*.zmlf", SearchOption.TopDirectoryOnly))
      {
        if (!enumerateFile.Contains<char>('~'))
          this._layoutFiles.Add(enumerateFile);
      }
    }


    private void ConnectFahrpult()
    {
      if (ZusiConnectionState == 2)
      {
        return;
      }

      switch (this.ZusiConfiguration)
      {
        case ZusiConfigurationMode.LocalHost:
          this._fahrpult.Autodetect = false; // ZusiMeterLib 8.0.2: wieder aktiv wie in der eigenstaendigen App (Zusi im Netz per Beacon finden)
          break;
        case ZusiConfigurationMode.AutoDetect:
          this._fahrpult.Autodetect = true; // ZusiMeterLib 8.0.2: wieder aktiv wie in der eigenstaendigen App (Zusi im Netz per Beacon finden)
          break;
        case ZusiConfigurationMode.Manual:
          this._fahrpult.Autodetect = false; // ZusiMeterLib 8.0.2: wieder aktiv wie in der eigenstaendigen App (Zusi im Netz per Beacon finden)
          break;
      }

      ZusiMeterControl._log.Info($"ZusiMeter: verbinde Fahrpult - Layout '{this._curentlayoutfile}', {this._gauges.Count} Anzeigen, {this._gaugeIds.Distinct<ZFtdID>().Count()} Fuehrerstandswerte, {this._gaugeProgIds.Distinct<ZProgID>().Count()} Programmwerte"); // 8.8.6-osm.103
      this._fahrpult.SetNeededData(this._gaugeIds.Distinct<ZFtdID>());
      this._fahrpult.SetNeededData(this._gaugeProgIds.Distinct<ZProgID>());
      if (Settings.Default.ZusiConfiguration == 0)
        this._fahrpult.OpenAsync();
      else if (this.Port <= 0)
        this._fahrpult.OpenAsync(this.Host);
      else
        this._fahrpult.OpenAsync(this.Host, this.Port);
    }

    private void CreateFahrpult()
    {
      if (this._fahrpult == null)
      {
        this._fahrpult = new FahrpultClient(ParsingMode.Internal, AsmInfo.Product, VersionEx.ToString(AsmInfo.Version, "%M.%m.%b"))
        {
          LogSocketExceptions = true,
          WaitLoopTime = 4000
        };
        this._fahrpult.ClientConnected += new ClientConnectedEventHandler(this.Fahrpult_ClientConnected);
        this._fahrpult.Disconnected += new EventHandler(this.Fahrpult_Disconnected);
        this._fahrpult.FtdDataReceived += new FtdDataReceivedEventHandler(this.Fahrpult_FtdDataReceived);
        this._fahrpult.ProgDataReceived += new ProgDataReceivedEventHandler(this.Fahrpult_ProgDataReceived);
        if (_generateFahrpultDump == true)
        {
          this._fahrpult.Dump += new DumpEventHandler(this.Fahrpult_Dump);
        }

      }
    }

    private void DisconnectFahrpult()
    {
      if (this._fahrpult == null)
        return;
      this._fahrpult.ClientConnected -= new ClientConnectedEventHandler(this.Fahrpult_ClientConnected);
      this._fahrpult.Disconnected -= new EventHandler(this.Fahrpult_Disconnected);
      this._fahrpult.FtdDataReceived -= new FtdDataReceivedEventHandler(this.Fahrpult_FtdDataReceived);
      this._fahrpult.ProgDataReceived -= new ProgDataReceivedEventHandler(this.Fahrpult_ProgDataReceived);
      if (_generateFahrpultDump == true)
      {
        this._fahrpult.Dump -= new DumpEventHandler(this.Fahrpult_Dump);
      }
      try
      {
        this._fahrpult.Dispose();
      }
      catch
      {
      }
      finally
      {
        this._fahrpult = (FahrpultClient)null;
        this.Fahrpult_Disconnected((object)null, EventArgs.Empty);
      }
    }

    private void ReconnectFahrpult()
    {
      try
      {
        this.DisconnectFahrpult();
        this.CreateFahrpult();
        this.ZusiConnectionState = 0; // sonst bricht ConnectFahrpult ab (Zuruecksetzen in Fahrpult_Disconnected erfolgt erst spaeter) // 8.8.6-osm.103
        this.ConnectFahrpult();
        this._mustReconnect = false;
      }
      catch (Exception ex)
      {
        ZusiMeterControl._log.Error("ZusiMeter: ReconnectFahrpult: " + ex.Message); // 8.8.6-osm.103
      }
    }

    private void CheckConfiguration()
    {
      switch (this.ZusiConfiguration)
      {
        case ZusiConfigurationMode.LocalHost:
          this.MissingConfiguration = false;
          break;
        case ZusiConfigurationMode.AutoDetect:
          this.MissingConfiguration = this.SelectLayout && !this._beaconDetected;
          break;
        case ZusiConfigurationMode.Manual:
          this.MissingConfiguration = this.SelectLayout && string.IsNullOrEmpty(this.Host);
          break;
      }
    }
    // Konfigurator functions
    private void ZusiMeterControl_DefaultDialBackgroundSettingsChanged(object sender, RoutedEventArgs e)
    {
      Settings.Default.DefaultDialBackground = BackgroundSettings.DefaultDialBackground; // ZusiMeterLib 8.1.0: JSON-Einstellungen
      Settings.Default.Save();
    }

    private void ZusiMeterControl_DefaultTextBackgroundSettingsChanged(object sender, RoutedEventArgs e)
    {
      Settings.Default.DefaultTextBackground = BackgroundSettings.DefaultTextBackground; // ZusiMeterLib 8.1.0: JSON-Einstellungen
      Settings.Default.Save();
    }

    private void OnWillNewLayout(object sender, ExecutedRoutedEventArgs e)
    {
      if (!this.SavePropmt((string)null))
        return;
      this.SelectLayout = true;
      this.ShowMainMenu = true;
      this.ShowStatusBar = true;
      this.editorPage.Visibility = Visibility.Collapsed;
      this.startPage.Visibility = Visibility.Visible;
      this.AnzeigeVerlassen(); // ZusiMeterLib 8.0.9: Layoutauswahl/Editor wieder in der Groesse des Anwenders
    }

    private void OnNewGraphicLayout(object sender, ExecutedRoutedEventArgs e)
    {
      if (!this.SavePropmt("Soll das aktuelle Layout schnell noch gespeichert werden?"))
        return;
      this.SelectLayout = false;
      this.ShowMainMenu = true;
      this.ShowStatusBar = true;
      this.startPage.Visibility = Visibility.Collapsed;
      this.editorPage.Visibility = Visibility.Visible;
      this.AnzeigeVerlassen(); // ZusiMeterLib 8.0.9: Layoutauswahl/Editor wieder in der Groesse des Anwenders
      this.editorPage.Dispatcher.BeginInvoke(new Action(() => this.editorPage.NewLayout(false)), DispatcherPriority.Loaded);
    }

    private void OnNewTextLayout(object sender, ExecutedRoutedEventArgs e)
    {
      if (!this.SavePropmt("Soll das aktuelle Layout schnell noch gespeichert werden?"))
        return;
      this.SelectLayout = false;
      this.ShowMainMenu = true;
      this.ShowStatusBar = true;
      this.startPage.Visibility = Visibility.Collapsed;
      this.editorPage.Visibility = Visibility.Visible;
      this.AnzeigeVerlassen(); // ZusiMeterLib 8.0.9: Layoutauswahl/Editor wieder in der Groesse des Anwenders
      this.editorPage.Dispatcher.BeginInvoke(new Action(() => this.editorPage.NewLayout(true)), DispatcherPriority.Loaded);
    }

    private void OnLoadLayoutEdit(object sender, ExecutedRoutedEventArgs e)
    {
      if (!this.SavePropmt("Soll das aktuelle Layout schnell noch gespeichert werden?"))
        return;
      this.SelectLayout = false;
      this.ShowMainMenu = true;
      this.ShowStatusBar = true;
      this.startPage.Visibility = Visibility.Collapsed;
      this.editorPage.Visibility = Visibility.Visible;
      this.AnzeigeVerlassen(); // ZusiMeterLib 8.0.9: Layoutauswahl/Editor wieder in der Groesse des Anwenders
      this._curentlayoutfile = (string)this.startPage.lvLayoutFiles.SelectedItem;
      //this.editorPage.Dispatcher.BeginInvoke((Delegate) (s => this.editorPage.LoadLayout(s)), DispatcherPriority.Loaded, (object) (string) this.startPage.lvLayoutFiles.SelectedItem);
      this.editorPage.Dispatcher.BeginInvoke(new Action(() =>
      {
        this.editorPage.LoadLayout((string)this.startPage.lvLayoutFiles.SelectedItem);
      }), DispatcherPriority.Loaded);
    }

    private void OnOpenLayout(object sender, ExecutedRoutedEventArgs e)
    {
      if (!this.SavePropmt((string)null))
        return;
      //string path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Personal), "ZusiMeterLayouts");
      string path = GetZusiMeterLayoutFileDir();
      if (!Directory.Exists(path))
        Directory.CreateDirectory(path);
      OpenFileDialog openFileDialog1 = new OpenFileDialog();
      openFileDialog1.DefaultExt = "zmlf";
      openFileDialog1.Filter = "ZusiMeter-Layoutdateien|*.zmlf|Alle Dateien|*.*";
      openFileDialog1.InitialDirectory = path;
      openFileDialog1.Multiselect = false;
      openFileDialog1.Title = "Layout öffnen";
      OpenFileDialog openFileDialog2 = openFileDialog1;
      bool? nullable = openFileDialog2.ShowDialog();
      bool flag = true;
      if (!(nullable.GetValueOrDefault() == flag & nullable.HasValue))
        return;
      this.SelectLayout = false;
      this.ShowMainMenu = true;
      this.startPage.Visibility = Visibility.Collapsed;
      this.editorPage.Visibility = Visibility.Visible;
      this.AnzeigeVerlassen(); // ZusiMeterLib 8.0.9: Layoutauswahl/Editor wieder in der Groesse des Anwenders
      //this.editorPage.Dispatcher.BeginInvoke((Delegate) (s => this.editorPage.LoadLayout(s)), DispatcherPriority.Loaded, (object) openFileDialog2.FileName);
      this.editorPage.Dispatcher.BeginInvoke(new Action<string>(s =>
      {
        this.editorPage.LoadLayout(s);
      }), DispatcherPriority.Loaded, openFileDialog2.FileName);
    }

    private void OnCanBackToLayout(object sender, CanExecuteRoutedEventArgs e)
    {
      e.CanExecute = DataManager.Instance.HasLayout;
    }

    private void OnBackToLayout(object sender, ExecutedRoutedEventArgs e)
    {
      //if (WindowStyle == WindowStyle.None)
      //{
      //  //Fullscreenmode was on
      //  LoadLayoutFrameless(false);
      //}
      //else
      //{
      //  this.SelectLayout = true;
      //  this.ShowMainMenu = true;
      //  DataManager.Instance.SelectLayoutFile(DataManager.Instance.LayoutFileName);
      //  this.startPage.Visibility = Visibility.Collapsed;
      //  this.editorPage.Visibility = Visibility.Visible;
      //}
    }

    private bool SavePropmt(string msg)
    {
      if (DataManager.Instance.IsLayoutDirty)
      {
        if (this.editorPage.placeholder.HasGauges)
        {
          if (string.IsNullOrEmpty(msg))
            msg = ZusiMeterControl._defaultSavePrompt;
          switch (System.Windows.MessageBox.Show(msg, "Nachfrage", MessageBoxButton.YesNoCancel))
          {
            case MessageBoxResult.Cancel:
              return false;
            case MessageBoxResult.Yes:
              if (!this.editorPage.SaveLayout())
                return false;
              break;
            case MessageBoxResult.No:
              DataManager.Instance.IsLayoutDirty = false;
              break;
          }
        }
        else
        {
          string layoutFileName = DataManager.Instance.LayoutFileName;
          if (!string.IsNullOrEmpty(layoutFileName) && File.Exists(layoutFileName))
          {
            msg = ZusiMeterControl._defaultSavePrompt2;
            switch (System.Windows.MessageBox.Show(msg, "Nachfrage", MessageBoxButton.YesNoCancel))
            {
              case MessageBoxResult.Cancel:
                return false;
              case MessageBoxResult.Yes:
                try
                {
                  File.Delete(layoutFileName);
                  break;
                }
                catch
                {
                  break;
                }
              case MessageBoxResult.No:
                DataManager.Instance.IsLayoutDirty = false;
                break;
            }
          }
        }
      }
      return true;
    }
  }
}

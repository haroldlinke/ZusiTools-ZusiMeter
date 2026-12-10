using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using ZusiMeterGaugesLib.Interfaces;

#nullable disable
namespace ZusiMeter.Controls
{
  /// <summary>
  /// ZusiMeterLib 8.0.5: Kopfzeile eines klappbaren Abschnitts.
  /// Der Abschnitt umfasst die <see cref="Zeilen"/> Rasterzeilen direkt unter der Kopfzeile,
  /// ab ZusiMeterLib 8.1.1 nur in den Spalten der Kopfzeile (ihrer Breite).
  /// Im Anzeige-Modus (<see cref="Klappbar"/>) klappt ein Klick den Abschnitt ein oder aus,
  /// im Editor ist er immer aufgeklappt und wird nur markiert.
  /// </summary>
  public class AbschnittControl : ContentControl, IGaugeControl
  {
    public const string StandardTitel = "Abschnitt";
    public const int StandardZeilen = 4;
    public static readonly Color StandardHintergrund = Color.FromArgb(0xC0, 0x30, 0x30, 0x30);
    public static readonly Color StandardSchrift = Colors.White;

    private readonly TextBlock _pfeil;
    private readonly TextBlock _titel;

    public static readonly RoutedEvent UmgeschaltetEvent = EventManager.RegisterRoutedEvent(
      "Umgeschaltet", RoutingStrategy.Bubble, typeof(RoutedEventHandler), typeof(AbschnittControl));

    public static readonly DependencyProperty TitelProperty = DependencyProperty.Register(
      nameof(Titel), typeof(string), typeof(AbschnittControl),
      new PropertyMetadata(StandardTitel, (d, e) => ((AbschnittControl)d).Geaendert(false)));

    public static readonly DependencyProperty ZeilenProperty = DependencyProperty.Register(
      nameof(Zeilen), typeof(int), typeof(AbschnittControl),
      new PropertyMetadata(StandardZeilen, (d, e) => ((AbschnittControl)d).Geaendert(false), (d, v) => Math.Max(0, Math.Min(99, (int)v))));

    public static readonly DependencyProperty EingeklapptProperty = DependencyProperty.Register(
      nameof(Eingeklappt), typeof(bool), typeof(AbschnittControl),
      new PropertyMetadata(false, (d, e) => ((AbschnittControl)d).Geaendert(true)));

    public event EventHandler Dirty;

    public event RoutedEventHandler Umgeschaltet
    {
      add => this.AddHandler(UmgeschaltetEvent, value);
      remove => this.RemoveHandler(UmgeschaltetEvent, value);
    }

    [Category("Abschnitt")]
    [DisplayName("Titel")]
    [Description("Text in der Kopfzeile des Abschnitts")]
    public string Titel
    {
      get => (string)this.GetValue(TitelProperty);
      set => this.SetValue(TitelProperty, value);
    }

    [Category("Abschnitt")]
    [DisplayName("Zeilen darunter")]
    [Description("Anzahl der Rasterzeilen unter der Kopfzeile, die zum Abschnitt gehören (nur in den Spalten, die die Kopfzeile breit ist)")]
    public int Zeilen
    {
      get => (int)this.GetValue(ZeilenProperty);
      set => this.SetValue(ZeilenProperty, value);
    }

    [Category("Abschnitt")]
    [DisplayName("Anfangs eingeklappt")]
    [Description("Zustand beim ersten Anzeigen des Layouts. Danach merkt sich ZusiMeter den zuletzt gewählten Zustand.")]
    public bool Eingeklappt
    {
      get => (bool)this.GetValue(EingeklapptProperty);
      set => this.SetValue(EingeklapptProperty, value);
    }

    /// <summary>true im Anzeige-Modus: ein Klick klappt den Abschnitt ein oder aus.</summary>
    [Browsable(false)]
    public bool Klappbar
    {
      get => this._klappbar;
      set
      {
        this._klappbar = value;
        this.Cursor = value ? Cursors.Hand : null;
        this.ToolTip = value ? "Klicken zum Ein- oder Ausklappen" : null;
      }
    }
    private bool _klappbar;

    [Browsable(false)]
    public IGauge Device => null;

    [Browsable(false)]
    public string GaugeName => "Abschnitt";

    public AbschnittControl()
    {
      this.Background = new SolidColorBrush(StandardHintergrund);
      this.Foreground = new SolidColorBrush(StandardSchrift);
      this.FontWeight = FontWeights.Bold;
      this.Focusable = true;
      this.HorizontalContentAlignment = HorizontalAlignment.Stretch;
      this.VerticalContentAlignment = VerticalAlignment.Stretch;

      this._pfeil = new TextBlock { Margin = new Thickness(4, 0, 6, 0), VerticalAlignment = VerticalAlignment.Center };
      this._titel = new TextBlock { VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
      DockPanel.SetDock(this._pfeil, Dock.Left);
      DockPanel panel = new DockPanel { LastChildFill = true };
      panel.Children.Add(this._pfeil);
      panel.Children.Add(this._titel);
      Border rahmen = new Border { Child = panel, BorderThickness = new Thickness(0, 0, 0, 1), CornerRadius = new CornerRadius(2) };
      rahmen.SetBinding(Border.BackgroundProperty, new Binding(nameof(Background)) { Source = this });
      rahmen.SetBinding(Border.BorderBrushProperty, new Binding(nameof(Foreground)) { Source = this });
      this.Content = rahmen;

      this.SizeChanged += (s, e) =>
      {
        if (e.NewSize.Height > 0)
          this.FontSize = Math.Max(9.0, Math.Min(20.0, e.NewSize.Height * 0.6));
      };
      this.AnzeigeAktualisieren();
    }

    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
    {
      base.OnMouseLeftButtonUp(e);
      if (!this.Klappbar)
        return;
      this.Eingeklappt = !this.Eingeklappt;
      e.Handled = true;
    }

    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
      base.OnPropertyChanged(e);
      if (e.Property == BackgroundProperty || e.Property == ForegroundProperty)
        this.Dirty?.Invoke(this, EventArgs.Empty);
    }

    private void Geaendert(bool zustand)
    {
      this.AnzeigeAktualisieren();
      this.Dirty?.Invoke(this, EventArgs.Empty);
      if (zustand)
        this.RaiseEvent(new RoutedEventArgs(UmgeschaltetEvent, this));
    }

    private void AnzeigeAktualisieren()
    {
      if (this._pfeil == null)
        return;
      this._pfeil.Text = this.Eingeklappt ? "▶" : "▼";
      this._titel.Text = this.Titel;
    }
  }
}

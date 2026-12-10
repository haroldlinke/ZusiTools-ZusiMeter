// ZusiMeterEinstellungen.cs - ZusiMeterLib 8.1.0 (2026-12-09) - neu: alle Einstellungen von ZusiMeter in einer JSON-Datei.
// Bisher lagen sie in den .NET-Benutzereinstellungen (user.config). Die stehen je Programmversion und je Programmpfad
// in einem eigenen Ordner unter %LOCALAPPDATA% - nach einem Update oder mit einer ZusiMeter.exe an anderem Ort waren sie weg.
// Die JSON-Datei haengt weder von der Version noch vom Programmordner ab (wie config.json bei ZusiStart):
//   ZusiMeter:  %LOCALAPPDATA%\ZusiMeter\ZusiMeter.json
//   ZusiStart:  %LOCALAPPDATA%\ZusiStart\ZusiMeter.json (neben config.json von ZusiStart)
// Beim ersten Start werden die bisherigen Werte einmal uebernommen: user.config (alle Versionen und Programmpfade,
// neuere Werte gewinnen), window.ini und abschnitte.txt.
using log4net;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using System.Xml.Linq;
using ZusiMeterGaugesLib.Common;

#nullable disable
namespace ZusiMeter
{
  /// <summary>Position und Groesse eines Fensters (Abschnitt "Fenster" der Einstellungsdatei).</summary>
  public class FensterPosition
  {
    public double? Left { get; set; }
    public double? Top { get; set; }
    public double? Width { get; set; }
    public double? Height { get; set; }
    public bool Topmost { get; set; }

    /// <summary>true, wenn Left und Top gespeichert sind.</summary>
    [JsonIgnore]
    public bool IsValid => this.Left.HasValue && this.Top.HasValue;
  }

  /// <summary>
  /// Einstellungen von ZusiMeter (eigenstaendig und in ZusiStart). Zugriff ueber <see cref="Aktuell"/>;
  /// nach einer Aenderung <see cref="Save"/> bzw. <see cref="SpaeterSpeichern"/> aufrufen.
  /// </summary>
  public class ZusiMeterEinstellungen
  {
    private static readonly ILog _log = LogManager.GetLogger(typeof(ZusiMeterEinstellungen));
    private static readonly object _sperre = new object();
    private static ZusiMeterEinstellungen _aktuell;
    private static System.Threading.Timer _speicherTimer;

    public const string DateiName = "ZusiMeter.json";

    // ---- Verbindung ----
    public string HostOrIP { get; set; } = "";
    public int Port { get; set; } = 1436;
    public int ZusiConfiguration { get; set; } = 0;

    // ---- Layouts ----
    /// <summary>Ordner der eigenen Layouts; leer = Vorgabe (Zusi-Datenordner\_Tools\ZusiMeter\ZusiMeterLayouts).</summary>
    public string PrivateLayoutFolder { get; set; } = "";
    /// <summary>Ordner der Beispiellayouts; leer = Vorgabe (ZusiMeter-Ordner der Anwendung).</summary>
    public string ExampleLayoutFolder { get; set; } = "";

    // ---- Optionen ----
    // Vorgabe "Fenstergroesse automatisch an Layout anpassen" eingeschaltet (seit ZusiMeterLib 8.0.9)
    public string OptionListSelectedItems { get; set; } = "FitWindowToLayout";
    public bool AutoUpdate { get; set; } = false;
    public bool VintageBackground { get; set; } = false;
    public double RailRunnerVolume { get; set; } = 0.5;
    /// <summary>ZusiMeterLib 8.1.4: im Layout-Editor den Namen jeder Komponente auf dem Element anzeigen.</summary>
    public bool EditorKomponentenNamen { get; set; } = true;
    /// <summary>ZusiMeterLib 8.1.5: dasselbe fuer Text-Layouts (ab Werk aus, weil das Etikett dort die Anzeige verdeckt).</summary>
    public bool EditorKomponentenNamenText { get; set; } = false;

    // ---- Hintergruende (Text wie BackgroundSetting.ToString(), z.B. "Color,#FF336699"); leer = Vorgabe ----
    public string DialBackground { get; set; } = "";
    public string TextBackground { get; set; } = "";

    // ---- Fenster (Schluessel z.B. "MainWindow", "TrackingWindow", "ZusiMeter") ----
    public Dictionary<string, FensterPosition> Fenster { get; set; } = new Dictionary<string, FensterPosition>();

    // ---- Eingeklappte Abschnitte je Layout (Schluessel aus AbschnittZustaende.Schluessel) ----
    public Dictionary<string, bool> Abschnitte { get; set; } = new Dictionary<string, bool>();

    // ---- Weitere Bereiche der Anwendung, z.B. "Streckenplan" (Routegraph-Einstellungen von ZusiMeter) ----
    public Dictionary<string, JsonNode> Bereiche { get; set; } = new Dictionary<string, JsonNode>();

    /// <summary>Hinweis in der Datei, woher die Werte beim ersten Start kamen.</summary>
    public string Uebernommen { get; set; }

    // =====================================================================

    /// <summary>Die geladenen Einstellungen (beim ersten Zugriff aus der Datei gelesen).</summary>
    public static ZusiMeterEinstellungen Aktuell
    {
      get
      {
        lock (_sperre)
        {
          if (_aktuell == null)
            _aktuell = Laden();
          return _aktuell;
        }
      }
    }

    /// <summary>true, wenn die Datei bei diesem Programmstart neu angelegt wurde (die Anwendung kann dann eigene alte Werte uebernehmen).</summary>
    public static bool NeuAngelegt { get; private set; }

    /// <summary>Pfad der Einstellungsdatei.</summary>
    public static string Datei
    {
      get
      {
        string datei = null;
        try { datei = ZusiMeterHost.Current.EinstellungsDatei; } catch { }
        return string.IsNullOrEmpty(datei) ? StandardDatei() : datei;
      }
    }

    /// <summary>%LOCALAPPDATA%\&lt;Anwendung&gt;\ZusiMeter.json</summary>
    public static string StandardDatei()
    {
      return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), AnwendungsName(), DateiName);
    }

    private static string AnwendungsName()
    {
      string name = Assembly.GetEntryAssembly()?.GetName().Name;
      return string.IsNullOrEmpty(name) ? "ZusiMeter" : name;
    }

    // ---- Fenster ----

    /// <summary>Gespeicherte Position eines Fensters; wird bei Bedarf angelegt.</summary>
    public FensterPosition FensterLesen(string name)
    {
      lock (_sperre)
      {
        if (!this.Fenster.TryGetValue(name, out FensterPosition f) || f == null)
        {
          f = new FensterPosition();
          this.Fenster[name] = f;
        }
        return f;
      }
    }

    // ---- Bereiche ----

    /// <summary>Bereich als Objekt lesen; null, wenn nicht vorhanden oder nicht lesbar.</summary>
    public T BereichLesen<T>(string name) where T : class
    {
      lock (_sperre)
      {
        try
        {
          if (this.Bereiche.TryGetValue(name, out JsonNode node) && node != null)
            return node.Deserialize<T>();
        }
        catch (Exception ex)
        {
          _log.Error("ZusiMeter-Einstellungen: Bereich " + name + " nicht lesbar: " + ex.Message);
        }
        return null;
      }
    }

    /// <summary>Bereich setzen und speichern.</summary>
    public void BereichSchreiben<T>(string name, T wert)
    {
      lock (_sperre)
      {
        this.Bereiche[name] = JsonSerializer.SerializeToNode(wert, wert?.GetType() ?? typeof(T));
      }
      this.Save();
    }

    // ---- Hintergruende ----

    [JsonIgnore]
    public BackgroundSetting DefaultDialBackground
    {
      get => HintergrundLesen(this.DialBackground);
      set => this.DialBackground = value?.ToString() ?? "";
    }

    [JsonIgnore]
    public BackgroundSetting DefaultTextBackground
    {
      get => HintergrundLesen(this.TextBackground);
      set => this.TextBackground = value?.ToString() ?? "";
    }

    private static BackgroundSetting HintergrundLesen(string text)
    {
      if (string.IsNullOrWhiteSpace(text))
        return null;
      try
      {
        return (BackgroundSetting)TypeDescriptor.GetConverter(typeof(BackgroundSetting)).ConvertFromInvariantString(text);
      }
      catch (Exception ex)
      {
        _log.Error("ZusiMeter-Einstellungen: Hintergrund '" + text + "' nicht lesbar: " + ex.Message);
        return null;
      }
    }

    // ---- Laden und Speichern ----

    private static readonly JsonSerializerOptions _jsonOptionen = new JsonSerializerOptions
    {
      WriteIndented = true,
      Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping, // Umlaute in Pfaden lesbar lassen
      NumberHandling = JsonNumberHandling.AllowNamedFloatingPointLiterals, // NaN einer Fenstergroesse darf das Speichern nicht verhindern
    };

    /// <summary>Sofort speichern.</summary>
    public void Save()
    {
      lock (_sperre)
      {
        _speicherTimer?.Dispose();
        _speicherTimer = null;
        string datei = Datei;
        try
        {
          Directory.CreateDirectory(Path.GetDirectoryName(datei));
          string json = JsonSerializer.Serialize(this, _jsonOptionen);
          // erst in eine Hilfsdatei schreiben, damit ein Abbruch die Einstellungen nicht zerstoert
          string neu = datei + ".neu";
          File.WriteAllText(neu, json);
          if (File.Exists(datei))
            File.Replace(neu, datei, null);
          else
            File.Move(neu, datei);
        }
        catch (Exception ex)
        {
          _log.Error("ZusiMeter-Einstellungen nicht gespeichert (" + datei + "): " + ex.Message);
        }
      }
    }

    /// <summary>In einer Sekunde speichern - fuer Werte, die sich oft hintereinander aendern (z.B. Fensterposition beim Verschieben).</summary>
    public void SpaeterSpeichern()
    {
      lock (_sperre)
      {
        if (_speicherTimer == null)
          _speicherTimer = new System.Threading.Timer(_ => this.Save(), null, 1000, System.Threading.Timeout.Infinite);
        else
          _speicherTimer.Change(1000, System.Threading.Timeout.Infinite);
      }
    }

    private static ZusiMeterEinstellungen Laden()
    {
      string datei = Datei;
      ZusiMeterEinstellungen e = null;
      try
      {
        if (File.Exists(datei))
        {
          e = JsonSerializer.Deserialize<ZusiMeterEinstellungen>(File.ReadAllText(datei), _jsonOptionen);
          _log.Info("ZusiMeter-Einstellungen geladen: " + datei);
        }
      }
      catch (Exception ex)
      {
        // unlesbare Datei aufheben, damit nichts verloren geht, und mit Vorgaben weitermachen
        _log.Error("ZusiMeter-Einstellungen nicht lesbar (" + datei + "): " + ex.Message);
        try { File.Copy(datei, datei + ".defekt", true); } catch { }
        e = new ZusiMeterEinstellungen();
      }

      if (e == null)
      {
        e = new ZusiMeterEinstellungen();
        NeuAngelegt = true;
        e.AlteEinstellungenUebernehmen();
        _aktuell = e;
        e.Save();
      }
      e.Fenster ??= new Dictionary<string, FensterPosition>();
      e.Abschnitte ??= new Dictionary<string, bool>();
      e.Bereiche ??= new Dictionary<string, JsonNode>();
      AppDomain.CurrentDomain.ProcessExit += (s, a) => { if (_speicherTimer != null) e.Save(); };
      return e;
    }

    // ---- Uebernahme der bisherigen Einstellungen (einmal, wenn die JSON-Datei neu angelegt wird) ----

    private void AlteEinstellungenUebernehmen()
    {
      List<string> quellen = new List<string>();
      try
      {
        int n = this.UserConfigUebernehmen();
        if (n > 0)
          quellen.Add(n + " user.config");
      }
      catch (Exception ex)
      {
        _log.Error("ZusiMeter: alte Benutzereinstellungen nicht uebernommen: " + ex.Message);
      }

      string lokal = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ZusiMeter");
      if (this.FensterAusIniUebernehmen(Path.Combine(lokal, "window.ini")))
        quellen.Add("window.ini");
      if (this.AbschnitteUebernehmen(Path.Combine(lokal, "abschnitte.txt")))
        quellen.Add("abschnitte.txt");

      this.Uebernommen = quellen.Count > 0
        ? DateTime.Now.ToString("yyyy-MM-dd HH:mm") + ": " + string.Join(", ", quellen)
        : null;
      _log.Info("ZusiMeter-Einstellungen neu angelegt; uebernommen: " + (this.Uebernommen ?? "nichts"));
    }

    /// <summary>
    /// Liest alle user.config der Anwendung (%LOCALAPPDATA%\&lt;Firma&gt;\&lt;Anwendung&gt;_Url_...\&lt;Version&gt;\user.config),
    /// aeltere zuerst, und uebernimmt den Abschnitt ZusiMeter.Properties.Settings. Ergebnis: Anzahl gelesener Dateien.
    /// </summary>
    private int UserConfigUebernehmen()
    {
      string basis = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
      string anwendung = AnwendungsName();
      List<FileInfo> dateien = new List<FileInfo>();
      foreach (string firma in Directory.EnumerateDirectories(basis))
      {
        IEnumerable<string> programme;
        try
        {
          programme = Directory.EnumerateDirectories(firma)
            .Where(d =>
            {
              string n = Path.GetFileName(d);
              return n.StartsWith(anwendung + "_", StringComparison.OrdinalIgnoreCase)
                || n.StartsWith(anwendung + ".exe_", StringComparison.OrdinalIgnoreCase);
            }).ToList();
        }
        catch
        {
          continue; // kein Zugriff
        }
        foreach (string programm in programme)
        {
          try
          {
            foreach (string version in Directory.EnumerateDirectories(programm))
            {
              FileInfo f = new FileInfo(Path.Combine(version, "user.config"));
              if (f.Exists)
                dateien.Add(f);
            }
          }
          catch { }
        }
      }

      int gelesen = 0;
      foreach (FileInfo f in dateien.OrderBy(f => f.LastWriteTimeUtc))
      {
        try
        {
          XElement abschnitt = XDocument.Load(f.FullName).Descendants("ZusiMeter.Properties.Settings").FirstOrDefault();
          if (abschnitt == null)
            continue;
          foreach (XElement setting in abschnitt.Elements("setting"))
            this.AltenWertSetzen((string)setting.Attribute("name"), (string)setting.Element("value") ?? "");
          gelesen++;
        }
        catch (Exception ex)
        {
          _log.Error("ZusiMeter: " + f.FullName + " nicht lesbar: " + ex.Message);
        }
      }
      return gelesen;
    }

    private void AltenWertSetzen(string name, string wert)
    {
      CultureInfo inv = CultureInfo.InvariantCulture;
      switch (name)
      {
        case "HostOrIP": this.HostOrIP = wert; break;
        case "Port": if (int.TryParse(wert, NumberStyles.Integer, inv, out int port)) this.Port = port; break;
        case "ZusiConfiguration": if (int.TryParse(wert, NumberStyles.Integer, inv, out int zc)) this.ZusiConfiguration = zc; break;
        // Ordner nur, wenn es sie (noch) gibt - Beispiellayouts lagen oft neben einer alten ZusiMeter.exe
        case "PrivateLayoutFolder": if (wert == "" || Directory.Exists(wert)) this.PrivateLayoutFolder = wert; break;
        // die mitgelieferten Beispiele (neben der exe) nicht mit festem Pfad uebernehmen: leer = Beispiele der laufenden Anwendung
        case "ExampleLayoutFolder":
          string ordner = wert.TrimEnd('\\', '/');
          if (ordner.EndsWith(@"\ZusiMeter\ZusiMeterLayouts", StringComparison.OrdinalIgnoreCase)
              || ordner.EndsWith(@"\ZusiMeterExampleLayouts", StringComparison.OrdinalIgnoreCase))
            this.ExampleLayoutFolder = "";
          else if (wert == "" || Directory.Exists(wert))
            this.ExampleLayoutFolder = wert;
          break;
        case "OptionListSelectedItems": this.OptionListSelectedItems = wert; break;
        case "AutoUpdate": if (bool.TryParse(wert, out bool au)) this.AutoUpdate = au; break;
        case "VintageBackground": if (bool.TryParse(wert, out bool vb)) this.VintageBackground = vb; break;
        case "RailRunnerVolume": if (double.TryParse(wert, NumberStyles.Float, inv, out double vol)) this.RailRunnerVolume = vol; break;
        case "DefaultDialBackground": this.DialBackground = wert; break;
        case "DefaultTextBackground": this.TextBackground = wert; break;
      }
    }

    /// <summary>
    /// Uebernimmt Fensterpositionen aus einer window.ini (Abschnitte = Fensternamen, Schluessel Left/Top/Width/Height/Topmost).
    /// Schon vorhandene Fenster bleiben unveraendert. Fuer die Anwendung, die eigene window.ini-Dateien hatte.
    /// </summary>
    public bool FensterAusIniUebernehmen(string iniDatei)
    {
      try
      {
        if (string.IsNullOrEmpty(iniDatei) || !File.Exists(iniDatei))
          return false;
        Dictionary<string, Dictionary<string, string>> ini = IniLesen(iniDatei);
        bool geaendert = false;
        lock (_sperre)
        {
          foreach (var abschnitt in ini)
          {
            if (this.Fenster.ContainsKey(abschnitt.Key))
              continue;
            FensterPosition f = new FensterPosition();
            if (abschnitt.Value.TryGetValue("Left", out string s) && double.TryParse(s, NumberStyles.Float, CultureInfo.CurrentCulture, out double d)) f.Left = d;
            if (abschnitt.Value.TryGetValue("Top", out s) && double.TryParse(s, NumberStyles.Float, CultureInfo.CurrentCulture, out d)) f.Top = d;
            if (abschnitt.Value.TryGetValue("Width", out s) && double.TryParse(s, NumberStyles.Float, CultureInfo.CurrentCulture, out d)) f.Width = d;
            if (abschnitt.Value.TryGetValue("Height", out s) && double.TryParse(s, NumberStyles.Float, CultureInfo.CurrentCulture, out d)) f.Height = d;
            if (abschnitt.Value.TryGetValue("Topmost", out s) && bool.TryParse(s, out bool b)) f.Topmost = b;
            this.Fenster[abschnitt.Key] = f;
            geaendert = true;
          }
        }
        return geaendert;
      }
      catch (Exception ex)
      {
        _log.Error("ZusiMeter: " + iniDatei + " nicht uebernommen: " + ex.Message);
        return false;
      }
    }

    private static Dictionary<string, Dictionary<string, string>> IniLesen(string datei)
    {
      var ergebnis = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);
      Dictionary<string, string> aktuell = null;
      foreach (string roh in File.ReadAllLines(datei))
      {
        string zeile = roh.Trim();
        if (zeile.Length == 0 || zeile.StartsWith(";"))
          continue;
        if (zeile.StartsWith("[") && zeile.EndsWith("]"))
        {
          string name = zeile.Substring(1, zeile.Length - 2).Trim();
          if (!ergebnis.TryGetValue(name, out aktuell))
            ergebnis[name] = aktuell = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
          continue;
        }
        int gleich = zeile.IndexOf('=');
        if (aktuell != null && gleich > 0)
          aktuell[zeile.Substring(0, gleich).Trim()] = zeile.Substring(gleich + 1).Trim();
      }
      return ergebnis;
    }

    private bool AbschnitteUebernehmen(string datei)
    {
      try
      {
        if (!File.Exists(datei))
          return false;
        foreach (string zeile in File.ReadAllLines(datei))
        {
          int tab = zeile.LastIndexOf('\t');
          if (tab > 0)
            this.Abschnitte[zeile.Substring(0, tab)] = zeile.Substring(tab + 1).Trim() == "1";
        }
        return this.Abschnitte.Count > 0;
      }
      catch (Exception ex)
      {
        _log.Error("ZusiMeter: " + datei + " nicht uebernommen: " + ex.Message);
        return false;
      }
    }
  }
}

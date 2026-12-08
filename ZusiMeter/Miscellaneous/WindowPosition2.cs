// Decompiled with JetBrains decompiler
// Type: ZusiMeter.Miscellaneous.WindowPosition
// Assembly: ZusiMeter, Version=3.13.0.2, Culture=neutral, PublicKeyToken=null
// MVID: 7FD5A0AE-3235-40D4-8590-30227303A956
// Assembly location: D:\data\Development\ZUSI-Tools\ZusiMeter (3)\ZusiMeter.exe

using log4net;
using Sovoma;
using System;
using System.IO;

#nullable disable
namespace ZusiMeter.Miscellaneous
{
  internal class WindowPosition2
  {
    private static readonly ILog _log = LogManager.GetLogger(typeof (WindowPosition2)); // V8.1.0: WindowPosition liegt jetzt (internal) in ZusiMeterLib
    private string _section = "ZusiMeter";
    private readonly string _iniFilePath;
    private readonly IniFile _iniFile;
    private double _left = (double) int.MinValue;
    private double _top = (double) int.MinValue;
    private double _width = (double)int.MinValue;
    private double _height = (double)int.MinValue;
    private bool _topmost;

    private double Left_impl
    {
      get => this._left;
      set
      {
        if (this._left == value)
          return;
        this._left = value;
        this._iniFile.Write("Left", _section, string.Format("{0}", (object) this._left));
      }
    }

    private double Top_impl
    {
      get => this._top;
      set
      {
        if (this._top == value)
          return;
        this._top = value;
        this._iniFile.Write("Top", _section, string.Format("{0}", (object) this._top));
      }
    }

    private double Width_impl
    {
      get => this._width;
      set
      {
        if (this._width == value)
          return;
        this._width = value;
        this._iniFile.Write("Width", _section, string.Format("{0}", (object)this._width));
      }
    }

    private double Height_impl
    {
      get => this._height;
      set
      {
        if (this._height == value)
          return;
        this._height = value;
        this._iniFile.Write("Height", _section, string.Format("{0}", (object)this._height));
      }
    }

    private bool Topmost_impl
    {
      get => this._topmost;
      set
      {
        if (this._topmost == value)
          return;
        this._topmost = value;
        this._iniFile.Write("Topmost", _section, string.Format("{0}", (object) this._topmost));
      }
    }

    public WindowPosition2(string section)
    {
      //this._iniFilePath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ZusiMeter\\window.ini");
      this._iniFilePath = FileHelper.GetTempFilePath("ZusiMeter\\window.ini");
      WindowPosition2._log.Debug((object) string.Format("ini file path: {0} ({1})", (object) this._iniFilePath, (object) File.Exists(this._iniFilePath)));
      this._iniFile = new IniFile(this._iniFilePath);
      _section = section;
    }

    public void Initialize()
    {
      try
      {
        if (File.Exists(this._iniFilePath))
        {
          double.TryParse(this._iniFile.Read("Left", _section), out this._left);
          double.TryParse(this._iniFile.Read("Top", _section), out this._top);
          double.TryParse(this._iniFile.Read("Width", _section), out this._width);
          double.TryParse(this._iniFile.Read("Height", _section), out this._height);
          bool.TryParse(this._iniFile.Read("Topmost", _section), out this._topmost);
          
          WindowPosition2._log.Debug((object) string.Format("got data from ini file: section: {3}, left {0}, top: {1}, topmost: {2}", (object) this._left, (object) this._top, (object) this._topmost, _section));
        }
        else
          WindowPosition2._log.Debug((object) "ini file doesn't exists");
      }
      catch (Exception ex)
      {
        WindowPosition2._log.Error((object) ex.ToString());
        this._left = this._top = (double) int.MinValue;
        this._topmost = false;
      }
    }

    private bool IsValid_impl()
    {
      return this._left > (double) int.MinValue && this._top > (double) int.MinValue;
    }

    public bool IsValid => IsValid_impl();

    public double Left
    {
      get => Left_impl;
      set => Left_impl = value;
    }

    public double Top
    {
      get => Top_impl;
      set => Top_impl = value;
    }

    public double Width
    {
      get => Width_impl;
      set => Width_impl = value;
    }
    
    public double Height
    {
      get => Height_impl;
      set => Height_impl = value;
    }
    
    public bool Topmost
    {
      get => Topmost_impl;
      set => Topmost_impl = value;
    }
  }
}

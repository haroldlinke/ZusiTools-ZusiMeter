using log4net;
using Microsoft.VisualBasic.Logging;
using System;
using System.IO;

namespace ZusiMeter.Miscellaneous
{
  public static class FileHelper
  {
    private static readonly ILog log = LogManager.GetLogger(typeof(FileHelper));

    public static string GetTempFilePath(string filename)
    {
      //return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), filename);
      string tempfilenamepath="";
      if (string.IsNullOrEmpty(Zusi.DataPath[2]))
      {
        tempfilenamepath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), filename); // V8.1.3: Ergebnis wurde nicht zugewiesen
      }
      else
      {
        tempfilenamepath = Path.Combine(Zusi.DataPath[2] + @"Temp", filename);
      } 
      string tempPath = Path.GetDirectoryName(tempfilenamepath);
      try
      {
        Directory.CreateDirectory(tempPath);
      }
      catch (Exception ex)
      {
        log.Error(ex.ToString());
        throw;
      }
      return tempfilenamepath;
    }
  }
}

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
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), filename);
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

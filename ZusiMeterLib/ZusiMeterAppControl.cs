// ZusiMeterAppControl.cs - Version: 8.8.6-osm.104 (2026-12-06) - neu: ZusiMeter im App-Modus fuer den Reiter "ZusiMeterApp" (Menue, Layoutauswahl, Editor) und das Fenster ohne Rand
namespace ZusiMeter
{
  // 8.8.6-osm.104: Der App-Modus muss schon im Konstruktor feststehen (der Aufbau kann dort beginnen),
  // deshalb eine eigene Klasse statt einer Eigenschaft, die erst nach dem Konstruktor aus dem XAML gesetzt wird.
  public class ZusiMeterAppControl : ZusiMeterControl // 8.8.6-osm.104
  {
    public ZusiMeterAppControl() : base(true, null, false) // 8.8.6-osm.104
    {
    }

    internal ZusiMeterAppControl(string startLayout, bool ohneRand) : base(true, startLayout, ohneRand) // 8.8.6-osm.104
    {
    }

    // ZusiMeterLib 8.0.1: Start mit einem Layout (z.B. Kommandozeile der eigenstaendigen ZusiMeter-App, Eintrag im Zusi-Menue)
    public ZusiMeterAppControl(string startLayout) : base(true, startLayout, false)
    {
    }
  }
}

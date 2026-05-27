using System.Collections.Generic;
using System.Runtime.Serialization;

namespace AutoClickerLite
{
    [DataContract]
    public class Config
    {
        [DataMember] public long   IntervalMs       { get; set; } = 100;
        [DataMember] public string MouseButton      { get; set; } = "Left";
        [DataMember] public string ClickType        { get; set; } = "Single";
        [DataMember] public string RepeatMode       { get; set; } = "UntilStopped";
        [DataMember] public int    RepeatCount      { get; set; } = 10;
        [DataMember] public string StartHotkey      { get; set; } = "F6";
        [DataMember] public string StopHotkey       { get; set; } = "F6";
        [DataMember] public bool   SuperclickEnabled { get; set; } = false;  // kept for RecordPlayback compat
        [DataMember] public List<RecordedClick> RecordedClicks { get; set; } = new List<RecordedClick>();
        [DataMember] public string InputMode        { get; set; } = "CPS";   // "CPS" or "Interval"
        [DataMember] public double CpsValue         { get; set; } = 10.0;
    }

    [DataContract]
    public class RecordedClick
    {
        [DataMember] public int    X      { get; set; }
        [DataMember] public int    Y      { get; set; }
        [DataMember] public string Button { get; set; } = "Left";
    }
}

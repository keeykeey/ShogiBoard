using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace ShogiBoard.Models;

public class GameTime(int byoyomi, int timeControlMin, int timeControlSec) : INotifyPropertyChanged {
    public int ByoyomiSec { get; set; } = byoyomi;
    public int TimeControlMin { get; set; } = timeControlMin;
    public int TimeControlSec { get; set; } = timeControlSec;

    public event PropertyChangedEventHandler? PropertyChanged;
    private void NotifyPropertyChanged([CallerMemberName] string propertyName = "")
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }

    public void Set(int? byoyomi, int? timeControlMin, int? timeControlSec)
    {
        if (byoyomi is int b)
        {
            ByoyomiSec = b;
            NotifyPropertyChanged(nameof(ByoyomiSec));
        }

        if (timeControlMin is int tcm)
        {
            TimeControlMin = tcm;
            NotifyPropertyChanged(nameof(TimeControlMin));
        }

        if (timeControlSec is int tcs)
        {
            TimeControlSec = tcs;
            NotifyPropertyChanged(nameof(TimeControlSec));
        }
    }

    public int ByoyomiMiliSec => ByoyomiSec * 1000;
    public int TimeControlMiliSec => TimeControlMin * 1000 * 60 + TimeControlSec * 1000;
    public bool NoTimeLeft => TimeControlMin == 0 && TimeControlSec == 0;

    public string ToUIString()
    {
        int hours = TimeControlMin / 60;
        int minutes = TimeControlMin % 60;
        return $"0:{ByoyomiSec:D2}/{hours:D2}:{minutes:D2}:{TimeControlSec:D2}";
    }
}
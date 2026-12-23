using System.Threading;
using ShogiBoard.Models;

namespace ShogiBoard.Stores;

public class TimerStore (
    int byoyomi = 30,
    int timeControlMin = 10,
    int timeControlSec = 0
) {
    public GameTime TimeSetting { get; set; } = new(byoyomi, timeControlMin, timeControlSec);
    public GameTime BlackTimeLeft { get; set; } = new(byoyomi, timeControlMin, timeControlSec);
    public GameTime WhiteTimeLeft { get; set; } = new(byoyomi, timeControlMin, timeControlSec);
    public CancellationTokenSource? TimerCts { get; set; } = new();

    public void Reset()
    {
        BlackTimeLeft.Set(TimeSetting.ByoyomiSec, TimeSetting.TimeControlMin, TimeSetting.TimeControlSec);
        WhiteTimeLeft.Set(TimeSetting.ByoyomiSec, TimeSetting.TimeControlMin, TimeSetting.TimeControlSec);
    }
}

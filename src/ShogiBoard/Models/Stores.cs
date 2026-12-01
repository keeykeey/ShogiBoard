using System.Threading;

namespace ShogiBoard.Models;

public class EngineSettingStore
{
    public string EnginePath { get; set; } = string.Empty;
}

public class BoardContextStore<TMove>
{
    public GameState State { get; } = new();
    public GameRecordStore<TMove> Records { get; } = new();
}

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
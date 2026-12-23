using System;
using System.Threading;
using System.Diagnostics;
using System.Collections.Concurrent;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;

namespace ShogiBoard.Models;

public partial class DesignStore: ObservableObject
{
    [ObservableProperty]
    public partial string BoardAssetDir { get; set; } = "Default";

    [ObservableProperty]
    public partial string PieceAssetDir { get; set; } = "Default";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(BoardWidth))]
    [NotifyPropertyChangedFor(nameof(PieceWidth))]
    [NotifyPropertyChangedFor(nameof(PieceHeight))]
    [NotifyPropertyChangedFor(nameof(BoardGridWidth))]
    public partial string BoardSize { get; set; } = "Default";

    public string BoardWidth
    {
        get => BoardSize == "Default" ? "400"
            : BoardSize == "Big" ? "484"
            : BoardSize == "Small" ? "364"
            : "400";
    }

    public string PieceWidth
    {
        get => BoardSize == "Default" ? "36"
            : BoardSize == "Big" ? "44"
            : BoardSize == "Small" ? "32"
            : "36";
    }

    public string PieceHeight
    {
        get => BoardSize == "Default" ? "36"
            : BoardSize == "Big" ? "45"
            : BoardSize == "Small" ? "32"
            : "36";
    }

    public string BoardGridWidth
    {
        get => BoardSize == "Default" ? "360"
            : BoardSize == "Big" ? "432"
            : BoardSize == "Small" ? "324"
            : "360";
    }
}

public class EngineSessionStore
{
    public string EnginePath { get; set; } = string.Empty;
    public Process? EngineProcess { get; set; }
    public ConcurrentStack<string> ResponseStacks = new();
    public Lock Lock  = new();
    public (Func<string, bool> IsResponse, TaskCompletionSource<string> Tcs)? Pending;
    // Allows only one 'position' + 'go' sequence at a time.
    public SemaphoreSlim SearchSemaphore { get; } = new(1, 1);
    public int BtimePositionAnalysis { get; set; } = 0;
    public int WtimePositionAnalysis { get; set; } = 0;
    public int ByoyomiPositionAnalysis { get; set; } = 3 * 1000;
    public int MultiPV { get; set; } = 3;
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
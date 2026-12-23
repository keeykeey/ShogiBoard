using System;
using System.Diagnostics;
using System.Collections.Concurrent;
using System.Threading;
using System.Threading.Tasks;

namespace ShogiBoard.Stores;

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

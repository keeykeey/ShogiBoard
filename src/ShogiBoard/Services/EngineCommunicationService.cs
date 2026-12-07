using System;
using System.Diagnostics;
using System.Collections.Generic;
using ShogiBoard.Models;
using System.Threading.Tasks;
using System.Linq;
using System.Threading;

namespace ShogiBoard.Services;

public interface IEngineCommunicationService
{
    void Send(EngineSessionStore ess, string m);
    Task<string> SendAsync(EngineSessionStore ess, string m, Func<string, bool> isResponse, TimeSpan? timeout = null, CancellationToken ct = default, string? cancelMessage = null);
    Task<bool> StartAsync(EngineSessionStore ess, Action<string>? responseReceived);
    Task<string> SendSfen(EngineSessionStore ess, string sfen, int btime, int wtime, int byoyomiMiliSec, int multipv = 1, CancellationToken ct = default);
    string CreateSfen(IEnumerable<Move> moves);
    string CreateSfen(GameState gameState, IEnumerable<Move>? moves = null, int turnCount = 1);
    void Quit(EngineSessionStore ess);
    void Kill(EngineSessionStore ess);
    void NewGame(EngineSessionStore ess);
    void GameWin(EngineSessionStore ess);
    void GameLose(EngineSessionStore ess);
    void GameDraw(EngineSessionStore ess);
    IEnumerable<string> PopAllResponseStack(EngineSessionStore ess);
}

public class EngineCommunicationService : IEngineCommunicationService
{
    public async Task<bool> StartAsync(EngineSessionStore ess, Action<string>? responseReceived)
    {
        if (ess.EngineProcess is { HasExited: false }) return false;

        var psi = new ProcessStartInfo
        {
            FileName=ess.EnginePath,
            UseShellExecute=false,
            RedirectStandardInput=true,
            RedirectStandardOutput=true,
            RedirectStandardError=true,
        };

        ess.EngineProcess = new Process{ StartInfo=psi, EnableRaisingEvents=true };
        ess.EngineProcess.OutputDataReceived += (_, args) => OutputDataReceived(args, ess, responseReceived);
        ess.EngineProcess.Exited += (_, _) =>
        {
            lock (ess.Lock) { ess.Pending?.Tcs.TrySetException(new InvalidOperationException("Engine exited")); }
        };

        ess.EngineProcess.Start();
        ess.EngineProcess.BeginOutputReadLine();

        try
        {
            await SendAsync(ess, UsiMessage.USI, response => response == UsiMessage.USI_OK, TimeSpan.FromSeconds(5));
            await SendAsync(ess, UsiMessage.IS_READY, response => response == UsiMessage.READY_OK);
            return true;
        }
        catch
        {
            Kill(ess);
            throw;
        }
    }

    private static void OutputDataReceived(DataReceivedEventArgs args, EngineSessionStore ess, Action<string>? responseReceived)
    {
        if (args.Data is null) return;

        lock (ess.Lock)
        {
            if (ess.Pending is { } p && p.IsResponse(args.Data))
            {
                p.Tcs.TrySetResult(args.Data);
            }
        }
        responseReceived?.Invoke(args.Data);
    }

    public void Send(EngineSessionStore ess, string m)
    {
        if (ess.EngineProcess is not { HasExited: false}) return;
        ess.EngineProcess.StandardInput.WriteLine(m);
    }

    /// <summary>
    /// Sends <paramref name="m"/> and waits for the response that matches <paramref name="isResponse"/>.
    /// When <paramref name="ct"/> is cancelled and <paramref name="cancelMessage"/> is given,
    /// it sends <paramref name="cancelMessage"/> (e.g. 'stop') and waits for the response to be drained
    /// before throwing <see cref="OperationCanceledException"/>, so the engine is idle afterwards.
    /// </summary>
    public async Task<string> SendAsync(EngineSessionStore ess, string m, Func<string, bool>isResponse, TimeSpan? timeout = null, CancellationToken ct = default, string? cancelMessage = null)
    {
        if (ess.EngineProcess is not { HasExited: false })
        {
            throw new InvalidOperationException("Engine is not running");
        }

        var tcs = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        lock (ess.Lock)
        {
            if (ess.Pending is not null) throw new InvalidOperationException("Already waiting for a response");
            ess.Pending = (isResponse, tcs);
        }

        try
        {
            Send(ess, m);
            try
            {
                return await tcs.Task.WaitAsync(timeout ?? TimeSpan.FromSeconds(10), ct);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested && cancelMessage is not null)
            {
                Send(ess, cancelMessage);
                try
                {
                    // Drain the response of the cancelled request so that it is not taken as the next one's.
                    await tcs.Task.WaitAsync(TimeSpan.FromSeconds(5));
                }
                catch (Exception e)
                {
                    Console.WriteLine($"Draining the cancelled response failed: {e.Message}");
                }
                throw;
            }
        }
        finally
        {
            lock (ess.Lock) { ess.Pending = null; }
        }

    }

    public async Task<string> SendSfen(EngineSessionStore ess, string sfen, int btime, int wtime, int byoyomiMiliSec, int multipv = 1, CancellationToken ct = default)
    {
        // Serialize searches: the next 'position' must not be sent while the engine is still searching.
        await ess.SearchSemaphore.WaitAsync(ct);
        try
        {
            ct.ThrowIfCancellationRequested();
            // Discard 'info' lines left by a previous (possibly cancelled) search.
            PopAllResponseStack(ess).ToList();

            Send(ess, sfen);
            if (multipv > 1) Send(ess, UsiMessage.SET_OPTION(name: UsiMessage.MULTI_PV, value: $"{multipv}"));
            string bestMove = await SendAsync(
                ess,
                $"{UsiMessage.GO} btime {btime} wtime {wtime} byoyomi {byoyomiMiliSec}",
                response => response.StartsWith(UsiMessage.BEST_MOVE),
                TimeSpan.FromSeconds((byoyomiMiliSec + 3000)/ 1000) + TimeSpan.FromSeconds(5),
                ct,
                UsiMessage.STOP
            );
            return bestMove;
        }
        finally
        {
            ess.SearchSemaphore.Release();
        }
    }

    public string CreateSfen(IEnumerable<Move> _moves)
    {
        string moves = string.Join(" ", _moves);
        string sfen = UsiMessage.SFEN_BASE_TEXT + moves;
        return sfen;
    }

    public string CreateSfen(GameState gameState, IEnumerable<Move>? moves = null, int turnCount = 1)
    {
        string position = BoardToPosition(gameState.Board);

        string turn = gameState.BlackCanMovePiece ? "b" : "w";
        string blackPieceOnStand = string.Join("", gameState.BlackPieceStand.Data.Select(p => p.Count > 1 ? $"{p.Count}{p.Piece}" : p.Piece));
        string whitePieceOnStand = string.Join("", gameState.WhitePieceStand.Data.Select(p => p.Count > 1 ? $"{p.Count}{p.Piece}" : p.Piece));
        List<string> list = ["position", position, turn, $"{blackPieceOnStand}{whitePieceOnStand}", $"- {turnCount}"];

        if (moves is not null)
        {
            string m = string.Join(" ", moves);
            list.Add($"moves {m}");
        }

        string sfen = string.Join(" ", list.Where(s => !string.IsNullOrWhiteSpace(s)));

        return sfen;
    }

    private static string BoardToPosition(Board b)
    {
        List<string> ranks = [];
        foreach (BoardRank boardRank in b.Ranks() )
        {
            int c = 0;
            string rank = "";
            foreach(string piece in boardRank.Files())
            {
                // Files() returns from One to Nine.
                // File Nine should be at the left. And File One should be at the right.
                if (piece == string.Empty)
                {
                    c += 1;
                    continue;
                }
                else
                {
                    if (c > 0)
                    {
                        rank = $"{piece}{c}{rank}";
                    }
                    else
                    {
                        rank = $"{piece}{rank}";
                    }
                    c = 0;
                }
            }
            if (c > 0) rank =  $"{c}{rank}";
            ranks.Add(rank);
        }

        string position = string.Join("/", ranks);
        return position;
    }

    public void Quit(EngineSessionStore ess)
    {
        Send(ess, UsiMessage.QUIT);
    }

    public void Kill(EngineSessionStore ess)
    {
        if (ess.EngineProcess is { HasExited: false})
        {
            ess.EngineProcess.Kill();
            Console.WriteLine("Engine process is killed");
        }
    }

    public void NewGame(EngineSessionStore ess)
    {
        Send(ess, UsiMessage.NEW_GAME);
    }

    public void GameWin(EngineSessionStore ess)
    {
        Send(ess, $"{UsiMessage.GAME_OVER} {UsiMessage.WIN}");
    }

    public void GameLose(EngineSessionStore ess)
    {
        Send(ess, $"{UsiMessage.GAME_OVER} {UsiMessage.LOSE}");
    }

    public void GameDraw(EngineSessionStore ess)
    {
        Send(ess, $"{UsiMessage.GAME_OVER} {UsiMessage.DRAW}");
    }

    public IEnumerable<string> PopAllResponseStack(EngineSessionStore ess)
    {
        while (ess.ResponseStacks.TryPop(out string? s))
        {
            yield return s;
        }
    }
}
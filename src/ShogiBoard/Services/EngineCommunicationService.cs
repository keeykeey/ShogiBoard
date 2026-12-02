using System;
using System.Diagnostics;
using System.Collections.Generic;
using ShogiBoard.Models;
using System.Threading.Tasks;
using System.Threading;

namespace ShogiBoard.Services;

public interface IEngineCommunicationService
{
    void Send(EngineSessionStore ess, string m);
    Task<string> SendAsync(EngineSessionStore ess, string m, Func<string, bool> isResponse, TimeSpan? timeout = null);
    Task StartAsync(EngineSessionStore ess);
    Task<string> SendSfen(EngineSessionStore ess, IEnumerable<Move> moves, GameTime bgt, GameTime wgt, int byoyomiMiliSec);
    string CreateSfen(IEnumerable<Move> moves);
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
    public async Task StartAsync(EngineSessionStore ess)
    {
        if (ess.EngineProcess is { HasExited: false }) return;

        var psi = new ProcessStartInfo
        {
            FileName=ess.EnginePath,
            UseShellExecute=false,
            RedirectStandardInput=true,
            RedirectStandardOutput=true,
            RedirectStandardError=true,
        };

        ess.EngineProcess = new Process{ StartInfo=psi, EnableRaisingEvents=true };
        ess.EngineProcess.OutputDataReceived += (_, args) => OutputDataReceived(args, ess);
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
        }
        catch
        {
            Kill(ess);
            throw;
        }
    }

    private static void OutputDataReceived(DataReceivedEventArgs args, EngineSessionStore ess)
    {
        if (args.Data is null) return;

        lock (ess.Lock)
        {
            if (ess.Pending is { } p && p.IsResponse(args.Data))
            {
                p.Tcs.TrySetResult(args.Data);
            }
        }
        ess.ResponseStacks.Push(args.Data);
    }

    public void Send(EngineSessionStore ess, string m)
    {
        if (ess.EngineProcess is not { HasExited: false}) return;
        ess.EngineProcess.StandardInput.WriteLine(m);
    }

    public async Task<string> SendAsync(EngineSessionStore ess, string m, Func<string, bool>isResponse, TimeSpan? timeout = null)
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
            return await tcs.Task.WaitAsync(timeout ?? TimeSpan.FromSeconds(10));
        }
        finally
        {
            lock (ess.Lock) { ess.Pending = null; }
        }

    }

    public async Task<string> SendSfen(EngineSessionStore ess, IEnumerable<Move> moves, GameTime bgt, GameTime wgt, int byoyomiMiliSec)
    {
        string sfen = CreateSfen(moves);
        Send(ess, sfen);
        string bestMove = await SendAsync(
            ess,
            $"{UsiMessage.GO} btime {bgt.TimeControlMiliSec} wtime {wgt.TimeControlMiliSec} byoyomi {byoyomiMiliSec}",
            response => response.StartsWith(UsiMessage.BEST_MOVE),
            TimeSpan.FromMinutes((byoyomiMiliSec + 3000)/ 1000)
        );
        return bestMove;
    }

    public string CreateSfen(IEnumerable<Move> _moves)
    {
        string moves = string.Join(" ", _moves);
        string sfen = UsiMessage.SFEN_BASE_TEXT + moves;
        return sfen;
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
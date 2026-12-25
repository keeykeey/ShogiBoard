using ShogiBoard.Services;
using ShogiBoard.Models;
using ShogiBoard.Stores;
using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Threading.Tasks;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Threading;
using System.IO;

namespace ShogiBoard.ViewModels;

public partial class PositionAnalysisViewModel : ViewModelBase, IBoardSetViewModel, IDisposable
{
    public PlaybackViewModel<PositionAnalysisMove> PlaybackViewModel { get; }
    private IEngineCommunicationService EngineCommunicator { get; }
    private IPositionAnalysisService PositionAnalysisService { get; }
    private IDialogService DialogService { get; }
    private GameState GameState { get; set; }
    private GameRecordStore<PositionAnalysisMove> GameRecordStore { get; set; }
    public ObservableCollection<BoardRank> Board { get; set; }
    private EngineSessionStore EngineSessionStore { get; set; }
    public DesignStore DesignStore { get; set; }

    public ObservableCollection<CandidateMove> CandidateMoves { get; set; } = [];

    [ObservableProperty]
    public partial ObservableCollection<IGameRecord> BranchRecords { get; set; } = [];
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(BranchRecords))]
    private object? _selectedBranchRecord = null;
    partial void OnSelectedBranchRecordChanged(object? value)
    {
        if (value is GameRecord<PositionAnalysisMove> gr)
        {
            IGameRecord runner = gr;
            Stack<GameRecord<PositionAnalysisMove>> stack = new();

            while (runner is GameRecord<PositionAnalysisMove> pam && pam.GetPrev() is IGameRecord prev)
            {
                stack.Push(pam);
                if (prev == GameRecordStore.GameRecordCurrent) break;
                runner = prev;
            }

            foreach(GameRecord<PositionAnalysisMove> pam in stack)
            {
                if (PositionAnalysisService.TryApplyBoardDataNext(pam.Move.MoveFrom, pam.Move.MoveTo, pam.Move.DoReverse, GameState))
                {
                    GameRecordStore.GameRecordCurrent = gr;
                }
                else
                {
                    Console.WriteLine("Unexpected operation TryApplyBoardDataNext failed");
                    break;
                }
            }
            MoveFrom = null;
        }
    }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TopPieceStand), nameof(BottomPieceStand))]
    public partial bool IsFlipped { get; set; } = false;
    partial void OnIsFlippedChanged(bool value) => UpdateTimeStrings();

    public ObservableCollection<PieceOnStand> TopPieceStand    => IsFlipped ? GameState.BlackPieceStand.Data : GameState.WhitePieceStand.Data;
    public ObservableCollection<PieceOnStand> BottomPieceStand => IsFlipped ? GameState.WhitePieceStand.Data : GameState.BlackPieceStand.Data;

    [ObservableProperty]
    public partial string TopGameTime { get; set; } = "0:00/00:00:00";
    [ObservableProperty]
    public partial string BottomGameTime { get; set; } = "0:00/00:00:00";

    [ObservableProperty]
    private string _kifuText = string.Empty;

    private IPosition? MoveFrom { get; set; } = null;
    private bool _disposed = false;

    // The latest analysis request. A new request cancels the previous one (the engine receives 'stop').
    private CancellationTokenSource? _analysisCts;
    // Incremented on every request/cancel, so that a result of an outdated request is not shown.
    private int _analysisGeneration = 0;

    public PositionAnalysisViewModel(
        PlaybackViewModel<PositionAnalysisMove> playbackViewModel,
        IEngineCommunicationService ecs, IPositionAnalysisService pas, IDialogService ds,
        DesignStore designStore,
        BoardContextStore<PositionAnalysisMove> bcs,
        EngineSessionStore engineSeessionStore
    ) {
        PlaybackViewModel = playbackViewModel;
        EngineCommunicator = ecs;
        PositionAnalysisService  = pas;
        DialogService = ds;
        GameState = bcs.State;
        GameRecordStore = bcs.Records;
        PositionAnalysisService.Init9DimBoardData(GameState);
        Board b = GameState.Board;
        Board = [b.A, b.B, b.C, b.D, b.E, b.F, b.G, b.H, b.I];
        EngineSessionStore = engineSeessionStore;
        DesignStore = designStore;
        GameRecordStore.PropertyChanged += MonitorCurrentGameRecordChanged;
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        GameRecordStore.PropertyChanged -= MonitorCurrentGameRecordChanged;
        CancelAnalysis();
    }

    private async Task StartEngine()
    {
        if (EngineSessionStore.EnginePath == string.Empty)
        {
            await DialogService.ShowMessageAsync(title: "Engine is not selected", message: "Please select engine path", onCloseText: "ok", h: 120, w: 240);
            return;
        }

        try
        {
            if (GameState.InAGame) return;

            // It sends 'usi' and 'isready' to the engine.
            bool ok = await EngineCommunicator.StartAsync(ess: EngineSessionStore, responseReceived: s => {
                EngineSessionStore.ResponseStacks.Push(s);
            });
            if (!ok) return;

            bool whichTurn = await DialogService.ShowConfirmAsync(title: "black or white", "Choose which turn is it now", yes: "black", no: "white", h: 120, w: 240);
            GameState.InAGame = true;
            GameState.BlackCanMovePiece = whichTurn;
        }
        catch (TimeoutException e)
        {
            await DialogService.ShowMessageAsync(title: "Start engine timeout", message: $"Please check if engine is valid.\nError message: {e.Message}", onCloseText: "ok", h: 120, w: 240);
        }
        catch (Exception e)
        {
            await DialogService.ShowMessageAsync(title: "Start engine failed", message: $"Error message: {e.Message}", onCloseText: "ok", h: 120, w: 240);
        }
    }

    [RelayCommand]
    private async Task StartPositionAnalysis()
    {
        try
        {
            await StartEngine();
            await RequestAnalysisAsync(GameRecordStore.GameRecordCurrent as GameRecord<PositionAnalysisMove>);
        }
        catch (Exception e)
        {
            Console.WriteLine($"StartPositionAnalysis failed {e.Message}");
            GameState.InAGame = false;
        }
    }

    [RelayCommand]
    private void StopPositionAnalysis()
    {
        MoveFrom = null;
        CancelAnalysis();
        EngineCommunicator.Quit(EngineSessionStore);
        GameState.InAGame = false;
    }

    [RelayCommand]
    private void FlipBoard()
    {
        IsFlipped = !IsFlipped;
    }

    [RelayCommand]
    private async Task InitializeBoard()
    {
        MoveFrom = null;
        CancelAnalysis();
        PositionAnalysisService.InitGameState(gameState: GameState, inAGame: false, playerIsBlack: true, blackCanMovePiece: true);
        GameRecordStore.Reset();
    }

    public async Task ClickBoard(int col, int row)
    {
        try
        {
            await HandleClickBoard(col, row);
        }
        catch (Exception e)
        {
            // Retrying is not safe here: the board may already have been moved.
            Console.WriteLine($"ClickBoard failed: {e}");
            MoveFrom = null;
        }
    }

    public async Task HandleClickBoard(int col, int row)
    {
        if (col < 0 || col > 8 || row < 0 || row > 8) return;
        int file = 9 - col;
        int rank = 1 + row;
        var pos = new Tile(file, rank);

        if (MoveFrom is null)
        {
            if (GameState.Board.Get(file: pos.Files, rank: pos.Ranks) != string.Empty)
            {
                MoveFrom = pos;
            }
            return;
        }

        bool reversePiece = false;
        bool samePosition = PositionAnalysisService.IsSamePosition(MoveFrom, pos);

        if (!samePosition && PositionAnalysisService.IsSamePlayersPiece(MoveFrom, pos, GameState))
        {
            Console.WriteLine("same players piece");
            MoveFrom = pos;
            return;
        }

        if (GameState.InAGame)
        {
            if (!PositionAnalysisService.IsValidMove(MoveFrom, pos, GameState)) return;
            if (MoveFrom is Tile from)
            {
                string fpiece = GameState.Board.Get(rank: from.Ranks, file: from.Files);
                IMovement movement = PieceMovementFactory.Get(fpiece);
                if (movement.MustPromote(from, pos))
                {
                    reversePiece = true;
                }
                else if (movement.CanPromote(from, pos))
                {
                    bool res = int.TryParse(DesignStore.PieceWidth, out int pieceWidth);
                    if (!res) pieceWidth = 40;
                    reversePiece = await DialogService.ShowAskPromoteAsync(piece: fpiece, pieceAssetDir: DesignStore.PieceAssetDir, pieceWidth: pieceWidth);
                }
            }
        }
        else
        {
            // if piece is same, reverse it
            if (samePosition) reversePiece = true;
        }

        bool flip = false;  // TODO : how to get flip from UI
        await NextGameState(MoveFrom, pos, reversePiece, flip);

        MoveFrom = null;
    }

    public void ClickPieceStand(string piece)
    {
        PieceStandPosition psp = new(piece);
        MoveFrom = psp;
    }

    public void ReadKifuFile(string path)
    {
        string[] expectedExtensions = [".kifu", ".kif"];
        long maxFileSizeByte = 1024 * 100;  // this is enough size for a kifu

        FileInfo fileInfo = new(path);
        if (!fileInfo.Exists)
        {
            DialogService.ShowMessageAsync(title: "Error", message: "File was not found.", onCloseText: "ok", h: 120, w: 240);
            return;
        }

        if (!expectedExtensions.Contains(fileInfo.Extension, StringComparer.OrdinalIgnoreCase))
        {
            DialogService.ShowMessageAsync(title: "Error", message: ".kifu or .kif file is expected.", onCloseText: "ok", h: 120, w: 240);
            return;
        }

        if (fileInfo.Length == 0)
        {
            DialogService.ShowMessageAsync(title: "Error", message: "File is empty", onCloseText: "ok", h: 120, w: 240);
            return;
        }

        if (fileInfo.Length > maxFileSizeByte)
        {
            DialogService.ShowMessageAsync(title: "Error", message: "File is too big for .kifu or .kif file.", onCloseText: "ok", h: 120, w: 240);
            return;
        }

        GameRecordStore.Reset();
        string kifuText = File.ReadAllText(path);;
        foreach (GameRecord<PositionAnalysisMove> gr in KifuReader.Read(kifuText, PositionAnalysisService))
        {
            GameRecordStore.LinkNext(gr);
        }
        GameRecordStore.GameRecordCurrent = GameRecordStore.GameRecordHead;
        DialogService.ShowMessageAsync(title: "Done", message: "Done", onCloseText: "ok", h: 120, w: 240);
    }

    public void ReadKifuText(string kifuText)
    {
        foreach (GameRecord<PositionAnalysisMove> gr in KifuReader.Read(kifuText, PositionAnalysisService))
        {
            GameRecordStore.LinkNext(gr);
        }
        GameRecordStore.GameRecordCurrent = GameRecordStore.GameRecordHead;
        DialogService.ShowMessageAsync(title: "Done", message: "Done", onCloseText: "ok", h: 120, w: 240);
    }

    private GameRecord<PositionAnalysisMove> PositionAnalysisRecordSetNext(PositionAnalysisMove positionAnalysisMove, string movingPiece, string pieceToTake)
    {
        // Score and Resigned of this record are filled in later by RequestAnalysisAsync.
        bool afterResigned = GameRecordStore.GameRecordCurrent is GameRecord<PositionAnalysisMove> current && current.Resigned;

        bool putFromPieceStand = positionAnalysisMove.MoveFrom is PieceStandPosition;
        string tag = string.Empty;
        if (positionAnalysisMove.MoveTo is Tile t)
        {
            tag = KifuHelper.ToKifuString(from: positionAnalysisMove.MoveFrom, to: t, piece: movingPiece, doPromote: positionAnalysisMove.DoReverse, putFromPieceStand: putFromPieceStand);
        }

        GameRecord<PositionAnalysisMove> gr = new(
            move: positionAnalysisMove,
            resigned: afterResigned,
            tag: tag,
            pieceTaked: pieceToTake,
            score: null,
            blackTime: "",
            whiteTime: "");

        if (GameRecordStore.GameRecordCurrent.GetNext() is GameRecord<PositionAnalysisMove> next)
        {
            if (gr.Tag == next.Tag)
            {
                GameRecordStore.GameRecordCurrent = next;
            }
            else if (GameRecordStore.GameRecordCurrent.BranchNext.Select(b => b.Tag).Contains(gr.Tag))
            {
                IGameRecord nextBranch = GameRecordStore.GameRecordCurrent.BranchNext.First(b => b.Tag == gr.Tag);
                GameRecordStore.GameRecordCurrent = nextBranch;
            }
            else
            {
                GameRecordStore.BranchAddNew(gr);
            }
        }
        else
        {
            GameRecordStore.LinkNext(gr);
        }

        return gr;
    }

    private Task NextGameState(IPosition from, IPosition to, bool reverse, bool flip)
    {
        var move = new PositionAnalysisMove(from, to, reverse, flip);
        string movingPiece = from is Tile fromTile
            ? GameState.Board.Get(rank: fromTile.Ranks, file: fromTile.Files)
            : from is PieceStandPosition psp
                ? psp.PieceChar
                : string.Empty;
        string pieceToTakeOrEmpty = to is Tile toTile ? GameState.Board.Get(rank: toTile.Ranks, file: toTile.Files) : string.Empty;
        if (PositionAnalysisService.TryApplyBoardDataNext(move.MoveFrom, move.MoveTo, move.DoReverse, GameState))
        {
            // Record the move first so that the board always advances, then analyze it in the background.
            _ = PositionAnalysisRecordSetNext(move, movingPiece, pieceToTakeOrEmpty);
        }
        return Task.CompletedTask;
    }

    /// <summary>
    /// Analyzes the current position. A running analysis is cancelled (the engine receives 'stop'),
    /// and only the result of the latest request is shown in CandidateMoves.
    /// Never throws.
    /// </summary>
    private async Task RequestAnalysisAsync(GameRecord<PositionAnalysisMove>? target)
    {
        var cts = new CancellationTokenSource();
        _analysisCts?.Cancel();
        _analysisCts = cts;
        int generation = ++_analysisGeneration;
        // The board may change while awaiting the engine, so analyze a copy.
        GameState snapshot = new(GameState);

        try
        {
            (int? score, Dictionary<int, UsiInfo> infos, bool resigned) = await PostPositionAnalysis(snapshot, target, cts.Token);

            // The result belongs to `target` even if a newer request exists.
            if (target is not null)
            {
                target.Score = score;
                if (resigned) target.Resigned = true;
            }

            if (generation != _analysisGeneration) return;
            UpdateCandidateMoves(gameState: snapshot, usiInfos: infos);
        }
        catch (OperationCanceledException)
        {
            // Superseded by a newer request, or analysis stopped.
        }
        catch (Exception e)
        {
            Console.WriteLine($"Position analysis failed: {e}");
        }
        finally
        {
            if (_analysisCts == cts) _analysisCts = null;
            cts.Dispose();
        }
    }

    private void CancelAnalysis()
    {
        _analysisGeneration++;
        _analysisCts?.Cancel();
        _analysisCts = null;
    }

    private async Task<(int? score, Dictionary<int, UsiInfo> infos, bool resigned)> PostPositionAnalysis(
        GameState gameState, GameRecord<PositionAnalysisMove>? target, CancellationToken ct)
    {
        if (!gameState.InAGame) return (null, [], false);
        if (target is { Resigned: true }) return (null, [], true);

        string sfen = SfenService.CreateSfen(gameState: gameState, turnCount: EngineSessionStore.MultiPV);
        string bestMoveResponse = await EngineCommunicator.SendSfen(
            EngineSessionStore,
            sfen,
            EngineSessionStore.BtimePositionAnalysis,
            EngineSessionStore.WtimePositionAnalysis,
            EngineSessionStore.ByoyomiPositionAnalysis,
            EngineSessionStore.MultiPV,
            ct
            );
        string bestMove = UsiParser.ParseBestmove(bestMoveResponse);
        if (bestMove == UsiMessage.RESIGN)
        {
            return (null, [], true);
        }

        Dictionary<int, UsiInfo> usiInfo = UsiParser.ExtractUsiInfos(EngineCommunicator.PopAllResponseStack(EngineSessionStore), gameState.BlackCanMovePiece);

        int? score = usiInfo.TryGetValue(0, out UsiInfo ui1) ? ui1.Score : 
            usiInfo.TryGetValue(1, out var ui2) ? ui2.Score : null;

        return (score, usiInfo, false);
    }

    private void UpdateCandidateMoves(GameState gameState, Dictionary<int, UsiInfo> usiInfos)
    {
        if (usiInfos.Keys.Count < 1) return;
        CandidateMoves.Clear();

        foreach (UsiInfo ui in usiInfos.OrderBy(item => item.Key).Select((item, index) => {
            UsiInfo ui = item.Value;
            ui.MultiPv = index + 1;
            return ui;
        })) {

            List<MoveText> list = [];
            GameState cached = new(gameState);
            foreach (Move m in ui.Moves)
            {
                string movingPiece = m.MoveFrom is Tile fromTile
                    ? cached.Board.Get(rank: fromTile.Ranks, file: fromTile.Files)
                    : m.MoveFrom is PieceStandPosition psp
                        ? psp.PieceChar
                        : string.Empty;
                MoveText moveText = new(movementText: m.ToString(), movingPiece: movingPiece);

                PositionAnalysisService.TryApplyBoardDataNext(from: m.MoveFrom, to: m.MoveTo, reverse: m.DoPromote, state: cached);
                list.Add(moveText);
            }
            CandidateMove cm = new(no: ui.MultiPv, score: ui.Score, move: list[0], moves: list);
            CandidateMoves.Add(cm);
        }
    }

    private async void MonitorCurrentGameRecordChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(GameRecordStore.GameRecordCurrent))
        {
            BranchRecords = GameRecordStore.GameRecordCurrent.BranchNext;
            UpdateTimeStrings();
            await RequestAnalysisAsync(GameRecordStore.GameRecordCurrent as GameRecord<PositionAnalysisMove>);
        }
    }

    private void UpdateTimeStrings()
    {
        if (GameRecordStore.GameRecordCurrent is GameRecord<PositionAnalysisMove> pam)
        {
            TopGameTime = IsFlipped ? pam.BlackTime : pam.WhiteTime;
            BottomGameTime = IsFlipped ? pam.WhiteTime : pam.BlackTime;
        }
    }
}

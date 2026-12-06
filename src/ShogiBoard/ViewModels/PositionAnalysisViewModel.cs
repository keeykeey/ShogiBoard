using ShogiBoard.Services;
using ShogiBoard.Models;
using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Threading.Tasks;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;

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

    public ObservableCollection<CandidateMove> CandidateMoves { get; set; } = [];
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TopPieceStand), nameof(BottomPieceStand), nameof(TopGameTime), nameof(BottomGameTime))]
    public partial bool IsFlipped { get; set; } = false;

    public ObservableCollection<PieceOnStand> TopPieceStand    => IsFlipped ? GameState.BlackPieceStand.Data : GameState.WhitePieceStand.Data;
    public ObservableCollection<PieceOnStand> BottomPieceStand => IsFlipped ? GameState.WhitePieceStand.Data : GameState.BlackPieceStand.Data;

    // TODO: read time from kifu, set it to GameRecordStore, and set them to TopGameTime, BottomGameTime
    public GameTime TopGameTime => new(0, 0, 0);
    public GameTime BottomGameTime => new(0, 0, 0);

    private IPosition? MoveFrom { get; set; } = null;
    private bool _disposed = false;

    public PositionAnalysisViewModel(
        PlaybackViewModel<PositionAnalysisMove> playbackViewModel,
        IEngineCommunicationService ecs, IPositionAnalysisService pas, IDialogService ds,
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
        PlaybackViewModel.PropertyChanged += MonitorPlayBackButtonClicked;
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        PlaybackViewModel.PropertyChanged -= MonitorPlayBackButtonClicked;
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
            (int? _, Dictionary<int, UsiInfo>? infos, bool resigned) = await PostPositionAnalysis(GameState);
            UpdateCandidateMoves(gameState: GameState, usiInfos: infos);
        }
        catch (Exception e)
        {
            Console.WriteLine($"HandleBestMoveFromEngine failed {e.Message}");
            GameState.InAGame = false;
        }
    }

    [RelayCommand]
    private void StopPositionAnalysis()
    {
        MoveFrom = null;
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
        PositionAnalysisService.InitGameState(gameState: GameState, inAGame: false, playerIsBlack: true, blackCanMovePiece: true);
        GameRecordStore.Reset();
    }

    public async Task ClickBoard(int col, int row)
    {
        // TODO: need more appropriate fix
        for (int tryCount = 0; tryCount < 3; tryCount++)
        {
            try
            {
                await HandleClickBoard(col, row);
                break;
            }
            catch
            {
                if (tryCount > 2)
                {
                    MoveFrom = null;
                    throw;
                }
                await Task.Delay(100);
            }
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

        // if piece is same, reverse it
        if (GameState.InAGame)
        {
            if (MoveFrom is Tile from)
            {
                if (PositionAnalysisService.CanPromote(from, pos, GameState))
                {
                    reversePiece = await DialogService.ShowConfirmAsync(
                        title: "Do you promote ?", message: "Do you promote ?",
                        yes: "yes", no: "no", h: 120, w: 240
                    );
                }
            }
        }
        else
        {
            if (samePosition) reversePiece = true;
        }

        if (!samePosition && PositionAnalysisService.IsSamePlayersPiece(MoveFrom, pos, GameState))
        {
            Console.WriteLine("same players piece");
            MoveFrom = pos;
            return;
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

    private void PositionAnalysisRecordSetNext(PositionAnalysisMove positionAnalysisMove, string pieceToTake, int? score, bool resigned)
    {
        bool afterResigned = false;
        if (GameRecordStore.GameRecordCurrent is GameRecord<PositionAnalysisMove> current)
        {
            afterResigned = resigned ? resigned : current.Resigned;
        }

        GameRecord<PositionAnalysisMove> gr = new(
            move: positionAnalysisMove,
            resigned: afterResigned,
            pieceTaked: pieceToTake,
            score: score,
            byoyomiBlack: 0,
            timeControlMinBlack: 0,
            timeControlSecBlack: 0,
            byoyomiWhite: 0,
            timeControlMinWhite: 0,
            timeControlSecWhite: 0);

        GameRecordStore.LinkNext(gr);
    }

    private async Task NextGameState(IPosition from, IPosition to, bool reverse, bool flip)
    {
        if (GameState.InAGame && !PositionAnalysisService.IsValidMove(from, to, GameState)) return;

        var move = new PositionAnalysisMove(from, to, reverse, flip);
        string pieceToTakeOrEmpty = to is Tile toTile ? GameState.Board.Get(rank: toTile.Ranks, file: toTile.Files) : string.Empty;
        if (PositionAnalysisService.TryApplyBoardDataNext(move.MoveFrom, move.MoveTo, move.DoReverse, GameState))
        {
            (int? score, Dictionary<int, UsiInfo> infos, bool resigned) = await PostPositionAnalysis(GameState);
            UpdateCandidateMoves(gameState: GameState, usiInfos: infos);
            PositionAnalysisRecordSetNext(move, pieceToTakeOrEmpty, score, resigned);
        }
    }

    private async Task<(int? score, Dictionary<int, UsiInfo> infos, bool resigned)> PostPositionAnalysis(GameState gameState)
    {
        if (!gameState.InAGame) return (null, [], false);
        if (GameRecordStore.GameRecordCurrent is GameRecord<PositionAnalysisMove> gr && gr.Resigned) return (null, [], true);

        string sfen = EngineCommunicator.CreateSfen(gameState: GameState, turnCount: EngineSessionStore.MultiPV);
        string bestMoveResponse = await EngineCommunicator.SendSfen(
            EngineSessionStore,
            sfen,
            EngineSessionStore.BtimePositionAnalysis,
            EngineSessionStore.WtimePositionAnalysis,
            EngineSessionStore.ByoyomiPositionAnalysis,
            EngineSessionStore.MultiPV
            );
        string bestMove = UsiParser.ParseBestmove(bestMoveResponse);
        if (bestMove == UsiMessage.RESIGN)
        {
            return (null, [], true);
        }

        Dictionary<int, UsiInfo> usiInfo = UsiParser.ExtractUsiInfos(EngineCommunicator.PopAllResponseStack(EngineSessionStore), GameState.BlackCanMovePiece);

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


    private async void MonitorPlayBackButtonClicked(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(PlaybackViewModel.ClickedToggle))
        {
            (int? score, Dictionary<int, UsiInfo>? infos, bool _) = await PostPositionAnalysis(GameState);
            UpdateCandidateMoves(gameState: GameState, usiInfos: infos);
            if (GameRecordStore.GameRecordCurrent is GameRecord<PositionAnalysisMove> pam)
            {
                pam.Score = score;
            }
        }
    }
}

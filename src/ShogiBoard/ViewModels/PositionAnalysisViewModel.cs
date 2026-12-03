using ShogiBoard.Services;
using ShogiBoard.Models;
using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Threading.Tasks;
using System;
using System.Collections.Generic;

namespace ShogiBoard.ViewModels;

public partial class PositionAnalysisViewModel : ViewModelBase, IBoardSetViewModel
{
    public PlaybackViewModel<PositionAnalysisMove> PlaybackViewModel { get; }
    private IEngineCommunicationService EngineCommunicator { get; }
    private IPositionAnalysisService PositionAnalysisService { get; }
    private IDialogService DialogService { get; }
    private GameState GameState { get; set; }
    private GameRecordStore<PositionAnalysisMove> GameRecordStore { get; set; }
    public ObservableCollection<BoardRank> Board { get; set; }
    private EngineSessionStore EngineSessionStore { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TopPieceStand), nameof(BottomPieceStand), nameof(TopGameTime), nameof(BottomGameTime))]
    public partial bool IsFlipped { get; set; } = false;

    public ObservableCollection<PieceOnStand> TopPieceStand    => IsFlipped ? GameState.BlackPieceStand.Data : GameState.WhitePieceStand.Data;
    public ObservableCollection<PieceOnStand> BottomPieceStand => IsFlipped ? GameState.WhitePieceStand.Data : GameState.BlackPieceStand.Data;

    // TODO: read time from kifu, set it to GameRecordStore, and set them to TopGameTime, BottomGameTime
    public GameTime TopGameTime => new(0, 0, 0);
    public GameTime BottomGameTime => new(0, 0, 0);

    private IPosition? MoveFrom { get; set; } = null;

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
    }

    private async Task StartEngine()
    {
        try
        {
            if (GameState.InAGame) return;

            // It sends 'usi' and 'isready' to the engine.
            bool ok = await EngineCommunicator.StartAsync(ess: EngineSessionStore, responseReceived: s => EngineSessionStore.ResponseStacks.Push(s));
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
            await PostPositionAnalysis();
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
        PositionAnalysisService.InitGameState(gameState: GameState, inAGame: false, playerIsBlack: true, blackCanMovePiece: true);
        GameRecordStore.Reset();
    }

    public async Task ClickBoard(int col, int row)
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

    private void PositionAnalysisRecordSetNext(PositionAnalysisMove m, string pieceToTake)
    {
        Dictionary<int, UsiInfo> usiInfo = UsiParser.ExtractUsiInfos(EngineCommunicator.PopAllResponseStack(EngineSessionStore));
        GameRecord<PositionAnalysisMove> gr = new(
            move: m,
            pieceTaked: pieceToTake,
            usiInfo: usiInfo,
            byoyomiBlack: 0,
            timeControlMinBlack: 0,
            timeControlSecBlack: 0,
            byoyomiWhite: 0,
            timeControlMinWhite: 0,
            timeControlSecWhite: 0);

        GameRecordStore.LinkNext(gr);

        // TODO: implement View to show
        foreach(UsiInfo info in usiInfo.Values)
        {
            Console.WriteLine($">>>> {info.MultiPv}th");
            Console.WriteLine($"  >>>> score: {info.Score}");
            Console.WriteLine($"  >>>> moves: {info.Pv}");
        }
    }

    private async Task NextGameState(IPosition from, IPosition to, bool reverse, bool flip)
    {
        if (GameState.InAGame && !PositionAnalysisService.IsValidMove(from, to, GameState)) return;

        var move = new PositionAnalysisMove(from, to, reverse, flip);
        string pieceToTakeOrEmpty = to is Tile toTile ? GameState.Board.Get(rank: toTile.Ranks, file: toTile.Files) : string.Empty;
        if (PositionAnalysisService.TryApplyBoardDataNext(move.MoveFrom, move.MoveTo, move.DoReverse, GameState))
        {
            await PostPositionAnalysis();
            PositionAnalysisRecordSetNext(move, pieceToTakeOrEmpty);
        }
    }

    private async Task PostPositionAnalysis()
    {
        if (!GameState.InAGame) return;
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
            // TODO: handle resigne
        }
    }
}
using ShogiBoard.Services;
using ShogiBoard.Models;
using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Threading.Tasks;
using System;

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
    public TimerStore TimerStore { get; set; }
    private EngineSettingStore EngineSettingStore { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TopPieceStand), nameof(BottomPieceStand), nameof(TopGameTime), nameof(BottomGameTime))]
    public partial bool IsFlipped { get; set; } = false;

    public ObservableCollection<PieceOnStand> TopPieceStand    => IsFlipped ? GameState.BlackPieceStand.Data : GameState.WhitePieceStand.Data;
    public ObservableCollection<PieceOnStand> BottomPieceStand => IsFlipped ? GameState.WhitePieceStand.Data : GameState.BlackPieceStand.Data;

    public GameTime TopGameTime => IsFlipped ? TimerStore.BlackTimeLeft : TimerStore.WhiteTimeLeft;
    public GameTime BottomGameTime => IsFlipped ? TimerStore.WhiteTimeLeft : TimerStore.BlackTimeLeft;

    private IPosition? MoveFrom { get; set; } = null;

    public PositionAnalysisViewModel(
        PlaybackViewModel<PositionAnalysisMove> playbackViewModel,
        IEngineCommunicationService ecs, IPositionAnalysisService pas, IDialogService ds,
        GameState gameState, GameRecordStore<PositionAnalysisMove> gameRecordStore, TimerStore timerStore, EngineSettingStore engineSettingStore
    ) {
        PlaybackViewModel = playbackViewModel;
        EngineCommunicator = ecs;
        PositionAnalysisService  = pas;
        DialogService = ds;
        GameState = gameState;
        GameRecordStore = gameRecordStore;
        PositionAnalysisService.Init9DimBoardData(GameState);
        Board b = GameState.Board;
        Board = [b.A, b.B, b.C, b.D, b.E, b.F, b.G, b.H, b.I];
        TimerStore = timerStore;
        EngineSettingStore = engineSettingStore;
    }

    [RelayCommand]
    private async Task StartAnalysis()
    {
        if (GameState.InAGame)
        {
            await DialogService.ShowMessageAsync(title: "Error", "You can't initialize board while you are in a game", onCloseText: "ok", h: 120, w: 240);
            return;
        }
        try
        {
            await EngineCommunicator.StartAsync(EngineSettingStore.EnginePath);
            EngineCommunicator.NewGame();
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
        // TODO
        // if piece is same, flip it or reverse it
        bool reversePiece = false;
        bool samePosition = PositionAnalysisService.IsSamePosition(MoveFrom, pos);

        if (samePosition)
        {
            reversePiece = true;
        }

        if (!samePosition && PositionAnalysisService.IsSamePlayersPiece(MoveFrom, pos, GameState))
        {
            Console.WriteLine("same players piece");
            MoveFrom = pos;
            return;
        }

        bool flip = false;  // TODO : how to get flip from UI
        NextGameState(MoveFrom, pos, reversePiece, flip);

        MoveFrom = null;
    }

    public void ClickPieceStand(string piece)
    {
        PieceStandPosition psp = new(piece);
        MoveFrom = psp;
    }

    private void PositionAnalysisRecordSetNext(PositionAnalysisMove m, string pieceToTake)
    {
        int score = 0; // TODO
        GameRecord<PositionAnalysisMove> gr = new(
            move: m,
            pieceTaked: pieceToTake,
            score: score,
            byoyomiBlack: TimerStore.BlackTimeLeft.ByoyomiSec,
            timeControlMinBlack: TimerStore.BlackTimeLeft.TimeControlMin,
            timeControlSecBlack: TimerStore.BlackTimeLeft.TimeControlSec,
            byoyomiWhite: TimerStore.WhiteTimeLeft.ByoyomiSec,
            timeControlMinWhite: TimerStore.WhiteTimeLeft.TimeControlMin,
            timeControlSecWhite: TimerStore.WhiteTimeLeft.TimeControlSec);

        GameRecordStore.LinkNext(gr);
    }

    private void NextGameState(IPosition from, IPosition to, bool reverse, bool flip)
    {
        var move = new PositionAnalysisMove(from, to, reverse, flip);
        string pieceToTakeOrEmpty = to is Tile toTile ? GameState.Board.Get(rank: toTile.Ranks, file: toTile.Files) : string.Empty;
        if (PositionAnalysisService.TryApplyBoardDataNext(move.MoveFrom, move.MoveTo, move.DoReverse, GameState))
        {
            PositionAnalysisRecordSetNext(move, pieceToTakeOrEmpty);
            PositionAnalysisService.NextTurn(GameState);
        }
    }
}
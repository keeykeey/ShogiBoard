using System;
using System.Collections.ObjectModel;
using System.Collections.Generic;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ShogiBoard.Models;
using ShogiBoard.Stores;
using ShogiBoard.Services;
using System.Threading.Tasks;
using System.ComponentModel;

namespace ShogiBoard.ViewModels;

public partial class GameViewModel : ViewModelBase, IBoardSetViewModel
{
    public PlaybackViewModel<Move> PlaybackViewModel { get; }
    private IEngineCommunicationService EngineCommunicator { get; }
    private IGameService GameService { get; }
    private IDialogService DialogService { get; }
    private ITimerService TimerService { get; }
    private GameState GameState { get; set; }
    private GameRecordStore<Move> GameRecordStore { get; set; }
    public ObservableCollection<BoardRank> Board { get; set; }
    public TimerStore TimerStore { get; set; }
    private EngineSessionStore EngineSessionStore { get; set; }
    public DesignStore DesignStore { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TopPieceStand), nameof(BottomPieceStand))]
    public partial bool IsFlipped { get; set; } = false;
    partial void OnIsFlippedChanged(bool value) => UpdateGameTimeStrings();

    public ObservableCollection<PieceOnStand> TopPieceStand    => IsFlipped ? GameState.BlackPieceStand.Data : GameState.WhitePieceStand.Data;
    public ObservableCollection<PieceOnStand> BottomPieceStand => IsFlipped ? GameState.WhitePieceStand.Data : GameState.BlackPieceStand.Data;

    [ObservableProperty]
    public partial string TopGameTime { get; set;} = "0:00/00:00:00";
    [ObservableProperty]
    public partial string BottomGameTime { get; set; } = "0:00/00:00:00";

    public GameViewModel(
        PlaybackViewModel<Move> playbackViewModel,
        IEngineCommunicationService ecs, IGameService gs, IDialogService ds, ITimerService timerService,
        DesignStore designStore, BoardContextStore<Move> bcs,
        TimerStore timerStore, EngineSessionStore engineSessionStore
    ) {
        PlaybackViewModel = playbackViewModel;
        EngineCommunicator = ecs;
        GameService  = gs;
        DialogService  = ds;
        TimerService = timerService;
        GameState = bcs.State;
        GameRecordStore = bcs.Records;
        GameService.Init9DimBoardData(GameState);
        Board b = GameState.Board;
        Board = [b.A, b.B, b.C, b.D, b.E, b.F, b.G, b.H, b.I];
        TimerStore = timerStore;
        EngineSessionStore = engineSessionStore;
        DesignStore = designStore;

        TimerStore.BlackTimeLeft.PropertyChanged += MonitorTimerStoreChanged;
        TimerStore.WhiteTimeLeft.PropertyChanged += MonitorTimerStoreChanged;
    }

    private void MonitorTimerStoreChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(GameTime.UITime)) UpdateGameTimeStrings();
    }

    private void UpdateGameTimeStrings()
    {
        TopGameTime = IsFlipped ? TimerStore.BlackTimeLeft.UITime : TimerStore.WhiteTimeLeft.UITime;
        BottomGameTime = IsFlipped ? TimerStore.WhiteTimeLeft.UITime : TimerStore.BlackTimeLeft.UITime;
    }

    private IPosition? MoveFrom { get; set; } = null;

    [RelayCommand]
    private async Task NewGame()
    {
        if (GameState.InAGame)
        {
            bool ok = await DialogService.ShowConfirmAsync(title: "Start new game", "Are you sure you quit current game and start new?", yes: "yes", no: "no", h: 120, w: 240);
            if (!ok) return;

            EngineCommunicator.GameDraw(EngineSessionStore);
        }

        bool started = await StartEngine();
        if (!started) return;

        bool playerIsBlack = await DialogService.ShowConfirmAsync(title: "black or white", "Choose black or white", yes: "black", no: "white", h: 120, w: 240);

        IsFlipped = !playerIsBlack;
        GameService.InitGameState(gameState: GameState, inAGame: true, playerIsBlack: playerIsBlack, blackCanMovePiece: true);
        TimerStore.Reset();
        
        GameRecordStore.Reset();

        EngineCommunicator.NewGame(EngineSessionStore);
        TimerService.RestartTimer(timerStore: TimerStore, turnIsBlack: GameState.BlackCanMovePiece, TimeLose);

        if (!playerIsBlack)
        {
            await HandleBestMoveFromEngine();
        }
    }

    [RelayCommand]
    private void GameEnd()
    {
        TimerService.StopTimer(timerStore: TimerStore);
        GameState.InAGame = false;
        EngineCommunicator.GameDraw(EngineSessionStore);
        EngineCommunicator.Quit(EngineSessionStore);
        ClearMoveFrom();
    }

    [RelayCommand]
    private void FlipBoard()
    {
        IsFlipped = !IsFlipped;
    }

    [RelayCommand]
    private async Task InitializeBoard()
    {
        if (GameState.InAGame)
        {
            await DialogService.ShowMessageAsync(title: "Error", "You can't initialize board while you are in a game", onCloseText: "ok", h: 120, w: 240);
            return;
        }
        GameService.InitGameState(gameState: GameState, inAGame: false, playerIsBlack: true, blackCanMovePiece: true);
        GameRecordStore.Reset();
    }

    public string ExportKifu()
    {
        GameState stateForKifu = new();
        GameService.InitGameState(stateForKifu, true, true, true);
        string kifu = KifuExporter.CreateHirateKifuFormatText(GameRecordStore.GameRecordHead, stateForKifu, GameService);
        return kifu;
    }

    private async Task<bool> StartEngine()
    {
        if (EngineSessionStore.EnginePath == string.Empty)
        {
            await DialogService.ShowMessageAsync(title: "Engine is not selected", message: "Please select engine path", onCloseText: "ok", h: 120, w: 240);
            return false;
        }

        try
        {
            await EngineCommunicator.StartAsync(EngineSessionStore, s => Console.WriteLine($"Response: {s}"));
            return true;
        }
        catch (TimeoutException e)
        {
            await DialogService.ShowMessageAsync(title: "Start engine timeout", message: $"Please check if engine is valid.\nError message: {e.Message}", onCloseText: "ok", h: 120, w: 240);
            return false;
        }
        catch (Exception e)
        {
            await DialogService.ShowMessageAsync(title: "Start engine failed", message: $"Error message: {e.Message}", onCloseText: "ok", h: 120, w: 240);
            return false;
        }
    }

    public async Task ClickBoard(int col, int row)
    {
        if (!GameState.PlayerCanMovePiece) return;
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

        if (GameService.IsSamePlayersPiece(MoveFrom, pos, GameState))
        {
            Console.WriteLine("same players piece");
            MoveFrom = pos;
            return;
        }

        if (!GameService.IsValidMove(MoveFrom, pos, GameState))
        {
            Console.WriteLine("not valid move");
            ClearMoveFrom();
            return;
        }


        bool playerDoPromote = false;
        if (MoveFrom is Tile from)
        {
            string fpiece = GameState.Board.Get(rank: from.Ranks, file: from.Files);
            IMovement movement = PieceMovementFactory.Get(fpiece);
            if (movement.MustPromote(from, pos))
            {
                playerDoPromote = true;
            }
            else if (movement.CanPromote(from, pos))
            {
                bool res = int.TryParse(DesignStore.PieceWidth, out int pieceWidth);
                if (!res) pieceWidth = 40;
                playerDoPromote = await DialogService.ShowAskPromoteAsync(piece: fpiece, pieceAssetDir: DesignStore.PieceAssetDir, pieceWidth: pieceWidth);
            }
        }
        else if (MoveFrom is PieceStandPosition) { /* Nothing need to do */ }
        else
        {
            throw new Exception($"Unexpected type of MoveFrom: {MoveFrom.GetType()}");
        }

        NextGameState(MoveFrom, pos, playerDoPromote);

        if (GameState.InAGame)
        {
            await HandleBestMoveFromEngine();
        }
        MoveFrom = null;
    }

    public void ClickPieceStand(string piece)
    {
        if (!GameState.PlayerCanMovePiece) return;
        PieceStandPosition psp = new(piece);
        MoveFrom = psp;
    }

    private void ClearMoveFrom()
    {
        MoveFrom = null;
    }

    private void GameRecordSetNext(Move m, string pieceToTake)
    {
        GameRecord<Move> gr = new(
            move: m,
            resigned: false,
            pieceTaked: pieceToTake,
            score: null,
            blackTime: TimerStore.BlackTimeLeft.UITime,
            whiteTime: TimerStore.WhiteTimeLeft.UITime);

        GameRecordStore.LinkNext(gr);
    }

    private void NextGameState(IPosition from, Tile to, bool playerDoPromote)
    {
        var move = new Move(from, to, playerDoPromote);
        string pieceToTakeOrEmpty = GameState.Board.Get(rank: to.Ranks, file: to.Files);

        GameService.BoardDataNext(move.MoveFrom, move.MoveTo, move.DoPromote, GameState);
        GameRecordSetNext(move, pieceToTakeOrEmpty);

        if (GameState.InAGame)
        {
            TimerService.RestartTimer(timerStore: TimerStore, turnIsBlack: GameState.BlackCanMovePiece, TimeLose);
        }
    }

    private async Task HandleBestMoveFromEngine()
    {
        try
        {
            IEnumerable<Move> moves = GameRecordStore.Moves();
            string sfen = SfenService.CreateSfen(moves);
            string bestMoveResponse = await EngineCommunicator.SendSfen(
                EngineSessionStore,
                sfen,
                TimerStore.BlackTimeLeft.TimeControlMiliSec,
                TimerStore.WhiteTimeLeft.TimeControlMiliSec,
                GameState.PlayerIsBlack ? TimerStore.WhiteTimeLeft.ByoyomiMiliSec : TimerStore.BlackTimeLeft.ByoyomiMiliSec);
            string bestMove = UsiParser.ParseBestmove(bestMoveResponse);

            if (bestMove == UsiMessage.RESIGN)
            {
                GameState.InAGame = false;
                TimerService.StopTimer(TimerStore);
                await DialogService.ShowMessageAsync(title: "Game end", message: "You win !", onCloseText: "ok", h: 120, w: 200);
            }
            else
            {
                Move bm = new(bestMove, GameState.BlackCanMovePiece);
                string pieceToTakeOrEmpty = GameState.Board.Get(rank: bm.MoveTo.Ranks, file: bm.MoveTo.Files);
                GameService.BoardDataNext(bm.MoveFrom, bm.MoveTo, bm.DoPromote, GameState);
                GameRecordSetNext(bm, pieceToTakeOrEmpty);
                if (GameState.InAGame)
                {
                    TimerService.RestartTimer(TimerStore, GameState.BlackCanMovePiece, TimeLose);
                }
            }
        }
        catch (Exception e)
        {
            Console.WriteLine($"HandleBestMoveFromEngine failed {e.Message}");
            GameState.InAGame = false;
        }
    }

    private async Task TimeLose()
    {
        GameEnd();
        await DialogService.ShowMessageAsync(title: "Game End", message: "You lose", onCloseText: "ok", h: 120, w: 200);
    }
}

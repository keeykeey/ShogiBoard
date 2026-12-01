using ShogiBoard.Services;
using ShogiBoard.Models;
using CommunityToolkit.Mvvm.Input;

namespace ShogiBoard.ViewModels;

public abstract partial class PlaybackViewModelBase : ViewModelBase
{
    private const int SafeGuard = 500;

    protected abstract bool StepPrev();

    protected abstract bool StepNext();

    [RelayCommand]
    private void OnPlayBackPrev() => StepPrev();

    [RelayCommand]
    private void OnPlayBackNext() => StepNext();

    [RelayCommand]
    private void OnPlayBackStart()
    {
        for (int i = 0; i < SafeGuard && StepPrev(); i++) { }
    }

    [RelayCommand]
    private void OnPlayBackLast()
    {
        for (int i = 0; i < SafeGuard && StepNext(); i++) { }
    }
}

public class PlaybackViewModel<TMove>(
    GameState gameState, GameRecordStore<TMove> gameRecordStore, IMoveApplier<TMove> moveApplier
) : PlaybackViewModelBase {
    private GameState GameState { get; } = gameState;
    private GameRecordStore<TMove> GameRecordStore { get; } = gameRecordStore;
    private IMoveApplier<TMove> MoveApplier { get; } = moveApplier;

    protected override bool StepPrev()
    {
        IGameRecord current = GameRecordStore.GameRecordCurrent;
        if (current is GameRecordTail && current.GetPrev() is IGameRecord beforeTail)
        {
            current = beforeTail;
            GameRecordStore.GameRecordCurrent = beforeTail;
        }

        if (current is not GameRecord<TMove> gr) return false;

        MoveApplier.Prev(gr, GameState);

        IGameRecord? prev = gr.GetPrev();
        if (prev is not null)
        {
            GameRecordStore.GameRecordCurrent = prev;
        }
        return true;
    }

    protected override bool StepNext()
    {
        if (GameRecordStore.GameRecordCurrent.GetNext() is not GameRecord<TMove> next) return false;

        MoveApplier.Next(next, GameState);
        GameRecordStore.GameRecordCurrent = next;
        return true;
    }
}

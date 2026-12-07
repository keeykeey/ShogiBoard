using ShogiBoard.Services;
using ShogiBoard.Models;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.ComponentModel;

namespace ShogiBoard.ViewModels;

public abstract partial class PlaybackViewModelBase : ViewModelBase
{
    private const int SafeGuard = 500;

    protected abstract bool StepPrev();

    protected abstract bool StepNext();

    [ObservableProperty]
    public partial bool ClickedToggle { get; set; } = false;

    [RelayCommand]
    private void OnPlayBackPrev() { StepPrev(); ClickedToggle = !ClickedToggle; }

    [RelayCommand]
    private void OnPlayBackNext() { StepNext(); ClickedToggle = !ClickedToggle; }

    [RelayCommand]
    private void OnPlayBackStart()
    {
        for (int i = 0; i < SafeGuard && StepPrev(); i++) { }
        ClickedToggle = !ClickedToggle;
    }

    [RelayCommand]
    private void OnPlayBackLast()
    {
        for (int i = 0; i < SafeGuard && StepNext(); i++) { }
        ClickedToggle = !ClickedToggle;
    }
}

public class PlaybackViewModel<TMove>(
    BoardContextStore<TMove> bcs,
    IMoveApplier<TMove> moveApplier
) : PlaybackViewModelBase {
    private GameState GameState { get; } = bcs.State;
    private GameRecordStore<TMove> GameRecordStore { get; } = bcs.Records;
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

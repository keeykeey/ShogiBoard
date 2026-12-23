using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ShogiBoard.Models;
using ShogiBoard.Services;
namespace ShogiBoard.ViewModels;

public partial class MainViewModel : ViewModelBase
{
    [ObservableProperty]
    public partial ObservableObject CurrentContent { get; set;}
    public SettingViewModel SettingViewModel { get; set; }
    public GameViewModel GameViewModel { get; set; }
    public PositionAnalysisViewModel PositionAnalysisViewModel { get; set; }

    private IEngineCommunicationService EngineCommunicator { get; set; }
    private ITimerService TimerService { get; }
    public DesignStore DesignStore { get; }
    private EngineSessionStore EngineSessionStore { get; set; }
    public TimerStore TimerStore { get; set; }

    public MainViewModel(
        SettingViewModel svm, PositionAnalysisViewModel pavm, GameViewModel gvm,
        IEngineCommunicationService ecs, ITimerService tservice,
        DesignStore designStore, EngineSessionStore ess, TimerStore tstore
    ) {
        SettingViewModel = svm;
        GameViewModel = gvm;
        PositionAnalysisViewModel = pavm;
        CurrentContent = SettingViewModel;
        EngineCommunicator = ecs;
        TimerService = tservice;
        DesignStore = designStore;
        EngineSessionStore = ess;
        TimerStore = tstore;
    }

    [RelayCommand]
    private void GoToSettings()
    {
        CurrentContent = SettingViewModel;
    }

    [RelayCommand]
    private void GoToPositionAnalysis()
    {
        CurrentContent = PositionAnalysisViewModel;
    }

    [RelayCommand]
    private void GoToGame()
    {
        CurrentContent = GameViewModel;
    }

    public void KillEngine()
    {
        TimerService.StopTimer(timerStore: TimerStore);
        EngineCommunicator.Kill(EngineSessionStore);
    }
}

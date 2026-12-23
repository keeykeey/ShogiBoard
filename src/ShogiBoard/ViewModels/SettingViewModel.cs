using System.Collections.ObjectModel;
using ShogiBoard.Models;
using ShogiBoard.Stores;

namespace ShogiBoard.ViewModels;

public partial class SettingViewModel(EngineSessionStore engineSessionStore, TimerStore timerStore, DesignStore designStore) : ViewModelBase
{
    public TimerStore TimerStore { get; set; } = timerStore;
    public DesignStore DesignStore { get; set; } = designStore;
    private EngineSessionStore EngineSessionStore { get; set; } = engineSessionStore;
    public ObservableCollection<int> Byoyomi { get; } = [5, 10, 30, 60];
    public ObservableCollection<int> TimeMinutes { get; } = [0, 5, 10, 15, 30, 60, 120, 180];
    public ObservableCollection<SelectOption> BoardAssetDirs { get; } = [new("Default", "通常"), new("Dark", "ダーク")];
    public ObservableCollection<SelectOption> PieceAssetDirs { get; } = [new("Default", "通常"), new("Dark", "ダーク")];
    public ObservableCollection<SelectOption> BoardSizeList { get; } = [new("Default", "通常"), new("Big", "大"), new("Small", "小")];

    public void SetEnginePath(string path)
    {
        EngineSessionStore.EnginePath = path;
    }
}
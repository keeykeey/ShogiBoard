using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Microsoft.Extensions.DependencyInjection;
using ShogiBoard.Services;
using ShogiBoard.ViewModels;
using ShogiBoard.Views;
using ShogiBoard.Models;

namespace ShogiBoard;

public partial class App : Application
{
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        var service = new ServiceCollection();
        service.AddSingleton<GameState>();
        service.AddSingleton<GameRecordStore<PositionAnalysisMove>>();
        service.AddSingleton<GameRecordStore<Move>>();
        service.AddSingleton<TimerStore>();
        service.AddSingleton<UsiCommunication>();
        service.AddSingleton<EngineSettingStore>();
        service.AddTransient<IEngineCommunicationService, EngineCommunicationService>();
        service.AddTransient<IPositionAnalysisService, PositionAnalysisService>();
        service.AddTransient<IGameService, GameService>();
        service.AddTransient<IDialogService, DialogService>();
        service.AddTransient<ITimerService, TimerService>();
        service.AddTransient<PositionAnalysisViewModel>();
        service.AddTransient<GameViewModel>();
        service.AddTransient<IMoveApplier<PositionAnalysisMove>, PositionAnalysisMoveApplier>();
        service.AddTransient<IMoveApplier<Move>, MoveApplier>();
        service.AddTransient<PlaybackViewModel<PositionAnalysisMove>>();
        service.AddTransient<PlaybackViewModel<Move>>();
        service.AddTransient<SettingViewModel>();
        service.AddTransient<MainViewModel>();

        var provider = service.BuildServiceProvider();

        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.MainWindow = new MainWindow
            {
                DataContext = provider.GetRequiredService<MainViewModel>()
            };
        }

        base.OnFrameworkInitializationCompleted();
    }
}
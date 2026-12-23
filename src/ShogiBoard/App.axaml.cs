using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Microsoft.Extensions.DependencyInjection;
using ShogiBoard.Services;
using ShogiBoard.ViewModels;
using ShogiBoard.Views;
using ShogiBoard.Models;
using ShogiBoard.Stores;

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
        // store
        service.AddSingleton<DesignStore>();
        service.AddSingleton<TimerStore>();
        service.AddSingleton<BoardContextStore<PositionAnalysisMove>>();
        service.AddSingleton<BoardContextStore<Move>>();
        service.AddSingleton<EngineSessionStore>();
        // service
        service.AddTransient<IEngineCommunicationService, EngineCommunicationService>();
        service.AddTransient<IPositionAnalysisService, PositionAnalysisService>();
        service.AddTransient<IGameService, GameService>();
        service.AddTransient<IDialogService, DialogService>();
        service.AddTransient<ITimerService, TimerService>();
        service.AddTransient<IMoveApplier<PositionAnalysisMove>, PositionAnalysisMoveApplier>();
        service.AddTransient<IMoveApplier<Move>, MoveApplier>();
        // view model
        service.AddTransient<PositionAnalysisViewModel>();
        service.AddTransient<GameViewModel>();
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
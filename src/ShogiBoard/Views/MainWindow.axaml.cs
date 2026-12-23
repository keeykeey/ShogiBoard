using System;
using Avalonia.Controls;
using ShogiBoard.ViewModels;
using ShogiBoard.Models;
using System.ComponentModel;

namespace ShogiBoard.Views;

public partial class MainWindow : Window
{
    private DesignStore? _designStore;
    private const double BaseWidth = 920;
    private const double BaseHeight = 620;
    private const double BaseBoardWidth = 400;

    public MainWindow()
    {
        InitializeComponent();
        Width = BaseWidth;
        Height = BaseHeight;
        Closed += OnCloseMainWindow;
        AppDomain.CurrentDomain.UnhandledException += OnUnhandledException;
    }

    private void OnCloseMainWindow(object? sender, EventArgs arg)
    {
        if (DataContext is MainViewModel vm)
        {
            vm.KillEngine();
        }
    }

    private void OnUnhandledException(object? sender, EventArgs arg)
    {
        if (DataContext is MainViewModel vm)
        {
            vm.KillEngine();
        }
    }

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);

        if (_designStore is not null)
            _designStore.PropertyChanged -= OnDesignStoreChanged;

        _designStore = (DataContext as MainViewModel)?.DesignStore;

        if (_designStore is not null)
            _designStore.PropertyChanged += OnDesignStoreChanged;
    }

    private void OnDesignStoreChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(DesignStore.BoardSize) || _designStore is null) return;
        if (WindowState != WindowState.Normal) return; // when size is already Maximum, do nothing.

        var delta = double.Parse(_designStore.BoardWidth) - BaseBoardWidth;
        Width = BaseWidth + delta;
        Height = BaseHeight + delta;
    }
}
using Avalonia.Controls;
using Avalonia.Input;
using ShogiBoard.ViewModels;

namespace ShogiBoard.Views.Dialog;

public partial class AskPromote : Window
{
    public AskPromote()
    {
        InitializeComponent();
    }

    private async void OnPromote(object? sender, PointerPressedEventArgs e)
    {
        if (DataContext is AskPromoteViewModel vm)
        {
            vm.SelectDoPromote(true);
        }
    }

    private async void OnNotPromote(object? sender, PointerPressedEventArgs e)
    {
        if (DataContext is AskPromoteViewModel vm)
        {
            vm.SelectDoPromote(false);
        }
    }
}

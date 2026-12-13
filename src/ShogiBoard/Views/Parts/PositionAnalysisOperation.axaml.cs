using Avalonia.Controls;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using ShogiBoard.ViewModels;

namespace ShogiBoard.Views.Parts;

public partial class PositionAnalysisOperation : UserControl
{
    public PositionAnalysisOperation()
    {
        InitializeComponent();
    }

    public async void ReadKifuFile(object sender, RoutedEventArgs args)
    {
        // Get top level from the current control. Alternatively, you can use Window reference instead.
        var topLevel = TopLevel.GetTopLevel(this);
        if (topLevel is null) return;

        // Start async operation to open the dialog.
        var files = await topLevel.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Select Kifu",
            AllowMultiple = false
        });

        if (files.Count >= 1)
        {
            string path = files[0].Path.AbsolutePath;
            if (DataContext is PositionAnalysisViewModel vm)
            {
                vm.ReadKifuFile(path);
            }
        }
    }

    public async void ReadKifuFromClipBoard(object sender, RoutedEventArgs args)
    {
        var topLevel = TopLevel.GetTopLevel(this);
        if (topLevel?.Clipboard is not null)
        {
            string? _text = await topLevel.Clipboard.TryGetTextAsync();
            if (DataContext is PositionAnalysisViewModel vm && _text is string text)
            {
                vm.ReadKifuText(text);
            }
        }
    }
}
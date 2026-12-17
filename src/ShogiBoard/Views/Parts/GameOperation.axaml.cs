using System.IO;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using ShogiBoard.ViewModels;

namespace ShogiBoard.Views.Parts;

public partial class GameOperation : UserControl
{
    public GameOperation()
    {
        InitializeComponent();
    }

    public async void SaveKifuFile(object sender, RoutedEventArgs args)
    {
        // Get top level from the current control. Alternatively, you can use Window reference instead.
        var topLevel = TopLevel.GetTopLevel(this);
        if (topLevel is null) return;

        // Start async operation to open the dialog.
        var file = await topLevel.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = "Save kifu file",
            SuggestedFileName = "sample.kif",
            DefaultExtension = ".kif",
            FileTypeChoices =
            [
                FilePickerFileTypes.TextPlain,
                new FilePickerFileType("kif file") { Patterns = ["*.kif"] },
                FilePickerFileTypes.All
            ]
        });

        if (file is not null)
        {
            await using var stream = await file.OpenWriteAsync();
            await using var writer = new StreamWriter(stream);
            if (DataContext is GameViewModel vm)
            {
                string kifu = vm.ExportKifu();
                await writer.WriteAsync(kifu);
            }
        }
    }
}
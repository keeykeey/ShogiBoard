using Avalonia.Controls;
using CommunityToolkit.Mvvm.Input;

namespace ShogiBoard.ViewModels;

public partial class AskPromoteViewModel(
    Window dialog,
    string piece,
    string pieceAssetDir
    ) : ViewModelBase
{
    public Window Dialog = dialog;
    public string Piece { get; } = piece;
    public string PiecePromote { get; } = $"+{piece}";
    public string PieceAssetDir { get; set; } = pieceAssetDir;

    [RelayCommand]
    private void ClickPromote() => Dialog.Close(true);

    [RelayCommand]
    private void ClickNotPromote() => Dialog.Close(false);

    public void SelectDoPromote(bool doPromote) {
        Dialog.Close(doPromote);
    }
}
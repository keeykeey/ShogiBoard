using Avalonia.Controls;
using CommunityToolkit.Mvvm.Input;

namespace ShogiBoard.ViewModels;

public partial class AskPromoteViewModel : ViewModelBase
{
    public Window Dialog;
    public string Piece { get; }
    public string PiecePromote { get; }
    public string PieceAssetDir { get; set; }
    public int Width { get; }
    public int Height { get; }
    public int PieceWidth { get; }

    public AskPromoteViewModel(
        Window dialog,
        string piece,
        string pieceAssetDir,
        int pieceWidth)
    {
        Dialog = dialog;
        string _piece = piece.Length > 0 ? char.ToUpper(piece[0]).ToString() : " ";
        Piece = _piece;
        PiecePromote = $"+{_piece}";
        PieceAssetDir = pieceAssetDir;
        Width = pieceWidth * 2 + 20;
        Height = pieceWidth * 2 + 20;
        PieceWidth = pieceWidth;
    }

    [RelayCommand]
    private void ClickPromote() => Dialog.Close(true);

    [RelayCommand]
    private void ClickNotPromote() => Dialog.Close(false);

    public void SelectDoPromote(bool doPromote) {
        Dialog.Close(doPromote);
    }
}
using CommunityToolkit.Mvvm.ComponentModel;

namespace ShogiBoard.Stores;

public partial class DesignStore: ObservableObject
{
    [ObservableProperty]
    public partial string BoardAssetDir { get; set; } = "Default";

    [ObservableProperty]
    public partial string PieceAssetDir { get; set; } = "Default";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(BoardWidth))]
    [NotifyPropertyChangedFor(nameof(PieceWidth))]
    [NotifyPropertyChangedFor(nameof(PieceHeight))]
    [NotifyPropertyChangedFor(nameof(BoardGridWidth))]
    public partial string BoardSize { get; set; } = "Default";

    public string BoardWidth
    {
        get => BoardSize == "Default" ? "400"
            : BoardSize == "Big" ? "484"
            : BoardSize == "Small" ? "364"
            : "400";
    }

    public string PieceWidth
    {
        get => BoardSize == "Default" ? "36"
            : BoardSize == "Big" ? "44"
            : BoardSize == "Small" ? "32"
            : "36";
    }

    public string PieceHeight
    {
        get => BoardSize == "Default" ? "36"
            : BoardSize == "Big" ? "45"
            : BoardSize == "Small" ? "32"
            : "36";
    }

    public string BoardGridWidth
    {
        get => BoardSize == "Default" ? "360"
            : BoardSize == "Big" ? "432"
            : BoardSize == "Small" ? "324"
            : "360";
    }
}

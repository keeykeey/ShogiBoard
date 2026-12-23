using System.Collections.ObjectModel;
using System.Threading.Tasks;
using ShogiBoard.Models;
using ShogiBoard.Stores;

namespace ShogiBoard.ViewModels;

public interface IBoardSetViewModel
{
    ObservableCollection<PieceOnStand> TopPieceStand { get; }
    ObservableCollection<PieceOnStand> BottomPieceStand { get; }
    string TopGameTime { get; }
    string BottomGameTime { get; }
    ObservableCollection<BoardRank> Board { get; set; }
    bool IsFlipped { get; set; }
    Task ClickBoard(int col, int row);
    void ClickPieceStand(string piece);
    DesignStore DesignStore { get; }
}
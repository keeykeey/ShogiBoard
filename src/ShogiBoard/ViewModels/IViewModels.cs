using System.Collections.ObjectModel;
using System.Threading.Tasks;
using ShogiBoard.Models;

namespace ShogiBoard.ViewModels;

public interface IBoardSetViewModel
{
    ObservableCollection<PieceOnStand> TopPieceStand { get; }
    ObservableCollection<PieceOnStand> BottomPieceStand { get; }
    GameTime TopGameTime { get; }
    GameTime BottomGameTime { get; }
    ObservableCollection<BoardRank> Board { get; set; }
    bool IsFlipped { get; set; }
    Task ClickBoard(int col, int row);
    void ClickPieceStand(string piece);
}
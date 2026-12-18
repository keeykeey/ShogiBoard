namespace ShogiBoard.Models;

// 1 ７六歩(77)   ( 0:03/00:00:03)
// 121 ６八銀打   ( 0:15/00:09:40)
// 106 ４八角成(15)   ( 0:15/00:05:45)
// 106 ４八角不成(15)   ( 0:15/00:05:45)
// 98 投了
public struct KifuMoveRecord(int turn = 0, PositionAnalysisMove? positionAnalysisMove = null, bool resigned = false, string byoyomi = "", string time = "")
{
    public int Turn { get; set;} = turn;
    public PositionAnalysisMove? Move { get; set;} = positionAnalysisMove;
    public bool Resigned { get; set;} = resigned;
    public string Byoyomi { get; set;} = byoyomi;
    public string Time { get; set;} = time;

    public readonly string TimeForUI => $"{Byoyomi}/{Time}";
}

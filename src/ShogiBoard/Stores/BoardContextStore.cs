using ShogiBoard.Models;

namespace ShogiBoard.Stores;

public class BoardContextStore<TMove>
{
    public GameState State { get; } = new();
    public GameRecordStore<TMove> Records { get; } = new();
}

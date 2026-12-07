using ShogiBoard.Models;

namespace ShogiBoard.Services;

/// <summary>
/// Applies (Next) or rolls back (Prev) a single recorded move on the GameState.
/// </summary>
public interface IMoveApplier<TMove>
{
    void Next(GameRecord<TMove> record, GameState state);
    void Prev(GameRecord<TMove> record, GameState state);
}

public class MoveApplier(IGameService gs) : IMoveApplier<Move>
{
    private IGameService GameService { get; } = gs;

    public void Next(GameRecord<Move> record, GameState state)
    {
        GameService.BoardDataNext(
            from: record.Move.MoveFrom,
            to: record.Move.MoveTo,
            promote: record.Move.DoPromote,
            state: state
        );
    }

    public void Prev(GameRecord<Move> record, GameState state)
    {
        GameService.BoardDataPrev(
            from: record.Move.MoveTo,  // intentionally swapped because this process rolls back the state.
            to: record.Move.MoveFrom,  // intentionally swapped because this process rolls back the state.
            promoted: record.Move.DoPromote,
            pieceTaked: record.PieceTaked,
            state: state
        );
    }
}

public class PositionAnalysisMoveApplier(IPositionAnalysisService pas) : IMoveApplier<PositionAnalysisMove>
{
    private IPositionAnalysisService PositionAnalysisService { get; } = pas;

    public void Next(GameRecord<PositionAnalysisMove> record, GameState state)
    {
        PositionAnalysisService.TryApplyBoardDataNext(
            from: record.Move.MoveFrom,
            to: record.Move.MoveTo,
            reverse: record.Move.DoReverse,
            state: state
        );
    }

    public void Prev(GameRecord<PositionAnalysisMove> record, GameState state)
    {
        PositionAnalysisService.TryApplyBoardDataPrev(
            from: record.Move.MoveTo,  // intentionally swapped because this process rolls back the state.
            to: record.Move.MoveFrom,  // intentionally swapped because this process rolls back the state.
            reversed: record.Move.DoReverse,
            pieceTaked: record.PieceTaked,
            state: state
        );
    }
}

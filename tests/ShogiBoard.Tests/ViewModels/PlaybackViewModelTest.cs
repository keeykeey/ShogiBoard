using ShogiBoard.Models;
using ShogiBoard.Stores;
using ShogiBoard.Services;
using ShogiBoard.ViewModels;

namespace ShogiBoard.Tests.ViewModels;

public class PlaybackViewModelTest
{
    private class FakeApplier<TMove> : IMoveApplier<TMove>
    {
        public List<string> Calls { get; } = [];
        public void Next(GameRecord<TMove> record, GameState state) => Calls.Add($"next:{record.PieceTaked}");
        public void Prev(GameRecord<TMove> record, GameState state) => Calls.Add($"prev:{record.PieceTaked}");
    }

    private static (PlaybackViewModel<PositionAnalysisMove> vm, GameRecordStore<PositionAnalysisMove> store, FakeApplier<PositionAnalysisMove> applier) Setup(int moves)
    {
        var boardContextStore = new BoardContextStore<PositionAnalysisMove>();
        for (int i = 1; i <= moves; i++)
        {
            var m = new PositionAnalysisMove(new Tile(7, 7), new Tile(7, 6), Reverse: false, Flip: false);
            boardContextStore.Records.LinkNext(new GameRecord<PositionAnalysisMove>(m, false, pieceTaked: $"{i}"));
        }
        var applier = new FakeApplier<PositionAnalysisMove>();
        return (new PlaybackViewModel<PositionAnalysisMove>(boardContextStore, applier), boardContextStore.Records, applier);
    }

    [Fact]
    public void PlayBackPrevNext_PositionAnalysisMove_UsesApplier()
    {
        var (vm, store, applier) = Setup(2);

        vm.PlayBackPrevCommand.Execute(null);
        vm.PlayBackPrevCommand.Execute(null);
        Assert.IsType<GameRecordHead>(store.GameRecordCurrent);

        vm.PlayBackPrevCommand.Execute(null); // no-op at head
        vm.PlayBackNextCommand.Execute(null);

        Assert.Equal(["prev:2", "prev:1", "next:1"], applier.Calls);
        Assert.Equal("1", ((GameRecord<PositionAnalysisMove>)store.GameRecordCurrent).PieceTaked);
    }

    [Fact]
    public void PlayBackStartLast_StopsAtEnds()
    {
        var (vm, store, applier) = Setup(3);

        vm.PlayBackStartCommand.Execute(null);
        Assert.IsType<GameRecordHead>(store.GameRecordCurrent);

        vm.PlayBackLastCommand.Execute(null);
        Assert.Equal("3", ((GameRecord<PositionAnalysisMove>)store.GameRecordCurrent).PieceTaked);

        Assert.Equal(["prev:3", "prev:2", "prev:1", "next:1", "next:2", "next:3"], applier.Calls);
    }
}

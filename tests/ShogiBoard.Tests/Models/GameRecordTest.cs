using ShogiBoard.Models;

namespace ShogiBoard.Tests.Models;

public class GameRecordTest
{
    [Fact]
    public void GameRecord_ConstructTest()
    {
        Move m = new("5a5b", false);
        UsiInfo info = new(depth: 1, multipv: 1, score: 100, pv: "4a3b", true, false);
        Dictionary<int, UsiInfo> dict = [];
        dict[1] = info;
        GameRecord<Move> gr = new(
            move: m, resigned: false, pieceTaked: "p", score: 100,
            byoyomiBlack: 1, timeControlMinBlack: 2, timeControlSecBlack: 3,
            byoyomiWhite: 4, timeControlMinWhite: 5, timeControlSecWhite: 6);
        Assert.Equal(m, gr.Move);
        Assert.False(gr.Resigned);
        Assert.Equal("p", gr.PieceTaked);
        Assert.Equal(100, gr.Score);
        Assert.Equal(dict[1], info);
        Assert.Equal(1, gr.ByoyomiBlack);
        Assert.Equal(2, gr.TimeControlMinBlack);
        Assert.Equal(3, gr.TimeControlSecBlack);
        Assert.Equal(4, gr.ByoyomiWhite);
        Assert.Equal(5, gr.TimeControlMinWhite);
        Assert.Equal(6, gr.TimeControlSecWhite);

        GameRecord<Move> gr2 = new(m, resigned: true);
        Assert.Equal(m, gr2.Move);
        Assert.True(gr2.Resigned);
        Assert.Equal(string.Empty, gr2.PieceTaked);
        Assert.Null(gr2.Score);
        Assert.Null(gr2.ByoyomiBlack);
        Assert.Null(gr2.TimeControlMinBlack);
        Assert.Null(gr2.TimeControlSecBlack);
        Assert.Null(gr2.ByoyomiWhite);
        Assert.Null(gr2.TimeControlMinWhite);
        Assert.Null(gr2.TimeControlSecWhite);
    }

    [Fact]
    public void GameRecord_GetterSetterTest()
    {
        Move m = new("5i5h", true);
        Move m2 = new("5a5b", false);
        Move m3 = new("4a4b", false);
        GameRecord<Move> gr = new(m, false);
        GameRecord<Move> gr2 = new(m2, false);
        GameRecord<Move> gr3 = new(m3, false);

        gr.LinkNext(gr2);
        gr.SetBranchNext(gr3);

        Assert.Equal(gr2, gr.GetNext());
        Assert.Equal(gr, gr2.GetPrev());
        Assert.Equal(gr3, gr.GetBranchNext(branchIndex: 0));
    }

    [Fact]
    public void GameRecord_GetBranchNext_NegativeTest()
    {
        Move m = new("5i5h", true);
        Move m2 = new("5a5b", false);
        GameRecord<Move> gr = new(m, false);
        GameRecord<Move> gr2 = new(m2, false);
        Assert.Throws<ArgumentException>(() => gr.GetBranchNext(-1));
        Assert.Throws<ArgumentException>(() => gr.GetBranchNext(1));
        gr.SetBranchNext(gr2);
        Assert.Throws<ArgumentException>(() => gr.GetBranchNext(2));
    }

    [Fact]
    public void GameRecord_TimeControl_Test()
    {
        Move m = new("5i5h", true);
        Move m2 = new("5a5b", false);
        GameRecord<Move> gr = new(
            move: m, resigned: false,
            byoyomiBlack: 30, timeControlMinBlack: 10, timeControlSecBlack: 0,
            byoyomiWhite: 10, timeControlMinWhite: 8, timeControlSecWhite: 1);
        GameRecord<Move> gr2 = new(
            move: m2, resigned: false,
            byoyomiBlack: 15, timeControlMinBlack: 5, timeControlSecBlack: 3,
            byoyomiWhite: 9, timeControlMinWhite: 4, timeControlSecWhite: 2);

        Assert.Equal(30, gr.ByoyomiBlack);
        Assert.Equal(10, gr.TimeControlMinBlack);
        Assert.Equal(0, gr.TimeControlSecBlack);
        Assert.Equal(10, gr.ByoyomiWhite);
        Assert.Equal(8, gr.TimeControlMinWhite);
        Assert.Equal(1, gr.TimeControlSecWhite);

        Assert.Equal(15, gr2.ByoyomiBlack);
        Assert.Equal(5, gr2.TimeControlMinBlack);
        Assert.Equal(3, gr2.TimeControlSecBlack);
        Assert.Equal(9, gr2.ByoyomiWhite);
        Assert.Equal(4, gr2.TimeControlMinWhite);
        Assert.Equal(2, gr2.TimeControlSecWhite);
    }

    [Fact]
    public void GameRecordStore_Moves_Test()
    {
        Move m = new("5i5h", true);
        Move m2 = new("5a5b", false);
        Move m3 = new("P*5e", true);
        Move m4 = new("2d2c+", false);
        GameRecordStore<Move> store = new();
        GameRecord<Move> gr = new(m, false);
        GameRecord<Move> gr2 = new(m2, false);
        GameRecord<Move> gr3 = new(m3, false);
        GameRecord<Move> gr4 = new(m4, false);
        store.LinkNext(gr);
        store.LinkNext(gr2);
        store.LinkNext(gr3);
        store.LinkNext(gr4);

        Assert.Equal("5i5h 5a5b P*5e 2d2c+", string.Join(" ", store.Moves()));

        store.Reset();

        Assert.Equal("", string.Join(" ", store.Moves()));
    }

    [Fact]
    public void GameRecordStore_BranchAddNew_Test()
    {
        Move m = new("5i5h", true);
        Move m2 = new("5a5b", false);
        Move m3 = new("P*5e", true);
        Move m4 = new("2d2c+", false);
        GameRecordStore<Move> store = new();
        GameRecord<Move> gr = new(m, false);
        GameRecord<Move> gr2 = new(m2, false);
        GameRecord<Move> gr3 = new(m3, false);
        store.LinkNext(gr);
        store.LinkNext(gr2);
        store.LinkNext(gr3);

        store.GameRecordCurrent = gr2;
        GameRecord<Move> gr4 = new(m4, false);
        store.BranchAddNew(gr4);

        Assert.Equal(gr4, store.GameRecordCurrent);
        Assert.IsType<GameRecordTail>(store.GameRecordCurrent.GetNext());
        Assert.Equal(gr2, store.GameRecordCurrent.GetPrev());
        Assert.Equal(gr3, store.GameRecordCurrent.GetPrev()!.GetNext());
        Assert.Equal(gr, store.GameRecordCurrent.GetPrev()!.GetPrev());
    }
}

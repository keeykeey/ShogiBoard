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
            blackTime: "00:01/00:09:59",
            whiteTime: "00:04/00:09:56");
        Assert.Equal(m, gr.Move);
        Assert.False(gr.Resigned);
        Assert.Equal("p", gr.PieceTaked);
        Assert.Equal(100, gr.Score);
        Assert.Equal(dict[1], info);
        Assert.Equal("00:01/00:09:59", gr.BlackTime);
        Assert.Equal("00:04/00:09:56", gr.WhiteTime);

        GameRecord<Move> gr2 = new(m, resigned: true);
        Assert.Equal(m, gr2.Move);
        Assert.True(gr2.Resigned);
        Assert.Equal(string.Empty, gr2.PieceTaked);
        Assert.Null(gr2.Score);
        Assert.Empty(gr2.BlackTime);
        Assert.Empty(gr2.WhiteTime);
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

        Assert.Equal(gr2, gr.GetNext());
        Assert.Equal(gr, gr2.GetPrev());
    }

    [Fact]
    public void GameRecord_GetBranchNext_NegativeTest()
    {
        Move m = new("5i5h", true);
        Move m2 = new("5a5b", false);
        GameRecord<Move> gr = new(m, false);
        GameRecord<Move> gr2 = new(m2, false);
        Assert.Throws<ArgumentException>(() => gr.GetBranch(-1));
        Assert.Throws<ArgumentException>(() => gr.GetBranch(1));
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
        GameRecord<Move> gr4 = new(m4, false, tag: "foo");
        store.BranchAddNew(gr4);

        Assert.Equal(gr4, store.GameRecordCurrent);
        Assert.IsType<GameRecordTail>(store.GameRecordCurrent.GetNext());
        Assert.Equal(gr2, store.GameRecordCurrent.GetPrev());
        Assert.Equal(gr3, store.GameRecordCurrent.GetPrev()!.GetNext());
        Assert.Equal(gr, store.GameRecordCurrent.GetPrev()!.GetPrev());
    }
}

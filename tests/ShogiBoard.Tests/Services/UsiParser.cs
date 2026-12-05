using ShogiBoard.Models;
using ShogiBoard.Services;

namespace ShogiBoard.Tests.Services;

public class UsiParserTest
{
    // ""
    [Theory]
    // [InlineData("info time 0 depth 1 nodes 4 score cp 16 pv 5a4b", false, 1, 0, 16, "5a4b", 1, false)]
    // [InlineData("info time 4 depth 3 nodes 1353 score cp -2454 pv 5a5b P*2c 3b2c", false, 3, 0, -2454, "5a5b P*2c 3b2c", 3, false)]
    // [InlineData("info time 27 depth 4 nodes 9593 score cp -1286 pv 5a4b P*2d 1d1e 2d2c+", true,  4, 0, 1286, "5a4b P*2d 1d1e 2d2c+", 4, false)]
    // [InlineData("info depth 25 seldepth 32 multipv 3 score cp -108 upperbound nodes 13702436 nps 7284654 hashfull 70 time 1881 pv 7a6b 2f2e", true, 25, 3, 108, "7a6b 2f2e", 2, false)]
    [InlineData("info depth 23 seldepth 17 multipv 1 score mate -16 nodes 1057124 nps 3165041 hashfull 21 time 334 pv L*8c 8g7h B*8i 7h6i 8i7h+", true, 23, 1, null, "L*8c 8g7h B*8i 7h6i 8i7h+", 5, true)]
    public void ParseUsiInfo_Positive(string text, bool reverseScore, int depthExpect, int multipvExpect, int? scoreExpect, string pvExpect, int moveCountExpect, bool mateExpect)
    {
        UsiInfo? result = UsiParser.ParseUsiInfo(text, reverseScore);
        Assert.IsType<UsiInfo>(result);
        if (result is UsiInfo info)
        {
            Assert.Equal(depthExpect, info.Depth);
            Assert.Equal(multipvExpect, info.MultiPv);
            Assert.Equal(scoreExpect, info.Score);
            Assert.Equal(pvExpect, info.Pv);
            Assert.Equal(moveCountExpect, info.Moves.Count);
            Assert.Equal(mateExpect, info.Mate);
        }
    }

    [Fact]
    public void ExtractUsiInfos_Positive()
    {
        Stack<string> stack = new();
        stack.Push("info time 0 depth 1 nodes 4 score cp 16 pv 5a4b");
        stack.Push("info time 4 depth 3 nodes 1353 score cp -2454 pv 5a4b P*2c 3b2c");
        stack.Push("info time 27 depth 4 nodes 9593 score cp -1286 pv 5a4b P*2d 1d1e 2d2c+");
        bool turnIsBlack = false;
        Dictionary<int, UsiInfo> usiInfos = UsiParser.ExtractUsiInfos(stack, turnIsBlack);
        Assert.Equal(-1286, usiInfos[0].Score);
        Assert.Equal("5a4b P*2d 1d1e 2d2c+", usiInfos[0].Pv);
        Assert.Single(usiInfos.Keys);
        Move m0 = new("5a4b", turnIsBlack);
        Move m1 = new("P*2d", !turnIsBlack);
        Move m2 = new("1d1e", turnIsBlack);
        Move m3 = new("2d2c+", !turnIsBlack);
        Assert.Equal(m0, usiInfos[0].Moves[0]);
        Assert.Equal(m1, usiInfos[0].Moves[1]);
        Assert.Equal(m2, usiInfos[0].Moves[2]);
        Assert.Equal(m3, usiInfos[0].Moves[3]);

        Stack<string> infoTexts = new([
            "info depth 19 seldepth 38 multipv 1 score cp -122 nodes 2561398 nps 7533523 hashfull 12 time 340 pv 8d8e 8h7g 3c3d 7i6h 4a3b 2f2e 2b7g+ 6h7g 3a2b 5i6h 2b3c 3g3f 7a6b 3i3h 6c6d 4g4f",
            "info depth 19 seldepth 36 multipv 2 score cp -123 nodes 2561398 nps 7533523 hashfull 12 time 340 pv 7a7b 2f2e 4a3b 3i3h 8d8e 8h7g 6c6d 7i6h 7b6c 1g1f 6c5d 2e2d 2c2d 2h2d P*2c 2d2f 3c3d P*2d 2c2d 2f2d P*2c 2d3d 2b7g+ 6h7g 3a2b",
            "info depth 19 seldepth 35 multipv 3 score cp -134 nodes 2561398 nps 7533523 hashfull 12 time 340 pv 4a3b 2f2e 8d8e 8h7g 3c3d 7i8h 2b7g+ 8h7g 3a2b 5i6h 2b3c 3g3f 7a6b 3i3h 6c6d 4g4f 4c4d 2i3g 6a5b 4f4e 4d4e 3g4e 3c4d P*4f 5b4c 2e2d 2c2d 2h2d P*2c 2d2i 5a4b 4i4h",
            "info depth 22 seldepth 27 multipv 1 score cp -71 nodes 4976057 nps 7539480 hashfull 26 time 660 pv 8d8e 8h7g 4a3b 7i8h 3c3d 7g6h 3a4b 3i4h 7a6b 3g3f 6c6d",
            "info depth 22 seldepth 32 multipv 2 score cp -102 nodes 4976057 nps 7539480 hashfull 26 time 660 pv 7a7b 2f2e 4a3b 3i3h 8d8e 8h7g 6c6d 5i5h 7b6c 3g3f 3c3d 7i6h 5a4b 2e2d 2c2d 2h2d P*2c 2d3d",
            "info depth 22 seldepth 29 multipv 3 score cp -115 nodes 4976057 nps 7539480 hashfull 26 time 660 pv 4a3b 7i6h 8d8e 6h7g 7a7b 2f2e 7c7d 3i4h 3c3d 2e2d 2c2d 2h2d 7b7c 2d2h",
            "info depth 23 seldepth 41 multipv 1 score cp -70 nodes 7177268 nps 7468541 hashfull 34 time 961 pv 8d8e 8h7g 3c3d 7i8h 4a3b 2f2e 2b7g+ 8h7g 3a2b 3i3h 2b3c 5i6h 7a6b 9g9f 9c9d 3g3f 6c6d 2i3g 5a4b 1g1f 6a5b 4g4f 4c4d 3h4g",
            "info depth 23 seldepth 25 multipv 2 score cp -95 nodes 7177268 nps 7460777 hashfull 34 time 962 pv 4a3b 7i6h 3c3d 6h7g 7a7b 5i6i 8d8e 2f2e 7c7d 3i4h 7b7c 5g5f 7c6d 8h7i 5a4a 2e2d 2c2d 7i2d P*2c 2d6h 7d7e 7f7e 6d7e P*7f",
            "info depth 23 seldepth 37 multipv 3 score cp -104 nodes 7177268 nps 7460777 hashfull 34 time 962 pv 7a6b 2f2e 4a3b 5i5h 6c6d 3g3f 8d8e 2e2d 2c2d 2h2d 6b6c 3f3e P*2c 2d2f 8e8f 8g8f 8b8f 3i3h 8f8e 2i3g P*8f 9g9f",
            "info depth 25 seldepth 42 multipv 1 score cp -71 nodes 13588111 nps 7289759 hashfull 69 time 1864 pv 8d8e 8h7g 3c3d 7i6h 2b7g+ 6h7g 3a2b 3i3h 7c7d 4g4f 2b3c 1g1f 7a7b 3h4g 5a4b 3g3f 7b7c 4g5f 7c6d 2f2e",
            "info depth 25 seldepth 34 multipv 2 score cp -101 nodes 13588111 nps 7285850 hashfull 69 time 1865 pv 7a6b 2f2e 4a3b 5i5h 6c6d 3g3f 6b6c 3i3h 8d8e 8h7g 3c3d 7i6h 2b3c 7g3c+ 3b3c 6h7g 5a4b 4g4f 6a5b 2i3g",
            "info depth 25 seldepth 40 multipv 3 score cp -103 nodes 13588111 nps 7285850 hashfull 69 time 1865 pv 4a3b 3i3h 7a6b 1g1f 8d8e 8h7g 6c6d 7i6h 3c3d 9g9f 7c7d 4g4f 9c9d 2f2e 2b3c 7g3c+ 3b3c 6h7g 8a7c 5i6h",
        ]);

        Dictionary<int, UsiInfo> usiInfos2 = UsiParser.ExtractUsiInfos(infoTexts, turnIsBlack);
        Assert.False(usiInfos2.ContainsKey(0));
        Assert.Equal(25, usiInfos2[1].Depth);
        Assert.Equal(1, usiInfos2[1].MultiPv);
        Assert.Equal(-71, usiInfos2[1].Score);
        Assert.Equal("8d8e 8h7g 3c3d 7i6h 2b7g+ 6h7g 3a2b 3i3h 7c7d 4g4f 2b3c 1g1f 7a7b 3h4g 5a4b 3g3f 7b7c 4g5f 7c6d 2f2e", usiInfos2[1].Pv);
        Assert.False(usiInfos2.ContainsKey(0));
        Assert.Equal(25, usiInfos2[2].Depth);
        Assert.Equal(2, usiInfos2[2].MultiPv);
        Assert.Equal(-101, usiInfos2[2].Score);
        Assert.Equal("7a6b 2f2e 4a3b 5i5h 6c6d 3g3f 6b6c 3i3h 8d8e 8h7g 3c3d 7i6h 2b3c 7g3c+ 3b3c 6h7g 5a4b 4g4f 6a5b 2i3g", usiInfos2[2].Pv);
        Assert.Equal(25, usiInfos2[3].Depth);
        Assert.Equal(3, usiInfos2[3].MultiPv);
        Assert.Equal(-103, usiInfos2[3].Score);
        Assert.Equal("4a3b 3i3h 7a6b 1g1f 8d8e 8h7g 6c6d 7i6h 3c3d 9g9f 7c7d 4g4f 9c9d 2f2e 2b3c 7g3c+ 3b3c 6h7g 8a7c 5i6h", usiInfos2[3].Pv);
        Move m11 = new("8h7g", !turnIsBlack);
        Move m12 = new("3c3d", turnIsBlack);
        Move m21 = new("2f2e", !turnIsBlack);
        Move m22 = new("4a3b", turnIsBlack);
        Move m31 = new("3i3h", !turnIsBlack);
        Move m32 = new("7a6b", turnIsBlack);
        Assert.Equal(m11, usiInfos2[1].Moves[1]);
        Assert.Equal(m12, usiInfos2[1].Moves[2]);
        Assert.Equal(m21, usiInfos2[2].Moves[1]);
        Assert.Equal(m22, usiInfos2[2].Moves[2]);
        Assert.Equal(m31, usiInfos2[3].Moves[1]);
        Assert.Equal(m32, usiInfos2[3].Moves[2]);
    }
}

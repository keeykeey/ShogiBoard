using ShogiBoard.Services;
using ShogiBoard.Models;

namespace ShogiBoard.Tests.Services;

public class KifuReaderTest
{
    [Fact]
    public void KifuReader_ReadLine_Positive()
    {
        string kifu = "some header text1\nsome header text2\n1 ７六歩(77)   ( 0:03/00:00:03)\n2 ３四歩(33)   ( 0:01/00:00:01)\n3 ２六歩(27)   ( 0:02/00:00:05)\n4 投了";
        int[] turns = [1, 2, 3, 4];
        bool[] resigned = [false, false, false, true];
        string[] byoyomi = ["0:03", "0:01", "0:02", ""];
        string[] timeControl = ["00:00:03", "00:00:01", "00:00:05", ""];
        int index = 0;
        foreach (KifuMoveRecord kmr in KifuReader.ReadLine(kifu))
        {
            Assert.Equal(turns[index], kmr.Turn);
            Assert.Equal(resigned[index], kmr.Resigned);
            if (index == 3)
            {
                Assert.Null(kmr.Move);
            }
            else
            {
                Assert.IsType<PositionAnalysisMove>(kmr.Move);
            }
            Assert.Equal(byoyomi[index], kmr.Byoyomi);
            Assert.Equal(timeControl[index], kmr.Time);
            ++index;
        }
    }

    [Fact]
    public void KifuReader_Read_Positive()
    {
        string kifu = "some header text1\nsome header text2\n1 ７六歩(77)   ( 0:03/00:00:03)\n2 ３四歩(33)   ( 0:01/00:00:01)\n3 ２二角成(88)   ( 0:02/00:00:05)\n4 投了";
        bool[] resigned = [false, false, false, true];
        string[] pieceTaked = ["", "", "b", ""];
        string[] blackTime = ["0:03/00:00:03", "0:03/00:00:03", "0:02/00:00:05", "0:02/00:00:05"];
        string[] whiteTime = ["0:00/00:00:00", "0:01/00:00:01", "0:01/00:00:01", "0:01/00:00:01"];
        int index = 0;
        PositionAnalysisService positionAnalysisService = new();
        foreach (GameRecord<PositionAnalysisMove> gr in KifuReader.Read(kifu, positionAnalysisService))
        {
            Assert.IsType<PositionAnalysisMove>(gr.Move);
            Assert.Equal(resigned[index], gr.Resigned);
            Assert.Equal(pieceTaked[index], gr.PieceTaked);
            Assert.Equal(blackTime[index], gr.BlackTime);
            Assert.Equal(whiteTime[index], gr.WhiteTime);
            ++index;
        }
    }
}

public class KifuParserTest
{

    [Theory]
    [InlineData("1 ３五銀(46)   ( 0:03/00:00:03)", 1, 4, 6, 3, 5, "0:03", "00:00:03")]
    [InlineData("1 ３五銀(46)   (0:03/00:00:03)", 1, 4, 6, 3, 5, "0:03", "00:00:03")]
    [InlineData("1 ３五銀(46)   (0:03/00:00:03 )", 1, 4, 6, 3, 5, "0:03", "00:00:03")]
    [InlineData("999 ３五銀(46)   ( 0:03/00:00:03)", 999, 4, 6, 3, 5, "0:03", "00:00:03")]
    [InlineData("1 ３五銀(46)       ( 0:03/00:00:03)", 1, 4, 6, 3, 5, "0:03", "00:00:03")]
    public void KifuParser_TryGetMoveRecord_Basic_PositiveTest(string text, int noExpect,
        int fromFileExpect, int fromRankExpect, int toFileExpect, int toRankExpect,
        string byoyomiExpect, string timeControlExpect
    )
    {
        KifuMoveRecord? _kmr = KifuParser.TryGetMoveRecord(text);
        if (_kmr is KifuMoveRecord kmr)
        {
            Assert.Equal(noExpect, kmr.Turn);
            Assert.False(kmr.Resigned);
            Assert.Equal(byoyomiExpect, kmr.Byoyomi);
            Assert.Equal(timeControlExpect, kmr.Time);

            if (kmr.Move is PositionAnalysisMove pam)
            {
                Assert.False(pam.DoReverse);
                if (pam.MoveFrom is Tile tileFrom && pam.MoveTo is Tile tileTo)
                {
                    Assert.Equal(fromFileExpect, tileFrom.Files);
                    Assert.Equal(fromRankExpect, tileFrom.Ranks);
                    Assert.Equal(toFileExpect, tileTo.Files);
                    Assert.Equal(toRankExpect, tileTo.Ranks);
                }
                else
                {
                    Assert.Fail();
                }
            }
            else
            {
                Assert.Fail();
            }
        }
        else
        {
            Assert.Fail();
        }
    }

    [Theory]
    [InlineData("121 ６八銀打   ( 0:15/00:09:40)", 121, "S", true, 6, 8, "0:15", "00:09:40")]
    [InlineData("122 ６八銀打   ( 0:15/00:09:40)", 122, "s", false, 6, 8, "0:15", "00:09:40")]
    public void KifuParser_TryGetMoveRecord_PutPiece_PositiveTest(string text,
        int noExpect, string pieceExpect, bool isBlackExpect, int toFileExpect, int toRankExpect,
        string byoyomiExpect, string timeControlExpect
    ) {
        KifuMoveRecord? _kmr = KifuParser.TryGetMoveRecord(text);
        if (_kmr is KifuMoveRecord kmr)
        {
            Assert.Equal(noExpect, kmr.Turn);
            Assert.False(kmr.Resigned);
            Assert.Equal(byoyomiExpect, kmr.Byoyomi);
            Assert.Equal(timeControlExpect, kmr.Time);

            if (kmr.Move is PositionAnalysisMove pam)
            {
                if (pam.MoveFrom is PieceStandPosition psp && pam.MoveTo is Tile tileTo)
                {
                    Assert.Equal(pieceExpect, psp.PieceChar);
                    Assert.Equal(isBlackExpect, psp.IsBlack);
                    Assert.Equal(toFileExpect, tileTo.Files);
                    Assert.Equal(toRankExpect, tileTo.Ranks);
                }
                else
                {
                    Assert.Fail();
                }
            }
            else
            {
                Assert.Fail();
            }
        }
        else
        {
            Assert.Fail();
        }

    }

    [Theory]
    [InlineData("50 ４八角成(15)   ( 0:15/00:05:45)", true, 50, 1, 5, 4, 8, "0:15", "00:05:45")]
    [InlineData("48 ４八角不成(15)   ( 0:15/00:05:45)", false, 48, 1, 5, 4, 8, "0:15", "00:05:45")]
    [InlineData("48 ４八角(15)   ( 0:15/00:05:45)", false, 48, 1, 5, 4, 8, "0:15", "00:05:45")]
    public void KifuParser_TryGetMoveRecord_Promote_PositiveTest(
        string text, bool promoteExpect,  int noExpect,
        int fromFileExpect, int fromRankExpect, int toFileExpect, int toRankExpect,
        string byoyomiExpect, string timeControlExpect
    ) {
        KifuMoveRecord? _kmr = KifuParser.TryGetMoveRecord(text);
        if (_kmr is KifuMoveRecord kmr)
        {
            Assert.Equal(noExpect, kmr.Turn);
            Assert.False(kmr.Resigned);
            Assert.Equal(byoyomiExpect, kmr.Byoyomi);
            Assert.Equal(timeControlExpect, kmr.Time);

            if (kmr.Move is PositionAnalysisMove pam)
            {
                Assert.Equal(promoteExpect, pam.DoReverse);
                if (pam.MoveFrom is Tile tileFrom && pam.MoveTo is Tile tileTo)
                {
                    Assert.Equal(fromFileExpect, tileFrom.Files);
                    Assert.Equal(fromRankExpect, tileFrom.Ranks);
                    Assert.Equal(toFileExpect, tileTo.Files);
                    Assert.Equal(toRankExpect, tileTo.Ranks);
                }
                else
                {
                    Assert.Fail();
                }
            }
            else
            {
                Assert.Fail();
            }
        }
        else
        {
            Assert.Fail();
        }
    }

    [Theory]
    [InlineData("98 投了", 98, true)]
    public void KifuMoveRecordConstruct_Resign_PositiveTest(string text, int noExpect, bool resignExpect) {
        KifuMoveRecord? _kmr = KifuParser.TryGetMoveRecord(text);
        if (_kmr is KifuMoveRecord kmr)
        {
            Assert.Equal(noExpect, kmr.Turn);
            Assert.IsNotType<PositionAnalysisMove>(kmr.Move);
            Assert.Equal(resignExpect, kmr.Resigned);
            Assert.Empty(kmr.Byoyomi);
            Assert.Empty(kmr.Time);
        }
        else
        {
            Assert.Fail();
        }
    }

    [Theory]
    [InlineData("1 ７六歩(77)   ( 0:03/00:00:03)", 1)]
    [InlineData("2 ３四歩(33)   ( 0:01/00:00:01)", 2)]
    [InlineData("3 ２六歩(27)   ( 0:02/00:00:05)", 3)]
    [InlineData("4 ４四歩(43)   ( 0:01/00:00:02)", 4)]
    [InlineData("5 ２五歩(26)   ( 0:02/00:00:07)", 5)]
    [InlineData("6 ３三角(22)   ( 0:01/00:00:03)", 6)]
    [InlineData("7 ４八銀(39)   ( 0:01/00:00:08)", 7)]
    [InlineData("8 ４二飛(82)   ( 0:01/00:00:04)", 8)]
    [InlineData("9 ６八玉(59)   ( 0:02/00:00:10)", 9)]
    [InlineData("10 ６二玉(51)   ( 0:01/00:00:05)", 10)]
    [InlineData("11 ７八玉(68)   ( 0:02/00:00:12)", 11)]
    [InlineData("12 ７二玉(62)   ( 0:01/00:00:06)", 12)]
    [InlineData("13 ９六歩(97)   ( 0:01/00:00:13)", 13)]
    [InlineData("14 ８二玉(72)   ( 0:01/00:00:07)", 14)]
    [InlineData("15 ４六歩(47)   ( 0:03/00:00:16)", 15)]
    [InlineData("16 ３二銀(31)   ( 0:02/00:00:09)", 16)]
    [InlineData("17 ４七銀(48)   ( 0:01/00:00:17)", 17)]
    [InlineData("18 ４三銀(32)   ( 0:01/00:00:10)", 18)]
    [InlineData("19 ５六銀(47)   ( 0:02/00:00:19)", 19)]
    [InlineData("20 ５四銀(43)   ( 0:02/00:00:12)", 20)]
    [InlineData("21 １六歩(17)   ( 0:01/00:00:20)", 21)]
    [InlineData("22 ９二香(91)   ( 0:02/00:00:14)", 22)]
    [InlineData("23 ３六歩(37)   ( 0:01/00:00:21)", 23)]
    [InlineData("24 ９一玉(82)   ( 0:01/00:00:15)", 24)]
    [InlineData("25 ５八金(49)   ( 0:28/00:00:49)", 25)]
    [InlineData("26 ８二銀(71)   ( 0:02/00:00:17)", 26)]
    [InlineData("27 ３八飛(28)   ( 0:22/00:01:11)", 27)]
    [InlineData("28 ７一金(61)   ( 0:04/00:00:21)", 28)]
    [InlineData("29 ３五歩(36)   ( 0:01/00:01:12)", 29)]
    [InlineData("30 ３五歩(34)   ( 0:01/00:00:22)", 30)]
    [InlineData("31 ３五飛(38)   ( 0:01/00:01:13)", 31)]
    [InlineData("32 ４五歩(44)   ( 0:04/00:00:26)", 32)]
    [InlineData("33 ３三角成(88)   ( 0:07/00:01:20)", 33)]
    [InlineData("34 ３三桂(21)   ( 0:03/00:00:29)", 34)]
    [InlineData("35 ３三飛成(35)   ( 0:08/00:01:28)", 35)]
    [InlineData("36 ３二金(41)   ( 0:04/00:00:33)", 36)]
    [InlineData("37 ３八龍(33)   ( 0:18/00:01:46)", 37)]
    [InlineData("38 ４六歩(45)   ( 0:02/00:00:35)", 38)]
    [InlineData("39 ４八歩打   ( 0:15/00:02:01)", 39)]
    [InlineData("40 ３三歩打   ( 0:02/00:00:37)", 40)]
    [InlineData("41 ８八玉(78)   ( 0:10/00:02:11)", 41)]
    [InlineData("42 ４五銀(54)   ( 0:02/00:00:39)", 42)]
    [InlineData("43 ４五銀(56)   ( 0:42/00:02:53)", 43)]
    [InlineData("44 ４五飛(42)   ( 0:03/00:00:42)", 44)]
    [InlineData("45 ７八銀(79)   ( 0:05/00:02:58)", 45)]
    [InlineData("46 ４七歩成(46)   ( 0:03/00:00:45)", 46)]
    [InlineData("47 ４七歩(48)   ( 0:01/00:02:59)", 47)]
    [InlineData("48 ５五角打   ( 0:02/00:00:47)", 48)]
    [InlineData("49 ６六銀打   ( 0:25/00:03:24)", 49)]
    [InlineData("50 １九角成(55)   ( 0:04/00:00:51)", 50)]
    [InlineData("51 ３六龍(38)   ( 0:02/00:03:26)", 51)]
    [InlineData("52 １八馬(19)   ( 0:27/00:01:18)", 52)]
    [InlineData("53 ４五龍(36)   ( 0:30/00:03:56)", 53)]
    [InlineData("54 ４五馬(18)   ( 0:03/00:01:21)", 54)]
    [InlineData("55 ４一飛打   ( 0:03/00:03:59)", 55)]
    [InlineData("56 ５四馬(45)   ( 0:11/00:01:32)", 56)]
    [InlineData("57 ９五桂打   ( 0:14/00:04:13)", 57)]
    [InlineData("58 ９四銀打   ( 0:29/00:02:01)", 58)]
    [InlineData("59 １一飛成(41)   ( 0:10/00:04:23)", 59)]
    [InlineData("60 ３九飛打   ( 0:13/00:02:14)", 60)]
    [InlineData("61 ８六香打   ( 0:07/00:04:30)", 61)]
    [InlineData("62 ３一香打   ( 0:45/00:02:59)", 62)]
    [InlineData("63 ５六角打   ( 0:03/00:04:33)", 63)]
    [InlineData("64 ７二金(71)   ( 0:14/00:03:13)", 64)]
    [InlineData("65 ２四歩(25)   ( 0:11/00:04:44)", 65)]
    [InlineData("66 ２九飛成(39)   ( 0:06/00:03:19)", 66)]
    [InlineData("67 ２三歩成(24)   ( 0:05/00:04:49)", 67)]
    [InlineData("68 ６四桂打   ( 0:40/00:03:59)", 68)]
    [InlineData("69 ６五角(56)   ( 0:06/00:04:55)", 69)]
    [InlineData("70 ７六桂(64)   ( 0:03/00:04:02)", 70)]
    [InlineData("71 ７六角(65)   ( 0:39/00:05:34)", 71)]
    [InlineData("72 ７六馬(54)   ( 0:03/00:04:05)", 72)]
    [InlineData("73 ３二と(23)   ( 0:04/00:05:38)", 73)]
    [InlineData("74 ３二馬(76)   ( 0:11/00:04:16)", 74)]
    [InlineData("75 ７四歩打   ( 0:10/00:05:48)", 75)]
    [InlineData("76 ９五銀(94)   ( 0:02/00:04:18)", 76)]
    [InlineData("77 ９五歩(96)   ( 0:06/00:05:54)", 77)]
    [InlineData("78 ７六桂打   ( 0:03/00:04:21)", 78)]
    [InlineData("79 ９八玉(88)   ( 0:20/00:06:14)", 79)]
    [InlineData("80 ６九龍(29)   ( 0:16/00:04:37)", 80)]
    [InlineData("81 ６九銀(78)   ( 0:02/00:06:16)", 81)]
    [InlineData("82 ７九角打   ( 0:28/00:05:05)", 82)]
    [InlineData("83 ７七銀(66)   ( 0:09/00:06:25)", 83)]
    [InlineData("84 ８八金打   ( 0:05/00:05:10)", 84)]
    [InlineData("85 ９七玉(98)   ( 0:07/00:06:32)", 85)]
    [InlineData("86 ８九金(88)   ( 0:11/00:05:21)", 86)]
    [InlineData("87 ９六玉(97)   ( 0:03/00:06:35)", 87)]
    [InlineData("88 ８八桂成(76)   ( 0:11/00:05:32)", 88)]
    [InlineData("89 ７六銀打   ( 0:57/00:07:32)", 89)]
    [InlineData("90 ８四桂打   ( 0:10/00:05:42)", 90)]
    [InlineData("91 ８五玉(96)   ( 0:04/00:07:36)", 91)]
    [InlineData("92 ７六桂(84)   ( 0:01/00:05:43)", 92)]
    [InlineData("93 ７五玉(85)   ( 0:03/00:07:39)", 93)]
    [InlineData("94 ７四歩(73)   ( 0:06/00:05:49)", 94)]
    [InlineData("95 ６六玉(75)   ( 0:03/00:07:42)", 95)]
    [InlineData("96 ５四馬(32)   ( 0:32/00:06:21)", 96)]
    [InlineData("97 ５五金打   ( 0:16/00:07:58)", 97)]
    [InlineData("98 ８七成桂(88)   ( 0:20/00:06:41)", 98)]
    [InlineData("99 ５四金(55)   ( 0:22/00:08:20)", 99)]
    [InlineData("100 ５四歩(53)   ( 0:02/00:06:43)", 100)]
    [InlineData("101 ７六玉(66)   ( 0:08/00:08:28)", 101)]
    [InlineData("102 ７七成桂(87)   ( 0:08/00:06:51)", 102)]
    [InlineData("103 ７七玉(76)   ( 0:03/00:08:31)", 103)]
    [InlineData("104 ７五銀打   ( 0:33/00:07:24)", 104)]
    [InlineData("105 投了", 105)]
    public void KifuParser_TryGetMoveRecord_OneGame_PositiveTest(string text, int no)
    {
        KifuMoveRecord? _kmr = KifuParser.TryGetMoveRecord(text);
        if (_kmr is KifuMoveRecord kmr)
        {
            Assert.Equal(no, kmr.Turn);
        }
        else
        {
            Assert.Fail();
        }
    }
}

public class KifuExporterTest
{
    [Fact]
    public void KifuExporter_MoveToKifuFormat_Hirate_Positive()
    {
        Move m = new("7g7f", true);
        Move m2 = new("3c3d", false);
        Move m3 = new("8h2b+", true);
        Move m4 = new("3a2b", false);
        Move m5 = new("B*5e", true);
        Move m6 = new("B*3c", false);
        Move m7 = new("5e3c+", true);
        List<Move> moves = [m, m2, m3, m4, m5, m6, m7];

        GameService service = new();
        GameState state = new(true, true, true);
        service.SetBoardData(state, "lnsgkgsnl/1r5b1/ppppppppp/9/9/9/PPPPPPPPP/1B5R1/LNSGKGSNL");
        service.InitPieceStand(state);

        List<string> expects = [
            "７六歩(77)",
            "３四歩(33)",
            "２二角成(88)",
            "２二銀(31)",
            "５五角打",
            "３三角打",
            "３三角成(55)",
        ];
        int index = 0;
        foreach (Move _move in moves)
        {
            string result = KifuExporter.MoveToKifuFoamat(_move, state, service);
            Assert.Equal(expects[index], result);
            index += 1;
        }
    }

    [Fact]
    public void KifuExporter_ToKifuFormat_Nimaiochi_Positive()
    {
        Move m = new("7g7f", true);
        Move m2 = new("3a2b", false);
        Move m3 = new("2g2f", true);
        Move m4 = new("4a3b", false);
        Move m5 = new("2f2e", true);
        Move m6 = new("3c3d", false);
        Move m7 = new("8h2b+", true);
        Move m8 = new("3b2b", false);
        Move m9 = new("B*5e", true);
        List<Move> moves = [m, m2, m3, m4, m5, m6, m7, m8, m9];

        GameService service = new();
        GameState state = new(true, true, true);
        service.SetBoardData(state, "lnsgkgsnl/9/ppppppppp/9/9/9/PPPPPPPPP/1B5R1/LNSGKGSNL");
        service.InitPieceStand(state);
        List<string> expects = [
            "７六歩(77)",
            "２二銀(31)",
            "２六歩(27)",
            "３二金(41)",
            "２五歩(26)",
            "３四歩(33)",
            "２二角成(88)",
            "２二金(32)",
            "５五角打",
        ];
        int index = 0;
        foreach (Move _move in moves)
        {
            string result = KifuExporter.MoveToKifuFoamat(_move, state, service);
            Assert.Equal(expects[index], result);
            index += 1;
        }
    }

    [Fact]
    public void KifuExporter_CreateKifu_Hirate_Positive()
    {
        GameRecordStore<Move> store = new();
        Move m1 = new("7g7f", true);
        Move m2 = new("3c3d", false);
        Move m3 = new("8h2b+", true);
        Move m4 = new("3a2b", false);
        Move m5 = new("B*5e", true);
        Move m6 = new("B*3c", false);
        Move m7 = new("5e3c+", true);
        Move m8 = default;
        GameRecord<Move> gr1 = new(m1, false, blackTime: "0:02/00:00:02", whiteTime: "0:00/00:00:00");
        GameRecord<Move> gr2 = new(m2, false, blackTime: "0:02/00:00:02", whiteTime: "0:03/00:00:03");
        GameRecord<Move> gr3 = new(m3, false, blackTime: "0:02/00:00:04", whiteTime: "0:03/00:00:03");
        GameRecord<Move> gr4 = new(m4, false, blackTime: "0:02/00:00:04", whiteTime: "0:03/00:00:06");
        GameRecord<Move> gr5 = new(m5, false, blackTime: "0:02/00:00:06", whiteTime: "0:03/00:00:06");
        GameRecord<Move> gr6 = new(m6, false, blackTime: "0:02/00:00:06", whiteTime: "0:03/00:00:09");
        GameRecord<Move> gr7 = new(m7, false, blackTime: "0:02/00:00:08", whiteTime: "0:03/00:00:09");
        GameRecord<Move> gr8 = new(m8, true);
        store.LinkNext(gr1);
        store.LinkNext(gr2);
        store.LinkNext(gr3);
        store.LinkNext(gr4);
        store.LinkNext(gr5);
        store.LinkNext(gr6);
        store.LinkNext(gr7);
        store.LinkNext(gr8);

        GameState state = new();
        GameService service = new();
        service.InitGameState(gameState: state, inAGame: true, playerIsBlack: true, blackCanMovePiece: true);

        List<string> expects = [
            "手合割：平手",
            "初期局面：通常",
            "手数----指手---------消費時間--",
            "1 ７六歩(77)   ( 0:02/00:00:02)",
            "2 ３四歩(33)   ( 0:03/00:00:03)",
            "3 ２二角成(88)   ( 0:02/00:00:04)",
            "4 ２二銀(31)   ( 0:03/00:00:06)",
            "5 ５五角打   ( 0:02/00:00:06)",
            "6 ３三角打   ( 0:03/00:00:09)",
            "7 ３三角成(55)   ( 0:02/00:00:08)",
            "8 投了",
        ];
        string expect = $"{string.Join("\n", expects)}\n";
        
        string result = KifuExporter.CreateHirateKifuFormatText(head: store.GameRecordHead, state: state, service: service);
        Assert.Equal(expect, result);
    }
}

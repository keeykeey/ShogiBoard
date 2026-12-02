using ShogiBoard.Services;
using ShogiBoard.Models;

namespace ShogiBoard.Tests.Services;

public class EngineCommunicationServiceTest
{
    [Theory]
    [InlineData(
        "lnsgkgsnl/1r5b1/ppppppppp/9/9/9/PPPPPPPPP/1B5R1/LNSGKGSNL",
        true, 1,
        "position lnsgkgsnl/1r5b1/ppppppppp/9/9/9/PPPPPPPPP/1B5R1/LNSGKGSNL b - 1")]
    [InlineData(
        "lnsgkgsnl/1+r5+b1/ppppppppp/9/9/9/PPPPPPPPP/1+B5+R1/LNSGKGSNL",
        false, 100,
        "position lnsgkgsnl/1+r5+b1/ppppppppp/9/9/9/PPPPPPPPP/1+B5+R1/LNSGKGSNL w - 100")]
    public void CreateSfenFromGameStateTest_Positive(string position, bool turnIsBlack, int turnCount, string expect)
    {
        EngineCommunicationService service = new();
        GameState gs = new(blackCanMovePiece: turnIsBlack);
        PositionAnalysisService pas = new();
        pas.SetBoardData(gs, position);

        string result = service.CreateSfen(gameState: gs, moves: null, turnCount: turnCount);

        Assert.Equal(expect, result);
    }

    [Fact]
    public void CreateSfenFromGameStateTest_WithPieceStand_Positive()
    {
        string position = "9/9/9/9/9/9/9/9/9";
        EngineCommunicationService service = new();
        GameState gs = new(blackCanMovePiece: true);
        gs.BlackPieceStand.Add("P");
        gs.BlackPieceStand.Add("P");
        gs.BlackPieceStand.Add("S");
        gs.WhitePieceStand.Add("l");
        gs.WhitePieceStand.Add("k");
        PositionAnalysisService pas = new();
        pas.SetBoardData(gs, position);

        string result = service.CreateSfen(gameState: gs, moves: null, turnCount: 1);
        string expect = "position 9/9/9/9/9/9/9/9/9 b P2Slk - 1";

        Assert.Equal(expect, result);
    }

    [Fact]
    public void CreateSfenFromGameStateTest_WithMoves_Positive()
    {
        string position = "lnsgkgsnl/1r5b1/ppppppppp/9/9/9/PPPPPPPPP/1B5R1/LNSGKGSNL";
        EngineCommunicationService service = new();
        GameState gs = new(blackCanMovePiece: true);
        IEnumerable<Move> moves = [new("1i1h", true), new("9a9b", false)];
        PositionAnalysisService pas = new();
        pas.SetBoardData(gs, position);

        string result = service.CreateSfen(gameState: gs, moves: moves, turnCount: 2);
        string expect = "position lnsgkgsnl/1r5b1/ppppppppp/9/9/9/PPPPPPPPP/1B5R1/LNSGKGSNL b - 2 moves 1i1h 9a9b";

        Assert.Equal(expect, result);
    }

    [Fact]
    public void CreateSfenFromGameStateTest_WithPieceStandAndMoves_Positive()
    {
        string position = "lnsgkgsnl/1r5b1/ppppppppp/9/9/9/PPPPPPPPP/1B5R1/LNSGKGSNL";
        EngineCommunicationService service = new();
        GameState gs = new(blackCanMovePiece: true);
        gs.BlackPieceStand.Add("G");
        gs.BlackPieceStand.Add("G");
        gs.BlackPieceStand.Add("P");
        gs.WhitePieceStand.Add("b");
        gs.WhitePieceStand.Add("p");
        gs.WhitePieceStand.Add("p");
        gs.WhitePieceStand.Add("p");
        IEnumerable<Move> moves = [new("1i1h", true), new("9a9b", false)];
        PositionAnalysisService pas = new();
        pas.SetBoardData(gs, position);

        string result = service.CreateSfen(gameState: gs, moves: moves, turnCount: 2);
        string expect = "position lnsgkgsnl/1r5b1/ppppppppp/9/9/9/PPPPPPPPP/1B5R1/LNSGKGSNL b G2Pbp3 - 2 moves 1i1h 9a9b";

        Assert.Equal(expect, result);
    }
}

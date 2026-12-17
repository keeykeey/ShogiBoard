using System.Collections.Generic;
using System.Linq;
using ShogiBoard.Models;

namespace ShogiBoard.Services;

public class SfenService
{
    public static string CreateSfen(IEnumerable<Move> _moves)
    {
        string moves = string.Join(" ", _moves);
        string sfen = UsiMessage.SFEN_BASE_TEXT + moves;
        return sfen;
    }

    public static string CreateSfen(GameState gameState, IEnumerable<Move>? moves = null, int turnCount = 1)
    {
        string position = BoardToPosition(gameState.Board);

        string turn = gameState.BlackCanMovePiece ? "b" : "w";
        string blackPieceOnStand = string.Join("", gameState.BlackPieceStand.Data.Select(p => p.Count > 1 ? $"{p.Count}{p.Piece}" : p.Piece));
        string whitePieceOnStand = string.Join("", gameState.WhitePieceStand.Data.Select(p => p.Count > 1 ? $"{p.Count}{p.Piece}" : p.Piece));
        List<string> list = ["position", position, turn, $"{blackPieceOnStand}{whitePieceOnStand}", $"- {turnCount}"];

        if (moves is not null)
        {
            string m = string.Join(" ", moves);
            list.Add($"moves {m}");
        }

        string sfen = string.Join(" ", list.Where(s => !string.IsNullOrWhiteSpace(s)));

        return sfen;
    }

    public static string BoardToPosition(Board b)
    {
        List<string> ranks = [];
        foreach (BoardRank boardRank in b.Ranks() )
        {
            int c = 0;
            string rank = "";
            foreach(string piece in boardRank.Files())
            {
                // Files() returns from One to Nine.
                // File Nine should be at the left. And File One should be at the right.
                if (piece == string.Empty)
                {
                    c += 1;
                    continue;
                }
                else
                {
                    if (c > 0)
                    {
                        rank = $"{piece}{c}{rank}";
                    }
                    else
                    {
                        rank = $"{piece}{rank}";
                    }
                    c = 0;
                }
            }
            if (c > 0) rank =  $"{c}{rank}";
            ranks.Add(rank);
        }

        string position = string.Join("/", ranks);
        return position;
    }
}
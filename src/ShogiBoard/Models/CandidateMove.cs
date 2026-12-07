using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace ShogiBoard.Models;

public struct CandidateMove(int no, int? score, MoveText move, List<MoveText> moves)
{
    public int No { get; set; } = no;
    public int? Score { get; set; } = score;
    public MoveText MoveText { get; set; } = move;
    public List<MoveText> MoveTexts { get; set; } = moves;
}

public partial class MoveText
{
    public string MovingPiece { get;} = string.Empty;
    public string ToFile { get; } = string.Empty;
    public string ToRank { get; } = string.Empty;
    public string Promote { get; } = string.Empty;
    public string Turn { get; } = string.Empty;
    private string Put { get; } = string.Empty;
    public string From { get; } = string.Empty;

    public override string ToString()
    {
        return $"{Turn}{ToFile}{ToRank}{MovingPiece}{Promote}{Put}{From}";
    }

    [GeneratedRegex(@"(?<piece>[LNSGKRBP])\*(?<file>[1-9])(?<rank>[abcdefghi])")]
    public static partial Regex PutPieceRegex();
    [GeneratedRegex(@"(?<move>[1-9][abcdefghi][1-9][abcdefghi])(?<promote>[+]?)")]
    public static partial Regex MovementRegex();

    public MoveText(string movementText, string movingPiece)
    {
        if (movingPiece.Length < 1)
            throw new ArgumentException($"Empty moving piece: {movingPiece}");

        Match putPieceMatch = PutPieceRegex().Match(movementText);
        Match movementMatch = MovementRegex().Match(movementText);

        bool turnIsBlack = char.IsUpper(movingPiece[0]);
        Turn = turnIsBlack ? "▲" : "△";
        if (putPieceMatch.Success)
        {
            string _piece = putPieceMatch.Groups["piece"].Value;
            ToFile = putPieceMatch.Groups["file"].Value;
            string _rank = putPieceMatch.Groups["rank"].Value;
            MovingPiece = PieceMap.GetValueOrDefault(_piece) ?? string.Empty;
            ToRank = RankMap.GetValueOrDefault(_rank) ?? string.Empty;
            Promote = string.Empty;
            Put = "打";
            From = string.Empty;
        }
        else if (movementMatch.Success)
        {
            MovingPiece = PieceMap.GetValueOrDefault(movingPiece) ?? string.Empty;
            string move = movementMatch.Groups["move"].Value;
            bool promote = movementMatch.Groups["promote"].Length > 0;
            ToFile = move[2].ToString();
            ToRank = RankMap.GetValueOrDefault(move[3].ToString()) ?? string.Empty;
            Promote = promote ? "成" : string.Empty;
            Put = string.Empty;
            string fromRank = RankMap.GetValueOrDefault(move[1].ToString()) ?? string.Empty;
            From = $"({move[0]}{fromRank})";
        }
        else
        {
            throw new ArgumentException($"Unexpected movement text: {movementText}");
        }
    }

    private static readonly Dictionary<string, string> PieceMap = new()
    {
        ["P"] = "歩", ["+P"] = "と", ["p"] = "歩", ["+p"] = "と",
        ["L"] = "香", ["+L"] = "成香", ["l"] = "香", ["+l"] = "成香",
        ["N"] = "桂", ["+N"] = "成桂", ["n"] = "桂", ["+n"] = "成桂",
        ["S"] = "銀", ["+S"] = "成銀", ["s"] = "銀", ["+s"] = "成銀",
        ["G"] = "金", ["g"] = "金",
        ["K"] = "王", ["k"] = "玉",
        ["B"] = "角", ["+B"] = "馬", ["b"] = "角", ["+b"] = "馬",
        ["R"] = "飛", ["+R"] = "竜", ["r"] = "飛", ["+r"] = "竜",
    };

    private static readonly Dictionary<string, string> RankMap = new()
    {
        ["a"] = "一",
        ["b"] = "二",
        ["c"] = "三",
        ["d"] = "四",
        ["e"] = "五",
        ["f"] = "六",
        ["g"] = "七",
        ["h"] = "八",
        ["i"] = "九",
    };
}
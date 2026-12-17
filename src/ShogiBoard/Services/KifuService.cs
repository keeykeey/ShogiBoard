using System.Collections.Generic;
using System.Text.RegularExpressions;
using ShogiBoard.Models;
using System;

namespace ShogiBoard.Services;

public class KifuReader()
{
    public static IEnumerable<KifuMoveRecord> ReadLine(string kifu)
    {
        Queue<string> lines = new(kifu.Split("\n"));
        while (lines.TryDequeue(out string? line))
        {
            KifuMoveRecord? _kmr = KifuParser.TryGetMoveRecord(line);
            if (_kmr is KifuMoveRecord kmr)
            {
                yield return kmr;
            }
            else
            {
                continue;
            }
        }
    }

    public static IEnumerable<GameRecord<PositionAnalysisMove>> Read(string kifu, IPositionAnalysisService boardUpdater)
    {
        GameState gs = new();
        boardUpdater.InitGameState(gameState: gs, inAGame: true, playerIsBlack: true, blackCanMovePiece: true);
        GameTime prevBlackTimeControl = new(byoyomi: 0, timeControlMin: 0, timeControlSec: 0);
        GameTime prevWhiteTimeControl = new(byoyomi: 0, timeControlMin: 0, timeControlSec: 0);
        foreach ( KifuMoveRecord kmr in ReadLine(kifu))
        {
            if (kmr.Move is PositionAnalysisMove pam)
            {
                string pieceToTake = pam.MoveTo is Tile tile ? gs.Board.Get(file: tile.Files, rank: tile.Ranks) : string.Empty;
                bool success = boardUpdater.TryApplyBoardDataNext(from: pam.MoveFrom, to: pam.MoveTo, reverse: pam.DoReverse, state: gs);
                if (success)
                {
                    bool turnIsBlack = kmr.Turn % 2 == 1;
                    GameTime t = new(
                        byoyomi: int.TryParse(kmr.Byoyomi.AsSpan(2, 2), out int b) ? b : 0,
                        timeControlMin: int.TryParse(kmr.TimeControl.AsSpan(3,2), out int m) ? m : 0,
                        timeControlSec: int.TryParse(kmr.TimeControl.AsSpan(6,2), out int s) ? s : 0
                    );
                    GameRecord<PositionAnalysisMove> gr = new(
                        move: pam, resigned: kmr.Resigned, pieceTaked: pieceToTake, score: null,
                        timeControlMinBlack: turnIsBlack ? t.TimeControlMin : prevBlackTimeControl.TimeControlMin,
                        timeControlMinWhite: turnIsBlack ? prevWhiteTimeControl.TimeControlMin : t.TimeControlMin,
                        timeControlSecBlack: turnIsBlack ? t.TimeControlSec : prevBlackTimeControl.TimeControlSec,
                        timeControlSecWhite: turnIsBlack ? prevWhiteTimeControl.TimeControlSec : t.TimeControlSec,
                        byoyomiBlack: turnIsBlack ? t.ByoyomiSec : prevBlackTimeControl.ByoyomiSec,
                        byoyomiWhite: turnIsBlack ? prevWhiteTimeControl.ByoyomiSec : t.ByoyomiSec);
                    
                    yield return gr;
                }
            }
        }
    }
}

// 1 ７六歩(77)   ( 0:03/00:00:03)
// 121 ６八銀打   ( 0:15/00:09:40)
// 106 ４八角成(15)   ( 0:15/00:05:45)
// 106 ４八角不成(15)   ( 0:15/00:05:45)
// 98 投了
public partial class KifuParser
{
    private static readonly Dictionary<string, int> FileMap = new()
    {
        ["１"] = 1, ["２"] = 2, ["３"] = 3, ["４"] = 4, ["５"] = 5, ["６"] = 6, ["７"] = 7, ["８"] = 8, ["９"] = 9,
        ["1"] = 1, ["2"] = 2, ["3"] = 3, ["4"] = 4, ["5"] = 5, ["6"] = 6, ["7"] = 7, ["8"] = 8, ["9"] = 9,
    };

    private static readonly Dictionary<string, int> RankMap = new()
    {
        ["一"] = 1, ["二"] = 2, ["三"] = 3, ["四"] = 4,  ["五"] = 5,  ["六"] = 6, ["七"] = 7, ["八"] = 8, ["九"] = 9,
    };

    private static readonly Dictionary<string, string> PieceFromPieceStandMap = new()
    {
        ["歩"] = "P", ["香"] = "L", ["桂"] = "N", ["銀"] = "S", ["金"] = "G", ["飛"] = "R", ["角"] = "B",
    };

    [GeneratedRegex(@"(?<turn>[0-9]+)\s+(?<toFile>[\d])(?<toRank>[一二三四五六七八九])(?<piece>成?[歩香桂銀金王玉角飛馬竜龍と]{1})(?<promote>不?成)?(?<from>\([1-9]{2}\))?(?<put>打?)\s+\(\s?(?<byoyomi>[0-9]:[0-9]{2})/(?<timeControl>[0-9:]{2}:[0-9]{2}:[0-9]{2})\s?\)")]
    public static partial Regex KifuMoveRegex();

    [GeneratedRegex(@"(?<turn>[0-9]+)\s+(?<resign>\u6295\u4E86)")]
    public static partial Regex KifuResignRegex();

    public static KifuMoveRecord? TryGetMoveRecord(string text)
    {
        Match moveMatch = KifuMoveRegex().Match(text);
        Match resignMatch = KifuResignRegex().Match(text);
        if (moveMatch.Success)
        {
            string _toFile = moveMatch.Groups["toFile"].Value;
            string _toRank = moveMatch.Groups["toRank"].Value;
            string _piece = moveMatch.Groups["piece"].Value;
            bool promote = moveMatch.Groups["promote"].Value.Length == 1;
            string _from = moveMatch.Groups["from"].Value;  // expect like (46)
            bool isPutFromPieceStand = moveMatch.Groups["put"].Value.Length == 1;
            string byoyomi = moveMatch.Groups["byoyomi"].Value;
            string timeControl = moveMatch.Groups["timeControl"].Value;
            if (FileMap.TryGetValue(_toFile, out int toFile) && RankMap.TryGetValue(_toRank, out int toRank)
            ) {
                string piece = PieceFromPieceStandMap.GetValueOrDefault(_piece) ?? string.Empty;
                if (isPutFromPieceStand && piece == string.Empty) return null;
                int turn = int.Parse(moveMatch.Groups["turn"].Value);  // we know turn has number string.
                piece = (turn % 2 == 1) ? piece : piece!.ToLower();

                IPosition from = _from != string.Empty ? new Tile(file: int.Parse(_from[1].ToString()), rank: int.Parse(_from[2].ToString())) : new PieceStandPosition($"{piece}*");
                Tile to = new(file: toFile, rank: toRank);
                PositionAnalysisMove pam = new(From: from, To: to, Reverse: promote, Flip: false);
                bool resigned = false;
                KifuMoveRecord kmr = new(turn: turn, positionAnalysisMove: pam, resigned: resigned, byoyomi: byoyomi, timeControl: timeControl);
                return kmr;
            }
        }
        else if(resignMatch.Success)
        {
            int turn = int.Parse(resignMatch.Groups["turn"].Value);  // we know turn has number string.
            KifuMoveRecord kmr = new(turn: turn, resigned: true);
            return kmr;
        }

        return null;
    }
}

public class KifuHelper
{
    private static readonly Dictionary<int, string> FileMap = new()
    {
        [1] = "１",
        [2] = "２",
        [3] = "３",
        [4] = "４",
        [5] = "５",
        [6] = "６",
        [7] = "７",
        [8] = "８",
        [9] = "９",
    };

    private static readonly Dictionary<int, string> RankMap = new()
    {
        [1] = "一",
        [2] = "二",
        [3] = "三",
        [4] = "四",
        [5] = "五",
        [6] = "六",
        [7] = "七",
        [8] = "八",
        [9] = "九",
    };

    private static readonly Dictionary<string, string> PieceMap = new()
    {
        ["p"] = "歩", ["P"] = "歩",
        ["l"] = "香", ["L"] = "香",
        ["n"] = "桂", ["N"] = "桂",
        ["s"] = "銀", ["S"] = "銀",
        ["g"] = "金", ["G"] = "金",
        ["k"] = "玉", ["K"] = "王",
        ["r"] = "飛", ["R"] = "飛",
        ["b"] = "角", ["B"] = "角",
        ["+p"] = "と", ["+P"] = "と",
        ["+l"] = "成香", ["+L"] = "成香",
        ["+n"] = "成桂", ["+N"] = "成桂",
        ["+s"] = "成銀", ["+S"] = "成銀",
        ["+r"] = "龍", ["+R"] = "龍",
        ["+b"] = "馬", ["+B"] = "馬",
    };

    // public static string ToKifuString(int toFile, int toRank, string piece, bool doPromote, bool putFromPieceStand)
    public static string ToKifuString(IPosition from, Tile to, string piece, bool doPromote, bool putFromPieceStand)
    {
        string moveFrom = string.Empty;
        if (from is Tile fromTile)
        {
            moveFrom = $"({fromTile.Files}{fromTile.Ranks})";
        }
        if (!FileMap.TryGetValue(to.Files, out string? file))
        {
            throw new ArgumentException($"Got unexpected file: {to.Files}");
        }
        if (!RankMap.TryGetValue(to.Ranks, out string? rank))
        {
            throw new ArgumentException($"Got unexpected rank: {to.Ranks}");
        }
        if (!PieceMap.TryGetValue(piece, out string? p))
        {
            throw new ArgumentException($"Got unexpected piece: {piece}");
        }
        if (doPromote && putFromPieceStand)
        {
            throw new ArgumentException("Both of doPromote and putFromPieceStand is true");
        }
        string promote = doPromote ? "成" : string.Empty;
        string put = putFromPieceStand ? "打" : string.Empty;
        return $"{file}{rank}{p}{promote}{moveFrom}{put}";
    }
}

public class KifuExporter
{
    public static string MoveToKifuFoamat(IEnumerable<Move> moves, GameState state)
    {
        int turn = 0;
        List<string>kifuList = [];
        GameService service = new();
        foreach (Move m in moves)
        {
            turn += 1;
            IPosition from = m.MoveFrom;
            Tile to = m.MoveTo;
            string movingPiece = from is Tile tfrom
                ? state.Board.Get(rank: tfrom.Ranks, file: tfrom.Files)
                : from is PieceStandPosition psp ? psp.PieceChar : string.Empty;
            if (movingPiece == string.Empty) throw new Exception("Got empty moving piece. Game record might be broken");

            service.BoardDataNext(m.MoveFrom, m.MoveTo, m.DoPromote, state);
            string movementText = KifuHelper.ToKifuString(from: from, to: to, piece: movingPiece, doPromote: m.DoPromote, putFromPieceStand: from is PieceStandPosition);
            kifuList.Add($"{turn} {movementText}   ( 0:00/00:00:00)");

        }
        return string.Join("\n", kifuList);
    }

    public static string CreateHirateKifuFormatText(GameRecordHead head, GameState state)
    {
        IGameRecord? runner = head.GetNext();
        List<Move> kifuList = [];

        bool resigned = false;
        while (runner is GameRecord<Move> record)
        {
            if (record.Resigned)
            {
                resigned = true;
                break;
            }
            kifuList.Add(record.Move);
            runner = runner.GetNext();
        }

        string body = MoveToKifuFoamat(kifuList, state);
        if (resigned)
        {
            int turn = kifuList.Count + 1;
            body = $"{body}\n{turn} 投了";
        }

        string header = "手合割：平手\n初期局面：通常\n手数----指手---------消費時間--";

        string kifu = $"{header}\n{body}";

        return kifu;
    }
}

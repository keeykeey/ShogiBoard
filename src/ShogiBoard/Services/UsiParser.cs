using System.Collections.Generic;
using System.Text.RegularExpressions;
using ShogiBoard.Models;

namespace ShogiBoard.Services;

public partial class UsiParser
{
    [GeneratedRegex(@"^bestmove\s+(?<best>[^\s]+)(?:\s+ponder\s+(?<ponder>[^\s]+))?")]
    private static partial Regex BestmoveRegex();

    public static string ParseBestmove(string input)
    {
        if (input.StartsWith($"{UsiMessage.BEST_MOVE} {UsiMessage.RESIGN}"))
        {
            return UsiMessage.RESIGN;
        }

        Match match = BestmoveRegex().Match(input);

        if (match.Success)
        {
            string bestMove = match.Groups["best"].Value;
            return bestMove;
        }

        return "";
    }

    // "info time 27 depth 4 nodes 9593 score cp -1286 pv 5a4b P*2d 1d1e 2d2c+"
    // "info depth 23 seldepth 25 multipv 2 score cp -95 nodes 7177268 nps 7460777 hashfull 34 time 962 pv 4a3b 7i6h 3c3d 6h7g 7a7b"
    // The order of the depth, multipv, score, pv in the usi is not consistant, so we need to extract them separately.
    [GeneratedRegex(@"depth\s(?<depth>[0-9]+)")]
    private static partial Regex DepthRegex();
    [GeneratedRegex(@"multipv\s(?<multipv>[0-9]+)")]
    private static partial Regex MultiPvRegex();
    [GeneratedRegex(@"score[\s]+cp[\s]+(?<score>[-]?[0-9]+)")]
    private static partial Regex ScoreRegex();
    [GeneratedRegex(@"\spv[\s]+(?<pv>([a-zA-Z1-9*+]+(\s)?)+)")]
    private static partial Regex PvRegex();

    public static UsiInfo? ParseUsiInfo(string usiInfo, bool turnIsBlack)
    {
        Match depthMatch = DepthRegex().Match(usiInfo);
        Match multipvMatch = MultiPvRegex().Match(usiInfo);
        Match scoreMatch = ScoreRegex().Match(usiInfo);
        Match pvMatch = PvRegex().Match(usiInfo);

        if (!depthMatch.Success || !scoreMatch.Success || !pvMatch.Success) return null;

        string _depth = depthMatch.Success ? depthMatch.Groups["depth"].Value : string.Empty;
        string _multipv = multipvMatch.Success ? multipvMatch.Groups["multipv"].Value : string.Empty;
        string _score = scoreMatch.Success ? scoreMatch.Groups["score"].Value : string.Empty;
        string pv = pvMatch.Success ? pvMatch.Groups["pv"].Value : string.Empty;

        int depth = int.TryParse(_depth, out var d) ? d : 0;
        int multipv = int.TryParse(_multipv, out var m) ? m : 0;
        int score = int.TryParse(_score, out var s) ? s : 0;
        score = turnIsBlack ? -score : score;
        return new UsiInfo(depth: depth, multipv: multipv, score: score, pv: pv, turnIsBlack);
    }

    public static Dictionary<int, UsiInfo> ExtractUsiInfos(IEnumerable<string> texts, bool turnIsBlack)
    {
        Dictionary<int, UsiInfo> pairs = [];
        foreach(var text in texts)
        {
            UsiInfo? _usiInfo = ParseUsiInfo(text, turnIsBlack);
            if (_usiInfo is UsiInfo usiInfo)
            {
                if (usiInfo.Moves.Count < 1 || usiInfo.Score is null) continue;
                if (pairs.TryGetValue(usiInfo.MultiPv, out UsiInfo prev) && (prev.Depth >= usiInfo.Depth)) continue;

                pairs[usiInfo.MultiPv] = usiInfo;
            }
        }

        return pairs;
    }
}

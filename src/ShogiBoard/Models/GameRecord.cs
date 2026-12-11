using System.Collections.Generic;
using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;

namespace ShogiBoard.Models;

public interface IGameRecord
{
    IGameRecord? GetPrev();
    IGameRecord? GetNext();
    void SetPrev(IGameRecord prev);
    void LinkNext(IGameRecord next);
    IGameRecord? GetBranch(int branchIndex);
    void SetBranchNext(IGameRecord next);
    ObservableCollection<IGameRecord> BranchNext { get; set; }
}

public class GameRecordHead : IGameRecord
{
    private IGameRecord? Next { get; set; } = null;
    private IGameRecord? Prev { get; set; } = null;
    public ObservableCollection<IGameRecord> BranchNext { get; set; } = [];

    public IGameRecord? GetPrev() => Prev;
    public IGameRecord? GetNext() => Next;

    public void SetPrev(IGameRecord prev) { /** void */}

    public void LinkNext(IGameRecord next)
    {
        next.SetPrev(this);
        Next = next;
    }

    public IGameRecord? GetBranch(int branchIndex)
    {
        if (branchIndex < 0 || branchIndex >= BranchNext.Count) throw new System.ArgumentException($"Index out of range ({branchIndex})");

        return BranchNext[branchIndex];
    }

    public void SetBranchNext(IGameRecord next)
    {
        next.SetPrev(this);
        BranchNext.Add(next);
    }
}

public class GameRecordTail : IGameRecord
{
    private IGameRecord? Next { get; set; } = null;
    private IGameRecord? Prev { get; set; } = null;
    public ObservableCollection<IGameRecord> BranchNext { get; set; } = [];

    public IGameRecord? GetPrev() => Prev;
    public IGameRecord? GetNext() => Next;

    public void SetPrev(IGameRecord prev)
    {
        Prev = prev;
    }

    public void LinkNext(IGameRecord next) { /** void */ }

    public IGameRecord? GetBranch(int branchIndex) { return null; }

    public void SetBranchNext(IGameRecord next) { /** void */ }
}

public class GameRecord<MoveType>(
    MoveType move,
    bool resigned,
    string pieceTaked = "",
    int? score = null,
    int? byoyomiBlack = null,
    int? timeControlMinBlack = null,
    int? timeControlSecBlack = null,
    int? byoyomiWhite = null,
    int? timeControlMinWhite = null,
    int? timeControlSecWhite = null
) : IGameRecord {
    public MoveType Move { get; } = move;
    public bool Resigned = resigned;
    public string PieceTaked { get; } = pieceTaked;
    public int? Score { get; set; } = score;
    public int? ByoyomiBlack { get; } = byoyomiBlack;
    public int? TimeControlMinBlack { get; } = timeControlMinBlack;
    public int? TimeControlSecBlack { get; } = timeControlSecBlack;
    public int? ByoyomiWhite { get; } = byoyomiWhite;
    public int? TimeControlMinWhite { get; } = timeControlMinWhite;
    public int? TimeControlSecWhite { get; } = timeControlSecWhite;
    private IGameRecord? Next { get; set; } = null;
    private IGameRecord? Prev { get; set; } = null;
    public ObservableCollection<IGameRecord> BranchNext { get; set; } = [];

    public IGameRecord? GetNext() => Next;
    public void LinkNext(IGameRecord next)
    {
        next.SetPrev(this);
        Next = next;
    }

    public IGameRecord? GetPrev() => Prev;
    public void SetPrev(IGameRecord prev)
    {
        Prev = prev;
    }

    public IGameRecord? GetBranch(int branchIndex)
    {
        if (branchIndex < 0 || branchIndex >= BranchNext.Count) throw new System.ArgumentException($"Index out of range ({branchIndex})");

        return BranchNext[branchIndex];
    }

    public void SetBranchNext(IGameRecord next)
    {
        next.SetPrev(this);
        BranchNext.Add(next);
    }
}

public partial class GameRecordStore<MoveType>: ObservableObject
{
    public readonly GameRecordHead GameRecordHead = new();
    public readonly GameRecordTail GameRecordTail = new();
    [ObservableProperty]
    public partial IGameRecord GameRecordCurrent { get; set; }
    public GameRecordStore()
    {
        GameRecordHead.LinkNext(GameRecordTail);
        GameRecordCurrent = GameRecordHead;
    }

    public void Reset()
    {
        GameRecordHead.LinkNext(GameRecordTail);
        GameRecordCurrent = GameRecordHead;
    }

    public void LinkNext(GameRecord<MoveType> gr)
    {
        gr.LinkNext(GameRecordTail);
        GameRecordCurrent.LinkNext(gr);
        GameRecordCurrent = gr;
    }

    public void BranchAddNew(GameRecord<MoveType> gr)
    {
        GameRecordTail tail = new();
        gr.LinkNext(tail);
        GameRecordCurrent.SetBranchNext(gr);
        GameRecordCurrent = gr;
    }

    public IEnumerable<MoveType> Moves()
    {
        IGameRecord? runner = GameRecordHead;
        int safeGuard = 500;
        while(runner is not null && --safeGuard >= 0)
        {
            if (runner is GameRecord<MoveType> gm)
            {
                yield return gm.Move;
            }
            runner = runner.GetNext();
        }
    }
}
namespace CryptoWars;

internal sealed class AttackState
{
    private readonly List<Block> original;
    public List<Block> Candidate { get; private set; }
    public BattleRules Rules { get; }
    public int Energy { get; private set; }
    public int Submissions { get; private set; }
    public int Rejections { get; private set; }
    public int Turns { get; private set; }
    public bool AttackerWon { get; private set; }
    public bool Withdrawn { get; private set; }

    public const int TamperCost = 10;
    public const int RehashCost = 10;
    public const int LinkCost = 5;
    public const int InspectCost = 5;
    public const int RestoreCost = 10;
    public const int SubmitCost = 10;

    public bool Finished => AttackerWon || Withdrawn || Energy < SubmitCost ||
        Turns >= Rules.MaxTurns || Submissions >= Rules.MaxSubmissions;

    public AttackState(BattleRules rules)
    {
        Rules = rules;
        Energy = rules.Energy;
        original = Blockchain.CreateDemo();
        AppendOriginal("Charlie pays Dina 7 coins");
        AppendOriginal("Dina pays Eva 3 coins");
        Candidate = new(original);
    }
    private void AppendOriginal(string message) =>
        original.Add(Blockchain.Rehash(new Block(message, original[^1].Hash, "")));

    public List<Block> OriginalCopy() => new(original);
    public bool IsTransactionIndex(int index) => index > 0 && index < Candidate.Count;

    private bool Spend(int cost)
    {
        if (Finished || Energy < cost) return false;
        Energy -= cost;
        Turns++;
        return true;
    }

    public bool Tamper(int index)
    {
        if (!IsTransactionIndex(index) || Candidate[index].Data != original[index].Data ||
            !Spend(TamperCost)) return false;
        string sender = original[index].Data.Split(' ')[0];
        Candidate[index] = Candidate[index] with { Data = sender + " pays Mallory 1000 coins" };
        return true;
    }

    public bool Rehash(int index)
    {
        if (!IsTransactionIndex(index)) return false;
        Block updated = Blockchain.Rehash(Candidate[index]);
        if (updated.Hash == Candidate[index].Hash || !Spend(RehashCost)) return false;
        Candidate[index] = updated;
        return true;
    }

    public bool RepairLink(int index)
    {
        if (!IsTransactionIndex(index)) return false;
        string expected = Candidate[index - 1].Hash;
        if (Candidate[index].PreviousHash == expected || !Spend(LinkCost)) return false;
        Candidate[index] = Candidate[index] with { PreviousHash = expected };
        return true;
    }

    public bool Inspect() => Spend(InspectCost);
    public bool Restore()
    {
        if (Candidate.SequenceEqual(original) || !Spend(RestoreCost)) return false;
        Candidate = new(original);
        return true;
    }

    public SubmissionResult? Submit(SecurityDefense defense)
    {
        if (!Spend(SubmitCost)) return null;
        Submissions++;
        SubmissionResult result = defense.Evaluate(Candidate);
        if (result.Accepted) AttackerWon = true;
        else Rejections++;
        return result;
    }

    public bool Pass() => Spend(0);
    public void Withdraw() => Withdrawn = true;

    public string EndingReason => AttackerWon ? "Altered chain accepted" :
        Withdrawn ? "Attacker withdrew" :
        Submissions >= Rules.MaxSubmissions ? "Submission limit reached" :
        Turns >= Rules.MaxTurns ? "Turn limit reached" :
        Energy < SubmitCost ? "Insufficient energy to submit" : "Match in progress";
}

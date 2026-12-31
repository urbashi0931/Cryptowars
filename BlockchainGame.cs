using System.Security.Cryptography;
using System.Text;

namespace CryptoWars;

internal static class BlockchainGame
{
    public static int PlayCampaign(string playerName)
    {
        Console.WriteLine($"Player: {playerName}");

        List<Block> original = Blockchain.CreateDemo();

        // Extend the demo into a five-block puzzle.
        original.Add(Blockchain.Rehash(new Block(
            "Charlie pays Alice 7 coins", original[^1].Hash, "")));
        original.Add(Blockchain.Rehash(new Block(
            "Alice pays Mallory 12 coins", original[^1].Hash, "")));

        Console.WriteLine("Complete both rounds to earn 250 campaign XP.");

        if (!BlockchainPuzzleRound(original))
        {
            Console.WriteLine("[MISSION FAILED] Round 1 was not completed.");
            Console.WriteLine("Campaign XP earned: 0");
            return 0;
        }

        Console.WriteLine("[ROUND 1 COMPLETE] 100 provisional XP");

        if (!ProofOfWorkRound(original[^1].Hash))
        {
            Console.WriteLine("[MISSION FAILED] Round 2 was not completed.");
            Console.WriteLine("Campaign XP earned: 0");
            return 0;
        }

        Console.WriteLine("[ROUND 2 COMPLETE] 150 provisional XP");
        Console.WriteLine("[MISSION SUCCESS] +250 campaign XP");
        return 250;
    }

    private static bool BlockchainPuzzleRound(List<Block> original)
    {
        Console.WriteLine("\n========== ROUND 1: BLOCKCHAIN PUZZLE ==========");
        Console.WriteLine("Reconstruct the blockchain in its correct order.");
        Console.WriteLine("The genesis block has previous hash 0.");
        Console.WriteLine("Each next block's previous hash must equal");
        Console.WriteLine("the preceding block's hash.");

        List<Block> shuffled = new(original);

        // Shuffle all blocks and ensure they are not already in order.
        do
        {
            for (int i = shuffled.Count - 1; i > 0; i--)
            {
                int j = Random.Shared.Next(i + 1);
                (shuffled[i], shuffled[j]) = (shuffled[j], shuffled[i]);
            }
        } while (shuffled.SequenceEqual(original));

        for (int i = 0; i < shuffled.Count; i++)
        {
            Block block = shuffled[i];

            Console.WriteLine($"\nOption {i + 1}: {block.Data}");
            Console.WriteLine($"Hash:     {block.Hash}");
            Console.WriteLine($"Previous: {block.PreviousHash}");
        }

        List<Block> reconstructed = new();
        HashSet<int> selected = new();

        for (int position = 0; position < shuffled.Count; position++)
        {
            int choice;
            do
            {
                choice = ReadInt(
                    $"Choose option for block {position}: ",
                    1, shuffled.Count);

                if (selected.Contains(choice))
                    Console.WriteLine("That block has already been selected.");
            } while (!selected.Add(choice));

            reconstructed.Add(shuffled[choice - 1]);
        }

        Console.WriteLine("\n========== VALIDATION ==========");

        // Validate both the data hashes and links, then check the intended order.
        bool valid = Blockchain.Validate(reconstructed)
                     && reconstructed.SequenceEqual(original);

        ExperimentLogger.Write("blockchain_puzzle", 256,
            shuffled.Count, 1, valid ? 1.0 : 0.0,
            $"blocks={shuffled.Count};round_xp={(valid ? 100 : 0)}");

        if (!valid)
            Console.WriteLine("Incorrect sequence. Match each previous hash to its predecessor.");

        return valid;
    }

    private static bool ProofOfWorkRound(string previousHash)
    {
        Console.WriteLine(
            "\n========== ROUND 2: EFFICIENT MINING CHALLENGE =========="
        );

        const int maxBudget = 768;
        const string prefix = "00";
        const double p = 1.0 / 256.0;

        // Randomly select the target probability.
        int[] targetOptions = { 70, 80, 85, 90, 95 };

        int targetPercent = targetOptions[
            Random.Shared.Next(targetOptions.Length)
        ];

        double targetProbability = targetPercent / 100.0;

        // Calculate the minimum required attempts.
        int minimumBudget = (int)Math.Ceiling(
            Math.Log(1.0 - targetProbability) /
            Math.Log(1.0 - p)
        );

        Console.WriteLine(
            "OBJECTIVE: Find the minimum attempt budget."
        );

        Console.WriteLine(
            $"Required success probability: {targetPercent}%"
        );

        Console.WriteLine("A valid hash begins with 00.");
        Console.WriteLine("Success probability per attempt: 1/256.");

        Console.WriteLine("\nMATHEMATICAL HINT:");
        Console.WriteLine("P(success) = 1 - (1 - p)^m");
        Console.WriteLine("Round the minimum attempt count UP.");

        int budget = ReadInt(
            $"Enter minimum attempts (1-{maxBudget}): ",
            1, maxBudget
        );

        double predictedProbability =
            1.0 - Math.Pow(1.0 - p, budget);

        bool targetReached = budget >= minimumBudget;
        bool efficient = budget == minimumBudget;

        Console.WriteLine("\n========== BUDGET EVALUATION ==========");

        Console.WriteLine($"Your budget: {budget}");

        Console.WriteLine(
            $"Estimated success probability: {predictedProbability:P4}"
        );

        Console.WriteLine(
            $"Minimum required attempts: {minimumBudget}"
        );

        if (!targetReached)
        {
            Console.WriteLine(
                "[FAILED] Your budget is below the minimum."
            );
        }
        else if (!efficient)
        {
            Console.WriteLine(
                "[FAILED] Probability target met, but budget is not minimal."
            );

            Console.WriteLine(
                $"You allocated {budget - minimumBudget} extra attempts."
            );
        }
        else
        {
            Console.WriteLine(
                "[CORRECT] Target reached with minimum budget."
            );
        }

        // Perform a real SHA-256 mining experiment.

        string challenge =
            $"CryptoWars|{previousHash}|{Guid.NewGuid():N}";

        bool found = false;
        int attemptsUsed = 0;

        Console.WriteLine("\n========== MINING EXPERIMENT ==========");

        for (int nonce = 0; nonce < budget; nonce++)
        {
            attemptsUsed++;

            string input = $"{challenge}|{nonce}";

            string hash = Convert.ToHexString(
                SHA256.HashData(Encoding.UTF8.GetBytes(input))
            );

            if (!hash.StartsWith(prefix, StringComparison.Ordinal))
                continue;

            found = true;

            Console.WriteLine($"[VALID HASH FOUND] Nonce: {nonce}");
            Console.WriteLine($"Hash: {hash}");

            Console.WriteLine(
                $"Attempts used: {attemptsUsed}/{budget}"
            );

            break;
        }

        if (!found)
        {
            Console.WriteLine("[NO VALID HASH FOUND]");
            Console.WriteLine(
                "Even a high probability does not guarantee success."
            );
        }

        // Reward mathematical reasoning rather than mining luck.

        int xp = efficient ? 150 : 0;

        ExperimentLogger.Write(
            "blockchain_efficient_mining",
            256,
            budget,
            1,
            found ? 1.0 : 0.0,
            $"target_percent={targetPercent};" +
            $"minimum={minimumBudget};" +
            $"attempts_used={attemptsUsed};" +
            $"budget_correct={efficient};" +
            $"mining_success={found};" +
            $"round_xp={xp}"
        );

        Console.WriteLine("\n========== ROUND RESULT ==========");
        Console.WriteLine($"Round XP: {xp}/150");

        if (efficient)
            Console.WriteLine("[ROUND PASSED]");
        else
            Console.WriteLine("[ROUND FAILED]");

        return efficient;
    }

    public static void PlaySinglePlayer(string attacker)
    {
        Console.WriteLine("1. Easy: hash-only defense");
        Console.WriteLine("2. Medium: automated RSA signature guard");
        Console.WriteLine("3. Hard: trusted checkpoint and automated RSA signature guard");
        var difficulty = (Difficulty)ReadInt("Difficulty: ", 1, 3);
        var rules = BattleRules.For(difficulty);
        const string defender = "Sentinel AI";
        var state = new AttackState(rules);
        using var defense = new SecurityDefense(state.OriginalCopy(), rules);
        var bot = new AutomatedDefender();
        string attackerStatus = "No submissions yet.";

        Console.WriteLine("\nObjective: submit an altered, internally valid fictional blockchain.");
        Console.WriteLine("The defender can protect selected transactions or the fixed checkpoint.");
        Console.WriteLine("Each completed action consumes a turn; rejected submissions may be retried.");
        Console.WriteLine("This is a policy experiment, not an attack on a real blockchain.");
        Wait();

        while (!state.Finished)
        {
            Console.Clear();
            Console.WriteLine($"=== BLOCKCHAIN HEIST | {attacker} / ATTACKER ===");
            Console.WriteLine($"Turn {state.Turns + 1}/{rules.MaxTurns} | Energy {state.Energy}/{rules.Energy} | " +
                $"Submissions {state.Submissions}/{rules.MaxSubmissions}");
            Console.WriteLine($"Last submission: {attackerStatus}\n");
            ShowChain(state.Candidate);
            AttackerTurn(state, defense, ref attackerStatus);
            if (state.Finished) break;
            bot.TakeTurn(state, defense);
        }

        Console.Clear();
        bool won = state.AttackerWon;
        string winner = won ? attacker : defender;
        Console.WriteLine($"=== MATCH OVER — {winner} WINS ===");
        Console.WriteLine(state.EndingReason);
        Console.WriteLine(defense.Describe());
        Console.WriteLine($"Turns: {state.Turns} | Submissions: {state.Submissions} | Rejections: {state.Rejections}");
        Console.WriteLine($"Remaining attack energy: {state.Energy}/{rules.Energy}");
        Console.WriteLine($"Remaining defense points: {defense.Points}/{rules.DefensePoints}");
        Console.WriteLine("\nFinal candidate chain:");
        ShowChain(state.Candidate);

        // Only an accepted altered chain earns attacker victory. Efficiency
        // and submission discipline make successful strategies distinguishable.
        int attackerScore = won
            ? 300 + (int)(100.0 * state.Energy / rules.Energy) +
                Math.Max(0, 100 - 25 * state.Rejections)
            : 0;
        int defenderScore = won ? 0 : 300 +
            (int)(100.0 * defense.Points / Math.Max(1, rules.DefensePoints)) +
            Math.Min(100, state.Rejections * 50);
        Console.WriteLine($"Attacker score: {attackerScore}/500 | Defender score: {defenderScore}/500");
        Console.WriteLine(won
            ? "Lesson: hash consistency cannot establish transaction authentication or consensus."
            : "Lesson: an incomplete or protected chain can be rejected. Review hash links and active guards.");
        ExperimentLogger.Write("blockchain_singleplayer",
            256, state.Submissions, 1, won ? 1.0 : 0.0,
            $"mode={rules.Difficulty};" +
            $"winner_role={(won ? "attacker" : "defender")};turns={state.Turns};" +
            $"rejections={state.Rejections};energy={state.Energy};defense_points={defense.Points};" +
            $"attacker_score={attackerScore};defender_score={defenderScore};" +
            $"signature_block={defense.GuardedBlock?.ToString() ?? "none"};checkpoint={defense.CheckpointActive}");
    }

    private static void AttackerTurn(AttackState state, SecurityDefense defense, ref string status)
    {
        while (true)
        {
            Console.WriteLine("\n[1] Modify transaction (-10 energy)");
            Console.WriteLine("[2] Recalculate block hash (-10)");
            Console.WriteLine("[3] Repair previous-hash link (-5)");
            Console.WriteLine("[4] Validate local chain (-5)");
            Console.WriteLine("[5] Inspect active defenses (-5)");
            Console.WriteLine("[6] Restore original chain (-10)");
            Console.WriteLine("[7] Submit candidate chain (-10)");
            Console.WriteLine("[8] Pass turn");
            Console.WriteLine("[0] Withdraw");
            int action = ReadInt("Action: ", 0, 8);
            bool acted;
            switch (action)
            {
                case 0: state.Withdraw(); return;
                case 1:
                    acted = state.Tamper(Target(state));
                    if (acted) Console.WriteLine("Transaction changed; its stored hash is now stale.");
                    break;
                case 2:
                    acted = state.Rehash(Target(state));
                    if (acted) Console.WriteLine("Hash recalculated. Check later blocks for stale links.");
                    break;
                case 3:
                    acted = state.RepairLink(Target(state));
                    if (acted) Console.WriteLine("Link updated. Recalculate this block's hash next.");
                    break;
                case 4:
                    acted = state.Inspect();
                    if (acted) Console.WriteLine(Blockchain.Validate(state.Candidate)
                        ? "Local chain is valid (not necessarily authorized)." : "Local chain is invalid.");
                    break;
                case 5:
                    acted = state.Inspect();
                    if (acted) Console.WriteLine(defense.Describe());
                    break;
                case 6:
                    acted = state.Restore();
                    if (acted) Console.WriteLine("Original chain restored. Spent energy and turns are not refunded.");
                    break;
                case 7:
                    var result = state.Submit(defense);
                    acted = result is not null;
                    if (result is not null)
                    {
                        status = $"{result.Status}: {result.Message}";
                        Console.WriteLine(status);
                    }
                    break;
                default: acted = state.Pass(); break;
            }
            if (acted) { Wait(); return; }
            Console.WriteLine("Action unavailable: insufficient energy, a no-op, or invalid target. No turn spent.");
        }
    }

    private static int Target(AttackState state) =>
        ReadInt($"Transaction block (1-{state.Candidate.Count - 1}): ", 1, state.Candidate.Count - 1);

    private static void ShowChain(List<Block> chain)
    {
        foreach (var (block, i) in chain.Select((b, i) => (b, i)))
            Console.WriteLine($"[{i}] {block.Data}\n    hash={block.Hash[..12]}...   prev={block.PreviousHash[..Math.Min(12, block.PreviousHash.Length)]}");
    }

    private static void Wait()
    {
        Console.WriteLine("\nPress Enter to continue...");
        Console.ReadLine();
    }
    private static int ReadInt(string prompt, int min, int max)
    {
        while (true)
        {
            Console.Write(prompt);
            string? line = Console.ReadLine();
            if (line is null) throw new EndOfStreamException("Console input ended.");
            if (int.TryParse(line, out int n) && n >= min && n <= max) return n;
            Console.WriteLine($"Enter a whole number from {min} to {max}.");
        }
    }
}

internal sealed class AutomatedDefender
{
    private int[] lastAudit = [];
    public void TakeTurn(AttackState state, SecurityDefense defense)
    {
        if (defense.HasPurchasedGuard || !defense.SignaturesAllowed) return;
        // The bot uses the previous audit rather than omniscient access to target selection.
        // A checkpoint already protects the prefix, so the hard bot prioritizes its suffix.
        int target = lastAudit.FirstOrDefault(i => !defense.CheckpointActive || i > SecurityDefense.CheckpointIndex);
        if (target != 0 && defense.ActivateSignature(target))
            return;
        if (defense.Points >= SecurityDefense.GuardCost + SecurityDefense.AuditCost)
            lastAudit = defense.Audit(state.Candidate) ?? [];
    }
}

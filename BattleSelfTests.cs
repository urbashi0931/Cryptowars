using System.Diagnostics;
using System.Security.Cryptography;
using System.Text.RegularExpressions;

namespace CryptoWars;

// Dependency-free regression checks: dotnet run --project CryptoWars.csproj -- --self-test or on CMD run dotnet run -- --self-test
internal static class BattleSelfTests
{
    public static int Run()
    {
        if (IsIsolatedChild()) return RunCampaignChild();

        int passed = 0, failed = 0;
        void Test(string name, Action check)
        {
            try { check(); Console.WriteLine($"[PASS] {name}"); passed++; }
            catch (Exception e) { Console.WriteLine($"[FAIL] {name}: {e.Message}"); failed++; }
        }

        // CryptoWars campaign primitives: deterministic cases only.
        Console.WriteLine("\n=== CAMPAIGN CRYPTOGRAPHY ===");
        Test("Collision Hunter: distinct ASCII messages with the same 8-bit hash", () =>
        {
            Require("ab" != "bA" && CryptoExperiments.ToyHash("ab") == 0x28 &&
                CryptoExperiments.ToyHash("bA") == 0x28, "Expected known toy-hash collision");
            Require(CryptoExperiments.ToyHash("a") != CryptoExperiments.ToyHash("b"),
                "Different digests must not be recognized as a collision");
        });
        Test("Birthday Paradox: one attempt cannot collide", () =>
        {
            var result = CryptoExperiments.Birthday(4, 1, 8);
            Require(result.Attempts.Count == 0, "A repeated digest requires at least two attempts");
            Require(CryptoExperiments.BirthdayProbability(4, 1) == 0, "Expected probability zero");
        });
        Test("Birthday Paradox: 17 draws from 16 digests guarantee collision", () =>
        {
            var result = CryptoExperiments.Birthday(4, 17, 8);
            Require(result.Attempts.Count == 8 &&
                result.Attempts.All(n => n is >= 2 and <= 17), "Pigeonhole principle violated");
            Require(CryptoExperiments.BirthdayProbability(4, 17) == 1.0, "Expected probability one");
        });
        Test("Birthday probability: two 4-bit draws and monotonicity", () =>
        {
            double p2 = CryptoExperiments.BirthdayProbability(4, 2);
            double p4 = CryptoExperiments.BirthdayProbability(4, 4);
            double p8 = CryptoExperiments.BirthdayProbability(4, 8);
            Require(Math.Abs(p2 - 1.0 / 16.0) < 1e-12 && p2 < p4 && p4 < p8 && p8 < 1.0,
                "Unexpected birthday probability");
        });
        Test("SHA-256 known answer and Hamming distance boundaries", () =>
        {
            Require(CryptoExperiments.Sha256("abc") ==
                "BA7816BF8F01CFEA414140DE5DAE2223B00361A396177A9CB410FF61F20015AD",
                "SHA-256 known-answer mismatch");
            string zeros = new string('0', 64), ones = new string('F', 64);
            Require(CryptoExperiments.HammingDistance(zeros, zeros) == 0, "Identical hash distance");
            Require(CryptoExperiments.HammingDistance(zeros, ones) == 256, "All bits differ");
            Require(CryptoExperiments.HammingDistance("00", "01") == 1, "One-bit difference");
        });
        Test("Digital signature: correct public key accepts, altered message rejects", () =>
        {
            using RSA signer = RSA.Create(2048);
            using RSA verifier = RSA.Create();
            verifier.ImportParameters(signer.ExportParameters(false));
            const string message = "Alice pays Bob 10 coins";
            byte[] signature = CryptoExperiments.Sign(message, signer);
            Require(CryptoExperiments.Verify(message, signature, verifier), "Valid RSA signature rejected");
            Require(!CryptoExperiments.Verify("Alice pays Bob 1000 coins", signature, verifier),
                "Altered transaction must be rejected");
        });
        Test("Find the Impostor: any of four claimed identities can fail authentication", () =>
        {
            RSA[] keys = Enumerable.Range(0, 4).Select(_ => RSA.Create(2048)).ToArray();
            try
            {
                using RSA verifier = RSA.Create();
                string[] names = { "Alice", "Bob", "Charlie", "Mallory" };
                // Try each possible fraudulent slot deterministically.
                for (int impostor = 0; impostor < names.Length; impostor++)
                {
                    int invalid = 0;
                    for (int i = 0; i < names.Length; i++)
                    {
                        string message = $"{names[i]} authorizes payment";
                        int keyIndex = i == impostor ? (i + 1) % names.Length : i;
                        byte[] signature = CryptoExperiments.Sign(message, keys[keyIndex]);
                        verifier.ImportParameters(keys[i].ExportParameters(false));
                        bool valid = CryptoExperiments.Verify(message, signature, verifier);
                        Require(valid == (i != impostor), $"Unexpected result for {names[i]}");
                        if (!valid) invalid++;
                    }
                    Require(invalid == 1, "Exactly one fraudulent signature must be detected");
                }
            }
            finally
            {
                foreach (RSA key in keys) key.Dispose();
            }
        });
        Test("Mining reference: exact minimum budgets for all five targets", () =>
        {
            foreach (var (percentage, minimum) in MiningTargets)
            {
                double target = percentage / 100.0;
                double before = 1.0 - Math.Pow(255.0 / 256.0, minimum - 1);
                double atMinimum = 1.0 - Math.Pow(255.0 / 256.0, minimum);
                Require(before < target && atMinimum >= target && minimum <= 768,
                    $"Wrong reference minimum for {percentage}%");
            }
        });
        Test("Player ranks, new profile, save/reload and duplicate completion", () =>
        {
            string directory = Path.Combine(Path.GetTempPath(), "CryptoWars-profile-" + Guid.NewGuid().ToString("N"));
            try
            {
                string path = Path.Combine(directory, "player.json");
                var profile = PlayerProfile.Load(path);
                Require(profile.Xp == 0 && profile.Completed.Count == 0 && profile.Rank == "Novice",
                    "A new profile must start at zero");
                foreach (var (xp, rank) in new (int, string)[] {
                    (0, "Novice"), (499, "Novice"), (500, "Cryptography Apprentice"),
                    (999, "Cryptography Apprentice"), (1000, "Security Analyst"),
                    (1999, "Security Analyst"), (2000, "Cryptographic Specialist"),
                    (2999, "Cryptographic Specialist"), (3000, "Master Attacker") })
                {
                    profile.Xp = xp;
                    Require(profile.Rank == rank, $"Incorrect rank at {xp} XP");
                }
                Require(profile.Completed.Add(0) && !profile.Completed.Add(0),
                    "A completion should not be stored twice");
                profile.Completed.Add(1);
                profile.Xp = 250;
                profile.Save();
                var saved = PlayerProfile.Load(path);
                Require(saved.Xp == 250 && saved.Completed.SetEquals(new[] { 0, 1 }),
                    "Progress not correctly persisted");
            }
            finally
            {
                if (Directory.Exists(directory)) Directory.Delete(directory, recursive: true);
            }
        });

        // Real console-driven gameplay checks run in a copy of the built app,
        // so the production experiments.csv and player.json are never written.
        Console.WriteLine("\n=== TWO-ROUND FINAL BOSS: INTEGRATION ===");
        Test("Isolated campaign and experiment logger", RunIsolatedCampaignChecks);

        Console.WriteLine("\n=== SINGLE-PLAYER PRACTICE AND RESET ===");

        Test("Baseline blockchain is valid", () =>
        {
            var state = NewState();
            Require(state.Candidate.Count == 5 && Blockchain.Validate(state.Candidate), "Expected genesis plus four valid transactions");
        });
        Test("Unchanged chain does not achieve objective", () =>
        {
            var state = NewState();
            using var guard = Guard(state);
            Require(state.Submit(guard)?.Status == SubmissionStatus.NoTampering, "Unchanged chain must not win");
        });
        Test("Unrehashed tampering fails integrity", () =>
        {
            var state = NewState();
            using var guard = Guard(state);
            Require(state.Tamper(4), "Tamper failed");
            Require(state.Submit(guard)?.Status == SubmissionStatus.BrokenIntegrity, "Expected hash mismatch");
        });
        Test("Rehashing an earlier block breaks next link", () =>
        {
            var state = NewState();
            Require(state.Tamper(1) && state.Rehash(1), "Actions failed");
            Require(!Blockchain.Validate(state.Candidate), "Expected broken previous hash");
        });
        Test("Repaired prefix and suffix can pass hash-only policy", () =>
        {
            var state = NewState();
            using var guard = Guard(state);
            Rebuild(state, 1);
            Require(state.Submit(guard)?.Accepted == true && state.AttackerWon, "Expected acceptance in intentionally hash-only mode");
        });
        Test("RSA guard rejects rebuilt targeted transaction", () =>
        {
            var state = NewState();
            using var guard = Guard(state);
            Require(guard.ActivateSignature(4), "Could not activate guard");
            Rebuild(state, 4);
            Require(Blockchain.Validate(state.Candidate), "Expected internally valid chain");
            Require(state.Submit(guard)?.Status == SubmissionStatus.SignatureRejected, "Expected signature rejection");
            Require(!state.AttackerWon, "Rejected chain cannot win");
        });
        Test("Trusted checkpoint rejects changed prefix", () =>
        {
            var state = new AttackState(BattleRules.For(Difficulty.Hard));
            using var guard = Guard(state);
            Require(guard.CheckpointActive, "Hard mode must start with a checkpoint");
            Rebuild(state, 2);
            Require(state.Submit(guard)?.Status == SubmissionStatus.CheckpointRejected, "Expected checkpoint rejection");
        });
        Test("Checkpoint does not cover later transactions", () =>
        {
            var state = new AttackState(BattleRules.For(Difficulty.Hard));
            using var guard = Guard(state);
            Require(guard.CheckpointActive, "Hard mode must start with a checkpoint");
            Rebuild(state, 4);
            Require(state.Submit(guard)?.Accepted == true, "Expected hash-only acceptance after checkpoint");
        });
        Test("Restore changes no original state and refunds nothing", () =>
        {
            var state = NewState();
            Require(state.Tamper(4) && state.Restore(), "Actions failed");
            Require(state.Candidate.SequenceEqual(state.OriginalCopy()), "Restore failed");
            Require(state.Energy == state.Rules.Energy - 20 && state.Turns == 2, "Resource accounting");
        });
        Test("No-op actions do not consume resources", () =>
        {
            var state = NewState();
            Require(!state.Tamper(0) && !state.Rehash(4) && !state.RepairLink(4) && !state.Restore(), "No-op action accepted");
            Require(state.Energy == state.Rules.Energy && state.Turns == 0, "Resources consumed");
        });
        Test("Defender audit and guard consume points and cannot buy two", () =>
        {
            var state = NewState();
            using var guard = Guard(state);
            Require(state.Tamper(3), "Tampering failed");
            Require(guard.Audit(state.Candidate)?.SequenceEqual(new[] { 3 }) == true, "Audit failed");
            Require(guard.ActivateSignature(3), "Guard purchase failed");
            Require(!guard.ActivateSignature(4), "Second guard unexpectedly allowed");
            Require(guard.Points == state.Rules.DefensePoints - 30, "Points mismatch");
        });
        Test("Three rejected submissions terminate game", () =>
        {
            var state = NewState();
            using var guard = Guard(state);
            for (int i = 0; i < state.Rules.MaxSubmissions; i++)
                Require(state.Submit(guard)?.Accepted == false, "Unexpected acceptance");
            Require(state.Finished && !state.AttackerWon && state.Rejections == 3, "Submission limit failed");
            Require(state.Submit(guard) is null, "Finished game allowed another submission");
        });
        Test("Turn limit ends battle even with energy left", () =>
        {
            var state = NewState();
            for (int i = 0; i < state.Rules.MaxTurns; i++) Require(state.Pass(), "Pass failed");
            Require(state.Finished && !state.Pass(), "Turn limit failed");
        });
        Test("Single-player bot acts on previous audit", () =>
        {
            var rules = BattleRules.For(Difficulty.Hard);
            var state = new AttackState(rules);
            using var guard = Guard(state);
            var ai = new AutomatedDefender();
            Require(guard.CheckpointActive && state.Tamper(4), "Setup failed");
            ai.TakeTurn(state, guard);
            Require(guard.GuardedBlock is null, "Bot purchased before auditing");
            Require(state.Rehash(4), "Hash action failed");
            ai.TakeTurn(state, guard);
            Require(guard.GuardedBlock == 4, "Bot did not react to audit");
            Require(state.Submit(guard)?.Status == SubmissionStatus.SignatureRejected, "Bot guard not enforced");
        });
        Test("Hard mode remains winnable after guard is committed", () =>
        {
            var state = new AttackState(BattleRules.For(Difficulty.Hard));
            using var guard = Guard(state);
            Require(guard.ActivateSignature(4), "Guard activation failed");
            Rebuild(state, 3);
            Require(state.Submit(guard)?.Accepted == true, "Expected unguarded suffix target to remain possible");
        });
        Test("Reset clears and persists XP and completed missions", () =>
        {
            string directory = Path.Combine(Path.GetTempPath(), $"CryptoWars-reset-{Guid.NewGuid():N}");
            try
            {
                string profilePath = Path.Combine(directory, "player.json");
                string experimentPath = Path.Combine(directory, "experiments.csv");
                var profile = PlayerProfile.Load(profilePath);
                profile.Xp = 3250;
                profile.Completed.UnionWith(new[] { 0, 1, 2, 3 });
                profile.Save();
                File.WriteAllText(experimentPath, "test experiment history");

                // Reload first to simulate an existing saved campaign.
                var saved = PlayerProfile.Load(profilePath);
                Require(saved.Xp == 3250 && saved.Completed.Count == 4, "Setup failed");
                saved.Reset();
                Require(saved.Xp == 0 && saved.Completed.Count == 0 && saved.Rank == "Novice",
                    "In-memory progress must be initialized");

                var reset = PlayerProfile.Load(profilePath);
                Require(reset.Xp == 0 && reset.Completed.Count == 0 && reset.Rank == "Novice",
                    "Reset must persist after reload");
                reset.Reset();
                Require(PlayerProfile.Load(profilePath).Xp == 0, "Repeated reset must be safe");
                Require(File.ReadAllText(experimentPath) == "test experiment history",
                    "Experiment history must not be modified");
            }
            finally
            {
                if (Directory.Exists(directory)) Directory.Delete(directory, recursive: true);
            }
        });
        Console.WriteLine($"\n{passed} passed, {failed} failed.");
        return failed == 0 ? 0 : 1;
    }

    private const string IsolationVariable = "CRYPTOWARS_SELF_TEST_ISOLATED_DIRECTORY";
    private const string IsolationMarker = ".cryptowars-self-test";
    // Independently calculated reference values, not a copy of the game formula.
    private static readonly Dictionary<int, int> MiningTargets = new()
    {
        [70] = 308, [80] = 412, [85] = 485, [90] = 589, [95] = 766
    };

    private static bool IsIsolatedChild()
    {
        string? expected = Environment.GetEnvironmentVariable(IsolationVariable);
        if (string.IsNullOrEmpty(expected)) return false;
        if (!string.Equals(Path.GetFullPath(expected).TrimEnd(Path.DirectorySeparatorChar),
                Path.GetFullPath(AppContext.BaseDirectory).TrimEnd(Path.DirectorySeparatorChar),
                OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal))
            throw new InvalidOperationException("Self-test isolation directory mismatch");
        if (!File.Exists(Path.Combine(AppContext.BaseDirectory, IsolationMarker)))
            throw new InvalidOperationException("Self-test directory marker missing");
        return true;
    }

    private static void RunIsolatedCampaignChecks()
    {
        string directory = Path.Combine(Path.GetTempPath(), "CryptoWars-integration-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            // The game uses AppContext.BaseDirectory/Data. Copy only the app's
            // runtime files, NOT the live Data directory. No extra NuGet packages.
            string assembly = typeof(BattleSelfTests).Assembly.Location;
            Require(!string.IsNullOrEmpty(assembly), "Use a normal .NET build, not a single-file publish");
            string source = Path.GetDirectoryName(assembly)!;
            foreach (string path in Directory.EnumerateFiles(source))
            {
                string ext = Path.GetExtension(path);
                if (ext.Equals(".dll", StringComparison.OrdinalIgnoreCase) ||
                    path.EndsWith(".runtimeconfig.json", StringComparison.OrdinalIgnoreCase) ||
                    path.EndsWith(".deps.json", StringComparison.OrdinalIgnoreCase))
                    File.Copy(path, Path.Combine(directory, Path.GetFileName(path)));
            }

            string copiedDll = Path.Combine(directory, Path.GetFileName(assembly));
            Require(File.Exists(copiedDll), "Cannot locate copied game assembly");
            File.WriteAllText(Path.Combine(directory, IsolationMarker), "Temporary integration test directory");

            string? host = Environment.GetEnvironmentVariable("DOTNET_HOST_PATH");
            var start = new ProcessStartInfo
            {
                FileName = string.IsNullOrWhiteSpace(host) ? "dotnet" : host,
                WorkingDirectory = directory,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };
            start.ArgumentList.Add(copiedDll);
            start.ArgumentList.Add("--self-test");
            start.Environment[IsolationVariable] = directory;

            using var process = Process.Start(start) ?? throw new InvalidOperationException("Could not launch isolated test");
            var output = process.StandardOutput.ReadToEndAsync();
            var error = process.StandardError.ReadToEndAsync();
            if (!process.WaitForExit(60000))
            {
                process.Kill(entireProcessTree: true);
                process.WaitForExit();
                throw new InvalidOperationException("Isolated integration tests timed out after 60 seconds");
            }
            string stdout = output.GetAwaiter().GetResult();
            string stderr = error.GetAwaiter().GetResult();
            Console.Write(stdout);
            if (!string.IsNullOrWhiteSpace(stderr)) Console.WriteLine(stderr);
            Require(process.ExitCode == 0, $"Isolated integration checks failed (exit {process.ExitCode})");
            Require(File.Exists(Path.Combine(directory, "Data", "experiments.csv")),
                "Campaign did not create the isolated experiment log");
            Require(!File.Exists(Path.Combine(directory, "Data", "player.json")),
                "The isolated gameplay checks must not save a campaign profile");
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    // Runs only in the child process. The caller still uses Program.Main's existing
    // --self-test switch. Scripted answers are derived from the actual prompts.
    private static int RunCampaignChild()
    {
        int passed = 0, failed = 0;
        void Test(string name, Action check)
        {
            try { check(); Console.WriteLine($"  [PASS] {name}"); passed++; }
            catch (Exception e) { Console.WriteLine($"  [FAIL] {name}: {e.Message}"); failed++; }
        }

        Test("Final boss: correct reconstruction and exact minimum earn 250 XP", () =>
        {
            var result = PlayScriptedCampaign(wrongOrder: false, budgetOffset: 0);
            Require(result.Reward == 250, "Correct two-round campaign must earn 250 XP");
            Require(result.Output.Contains("[ROUND 1 COMPLETE]", StringComparison.Ordinal) &&
                result.Output.Contains("[ROUND 2 COMPLETE]", StringComparison.Ordinal),
                "Both rounds should report success");
        });
        Test("Final boss: wrong block order earns zero and skips mining", () =>
        {
            var result = PlayScriptedCampaign(wrongOrder: true, budgetOffset: 0);
            Require(result.Reward == 0, "Incorrect reconstruction must earn zero XP");
            Require(!result.Output.Contains("Required success probability:", StringComparison.Ordinal),
                "Round 2 should not start after a failed reconstruction");
        });
        Test("Final boss: one attempt below minimum fails", () =>
        {
            var result = PlayScriptedCampaign(wrongOrder: false, budgetOffset: -1);
            Require(result.Reward == 0, "Insufficient budget must fail even if mining finds a hash");
            Require(result.Output.Contains("[FAILED] Your budget is below the minimum.", StringComparison.Ordinal),
                "Wrong feedback for insufficient budget");
        });
        Test("Final boss: one attempt above minimum fails", () =>
        {
            var result = PlayScriptedCampaign(wrongOrder: false, budgetOffset: 1);
            Require(result.Reward == 0, "Non-minimal budget must fail even if mining finds a hash");
            Require(result.Output.Contains("[FAILED] Probability target met, but budget is not minimal.", StringComparison.Ordinal),
                "Wrong feedback for excessive budget");
        });
        Test("Final boss: repeated puzzle option is rejected without consuming a position", () =>
        {
            var result = PlayScriptedCampaign(wrongOrder: false, budgetOffset: 0, repeatOption: true);
            Require(result.Reward == 250 && result.Output.Contains("already been selected", StringComparison.Ordinal),
                "Duplicate option must be rejected, not replace a puzzle position");
        });
        Test("Experiment logger: both new rounds logged and quotes escaped", () =>
        {
            string path = Path.Combine(AppContext.BaseDirectory, "Data", "experiments.csv");
            Require(File.Exists(path), "Missing isolated CSV");
            string text = File.ReadAllText(path);
            Require(text.Contains("blockchain_puzzle", StringComparison.Ordinal) &&
                text.Contains("blockchain_efficient_mining", StringComparison.Ordinal),
                "Both new game rounds must be recorded");
            ExperimentLogger.Write("self_test", 256, 1, 1, 1.0, "quote\"test");
            Require(File.ReadAllText(path).Contains("\"quote\"\"test\"", StringComparison.Ordinal),
                "CSV quotes must be escaped");
        });
        Console.WriteLine($"  Isolated integration: {passed} passed, {failed} failed.");
        return failed == 0 ? 0 : 1;
    }

    private static (int Reward, string Output) PlayScriptedCampaign(
        bool wrongOrder, int budgetOffset, bool repeatOption = false)
    {
        TextReader previousIn = Console.In;
        TextWriter previousOut = Console.Out;
        using var output = new StringWriter(System.Globalization.CultureInfo.InvariantCulture);
        List<int>? ordering = null;
        int answeredPositions = 0;
        bool duplicateSupplied = false, budgetSupplied = false;

        using var input = new ScriptedReader(() =>
        {
            string transcript = output.ToString();
            if (ordering is null)
            {
                // Read the freshly shuffled block hashes, then solve using links.
                ordering = SolvePuzzle(transcript);
                if (wrongOrder) (ordering[0], ordering[1]) = (ordering[1], ordering[0]);
            }
            if (repeatOption && answeredPositions == 1 && !duplicateSupplied)
            {
                duplicateSupplied = true;
                return ordering[0].ToString(System.Globalization.CultureInfo.InvariantCulture);
            }
            if (answeredPositions < ordering.Count)
                return ordering[answeredPositions++].ToString(System.Globalization.CultureInfo.InvariantCulture);
            if (!budgetSupplied)
            {
                var match = Regex.Match(transcript, @"Required success probability:\s*(\d+)%");
                Require(match.Success, "Expected probability target in the mining prompt");
                int target = int.Parse(match.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture);
                Require(MiningTargets.TryGetValue(target, out int minimum), $"Unexpected mining target {target}%");
                budgetSupplied = true;
                return (minimum + budgetOffset).ToString(System.Globalization.CultureInfo.InvariantCulture);
            }
            throw new InvalidOperationException("Game requested unexpected extra input");
        });
        try
        {
            Console.SetIn(input);
            Console.SetOut(output);
            int reward = BlockchainGame.PlayCampaign("SelfTest");
            return (reward, output.ToString());
        }
        finally
        {
            Console.SetOut(previousOut);
            Console.SetIn(previousIn);
        }
    }

    private static List<int> SolvePuzzle(string text)
    {
        var matches = Regex.Matches(text,
            @"Option (\d+):[^\r\n]*\r?\nHash:\s+([0-9A-Fa-f]{64})\r?\nPrevious:\s+(0|[0-9A-Fa-f]{64})(?=\r?\n|$)",
            RegexOptions.CultureInvariant);
        Require(matches.Count == 5, $"Expected five shuffled blocks; found {matches.Count}");
        var blocks = matches.Cast<Match>().Select(m => (
            Option: int.Parse(m.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture),
            Hash: m.Groups[2].Value,
            Previous: m.Groups[3].Value)).ToList();

        string previous = "0";
        List<int> order = new();
        while (blocks.Count > 0)
        {
            int next = blocks.FindIndex(b => b.Previous == previous);
            Require(next >= 0, "Displayed blocks cannot be reconstructed by their hash links");
            var block = blocks[next];
            order.Add(block.Option);
            previous = block.Hash;
            blocks.RemoveAt(next);
        }
        return order;
    }

    private sealed class ScriptedReader(Func<string> next) : TextReader
    {
        public override string ReadLine() => next();
    }

    private static AttackState NewState() => new(BattleRules.For(Difficulty.Medium));
    private static SecurityDefense Guard(AttackState state) => new(state.OriginalCopy(), state.Rules);

    private static void Rebuild(AttackState state, int target)
    {
        Require(state.Tamper(target) && state.Rehash(target), "Target modification failed");
        for (int i = target + 1; i < state.Candidate.Count; i++)
            Require(state.RepairLink(i) && state.Rehash(i), "Suffix reconstruction failed");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}

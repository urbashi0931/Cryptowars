using System.Globalization;
using System.Security.Cryptography;

namespace CryptoWars;

internal static class Program
{
    private static readonly string DataDir = Path.Combine(AppContext.BaseDirectory, "Data");
    private static readonly PlayerProfile Player = PlayerProfile.Load(Path.Combine(DataDir, "player.json"));

    private static void Main(string[] args)
    {
        if (args.Contains("--self-test"))
        {
            Environment.ExitCode = BattleSelfTests.Run();
            return;
        }
        Directory.CreateDirectory(DataDir);
        Console.Title = "CRYPTO WARS - Cryptographic Attack Simulator";
        while (true)
        {
            Console.Clear();
            Banner();
            Console.WriteLine($"PLAYER: MALLORY   RANK: {Player.Rank}   XP: {Player.Xp}");
            Console.WriteLine("\n[1] Single-player campaign\n[2] Experiment lab\n[3] Player statistics" +
                "\n[4] Cryptography field notes\n[5] Single-player battle practice\n[6] New Game - Reset Progress\n[0] Exit");
            switch (ReadInt("\nSelect: ", 0, 6))
            {
                case 1: Campaign(); break;
                case 2: ExperimentLab(); break;
                case 3: Statistics(); break;
                case 4: Notes(); break;
                case 5: SinglePlayerPractice(); break;
                case 6: NewGame(); break;
                case 0: Player.Save(); return;
            }
        }
    }

    private static void NewGame()
    {
        Header("START A NEW GAME");
        Console.WriteLine("WARNING: This will permanently reset your campaign XP and completed missions.");
        Console.WriteLine("Your experiment history will be preserved.");

        if (AskYesNo("Reset your campaign progress? (y/n): ") != "y")
        {
            Console.WriteLine("New game cancelled. Your progress is unchanged.");
            Pause();
            return;
        }

        try
        {
            Player.Reset();
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine("\n[NEW GAME INITIALIZED]");
            Console.ResetColor();
            Console.WriteLine($"XP: {Player.Xp} | Rank: {Player.Rank}");
            Console.WriteLine("Mission 1 is unlocked. Begin from the single-player campaign.");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Console.WriteLine("\n[RESET FAILED] Could not save your reset. Your current progress has not been cleared.");
            Console.WriteLine(ex.Message);
        }

        Pause();
    }

    private static void Banner()
    {
        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine("""
         ______ _____  __   __ _____ _____   _____ _____
        |  ____|  __ \ \ \ / /|_   _|  __ \ / ____/ ____|
        | |__  | |__) | \ V /   | | | |__) | (___| (___
        |  __| |  _  /   > <    | | |  _  / \___ \\___ \
        | |____| | \ \  / . \  _| |_| | \ \ ____) |___) |
        |______|_|  \_\/_/ \_\|_____|_|  \_\_____/_____/
        """);
        Console.ResetColor();
        Console.WriteLine("       THE CRYPTOGRAPHIC ATTACK SIMULATION GAME");
    }

    private static readonly string[] MissionNames =
    [
        "Hash Collision Hunter", "Birthday Paradox",
        "Find the Impostor (Digital Signature)", "Final Boss: Blockchain Heist"
    ];

    private static void Campaign()
    {
        while (true)
        {
            Console.Clear();
            Console.WriteLine("=============== CAMPAIGN ===============");
            for (int i = 0; i < MissionNames.Length; i++)
            {
                bool unlocked = i == 0 || Player.Completed.Contains(i - 1);
                string status = Player.Completed.Contains(i) ? "COMPLETED" : unlocked ? "UNLOCKED" : "LOCKED";
                Console.WriteLine($"{i + 1}. {MissionNames[i],-38} [{status}]");
            }
            int choice = ReadInt("\nMission number (0 to return): ", 0, MissionNames.Length);
            if (choice == 0) return;
            int mission = choice - 1;
            if (mission > 0 && !Player.Completed.Contains(mission - 1))
            {
                Say("Complete the previous mission first.");
                continue;
            }

            int xp = mission switch
            {
                0 => CollisionMission(),
                1 => BirthdayMission(),
                2 => SignatureMission(),
                3 => FinalBoss(),
                _ => 0
            };

            if (xp > 0)
            {
                Player.Completed.Add(mission);
                Player.Xp += xp;
                Player.Save();
                Console.ForegroundColor = ConsoleColor.Green;
                Console.WriteLine($"\nMISSION COMPLETE: +{xp} XP");
                Console.ResetColor();
            }
            else Console.WriteLine("\nMission not completed. You may retry.");
            Pause();
        }
    }

    private static int CollisionMission()
    {
        Header("MISSION 1 - HASH COLLISION HUNTER");
        Console.Write("Enter legitimate message: ");
        string legitimate = Console.ReadLine() ?? "";
        Console.Write("Enter a different candidate: ");
        string candidate = Console.ReadLine() ?? "";
        byte a = CryptoExperiments.ToyHash(legitimate), b = CryptoExperiments.ToyHash(candidate);
        Console.WriteLine($"\nLegitimate hash: {a:X2}\nCandidate hash : {b:X2}");
        if (a == b && legitimate != candidate)
        {
            Console.WriteLine("[COLLISION FOUND] Different inputs share an 8-bit digest.");
            return 100;
        }
        Console.WriteLine("No collision. Try again. There are only 256 possible outputs.");
        return 0;
    }

    // Retains the repeated birthday-experiment idea; hash width is configurable.
    private static int BirthdayMission()
    {
        Header("MISSION 2 - BIRTHDAY PARADOX");
        int bits = ReadInt("Toy hash width (4-16 bits): ", 4, 16);
        int maxAttempts = ReadInt("Maximum attempts per experiment (1-100000): ", 1, 100000);
        int trials = ReadInt("Number of experiments (1-5000): ", 1, 5000);
        var result = CryptoExperiments.Birthday(bits, maxAttempts, trials);
        double theoretical = CryptoExperiments.BirthdayProbability(bits, maxAttempts);
        Console.WriteLine("\n========== RESULTS ==========");
        Console.WriteLine($"Successful experiments: {result.Attempts.Count}/{trials}");
        Console.WriteLine($"Empirical probability : {result.Attempts.Count / (double)trials:P2}");
        Console.WriteLine($"Theoretical probability: {theoretical:P2}");
        if (result.Attempts.Count > 0)
        {
            int[] values = result.Attempts.Order().ToArray();
            Console.WriteLine($"Average attempts       : {values.Average():F2}");
            Console.WriteLine($"Median attempts         : {Median(values):F2}");
            Console.WriteLine($"Minimum / maximum      : {values.First()} / {values.Last()}");
            Console.WriteLine($"Sample standard dev.   : {SampleStdDev(values):F2}");
        }
        ExperimentLogger.Write("birthday", bits, maxAttempts, trials,
            result.Attempts.Count / (double)trials,
            result.Attempts.Count == 0 ? "" : result.Attempts.Average().ToString("F2", CultureInfo.InvariantCulture));
        Console.WriteLine("\nSaved to Data/experiments.csv");
        if (result.Attempts.Count > 0)
        {
            Console.WriteLine("[MISSION SUCCESS] Collision discovered! You earned 150 XP.");
            return 150;
        }
        Console.WriteLine("[MISSION FAILED] No collision discovered.");
        return 0;
    }

    private static int SignatureMission()
    {
        int bestXP = 0;
        const int maxVerifications = 2;
        int previousImpostor = -1;

        while (true)
        {
            Header("MISSION 3 - FIND THE IMPOSTOR");

            Console.WriteLine("ROLE: CRYPTOGRAPHIC INVESTIGATOR");

            Console.WriteLine(
                "OBJECTIVE: Identify the fraudulent signed transaction."
            );

            Console.WriteLine(
                "Four participants have submitted signed transactions."
            );

            Console.WriteLine(
                "Exactly one transaction was signed with an unauthorized key."
            );

            Console.WriteLine(
                $"You have a maximum of {maxVerifications} signature verification attempts."
            );

            // ==========================================
            // CREATE DIGITAL IDENTITIES
            // ==========================================

            string[] participants =
            {
            "Alice",
            "Bob",
            "Charlie",
            "Mallory"
        };

            using RSA alice = RSA.Create(2048);
            using RSA bob = RSA.Create(2048);
            using RSA charlie = RSA.Create(2048);
            using RSA mallory = RSA.Create(2048);

            RSA[] signingKeys =
            {
            alice,
            bob,
            charlie,
            mallory
        };

            // Store the trusted public keys of each participant.

            RSAParameters[] trustedPublicKeys = signingKeys
                .Select(key => key.ExportParameters(false))
                .ToArray();

            using RSA verifier = RSA.Create();

            // ==========================================
            // GENERATE TRANSACTIONS
            // ==========================================

            string[] messages =
            {
            "Alice authorizes payment of 100 coins",
            "Bob authorizes payment of 200 coins",
            "Charlie authorizes payment of 300 coins",
            "Mallory authorizes payment of 400 coins"
        };

            byte[][] signatures = new byte[participants.Length][];

            // Select the fraudulent transaction randomly.

            int impostorIndex;

            do
            {
                impostorIndex = Random.Shared.Next(
                    participants.Length
                );

            } while (impostorIndex == previousImpostor);

            // Remember the current impostor for the next game.

            previousImpostor = impostorIndex;

            // Select an unauthorized signing key.

            int unauthorizedSigner;

            do
            {
                unauthorizedSigner = Random.Shared.Next(
                    participants.Length
                );

            } while (unauthorizedSigner == impostorIndex);

            // ==========================================
            // GENERATE REAL RSA DIGITAL SIGNATURES
            // ==========================================

            for (int i = 0; i < participants.Length; i++)
            {
                RSA selectedKey =
                    i == impostorIndex
                        ? signingKeys[unauthorizedSigner]
                        : signingKeys[i];

                signatures[i] = CryptoExperiments.Sign(
                    messages[i],
                    selectedKey
                );
            }

            // ==========================================
            // INVESTIGATION PHASE
            // ==========================================

            int verificationsUsed = 0;

            // null means not yet verified.
            bool?[] verificationResults =
                new bool?[participants.Length];

            while (verificationsUsed < maxVerifications)
            {
                Console.WriteLine(
                    "\n========== SUSPECT TRANSACTIONS =========="
                );

                Console.WriteLine(
                    $"Verification attempts remaining: " +
                    $"{maxVerifications - verificationsUsed}"
                );

                for (int i = 0; i < participants.Length; i++)
                {
                    string status = verificationResults[i] switch
                    {
                        true => "VALID",
                        false => "INVALID",
                        null => "UNKNOWN"
                    };

                    Console.WriteLine(
                        $"{i + 1}. {participants[i]} [{status}]"
                    );

                    Console.WriteLine($"   {messages[i]}");
                }

                Console.WriteLine(
                    "\nSelect a participant to verify their signature."
                );

                Console.WriteLine(
                    "Enter 0 to make your final accusation."
                );

                int choice = ReadInt(
                    "\nYour action: ", 0, participants.Length
                );

                if (choice == 0)
                {
                    break;
                }

                int selectedIndex = choice - 1;

                if (verificationResults[selectedIndex].HasValue)
                {
                    Console.WriteLine(
                        "This signature has already been verified."
                    );

                    continue;
                }

                // Load only the selected participant's trusted public key.

                verifier.ImportParameters(
                    trustedPublicKeys[selectedIndex]
                );

                bool isValid = CryptoExperiments.Verify(
                    messages[selectedIndex],
                    signatures[selectedIndex],
                    verifier
                );

                verificationResults[selectedIndex] = isValid;

                verificationsUsed++;

                Console.WriteLine("\n========== SCAN RESULT ==========");

                Console.WriteLine(
                    $"Claimed identity: {participants[selectedIndex]}"
                );

                if (isValid)
                {
                    Console.ForegroundColor = ConsoleColor.Green;

                    Console.WriteLine(
                        "[VALID] Signature matches the trusted public key."
                    );
                }
                else
                {
                    Console.ForegroundColor = ConsoleColor.Red;

                    Console.WriteLine(
                        "[INVALID] Signature does not match the trusted public key."
                    );
                }

                Console.ResetColor();
            }

            // ==========================================
            // FINAL ACCUSATION
            // ==========================================

            Console.WriteLine("\n========== FINAL ACCUSATION ==========");

            Console.WriteLine(
                "Which participant submitted the fraudulent transaction?"
            );

            for (int i = 0; i < participants.Length; i++)
            {
                Console.WriteLine(
                    $"{i + 1}. {participants[i]}"
                );
            }

            int accusation = ReadInt(
                "Enter your final accusation: ",
                1,
                participants.Length
            ) - 1;

            bool missionWon = accusation == impostorIndex;

            int totalXP = 0;

            if (missionWon)
            {
                // Reward efficient investigation.

                totalXP = verificationsUsed switch
                {
                    0 => 250,
                    1 => 250,
                    2 => 200,
                    _ => 150
                };

                Console.ForegroundColor = ConsoleColor.Green;

                Console.WriteLine("\n[MISSION SUCCESS]");
                Console.WriteLine("You identified the fraudulent transaction!");

                Console.ResetColor();

                bestXP = Math.Max(bestXP, totalXP);
            }
            else
            {
                Console.ForegroundColor = ConsoleColor.Red;

                Console.WriteLine("\n[MISSION FAILED]");
                Console.WriteLine("You accused the wrong participant.");
                Console.WriteLine("+0 XP");

                Console.ResetColor();
            }

            // ==========================================
            // REVEAL THE IMPOSTOR
            // ==========================================

            Console.WriteLine("\n========== INVESTIGATION RESULTS ==========");

            Console.WriteLine(
                $"Your accusation: {participants[accusation]}"
            );

            Console.WriteLine(
                $"Fraudulent claimed identity: {participants[impostorIndex]}"
            );

            Console.WriteLine(
                $"Actual signing key owner: {participants[unauthorizedSigner]}"
            );

            Console.WriteLine(
                $"Verification attempts used: {verificationsUsed}/{maxVerifications}"
            );

            Console.WriteLine(
                $"XP earned: {totalXP}/250"
            );

            // Explain the security mechanism.

            Console.WriteLine(
                "\nA digital signature must verify using the trusted " +
                "public key corresponding to the claimed signer."
            );

            // ==========================================
            // SAVE EXPERIMENT
            // ==========================================

            ExperimentLogger.Write(
                "signature_impostor",
                2048,
                verificationsUsed,
                1,
                missionWon ? 1.0 : 0.0,
                $"accused={participants[accusation]};" +
                $"fraudulent_claim={participants[impostorIndex]};" +
                $"actual_signer={participants[unauthorizedSigner]};" +
                $"xp={totalXP}"
            );

            // ==========================================
            // GAME MENU
            // ==========================================

            Console.WriteLine("\n1. START A NEW GAME");
            Console.WriteLine("2. RETURN TO CAMPAIGN");

            int option = ReadInt(
                "Select option: ", 1, 2
            );

            if (option == 2)
            {
                return bestXP;
            }
        }
    }

    private static int FinalBoss()
    {
        Header("MISSION 4 - BLOCKCHAIN HEIST");
        return BlockchainGame.PlayCampaign("Mallory");
    }

    private static void SinglePlayerPractice()
    {
        Header("SINGLE-PLAYER BATTLE PRACTICE");
        Console.WriteLine("Practice does not change your campaign XP.");
        BlockchainGame.PlaySinglePlayer("Mallory");
        Pause();
    }

    private static void ExperimentLab()
    {
        Header("EXPERIMENT LAB");
        int bits = ReadInt("Toy hash width (4-16): ", 4, 16);
        int attempts = ReadInt("Attempts per trial (1-100000): ", 1, 100000);
        int trials = ReadInt("Trials (1-5000): ", 1, 5000);
        var result = CryptoExperiments.Birthday(bits, attempts, trials);
        Console.WriteLine($"Empirical: {result.Attempts.Count / (double)trials:P3}");
        Console.WriteLine($"Theory:    {CryptoExperiments.BirthdayProbability(bits, attempts):P3}");
        ExperimentLogger.Write("lab_birthday", bits, attempts, trials,
            result.Attempts.Count / (double)trials, result.Attempts.Count == 0 ? "" : result.Attempts.Average().ToString("F2", CultureInfo.InvariantCulture));
        Console.WriteLine("Experiment saved to Data/experiments.csv");
        Pause();
    }

    private static void Statistics()
    {
        Header("PLAYER STATISTICS");
        Console.WriteLine($"Player: Mallory\nXP: {Player.Xp}\nRank: {Player.Rank}");
        var completed = Player.Completed.Where(i => i >= 0 && i < MissionNames.Length)
            .Order().Select(i => i + 1).ToArray();
        Console.WriteLine($"Missions completed: {completed.Length}/{MissionNames.Length}");
        Console.WriteLine("Completed mission numbers: " + (completed.Length == 0 ? "None" : string.Join(", ", completed)));
        Console.WriteLine($"Experiment log: {Path.Combine(DataDir, "experiments.csv")}");
        Pause();
    }

    private static void Notes()
    {
        Header("CRYPTOGRAPHY FIELD NOTES");
        Console.WriteLine("""
        COLLISION RESISTANCE: difficult to find any two distinct inputs with the same digest.
        PREIMAGE RESISTANCE: difficult to find an input matching a specified digest.
        SECOND-PREIMAGE RESISTANCE: given one input, difficult to find a different input with its digest.
        BIRTHDAY BOUND: ideal n-bit hash collision work is approximately 2^(n/2).
        HASH CHAIN: links blocks, but does not by itself provide consensus or identity.
        DIGITAL SIGNATURE: authenticates a message under a public-key verification scheme.

        TRUSTED CHECKPOINT: an independently trusted commitment to a particular block hash.
        BATTLE RULES: hash consistency is checked on every submitted chain; signatures and checkpoints
        are selectively enabled to model a deliberately incomplete simulated security policy.
        These mechanics are not consensus, a real payment network, or a way to break SHA-256 or RSA.

        All reduced-size hashes in this game are educational toys.
        Never use the toy hash for real security.
        """);
        Pause();
    }

    private static void Header(string title)
    {
        Console.Clear();
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine("============================================================");
        Console.WriteLine(" " + title);
        Console.WriteLine("============================================================");
        Console.ResetColor();
        Console.WriteLine($"Mallory | XP: {Player.Xp} | Rank: {Player.Rank}\n");
    }

    private static int ReadInt(string prompt, int min, int max)
    {
        while (true)
        {
            Console.Write(prompt);
            if (int.TryParse(Console.ReadLine(), out int value) && value >= min && value <= max) return value;
            Console.WriteLine($"Enter a whole number from {min} to {max}.");
        }
    }

    private static string AskYesNo(string prompt)
    {
        while (true)
        {
            Console.Write(prompt);
            string answer = (Console.ReadLine() ?? "").Trim().ToLowerInvariant();
            if (answer is "y" or "n") return answer;
            Console.WriteLine("Enter y or n.");
        }
    }

    private static double Median(int[] sorted) => sorted.Length % 2 == 1
        ? sorted[sorted.Length / 2]
        : (sorted[sorted.Length / 2 - 1] + sorted[sorted.Length / 2]) / 2.0;

    private static double SampleStdDev(int[] values)
    {
        if (values.Length < 2) return 0;
        double mean = values.Average();
        return Math.Sqrt(values.Sum(v => Math.Pow(v - mean, 2)) / (values.Length - 1));
    }

    private static void Say(string message) { Console.WriteLine(message); Pause(); }
    private static void Pause() { Console.WriteLine("\nPress Enter to continue..."); Console.ReadLine(); }
}

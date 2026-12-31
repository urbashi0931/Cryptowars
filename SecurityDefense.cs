using System.Security.Cryptography;

namespace CryptoWars;

internal enum SubmissionStatus
{
    Accepted, NoTampering, BrokenIntegrity, SignatureRejected, CheckpointRejected
}

internal sealed record SubmissionResult(SubmissionStatus Status, string Message)
{
    public bool Accepted => Status == SubmissionStatus.Accepted;
}
internal sealed class SecurityDefense : IDisposable
{
    private readonly RSA publicKey;
    private readonly byte[][] signatures;
    private readonly IReadOnlyList<Block> trustedBlocks;

    public const int CheckpointIndex = 2;
    public const int GuardCost = 25;
    public const int AuditCost = 5;
    public int Points { get; private set; }
    public bool CheckpointActive { get; }
    public int? GuardedBlock { get; private set; }
    public bool SignaturesAllowed { get; }
    public bool HasPurchasedGuard { get; private set; }

    public SecurityDefense(IReadOnlyList<Block> original, BattleRules rules)
    {
        trustedBlocks = original.ToArray();
        Points = rules.DefensePoints;
        CheckpointActive = rules.StartsWithCheckpoint;
        SignaturesAllowed = rules.SignaturesAllowed;

        // The trusted demo signer signs the original block payloads once.
        // Only the public key is retained for verification during play.
        using RSA signer = RSA.Create(2048);
        signatures = original.Select((b, i) =>
            CryptoExperiments.Sign(SignedPayload(i, b), signer)).ToArray();
        publicKey = RSA.Create();
        publicKey.ImportParameters(signer.ExportParameters(false));
    }

    private static string SignedPayload(int index, Block block) =>
        $"CryptoWars demo transaction #{index}: {block.Data}";

    public bool ActivateSignature(int blockIndex)
    {
        if (!SignaturesAllowed || HasPurchasedGuard || Points < GuardCost ||
            blockIndex <= 0 || blockIndex >= trustedBlocks.Count)
            return false;
        Points -= GuardCost;
        HasPurchasedGuard = true;
        GuardedBlock = blockIndex;
        return true;
    }

    public int[]? Audit(IReadOnlyList<Block> candidate)
    {
        if (Points < AuditCost) return null;
        Points -= AuditCost;
        return AlteredIndices(candidate);
    }

    public int[] AlteredIndices(IReadOnlyList<Block> candidate) =>
        Enumerable.Range(1, trustedBlocks.Count - 1)
            .Where(i => candidate[i].Data != trustedBlocks[i].Data)
            .ToArray();

    public SubmissionResult Evaluate(List<Block> candidate)
    {
        if (candidate.Count != trustedBlocks.Count || !Blockchain.Validate(candidate))
            return new(SubmissionStatus.BrokenIntegrity, "Hash integrity or previous-hash linkage failed.");

        if (GuardedBlock is int index &&
            !CryptoExperiments.Verify(SignedPayload(index, candidate[index]), signatures[index], publicKey))
            return new(SubmissionStatus.SignatureRejected, $"The original RSA signature does not authenticate block {index}.");

        if (CheckpointActive && candidate[CheckpointIndex].Hash != trustedBlocks[CheckpointIndex].Hash)
            return new(SubmissionStatus.CheckpointRejected, $"Block {CheckpointIndex} conflicts with its trusted original hash.");

        if (AlteredIndices(candidate).Length == 0)
            return new(SubmissionStatus.NoTampering, "No transaction was altered; this does not meet the attack objective.");

        return new(SubmissionStatus.Accepted, "The altered chain passed this deliberately incomplete demo policy.");
    }

    public string Describe() =>
        $"Signature guard: {(GuardedBlock is int i ? $"block {i}" : "none")} | " +
        $"Trusted checkpoint: {(CheckpointActive ? $"block {CheckpointIndex}" : "none")}";

    public void Dispose() => publicKey.Dispose();
}

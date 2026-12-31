namespace CryptoWars;

internal enum Difficulty { Easy = 1, Medium = 2, Hard = 3 }

internal sealed record BattleRules(
    Difficulty Difficulty, int Energy, int DefensePoints, int MaxTurns,
    int MaxSubmissions, bool SignaturesAllowed,
    bool StartsWithCheckpoint)
{
    public static BattleRules For(Difficulty difficulty) => difficulty switch
    {
        Difficulty.Easy => new(difficulty, 125, 10, 15, 3, false, false),
        Difficulty.Medium => new(difficulty, 115, 40, 15, 3, true, false),
        Difficulty.Hard => new(difficulty, 105, 40, 15, 3, true, true),
        _ => throw new ArgumentOutOfRangeException(nameof(difficulty))
    };
}

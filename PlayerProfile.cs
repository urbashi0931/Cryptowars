using System.Text.Json;

namespace CryptoWars;

internal sealed class PlayerProfile
{
    public int Xp { get; set; }
    public HashSet<int> Completed { get; set; } = [];
    private string FilePath { get; }

    public string Rank => Xp switch
    {
        < 500 => "Novice",
        < 1000 => "Cryptography Apprentice",
        < 2000 => "Security Analyst",
        < 3000 => "Cryptographic Specialist",
        _ => "Master Attacker"
    };

    private PlayerProfile(string filePath) => FilePath = filePath;

    public static PlayerProfile Load(string path)
    {
        var profile = new PlayerProfile(path);
        if (!File.Exists(path)) return profile;
        try
        {
            var saved = JsonSerializer.Deserialize<SavedProfile>(File.ReadAllText(path));
            if (saved is not null)
            {
                profile.Xp = Math.Max(0, saved.Xp);
                profile.Completed = saved.Completed?.Where(x => x is >= 0 and <= 7).ToHashSet() ?? [];
            }
        }
        catch
        {
            Console.WriteLine("Could not read saved profile; starting a new profile.");
        }
        return profile;
    }

    public void Save() => WriteProfile(new SavedProfile(Xp, Completed.Order().ToList()));

    public void Reset()
    {
        // Persist the reset before changing the in-memory profile.
        // If saving fails, the current XP and completed missions remain intact.
        WriteProfile(new SavedProfile(0, []));
        Xp = 0;
        Completed.Clear();
    }

    private void WriteProfile(SavedProfile data)
    {
        string directory = Path.GetDirectoryName(Path.GetFullPath(FilePath))!;
        Directory.CreateDirectory(directory);

        // Write the new JSON beside the profile, then replace the saved file.
        string temporaryPath = Path.Combine(directory, $".player-{Guid.NewGuid():N}.tmp");
        try
        {
            File.WriteAllText(temporaryPath, JsonSerializer.Serialize(
                data, new JsonSerializerOptions { WriteIndented = true }));
            File.Move(temporaryPath, FilePath, overwrite: true);
        }
        finally
        {
            if (File.Exists(temporaryPath))
                File.Delete(temporaryPath);
        }
    }

    private sealed record SavedProfile(int Xp, List<int>? Completed);
}

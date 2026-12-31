using System.Globalization;
using System.Text;

namespace CryptoWars;

internal static class ExperimentLogger
{
    private static readonly string PathName = Path.Combine(AppContext.BaseDirectory, "Data", "experiments.csv");

    public static void Write(string experiment, int bits, int attempts, int trials, double successRate, string extra)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(PathName)!);
        bool writeHeader = !File.Exists(PathName);
        using var writer = new StreamWriter(PathName, append: true, Encoding.UTF8);
        if (writeHeader) writer.WriteLine("timestamp,experiment,hash_bits,max_attempts,trials,success_rate,extra");
        string safe = experiment.Replace("\"", "\"\"");
        string safeExtra = extra.Replace("\"", "\"\"");
        writer.WriteLine($"{DateTimeOffset.UtcNow:O},\"{safe}\",{bits},{attempts},{trials},{successRate.ToString(CultureInfo.InvariantCulture)},\"{safeExtra}\"");
    }
}

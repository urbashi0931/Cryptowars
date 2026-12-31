using System.Numerics;
using System.Security.Cryptography;
using System.Text;

namespace CryptoWars;

internal static class CryptoExperiments
{
    // Original educational 8-bit hash function, retained from the submitted code.
    public static byte ToyHash(string input)
    {
        uint hash = 5381;
        foreach (char c in input)
            hash = unchecked(((hash << 5) + hash) + (byte)c);
        return (byte)(hash & 0xFF);
    }

    // Configurable truncation of the same simple hash family for controlled experiments.
    public static uint ToyHashBits(string input, int bits)
    {
        if (bits is < 1 or > 32) throw new ArgumentOutOfRangeException(nameof(bits));
        uint hash = 5381;
        foreach (byte b in Encoding.UTF8.GetBytes(input))
            hash = unchecked(((hash << 5) + hash) + b);
        uint mask = bits == 32 ? uint.MaxValue : (1u << bits) - 1;
        return hash & mask;
    }

    public static string Sha256(string input) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(input)));

    public static int HammingDistance(string hexA, string hexB)
    {
        byte[] a = Convert.FromHexString(hexA);
        byte[] b = Convert.FromHexString(hexB);
        if (a.Length != b.Length) throw new ArgumentException("Hash lengths differ.");
        int count = 0;
        for (int i = 0; i < a.Length; i++)
            count += BitOperations.PopCount((uint)(a[i] ^ b[i]));
        return count;
    }

    public static BirthdayResult Birthday(int bits, int maxAttempts, int experiments)
    {
        var collisions = new List<int>();
        for (int trial = 0; trial < experiments; trial++)
        {
            var seen = new HashSet<uint>();
            for (int attempt = 1; attempt <= maxAttempts; attempt++)
            {
                string candidate = Convert.ToHexString(RandomNumberGenerator.GetBytes(16));
                uint digest = ToyHashBits(candidate, bits);
                if (!seen.Add(digest))
                {
                    collisions.Add(attempt);
                    break;
                }
            }
        }
        return new BirthdayResult(collisions);
    }

    public static double BirthdayProbability(int bits, int attempts)
    {
        if (bits is < 1 or > 32) throw new ArgumentOutOfRangeException(nameof(bits));
        double space = Math.Pow(2, bits);
        if (attempts > space) return 1.0;
        double logNoCollision = 0;
        for (int i = 0; i < attempts; i++)
            logNoCollision += Math.Log(1.0 - i / space);
        return 1.0 - Math.Exp(logNoCollision);
    }

    public static byte[] Sign(string message, RSA rsa) =>
        rsa.SignData(Encoding.UTF8.GetBytes(message), HashAlgorithmName.SHA256, RSASignaturePadding.Pss);

    public static bool Verify(string message, byte[] signature, RSA rsa) =>
        rsa.VerifyData(Encoding.UTF8.GetBytes(message), signature, HashAlgorithmName.SHA256, RSASignaturePadding.Pss);
}

internal sealed record BirthdayResult(List<int> Attempts);

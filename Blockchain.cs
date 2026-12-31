using System.Security.Cryptography;
using System.Text;

namespace CryptoWars;

internal sealed record Block(string Data, string PreviousHash, string Hash);

internal static class Blockchain
{
    public static List<Block> CreateDemo()
    {
        var blocks = new List<Block>();
        var genesis = Rehash(new Block("Genesis Block", "0", ""));
        blocks.Add(genesis);
        var block1 = Rehash(new Block("Alice pays Bob 10 coins", genesis.Hash, ""));
        blocks.Add(block1);
        var block2 = Rehash(new Block("Bob pays Charlie 5 coins", block1.Hash, ""));
        blocks.Add(block2);
        return blocks;
    }

    // Length-prefixed binary serialization avoids ambiguous string concatenation.
    public static Block Rehash(Block block)
    {
        using var stream = new MemoryStream();
        using (var writer = new BinaryWriter(stream, Encoding.UTF8, leaveOpen: true))
        {
            writer.Write(block.Data);
            writer.Write(block.PreviousHash);
        }
        string hash = Convert.ToHexString(SHA256.HashData(stream.ToArray()));
        return block with { Hash = hash };
    }

    public static bool Validate(List<Block> blocks)
    {
        if (blocks.Count == 0) return false;
        for (int i = 0; i < blocks.Count; i++)
        {
            string expectedPrevious = i == 0 ? "0" : blocks[i - 1].Hash;
            if (blocks[i].PreviousHash != expectedPrevious)
            {
                Console.WriteLine($"[ALERT] Block {i}: broken previous-hash link.");
                return false;
            }
            string recalculated = Rehash(blocks[i]).Hash;
            if (!CryptographicOperations.FixedTimeEquals(
                Convert.FromHexString(blocks[i].Hash), Convert.FromHexString(recalculated)))
            {
                Console.WriteLine($"[ALERT] Block {i}: data/hash mismatch.");
                return false;
            }
            Console.WriteLine($"[VALID] Block {i}: hash and link verified.");
        }
        return true;
    }
}

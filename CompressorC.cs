using MemoryPack;

namespace Compression;

public partial class CompressorC : HuffmanCompressor
{
    [MemoryPackable]
    private partial record Data(Bitlist tree, Bitlist payload, int uncompressedSize);

    private Node[] UnpackTree(Bitlist treePacked)
    {
        List<Node> tree = new();
        tree.Clear();

        int level = 0;
        int index = 0;

        BitlistIter iter = treePacked.GetIterator();
        while (!iter.IsFinished())
        {
            int leavesCount = iter.PopBits(level + 1);
            int branchesCount = iter.PopBits(level + 1);

            tree.EnsureCapacity(tree.Count + leavesCount + branchesCount);

            for (int i = 0; i < leavesCount; i++)
            {
                tree.Add(Node.Leaf((byte)iter.PopBits(8)));
            }

            for (int i = 0; i < branchesCount; i++)
            {
                tree.Add(Node.Branch(index + 1));
                index += 2;
            }

            level++;
        }

        return tree.ToArray();
    }

    private (Bitlist tree, EntryReduced[] table) PackTree(Entry[] tree)
    {
        EntryReduced[] table = new EntryReduced[256];
        Bitlist treePacked = new();

        IComparer<Entry> comp = Comparer<Entry>.Create(
            (a, b) =>
                (a.node.isLeaf ? 0 : a.node.childIndex) - (b.node.isLeaf ? 0 : b.node.childIndex)
        );

        int levelStart = 0;

        const int MAX_LEVELS = 16;
        for (int level = 0; level < MAX_LEVELS; level++)
        {
            // break if there is no more levels
            if (levelStart >= tree.Length)
                break;

            int levelEnd = levelStart + 1;
            while (levelEnd < tree.Length && tree[levelEnd].length == level)
                levelEnd++;

            Array.Sort(tree, levelStart, levelEnd - levelStart, comp);

            int leavesCount = 0;
            for (int i = levelStart; i < levelEnd; i++)
            {
                if (tree[i].node.isLeaf)
                    leavesCount++;
                else
                    break;
            }

            int branchesCount = levelEnd - levelStart - leavesCount;

            // update tree codes
            // traverse previous level
            for (int i = levelStart - 1; i >= 0; i--)
            {
                // if met leaf, there is no need to continue, because all next elements from right to left are leaves
                // if not on previous level break
                Entry entry = tree[i];
                if (entry.node.isLeaf || entry.length != level - 1)
                    break;

                int childIndex = entry.node.childIndex;
                tree[childIndex] = tree[childIndex] with { code = entry.code << 1 }; // update left code
                tree[childIndex + 1] = tree[childIndex + 1] with { code = (entry.code << 1) | 1 }; // update right code
            }

            // level N cotains at max 2^N elements
            // for encoding number to 2^N inclusive, we need N + 1 bits
            treePacked.Push(leavesCount, level + 1);
            treePacked.Push(branchesCount, level + 1);

            // Push leaves to bitlist
            for (int i = 0; i < leavesCount; i++)
            {
                Entry entry = tree[levelStart + i];
                treePacked.Push(entry.node.byteValue, 8);
            }

            // Push leaves to table
            // reversed order because after pushing to bitlist
            // last part of level will be in cache
            // so there is no point to start from the beginning

            for (int i = leavesCount - 1; i >= 0; i--)
            {
                Entry entry = tree[levelStart + i];
                table[entry.node.byteValue] = new EntryReduced(
                    (short)entry.code,
                    (byte)entry.length,
                    entry.node.byteValue
                );
            }

            levelStart = levelEnd;
        }

        return (treePacked, table);
    }

    public override byte[] Compress(byte[] payload)
    {
        Entry[] tree = GetTreeEntries(payload);
        (Bitlist treePacked, EntryReduced[] table) = PackTree(tree);
        Bitlist payloadPacked = PackPayload(payload, table);

        Data data = new Data(treePacked, payloadPacked, payload.Length);
        return MemoryPackSerializer.Serialize(data);
    }

    public override byte[] Decompress(byte[] compressed)
    {
        Data data = MemoryPackSerializer.Deserialize<Data>(compressed);
        Node[] tree = UnpackTree(data.tree);
        EntryReduced[] table = GetReducedTable(GetTable(tree));

        return DecodeFromTable(table, data.payload, data.uncompressedSize);
    }
}

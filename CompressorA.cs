
class CompressorA : Compressor<CompressorA.Data>
{
    private record struct Entry(Node node, int code, int length);
    public record struct EntryReduced(int code, byte length, byte byteValue);
    public record Data(EntryReduced[] table, Bitlist payload, int uncompressedSize);

    private readonly Stack<Entry> _stack = new();
    private readonly EntryReduced[] _table = new EntryReduced[256];

    // return full table with 256 entries (some can be empty)
    // it's faster to use full table to use direct mapping (byte to entry)
    private IReadOnlyCollection<EntryReduced> GetTableEntries(byte[] payload)
    {
        Array.Clear(_table); // table is cached, so needs to be cleared

        // All allocations at the beginning
        IReadOnlyCollection<Node> tree = GetTree(payload);

        // problem happens if there is only 1 byte value
        // so if head is leaf, it means there is only one node,
        // so it should have length of 1
        // otherwise it's branch, length of 0
        Node head = tree.ElementAt(tree.Count - 1);
        _stack.Push(new Entry(head, 0, head.isLeaf ? 1 : 0));

        // fill prefix table
        while (_stack.TryPop(out Entry entry))
        {
            if (entry.node.isLeaf)
            {
                _table[entry.node.byteValue] = new EntryReduced(
                    entry.code,
                    (byte)entry.length,
                    entry.node.byteValue
                );
                continue;
            }

            Node left = tree.ElementAt(entry.node.index);
            Node right = tree.ElementAt(entry.node.index + 1);

            _stack.Push(new Entry(right, (entry.code << 1) | 1, entry.length + 1));
            _stack.Push(new Entry(left, entry.code << 1, entry.length + 1));
        }

        return _table;
    }

    public override Data Encode(byte[] payload)
    {
        IReadOnlyCollection<EntryReduced> table = GetTableEntries(payload);

        // convert payload to bits
        // for faster convertion, use full table with direct mapping
        // instead of search in reduced table
        Bitlist bitlist = new();
        for (int i = 0; i < payload.Length; i++)
        {
            EntryReduced entry = table.ElementAt(payload[i]);
            bitlist.Push(entry.code, entry.length);
        }

        // remove empty entries
        // sort by length so entries who met frequently are in the beginning
        // improve decoding speedFill
        EntryReduced[] reducedTable = table.Where(x => x.length != 0).OrderBy(x => x.length).ToArray();
        return new Data(reducedTable, bitlist, payload.Length);
    }

    public override byte[] Decode(Data data)
    {
        EntryReduced[] table = data.table;
        Bitlist bitlist = data.payload;
        byte[] decompressed = new byte[data.uncompressedSize];

        int index = 0;

        BitlistIter iter = bitlist.GetIterator();
        while (iter.TryPeekWord(out int word))
        {
            for (int i = 0; i < table.Length; i++)
            {
                EntryReduced entry = table[i];

                int shift = 32 - entry.length;
                int check = (word ^ (entry.code << shift)) >> shift;

                if (check == 0)
                {
                    decompressed[index++] = entry.byteValue;
                    iter.PopBits(entry.length);
                    break;
                }
            }
        }

        return decompressed;
    }
}

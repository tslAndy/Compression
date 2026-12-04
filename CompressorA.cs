
class CompressorA : Compressor<CompressorA.Data>
{
    public record Data(EntryReduced[] table, Bitlist payload, int uncompressedSize);

    public override Data Encode(byte[] payload)
    {
        IReadOnlyCollection<Node> tree = GetTree(payload);
        IReadOnlyCollection<EntryReduced> table = GetTable(tree);
        Bitlist packedPayload = PackPayload(payload, table);

        // remove empty entries
        // sort by length so entries who met frequently are in the beginning
        // improve decoding speedFill
        EntryReduced[] reducedTable = table.Where(x => x.length != 0).OrderBy(x => x.length).ToArray();
        return new Data(reducedTable, packedPayload, payload.Length);
    }

    public override byte[] Decode(Data data)
    {
        EntryReduced[] table = data.table;
        Bitlist bitlist = data.payload;
        byte[] decompressed = new byte[data.uncompressedSize];

        int index = 0;

        BitlistIter iter = bitlist.GetIterator();
        while (iter.TryPeekWordPadded(out int word))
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

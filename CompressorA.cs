using MemoryPack;

namespace Compression;

public partial class CompressorA : HuffmanCompressor
{
    [MemoryPackable]
    private partial record Data(EntryReduced[] table, Bitlist payload, int uncompressedSize);

    public override byte[] Compress(byte[] payload)
    {
        Node[] tree = GetTree(payload);
        EntryReduced[] table = GetTable(tree);
        Bitlist packedPayload = PackPayload(payload, table);

        // remove empty entries
        // sort by length so entries who met frequently are in the beginning
        // improve decoding speedFill
        EntryReduced[] reducedTable = GetReducedTable(table);
        Data data = new Data(reducedTable, packedPayload, payload.Length);
        return MemoryPackSerializer.Serialize(data);
    }

    public override byte[] Decompress(byte[] compressed)
    {
        Data data = MemoryPackSerializer.Deserialize<Data>(compressed);
        return DecodeFromTable(data.table, data.payload, data.uncompressedSize);
    }
}

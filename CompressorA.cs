class CompressorA : Compressor<CompressorA.Data>
{
    public record Data(EntryReduced[] table, Bitlist payload, int uncompressedSize);

    public override Data Encode(byte[] payload)
    {
        Node[] tree = GetTree(payload);
        EntryReduced[] table = GetTable(tree);
        Bitlist packedPayload = PackPayload(payload, table);

        // remove empty entries
        // sort by length so entries who met frequently are in the beginning
        // improve decoding speedFill
        EntryReduced[] reducedTable = GetReducedTable(table);
        return new Data(reducedTable, packedPayload, payload.Length);
    }

    public override byte[] Decode(Data data) =>
        DecodeFromTable(data.table, data.payload, data.uncompressedSize);
}

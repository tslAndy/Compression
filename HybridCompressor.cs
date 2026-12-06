namespace Compression;

class HybridCompressor : ICompressor
{
    private readonly HuffmanCompressor huffman = new CompressorC();
    private readonly LZCompressor lz = new LZCompressor();

    public byte[] Compress(byte[] payload)
    {
        return huffman.Compress(lz.Compress(payload));
    }

    public byte[] Decompress(byte[] compressed)
    {
        return lz.Decompress(huffman.Decompress(compressed));
    }
}

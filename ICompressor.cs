namespace Compression;

public interface ICompressor
{
    byte[] Compress(byte[] payload);
    byte[] Decompress(byte[] compressed);
}

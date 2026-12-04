using System.Diagnostics;

class Program
{
    // TODO:
    // 0.   https://habr.com/ru/articles/215101/
    // 1.   Adaptive Version
    // 2.   LZ + Huffman

    public static void Main(string[] args)
    {
        CompressorA compressor = new();

        byte[] original = File.ReadAllBytes("./sample.txt");

        Stopwatch sw = new();

        sw.Start();
        CompressorA.Data data = compressor.Encode(original);
        sw.Stop();
        Console.WriteLine($"Encoding: {sw.ElapsedMilliseconds * 0.001f} seconds");

        sw.Restart();
        byte[] restored = compressor.Decode(data);
        sw.Stop();
        Console.WriteLine($"Decoding: {sw.ElapsedMilliseconds * 0.001f} seconds");

        for (int i = 0; i < original.Length; i++)
            if (original[i] != restored[i])
                throw new Exception();
    }
}

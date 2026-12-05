using System.Diagnostics;
using System.Text;

class Program
{
    // TODO:
    // 1.   Adaptive Version
    // 2.   LZ + Huffman


    public static void Main(string[] args)
    {
        string text = """
        000001  The quick brown fox jumps over the lazy dog.
        000002  Plain text files store characters and nothing else.
        000003  This line exists so you can count lines while testing.
        000004  No formatting, no fonts, no hidden markup anywhere in here.
        000005  Every line ends with a standard newline character.
        000006  You can open this file in any text editor on any system.
        000007  Sorting, searching, and splitting all work on files like this.
        000008  Encoding is UTF-8, which is the default nearly everywhere today.
        000009  The quick brown fox jumps over the lazy dog.
        000010  Plain text files store characters and nothing else.
        000011  This line exists so you can count lines while testing.
        000012  No formatting, no fonts, no hidden markup anywhere in here.
        000013  Every line ends with a standard newline character.
        000014  You can open this file in any text editor on any system.
        000015  Sorting, searching, and splitting all work on files like this.
        000016  Encoding is UTF-8, which is the default nearly everywhere today.
        000017  The quick brown fox jumps over the lazy dog.
        000018  Plain text files store characters and nothing else.
        """;


        byte[] payload = enc;
        LZCompressor compressor = new LZCompressor();
        LZNode[] nodes = compressor.Encode(payload);

        byte[] restored = compressor.Decode(nodes, payload.Length);

        Console.WriteLine(restored.Length);

        for (int i = 0; i < payload.Length; i++)
        {
            if (payload[i] != restored[i])
                throw new Exception($"At index: {i}");
        }



        /*
        byte[] original = File.ReadAllBytes("./data.bin");

        var compressorA = new CompressorA();
        var compressorB = new CompressorB();
        var compressorC = new CompressorC();

        var dataA = compressorA.Encode(original);
        var dataB = compressorB.Encode(original);
        var dataC = compressorC.Encode(original);

        float compA = dataA.payload.bits / 8 / (float)original.Length;
        float compB = dataB.payload.bits / 8 / (float)original.Length;
        float compC = dataC.payload.bits / 8 / (float)original.Length;

        Console.WriteLine($" {compA} {dataA.payload.bits} {dataA.table.Length * 32}");
        Console.WriteLine($" {compB} {dataB.payload.bits} {dataB.tree.bits}");
        Console.WriteLine($" {compC} {dataC.payload.bits} {dataC.tree.bits}");

        var restoredA = compressorA.Decode(dataA);
        var restoredB = compressorB.Decode(dataB);
        var restoredC = compressorC.Decode(dataC);

        for (int i = 0; i < original.Length; i++)
        {
            if (original[i] != restoredA[i])
                throw new Exception(i.ToString());
            if (original[i] != restoredB[i])
                throw new Exception(i.ToString());
            if (original[i] != restoredC[i])
                throw new Exception(i.ToString());
        }
        */

        // Stopwatch sw = new();
        //
        // sw.Start();
        // var data = compressor.Encode(original);
        // sw.Stop();
        // Console.WriteLine($"Encoding: {sw.ElapsedMilliseconds * 0.001f} seconds");
        //
        // sw.Restart();
        // byte[] restored = compressor.Decode(data);
        // sw.Stop();
        // Console.WriteLine($"Decoding: {sw.ElapsedMilliseconds * 0.001f} seconds");
        //
        // for (int i = 0; i < original.Length; i++)
        //     if (original[i] != restored[i])
        //         throw new Exception(i.ToString());
    }
}

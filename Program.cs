using Compression;

class Program
{
    public static void Main(string[] args)
    {
        if (args.Length == 1 && args[0] == "--help")
        {
            Console.WriteLine(
                $"""
                Compressors: 1, 2, 3, 4, 5
                Pack:   ./prog.exe [compressor]  --pack input.txt output.bin 
                Unpack: ./prog.exe [compressor]  --unpack input.bin output.txt
                """
            );
        }

        if (args.Length < 3)
            return;

        ICompressor compressor = args[0] switch
        {
            "1" => new CompressorA(),
            "2" => new CompressorB(),
            "3" => new CompressorC(),
            "4" => new LZCompressor(),
            "5" => new HybridCompressor(),
            _ => throw new Exception("Unknown compressor"),
        };

        if (args[1] == "--pack")
        {
            string pathSource = args[2];
            string pathDest = args[3];

            byte[] payload = File.ReadAllBytes(pathSource);
            byte[] packed = compressor.Compress(payload);
            File.WriteAllBytes(pathDest, packed);
        }
        else if (args[1] == "--unpack")
        {
            string pathSource = args[2];
            string pathDest = args[3];

            byte[] packed = File.ReadAllBytes(pathSource);
            byte[] unpacked = compressor.Decompress(packed);
            File.WriteAllBytes(pathDest, unpacked);
        }
    }
}

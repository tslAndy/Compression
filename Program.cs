using Compression;

class Program
{
    public static void Main(string[] args)
    {
        if (args.Length == 1 && args[0] == "--help")
        {
            Console.WriteLine(
                $"""
                Pack: ./prog.exe --pack input.txt output.bin 
                Unpack: ./prog.exe --unpack input.bin output.txt
                """
            );
        }

        if (args.Length < 3)
            return;

        HybridCompressor compressor = new HybridCompressor();

        if (args[0] == "--pack")
        {
            string pathSource = args[1];
            string pathDest = args[2];

            byte[] payload = File.ReadAllBytes(pathSource);
            byte[] packed = compressor.Compress(payload);
            File.WriteAllBytes(pathDest, packed);
        }
        else if (args[0] == "--unpack")
        {
            string pathSource = args[1];
            string pathDest = args[2];

            byte[] packed = File.ReadAllBytes(pathSource);
            byte[] unpacked = compressor.Decompress(packed);
            File.WriteAllBytes(pathDest, unpacked);
        }
    }
}

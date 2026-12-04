class CompressorB : Compressor<CompressorB.Data>
{
    public record Data(Bitlist tree, Bitlist payload, int uncompressedSize);

    private readonly Queue<Node> _queue = new();
    private readonly List<Node> _treeDecomp = new();

    private IReadOnlyCollection<Node> UnpackTree(Bitlist packedTable)
    {
        _treeDecomp.Clear();

        int index = 0;

        BitlistIter iter = packedTable.GetIterator();
        while (iter.TryPopBits(1, out int bit))
        {
            if (bit == 0)
            {
                _treeDecomp.Add(Node.Branch(index + 1));
                index += 2;
            }
            else
            {
                _treeDecomp.Add(Node.Leaf((byte)iter.PopBits(8)));

            }
        }

        return _treeDecomp;
    }

    private Bitlist PackTree(IReadOnlyCollection<Node> tree)
    {
        Bitlist bitlist = new();

        _queue.Enqueue(tree.ElementAt(tree.Count - 1));

        // write tree
        while (_queue.TryDequeue(out Node node))
        {
            if (node.isLeaf)
            {
                bitlist.Push(1, 1);
                bitlist.Push(node.byteValue, 8);
                continue;
            }

            bitlist.Push(0, 1);
            _queue.Enqueue(tree.ElementAt(node.childIndex));
            _queue.Enqueue(tree.ElementAt(node.childIndex + 1));
        }

        return bitlist;
    }

    public override Data Encode(byte[] payload)
    {
        IReadOnlyCollection<Node> tree = GetTree(payload);
        IReadOnlyCollection<EntryReduced> table = GetTable(tree, tree.Count - 1);

        Bitlist treePacked = PackTree(tree);
        Bitlist payloadPacked = PackPayload(payload, table);

        return new Data(treePacked, payloadPacked, payload.Length);
    }

    public override byte[] Decode(Data data)
    {
        IReadOnlyCollection<Node> tree = UnpackTree(data.tree);
        EntryReduced[] table = GetReducedTable(GetTable(tree, 0));

        return DecodeFromTable(table, data.payload, data.uncompressedSize);
    }
}

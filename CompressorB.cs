class CompressorB : Compressor<CompressorB.Data>
{
    public record Data(Bitlist tree, Bitlist payload, int uncompressedSize);

    private Node[] UnpackTree(Bitlist packedTable)
    {
        List<Node> tree = new();

        int index = 0;

        BitlistIter iter = packedTable.GetIterator();
        while (iter.TryPopBits(1, out int bit))
        {
            if (bit == 0)
            {
                tree.Add(Node.Branch(index + 1));
                index += 2;
            }
            else
            {
                tree.Add(Node.Leaf((byte)iter.PopBits(8)));
            }
        }

        return tree.ToArray();
    }

    private Bitlist PackTree(Node[] tree)
    {
        Queue<Node> queue = new();
        Bitlist bitlist = new();

        queue.Enqueue(tree[0]);

        // write tree
        while (queue.TryDequeue(out Node node))
        {
            if (node.isLeaf)
            {
                bitlist.Push(1, 1);
                bitlist.Push(node.byteValue, 8);
                continue;
            }

            bitlist.Push(0, 1);
            queue.Enqueue(tree[node.childIndex]);
            queue.Enqueue(tree[node.childIndex + 1]);
        }

        return bitlist;
    }

    public override Data Encode(byte[] payload)
    {
        Node[] tree = GetTree(payload);
        EntryReduced[] table = GetTable(tree);

        Bitlist treePacked = PackTree(tree);
        Bitlist payloadPacked = PackPayload(payload, table);

        return new Data(treePacked, payloadPacked, payload.Length);
    }

    public override byte[] Decode(Data data)
    {
        Node[] tree = UnpackTree(data.tree);
        EntryReduced[] table = GetReducedTable(GetTable(tree));

        return DecodeFromTable(table, data.payload, data.uncompressedSize);
    }
}

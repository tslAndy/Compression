using MemoryPack;

namespace Compression;

public abstract partial class HuffmanCompressor : ICompressor
{
    protected record struct Entry(Node node, int code, int length);

    [MemoryPackable]
    protected partial record struct EntryReduced(short code, byte length, byte byteValue);

    public abstract byte[] Compress(byte[] payload);
    public abstract byte[] Decompress(byte[] compressed);

    protected Node[] GetTree(byte[] payload)
    {
        List<Node> nodes = new();
        PriorityQueue<Node, int> heap = new();
        int[] freqs = new int[256];

        // count payload frequencies
        for (int i = 0; i < payload.Length; i++)
            freqs[payload[i]]++;

        // add nodes to heap
        for (int i = 0; i < freqs.Length; i++)
            if (freqs[i] != 0)
                heap.Enqueue(Node.Leaf((byte)i), freqs[i]);

        while (heap.Count > 1)
        {
            heap.TryDequeue(out Node right, out int rightFreq);
            heap.TryDequeue(out Node left, out int leftFreq);

            nodes.Add(right);
            nodes.Add(left);

            // instead of making Node class, it's implemented as struct
            // references between structs aren't possible, so put to the list
            heap.Enqueue(Node.Branch(nodes.Count - 1), leftFreq + rightFreq);
        }

        nodes.Add(heap.Dequeue());

        nodes.Reverse();
        for (int i = 0; i < nodes.Count; i++)
        {
            Node node = nodes[i];
            if (!node.isLeaf)
                nodes[i] = Node.Branch(nodes.Count - 1 - node.childIndex);
        }

        return nodes.ToArray();
    }

    protected Entry[] GetTreeEntries(byte[] payload)
    {
        Queue<Entry> queue = new();
        Node[] tree = GetTree(payload);

        Node head = tree[0];
        queue.Enqueue(new Entry(head, 0, head.isLeaf ? 1 : 0));

        List<Entry> entries = new();

        // fill prefix table
        while (queue.TryDequeue(out Entry entry))
        {
            entries.Add(entry);

            if (entry.node.isLeaf)
                continue;

            Node left = tree[entry.node.childIndex];
            Node right = tree[entry.node.childIndex + 1];

            queue.Enqueue(new Entry(left, entry.code << 1, entry.length + 1));
            queue.Enqueue(new Entry(right, (entry.code << 1) | 1, entry.length + 1));
        }

        return entries.ToArray();
    }

    protected EntryReduced[] GetTable(Node[] tree)
    {
        EntryReduced[] table = new EntryReduced[256];
        Queue<Entry> queue = new();

        // problem happens if there is only 1 byte value
        // so if head is leaf, it means there is only one node,
        // so it should have length of 1
        // otherwise it's branch, length of 0
        Node head = tree[0];
        queue.Enqueue(new Entry(head, 0, head.isLeaf ? 1 : 0));

        // fill prefix table
        while (queue.TryDequeue(out Entry entry))
        {
            if (entry.node.isLeaf)
            {
                table[entry.node.byteValue] = new EntryReduced(
                    (short)entry.code,
                    (byte)entry.length,
                    entry.node.byteValue
                );
                continue;
            }

            Node left = tree[entry.node.childIndex];
            Node right = tree[entry.node.childIndex + 1];

            queue.Enqueue(new Entry(left, entry.code << 1, entry.length + 1));
            queue.Enqueue(new Entry(right, (entry.code << 1) | 1, entry.length + 1));
        }

        return table;
    }

    protected Bitlist PackPayload(byte[] payload, EntryReduced[] table)
    {
        // convert payload to bits
        // for faster convertion, use full table with direct mapping
        // instead of search in reduced table
        Bitlist bitlist = new();
        for (int i = 0; i < payload.Length; i++)
        {
            EntryReduced entry = table[payload[i]];
            bitlist.Push(entry.code, entry.length);
        }

        return bitlist;
    }

    protected byte[] DecodeFromTable(EntryReduced[] table, Bitlist payload, int uncompressedSize)
    {
        byte[] decompressed = new byte[uncompressedSize];

        int index = 0;

        BitlistIter iter = payload.GetIterator();
        while (iter.TryPeekWordPadded(out int word))
        {
            for (int i = 0; i < table.Length; i++)
            {
                EntryReduced entry = table[i];

                int shift = 32 - entry.length;
                int check = (word ^ (entry.code << shift)) >> shift;

                if (check == 0)
                {
                    decompressed[index++] = entry.byteValue;
                    iter.PopBits(entry.length);
                    break;
                }
            }
        }

        return decompressed;
    }

    protected EntryReduced[] GetReducedTable(EntryReduced[] table)
    {
        return table.Where(x => x.length != 0).OrderBy(x => x.length).ToArray();
    }

    // Can be lead or branch.
    // instead of saving both _character and _childIndex
    // can be used only one variable
    protected struct Node
    {
        private readonly int _data;

        private Node(int data) => _data = data;

        public static Node Leaf(byte data) => new Node(data);

        public static Node Branch(int childIndex) => new Node(-childIndex - 1);

        public bool isLeaf => _data >= 0;
        public bool isBranch => _data < 0;

        public byte byteValue
        {
            get
            {
                if (isBranch)
                    throw new Exception("Node is branch");
                return (byte)_data;
            }
        }

        public int childIndex
        {
            get
            {
                if (isLeaf)
                    throw new Exception("Node is leaf");
                return -_data - 1;
            }
        }
    }
}

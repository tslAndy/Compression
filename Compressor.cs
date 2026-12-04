abstract class Compressor<T>
{
    private readonly PriorityQueue<Node, int> _heap = new();
    private readonly int[] _freqs = new int[256];

    private readonly Queue<Entry> _queue = new();
    private readonly EntryReduced[] _table = new EntryReduced[256];

    private readonly List<Node> _nodes = new();

    public abstract T Encode(byte[] payload);
    public abstract byte[] Decode(T data);

    // last element is tree head
    protected IReadOnlyCollection<Node> GetTree(byte[] payload)
    {
        _nodes.Clear(); // nodes shared, clean before usage

        // count payload frequencies
        for (int i = 0; i < payload.Length; i++)
            _freqs[payload[i]]++;

        // add nodes to heap
        for (int i = 0; i < _freqs.Length; i++)
            if (_freqs[i] != 0)
                _heap.Enqueue(Node.Leaf((byte)i), _freqs[i]);

        while (_heap.Count > 1)
        {
            _heap.TryDequeue(out Node left, out int leftFreq);
            _heap.TryDequeue(out Node right, out int rightFreq);

            _nodes.Add(right);
            _nodes.Add(left);

            // instead of making Node class, it's implemented as struct
            // references between structs aren't possible, so put to the list
            _heap.Enqueue(Node.Branch(_nodes.Count - 1), leftFreq + rightFreq);
        }

        _nodes.Add(_heap.Dequeue());

        _nodes.Reverse();
        for (int i = 0; i < _nodes.Count; i++)
        {
            Node node = _nodes[i];
            if (!node.isLeaf)
                _nodes[i] = Node.Branch(_nodes.Count - 1 - node.childIndex);
        }

        return _nodes;
    }

    // return full table with 256 entries (some can be empty)
    // it's faster to use full table to use direct mapping (byte to entry)
    protected IReadOnlyCollection<EntryReduced> GetTable(IReadOnlyCollection<Node> tree)
    {
        Array.Clear(_table); // table is cached, so needs to be cleared

        // problem happens if there is only 1 byte value
        // so if head is leaf, it means there is only one node,
        // so it should have length of 1
        // otherwise it's branch, length of 0
        Node head = tree.ElementAt(0);
        _queue.Enqueue(new Entry(head, 0, head.isLeaf ? 1 : 0));

        // fill prefix table
        while (_queue.TryDequeue(out Entry entry))
        {
            if (entry.node.isLeaf)
            {
                _table[entry.node.byteValue] = new EntryReduced(
                    (short)entry.code,
                    (byte)entry.length,
                    entry.node.byteValue
                );
                continue;
            }

            Node left = tree.ElementAt(entry.node.childIndex);
            Node right = tree.ElementAt(entry.node.childIndex + 1);

            _queue.Enqueue(new Entry(right, (entry.code << 1) | 1, entry.length + 1));
            _queue.Enqueue(new Entry(left, entry.code << 1, entry.length + 1));
        }

        return _table;
    }

    protected Bitlist PackPayload(byte[] payload, IReadOnlyCollection<EntryReduced> table)
    {
        // convert payload to bits
        // for faster convertion, use full table with direct mapping
        // instead of search in reduced table
        Bitlist bitlist = new();
        for (int i = 0; i < payload.Length; i++)
        {
            EntryReduced entry = table.ElementAt(payload[i]);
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

    protected EntryReduced[] GetReducedTable(IReadOnlyCollection<EntryReduced> table)
    {
        return table.Where(x => x.length != 0).OrderBy(x => x.length).ToArray();
    }

    private record struct Entry(Node node, int code, int length);

    public record struct EntryReduced(short code, byte length, byte byteValue);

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

        public byte byteValue
        {
            get
            {
                if (!isLeaf)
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

abstract class Compressor<T>
{
    private readonly PriorityQueue<Node, int> _heap = new();
    private readonly int[] _freqs = new int[256];

    public abstract T Encode(byte[] payload);
    public abstract byte[] Decode(T data);

    // last element is tree head 
    protected IReadOnlyCollection<Node> GetTree(byte[] payload)
    {
        List<Node> nodes = new();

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

            nodes.Add(left);
            nodes.Add(right);

            // instead of making Node class, it's implemented as struct
            // references bI<Noetween structs aren't possible, so put to the list
            _heap.Enqueue(Node.Branch(nodes.Count - 2), leftFreq + rightFreq);
        }

        nodes.Add(_heap.Dequeue());
        return nodes;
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

        public byte byteValue
        {
            get
            {
                if (!isLeaf)
                    throw new Exception("Node is branch");
                return (byte)_data;
            }
        }

        public int index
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
using System.Diagnostics;

class Program
{
    public static void Main(string[] args)
    {
        byte[] original = File.ReadAllBytes("./sample.txt");

        Stopwatch sw = new();

        sw.Start();
        Data data = Huffman.Encode(original);
        sw.Stop();
        Console.WriteLine($"Encoding: {sw.ElapsedMilliseconds * 0.001f} seconds");

        sw.Restart();
        byte[] restored = Huffman.Decode(data);
        sw.Stop();
        Console.WriteLine($"Decoding: {sw.ElapsedMilliseconds * 0.001f} seconds");

        Console.WriteLine($"Compression: {data.Bytes / (float)original.Length}");

        for (int i = 0; i < original.Length; i++)
            if (original[i] != restored[i])
                throw new Exception();
    }
}

// 0.   https://habr.com/ru/articles/215101/
// 1.   Adaptive Version
// 2.   LZ + Huffman

static class Huffman
{
    // TODO: remove, test only
    public static Data Encode(byte[] payload)
    {
        EntryReduced[] table = GetTableEntries(payload);

        // convert payload to bits
        // for faster convertion, use full table with direct mapping
        // instead of search in reduced table
        Bitlist bitlist = new();
        for (int i = 0; i < payload.Length; i++)
        {
            EntryReduced entry = table[payload[i]];
            bitlist.Push(entry.code, entry.length);
        }

        // remove empty entries
        // sort by length so entries who met frequently are in the beginning
        // improve decoding speed
        table = table.Where(x => x.length != 0).OrderBy(x => x.length).ToArray();

        return new Data
        {
            table = table,
            bitlist = bitlist,
            uncompressedSize = payload.Length,
        };
    }

    // Paramore
    public static byte[] Decode(Data data)
    {
        EntryReduced[] table = data.table;
        Bitlist bitlist = data.bitlist;
        byte[] decompressed = new byte[data.uncompressedSize];

        int index = 0;

        BitlistIter iter = bitlist.GetIterator();
        while (iter.TryPeekWord(out int word))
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

    // last element is tree head 
    private static List<Node> GetTree(byte[] payload)
    {
        List<Node> nodes = new();

        // Set initial capacity to 256 for heap and freqs
        PriorityQueue<Node, int> heap = new(256);
        //EntryReduced[] table = new EntryReduced[256];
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
            heap.TryDequeue(out Node left, out int leftFreq);
            heap.TryDequeue(out Node right, out int rightFreq);

            nodes.Add(left);
            nodes.Add(right);

            // instead of making Node class, it's implemented as struct
            // references between structs aren't possible, so put to the list
            heap.Enqueue(Node.Branch(nodes.Count - 2), leftFreq + rightFreq);
        }

        nodes.Add(heap.Dequeue());
        return nodes;
    }

    // return full table with 256 entries (some can be empty)
    // it's faster to use full table to use direct mapping (byte to entry)
    // instead of searching in reduced array
    private static EntryReduced[] GetTableEntries(byte[] payload)
    {
        // All allocations at the beginning
        List<Node> tree = GetTree(payload);
        Stack<Entry> stack = new();
        EntryReduced[] table = new EntryReduced[256];

        // problem happens if there is only 1 byte value
        // so if head is leaf, it means there is only one node,
        // so it should have length of 1
        // otherwise it's branch, length of 0
        Node head = tree[^1];
        stack.Push(new Entry(head, 0, head.isLeaf ? 1 : 0));

        // fill prefix table
        while (stack.TryPop(out Entry entry))
        {
            if (entry.node.isLeaf)
            {
                table[entry.node.byteValue] = new EntryReduced(
                    entry.code,
                    (byte)entry.length,
                    entry.node.byteValue
                );
                continue;
            }

            Node left = tree[entry.node.index];
            Node right = tree[entry.node.index + 1];

            stack.Push(new Entry(right, (entry.code << 1) | 1, entry.length + 1));
            stack.Push(new Entry(left, entry.code << 1, entry.length + 1));
        }

        return table;
    }
}

// Can be lead or branch.
// instead of saving both _character and _childIndex
// can be used only one variable
struct Node
{
    private int _data;

    public static Node Leaf(byte data) => new Node { _data = data };

    public static Node Branch(int childIndex) => new Node { _data = -childIndex - 1 };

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

// used for table building
struct Entry
{
    public Node node;
    public int code;
    public int length;

    public Entry(Node node, int code, int length)
    {
        this.node = node;
        this.code = code;
        this.length = length;
    }
}

// optimized version of Entry, total size 6 bytes (likely will be padded to 8 bytes)
// instead of original 12 bytes
// used both for serializing and deserializing
// small size improve cache locality
//
// 1. In table written only leafs, leaf data size is 1 byte
// 2. Length is 32 bits at max, so 1 byte is enough
struct EntryReduced
{
    public int code;
    public byte length;
    public byte byteValue;

    public EntryReduced(int code, byte length, byte byteValue)
    {
        this.code = code;
        this.length = length;
        this.byteValue = byteValue;
    }
}

class Data
{
    public EntryReduced[] table;
    public Bitlist bitlist;
    public int uncompressedSize;

    public int Bytes => 6 * table.Length + 4 * bitlist.nums.Count;
}

class Bitlist
{
    public List<int> nums = new();
    public int lastShift;

    // code passed with lsb
    public void Push(int code, int length)
    {
        if (lastShift == 32 || nums.Count == 0)
        {
            // move to left, msb
            nums.Add(code << (32 - length));
            lastShift = length;
            return;
        }

        if (lastShift + length <= 32)
        {
            nums[^1] = nums[^1] | (code << (32 - lastShift - length));
            lastShift += length;
            return;
        }

        int leftLen = 32 - lastShift;
        int rightLen = length - leftLen;

        int leftMask = (1 << leftLen) - 1; // ^(leftLen >> 5) not required, leftLen < 32
        int rightMask = (1 << rightLen) - 1; // ^(rightLen >> 5) not required, rightLen < 32

        int left = (code >> rightLen) & leftMask; // code >> rightLen remove right part
        int right = (code & rightMask) << (32 - rightLen);

        nums[^1] = nums[^1] | left;
        nums.Add(right);

        lastShift = lastShift + length - 32;
    }

    public BitlistIter GetIterator() => new BitlistIter(nums, lastShift);
}

struct BitlistIter
{
    private readonly List<int> nums;
    private readonly int lastShift;

    private int _index,
        _shift;

    private bool _finished;

    public BitlistIter(List<int> nums, int lastShift)
    {
        this.nums = nums;
        this.lastShift = lastShift;
    }

    // LSB notation, 0 or 1
    public bool TryPeekBit(out int val)
    {
        val = default;
        if (_finished)
            return false;

        //     x
        // 0 1 2 3 4 5 6 7 
        // shift = 2
        // 7 - 2 = 5, x moved 5 bits to the right
        val = (nums[_index] >> (31 - _shift)) & 1;
        return true;
    }

    // Peek 32 bits from current offset
    // Word can be split between 2 elements
    // if have some bits left, but their amount is less than 32
    // will be right padded
    public bool TryPeekWord(out int val)
    {
        val = default;

        if (_finished)
            return false;

        int leftLen = 32 - _shift;
        int leftMask = ((1 << leftLen) ^ (leftLen >> 5)) - 1;

        int rightLen = _shift;
        int rightMask = (1 << rightLen) - 1;

        int left = (nums[_index] & leftMask) << (32 - leftLen);
        int right =
            (rightLen != 0 && _index + 1 < nums.Count)
                ? ((nums[_index + 1] >> (32 - rightLen)) & rightMask)
                : 0;

        val = left | right;
        return true;
    }

    public void PopBits(int count)
    {
        _shift += count;

        if (_index == nums.Count - 1 && _shift == lastShift)
        {
            _finished = true;
            return;
        }

        if (_shift >= 32)
        {
            _index++;
            _shift -= 32;
        }
    }
}

public record struct LZNode(int index, int length, byte byteValue);

public record struct LZNodeReduced(ushort index, ushort length, byte byteValue);

public record struct Entry(Node node, int code, int length);

public record struct EntryReduced(short code, byte length, byte byteValue);

// Can be lead or branch.
// instead of saving both _character and _childIndex
// can be used only one variable
public struct Node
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

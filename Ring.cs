namespace Compression;

class Ring<T>
{
    private readonly T[] _data;

    private int _head,
        _count;

    public Ring(int capacity) => _data = new T[capacity];

    public int Count => _count;

    public void Push(T val)
    {
        int clamped = (_head + _count) % _data.Length;
        _data[clamped] = val;

        if (_count == _data.Length)
            _head = (_head + 1) % _data.Length;
        else
            _count++;
    }

    public T this[int index]
    {
        get
        {
            if (index < 0 || index >= _count)
                throw new Exception("Index is incorrect");

            int clamped = (_head + index) % _data.Length;
            return _data[clamped];
        }
        set
        {
            if (index < 0 || index >= _count)
                throw new Exception("Index is incorrect");

            int clamped = (_head + index) % _data.Length;
            _data[clamped] = value;
        }
    }
}

namespace Compression;

ref struct LockedSpanRing<T>
{
    private Span<T> _data;
    private int _head,
        _count;

    public LockedSpanRing(Span<T> span) => _data = span;

    public void Clear() => _head = _count = 0;

    public int Count => _count;

    public void Push(T val)
    {
        if (_count == _data.Length)
            return;

        int clamped = (_head + _count) % _data.Length;
        _data[clamped] = val;
        _count++;
    }

    public bool TryPeekFirst(out T? val)
    {
        val = default;
        if (_count == 0)
            return false;

        val = _data[_head];
        return true;
    }

    public bool TryPeekLast(out T? val)
    {
        val = default;

        if (_count == 0)
            return false;

        int clamped = (_head + _count - 1) % _data.Length;
        val = _data[clamped];
        return true;
    }

    public bool TryPopFirst(out T? val)
    {
        val = default;
        if (_count == 0)
            return false;

        val = _data[_head];

        _head = (_head + 1) % _data.Length;
        _count--;

        return true;
    }
}

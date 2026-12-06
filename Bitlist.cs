using MemoryPack;

namespace Compression;

[MemoryPackable]
public partial class Bitlist
{
    [MemoryPackInclude]
    private List<int> _nums = new();

    [MemoryPackInclude]
    private int _lastShift;

    public ulong count => 4 * (ulong)_nums.Count;

    // code passed with lsb
    public void Push(int code, int length)
    {
        if (length > 32)
            throw new ArgumentException("Length can not be greater than 32");

        if (_lastShift == 32 || _nums.Count == 0)
        {
            // move to left, msb
            _nums.Add(code << (32 - length));
            _lastShift = length;
            return;
        }

        if (_lastShift + length <= 32)
        {
            _nums[^1] = _nums[^1] | (code << (32 - _lastShift - length));
            _lastShift += length;
            return;
        }

        int leftLen = 32 - _lastShift;
        int rightLen = length - leftLen;

        int leftMask = (1 << leftLen) - 1; // ^(leftLen >> 5) not required, leftLen < 32
        int rightMask = (1 << rightLen) - 1; // ^(rightLen >> 5) not required, rightLen < 32

        int left = (code >> rightLen) & leftMask; // code >> rightLen remove right part
        int right = (code & rightMask) << (32 - rightLen);

        _nums[^1] = _nums[^1] | left;
        _nums.Add(right);

        _lastShift = _lastShift + length - 32;
    }

    public BitlistIter GetIterator() => new BitlistIter(_nums, _lastShift);
}

public struct BitlistIter
{
    private readonly List<int> nums;
    private readonly int lastShift;

    private int _index,
        _shift;

    public BitlistIter(List<int> nums, int lastShift)
    {
        this.nums = nums;
        this.lastShift = lastShift;
    }

    private int GetWordPaddedUnchecked()
    {
        int leftLen = 32 - _shift;
        int leftMask = ((1 << leftLen) ^ (leftLen >> 5)) - 1;

        int rightLen = _shift;
        int rightMask = (1 << rightLen) - 1;

        int left = (nums[_index] & leftMask) << (32 - leftLen);
        int right =
            (rightLen != 0 && _index + 1 < nums.Count)
                ? ((nums[_index + 1] >> (32 - rightLen)) & rightMask)
                : 0;

        return left | right;
    }

    private void PopBitsUnchecked(int count)
    {
        _shift += count;

        if (_index == nums.Count - 1 && _shift == lastShift)
            return;

        if (_shift >= 32)
        {
            _index++;
            _shift -= 32;
        }
    }

    public bool HasBits(int count)
    {
        if (count > 32)
            throw new ArgumentException("Count is over 32");

        int tempShift = _shift + count;
        int tempIndex = _index + (tempShift > 32 ? 1 : 0);
        tempShift -= tempShift > 32 ? 32 : 0;

        int lastIndex = nums.Count - 1;
        if (lastShift < tempShift)
            lastIndex--;

        return tempIndex <= lastIndex;
    }

    public bool IsFinished() => !HasBits(1);

    // Peek 32 bits from current offset
    // Word can be split between 2 elements
    // if have some bits left, but their amount is less than 32
    // will be right padded
    public bool TryPeekWordPadded(out int val)
    {
        val = default;

        // must have at least 1 bit to buil padded word
        if (!HasBits(1))
            return false;

        val = GetWordPaddedUnchecked();
        return true;
    }

    // write bits to LSB (right)
    public bool TryPeekBits(int count, out int val)
    {
        val = default;

        if (!HasBits(count))
            return false;

        int mask = ((1 << count) ^ (count >> 5)) - 1;
        val = GetWordPaddedUnchecked();
        val = (val >> (32 - count)) & mask;

        return true;
    }

    // writes to LSB (right)
    public bool TryPopBits(int count, out int val)
    {
        val = default;
        if (!TryPeekBits(count, out val))
            return false;

        PopBitsUnchecked(count);
        return true;
    }

    public int PopBits(int count)
    {
        if (!TryPopBits(count, out int val))
            throw new ArgumentException("Count is too high");
        return val;
    }
}

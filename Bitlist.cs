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

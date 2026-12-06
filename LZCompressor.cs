using MemoryPack;

namespace Compression;

public partial class LZCompressor : ICompressor
{
    private record struct LZNode(int index, int length, byte byteValue);

    [MemoryPackable]
    private partial record struct LZNodeReduced(ushort index, byte length, byte byteValue);

    [MemoryPackable]
    private partial record Data(LZNodeReduced[] entries, int uncompressedSize);

    private const int BUFFER_LENGTH = 4096; // 4 KB buffer
    private const int MAX_SEQ_LENGTH = 255; // detect sequences up to 255 bytes

    public byte[] Compress(byte[] payload)
    {
        List<LZNode> nodes = new List<LZNode>();
        Ring<byte> buffer = new Ring<byte>(BUFFER_LENGTH);

        const int CACHE_SIZE = 32;
        Span<int> cache = stackalloc int[CACHE_SIZE];
        LockedSpanRing<int> ring = new LockedSpanRing<int>(cache);

        int payloadIndex = 0;
        while (payloadIndex < payload.Length)
        {
            byte byteValue = payload[payloadIndex];

            int bestIndex = -1,
                bestLength = -1;

            // cache reset
            ring.Clear();

            int bufferIndex = 0;
            while (bufferIndex < buffer.Count)
            {
                if (buffer[bufferIndex] != byteValue)
                {
                    bufferIndex++;
                    continue;
                }

                int scanLength = Math.Min(
                    Math.Min(payload.Length - payloadIndex, buffer.Count - bufferIndex),
                    MAX_SEQ_LENGTH
                );

                int length = 1;
                for (int offset = 1; offset < scanLength; offset++)
                {
                    int tempPayloadIndex = payloadIndex + offset;
                    int tempBufferIndex = bufferIndex + offset;

                    byte tempPayloadValue = payload[tempPayloadIndex];
                    byte tempBufferValue = buffer[tempBufferIndex];

                    // if during buffer search was found same byte as starting
                    // we can store index, so on next step we can skip several elements
                    if (tempBufferValue == byteValue)
                    {
                        if (ring.TryPeekLast(out int cacheLast))
                        {
                            // we need to store index only if it's greater than last added to ring
                            // otherwise this index was already considered before
                            if (tempBufferIndex > cacheLast)
                            {
                                ring.Push(tempBufferIndex);
                            }
                        }
                        else
                        {
                            ring.Push(tempBufferIndex);
                        }
                    }

                    if (tempPayloadValue == tempBufferValue)
                        length++;
                    else
                        break;
                }

                if (length > bestLength)
                {
                    bestIndex = bufferIndex;
                    bestLength = length;
                }

                if (ring.TryPopFirst(out int nextBufferIndex))
                    bufferIndex = nextBufferIndex;
                else
                    bufferIndex++;
            }

            if (bestIndex == -1)
            {
                nodes.Add(new LZNode(0, 0, byteValue));
                buffer.Push(byteValue);
                payloadIndex++;
                continue;
            }

            byte next =
                (payloadIndex + bestLength < payload.Length)
                    ? payload[payloadIndex + bestLength]
                    : default;
            nodes.Add(new LZNode(bestIndex + 1, bestLength, next));

            for (int i = 0; i < bestLength; i++)
                buffer.Push(payload[payloadIndex + i]);
            buffer.Push(next);

            payloadIndex += bestLength + 1; // +1 because we took next byte also
        }

        LZNodeReduced[] entries = nodes
            .Select(x => new LZNodeReduced((ushort)x.index, (byte)x.length, x.byteValue))
            .ToArray();

        Data data = new Data(entries, payload.Length);
        return MemoryPackSerializer.Serialize(data);
    }

    public byte[] Decompress(byte[] compressed)
    {
        Data data = MemoryPackSerializer.Deserialize<Data>(compressed);

        int uncompressedSize = data.uncompressedSize;
        LZNodeReduced[] nodes = data.entries;

        byte[] decompressed = new byte[uncompressedSize];
        Ring<byte> buffer = new Ring<byte>(BUFFER_LENGTH);

        int payloadIndex = 0;

        for (int i = 0; i < nodes.Length; i++)
        {
            LZNodeReduced node = nodes[i];

            for (int offset = 0; offset < node.length; offset++)
                decompressed[payloadIndex + offset] = buffer[node.index + offset - 1];

            if (payloadIndex + node.length < uncompressedSize)
                decompressed[payloadIndex + node.length] = node.byteValue;

            // At first pushed to buffer element taken from buffer, in case with offset it led to error
            // when buffer is not full, it works fine, but when full, head is moved 1 element forward
            // so indexing get messed up. Instead of taking element from buffer, take from decompressed
            for (int offset = 0; offset < node.length; offset++)
                buffer.Push(decompressed[payloadIndex + offset]);
            buffer.Push(node.byteValue);

            payloadIndex += node.length + 1;
        }

        return decompressed;
    }
}

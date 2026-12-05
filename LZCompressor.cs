class LZCompressor
{
    // ushort index
    // byte   length
    // byte   value

    private const int BUFFER_LENGTH = 4096; // 4 KB buffer
    private const int MAX_SEQ_LENGTH = 255; // detect sequences up to 255 bytes

    public byte[] Decode(LZNode[] nodes, int uncompressedSize)
    {
        byte[] decompressed = new byte[uncompressedSize];
        Ring<byte> buffer = new Ring<byte>(BUFFER_LENGTH);

        int payloadIndex = 0;

        for (int i = 0; i < nodes.Length; i++)
        {
            LZNode node = nodes[i];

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

    public LZNode[] Encode(byte[] payload)
    {
        List<LZNode> nodes = new List<LZNode>();
        Ring<byte> buffer = new Ring<byte>(BUFFER_LENGTH);

        // TODO: save compressed count

        int payloadIndex = 0;
        while (payloadIndex < payload.Length)
        {
            byte byteValue = payload[payloadIndex];

            // WARNING: index should be saved as index + 1

            int bestIndex = -1;
            int bestLength = -1;

            // TODO: optimize with substring search

            // сделать мальнькую оптимизацию
            // на каждой итерации очищать массив
            // если во время проверки последовательности встречаем такой же символ как начальный
            // то заносим в массив (до максимальног количества)
            // затем если массив пустой, то итерируем побайтово, иначе берем значения из массива пока не закончились


            // search for best sequence
            for (int bufferIndex = 0; bufferIndex < buffer.Count; bufferIndex++)
            {
                if (buffer[bufferIndex] != byteValue)
                    continue;

                int scanLength = Math.Min(Math.Min(payload.Length - payloadIndex, buffer.Count - bufferIndex), MAX_SEQ_LENGTH);

                int length = 1;
                for (int offset = 1; offset < scanLength; offset++)
                {
                    if (payload[payloadIndex + offset] == buffer[bufferIndex + offset])
                        length++;
                    else
                        break;
                }

                if (length > bestLength)
                {
                    bestIndex = bufferIndex;
                    bestLength = length;
                }
            }

            if (bestIndex == -1)
            {
                nodes.Add(new LZNode(0, 0, byteValue));
                buffer.Push(byteValue);
                payloadIndex++;
                continue;
            }

            byte next = (payloadIndex + bestLength < payload.Length) ? payload[payloadIndex + bestLength] : default;
            nodes.Add(new LZNode(bestIndex + 1, bestLength, next));

            for (int i = 0; i < bestLength; i++)
                buffer.Push(payload[payloadIndex + i]);
            buffer.Push(next);

            payloadIndex += bestLength + 1; // +1 because we took next byte also

        }

        return nodes.ToArray();
    }
}

using System.Buffers.Binary;
using System.Text;

namespace GymCalculator.DataGenerator.Survey;

// Restricted to the CDC single-member SAS transport v5 files with 8-byte numeric fields.
internal sealed class CdcTable
{
    private readonly byte[] data;
    private readonly Dictionary<string, int> offsets = new();
    private readonly int stride;
    private readonly int start;
    public int Count { get; }

    public CdcTable(byte[] bytes, string member)
    {
        data = bytes;
        string Text(int position, int length) => Encoding.ASCII.GetString(data, position, length).TrimEnd();
        if (data.Length < 720 || data.Length % 80 != 0 ||
            Text(0, 27) != "HEADER RECORD*******LIBRARY" || Text(408, 8) != member ||
            Text(560, 27) != "HEADER RECORD*******NAMESTR" ||
            !int.TryParse(Text(614, 4), out int fields) || fields < 1)
            throw new InvalidDataException($"Unsupported XPT header for {member}.");

        stride = fields * 8;
        start = 720 + (fields * 140 + 79) / 80 * 80;
        if (start >= data.Length || Text(start - 80, 23) != "HEADER RECORD*******OBS")
            throw new InvalidDataException($"Missing observation header in {member}.");

        for (int i = 0; i < fields; i++)
        {
            int pos = 640 + i * 140;
            if (BinaryPrimitives.ReadInt32BigEndian(data.AsSpan(pos + 84)) != i * 8 ||
                BinaryPrimitives.ReadUInt16BigEndian(data.AsSpan(pos + 4)) != 8)
                throw new InvalidDataException("Unexpected field layout.");
            if (BinaryPrimitives.ReadUInt16BigEndian(data.AsSpan(pos)) == 1)
                offsets.Add(Text(pos + 8, 8), i * 8);
        }

        // A short record (e.g. youth plank) can fit entirely inside the final space padding.
        int end = data.Length;
        while (end > start && data[end - 1] == 32) end--;
        Count = (end - start + stride - 1) / stride;
        int padding = start + Count * stride;
        if (padding > data.Length || data.Length - padding >= 80 || offsets["SEQN"] != 0)
            throw new InvalidDataException("Invalid XPT record boundary.");
    }

    public double? Read(int row, string name)
    {
        if ((uint)row >= Count) throw new ArgumentOutOfRangeException(nameof(row));
        return Decode(data.AsSpan(start + row * stride + offsets[name], 8));
    }

    // IBM base-16 floating point, including SAS missing values.
    internal static double? Decode(ReadOnlySpan<byte> bytes)
    {
        ulong fraction = BinaryPrimitives.ReadUInt64BigEndian(bytes) & 0x00ff_ffff_ffff_ffff;
        if (fraction == 0)
        {
            if (bytes[0] == 0) return 0;
            if (bytes[0] is 46 or 95 or >= 65 and <= 90) return null;
            throw new InvalidDataException("Unrecognized numeric encoding.");
        }
        int exponent = (bytes[0] & 127) - 64;
        return Math.ScaleB((double)fraction, 4 * exponent - 56) * (bytes[0] < 128 ? 1 : -1);
    }
}

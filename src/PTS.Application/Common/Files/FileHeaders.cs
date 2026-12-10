using System.Buffers.Binary;

namespace PTS.Application.Common.Files;

internal static class FileHeaders
{
    // PNG signature, IHDR data length, and chunk type.
    private static ReadOnlySpan<byte> PngHeader =>
        [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 13, 0x49, 0x48, 0x44, 0x52];

    internal static bool HasPngHeader(ReadOnlySpan<byte> content) =>
        content.Length >= 33 && content.StartsWith(PngHeader);

    internal static bool HasJpegHeader(ReadOnlySpan<byte> content)
    {
        if (content.Length < 6 || !content.StartsWith((ReadOnlySpan<byte>)[0xFF, 0xD8, 0xFF]))
            return false;

        // Skip optional marker padding before the first segment.
        var marker = 3;
        while (marker < content.Length && content[marker] == 0xFF)
            marker++;

        if (
            content.Length - marker < 3
            || content[marker] < 0xC0
            || content[marker] is >= 0xD0 and <= 0xD9
        )
            return false;

        var segmentLength = BinaryPrimitives.ReadUInt16BigEndian(content[(marker + 1)..]);
        return segmentLength >= 2 && segmentLength <= content.Length - marker - 1;
    }
}

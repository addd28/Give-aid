using System.Buffers.Binary;
using System.IO.Compression;
using GiveAid.Api.Services;

namespace GiveAid.Api.Infrastructure;

public static class ImageUpload
{
    public const int MaxBytes = 5 * 1024 * 1024;
    private static ApiProblemException Invalid() => new(400, "Use a non-interlaced PNG or JPEG, up to 5 MB and 4096 × 4096 pixels.");
    public static string Validate(byte[] bytes, string contentType, string originalName)
    {
        if (bytes.Length is 0 or > MaxBytes) throw Invalid();
        var extension = Path.GetExtension(originalName).ToLowerInvariant();
        try
        {
            if (contentType == "image/png" && extension == ".png" && ValidPng(bytes)) return ".png";
            if (contentType == "image/jpeg" && extension is ".jpg" or ".jpeg" && ValidJpeg(bytes)) return ".jpg";
        }
        catch (Exception error) when (error is InvalidDataException or IOException or OverflowException or ArgumentException) { }
        throw Invalid();
    }
    private static bool Dimensions(int width, int height) => width is > 0 and <= 4096 && height is > 0 and <= 4096;
    private static bool ValidPng(byte[] bytes)
    {
        if (bytes.Length < 45 || !bytes.AsSpan(0, 8).SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 })) return false;
        var offset = 8; int width = 0, height = 0, rowBytes = 0, colorType = -1; var header = false; var data = false; var endedData = false; var palette = false;
        using var compressed = new MemoryStream();
        while (offset <= bytes.Length - 12)
        {
            var length = checked((int)BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(offset, 4)));
            if (length > bytes.Length - offset - 12) return false;
            var type = System.Text.Encoding.ASCII.GetString(bytes, offset + 4, 4);
            foreach (var letter in bytes.AsSpan(offset + 4, 4)) if (letter is not (>= 65 and <= 90 or >= 97 and <= 122)) return false;
            var payload = bytes.AsSpan(offset + 8, length);
            var expectedCrc = BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(offset + 8 + length, 4));
            uint crc = 0xffffffff;
            foreach (var value in bytes.AsSpan(offset + 4, length + 4))
            { crc ^= value; for (var bit = 0; bit < 8; bit++) crc = (crc >> 1) ^ ((crc & 1) == 1 ? 0xedb88320u : 0); }
            if ((crc ^ 0xffffffff) != expectedCrc) return false;
            if (!header && type != "IHDR") return false;
            if (type == "IHDR")
            {
                if (header || length != 13) return false;
                width = checked((int)BinaryPrimitives.ReadUInt32BigEndian(payload[..4]));
                height = checked((int)BinaryPrimitives.ReadUInt32BigEndian(payload.Slice(4, 4)));
                var depth = payload[8]; var color = payload[9]; colorType = color;
                var channels = color switch { 0 => 1, 2 => 3, 3 => 1, 4 => 2, 6 => 4, _ => 0 };
                if (!Dimensions(width, height) || channels == 0 || (color is 0 or 3 ? depth is not (1 or 2 or 4 or 8) : depth != 8) ||
                    payload[10] != 0 || payload[11] != 0 || payload[12] != 0) return false;
                rowBytes = (width * channels * depth + 7) / 8; header = true;
            }
            else if (type == "IDAT")
            {
                if (endedData || colorType == 3 && !palette) return false;
                compressed.Write(payload); data = true;
            }
            else if (type == "IEND")
            {
                if (length != 0 || !data || offset + 12 != bytes.Length) return false;
                compressed.Position = 0;
                using var zlib = new ZLibStream(compressed, CompressionMode.Decompress);
                var buffer = new byte[Math.Min(rowBytes, 8192)];
                for (var row = 0; row < height; row++)
                {
                    var filter = zlib.ReadByte(); if (filter is < 0 or > 4) return false;
                    var remaining = rowBytes;
                    while (remaining > 0) { var read = zlib.Read(buffer, 0, Math.Min(remaining, buffer.Length)); if (read == 0) return false; remaining -= read; }
                }
                return zlib.ReadByte() == -1;
            }
            else
            {
                if (data) endedData = true;
                // Reject unknown critical chunks and animated PNG. Ancillary metadata is inert.
                if (type == "acTL" || type != "PLTE" && (bytes[offset + 4] & 32) == 0) return false;
                if (type == "PLTE")
                { if (palette || colorType is 0 or 4 || data || length == 0 || length > 768 || length % 3 != 0) return false; palette = true; }
            }
            offset += length + 12;
        }
        return false;
    }
    private static bool ValidJpeg(byte[] bytes)
    {
        if (bytes.Length < 20 || bytes[0] != 0xff || bytes[1] != 0xd8) return false;
        var offset = 2; var frame = false; var scan = false;
        while (offset < bytes.Length - 1)
        {
            if (bytes[offset++] != 0xff) return false;
            while (offset < bytes.Length && bytes[offset] == 0xff) offset++;
            if (offset >= bytes.Length) return false;
            var marker = bytes[offset++];
            if (marker == 0xd9) return frame && scan && offset == bytes.Length;
            if (marker is 0 or 0xd8 or >= 0xd0 and <= 0xd7 || offset > bytes.Length - 2) return false;
            var length = BinaryPrimitives.ReadUInt16BigEndian(bytes.AsSpan(offset, 2));
            if (length < 2 || length > bytes.Length - offset) return false;
            if (marker is 0xc0 or 0xc1 or 0xc2)
            {
                if (frame || length < 8 || bytes[offset + 7] is not (1 or 3 or 4) || length != 8 + 3 * bytes[offset + 7] || bytes[offset + 2] != 8 || !Dimensions(BinaryPrimitives.ReadUInt16BigEndian(bytes.AsSpan(offset + 5, 2)),
                    BinaryPrimitives.ReadUInt16BigEndian(bytes.AsSpan(offset + 3, 2)))) return false;
                frame = true;
            }
            else if (marker is >= 0xc0 and <= 0xcf && marker is not (0xc4 or 0xcc)) return false;
            if (marker == 0xda && (length < 8 || bytes[offset + 2] is < 1 or > 4 || length != 6 + 2 * bytes[offset + 2])) return false;
            offset += length;
            if (marker == 0xda)
            {
                if (!frame) return false;
                var start = offset;
                while (offset < bytes.Length - 1)
                {
                    if (bytes[offset] != 0xff) { offset++; continue; }
                    if (bytes[offset + 1] is 0 or >= 0xd0 and <= 0xd7) { offset += 2; continue; }
                    break;
                }
                if (offset == start) return false;
                scan = true;
            }
        }
        return false;
    }
}

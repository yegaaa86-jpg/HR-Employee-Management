using System.Buffers.Binary;
using System.IO.Compression;
using System.Text;

namespace EmployeeAccounting.Infrastructure.Seeding;

/// <summary>
/// Кроссплатформенный генератор PNG-портретов (силуэт сотрудника на цветном круге)
/// без зависимости от Windows GDI+ (работает идентично в Linux Docker и на Windows).
/// </summary>
public static class PortableAvatarPngGenerator
{
    private static readonly uint[] CrcTable = BuildCrcTable();

    public static byte[] CreateAvatarPng(byte accentR, byte accentG, byte accentB, int width = 200, int height = 220)
    {
        // RGBA scanlines with filter byte 0 per row
        var raw = new byte[height * (1 + width * 4)];
        var centerX = width / 2.0;
        var circleCenterY = height * 0.45;
        var circleRadius = Math.Min(width, height) * 0.36;
        var headCenterY = circleCenterY - circleRadius * 0.22;
        var headRadius = circleRadius * 0.30;
        var bodyCenterY = circleCenterY + circleRadius * 0.62;
        var bodyRadiusX = circleRadius * 0.56;
        var bodyRadiusY = circleRadius * 0.48;

        for (var y = 0; y < height; y++)
        {
            var rowOffset = y * (1 + width * 4);
            raw[rowOffset] = 0; // Filter: None

            for (var x = 0; x < width; x++)
            {
                var px = rowOffset + 1 + x * 4;
                var dx = x - centerX;
                var dy = y - circleCenterY;
                var distCircle = Math.Sqrt(dx * dx + dy * dy);

                byte r = 241, g = 245, b = 249; // #F1F5F9 background

                if (distCircle <= circleRadius)
                {
                    var headDist = Math.Sqrt(dx * dx + (y - headCenterY) * (y - headCenterY));
                    var normBodyX = dx / bodyRadiusX;
                    var normBodyY = (y - bodyCenterY) / bodyRadiusY;
                    var inSilhouette = headDist <= headRadius ||
                                       (normBodyX * normBodyX + normBodyY * normBodyY <= 1.0 && y >= headCenterY + headRadius * 0.7);

                    if (inSilhouette)
                    {
                        r = 255;
                        g = 255;
                        b = 255;
                    }
                    else
                    {
                        r = accentR;
                        g = accentG;
                        b = accentB;
                    }
                }

                raw[px] = r;
                raw[px + 1] = g;
                raw[px + 2] = b;
                raw[px + 3] = 255;
            }
        }

        byte[] compressed;
        using (var compressedStream = new MemoryStream())
        {
            using (var zlib = new ZLibStream(compressedStream, CompressionLevel.Fastest, leaveOpen: true))
            {
                zlib.Write(raw, 0, raw.Length);
            }

            compressed = compressedStream.ToArray();
        }

        using var png = new MemoryStream();
        png.Write([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]);

        var ihdr = new byte[13];
        BinaryPrimitives.WriteInt32BigEndian(ihdr.AsSpan(0, 4), width);
        BinaryPrimitives.WriteInt32BigEndian(ihdr.AsSpan(4, 4), height);
        ihdr[8] = 8;  // Bit depth
        ihdr[9] = 6;  // Color type: RGBA
        ihdr[10] = 0; // Compression
        ihdr[11] = 0; // Filter
        ihdr[12] = 0; // Interlace

        WriteChunk(png, "IHDR", ihdr);
        WriteChunk(png, "IDAT", compressed);
        WriteChunk(png, "IEND", []);

        return png.ToArray();
    }

    private static void WriteChunk(Stream output, string type, byte[] data)
    {
        Span<byte> lenBytes = stackalloc byte[4];
        BinaryPrimitives.WriteInt32BigEndian(lenBytes, data.Length);
        output.Write(lenBytes);

        var typeBytes = Encoding.ASCII.GetBytes(type);
        output.Write(typeBytes);
        if (data.Length > 0)
        {
            output.Write(data);
        }

        var crc = ComputeCrc(typeBytes, data);
        Span<byte> crcBytes = stackalloc byte[4];
        BinaryPrimitives.WriteUInt32BigEndian(crcBytes, crc);
        output.Write(crcBytes);
    }

    private static uint ComputeCrc(byte[] typeBytes, byte[] data)
    {
        var crc = 0xFFFFFFFFu;
        foreach (var b in typeBytes)
        {
            crc = CrcTable[(crc ^ b) & 0xFF] ^ (crc >> 8);
        }

        foreach (var b in data)
        {
            crc = CrcTable[(crc ^ b) & 0xFF] ^ (crc >> 8);
        }

        return crc ^ 0xFFFFFFFFu;
    }

    private static uint[] BuildCrcTable()
    {
        var table = new uint[256];
        for (uint n = 0; n < 256; n++)
        {
            var c = n;
            for (var k = 0; k < 8; k++)
            {
                c = (c & 1) != 0 ? 0xEDB88320u ^ (c >> 1) : c >> 1;
            }

            table[n] = c;
        }

        return table;
    }
}

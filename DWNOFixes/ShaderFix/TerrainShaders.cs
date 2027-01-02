using System;
using System.Buffers.Binary;
using System.Security.Cryptography;

namespace DWNOFixes.ShaderFix;

internal static class TerrainShaders
{
    // Unity 2019.4.11f1, Windows. The source is read-only. Only append objects
    // to the verified shaders/shader bundle after OutlineBundle.Apply succeeds.
    const string BuiltinHash = "19ACB61EB24B18B902D65F6C5BD020AA59E357868225B10200E6C5CD01CFAACE";
    const int FileStart = 115;
    const int DataStart = 53984;
    const int ObjectCount = 51708;
    const int TableEnd = 54035;
    const int EntrySize = 20;
    // The existing object table is sorted by signed PathID. Reserve IDs above its last entry.
    const long LocalBase = 0x7FFD000000000000;

    static readonly (int id, int start, int size, int dependencies)[] Copies =
    {
        (10504, 4563000, 721648, 2),
        (10505, 5284648, 2147516, 10),
        (10623, 11877592, 1891304, 7),
        (10625, 15632344, 708444, 3)
    };

    static int Align(int n) => (n + 7) & ~7;

    // File 1 is unity_builtin_extra in both the shader bundle and the maps.
    internal static void Redirect(Span<byte> pointer, int shaderFile)
    {
        if (BinaryPrimitives.ReadInt32LittleEndian(pointer) != 1) return;
        long id = BinaryPrimitives.ReadInt64LittleEndian(pointer[4..]);
        if (id is not (10504 or 10505 or 10623 or 10625)) return;
        BinaryPrimitives.WriteInt32LittleEndian(pointer, shaderFile);
        BinaryPrimitives.WriteInt64LittleEndian(pointer[4..], LocalBase + id);
    }

    internal static byte[] Extend(ReadOnlySpan<byte> bundle, ReadOnlySpan<byte> builtin)
    {
        if (bundle.Length != OutlineBundle.BundleLength || builtin.Length != 17201588 ||
            Convert.ToHexString(SHA256.HashData(builtin)) != BuiltinHash) return null;

        int extra = Copies.Length * EntrySize;
        int length = Align(bundle.Length - FileStart) + extra;
        foreach (var shader in Copies) length += Align(shader.size - 12);
        var bytes = new byte[FileStart + length];
        Span<byte> output = bytes;
        bundle[..TableEnd].CopyTo(output);
        bundle[TableEnd..].CopyTo(output[(TableEnd + extra)..]);

        // This single uncompressed UnityFS block uses one LZ4 literal for all
        // three copies of its length (block sizes and directory entry).
        BinaryPrimitives.WriteInt64BigEndian(output[30..], bytes.Length);
        BinaryPrimitives.WriteInt32BigEndian(output[56..], length);
        var file = output[FileStart..];
        BinaryPrimitives.WriteInt32BigEndian(file, BinaryPrimitives.ReadInt32BigEndian(file) + extra);
        BinaryPrimitives.WriteInt32BigEndian(file[4..], length);
        BinaryPrimitives.WriteInt32BigEndian(file[12..], DataStart + extra);
        BinaryPrimitives.WriteInt32LittleEndian(output[ObjectCount..],
            BinaryPrimitives.ReadInt32LittleEndian(bundle[ObjectCount..]) + Copies.Length);

        int cursor = Align(bundle.Length - FileStart) + extra;
        int entry = TableEnd;
        foreach (var (id, start, size, dependencies) in Copies)
        {
            var source = builtin.Slice(start, size);
            int countAt = size - 8 - 12 * dependencies - 4;
            if (BinaryPrimitives.ReadInt32LittleEndian(source[countAt..]) != dependencies ||
                BinaryPrimitives.ReadInt32LittleEndian(source[(countAt + 4)..]) != 0 ||
                BinaryPrimitives.ReadInt64LittleEndian(source[(countAt + 8)..]) != 10490) return null;

            // Both serialized files use the same Shader type tree. Keep the
            // compiled programs intact, omitting only the first dependency.
            var copy = file.Slice(cursor, size - 12);
            source[..countAt].CopyTo(copy);
            BinaryPrimitives.WriteInt32LittleEndian(copy[countAt..], dependencies - 1);
            source[(countAt + 16)..].CopyTo(copy[(countAt + 4)..]);
            for (int i = 0; i < dependencies - 1; i++)
            {
                var pointer = copy[(countAt + 4 + 12 * i)..];
                BinaryPrimitives.WriteInt32LittleEndian(pointer, 1);
                Redirect(pointer, 0);
            }

            var row = output[entry..];
            BinaryPrimitives.WriteInt64LittleEndian(row, LocalBase + id);
            BinaryPrimitives.WriteInt32LittleEndian(row[8..], cursor - DataStart - extra);
            BinaryPrimitives.WriteInt32LittleEndian(row[12..], copy.Length);
            BinaryPrimitives.WriteInt32LittleEndian(row[16..], 0); // Shader
            cursor += Align(copy.Length);
            entry += EntrySize;
        }
        return bytes;
    }
}

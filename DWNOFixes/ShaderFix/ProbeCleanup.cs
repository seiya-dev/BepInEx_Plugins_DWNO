using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Security.Cryptography;

namespace DWNOFixes.ShaderFix;

internal static class ProbeCleanup
{
    // Unity 2019.4.11f1, serialized file v21. Offsets are relative to the
    // uncompressed bundle. Only patch verified scenes with a null third script.
    sealed record Layout(string Name, int Scene, int Count, int GameObject, int Script, string Hash);
    static readonly Dictionary<int, Layout> Maps = new()
    {
        [19217497] = new("map_0111_2_3", 17883329, 17925540, 17926425, 17928825,
            "B00FB57EDD341B1B66866AD9BFB41D7F16E004F263C63DB069BC26817181776C"),
        [6765344] = new("map_0113_2_3", 6390176, 6426970, 6427276, 6429856,
            "527D36B78E2DB0DD0F019AA86FD02B64F0F654F026A3AB9AE9A470069DB72159"),
        [8544016] = new("map_0134_1_1", 7192536, 7234747, 7235512, 7238072,
            "BDCB21FC4B31E28A94B95319EFCF3FA5199798241B8CB82B2221D61C3AF897AF"),
        [8569024] = new("map_0134_1_2", 7174392, 7218148, 7218192, 7221692,
            "877D46111CDB2C13E2FB96AF1AABC333761FB3FCE78222FE3603E5F197347D96"),
        [15621868] = new("map_0141_1_1", 14546868, 14718992, 14719036, 14722056,
            "82272C5762745F308BA1416D95B64DCBE7E0FE9C7286F789E370416BCB97A672"),
        [15551628] = new("map_0141_1_3", 14550748, 14722872, 14723276, 14726336,
            "EFFA3D365411EC3FB8C892D2CF463725FC3A65413252B1577EC651C4AAE9B216"),
        [12125740] = new("map_0143_1_2", 11433532, 11478031, 11478076, 11479956,
            "B3A08776EFC1D936569BC8D1D3F0F7913BD5F1C743B45354B1B06955C278F2B3"),
        [12126652] = new("map_0143_1_3", 11467828, 11512327, 11512372, 11514412,
            "0C6E605073412E77F560B0F53CC61F674C4CBB16CD4244E71FE41F8F6C514081"),
    };

    internal static string Apply(Span<byte> bundle)
    {
        if (!Maps.TryGetValue(bundle.Length, out var map) ||
            Convert.ToHexString(SHA256.HashData(bundle)) != map.Hash)
            return null;

        const int headerSize = 20, recordSize = 20, pointerSize = 12;
        var scene = bundle[map.Scene..];
        int metadataSize = BinaryPrimitives.ReadInt32BigEndian(scene);
        int dataOffset = BinaryPrimitives.ReadInt32BigEndian(scene[12..]);
        var count = bundle.Slice(map.Count, 4);
        var entry = bundle.Slice(map.GameObject, recordSize);
        int offset = BinaryPrimitives.ReadInt32LittleEndian(entry[8..]);
        int size = BinaryPrimitives.ReadInt32LittleEndian(entry[12..]);
        var probes = scene.Slice(dataOffset + offset, size);
        var tail = bundle[map.Script..(map.Scene + headerSize + metadataSize)];

        // Keep Transform and LightProbeGroup. Move the layer, name, tag and
        // active flag over the last PPtr without moving any other object.
        BinaryPrimitives.WriteInt32LittleEndian(probes, 2);
        RemoveFirst(probes[(4 + 2 * pointerSize)..], pointerSize);
        BinaryPrimitives.WriteInt32LittleEndian(entry[12..], size - pointerSize);

        // Drop the unreferenced MonoBehaviour from the scene object table.
        // Leave the data offset, path IDs and UnityFS block sizes intact.
        RemoveFirst(tail, recordSize);
        BinaryPrimitives.WriteInt32LittleEndian(count, BinaryPrimitives.ReadInt32LittleEndian(count) - 1);
        BinaryPrimitives.WriteInt32BigEndian(scene, metadataSize - recordSize);
        return map.Name;
    }

    static void RemoveFirst(Span<byte> data, int bytes)
    {
        data[bytes..].CopyTo(data);
        data[^bytes..].Clear();
    }
}

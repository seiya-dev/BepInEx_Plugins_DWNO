using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Security.Cryptography;

namespace DWNOFixes.PhysicsFix;

internal static class BoxColliderFix
{
    // DigimonDataR.cpk, Unity 2019.4.11f1. Each offset points to m_Size.x
    // in a BoxCollider, relative to the unpacked bundle.
    sealed record Layout(string Name, string Hash, int[] WidthOffsets);
    static readonly Dictionary<int, Layout> Bundles = new()
    {
        // Celestial Chestnut
        [206418] = new("item337", "37A3586F9FCEBC7AB80EE41DF01FA56C747410B217E48598458DFEFABB586BDD",
            new[] { 23259 }),
        // Bony Resort walls
        [17869693] = new("map_0702", "EFC35116A6195299FAF9178BF18BFA7D068D244E847E921A3D5A05AD25D673BD",
            new[] { 17660713, 17660769, 17660937 }),
        [17415849] = new("map_0703", "CD86BD5C6B98384D39AEF3BF66298A0C7B43641D4394AA0E27C2C096E4565B20",
            new[] { 17222157, 17222213, 17222269 }),
        [17141169] = new("map_0704", "F4678772CACDA5E7AC402E22ED2E5126E45E258830E37033E7C26554BAB2F4F5",
            new[] { 16947589, 16947645, 16947701 }),
        [24982649] = new("map_0706", "6564AD06BE71EA1FE9C46D322FA6C3572C79399F31B489091714BBD866D7B83B",
            new[] { 24591181 }),
        [17869789] = new("map_0709", "338258F6AF6420434CBA8A06BF0F46BF729E877DE5E13FFD2ACA9C5FB3399C35",
            new[] { 17783769, 17783825 }),
    };

    internal static string Apply(Span<byte> bundle)
    {
        // Leave modified assets and other game builds untouched.
        if (!Bundles.TryGetValue(bundle.Length, out var layout) ||
            Convert.ToHexString(SHA256.HashData(bundle)) != layout.Hash)
            return null;

        foreach (int offset in layout.WidthOffsets)
        {
            var width = bundle.Slice(offset, sizeof(float));
            float value = BinaryPrimitives.ReadSingleLittleEndian(width);
            BinaryPrimitives.WriteSingleLittleEndian(width, MathF.Abs(value));
        }
        return layout.Name;
    }
}

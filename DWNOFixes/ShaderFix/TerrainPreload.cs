using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Security.Cryptography;

namespace DWNOFixes.ShaderFix;

internal static class TerrainPreload
{
    // DigimonDataR.cpk, map/scene, Unity 2019.4.11f1 (Windows).
    // SHA-256 covers the bundle header, serialized metadata, external file
    // references through the terrain material shader pointer. Skip unknown layouts.
    private sealed record Layout(int SizeField, int Start, int Size, int Material, int ShaderFile, string Hash);
    private static readonly Dictionary<int, Layout> Maps = new()
    {
        [153675794] = new(130910, 137526, 725, 138434, 4, "586386728A2D2886B50AF0C4CD7E2876996F8430E2B6ECC5E6B834CCC1E0FB42"), // map_0201
        [96564074] = new(118010, 122310, 473, 122970, 4, "9C7B59C672096557B3B12E300EE6BF813DD1E77F93F7395813F6A62538390661"), // map_0202
        [111603362] = new(99822, 103710, 401, 104298, 4, "05A2FA1752040684CECC805C7B03214B6FC70B5C1C9E2209A2DA4F05D41E7A70"), // map_0203
        [97313962] = new(99822, 104094, 473, 104754, 4, "0F9697B7A97B9332FA1220C846A896EC2AA019CA74B50388AC44CF8BE8EEA37B"), // map_0204
        [118845698] = new(129546, 133862, 497, 134546, 4, "65B4A087BD26FB959BCF8E36409476738F533DA0D0DD125A82E53BA5E571C6F3"), // map_0205
        [119433018] = new(99822, 104062, 461, 104706, 4, "B4EA8EA1FCEDAEC14606C1D0D5C8C2F783F6036DE1F68D1DBAB4C3C24A116A97"), // map_0206
        [163893470] = new(129546, 134534, 533, 135250, 4, "3DD5513E7E9288CF43E19ED09481AA7A4A50F6420F0A80BAB39510AD5BE64C73"), // map_0207
        [29990801] = new(129545, 133341, 533, 134057, 4, "6349DFA17BE038EBBB2A2E7846985DD59CA16F2ACAF3C1E06DFEDB78B79FA43B"), // map_0301
        [125614202] = new(129546, 137438, 641, 139322, 4, "5BD56B8B56A3639C6641BB528A3664A0BC9325212E82388D4E8252455C1AC51D"), // map_0302
        [65495414] = new(129546, 133662, 497, 135402, 4, "963E9346BFF8155BBF9470F6C54625354CF05BD157B99940AF6BB193132A49B0"), // map_0303
        [48675798] = new(129546, 133550, 497, 135290, 4, "8F97E5C944960423EDBBBD8E7348CA05F4D0F575B0E10FE0959B44108A7FFEEA"), // map_0304
        [93189778] = new(129546, 134278, 605, 136122, 4, "EC5EE018D0903382448351989409D2514F8C1E7B3E681C88BF0F79014C54123B"), // map_0305
        [105819174] = new(129546, 133918, 509, 134610, 4, "270E4A8AC9DEA2CE85C635CA90681FAF0FF2BAD028CA1132B6A4690944DF4183"), // map_0306
        [84433525] = new(129545, 133805, 497, 134489, 4, "922767C548C668A1477B93E2D044F926737B2F744D7FF207A98BFE8889F96438"), // map_0307
        [68882702] = new(129546, 133918, 533, 135690, 4, "2A1C11BB3928ABDC356D203F3B9A69B3620FD66D1223F5691F6E01CF013AD27E"), // map_0308
        [264206390] = new(129870, 139366, 665, 141274, 4, "60B7623E4675E0077F71AB75FF29FB7BBE80C20499BB0CDD6A5947777C713AE2"), // map_0401
        [170891482] = new(87246, 91630, 473, 92290, 4, "613D9623CF977FED879B2A98A29267F3092D8967501E34D10E7BC004ACF2650B"), // map_0402
        [249021858] = new(129546, 138574, 665, 139426, 4, "CAE04030851E74F721785BE6CEF980CE1382C3ECC61EBA1E331F4F16D7547888"), // map_0405
        [107626706] = new(116970, 123102, 677, 123962, 4, "21E8B7B99A2E0A442F2155ED6320AF89F9BEBC9E03297D14AF22A6F9E27C8CC4"), // map_0501
        [88819769] = new(116969, 122557, 605, 123553, 4, "B9F5648DEC35D752D0897C960E93CDE7FFCC1F4A57C0BFDA2DC0EFD7DA024ED8"), // map_0502
        [54580710] = new(116970, 121558, 473, 122218, 4, "D3395A0CC89D5F15F7FE84F2D4ADE15E1BA95F87EE0A3436DCDD5D059F9D8671"), // map_0503
        [38609398] = new(116970, 121838, 461, 122482, 4, "C9F35E6F88DE1DB21EBE9242EBEE4E4A412102565F1B3E63BC852373E6AFB06B"), // map_0504
        [92871590] = new(116970, 123182, 545, 123914, 4, "98FA782AA9702C893E1019DC27D820C7D6515C1AF564570DEE54481564F490EB"), // map_0505
        [72259597] = new(116969, 121309, 533, 122025, 4, "2259D9F49F59BFF68F4BB44606DFC399271281F477210668C305EDA48A88BE99"), // map_0506
        [88040729] = new(87245, 91373, 521, 92081, 4, "F82D52F3849C79CDB9475DBF0415B5956C5688A7A2B28EE323C63A54D231336A"), // map_0507
        [74586244] = new(116968, 121452, 449, 122088, 4, "930493D6B60EC72C57EBD58FFAA1B3B9D7EAE149CD93F3E5ED99A195B9783CA3"), // map_0508
        [125572909] = new(116969, 122541, 629, 123353, 4, "4675AA1DD1E334995F6101E0BBDC6A31F60A92B57B94D7C4D600971934E91F6F"), // map_0601
        [178156338] = new(129870, 136270, 593, 138106, 4, "1418731A94564732E40CE223C01367C348424EC9EA5C3AAF0965D11A73F3FDD0"), // map_0701
        [135779658] = new(116970, 121782, 485, 122450, 4, "189AA8AE6E8FB0985770EEB338CF6219BFC9B1B8CAB148AF6A5A2F468FEE7A0A"), // map_0705
        [94955341] = new(87245, 90629, 365, 91177, 4, "25513D0BBF3DA07F13157976D804988F81685504864E3FCE0CB2303008782897"), // map_0707
        [137732430] = new(87246, 91414, 449, 92050, 4, "EDB740A1C6B878C5A035E172266ACA502955237DEDA87928B6A14439A23ECBC6"), // map_0708
        [80934837] = new(87245, 90637, 317, 91137, 4, "04EF929AF5D287E8E35CFF02E4C6A65A5FFFFE01F82C037E3E226BF2B0A32D66"), // map_0901
        [102037382] = new(87246, 91038, 377, 91602, 4, "68FD77CAB775470609EB57231BF0F70B67C36FBE659F4A21E6BF1CE3B9F54A3D"), // map_0902
        [35419818] = new(129546, 132446, 369, 133002, 3, "8ED842A75C4EE9DDBEEAA39ECBD5A3DB331F36ACF9FA83424CAD98FB7E87E6B6"), // map_9904
        [12821036] = new(129544, 132172, 381, 132736, 3, "D83168023CC615333E7AC257F32DC8C51F8CE3F689DBDC5213A1F5A3ECEDC995"), // map_9905
    };

#if DEBUG_LOGS
    private static readonly byte[] MapMarker = System.Text.Encoding.ASCII.GetBytes("BuildPlayer-map_");

    private static readonly byte[] MapPath = System.Text.Encoding.ASCII.GetBytes("map/scene/map_");

    private static string MapName(ReadOnlySpan<byte> bundle)
    {
        var header = bundle[..Math.Min(256, bundle.Length)];
        if (header.IndexOf(MapMarker) < 0) return null;
        var metadata = bundle[..Math.Min(320000, bundle.Length)];
        int index = metadata.IndexOf(MapPath);
        if (index < 0) return null;
        var suffix = metadata[(index + MapPath.Length)..];
        int n = 0;
        while (n < suffix.Length && (suffix[n] == '_' || (suffix[n] >= '0' && suffix[n] <= '9'))) n++;
        return "map_" + System.Text.Encoding.ASCII.GetString(suffix[..n]).TrimEnd('_');
    }
#endif

    internal static bool Apply(Span<byte> bundle, out string diagnostic)
    {
#if DEBUG_LOGS
        string name = MapName(bundle);
        string label = $"{name ?? "Unknown bundle"} ({bundle.Length} bytes)";
#endif
        diagnostic = null;
        if (!Maps.TryGetValue(bundle.Length, out var map))
        {
#if DEBUG_LOGS
            if (name != null) diagnostic = $"{label} skipped, no matching layout.";
#endif
            return false;
        }
        int end = map.Material + 12;
        if (Convert.ToHexString(SHA256.HashData(bundle[..end])) != map.Hash)
        {
#if DEBUG_LOGS
            diagnostic = $"{label} skipped, checksum mismatch.";
#endif
            return false;
        }

        // Class 150: empty name, PPtr array, then the bundle dependencies.
        // File 1 is unity_builtin_extra. Path 10490 is the stripped
        // Hidden/Nature/Terrain/Utilities shader used for editor selection.
        var data = bundle.Slice(map.Start, map.Size);
        int count = BinaryPrimitives.ReadInt32LittleEndian(data[4..]);
        const int stride = 12;
        for (int i = 0; i < count; i++)
        {
            int offset = 8 + i * stride;
            if (BinaryPrimitives.ReadInt32LittleEndian(data[offset..]) != 1 ||
                BinaryPrimitives.ReadInt64LittleEndian(data[(offset + 4)..]) != 10490) continue;

            // Redirect both preloaded dependencies and the actual material.
            // Every covered map already references the shared shader bundle.
            for (int j = 0; j < count; j++)
                TerrainShaders.Redirect(data[(8 + j * stride)..], map.ShaderFile);
            TerrainShaders.Redirect(bundle[map.Material..], map.ShaderFile);

            data[(offset + stride)..].CopyTo(data[offset..]);
            data[^stride..].Clear();
            BinaryPrimitives.WriteInt32LittleEndian(data[4..], count - 1);
            BinaryPrimitives.WriteInt32LittleEndian(bundle[map.SizeField..], map.Size - stride);
#if DEBUG_LOGS
            diagnostic = $"{label} redirected terrain shaders and removed preload 10490 at index {i}, entries {count} -> {count - 1}.";
#endif
            return true;
        }
#if DEBUG_LOGS
        diagnostic = $"{label} preload 10490 not found.";
#endif
        return false;
    }
}

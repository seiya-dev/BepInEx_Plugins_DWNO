using System;
using System.Buffers.Binary;
using System.Security.Cryptography;

namespace DWNOFixes.ShaderFix;

public static class OutlineBundle
{
    // DigimonDataR.cpk, shaders/shader, Unity 2019.4.11f1 (Windows).
    const string OriginalHash = "561F65621E3F297E8D66DADF20AC7826C93788C20AF5AF9BDD0C5EC58FD98C62";
    public const int BundleLength = 21_410_655;
    const int ObjectSizeField = 51_735 + 12;
    const int ShaderStart = 128_643;
    const int ShaderSize = 9_628;
    const int SubShaderCount = 440;
    const int SecondStart = 4_752;
    const int SecondEnd = 8_484;

    public static bool Apply(Span<byte> bundle)
    {
        if (bundle.Length != BundleLength ||
            Convert.ToHexString(SHA256.HashData(bundle)) != OriginalHash) return false;

        // Only the second SubShader has an empty BB_OUTLINE pass.
        // Keep the compiled first SubShader, UsePass, fallback and program blob.
        var shader = bundle.Slice(ShaderStart, ShaderSize);
        const int newSize = ShaderSize - (SecondEnd - SecondStart);
        shader[SecondEnd..].CopyTo(shader[SecondStart..]);
        shader[newSize..].Clear();
        BinaryPrimitives.WriteInt32LittleEndian(shader[SubShaderCount..], 1);
        // Keep the original file length and offsets of every other object.
        BinaryPrimitives.WriteInt32LittleEndian(bundle[ObjectSizeField..], newSize);
        return true;
    }
}

using System;
using BepInEx;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;

namespace ShaderFix;

[BepInPlugin(Id, "ShaderFix", "1.0.0")]
[BepInProcess("Digimon World Next Order.exe")]
public sealed class Plugin : BasePlugin
{
    const string Id = "SeiyaDev.DWNO.ShaderFix";
    static BepInEx.Logging.ManualLogSource logger;

    public override void Load()
    {
        logger = Log;
        Harmony.CreateAndPatchAll(typeof(Plugin), Id);
    }

    [HarmonyPatch(typeof(AssetBundle), nameof(AssetBundle.LoadFromMemoryAsync),
        new Type[] { typeof(Il2CppStructArray<byte>) }), HarmonyPrefix]
    static void FixOutline(Il2CppStructArray<byte> __0)
    {
        if (__0 == null || __0.Length != OutlineBundle.BundleLength) return;
        try
        {
            if (OutlineBundle.Apply(__0.AsSpan()))
                logger.LogInfo("Removed the empty BB_Toon/Basic Outline variant in memory.");
            else
                logger.LogDebug("Bundle checksum differs. Skipping outline fix.");
        }
        catch (Exception ex) { logger.LogError(ex); }
    }
}

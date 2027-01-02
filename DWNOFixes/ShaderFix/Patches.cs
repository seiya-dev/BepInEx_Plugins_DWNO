using System;
using System.IO;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;

namespace DWNOFixes.ShaderFix;

internal static class Patches
{
    static volatile bool terrainReady;
    static BepInEx.Logging.ManualLogSource logger;

    internal static void Install(Harmony harmony, BasePlugin plugin)
    {
        logger = plugin.Log;
        harmony.PatchAll(typeof(Patches));
#if DEBUG_LOGS
        logger.LogInfo("Terrain/Utilities diagnostics enabled.");
#endif
    }

#if DEBUG_LOGS
    [HarmonyPatch(typeof(AssetBundleManager), "_LoadAssetBundle", new Type[] { typeof(string) }), HarmonyPrefix]
    static void TraceMapRequest(string __0)
    {
        if (__0?.StartsWith("map/scene/", StringComparison.OrdinalIgnoreCase) == true)
            logger.LogInfo($"Map request {__0} at {DateTime.Now:HH:mm:ss.fff}");
    }
#endif

    [HarmonyPatch(typeof(AssetBundle), nameof(AssetBundle.LoadFromMemoryAsync),
        new Type[] { typeof(Il2CppStructArray<byte>) }), HarmonyPrefix]
    static void FixBundle(ref Il2CppStructArray<byte> __0)
    {
        if (__0 == null) return;
        try
        {
            if (__0.Length != OutlineBundle.BundleLength)
            {
                var map = ProbeCleanup.Apply(__0.AsSpan());
                if (map != null)
                {
#if DEBUG_LOGS
                    logger.LogInfo($"Removed missing script from probes in {map}.");
#endif
                    return;
                }
                if (!terrainReady) return;
                TerrainPreload.Apply(__0.AsSpan(), out string diagnostic);
#if DEBUG_LOGS
                if (diagnostic != null)
                    logger.LogInfo($"Terrain/Utilities at {DateTime.Now:HH:mm:ss.fff} - {diagnostic}");
#endif
                return;
            }
            terrainReady = false;
            if (!OutlineBundle.Apply(__0.AsSpan()))
            {
                logger.LogWarning("Unknown shader bundle. Skipping shader fixes.");
                return;
            }
            logger.LogInfo("Removed the empty BB_Toon/Basic Outline variant in memory.");
            var path = Path.Combine(Application.dataPath, "Resources", "unity_builtin_extra");
            var extended = TerrainShaders.Extend(__0.AsSpan(), File.ReadAllBytes(path));
            if (extended == null)
            {
                logger.LogWarning("Unknown built-in shader data. Keeping original terrain references.");
                return;
            }
            __0 = new Il2CppStructArray<byte>(extended);
            terrainReady = true;
            logger.LogInfo("Added four terrain shaders without Terrain/Utilities to the in-memory bundle.");
        }
        catch (Exception ex) { logger.LogError(ex); }
    }
}

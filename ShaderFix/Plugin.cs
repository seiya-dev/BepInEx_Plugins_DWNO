using System;
using System.IO;
using BepInEx;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;

namespace ShaderFix;

[BepInPlugin(Id, "ShaderFix", "1.0.1")]
[BepInProcess("Digimon World Next Order.exe")]
public sealed class Plugin : BasePlugin
{
    const string Id = "SeiyaDev.DWNO.ShaderFix";
    static volatile bool terrainReady;
    static BepInEx.Logging.ManualLogSource logger;

    public override void Load()
    {
        logger = Log;
        Harmony.CreateAndPatchAll(typeof(Plugin), Id);
        logger.LogInfo("Terrain/Utilities diagnostics enabled.");
    }

    [HarmonyPatch(typeof(AssetBundleManager), "_LoadAssetBundle", new Type[] { typeof(string) }), HarmonyPrefix]
    static void TraceMapRequest(string __0)
    {
        if (__0?.StartsWith("map/scene/", StringComparison.OrdinalIgnoreCase) == true)
            logger.LogInfo($"Map request {__0} at {DateTime.Now:HH:mm:ss.fff}");
    }

    [HarmonyPatch(typeof(AssetBundle), nameof(AssetBundle.LoadFromMemoryAsync),
        new Type[] { typeof(Il2CppStructArray<byte>) }), HarmonyPrefix]
    static void FixBundle(ref Il2CppStructArray<byte> __0)
    {
        if (__0 == null) return;
        try
        {
            if (__0.Length != OutlineBundle.BundleLength)
            {
                if (!terrainReady) return;
                TerrainPreload.Apply(__0.AsSpan(), out string diagnostic);
                if (diagnostic != null)
                    logger.LogInfo($"Terrain/Utilities at {DateTime.Now:HH:mm:ss.fff} - {diagnostic}");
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

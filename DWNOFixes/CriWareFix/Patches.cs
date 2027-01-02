using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DWNOFixes.CriWareFix;

[HarmonyPatch(typeof(Object), nameof(Object.DontDestroyOnLoad), new System.Type[] { typeof(Object) })]
internal static class Patches
{
#if DEBUG_LOGS
    static BepInEx.Logging.ManualLogSource logger;
#endif

    internal static void Install(Harmony harmony, BasePlugin plugin)
    {
#if DEBUG_LOGS
        logger = plugin.Log;
#endif
        harmony.PatchAll(typeof(Patches));
        plugin.Log.LogInfo("DontDestroyOnLoad guard ready.");
        MaterialSoundFix.Install(harmony, plugin.Log);
        harmony.PatchAll(typeof(VoiceLimit));
#if DEBUG_LOGS && TRACE_3D_SE
        AudioTrace.Install(harmony, plugin.Log);
        plugin.Log.LogInfo("3D SE diagnostics enabled.");
#endif
    }

    [HarmonyPatch(typeof(CriWareInitializer), nameof(CriWareInitializer.InitializeAtom), new System.Type[] { typeof(CriAtomConfig) })]
    static class VoiceLimit
    {
        const int MinimumVirtualVoices = 128;

        [HarmonyPrefix]
        static void Configure(CriAtomConfig __0)
        {
            if (__0 is null) return;
            int current = __0.maxVirtualVoices;
            if (current < MinimumVirtualVoices)
                __0.maxVirtualVoices = MinimumVirtualVoices;
#if DEBUG_LOGS
            logger.LogInfo($"InitializeAtom max_virtual_voices: {current} -> {__0.maxVirtualVoices}");
#endif
        }
    }

    [HarmonyPrefix]
    static bool AllowPersistence(Object __0)
    {
        if (!__0) return true;
        var target = __0.TryCast<GameObject>() ?? __0.TryCast<Component>()?.gameObject;
        if (!target) return true;
        var parent = target.transform.parent;
        if (!parent) return true;

        // A slash can be part of a Unity object name. Compare the entire
        // displayed path, whether ui/ui_camp is one name or two levels.
        string path = target.name;
        for (var t = parent; t; t = t.parent)
            path = t.name + "/" + path;
        bool allow = path is not ("CRI(Clone)/CriWareErrorHandler" or
            "CRI(Clone)/CriWareLibraryInitializer" or "UI Root/Item_Window" or
            "UI Root/ui/ui_camp");
#if DEBUG_LOGS
        logger.LogInfo($"DontDestroyOnLoad {System.DateTime.Now:HH:mm:ss.fff} allowed={allow} " +
            $"target={__0.GetIl2CppType().FullName} scene={target.scene.name} " +
            $"name=[{target.name}] parent=[{parent.name}] path={path} id={target.GetInstanceID()}");
#endif
        return allow;
    }
}

using System;
using BepInEx.Logging;
using HarmonyLib;

namespace DWNOFixes.CriWareFix;

internal static class MaterialSoundFix
{
    static ManualLogSource log;
    static bool warned;

    internal static void Install(Harmony harmony, ManualLogSource logger)
    {
        log = logger;
        if (PatchEffect(harmony, Type.EmptyTypes, new HarmonyMethod(typeof(MaterialSoundFix), nameof(BeforeEffect))))
            log.LogInfo("MaterialSoundFix ready (SE/S_094).");
    }

    // Only the game's void effect methods. The inherited CriAtomSource.Play
    // methods are also used by music and dialogue and must not be patched.
    internal static bool PatchEffect(Harmony harmony, Type[] args, HarmonyMethod prefix)
    {
        var target = AccessTools.DeclaredMethod(typeof(SoundSource), "Play", args);
        if (target == null || target.DeclaringType != typeof(SoundSource) ||
            target.IsStatic || target.ReturnType != typeof(void))
        {
            log.LogWarning("Skipping unexpected SoundSource.Play signature.");
            return false;
        }
        harmony.Patch(target, prefix: prefix);
        return true;
    }

    internal static bool Ready(IntPtr? handle) => handle.HasValue && handle.Value != IntPtr.Zero;

    internal static bool Active(CriAtomListener listener) =>
        listener && listener._isActive && Ready(listener._nativeListener_k__BackingField?.handle);

    // EffectTimer activates pooled digging effects during map transitions.
    // Ignore only the sound request while automatic selection has no listener.
    static bool BeforeEffect(SoundSource __instance)
    {
        try
        {
            if (!__instance || !__instance._use3dPositioning) return true;
            var cue = __instance._cueName;
#if DEBUG_LOGS && TRACE_3D_SE
            AudioTrace.Record(__instance, cue);
#endif
            if (cue != "S_094" || __instance._cueSheet != "SE" ||
                __instance.currentListener is not null) return true;
            var name = __instance.name;
            if (name is not ("effect/ef_dig_metal" or "effect/ef_dig_stone" or
                "effect/ef_dig_water" or "effect/ef_dig_wood")) return true;

            if (Ready(CriAtomListener.dummyNativeListener?.handle)) return true;
            var listeners = CriAtomListener.listenersList;
            for (int i = 0, count = listeners?.Count ?? 0; i < count; i++)
                if (Active(listeners[i])) return true;
#if DEBUG_LOGS
            log.LogInfo($"Skipped SE/S_094 on {name} without an active listener.");
#endif
            return false;
        }
        catch (Exception ex)
        {
            if (!warned)
            {
                warned = true;
                log.LogWarning($"MaterialSoundFix check failed, allowing playback: {ex.Message}");
            }
            return true;
        }
    }
}

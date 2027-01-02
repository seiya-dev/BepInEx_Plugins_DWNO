#if DEBUG_LOGS && TRACE_3D_SE
using System;
using static DWNOFixes.CriWareFix.MaterialSoundFix;
using BepInEx.Logging;
using HarmonyLib;

namespace DWNOFixes.CriWareFix;

internal static class AudioTrace
{
    static ManualLogSource log;
    static bool warned;

    internal static void Install(Harmony harmony, ManualLogSource logger)
    {
        log = logger;
        MaterialSoundFix.PatchEffect(harmony, new[] { typeof(string) },
            new HarmonyMethod(typeof(AudioTrace), nameof(NamedEffect)));
    }

    static void NamedEffect(SoundSource __instance, string __0) => Record(__instance, __0);

    static string ListenerState(CriAtomListener listener)
    {
        if (listener is not null)
            return !listener ? "destroyed" : Active(listener) ? "assigned" : "inactive-or-missing";

        // A null override is normally automatic selection, not an error.
        var listeners = CriAtomListener.listenersList;
        int active = 0;
        int count = listeners?.Count ?? 0;
        for (int i = 0; i < count; i++)
            if (Active(listeners[i])) active++;
        return $"auto({active}/{count}, dummy={Ready(CriAtomListener.dummyNativeListener?.handle)})";
    }

    internal static void Record(SoundSource effect, string cue)
    {
        try
        {
            if (!effect || !effect._use3dPositioning) return;
            cue ??= effect._cueName;
            if (string.IsNullOrEmpty(cue)) return;
            log.LogInfo($"3D SE request {DateTime.Now:HH:mm:ss.fff} {effect._cueSheet}/{cue} " +
                $"object={effect.name} player={Ready(effect._player_k__BackingField?.handle)} " +
                $"source={Ready(effect.source?.handle)} listener={ListenerState(effect.currentListener)}");
        }
        catch (Exception ex)
        {
            if (warned) return;
            warned = true;
            log.LogWarning($"Cannot inspect 3D SE: {ex.Message}");
        }
    }
}
#endif

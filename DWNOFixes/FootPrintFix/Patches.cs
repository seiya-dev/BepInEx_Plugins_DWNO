using System;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using Il2CppInterop.Runtime;

namespace DWNOFixes.FootPrintFix;

[HarmonyPatch(typeof(UnitCtrlBase), "PlayFootPrintEffect")]
internal static class Patches
{
    static ManualLogSource log;
    static bool reported;

    internal static void Install(Harmony harmony, BasePlugin plugin)
    {
        log = plugin.Log;
        harmony.PatchAll(typeof(Patches));
        log.LogInfo("Footprint guard ready.");
    }

    [HarmonyPrefix]
    static bool CheckGround(UnitCtrlBase __instance)
    {
        // The game handles null but reads element zero of any non-null array.
        var ground = __instance.m_groundAttribute;
        if (ground == null || ground.Length != 0) return true;
        ReportOnce("empty ground attribute array");
        return false;
    }

    [HarmonyFinalizer]
    static Exception CheckEffect(Exception __exception)
    {
        if (__exception == null) return null;
        // Terrain samples and animation clips are local to the original method.
        // Match only the exception type on the first line of the IL2CPP message.
        if (__exception is not IndexOutOfRangeException &&
            !(__exception is Il2CppException && IsIndexError(__exception.Message)))
            return __exception;

        ReportOnce("array index out of range");
        return null;
    }

    static bool IsIndexError(string message)
    {
        if (string.IsNullOrEmpty(message)) return false;
        int end = message.IndexOfAny(new[] { ':', '\r', '\n' });
        string type = (end < 0 ? message : message.Substring(0, end)).Trim();
        return type == nameof(IndexOutOfRangeException) ||
               type == typeof(IndexOutOfRangeException).FullName;
    }

    static void ReportOnce(string reason)
    {
        if (reported) return;
        reported = true;
        log.LogInfo($"Skipped an invalid footprint effect ({reason}).");
    }
}

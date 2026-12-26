using System;
using BepInEx;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using Il2CppInterop.Runtime;

namespace FootPrintFix;

[BepInPlugin(Id, "FootPrintFix", "1.0.0")]
[BepInProcess("Digimon World Next Order.exe")]
[HarmonyPatch(typeof(UnitCtrlBase), "PlayFootPrintEffect")]
public sealed class Plugin : BasePlugin
{
    const string Id = "SeiyaDev.DWNO.FootPrintFix";
    static ManualLogSource log;
    static bool reported;

    public override void Load()
    {
        log = Log;
        Harmony.CreateAndPatchAll(typeof(Plugin), Id);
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

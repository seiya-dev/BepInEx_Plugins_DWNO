using System;
using System.Runtime.InteropServices;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using UnityEngine;

namespace DWNOFixes.CursorFix;

internal static class Patches
{
    [DllImport("user32.dll")]
    static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    static extern uint GetWindowThreadProcessId(IntPtr window, out uint processId);

    static bool lostFocus;
#if DEBUG_LOGS
    static BepInEx.Logging.ManualLogSource log;
    static bool reported;
#endif

    internal static void Install(Harmony harmony, BasePlugin plugin)
    {
#if DEBUG_LOGS
        log = plugin.Log;
#endif
        harmony.PatchAll(typeof(Patches));
        plugin.Log.LogInfo("Cursor focus guard ready.");
    }

    // PadManager.Start can run before the first focus notification.
    static bool CanCapture()
    {
        if (lostFocus) return false;
        var window = GetForegroundWindow();
        return window != IntPtr.Zero && GetWindowThreadProcessId(window, out uint pid) != 0
            && pid == Environment.ProcessId;
    }

    // Both PadManager and UICamera write directly to these setters.
    [HarmonyPrefix, HarmonyPatch(typeof(Cursor), "set_lockState")]
    static bool AllowLock(CursorLockMode __0)
    {
        if (__0 == CursorLockMode.None || CanCapture()) return true;
#if DEBUG_LOGS
        if (!reported) log.LogInfo($"CursorFix blocked background cursor mode {__0}.");
        reported = true;
#endif
        return false;
    }

    [HarmonyPrefix, HarmonyPatch(typeof(Cursor), "set_visible")]
    static bool AllowVisibility(bool __0) => __0 || CanCapture();

    [HarmonyPrefix, HarmonyPatch(typeof(PadManager), nameof(PadManager.OnApplicationFocus))]
    static void BeforeFocus(bool __0)
    {
        // Allow the game's own restore call as soon as it regains focus.
        lostFocus = !__0;
#if DEBUG_LOGS
        if (__0) reported = false;
#endif
    }

    [HarmonyPostfix, HarmonyPatch(typeof(PadManager), nameof(PadManager.OnApplicationFocus))]
    static void AfterFocus() => EnsureReleased("Focus");

    [HarmonyPostfix, HarmonyPatch(typeof(PadManager), nameof(PadManager.Start))]
    static void AfterStart() => EnsureReleased("Start");

    static void EnsureReleased(string source)
    {
        // Release after the game has saved its previous visibility for Alt+Tab.
        bool foreground = CanCapture();
        if (!foreground)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
#if DEBUG_LOGS
        log.LogInfo($"CursorFix {source} foreground={foreground} mode={Cursor.lockState} visible={Cursor.visible}");
#endif
    }
}

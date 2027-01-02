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

    [DllImport("user32.dll", ExactSpelling = true)]
    static extern unsafe int GetClassNameW(IntPtr window, char* name, int capacity);

    static IntPtr captureWindow;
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

    // The BepInEx console can belong to the same process as Unity.
    static unsafe bool IsGameWindow(IntPtr window)
    {
        if (window == IntPtr.Zero || GetWindowThreadProcessId(window, out uint pid) == 0
            || pid != Environment.ProcessId) return false;

        const string unity = "UnityWndClass";
        const int capacity = 32;
        char* name = stackalloc char[capacity];
        int length = GetClassNameW(window, name, capacity);
        return length == unity.Length && new ReadOnlySpan<char>(name, length).SequenceEqual(unity.AsSpan());
    }

    // PadManager.Start can run before the first focus notification.
    static bool CanCapture()
    {
        if (lostFocus) return false;
        var window = GetForegroundWindow();
        if (!IsGameWindow(window)) return false;
        captureWindow = window;
        return true;
    }

    // Both PadManager and UICamera write directly to these setters.
    [HarmonyPrefix, HarmonyPatch(typeof(Cursor), "set_lockState")]
    static bool AllowLock(CursorLockMode __0)
    {
        if (__0 == CursorLockMode.None || CanCapture()) return true;
#if DEBUG_LOGS
        if (!reported) log.LogInfo($"CursorFix blocked cursor mode {__0}. {FocusDetails()}");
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

    // Catch window changes even when Unity delays OnApplicationFocus(false).
    [HarmonyPostfix, HarmonyPatch(typeof(PadManager), "Update")]
    static void AfterUpdate()
    {
        if (captureWindow != IntPtr.Zero && GetForegroundWindow() != captureWindow)
            EnsureReleased("WindowChanged");
    }

#if DEBUG_LOGS
    static unsafe string FocusDetails()
    {
        var window = GetForegroundWindow();
        const int capacity = 64;
        char* name = stackalloc char[capacity];
        int length = GetClassNameW(window, name, capacity);
        string kind = length > 0 ? new string(name, 0, length) : "none";
        return $"class={kind} lostFocus={lostFocus}";
    }
#endif

    static void EnsureReleased(string source)
    {
        // Release after the game has saved its previous visibility for Alt+Tab.
        bool foreground = CanCapture();
        if (!foreground)
        {
            captureWindow = IntPtr.Zero;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
#if DEBUG_LOGS
        log.LogInfo($"CursorFix {source} foreground={foreground} mode={Cursor.lockState} visible={Cursor.visible} {FocusDetails()}");
#endif
    }
}

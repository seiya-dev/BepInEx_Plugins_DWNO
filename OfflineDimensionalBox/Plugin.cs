using System;
using System.Runtime.InteropServices;
using BepInEx;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using UnityEngine;
using Panel = uIjigenBoxPanel;
using State = uIjigenBoxPanel.State;
using Menu = uIjigenBoxPanelTop2dCommand;
using Command = uIjigenBoxPanelTop2dCommand.Command;

namespace OfflineDimensionalBox;

[BepInPlugin(Id, "OfflineDimensionalBox", "1.0.2")]
[BepInProcess("Digimon World Next Order.exe")]
public sealed class Plugin : BasePlugin
{
    const string Id = "SeiyaDev.DWNO.OfflineDimensionalBox";
    static ManualLogSource log;
    static IntPtr offlinePanel, offlineMenu;
    static bool opening;
    static bool testOffline;

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    static extern IntPtr GetCommandLineW();
    static readonly GameObject[] hidden = new GameObject[3];

    public override void Load()
    {
        log = Log;
        // The embedded .NET host may not forward the game's launch arguments.
        string args = Marshal.PtrToStringUni(GetCommandLineW()) ?? "";
        testOffline = Array.Exists(args.Split(' '), arg =>
            string.Equals(arg.Trim('"'), "-OfflineDimensionalBox", StringComparison.OrdinalIgnoreCase));
        if (testOffline) log.LogInfo("Offline test enabled for this launch only.");
        Harmony.CreateAndPatchAll(typeof(Plugin), Id);
        log.LogInfo("Dimensional Box offline support ready.");
    }

    // Use the Steam interface already initialized by the game.
    [DllImport("steam_api64.dll", CallingConvention = CallingConvention.Cdecl)]
    static extern IntPtr SteamAPI_SteamUser_v021();

    [DllImport("steam_api64.dll", CallingConvention = CallingConvention.Cdecl)]
    [return: MarshalAs(UnmanagedType.I1)]
    static extern bool SteamAPI_ISteamUser_BLoggedOn(IntPtr user);

    static bool Offline()
    {
        try
        {
            if (!SteamManager.Initialized) return true;
            var user = SteamAPI_SteamUser_v021();
            return user != IntPtr.Zero && !SteamAPI_ISteamUser_BLoggedOn(user);
        }
        catch (Exception ex)
        {
            log.LogWarning("Steam status unavailable, using original menu. " + ex.Message);
            return false;
        }
    }

    static void Restore()
    {
        offlinePanel = offlineMenu = IntPtr.Zero;
        opening = false;
        for (int i = 0; i < hidden.Length; i++)
        {
            var obj = hidden[i];
            hidden[i] = null;
            if (obj != null) obj.SetActive(true);
        }
    }

    // The native Update inlines stateOpen_SignInStart, including its fade.
    // Only intercept the initial request, never battle or ranking sign-ins.
    [HarmonyPatch(typeof(Panel), "startSignIn"), HarmonyPrefix]
    static bool SignIn(Panel __instance, ref bool __result)
    {
        if (__instance.CurrentState != State.Open_SignInStart) return true;
        Restore();
        if (!testOffline && !Offline()) return true;
        offlinePanel = __instance.Pointer;
        opening = true;
        __result = false;
        return false;
    }

    [HarmonyPatch(typeof(Panel), "Update"), HarmonyPostfix]
    static void AfterUpdate(Panel __instance)
    {
        if (offlinePanel == IntPtr.Zero || offlinePanel != __instance.Pointer) return;
        if (opening)
        {
            // Hold the panel in its final setup state until all assets are ready.
            __instance.CurrentState = State.Open_Final;
            return;
        }
        if (__instance.CurrentState == State.Close_FadeOutWait ||
            __instance.CurrentState == State.None) Restore();
    }

    [HarmonyPatch(typeof(Panel), "stateOpen_Final"), HarmonyPrefix]
    static bool Finish(Panel __instance)
    {
        if (__instance.Pointer != offlinePanel) return true;
        if (__instance.m_isExecLoadAndSetup) return false;
        MainGameManager.m_instance.MessageManager.Get00().SetButtonAction();
        opening = false;
        // Use the same date and update order as stateOpen_Final.
        try
        {
            var box = __instance.Function;
            var date = Il2CppSystem.DateTime.Now.Date;
            box.OpenDate = date;
            if (box.UpdatePrizeExchangeTableIndex())
            {
                if (!box.UpdateDailyQuestOder())
                    log.LogWarning("Game declined the daily quest update.");
                log.LogInfo($"Local date {date.Year:D4}-{date.Month:D2}-{date.Day:D2}, prize table index {StorageData.m_IjigenBoxData.PrizeExchange.TableIndex}.");
            }
            else
                log.LogWarning("Game rejected the local date. Keeping the current prize table.");
        }
        catch (Exception ex)
        {
            log.LogWarning("Offline Dimensional Box update failed. " + ex.Message);
        }
        __instance.m_lastCommand = Command.Present;
        __instance.CurrentState = State.TopMenu_Start;
        log.LogInfo("Offline Dimensional Box: Present and Prize Exchange.");
        return false;
    }

    [HarmonyPatch(typeof(Panel), "stateTopMenu_Start"), HarmonyPostfix]
    static void ShowLocalCommands(Panel __instance)
    {
        if (__instance.Pointer != offlinePanel || __instance.CurrentState != State.TopMenu_IconDispWait) return;
        var menu = __instance.Top2d.Command;
        offlineMenu = menu.Pointer;
        var objects = menu.CommandObj;
        for (int i = 0; i < hidden.Length; i++)
        {
            var obj = objects[(int)Command.BattleRanking + i];
            if (obj == null || !obj.activeSelf) continue;
            hidden[i] = obj;
            obj.SetActive(false);
        }
    }

    [HarmonyPatch(typeof(Panel), "OnTriggerPointEnter_TopMenu"), HarmonyPrefix]
    static bool Hover(Panel __instance, int __0) =>
        __instance.Pointer != offlinePanel || (uint)__0 <= (uint)Command.PrizeExchange;

    [HarmonyPatch(typeof(Menu), "changeCursor"), HarmonyPrefix]
    static void Wrap(Menu __instance, ref Command __0)
    {
        if (__instance.Pointer != offlineMenu) return;
        if (__0 == Command.BattleStart) __0 = Command.PrizeExchange;
        else if (__0 >= Command.BattleRanking) __0 = Command.Present;
    }
}



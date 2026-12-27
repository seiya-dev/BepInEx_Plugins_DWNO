using System;
using System.IO;
using BepInEx.Configuration;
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

[BepInPlugin(Id, "OfflineDimensionalBox", "1.0.5")]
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
    const int HiddenCommandCount = 3;
    static readonly GameObject[] hidden = new GameObject[HiddenCommandCount * 2];

    public override void Load()
    {
        log = Log;
        try
        {
            var file = new ConfigFile(Path.Combine(Paths.ConfigPath, "OfflineDimensionalBox.cfg"), false);
            int seconds = file.Bind("Network", "TimeoutSeconds", DefaultTimeoutSeconds,
                "Seconds to wait per connection step before opening offline. Use a positive integer and restart the game.").Value;
            if (seconds > 0) timeoutSeconds = seconds;
            else log.LogWarning($"Invalid TimeoutSeconds. Using {DefaultTimeoutSeconds} seconds.");
            file.Save();
        }
        catch (Exception ex)
        {
            log.LogWarning($"Could not load or save OfflineDimensionalBox.cfg. Using {timeoutSeconds} seconds. " + ex.Message);
        }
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

    // Only watch initial network requests. Never time out prompts, asset loading,
    // battle sign-ins or an explicit ranking request from the top menu.
    const int DefaultTimeoutSeconds = 10;
    static int timeoutSeconds = DefaultTimeoutSeconds;
    static IntPtr waitingPanel;
    static State waitingState;
    static long waitingSince;

    static bool TimedOut(IntPtr panel, State state, long now)
    {
        if (state is not (State.Open_SignInWait or State.Open_UserProfileGetWait
            or State.Open_TusDataDownloadWait or State.Open_RankingGetWait))
        {
            if (waitingPanel == panel) waitingPanel = IntPtr.Zero;
            return false;
        }
        if (waitingPanel != panel || waitingState != state)
        {
            waitingPanel = panel;
            waitingState = state;
            waitingSince = now;
            return false;
        }
        return now - waitingSince >= timeoutSeconds * 1000L;
    }

    static void Restore()
    {
        waitingPanel = offlinePanel = offlineMenu = IntPtr.Zero;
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

    // Error marks the command complete. Let the game's Update advance it to Failed.
    static void FailPendingOwnRank(Panel panel)
    {
        try
        {
            var rank = panel.Function?.SteamRanking;
            if (rank == null || rank.m_currState != SteamRankingData.State.CommandWait ||
                rank.m_reserveCommand != SteamRankingData.Command.OwnRankGet || rank.m_isCommandEnd)
                return;

            rank.Error();
            log.LogInfo("Reported the timed-out own-rank request to SteamRankingData.Error().");
        }
        catch (Exception ex)
        {
            log.LogWarning("Could not end the own-rank request. " + ex.Message);
        }
    }

    // A busy Steam request can reject the next open immediately, skipping
    // the wait state. Never intercept a close from a menu, prompt or battle.
    static bool RejectedOnOpen(State from, State to) =>
        (to is State.Close_Start or State.Open_NetworkErrorMessageStart) &&
        (from is State.Open_SignInStart or State.Open_SignInWait
            or State.Open_UserProfileGetStart or State.Open_UserProfileGetWait
            or State.Open_TusDataDownloadStart or State.Open_TusDataDownloadWait
            or State.Open_RankingGetStart or State.Open_RankingGetWait);

    [HarmonyPatch(typeof(Panel), "Update"), HarmonyPrefix]
    static void BeforeUpdate(Panel __instance, out State __state)
    {
        __state = __instance.CurrentState;
    }

    [HarmonyPatch(typeof(Panel), "Update"), HarmonyPostfix]
    static void AfterUpdate(Panel __instance, State __state)
    {
        var state = __instance.CurrentState;
        if (offlinePanel == IntPtr.Zero)
        {
            if (RejectedOnOpen(__state, state))
                log.LogWarning($"Dimensional Box request failed in {__state}. Opening offline.");
            else if (TimedOut(__instance.Pointer, state, Environment.TickCount64))
            {
                log.LogWarning($"Dimensional Box timed out in {state} after {timeoutSeconds}s. Opening offline.");
                if (state == State.Open_RankingGetWait) FailPendingOwnRank(__instance);
            }
            else
                return;

            waitingPanel = IntPtr.Zero;
            offlinePanel = __instance.Pointer;
            opening = true;
        }
        if (offlinePanel != __instance.Pointer) return;
        if (opening)
        {
            if (state != State.Open_Final)
            {
                // Dismiss Connecting once, before waiting for the local assets.
                MainGameManager.m_instance.MessageManager.Get00().SetButtonAction();
                __instance.CurrentState = State.Open_Final;
            }
            return;
        }
        if (state is State.Close_FadeOutWait or State.Close_End or State.None) Restore();
    }

    [HarmonyPatch(typeof(Panel), "stateOpen_Final"), HarmonyPrefix]
    static bool Finish(Panel __instance)
    {
        if (__instance.Pointer != offlinePanel) return true;
        if (__instance.m_isExecLoadAndSetup) return false;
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
        for (int i = 0; i < HiddenCommandCount; i++)
        {
            Hide(objects[(int)Command.BattleRanking + i], i);
            // The connector images are siblings of the buttons in dimension_top.
            var line = menu.transform.Find($"Anim/Line/Line{i + 3}");
            if (line != null) Hide(line.gameObject, i + HiddenCommandCount);
        }
    }

    static void Hide(GameObject obj, int index)
    {
        if (obj == null || !obj.activeSelf) return;
        hidden[index] = obj;
        obj.SetActive(false);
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



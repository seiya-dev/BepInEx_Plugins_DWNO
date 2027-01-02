using System;
using BepInEx;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Button = PadManager.BUTTON;
using Objects = Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<UnityEngine.GameObject>;
using Object = UnityEngine.Object;
using Status = uDigiviceTamerPanelStatus;
using Tamer = uDigiviceTamerPanel;

namespace GameProgress;

[BepInPlugin("SeiyaDev.DWNO.GameProgress", "GameProgress", "1.0.0")]
[BepInProcess("Digimon World Next Order.exe")]
public sealed class Plugin : BasePlugin
{
    internal static BepInEx.Logging.ManualLogSource Logger;
    const int ProgressIndex = 2;
    const string CommandName = "GameProgress";
    static ProgressView view;

    public override void Load()
    {
        Logger = Log;
        Harmony.CreateAndPatchAll(typeof(Plugin));
    }

    static void SetCommandLabel(GameObject command, GameObject source)
    {
        var text = command.transform.Find("Text").GetComponent<Text>();
        var loc = text.GetComponent<TextLocalize>();
        if (loc) loc.enabled = false;
        var original = source.transform.Find("Text").GetComponent<Text>();
        text.font = original.font;
        text.text = Loc.GameProgress;
        var scale = original.rectTransform.localScale;
        scale.x = Mathf.Min(scale.x, 138f / Mathf.Max(1f, text.preferredWidth));
        text.rectTransform.localScale = scale;
    }

    [HarmonyPatch(typeof(Status), "enablePanel"), HarmonyPostfix]
    static void Setup(Status __instance, bool __0)
    {
        var s = __instance;
        if (view != null && (!view.Owner || view.Owner == s))
        {
            view.Close();
            view = null;
        }
        if (!__0) return;

        GameObject copy = null;
        try
        {
            var commands = s.m_CommandObj;
            var cursor = s.m_KeyCursorController;
            if (commands == null || cursor == null) return;
            if (commands.Length == 3 && commands[2] && commands[2].name == CommandName)
            {
                SetCommandLabel(commands[2], commands[1]);
                cursor.m_DataMax = commands.Length;
                return;
            }
            if (commands.Length != ProgressIndex || cursor.m_DataMax != 2) return;
            var source = commands[1].transform;
            var parent = source.parent;
            var slot = parent.Find("Item_Set");
            var line = parent.Find("Line/Line3");
            if (!slot || !line || !s.transform.Find("Anim/Status/Play_Time")) return;

            // Reuse Skill_Get so both its sizing and the pointer hit area match the live UI.
            copy = Object.Instantiate(source.gameObject, parent, false);
            copy.name = CommandName;
            copy.transform.SetSiblingIndex(source.GetSiblingIndex() + 1);
            copy.transform.localPosition = slot.localPosition;
            copy.transform.localScale = Vector3.one * s.m_CommandMinScale;
            SetCommandLabel(copy, source.gameObject);
            var trigger = copy.GetComponentInChildren<EventTrigger>(true);
            trigger.triggers.Clear();
            var enter = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
            enter.callback.AddListener((Action<BaseEventData>)(_ =>
            {
                if (s && s.isActiveAndEnabled && s.m_KeyCursorController.GetActive())
                    s.OnTriggerPointEnter(ProgressIndex);
            }));
            trigger.triggers.Add(enter);
            var expanded = new Objects(3);
            expanded[0] = commands[0];
            expanded[1] = commands[1];
            expanded[2] = copy;
            copy.SetActive(true);
            line.gameObject.SetActive(true);
            s.m_CommandObj = expanded;
            cursor.m_DataMax = expanded.Length;
#if DEBUG_LOGS
            Logger.LogInfo("Tamer menu ready, 3 commands.");
#endif
        }
        catch (Exception ex)
        {
            if (copy && s.m_CommandObj.Length == 2) Object.Destroy(copy);
            Logger.LogError(ex);
        }
    }

    [HarmonyPatch(typeof(Status), "OnTriggerPointEnter"), HarmonyPrefix]
    static bool AllowHover(Status __instance) => view == null || view.Owner != __instance;

    // The original confirm handler indexes a fixed two-state array. Never let it see index 2.
    [HarmonyPatch(typeof(Tamer), "CheckInputKey"), HarmonyPrefix]
    static bool Input(Tamer __instance)
    {
        var s = __instance.m_status;
        if (__instance.m_CurrentState != Tamer.State.Status || !s) return true;
        try
        {
            if (view != null && view.Owner == s)
            {
                if (PadManager.IsTrigger(Button.bCANCEL))
                {
                    view.Close();
                    view = null;
                    CriSoundManager.PlayCommonSe("S_002");
                }
                else
                {
                    int page = Axis(Button.bL, Button.bR);
                    int detail = page == 0 ? Axis(Button.dUp | Button.slUp, Button.dDown | Button.slDown) : 0;
                    if (view.Move(page, detail)) CriSoundManager.PlayCommonSe("S_005");
                }
                return false;
            }

            var cursor = s.m_KeyCursorController;
            if (cursor == null || cursor.GetDataIndex() != ProgressIndex || s.m_CommandObj.Length != 3 ||
                s.m_CommandObj[ProgressIndex].name != CommandName)
                return true;
            if (!PadManager.IsTrigger(Button.bOK)) return true;
            if (!cursor.GetActive()) return false;
            view = new ProgressView(__instance);
            view.Open();
            CriSoundManager.PlayCommonSe("S_001");
        }
        catch (Exception ex)
        {
            Logger.LogError(ex);
            view?.Close();
            view = null;
        }
        return false;
    }

    static int Axis(Button prev, Button next) =>
        PadManager.IsTrigger(prev) ? -1 : PadManager.IsTrigger(next) ? 1 : 0;

    [HarmonyPatch(typeof(Tamer), "enablePanel"), HarmonyPrefix]
    static void OnExit(Tamer __instance, bool __0)
    {
        if (__0 || view == null || view.Owner != __instance.m_status) return;
        view.Close();
        view = null;
    }
}

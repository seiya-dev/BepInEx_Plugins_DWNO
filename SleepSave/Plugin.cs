using System;
using System.IO;
using BepInEx;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using Objects = Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<UnityEngine.GameObject>;

namespace SleepSave;

[BepInPlugin(Id, "SleepSave", "1.0.0")]
[BepInProcess("Digimon World Next Order.exe")]
public sealed class Plugin : BasePlugin
{
    const string Id = "SeiyaDev.DWNO.SleepSave";
    const string Slot = "Sleep + Save";
    const int ExtraSlot = 3;
    static ManualLogSource log;
    public override void Load()
    {
        log = Log;
        Harmony.CreateAndPatchAll(typeof(Plugin), Id);
        log.LogInfo("SleepSave loaded");
    }

    static string FileName()
    {
        var path = AppMainScript.m_instance.GetSaveFilePath(0);
        if (!Path.IsPathFullyQualified(path) ||
            !string.Equals(Path.GetFileName(path), "SaveData00.byte", StringComparison.OrdinalIgnoreCase))
            throw new IOException("Unexpected game save path: " + path);
        return Path.Combine(Path.GetDirectoryName(path), "SleepSave.byte");
    }

    // Only the confirmed load is redirected. Keep the last manual slot intact.
    static bool loadRequested;
    [HarmonyPatch(typeof(StorageData), "SetSaveSlot"), HarmonyPrefix]
    static bool SelectSlot(int __0)
    {
        loadRequested = __0 == ExtraSlot;
        return !loadRequested;
    }

    [HarmonyPatch(typeof(StorageData), "OpenLoadGameMenu"), HarmonyPrefix]
    static void Redirect(out UnitySaveData __state)
    {
        __state = null;
        if (!loadRequested) return;
        loadRequested = false;
        __state = StorageData.unitySaveData;
        StorageData.m_unitySaveData = new UnitySaveData { SaveDataFileName = FileName() };
        log.LogInfo("Loading SleepSave");
    }

    [HarmonyPatch(typeof(StorageData), "OpenLoadGameMenu"), HarmonyPostfix]
    static void Restore(UnitySaveData __state)
    {
        if (__state != null) StorageData.m_unitySaveData = __state;
    }

    [HarmonyPatch(typeof(StorageData), "IsExistGameData", new Type[0]), HarmonyPostfix]
    static void HasData(ref bool __result)
    {
        if (!__result && AppMainScript.m_instance)
            try { __result = File.Exists(FileName()); } catch (IOException) { }
    }

    static void MoveY(GameObject obj, float y)
    {
        var rect = obj.GetComponent<RectTransform>();
        rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, y);
    }

    static void Hover(GameObject obj, Action action)
    {
        var trigger = obj.GetComponentInChildren<EventTrigger>(true);
        if (!trigger) return;
        trigger.triggers.Clear();
        var entry = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
        entry.callback.AddListener((Action<BaseEventData>)(_ => action()));
        trigger.triggers.Add(entry);
    }

    [HarmonyPatch(typeof(uSavePanel), "InitializeLoad"), HarmonyPrefix]
    static void AddSlot(uSavePanel __instance)
    {
        loadRequested = false;
        var cmd = __instance.m_uLoadPanelCommand;
        if (!cmd || !cmd.m_optionItemRoot) return;
        var rows = cmd.m_optionItemRoot.GetComponentsInChildren<uSavePanelItemBase>(true);
        if (rows.Length != ExtraSlot) return;
        GameObject copy = null;
        try
        {
            log.LogInfo("Load menu file: " + FileName());
            var last = rows[2].gameObject;
            copy = Object.Instantiate(last, last.transform.parent, false);
            copy.name = Id;
            // The cloned card is 03. Reuse its leading zero for the units digit.
            foreach (var tr in copy.GetComponentsInChildren<Transform>(true))
            {
                if (tr.name != "Slot_No") continue;
                var digits = tr.GetComponentsInChildren<Image>(true);
                if (digits.Length == 2 && digits[0].sprite && digits[0].sprite.name == "ui_load_number_0")
                {
                    digits[1].sprite = digits[0].sprite;
                    tr.gameObject.SetActive(true);
                }
                else
                {
                    tr.gameObject.SetActive(false);
                    log.LogWarning("Unexpected slot number layout. Hiding the duplicate 03.");
                }
                break;
            }
            Hover(copy, () => cmd.SetCursor(ExtraSlot));
            for (int i = 0; i < 3; i++) MoveY(rows[i].gameObject, 20 - 100*i);
            MoveY(copy, -280);
            copy.SetActive(true);
        }
        catch (Exception ex)
        {
            if (copy) { copy.transform.SetParent(null); Object.Destroy(copy); }
            log.LogError(ex);
        }
    }

    [HarmonyPatch(typeof(uSavePanel), "InitializeLoad"), HarmonyPostfix]
    static void Bind(uSavePanel __instance)
    {
        var rows = __instance.m_uLoadPanelCommand?.m_items;
        if (rows?.Length == 4 && rows[3].name == Id)
        {
            rows[3].m_saveData.m_saveDataFileName = FileName();
            log.LogInfo("SleepSave registered as load slot 4");
        }
    }

    [HarmonyPatch(typeof(uSavePanel), "InitializeSave"), HarmonyPrefix]
    static void Manual(uSavePanel __instance)
    {
        loadRequested = false;
        var rows = __instance.m_uLoadPanelCommand?.m_optionItemRoot?.GetComponentsInChildren<uSavePanelItemBase>(true);
        if (rows?.Length != 4 || rows[3].name != Id) return;
        var copy = rows[3].gameObject;
        copy.SetActive(false);
        copy.transform.SetParent(null);
        Object.Destroy(copy);
        for (int i = 0; i < 3; i++) MoveY(rows[i].gameObject, -130*i);
    }

    [HarmonyPatch(typeof(uSavePanelItemSaveItem), "Load"), HarmonyPrefix]
    static void ReadPreview(uSavePanelItemSaveItem __instance)
    {
        if (__instance.name == Id) __instance.m_saveData.m_saveDataFileName = FileName();
    }

    // LanguageSwitcher replaces the tables when changing languages in-game.
    static IntPtr tableId;
    static int languageCode;
    static string careChoice, campChoice;

    static string LocalizedSlot(bool camp)
    {
        var tables = Language.m_language;
        if (tables == null) return Slot;
        int code = (int)Language.systemLaungage;
        if (tables.Pointer != tableId || code != languageCode || careChoice == null)
        {
            if (!tables.ContainsKey("lang_common")) return Slot;
            string save = Language.GetString("digi_top_command_7");
            string sleep = Language.GetString("care_cmd_1");
            string tent = Language.GetString("camp_ui_3");
            if (!Valid(save) || !Valid(sleep) || !Valid(tent)) return Slot;
            careChoice = sleep + " + " + save;
            campChoice = tent + " + " + save;
            tableId = tables.Pointer;
            languageCode = code;
        }
        return camp ? campChoice : careChoice;
    }

    static bool Valid(string value) => !string.IsNullOrWhiteSpace(value) && value != Language.error_mes;

    static void SetLabel(Text text)
    {
        var loc = text.GetComponent<TextLocalize>();
        if (loc) loc.enabled = false;
        var adjust = text.GetComponent<CharacterWidthAdjustment>();
        if (adjust) adjust.enabled = false;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;
    }

    static void MatchSleep(Text source, Text target, bool camp)
    {
        if (!source || !target) return;
        if (target.font != source.font) target.font = source.font;
        if (target.fontSize != source.fontSize) target.fontSize = source.fontSize;
        if (target.fontStyle != source.fontStyle) target.fontStyle = source.fontStyle;
        string choice = LocalizedSlot(camp);
        if (target.text != choice) target.text = choice;
        if (target.color != source.color) target.color = source.color;
        var scale = source.transform.localScale;
        float maxWidth = camp ? 136f : CareLabelWidth;
        scale.x = Mathf.Min(scale.y, maxWidth / Mathf.Max(1f, target.preferredWidth));
        if (target.transform.localScale != scale) target.transform.localScale = scale;
    }

    // Keep native command IDs for hover, captions and confirmation.
    // Swapping Camp and SleepSave is its own inverse.
    static int SwapLastRows(int index) => index switch { 2 => 3, 3 => 2, _ => index };

    // Keep the text at its native height. Resize only the frames and the cursor.
    static void Layout(bool compact)
    {
        float top = compact ? 90 : 84;
        float step = compact ? 42 : 56;
        float ratio = step / 56f;
        for (int i = 0; i <= extraIndex; i++)
        {
            var row = i == extraIndex ? button : nativeChoices[i];
            var label = i == extraIndex ? caption : care.m_choiceText[i];
            float y = top - step * (compact ? SwapLastRows(i) : i);
            MoveY(row, y);
            MoveY(label.gameObject, y + (i == 0 ? 0 : 1));
            var frame = row.GetComponent<RectTransform>();
            frame.sizeDelta = new Vector2(frame.sizeDelta.x, 68f * ratio);
        }
        var cursor = care.m_cursor.transform.Find("Cursor_Image");
        if (cursor)
        {
            var image = cursor.GetComponent<RectTransform>();
            image.sizeDelta = new Vector2(image.sizeDelta.x, 52f * ratio);
        }
        if (care.m_selectNo >= 0 && care.m_selectNo <= extraIndex)
            MoveY(care.m_cursor, top - step * (compact ? SwapLastRows(care.m_selectNo) : care.m_selectNo));
    }

    static GameObject Clone(GameObject source, float dy)
    {
        var parent = source.transform.parent;
        var existing = parent.Find(Id);
        var obj = existing ? existing.gameObject : Object.Instantiate(source, parent, false);
        obj.name = Id;
        MoveY(obj, source.GetComponent<RectTransform>().anchoredPosition.y + dy);
        obj.SetActive(true);
        return obj;
    }

    static uCarePanelCommand care;
    const float CareLabelWidth = 110f;
    static Objects nativeChoices;
    static GameObject button;
    static Text caption;
    static int extraIndex;
    static uCarePanelCommand pendingCareChoice;

    // A fresh Care session must not inherit a previous sleep request.
    [HarmonyPatch(typeof(uCarePanel), "enablePanel"), HarmonyPrefix]
    static void ClearPendingChoice() => pendingCareChoice = null;

    // The education menu reuses the Care prefab and changes its commands
    // after calling the base enablePanel. Never modify that menu.
    static bool HasSleep(uCarePanelCommand cmd)
    {
        if (cmd.m_selectMax < 2 || cmd.m_choice == null || cmd.m_choice.Length < 2 ||
            cmd.m_choiceText == null || cmd.m_choiceText.Length < 2) return false;
        var sleep = cmd.m_choice[1];
        var label = cmd.m_choiceText[1];
        if (!sleep || !sleep.activeSelf || sleep.name != "Sleep" ||
            !label || !label.enabled || !label.gameObject.activeSelf || label.name != "Sleep" ||
            string.IsNullOrWhiteSpace(label.text)) return false;
        var manager = MainGameManager.m_instance;
        return manager != null && !AppInfo.IsExDungeonMap((AppInfo.MAP)manager.mapNo);
    }

    [HarmonyPatch(typeof(uCarePanelCommand), "enablePanel"), HarmonyPrefix]
    static void ResetChoices(uCarePanelCommand __instance)
    {
        if (!care || care != __instance || nativeChoices == null) return;
        if (extraIndex == 3) Layout(false);
        care.m_choice = nativeChoices;
        if (care.m_selectNo == extraIndex) care.m_selectNo = 1;
        care.m_selectMax = Math.Min(extraIndex, care.m_selectMax);
        button.SetActive(false);
        caption.gameObject.SetActive(false);
        nativeChoices = null;
    }

    [HarmonyPatch(typeof(uCarePanelCommand), "enablePanel"), HarmonyPostfix]
    static void CareMenu(uCarePanelCommand __instance, bool __0)
    {
        if (!__0 || __instance.TryCast<uEducationPanelCommand>() != null) return;
        var cmd = __instance;
        bool restore = pendingCareChoice == cmd;
        pendingCareChoice = null;
        int n = cmd.m_selectMax;
        if (cmd.m_choice?.Length != 3 || cmd.m_choiceText?.Length != 3 ||
            n < 2 || n > 3 || !HasSleep(cmd)) return;
        try
        {
            var sleep = cmd.m_choice[1];
            var text = cmd.m_choiceText[1];
            var expected = Language.GetString("care_cmd_1");
            if (Valid(expected) && text.text.Trim() != expected.Trim()) return;
            float dy = -56*(n-1);
            button = Clone(sleep, dy);
            // Care draws all button backgrounds before the shared Cursor and Text.
            button.transform.SetSiblingIndex(cmd.m_choice[2].transform.GetSiblingIndex() + 1);
            caption = Clone(text.gameObject, dy).GetComponent<Text>();
            SetLabel(caption);
            MatchSleep(text, caption, camp: false);
            Hover(button, () => cmd.SetSelectCommand(n, false));
            var choices = new Objects(n+1);
            for (int i=0; i<n; i++) choices[i] = cmd.m_choice[i];
            choices[n] = button;
            care = cmd;
            extraIndex = n;
            nativeChoices = cmd.m_choice;
            cmd.m_choice = choices;
            cmd.m_selectMax = n+1;
            if (restore)
            {
                cmd.SetSelectCommand(n, true);
                cmd.m_selectNo = n;
            }
            Layout(n == 3);
        }
        catch (Exception ex) { log.LogError(ex); }
    }

    // Only the native Update loop requests relative moves. Pointer events
    // and menu initialization select an absolute command ID.
    static bool navigating;

    [HarmonyPatch(typeof(uCarePanelCommand), "Update"), HarmonyPrefix]
    static void BeginNavigation(uCarePanelCommand __instance)
    {
        if (nativeChoices != null && care == __instance &&
            (care.m_selectMax != extraIndex + 1 || !HasSleep(__instance)))
        {
            bool move = care.m_selectNo == extraIndex || care.m_selectNo == 1;
            ResetChoices(__instance);
            if (move) __instance.SetSelectCommand(0, false);
        }
        navigating = nativeChoices != null && extraIndex == 3 && care == __instance;
    }

    [HarmonyPatch(typeof(uCarePanelCommand), "SetSelectCommand"), HarmonyPrefix]
    static void Navigate(uCarePanelCommand __instance, ref int __0)
    {
        if (!navigating || care != __instance) return;
        int current = __instance.m_selectNo;
        if ((uint)current >= 4 || (uint)__0 >= 4) return;
        int delta = (__0 - current + 4) % 4;
        if (delta == 1 || delta == 3)
            __0 = SwapLastRows((SwapLastRows(current) + delta) % 4);
    }

    [HarmonyPatch(typeof(uCarePanelCommand), "Update"), HarmonyPostfix]
    static void RefreshCare(uCarePanelCommand __instance)
    {
        navigating = false;
        if (nativeChoices != null && care == __instance && caption && caption.isActiveAndEnabled)
            MatchSleep(care.m_choiceText[1], caption, camp: false);
    }

    // Run the game's own Sleep command, including all restrictions and refusals.
    [HarmonyPatch(typeof(uCarePanel), "DecisionCommand"), HarmonyPrefix]
    static void Decide(uCarePanel __instance, out bool __state)
    {
        var cmd = __instance.m_commandPanel;
        __state = nativeChoices != null && care == cmd && cmd.m_selectNo == extraIndex;
        if (PadManager.IsTrigger((PadManager.BUTTON)0x80))
        {
            pendingCareChoice = __state ? cmd : null;
            phase = __state ? Phase.Selected : Phase.Idle;
        }
        if (__state) cmd.m_selectNo = 1;
    }

    [HarmonyPatch(typeof(uCarePanel), "DecisionCommand"), HarmonyPostfix]
    static void AfterDecision(bool __state)
    {
        if (__state && nativeChoices != null && care) care.m_selectNo = extraIndex;
    }

    static CampCommandPanel campPanel;
    static SimpleCursor campCursor;
    static Text campSource, campLabel;
    [HarmonyPatch(typeof(CampCommandPanel), "Update"), HarmonyPostfix]
    static void RefreshCamp(CampCommandPanel __instance)
    {
        if (campLabel && campLabel.isActiveAndEnabled && campCursor?.Pointer == __instance.m_cusror?.Pointer)
            MatchSleep(campSource, campLabel, camp: true);
    }
    [HarmonyPatch(typeof(CampCommandPanel), "enablePanel"), HarmonyPostfix]
    static void CampMenu(CampCommandPanel __instance, bool __0)
    {
        if (!__0 || __instance.m_commands?.Length != 4) return;
        try
        {
            var cursor = __instance.m_cusror;
            var sleep = __instance.m_commands[3];
            var copy = Clone(sleep, -60);
            campSource = sleep.GetComponentInChildren<Text>(true);
            campLabel = copy.GetComponentInChildren<Text>(true);
            SetLabel(campLabel);
            MatchSleep(campSource, campLabel, camp: true);
            Hover(copy, () => __instance.OnPointerEnter(4));
            var entries = new Objects(5);
            for (int i=0; i<4; i++) entries[i] = __instance.m_commands[i];
            entries[4] = copy;
            cursor.m_commandObjects = entries;
            cursor.m_selectMax[1] = 5;
            campPanel = __instance;
            campCursor = cursor;
        }
        catch (Exception ex) { log.LogError(ex); }
    }

    [HarmonyPatch(typeof(SimpleCursor), "Update"), HarmonyPostfix]
    static void CampDecision(SimpleCursor __instance, ref int __result)
    {
        if (campCursor == null || __instance.Pointer != campCursor.Pointer || __result == -1) return;
        // Keep both sleep choices visible. Let the native command handle refusal.
        bool requested = __result == 4 && campPanel && campPanel.m_sleepCnt > 0;
        phase = requested ? Phase.Selected : Phase.Idle;
        if (__result == 4) __result = 3;
    }

    enum Phase { Idle, Selected, Accepted, Sleeping, Woke }
    static Phase phase;

    [HarmonyPatch(typeof(uCarePanel), "PutToSleep"), HarmonyPostfix]
    static void Accepted(uCarePanel __instance)
    {
        if (phase != Phase.Selected) return;
        phase = __instance.m_result == uCarePanel.Result.Sleep ? Phase.Accepted : Phase.Idle;
        if (phase == Phase.Accepted) pendingCareChoice = null;
    }

    [HarmonyPatch(typeof(MainGameSleep), "Activate"), HarmonyPostfix]
    static void StartSleep(MainGameSleep __instance)
    {
        phase = phase == Phase.Accepted && __instance.m_Mode == MainGameSleep.MODE.Normal
            ? Phase.Sleeping : Phase.Idle;
    }

    [HarmonyPatch(typeof(MainGameManager), "AdjustTime"), HarmonyPostfix]
    static void Slept()
    {
        if (phase == Phase.Sleeping) phase = Phase.Woke;
    }

    [HarmonyPatch(typeof(MainTitle), "CreateTitle"), HarmonyPrefix]
    static void Title() => phase = Phase.Idle;

    [HarmonyPatch(typeof(MainGameField), "_StepMain"), HarmonyPrefix]
    static void InField()
    {
        var before = phase;
        phase = Phase.Idle;
        if (before != Phase.Woke) return;
        try
        {
            if (StorageData.IsBusySaveLoad() || StorageData.IsSavePanelOpen)
                throw new IOException("Save menu is busy");
            var target = FileName();
            var temp = target + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                Il2CppStructArray<byte> bytes = null;
                if (StorageData._WriteGameData(out bytes) == 0 || bytes == null)
                    throw new IOException("Game returned empty save data");
                var writer = new UnitySaveData { SaveDataFileName = temp };
                if (!writer.Save(ref bytes) || new FileInfo(temp).Length == 0)
                    throw new IOException("Game could not write SleepSave");
                File.Move(temp, target, true);
                log.LogInfo("Saved " + target);
            }
            finally { if (File.Exists(temp)) File.Delete(temp); }
        }
        catch (Exception ex) { log.LogError("SleepSave failed: " + ex); }
    }
}


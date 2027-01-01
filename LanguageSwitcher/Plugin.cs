using System.Collections.Generic;
using System.IO;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Tables = Il2CppSystem.Collections.Generic.Dictionary<string, Csvb<Language.LanguageCSVB>>;
using Asset = AssetBundleManager.AssetData;
using System;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace LanguageSwitcher;

[BepInPlugin(Id, "LanguageSwitcher", "1.0.5")]
[BepInProcess("Digimon World Next Order.exe")]
public sealed class Plugin : BasePlugin
{
    const string Id = "SeiyaDev.DWNO.LanguageSwitcher";
    const string Row = "SeiyaDev_TextLanguage";

    static readonly (string Name, int Code)[] Languages = {
        ("English", 10), ("Japanese", 22), ("French", 14), ("German", 15),
        ("Italian", 21), ("Spanish", 34), ("Spanish (LA)", 42),
        ("Portuguese (BR)", 28), ("Korean", 23), ("Chinese (TW)", 41), ("Steam", -1)
    };

    // Each selection loads its own locale before Draw. These are the native
    // self-name keys in lang_common, indexed by the game's language code.
    static readonly Dictionary<int, (uint Key, string Label)> Labels = new()
    {
        [10] = (1257993295, "Text Language"),
        [22] = (4265995129, "表示言語"),
        [14] = (3072630501, "Langue du texte"),
        [15] = (315879527, "Textsprache"),
        [21] = (2394094715, "Lingua del testo"),
        [34] = (3004602705, "Idioma del texto"),
        [42] = (0, "Idioma del texto"),
        [28] = (3060161075, "Idioma do texto"),
        [23] = (549426691, "텍스트 언어"),
        [41] = (1105900815, "顯示語言")
    };
    static (uint Key, string Label) ActiveLabels =>
        Labels.TryGetValue((int)Language.systemLaungage, out var labels) ? labels : Labels[10];

    static string DisplayName()
    {
        int code = Languages[selected].Code;
        if (code == -1) return "Steam";
        // The Spanish key in the Latin American table explicitly says Spain.
        if (code == 42) return "Español (Latinoamérica)";
        if (Language.m_language != null && Language.m_language.ContainsKey("lang_common"))
        {
            string value = Language.GetString(Labels[code].Key);
            if (!string.IsNullOrEmpty(value) && value != Language.error_mes) return value;
        }
        return Languages[selected].Name;
    }

    static ConfigEntry<string> preference;
    static ManualLogSource logger;
    static int current, selected;
    public override void Load()
    {
        logger = Log;
        var path = Path.Combine(Paths.ConfigPath, "LanguageSwitcher.cfg");
        var old = Path.Combine(Paths.ConfigPath, Id + ".cfg");
        if (!File.Exists(path) && File.Exists(old)) File.Move(old, path);
        var config = new ConfigFile(path, false, new BepInPlugin(Id, "LanguageSwitcher", "1.0.5"));
        preference = config.Bind("Interface", "TextLanguage", "Steam",
            "Text language selected in Options. Steam follows the client.");
        int index = Array.FindIndex(Languages, l => l.Name == preference.Value);
        if (index >= 0 && Languages[index].Code >= 0)
            Language.m_systemLangage = Languages[index].Code;
        Harmony.CreateAndPatchAll(typeof(Plugin), Id);
        Log.LogInfo($"Text language: {preference.Value}");
    }

    // Initialize scans this hierarchy and registers rows for pointer and pad navigation.
    [HarmonyPatch(typeof(uOptionPanelCommand), "Initialize")]
    [HarmonyPrefix]
    static void AddRow(uOptionPanelCommand __instance)
    {
        GameObject copy = null;
        try
        {
            var panel = __instance.OptionPanel;
            for (var node = __instance.transform; !panel && node; node = node.parent)
                panel = node.GetComponent<uOptionPanel>();
            if (!panel) return;
            if (!panel.m_IsTitle)
            {
                // Check ownership if the title flag is not set yet.
                var title = UnityEngine.Object.FindObjectOfType<MainTitle>();
                if (!title || title.m_optionPanel != panel) return;
            }

            var root = __instance.m_optionItemRoot;
            if (!root || root.Find(Row)) return;
            var voice = root.GetComponentInChildren<uOptionPanelItemVoiceLanguage>(true);
            if (!voice) return;
            var template = root.GetComponentInChildren<uOptionPanelItemCameraH>(true);
            if (!template) { logger.LogWarning("No toggle template in Options."); return; }
            var parent = template.transform.parent;
            copy = UnityEngine.Object.Instantiate(template.gameObject, parent, false);
            copy.name = Row;
            var item = copy.GetComponent<uOptionPanelItemCameraH>();
            if (!item || !item.m_cameraType || !copy.transform.Find("Head/Text").GetComponent<Text>())
                throw new InvalidOperationException("Missing option labels");
            copy.transform.SetSiblingIndex(voice.transform.GetSiblingIndex() + 1);
            var layout = parent.GetComponent<VerticalLayoutGroup>();
            int count = parent.GetComponentsInChildren<uOptionPanelItemBase>(true).Length;
            if (layout && count == 8)
            {
                layout.spacing = 57f;
                layout.padding.top = -17;
            }
            copy.SetActive(true);
            ReadChoice(item);
            logger.LogInfo($"Text Language added to Options ({count} rows).");
        }
        catch (Exception ex)
        {
            if (copy) { copy.SetActive(false); copy.transform.SetParent(null, false); UnityEngine.Object.Destroy(copy); }
            logger.LogError(ex);
        }
    }

    static bool IsRow(uOptionPanelItemBase item) => item.gameObject.name == Row;
    static void ReadChoice(uOptionPanelItemCameraH item)
    {
        current = Array.FindIndex(Languages, l => l.Code == (int)Language.systemLaungage);
        selected = Array.FindIndex(Languages, l => l.Name == preference.Value);
        if (selected < 0 || Languages[selected].Code == -1) selected = current;
        if (selected < 0) selected = 0;
        Draw(item);
    }
    static void Draw(uOptionPanelItemCameraH item)
    {
        var title = item.transform.Find("Head/Text").GetComponent<Text>();
        title.text = ActiveLabels.Label;
        item.m_cameraType.text = DisplayName();
        AutoFit(title.GetComponent<TextLocalize>());
        AutoFit(item.m_cameraType.GetComponent<TextLocalize>());
        if (item.m_caption && item.m_command != null && item.m_command.m_KeyCursorController != null &&
            item.m_command.m_KeyCursorController.GetDataIndex() == item.m_IndexId)
            item.m_caption.ChangeCaption(item.captionKind);
    }

    // Respect each prefab's own sizing policy. TextShrink compares the
    // rendered width to its RectTransform and restores the original scale
    // when the new translation fits.
    static void AutoFit(TextLocalize loc)
    {
        if (!loc || !loc.m_adjustment || !loc.m_textComponent) return;
        var text = loc.m_textComponent;
        if (!text.rectTransform || text.rectTransform.rect.width <= 0f) return;
        loc.TextShrink();
    }

    [HarmonyPatch(typeof(uOptionPanelCommand), "enablePanel")]
    [HarmonyPostfix]
    static void FitPanel(uOptionPanelCommand __instance, bool __0)
    {
        // enablePanel selects the first item before Unity lays out the extra row.
        // The shared cursor ignores layout, so sync it once after the rows move.
        var rows = __instance.m_items;
        if (__0 && rows != null && rows.Count > 0 && rows[0])
        {
            var first = rows[0];
            var parent = first.transform.parent;
            var cursor = first.m_headCursor;
            if (parent && cursor && cursor.transform.parent == parent && parent.Find(Row))
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(parent.GetComponent<RectTransform>());
                cursor.transform.localPosition = first.transform.localPosition;
            }
        }
        foreach (var loc in __instance.GetComponentsInChildren<TextLocalize>(true))
            AutoFit(loc);
    }

    [HarmonyPatch(typeof(uOptionPanelItemCameraH), "Load")]
    [HarmonyPrefix]
    static bool LoadRow(uOptionPanelItemCameraH __instance)
    {
        if (!IsRow(__instance)) return true;
        ReadChoice(__instance);
        return false;
    }

    [HarmonyPatch(typeof(uOptionPanelItemCameraH), "Save")]
    [HarmonyPrefix]
    static bool SaveRow(uOptionPanelItemCameraH __instance)
    {
        if (!IsRow(__instance)) return true;
        return false;
    }

    [HarmonyPatch(typeof(uOptionPanelItemToggle), "_Update")]
    [HarmonyPostfix]
    static void Cycle(uOptionPanelItemToggle __instance, bool __result)
    {
        // The native toggle returns false only on a confirm press.
        if (__result || !IsRow(__instance)) return;
        var item = __instance.Cast<uOptionPanelItemCameraH>();
        if (pending != null && Time.realtimeSinceStartup - pending.started < 15f)
        {
            Draw(item);
            return;
        }
        pending = null;
        var job = new Switch(item, (selected + 1) % Languages.Length);
        pending = job;
        try { job.Open(); }
        catch (Exception ex) { job.Fail(ex); }
    }

    // Japanese prefabs use their embedded fonts. The native Awake removes
    // TextLocalize after resolving the label, so capture its binding first.
    sealed class Binding
    {
        public Text target;
        public string key;
        public int size;
        public bool keepFont, adjust;
        public Vector3 scale;
    }
    static readonly Dictionary<int, Binding> bindings = new();
    [HarmonyPatch(typeof(TextLocalize), "Awake")]
    [HarmonyPrefix]
    static void Capture(TextLocalize __instance)
    {
        if (!Language.IsJapanese) return;
        var text = __instance.m_textComponent;
        if (!text) text = __instance.GetComponent<Text>();
        if (!text) return;
        if (bindings.Count > 0 && bindings.Count % 256 == 0)
        {
            foreach (int id in new List<int>(bindings.Keys))
                if (!bindings[id].target) bindings.Remove(id);
        }
        bindings[text.GetInstanceID()] = new Binding {
            target = text, key = __instance.m_languageCode,
            size = __instance.m_fontSize, keepFont = __instance.m_isFontNotChange,
            adjust = __instance.m_adjustment, scale = text.transform.localScale
        };
    }

    // Reuse the initial parsed tables when returning to the startup locale.
    // Unity can release the source TextAssets while retaining their bundle records.
    static readonly Dictionary<string, Csvb<Language.LanguageCSVB>> startup = new();
    static string startupSuffix;
    static Font initialLarge, initialSmall;
    static Font japaneseLarge, japaneseSmall;

    // Managed references alone do not keep Unity assets alive between menu refreshes.
    static void KeepFonts(Font large, Font small)
    {
        if (large) large.hideFlags |= HideFlags.DontUnloadUnusedAsset;
        if (small) small.hideFlags |= HideFlags.DontUnloadUnusedAsset;
    }

    // Graphics stores translated options in-place during Setup. Rebuild them
    // from the prefab keys, since a short string such as "ON" is ambiguous.
    static readonly string[] GraphicsTitles = {
        "panel_graphics_item_03", "panel_graphics_item_02",
        "panel_graphics_item_01", "panel_graphics_item_00"
    };

    [HarmonyPatch(typeof(uOptionGraphicsPanelCommand), "enablePanel")]
    [HarmonyPostfix]
    static void RefreshGraphics(uOptionGraphicsPanelCommand __instance)
    {
        foreach (var item in __instance.GetComponentsInChildren<uOptionGraphicPanelItem>(true))
        {
            int type = (int)item.m_graphicsSettingType;
            if (type < 0 || type >= GraphicsTitles.Length || !item.m_Text) continue;
            var head = item.transform.Find("Head/Text");
            var label = head ? head.GetComponent<Text>() : null;
            if (label)
            {
                label.text = Language.GetString(GraphicsTitles[type]);
                var rect = label.rectTransform;
                var scale = rect.localScale;
                float height = item.m_Text.rectTransform.localScale.y;
                float width = rect.rect.width;
                if (height > 0 && width > 0)
                {
                    scale.y = height;
                    scale.x = height * Mathf.Min(1f, width / Mathf.Max(1f, label.preferredWidth));
                    rect.localScale = scale;
                }
            }

            // Resolution is generated from the display modes. Never change it.
            if (type == 0) continue;
            var values = item.m_settingList;
            if (values == null || values.Length == 0 || values[0] == null ||
                values[0].StartsWith("panel_graphics_", StringComparison.Ordinal)) continue;
            if (type == 1 && values.Length == 3)
            {
                for (int i = 0; i < values.Length; i++)
                    values[i] = Language.GetString("panel_graphics_param_screenmode_0" + i);
            }
            else if (type >= 2 && values.Length == 2)
            {
                values[0] = Language.GetString("panel_graphics_param_01");
                values[1] = Language.GetString("panel_graphics_param_00");
            }
            else continue;
            int index = item.m_settingNum;
            if (index >= 0 && index < values.Length) item.m_Text.text = values[index];
        }
    }

    // The game caches the whole list during Initialize and reuses a few rows
    // when scrolling. Refresh both without touching any input bindings.
    [HarmonyPatch(typeof(uOptionKeyConfigPanelCommand), "enablePanel")]
    [HarmonyPostfix]
    static void RefreshKeys(uOptionKeyConfigPanelCommand __instance)
    {
        var labels = __instance.m_itemTypeList;
        if (labels == null || labels.Count == 0) return;
        int count = Math.Min(labels.Count, (int)OptionData.KeyConfigDataKind.MAX);
        for (int i = 0; i < count; i++)
        {
            var key = "panel_keyconfig_" + (OptionData.KeyConfigDataKind)i;
            string label = Language.GetString(key);
            if (!string.IsNullOrEmpty(label) && label != Language.error_mes)
                labels[i] = label;
        }
        logger.LogDebug($"Key Config refreshed: {count} actions, {Language.GetLanguageFileCode()}");
        var rows = __instance.m_items;
        if (rows == null) return;
        for (int i = 0; i < rows.Count; i++)
        {
            int index = __instance.m_scrollItemPos + i;
            var item = rows[i];
            if (index < 0 || index >= count || !item || !item.m_HeadText) continue;
            item.m_HeadText.text = labels[index];
            AutoFit(item.m_HeadText.GetComponent<TextLocalize>());
        }
    }

    static string ProgressMessage() => (int)Language.systemLaungage switch
    {
        22 => "表示言語を切り替えています...",
        14 => "Changement de la langue du texte...",
        15 => "Textsprache wird geändert...",
        21 => "Cambio della lingua del testo...",
        34 or 42 => "Cambiando el idioma del texto...",
        28 => "Alterando o idioma do texto...",
        23 => "텍스트 언어를 변경하는 중입니다...",
        41 => "正在切換顯示語言...",
        _ => "Changing text language..."
    };

    static Switch pending;
    [HarmonyPatch(typeof(uOptionPanel), "Update")]
    [HarmonyPostfix]
    static void TickDialog(uOptionPanel __instance)
    {
        var job = pending;
        if (job == null || job.panel != __instance) return;
        try { job.Tick(); }
        catch (Exception ex) { job.Fail(ex); }
    }
    static string[] Keys(Tables tables)
    {
        var keys = new Il2CppStringArray(tables.Count);
        tables.Keys.CopyTo(keys, 0);
        return keys;
    }

    sealed class Switch
    {
        public readonly float started = Time.realtimeSinceStartup;
        readonly uOptionPanelItemCameraH row;
        readonly int next;
        int code, remaining;
        readonly Dictionary<string, TextAsset> loaded = new();
        readonly Dictionary<string, string> replace = new();
        Font large, small;
        string original;
        public Switch(uOptionPanelItemCameraH row, int next)
        {
            this.row = row;
            this.next = next;
        }

        public uOptionPanel panel;
        bool loading, done, closing, locked;
        const float DialogPause = 0.5f;
        float nextStep = float.PositiveInfinity, closeAt;
        Text messageLabel;
        Font nextMessageFont;

        public void Open()
        {
            var command = row.m_command;
            panel = command ? command.OptionPanel : null;
            if (!panel || !panel.m_messageWindow) { Begin(); return; }
            Draw(row);
            locked = command.EnableInput;
            command.EnableInput = false;
            var window = panel.m_messageWindow;
            window.SetMessage(ProgressMessage(), (uCommonMessageWindow.Pos)(-1));
            window.SetButtonActive((uCommonMessageWindow.ButtonType)0, false);
            messageLabel = window.m_label;
            // Follow Audio Language's animation and pauses on either side of the load.
            panel.StartCoroutine(panel.waitAnimation((Action)(() => nextStep = Time.realtimeSinceStartup + DialogPause)));
        }

        public void Tick()
        {
            float elapsed = Time.realtimeSinceStartup - started;
            if (closing)
            {
                if (elapsed >= closeAt + 2f) Release();
                return;
            }
            if (!done && elapsed > 15f)
            {
                var missing = new List<string>();
                if (!loading) missing.Add("opening animation");
                else
                {
                    if (!large || !small) missing.Add("font/fotbmp" + (code == 22 ? "" : Language.GetLanguageFileCode((SystemLanguage)code)));
                    foreach (var name in replace.Values)
                        if (!loaded.ContainsKey(name) && !startup.ContainsKey(name)) missing.Add(name);
                }
                Fail(new TimeoutException("Language loading timed out: " + string.Join(", ", missing)));
                return;
            }
            if (Time.realtimeSinceStartup < nextStep) return;
            if (done) Close();
            else if (!loading) Begin();
        }

        void Close()
        {
            if (closing) return;
            closing = true;
            closeAt = Time.realtimeSinceStartup - started;
            if (panel && panel.m_messageWindow)
            {
                try { panel.Close((Action)Release); }
                catch (Exception ex) { logger.LogWarning(ex); Release(); }
            }
            else Release();
        }

        void Release()
        {
            if (pending != this) return;
            pending = null;
            if (row && locked && row.m_command) row.m_command.EnableInput = true;
            if (messageLabel && nextMessageFont) messageLabel.font = nextMessageFont;
            if (row) Draw(row);
        }

        void Begin()
        {
            loading = true;
            original = Language.GetLanguageFileCode();
            code = Languages[next].Code;
            if (code == -1)
            {
                int saved = Language.m_systemLangage;
                try
                {
                    Language.m_systemLangage = -1;
                    code = (int)Language.systemLaungage;
                }
                finally { Language.m_systemLangage = saved; }
            }
            string suffix = Language.GetLanguageFileCode((SystemLanguage)code);
            if (original == suffix) { Finish(); return; }
            foreach (var key in Keys(Language.m_language))
                if (key.EndsWith(original, StringComparison.OrdinalIgnoreCase))
                    replace.Add(key, key.Substring(0, key.Length - original.Length) + suffix);
            if (replace.Count == 0) throw new InvalidOperationException("No matching tables: " + string.Join(", ", Keys(Language.m_language)));
            if (startupSuffix == null)
            {
                startupSuffix = original;
                initialLarge = Language.s_LocalizeFont;
                initialSmall = Language.s_LocalizeFont18;
                if (Language.IsJapanese && (!initialLarge || !initialSmall))
                {
                    // A Japanese startup can use the menu's own fonts. Only take
                    // fonts bound to this menu, never similarly named controller assets.
                    foreach (var label in panel.GetComponentsInChildren<Text>(true))
                    {
                        var font = label.font;
                        if (!font) continue;
                        if (!initialLarge && font.name == "FOTBMP-NewRodinPro-M_27") initialLarge = font;
                        if (!initialSmall && font.name == "FOTBMP-NewRodinPro-M_18") initialSmall = font;
                        if (initialLarge && initialSmall) break;
                    }
                }
                KeepFonts(initialLarge, initialSmall);
                logger.LogInfo($"Startup fonts: {(initialLarge ? initialLarge.name : "missing")}, {(initialSmall ? initialSmall.name : "missing")}");
            }
            if (original == startupSuffix)
                foreach (var key in replace.Keys) startup[key] = Language.m_language[key];
            if (suffix == startupSuffix)
            {
                large = initialLarge;
                small = initialSmall;
            }
            remaining = replace.Count + 1;
            logger.LogInfo($"Loading {original} -> {suffix}, {replace.Count} tables");
            // Menu prefabs contain Switch and PlayStation fonts with identical names.
            // Use only the PC font pair loaded at startup or from font/fotbmp.
            if (code == 22 && japaneseLarge && japaneseSmall)
            {
                large = japaneseLarge;
                small = japaneseSmall;
            }
            if (large && small) { remaining--; logger.LogInfo("Reusing fonts for " + suffix); }
            else Request("font/fotbmp" + (code == 22 ? "" : suffix), null);
            foreach (var name in replace.Values)
            {
                if (startup.TryGetValue(name, out var table) && table.GetParams() != null)
                {
                    if (--remaining == 0) Commit();
                }
                else Request("parameter/language/" + name.ToLowerInvariant(), name);
            }
        }
        void Request(string path, string name)
        {
            if (pending != this) return;
            Action<Asset> callback = data =>
            {
                if (pending != this || done) return;
                try
                {
                    if (data == null) throw new IOException(path);
                    var assets = data.GetAllAssets();
                    if (assets == null) throw new IOException("Empty bundle: " + path);
                    foreach (var obj in assets)
                    {
                        if (!obj) continue;
                        if (name == null)
                        {
                            var font = obj.TryCast<Font>();
                            if (!font) continue;
                            if (font.name.Contains("_18")) small = font;
                            if (font.name.Contains("_27")) large = font;
                        }
                        else if (obj.TryCast<TextAsset>() is TextAsset asset)
                            loaded[name] = asset;
                    }
                    if (name == null ? !small || !large : !loaded.ContainsKey(name))
                        throw new IOException("Missing asset in " + path);
                    if (--remaining == 0) Commit();
                }
                catch (Exception ex) { Fail(new IOException("Loading " + path, ex)); }
            };
            AssetBundleManager.StartDownLoad(path, callback, AssetBundleManager.UnloadBundleOption.unloadAssetBundle);
        }
        void Commit()
        {
            var old = Language.m_language;
            var oldLarge = Language.s_LocalizeFont;
            var oldSmall = Language.s_LocalizeFont18;
            int previous = Language.m_systemLangage;
            if (!row || Language.GetLanguageFileCode() != original) throw new InvalidOperationException("Menu changed");
            var tables = new Tables();
            foreach (var key in Keys(old))
            {
                if (replace.ContainsKey(key)) continue;
                if (key.EndsWith(original, StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("Active tables changed");
                tables.Add(key, old[key]);
            }
            // All assets are ready. Bind on the main thread without yielding a frame.
            try
            {
                Language.m_language = tables;
                foreach (var pair in replace)
                {
                    if (!old.ContainsKey(pair.Key)) throw new InvalidDataException(pair.Key);
                    if (loaded.TryGetValue(pair.Value, out var asset))
                    {
                        if (!Language.EntryFileData(asset)) throw new InvalidDataException(pair.Value);
                    }
                    else tables.Add(pair.Value, startup[pair.Value]);
                }
                Language.s_LocalizeFont = large;
                Language.s_LocalizeFont18 = small;
                Language.m_systemLangage = code;
            }
            catch
            {
                Language.m_language = old;
                Language.m_systemLangage = previous;
                Language.s_LocalizeFont = oldLarge;
                Language.s_LocalizeFont18 = oldSmall;
                throw;
            }
            if (code == 22)
            {
                japaneseLarge = large;
                japaneseSmall = small;
                KeepFonts(large, small);
            }
            try { Refresh(old, oldLarge, oldSmall); }
            catch (Exception ex) { logger.LogWarning(ex); }
            Finish();
        }
        void Finish()
        {
            done = true;
            selected = next;
            current = Array.FindIndex(Languages, l => l.Code == code);
            if (row) Draw(row);
            preference.Value = Languages[next].Name;
            if (!panel || !panel.m_messageWindow) Release();
            else nextStep = Time.realtimeSinceStartup + DialogPause;
            logger.LogInfo("Active language: " + Language.GetLanguageFileCode());
        }
        public void Fail(Exception ex)
        {
            if (pending != this) return;
            done = true;
            logger.LogError(ex);
            Close();
        }

        void Refresh(Tables old, Font oldLarge, Font oldSmall)
        {
            var codes = new Dictionary<string, uint>();
            foreach (var key in replace.Keys)
            {
                var entries = old[key].GetParams();
                if (entries == null) continue;
                foreach (var entry in entries)
                {
                    var value = entry?.str;
                    if (!string.IsNullOrEmpty(value)) codes.TryAdd(value, entry.lang_code);
                }
            }
            string Translate(string value)
            {
                if (string.IsNullOrEmpty(value) || !codes.TryGetValue(value, out var hash)) return value;
                var text = Language.GetStringWithButtonIcon(hash);
                return string.IsNullOrEmpty(text) || text == Language.error_mes ? value : text;
            }
            uOptionPanelCommand.m_NormalText = Translate(uOptionPanelCommand.m_NormalText);
            uOptionPanelCommand.m_ReverseText = Translate(uOptionPanelCommand.m_ReverseText);
            uOptionPanelCommand.VoiceLanguageJp = Translate(uOptionPanelCommand.VoiceLanguageJp);
            uOptionPanelCommand.VoiceLanguageEn = Translate(uOptionPanelCommand.VoiceLanguageEn);
            foreach (var caption in Resources.FindObjectsOfTypeAll<uOptionPanelCaption>())
            {
                if (!caption || !caption.gameObject.scene.IsValid()) continue;
                var values = caption.m_CaptionLanguage;
                if (values != null)
                    for (int i = 0; i < values.Length; i++) values[i] = Translate(values[i]);
            }
            int changed = 0, fonts = 0, restored = 0;
            foreach (var text in Resources.FindObjectsOfTypeAll<Text>())
            {
                if (!text || !text.gameObject.scene.IsValid()) continue;
                var loc = text.GetComponent<TextLocalize>();
                bindings.TryGetValue(text.GetInstanceID(), out var saved);
                if (saved != null && saved.target != text) saved = null;
                if (saved != null && !loc) restored++;
                var font = text.font;
                bool embedded = font && font.name.StartsWith("FOTBMP-NewRodinPro-M_", StringComparison.OrdinalIgnoreCase);
                bool localizedFont = font && (font == oldLarge || font == oldSmall || embedded);
                if (!loc && saved == null && !localizedFont) continue;
                int size = loc ? loc.m_fontSize : saved?.size ?? 0;
                bool fixedFont = loc ? loc.m_isFontNotChange : saved?.keepFont == true;
                if (!fixedFont && (localizedFont || size == 18 || size == 27))
                {
                    bool useSmall = size == 18 || (size != 27 && font && (font == oldSmall || font.name.Contains("_18")));
                    // Keep the original message readable until the closing animation ends.
                    if (text == messageLabel) nextMessageFont = useSmall ? small : large;
                    else text.font = useSmall ? small : large;
                    fonts++;
                }
                if (text == messageLabel) continue;
                if (row && text.transform.IsChildOf(row.transform)) continue;
                string value = Translate(text.text);
                string key = loc ? loc.m_languageCode : saved?.key;
                if (!string.IsNullOrEmpty(key))
                {
                    string label = Language.GetStringWithButtonIcon(key);
                    if (!string.IsNullOrEmpty(label) && label != Language.error_mes) value = label;
                }
                if (text.text != value) { text.text = value; changed++; }
                if (loc) AutoFit(loc);
                else if (saved?.adjust == true && text.horizontalOverflow == HorizontalWrapMode.Overflow)
                {
                    var rect = text.rectTransform;
                    float width = rect.rect.width;
                    var scale = saved.scale;
                    if (width > 0 && text.preferredWidth > width) scale.x *= width / text.preferredWidth;
                    rect.localScale = scale;
                }
            }
            foreach (var panel in Resources.FindObjectsOfTypeAll<uOptionGraphicsPanelCommand>())
                if (panel && panel.gameObject.scene.IsValid()) RefreshGraphics(panel);
            foreach (var panel in Resources.FindObjectsOfTypeAll<uOptionKeyConfigPanelCommand>())
                if (panel && panel.gameObject.scene.IsValid()) RefreshKeys(panel);
            logger.LogInfo($"Refreshed {changed} UI labels, {fonts} fonts, {restored} Japanese bindings");
        }
    }
}

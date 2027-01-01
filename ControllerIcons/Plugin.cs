using System;
using System.Collections.Generic;
using System.IO;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;
using Button = PadManager.BUTTON;
using KeyKind = OptionData.KeyConfigDataKind;

namespace ControllerIcons;

[BepInPlugin(Id, "ControllerIcons", "1.0.4")]
[BepInProcess("Digimon World Next Order.exe")]
public sealed class Plugin : BasePlugin
{
    const string Id = "SeiyaDev.DWNO.ControllerIcons";
    static ManualLogSource log;
    static bool sony, xbox, swapConfirmCancel, failed;
    static Texture donor;
    static Color[] switchArrow;
    static Color[] xboxPad;
    static readonly Rect[] icons = new Rect[32];
    static readonly Dictionary<int, Font> processed = new();
    // Multiple menus embed the same font. Share its rendered texture across instances.
    static readonly Dictionary<(string, int, int, Rect, Rect), RenderTexture> atlases = new();
    static readonly Dictionary<string, Sprite> sprites = new();
    static float retry;

    public override void Load()
    {
        log = Log;
        var file = new ConfigFile(Path.Combine(Paths.ConfigPath, "ControllerIcons.cfg"), false);
        var setting = file.Bind("Interface", "Icons", "playstation",
            "Button icons: xbox, playstation, switch. Restart the game after changing this setting.");
        var swap = file.Bind("Interface", "SwapConfirmCancel", false,
            "Swap the bottom and right gamepad buttons and their prompts in playstation and switch modes. Restart the game after changing this setting.");
        file.Save();
        var mode = setting.Value.Trim().ToLowerInvariant();
        Log.LogInfo("Button icons: " + mode);
        sony = mode == "playstation";
        if (!sony && mode != "switch" && mode != "xbox")
        {
            Log.LogWarning("Unknown icon set. Keeping Xbox prompts.");
            return;
        }
        Harmony.CreateAndPatchAll(typeof(PromptFixes), Id);
        xbox = mode == "xbox";
        Harmony.CreateAndPatchAll(typeof(KeyConfig), Id);
        if (xbox) return;
        swapConfirmCancel = swap.Value;
        if (swapConfirmCancel)
        {
            Harmony.CreateAndPatchAll(typeof(ConfirmCancelInput), Id);
            Log.LogInfo("Swapped gamepad confirm and cancel buttons.");
        }
        Harmony.CreateAndPatchAll(typeof(Plugin), Id);
        AddComponent<Loader>();
    }

    public sealed class Loader : MonoBehaviour
    {
        public Loader(IntPtr ptr) : base(ptr) { }
        public void Update()
        {
            if (failed || donor) { enabled = false; return; }
            if (Time.unscaledTime < retry) return;
            retry = Time.unscaledTime + 0.35f;
            try
            {
                var fonts = Resources.FindObjectsOfTypeAll<Font>();
                // The title prefab includes two Japanese fonts named alike.
                // The PC localization font can also share this name.
                foreach (var font in fonts)
                {
                    if (!font || font.name != "FOTBMP-NewRodinPro-M_18" ||
                        font == Language.s_LocalizeFont18 || !font.material) continue;
                    var texture = font.material.mainTexture;
                    if (!texture) continue;
                    var map = Glyphs(font);
                    if (map[30].width == 0 || (map[30].width * texture.width > 90) != sony) continue;
                    for (int i = 16; i <= 31; i++)
                    {
                        icons[i] = map[Source(i)];
                        if (icons[i].width <= 0) throw new InvalidDataException("Missing glyph " + i);
                    }
                    // Capture the PlayStation arrow before Prepare replaces the font atlases.
                    if (!sony)
                    {
                        foreach (var other in fonts)
                        {
                            if (!other || other == font || other == Language.s_LocalizeFont18 ||
                                other.name != font.name || !other.material) continue;
                            var source = other.material.mainTexture;
                            if (!source || !other.GetCharacterInfo((char)30, out var marker) ||
                                marker.uv.width * source.width <= 90 ||
                                !other.GetCharacterInfo((char)31, out var pad)) continue;
                            try { switchArrow = ReadArrow(source, pad.uv); }
                            catch (Exception ex) { log.LogWarning(ex.Message); }
                            if (switchArrow != null) break;
                        }
                        if (switchArrow == null) log.LogWarning("Switch arrows unavailable. Using original direction labels.");
                    }
                    donor = texture;
                    donor.hideFlags |= HideFlags.DontUnloadUnusedAsset;
                    log.LogInfo("Loaded controller glyphs from the menu.");
                    Prepare(Language.s_LocalizeFont);
                    Prepare(Language.s_LocalizeFont18);
                    foreach (var t in Resources.FindObjectsOfTypeAll<Text>())
                        if (t && t.isActiveAndEnabled && t.gameObject.scene.IsValid()) { Prepare(t.font); t.SetMaterialDirty(); }
                    foreach (var image in Resources.FindObjectsOfTypeAll<Image>())
                        if (image && image.gameObject.scene.IsValid()) OnImage(image);
                    break;
                }
            }
            catch (Exception ex) { failed = true; log.LogError(ex); }
        }
    }

    static class ConfirmCancelInput
    {
        static Button Swap(Button buttons)
        {
            const Button pair = Button.bOK | Button.bCANCEL;
            var pressed = buttons & pair;
            return pressed == Button.bOK || pressed == Button.bCANCEL ? buttons ^ pair : buttons;
        }

        static void SwapFrame(Pad.PadData frame)
        {
            var buttons = frame.button;
            var mapped = Swap(buttons);
            if (mapped != buttons) frame.button = mapped;
        }

        // Pad._Update polls Steam Input or Unity first. CROSS_U is the first
        // keyboard/mouse poll, before their bits are merged into this frame.
        [HarmonyPatch(typeof(Pad), nameof(Pad.CheckInputKeyMouse)), HarmonyPrefix]
        static void BeforeKeyboard(Pad __instance, KeyKind __0)
        {
            if (__0 == KeyKind.CROSS_U)
                SwapFrame(__instance.m_Buffer[__instance.m_CurBuffer]);
        }

        // Until keyboard setup, _Update skips the poll above. Compare raw
        // gamepad frames, then map the resulting press, release and repeat bits.
        [HarmonyPatch(typeof(Pad), nameof(Pad._Update)), HarmonyPrefix]
        static void BeforeUpdate(Pad __instance, out Pad.PadData __state)
        {
            __state = __instance.m_isKeyboardInitialized ? null : __instance.m_Buffer[__instance.m_CurBuffer];
            if (__state != null) SwapFrame(__state);
        }

        [HarmonyPatch(typeof(Pad), nameof(Pad._Update)), HarmonyPostfix]
        static void AfterUpdate(Pad __instance, Pad.PadData __state)
        {
            if (__state == null) return;
            SwapFrame(__state);
            SwapFrame(__instance.m_Buffer[__instance.m_CurBuffer]);
            __instance.m_ButtonTrigger = Swap(__instance.m_ButtonTrigger);
            __instance.m_ButtonRelease = Swap(__instance.m_ButtonRelease);
            __instance.m_ButtonRepeat = Swap(__instance.m_ButtonRepeat);
        }
    }

    // PC button positions in glyph order 24..27 are bottom, top, left, right.
    static int Source(int i) => i switch
    {
        24 when !swapConfirmCancel => 27, 27 when !swapConfirmCancel => 24,
        25 when !sony => 26, 26 when !sony => 25,
        _ => i
    };

    // Both loading paths sort the in-memory table by unsigned language ID.
    // Fix the original tags before the game converts them to controller glyphs.
    static class PromptFixes
    {
        [HarmonyPatch(typeof(Language), nameof(Language.EntryFileData)), HarmonyPostfix]
        static void Loaded(TextAsset __0, bool __result)
        {
            if (__result) Correct(__0);
        }

        [HarmonyPatch(typeof(Language._EntryFileDataTask_d__7), "MoveNext"), HarmonyPostfix]
        static void LoadedAsync(Language._EntryFileDataTask_d__7 __instance, bool __result)
        {
            if (!__result) Correct(__instance.csvb);
        }

        static void Correct(TextAsset asset)
        {
            if (!asset) return;
            string name = asset.name;
            if (name is not ("lang_00_brp" or "lang_00_es" or "lang_00_it" or "lang_00_ns")) return;
            var tables = Language.m_language;
            if (tables == null || !tables.TryGetValue(name, out var table)) return;
            var rows = table.GetParams();
            if (rows == null) return;

            // Only replace known mistranslations. Preserve custom translations and spacing elsewhere.
            void Fix(uint id, string original, string corrected)
            {
                int lo = 0, hi = rows.Length - 1;
                while (lo <= hi)
                {
                    int mid = lo + (hi - lo) / 2;
                    var row = rows[mid];
                    uint code = row.lang_code;
                    if (code < id) lo = mid + 1;
                    else if (code > id) hi = mid - 1;
                    else
                    {
                        string value = row.str;
                        if (value != null && value.Contains(original)) row.str = value.Replace(original, corrected);
                        return;
                    }
                }
            }

            switch (name)
            {
                case "lang_00_brp": // Tactics tutorial
                    Fix(0xD67BCF61, "<icon>△</icon> para abrir o Menu de Táticas", "<icon>□</icon> para abrir o Menu de Táticas");
                    break;
                case "lang_00_es": // material_caption
                    Fix(0x978F3229, "<icon>○</icon> Aceptar  <icon>×</icon> Atrás", "<icon>△</icon><icon>×</icon> Atrás");
                    break;
                case "lang_00_it": // digime_caption_list
                    Fix(0x6A42AEE0, "<icon>○</icon> Ordina", "<icon>△</icon> Ordina  <icon>○</icon> OK");
                    break;
                case "lang_00_ns":
                    Fix(0x36CE8F67, "<icon>△</icon> Nombre/ID en Línea  <icon>○</icon> Resultados", "<icon>○</icon> Resultados");
                    Fix(0x8DE12BE8, "<icon>□</icon>Predeterminado", "<icon>△</icon>Predeterminado");
                    break;
            }
        }
    }

    // Key Config stores localized strings separately from the footer icons.
    // Use the game's PC icon tags, which the patched font maps by button position.
    static readonly string[] playStationButtons = { "○", "×", "□", "△", "L", "R" };
    static readonly string[] switchButtons = { "B", "A", "Y", "X", "L", "R" };

    static string StickCaption()
    {
        // The game only translates complete directions. Compare the two sides
        // to find the noun in both "Left Stick" and "Stick gauche" word orders.
        string left = Language.GetString("panel_keyconfig_LS_U");
        string right = Language.GetString("panel_keyconfig_RS_U");
        if (string.IsNullOrEmpty(left) || string.IsNullOrEmpty(right) ||
            left == Language.error_mes || right == Language.error_mes) return "Stick";

        left = left.TrimEnd('↑', ' ');
        right = right.TrimEnd('↑', ' ');
        // Japanese and Traditional Chinese attach L/R directly to the noun.
        if (left.StartsWith("L", StringComparison.Ordinal) && right.StartsWith("R", StringComparison.Ordinal)
            && left.Length > 1 && left.Substring(1) == right.Substring(1))
            return left.Substring(1).Trim();

        string[] words = right.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        foreach (string word in left.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            if (Array.IndexOf(words, word) >= 0) return word;
        return "Stick";
    }

    // Xbox only needs the Key Config hooks, never the global atlas or input patches.
    static class KeyConfig
    {
        [HarmonyPatch(typeof(uOptionKeyConfigPanelCommand), "enablePanel"), HarmonyPostfix]
        [HarmonyAfter("SeiyaDev.DWNO.LanguageSwitcher")]
        static void Open(uOptionKeyConfigPanelCommand __instance) => KeyLabels(__instance);

        [HarmonyPatch(typeof(uOptionKeyConfigPanelCommand), "LateUpdate"), HarmonyPostfix]
        static void Scroll(uOptionKeyConfigPanelCommand __instance) => RefreshRows(__instance);
    }

    static Color[] ReadXboxPad(Font font)
    {
        if (!font || !font.material || !font.material.mainTexture ||
            !font.GetCharacterInfo((char)31, out var pad) || pad.uv.width <= 0) return null;
        return ReadPixels(font.material.mainTexture, pad.uv, 96, 96);
    }

    static void KeyLabels(uOptionKeyConfigPanelCommand __instance)
    {
        try
        {
            var labels = __instance.m_itemTypeList;
            if (labels == null || labels.Count == 0) return;
            if (xbox)
            {
                xboxPad ??= ReadXboxPad(Language.s_LocalizeFont18) ?? ReadXboxPad(Language.s_LocalizeFont);
                if (xboxPad == null) return;
            }
            var buttons = sony ? playStationButtons : switchButtons;
            int count = Math.Min(labels.Count, (int)KeyKind.MAX);
            string caption = null;
            captionFirst = false;
            for (int i = 0; i < Math.Min(count, buttons.Length); i++)
            {
                var kind = (KeyKind)i;
                // Always start from the original translation, even when reopening the panel.
                string text = Language.GetString("panel_keyconfig_" + kind);
                if (string.IsNullOrEmpty(text) || text == Language.error_mes) continue;
                string key = kind.ToString();
                int pos = text.EndsWith(key, StringComparison.Ordinal) ? text.Length - key.Length :
                    text.StartsWith(key, StringComparison.Ordinal) ? 0 : -1;
                if (pos < 0) continue;
                string noun = text.Remove(pos, key.Length);
                // Match the native button order ("A Button" vs "Bouton A") on
                // every open, including after an in-session language change.
                if (caption == null)
                {
                    string label = noun.Trim();
                    if (label.Length > 0)
                    {
                        caption = label;
                        captionFirst = pos > 0;
                    }
                }
                if (xbox) continue;
                // PlayStation uses the remapped font. Switch uses literal A/B labels.
                var button = buttons[!sony && swapConfirmCancel && i < 2 ? 1 - i : i];
                if (sony || kind == KeyKind.L || kind == KeyKind.R)
                    button = Language.ReplaceButtonIcon("<icon>" + button + "</icon>");
                labels[i] = noun.Insert(pos, button);
            }

            // Keep the separator next to the icon, as in the game's "A-Taste".
            hyphenated = !string.IsNullOrEmpty(caption) && (captionFirst ? caption[^1] : caption[0]) == '-';
            if (!xbox)
            {
                string stick = StickCaption();
                if (hyphenated) stick = captionFirst ? stick + "-" : "-" + stick;
                for (int i = (int)KeyKind.LS_U; i <= (int)KeyKind.RS_R && i < count; i++)
                    labels[i] = stick;
            }

            // Use the same localized noun as the face buttons ("A Button",
            // "Botón A", "A-Taste", "Aボタン"). Keep the direction in the icon.
            if (xbox || sony || switchArrow != null)
                for (int i = (int)KeyKind.CROSS_U; i <= (int)KeyKind.CROSS_R && i < count; i++)
                    labels[i] = caption ?? "Button";

            activePanel = __instance;
            lastScroll = -1;
            RefreshRows(__instance);
        }
        catch (Exception ex) { log.LogError(ex); }
    }

    static readonly Dictionary<KeyKind, Texture2D> keyIcons = new();
    static uOptionKeyConfigPanelCommand activePanel;
    static int lastScroll;
    static bool captionFirst, hyphenated;

    // Scrolling can rewrite the reused rows directly, bypassing SetHeadText.
    static void RefreshRows(uOptionKeyConfigPanelCommand __instance)
    {
        if (__instance != activePanel || (!xbox && !donor)) return;
        int scroll = __instance.m_scrollItemPos;
        if (scroll == lastScroll) return;
        var rows = __instance.m_items;
        var labels = __instance.m_itemTypeList;
        if (rows == null || rows.Count == 0 || labels == null) return;
        lastScroll = scroll;
        for (int i = 0; i < rows.Count; i++)
        {
            int index = scroll + i;
            if (index < 0 || index >= labels.Count) continue;
            var row = rows[i];
            if (!row || !row.m_HeadText) continue;
            row.m_HeadText.text = labels[index];
            KeyIcon(row, (KeyKind)index);
        }
    }

    // Reuse a single image per visible row, including when scrolling back to A/B.
    static void KeyIcon(uOptionKeyconfigPanelItem row, KeyKind kind)
    {
        const string name = "ControllerIconsKey";
        try
        {
            var text = row.m_HeadText;
            if (!text) return;
            var parent = text.transform.parent;
            var child = parent.Find(name);
            if (child)
            {
                child.gameObject.SetActive(false);
                text.enabled = true;
                text.rectTransform.anchoredPosition = new Vector2(0, text.rectTransform.anchoredPosition.y);
            }
            if (failed || kind < KeyKind.BACK || kind >= KeyKind.MAX) return;
            if (xbox && kind < KeyKind.CROSS_U) return;
            if (kind >= KeyKind.CROSS_U && !xbox && !sony && switchArrow == null) return;

            if (!keyIcons.TryGetValue(kind, out var icon) || !icon)
                keyIcons[kind] = icon = MakeKeyIcon(kind);
            RawImage image;
            if (child) image = child.GetComponent<RawImage>();
            else
            {
                var obj = new GameObject(name, Il2CppInterop.Runtime.Il2CppType.Of<RectTransform>());
                obj.layer = text.gameObject.layer;
                obj.transform.SetParent(parent, false);
                image = obj.AddComponent<RawImage>();
                image.raycastTarget = false;
            }
            image.texture = icon;
            float scale = kind >= KeyKind.CROSS_U ? 1.65f : kind >= KeyKind.LS_U ? 1.2f : 1.8f;
            image.rectTransform.sizeDelta = new Vector2(icon.width, icon.height) * scale;
            image.rectTransform.anchoredPosition = Vector2.zero;
            image.gameObject.SetActive(true);
            // Reserve the widest icon in each group so the captions stay aligned.
            text.enabled = kind >= KeyKind.LS_U;
            if (text.enabled)
            {
                float gap = hyphenated ? 0f : 20f;
                float iconColumn = kind >= KeyKind.CROSS_U ? 66f : sony ? 102f : 82f;
                var rect = text.rectTransform;
                float width = text.preferredWidth * rect.localScale.x;
                float textSide = captionFirst ? -1f : 1f;
                // Align narrow icons to the hyphen so it stays close in every direction.
                float inset = hyphenated ? iconColumn - image.rectTransform.sizeDelta.x : 0f;
                image.rectTransform.anchoredPosition = new Vector2(-textSide * (width + gap - inset) / 2f, 0);
                rect.anchoredPosition = new Vector2(textSide * (iconColumn + gap) / 2f, rect.anchoredPosition.y);
            }
        }
        catch (Exception ex) { log.LogError(ex); }
    }

    // Pixel coordinates refer to the embedded 18-point controller atlas, bottom up.
    static Color[] ReadArrow(Texture source, Rect pad)
    {
        // The up arrow occupies x=39..57, y=74..87 in the 96x96 D-pad.
        var uv = new Rect(pad.x + pad.width * 39 / 96, pad.y + pad.height * 74 / 96,
                          pad.width * 19 / 96, pad.height * 14 / 96);
        var arrow = ReadPixels(source, uv, 19, 14);
        // Check the white tip before using a font that may already have been replaced.
        return arrow[9 * 19 + 9].g > 0.8f ? arrow : null;
    }

    static void AddSwitchArrow(Color[] pixels, int width, int height, int dx, int dy)
    {
        // Rotate the same arrow around the center of each cropped Switch button.
        for (int y = -6; y <= 7; y++)
        for (int x = -9; x <= 9; x++)
        {
            var color = switchArrow[(y + 6) * 19 + x + 9];
            if (color.g < 0.4f) continue; // Leave the dark PlayStation background behind.
            int px = width / 2 + dy * x + dx * y;
            int py = height / 2 - dx * x + dy * y;
            pixels[py * width + px] = color;
        }
    }

    static Color[] ButtonPixels(int code, int w, int h) => ReadPixels(donor, icons[code], w, h);

    static Color[] ReadPixels(Texture source, Rect uv, int w, int h)
    {
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        try
        {
            Read(source, uv, tex, 0, 0, w, h);
            return tex.GetPixels();
        }
        finally { UnityEngine.Object.Destroy(tex); }
    }

    static Texture2D MakeKeyIcon(KeyKind kind)
    {
        int width, height;
        int dx = 0, dy = 0;
        Color[] pixels;
        if (kind == KeyKind.BACK || kind == KeyKind.START)
        {
            // SL / ST are the minus / plus buttons on Switch. The "+" tag is the D-pad.
            width = 100;
            height = 60;
            pixels = ButtonPixels(kind == KeyKind.BACK ? 29 : 28, width, height);
        }
        else
        {
            // The three groups have the same order: up, down, left, right.
            int direction = ((int)kind - (int)KeyKind.LS_U) % 4;
            dx = direction == 2 ? -1 : direction == 3 ? 1 : 0;
            dy = direction == 0 ? 1 : direction == 1 ? -1 : 0;
            if (kind >= KeyKind.CROSS_U)
            {
                width = height = 96;
                pixels = xbox ? (Color[])xboxPad.Clone() : ButtonPixels(31, width, height);
                // Split along the diagonal gaps to preserve the pointed inner edges.
                for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    float u = x - (xbox ? 47f : sony ? 46.5f : 47.5f), v = y - (xbox ? 49f : 49.5f);
                    if (dx*u + dy*v <= Math.Abs(dx*v - dy*u)) pixels[y*width+x] = Color.clear;
                }
            }
            else
            {
                width = height = 112;
                pixels = new Color[width * height];
                var stick = ButtonPixels(kind < KeyKind.RS_U ? 18 : 19, 80, 84);
                for (int y = 0; y < 84; y++)
                    Array.Copy(stick, y*80, pixels, (y+12)*width+12, 80);

                // Take just the right arrow of the horizontal pair. Rotate the arrow
                // around the stick, keeping the L/R lettering upright and unobscured.
                var pair = ButtonPixels(20, 100, 84);
                int lift = sony && dx < 0 ? 22 : dx != 0 ? 9 : 0;
                for (int i = 0; i < 20; i++)
                for (int j = -15; j <= 15; j++)
                {
                    int x = 56 + dx*(24+i) - dy*j;
                    int y = 56 + dy*(24+i) + dx*j + lift;
                    pixels[y*width+x] = pair[(54+j)*100 + (sony ? 72 : 76) + i];
                }
            }
        }

        // Center the visible artwork, excluding the surrounding font padding.
        int left = width, bottom = height, right = -1, top = -1;
        for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x++)
        {
            if (pixels[y*width+x].a < .1f) continue;
            left = Math.Min(left, x); right = Math.Max(right, x);
            bottom = Math.Min(bottom, y); top = Math.Max(top, y);
        }
        if (right < left) throw new InvalidDataException("Empty Key Config icon: " + kind);
        int w = right-left+3, h = top-bottom+3;
        var cropped = new Color[w*h];
        for (int y = bottom; y <= top; y++)
            Array.Copy(pixels, y*width+left, cropped, (y-bottom+1)*w+1, w-2);
        if (!xbox && !sony && kind >= KeyKind.CROSS_U)
            AddSwitchArrow(cropped, w, h, dx, dy);
        var result = new Texture2D(w, h, TextureFormat.RGBA32, false);
        result.name = "ControllerIcons_" + kind;
        result.wrapMode = TextureWrapMode.Clamp;
        result.SetPixels(cropped);
        result.Apply(false, true);
        return result;
    }

    static Rect[] Glyphs(Font font)
    {
        var result = new Rect[32];
        // Unity exposes the controller symbols at U+0010 through U+001F.
        for (int i = 16; i <= 31; i++)
            if (font.GetCharacterInfo((char)i, out var info)) result[i] = info.uv;
        return result;
    }

    [HarmonyPatch(typeof(Text), "OnEnable"), HarmonyPrefix]
    static void OnText(Text __instance)
    {
        if (donor && !failed) Prepare(__instance.font);
    }

    [HarmonyPatch(typeof(Text), "set_font"), HarmonyPrefix]
    static void ChangeFont(Font __0)
    {
        if (donor && !failed) Prepare(__0);
    }

    static void Prepare(Font font)
    {
        if (!font || failed) return;
        int id = font.GetInstanceID();
        if (!processed.ContainsKey(id) && processed.Count > 128) {
            var stale = new List<int>();
            foreach (var pair in processed) if (!pair.Value) stale.Add(pair.Key);
            foreach (int dead in stale) processed.Remove(dead);
        }
        if (processed.TryGetValue(id, out var cached) && cached == font) return;
        try
        {
            string name = font.name;
            if (!(name.StartsWith("Font_", StringComparison.Ordinal) ||
                  name.StartsWith("FOTBMP-NewRodinPro-M_", StringComparison.Ordinal))) return;
            var material = font.material;
            if (!material || !material.mainTexture) return;
            processed[id] = font;
            var original = material.mainTexture;
            var map = Glyphs(font);
            if (map[24].width <= 0 || map[27].width <= 0) return;
            var key = (name, original.width, original.height, map[16], map[30]);
            if (atlases.TryGetValue(key, out var existing) && existing && existing.IsCreated())
            {
                material.mainTexture = existing;
                return;
            }
            var old = RenderTexture.active;
            var atlas = new RenderTexture(original.width, original.height, 0, RenderTextureFormat.ARGB32);
            try
            {
                atlas.name = "ControllerIcons_" + name;
                atlas.filterMode = original.filterMode;
                atlas.wrapMode = original.wrapMode;
                Graphics.Blit(original, atlas);
                for (int i = 16; i <= 31; i++)
                {
                    var r = map[i];
                    int w = Mathf.RoundToInt(r.width * atlas.width), h = Mathf.RoundToInt(r.height * atlas.height);
                    if (w <= 0 || h <= 0) continue;
                    int x = Mathf.RoundToInt(r.x * atlas.width), y = Mathf.RoundToInt(r.y * atlas.height);
                    var tmp = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32);
                    try
                    {
                        Graphics.Blit(donor, tmp, icons[i].size, icons[i].position);
                        Graphics.CopyTexture(tmp, 0, 0, 0, 0, w, h, atlas, 0, 0, x, y);
                    }
                    finally { RenderTexture.active = old; RenderTexture.ReleaseTemporary(tmp); }
                }
                material.mainTexture = atlas;
                atlases[key] = atlas;
            }
            catch { UnityEngine.Object.Destroy(atlas); throw; }
            finally { RenderTexture.active = old; }
        }
        catch (Exception ex) { failed = true; log.LogError(ex); }
    }

    [HarmonyPatch(typeof(Image), "OnEnable"), HarmonyPostfix]
    static void OnImage(Image __instance)
    {
        if (!donor || failed) return;
        var sprite = __instance.sprite;
        ChangeImage(ref sprite);
        if (sprite != __instance.sprite) __instance.sprite = sprite;
    }

    [HarmonyPatch(typeof(Image), "set_sprite"), HarmonyPrefix]
    static void ChangeImage(ref Sprite __0)
    {
        if (!donor || failed || !__0) return;
        string key = __0.name;
        int button = key switch
        {
            "ui_area_change_circlebutton" or "ui_fish_headling_circle" => 24,
            "ui_area_change_crossbutton" or "ui_fish_headling_cross" => 27,
            "ui_battle_command_item_steam" => 25,
            "ui_battle_command_strategy_steam" => 26,
            _ => 0
        };
        if (button == 0) return;
        try
        {
            if (!sprites.TryGetValue(key, out var value) || !value)
            {
                value = MakeSprite(__0, button);
                sprites[key] = value;
            }
            __0 = value;
        }
        catch (Exception ex) { log.LogError(ex); sprites[key] = __0; }
    }

    static void Read(Texture source, Rect uv, Texture2D target, int x, int y, int w, int h)
    {
        var old = RenderTexture.active;
        var tmp = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32);
        try
        {
            Graphics.Blit(source, tmp, uv.size, uv.position);
            RenderTexture.active = tmp;
            target.ReadPixels(new Rect(0, 0, w, h), x, y, false);
        }
        finally { RenderTexture.active = old; RenderTexture.ReleaseTemporary(tmp); }
    }

    static Sprite MakeSprite(Sprite original, int button)
    {
        int w = (int)original.rect.width, h = (int)original.rect.height;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        if (button == 25 || button == 26)
        {
            var r = original.textureRect;
            var src = original.texture;
            Read(src, new Rect(r.x / src.width, r.y / src.height, r.width / src.width, r.height / src.height), tex, 0, 0, w, h);
            int center = button == 25 ? 58 : 122;
            // Keep the command frame and clear the baked-in letter using the adjacent gradient.
            var stripe = tex.GetPixels(center - 23, 20, 1, 40, 0);
            for (int x = center - 20; x < center + 20; x++) tex.SetPixels(x, 20, 1, 40, stripe);
            var icon = new Texture2D(44, 44, TextureFormat.RGBA32, false);
            Read(donor, icons[button], icon, 0, 0, 44, 44);
            for (int y = 0; y < 44; y++)
            for (int x = 0; x < 44; x++)
            {
                var color = icon.GetPixel(x, y);
                int px = center - 22 + x, py = 18 + y;
                tex.SetPixel(px, py, Color.Lerp(tex.GetPixel(px, py), color, color.a));
            }
            UnityEngine.Object.Destroy(icon);
        }
        else
        {
            tex.SetPixels(new Color[w*h]);
            Read(donor, icons[button], tex, (w-52)/2, (h-52)/2, 52, 52);
        }
        tex.Apply(false, true);
        var sprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(original.pivot.x/w, original.pivot.y/h),
            original.pixelsPerUnit, 0, SpriteMeshType.FullRect, original.border);
        sprite.name = "ControllerIcons_" + original.name;
        return sprite;
    }
}

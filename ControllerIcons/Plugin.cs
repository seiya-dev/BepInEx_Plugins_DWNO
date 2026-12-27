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

namespace ControllerIcons;

[BepInPlugin(Id, "ControllerIcons", "1.0.0")]
[BepInProcess("Digimon World Next Order.exe")]
public sealed class Plugin : BasePlugin
{
    const string Id = "SeiyaDev.DWNO.ControllerIcons";
    static ManualLogSource log;
    static bool sony, failed;
    static Texture donor;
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
        file.Save();
        var mode = setting.Value.Trim().ToLowerInvariant();
        Log.LogInfo("Button icons: " + mode);
        if (mode == "xbox") return;
        sony = mode == "playstation";
        if (!sony && mode != "switch")
        {
            Log.LogWarning("Unknown icon set. Keeping Xbox prompts.");
            return;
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

    // PC button positions in glyph order 24..27 are bottom, top, left, right.
    static int Source(int i) => i switch
    {
        24 => 27, 27 => 24,
        25 when !sony => 26, 26 when !sony => 25,
        _ => i
    };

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

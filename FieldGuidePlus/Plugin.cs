using System;
using System.Collections.Generic;
using BepInEx;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;
using UnityEngine.UI;
using Guide = uDigiviceLibraryTopMainWindow;
using Object = UnityEngine.Object;

namespace FieldGuidePlus;

[BepInPlugin(Id, "FieldGuidePlus", "1.0.0")]
[BepInProcess("Digimon World Next Order.exe")]
public sealed class Plugin : BasePlugin
{
    const string Id = "SeiyaDev.DWNO.FieldGuidePlus";
    static ManualLogSource log;
    static readonly Dictionary<uint, Sprite> gray = new();
    static readonly Dictionary<int, uint> portraits = new();
    static readonly Dictionary<int, Sprite> applied = new();
    static bool failed;

    public override void Load()
    {
        log = Log;
        Harmony.CreateAndPatchAll(typeof(Plugin), Id);
    }

    [HarmonyPatch(typeof(Guide), "LoadDigimonIcon"), HarmonyPostfix]
    static void Loaded(Guide __instance, ParameterDigimonData __0, int __1)
    {
        if (failed || __0 == null || !__instance.m_CreateIconList) return;
        try
        {
            var images = __instance.m_iconImages;
            if (images == null || (uint)__1 >= (uint)images.Length) return;
            var image = images[__1];
            if (!image) return;
            var source = image.sprite;
            if (source && source != __instance.m_unknownSprite)
            {
                int key = source.GetInstanceID();
                var player = StorageData.m_playerData;
                if (player != null && !player.IsEvolutionFlag_ID(__0.m_id))
                    portraits[key] = __0.m_id;
                else portraits.Remove(key);
            }
            Refresh(image, __instance.m_unknownSprite);
        }
        catch (Exception ex) { Fail(__instance, ex); }
    }

    // The game can move existing sprites between rows without reloading them.
    [HarmonyPatch(typeof(Guide), "UpdateIconScroll"), HarmonyPostfix]
    static void Scrolled(Guide __instance)
    {
        if (failed) return;
        try
        {
            var images = __instance.m_iconImages;
            if (images == null) return;
            var unknown = __instance.m_unknownSprite;
            foreach (var image in images)
                if (image) Refresh(image, unknown);
        }
        catch (Exception ex) { Fail(__instance, ex); }
    }

    static void Refresh(Image image, Sprite unknown)
    {
        var source = image.sprite;
        int cell = image.GetInstanceID();
        if (!source || source == unknown || !portraits.TryGetValue(source.GetInstanceID(), out uint id))
        {
            Restore(image, cell);
            return;
        }
        if (!gray.TryGetValue(id, out var icon) || !icon)
        {
            icon = Grayscale(source);
            gray[id] = icon;
        }
        if (image.overrideSprite == icon) return;
        image.overrideSprite = icon;
        applied[cell] = icon;
    }

    static void Restore(Image image, int cell)
    {
        if (applied.Remove(cell, out var icon) && image.overrideSprite == icon)
            image.overrideSprite = null;
    }

    // Guide sprites use a full texture. Work on a private copy so the game
    // can still identify and release the original and reuse it in other menus.
    static Sprite Grayscale(Sprite source)
    {
        var original = source.texture;
        int w = original.width, h = original.height;
        var copy = new Texture2D(w, h, TextureFormat.RGBA32, false);
        try
        {
            var old = RenderTexture.active;
            var temp = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32);
            try
            {
                Graphics.Blit(original, temp);
                RenderTexture.active = temp;
                copy.ReadPixels(new Rect(0, 0, w, h), 0, 0, false);
            }
            finally
            {
                RenderTexture.active = old;
                RenderTexture.ReleaseTemporary(temp);
            }
            var pixels = copy.GetPixels32();
            var span = pixels.AsSpan();
            for (int i = 0; i < span.Length; i++)
            {
                var p = span[i];
                byte y = (byte)((54 * p.r + 183 * p.g + 19 * p.b + 128) >> 8);
                span[i] = new Color32(y, y, y, p.a);
            }
            copy.SetPixels32(pixels);
            copy.filterMode = original.filterMode;
            copy.wrapMode = TextureWrapMode.Clamp;
            copy.Apply(false, true);
            var pivot = source.pivot;
            var result = Sprite.Create(copy, source.rect, new Vector2(pivot.x / w, pivot.y / h),
                source.pixelsPerUnit, 0, SpriteMeshType.FullRect);
            if (!result) throw new InvalidOperationException("Unable to create Field Guide portrait.");
            return result;
        }
        catch { Object.Destroy(copy); throw; }
    }

    static void Fail(Guide guide, Exception ex)
    {
        failed = true;
        log.LogWarning(ex);
        Clear(guide);
    }

    [HarmonyPatch(typeof(Guide), "DeleteIconList"), HarmonyPrefix]
    static void Clear(Guide __instance)
    {
        var images = __instance.m_iconImages;
        if (images != null)
            foreach (var image in images)
                if (image) Restore(image, image.GetInstanceID());
        applied.Clear();
        portraits.Clear();
        foreach (var sprite in gray.Values)
        {
            if (!sprite) continue;
            var texture = sprite.texture;
            Object.Destroy(sprite);
            if (texture) Object.Destroy(texture);
        }
        gray.Clear();
    }

    [HarmonyPatch(typeof(Guide), "OnDestroy"), HarmonyPrefix]
    static void Destroyed(Guide __instance) => Clear(__instance);
}

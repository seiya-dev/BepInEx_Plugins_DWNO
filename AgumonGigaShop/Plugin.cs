using System;
using System.IO;
using System.Collections.Generic;
using BepInEx;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;
using Button = PadManager.BUTTON;
using Stock = Il2CppSystem.Collections.Generic.List<ParameterShopItemData>;
using Shop = uShopPanel.ShopType;

namespace AgumonGigaShop;

[BepInPlugin(Id, "AgumonGigaShop", "1.0.1")]
[BepInProcess("Digimon World Next Order.exe")]
public sealed partial class Plugin : BasePlugin
{
    const string Id = "SeiyaDev.DWNO.AgumonGigaShop";
    static readonly string[] Names = { "Recovery Items", "Battle Items", "Stat Chips", "Digivolution Items", "Food", "Pirate Items", "Leave" };
    static ManualLogSource log;
    static Session active;
    static string path;

    public override void Load()
    {
        log = Log;
        path = Path.Combine(Paths.ConfigPath, "AgumonGigaShop.cfg");
        try { if (!File.Exists(path)) File.WriteAllText(path, DefaultCatalog); }
        catch (Exception e) { log.LogWarning(e.Message); }
        Harmony.CreateAndPatchAll(typeof(Plugin), Id);
    }

    static Stock[] ReadStock()
    {
        var result = new Stock[Names.Length];
        var seen = new HashSet<uint>();
        int section = -1;
        foreach (var raw in File.Exists(path) ? File.ReadAllLines(path) : DefaultCatalog.Split('\n'))
        {
            var line = raw.Split('#',';')[0].Trim();
            if (line.Length == 0) continue;
            if (line.StartsWith("[") && line.EndsWith("]"))
            {
                section = Array.IndexOf(Names, line[1..^1]);
                if (section >= Names.Length - 1) section = -1;
                if (section >= 0) result[section] ??= new Stock();
                continue;
            }
            if (section < 0) continue;
            var parts = line.Split('=');
            if (parts.Length != 2 || !TryItemId(parts[0], out uint id) ||
                !int.TryParse(parts[1], out int price) || price < 0 || price > 9999999 ||
                seen.Contains(id))
            {
                log.LogWarning("Skipping shop entry " + line);
                continue;
            }
            var item = ParameterItemData.GetParam(id);
            if (item == null || item.m_id != id || item.m_kind < 0 || item.m_kind > 4 ||
                item.m_sortID < 0 || (price == 0 && item.m_price <= 0))
            {
                log.LogWarning("Unavailable shop item " + id);
                continue;
            }
            seen.Add(id);
            var list = result[section];
            list.Add(new ParameterShopItemData {
                m_id = id, m_itemID = id, m_price = price, m_sortID = item.m_sortID,
                m_buildID = 1943318420u, m_grade = 1, m_random = 100,
                m_scenarioEventFlagName = 4011245244u, m_soldOutFlag = 0, m_soldOutTime = 1
            });
        }
        return result;
    }

    // The game uses FNV-1 over ASCII item keys.
    static uint ItemId(string key)
    {
        uint hash = 2166136261u;
        foreach (char c in key)
            hash = unchecked(hash * 16777619u) ^ c;
        return hash;
    }

    static bool TryItemId(string input, out uint id)
    {
        string value = input.Trim();
        if (value.StartsWith("item_", StringComparison.OrdinalIgnoreCase))
        {
            id = ItemId(value.ToLowerInvariant());
            return true;
        }
        return value.StartsWith("0x", StringComparison.OrdinalIgnoreCase)
            ? uint.TryParse(value[2..], System.Globalization.NumberStyles.AllowHexSpecifier,
                System.Globalization.CultureInfo.InvariantCulture, out id)
            : uint.TryParse(value, out id);
    }

    // Only the four seasonal sellers at the Square. Never change the SELL panel.
    [HarmonyPatch(typeof(uShopPanel), "Open"), HarmonyPrefix]
    static bool Open(uShopPanel __instance, Shop __0, int __1)
    {
        if (__0 != Shop.BUY || __1 < 7 || __1 > 10 || active != null) return true;
        try
        {
            if (!__instance.m_itemPanel || !__instance.m_itemPanel.m_haveText) return true;
            active = new Session(__instance, __1);
            active.Show();
            __instance.enabled = true;
            return false;
        }
        catch (Exception e) { Reset(); log.LogError(e); return true; }
    }

    [HarmonyPatch(typeof(ShopItemData), "GetShopItemList"), HarmonyPrefix]
    static bool Lineup(int __0, ref Stock __result)
    {
        var s = active;
        if (s == null || s.Seller != __0 || s.Menu || !s.Panel) return true;
        __result = s.StockForSelection;
        return false;
    }

    // The game checks purchase quantity, previous purchases and stock writes separately.
    static bool Unlimited(int seller, uint item) =>
        active != null && !active.Menu && active.Panel && active.Seller == seller && Seasonal.Contains(item);

    [HarmonyPatch(typeof(ShopItemData), "isSoldOutItem"), HarmonyPrefix]
    static bool CheckLimit(ref int __0, ref uint __1, ref bool __result)
    {
        if (!Unlimited(__0, __1)) return true;
        __result = false;
        return false;
    }

    [HarmonyPatch(typeof(ShopItemData), "isSoldOutBuyItem"), HarmonyPrefix]
    static bool CheckSoldOut(ref int __0, ref uint __1, ref bool __result) =>
        CheckLimit(ref __0, ref __1, ref __result);

    [HarmonyPatch(typeof(ShopItemData), "SetSoldOutItemBuy"), HarmonyPrefix]
    static bool RecordPurchase(ref int __0, ref uint __1) => !Unlimited(__0, __1);

    [HarmonyPatch(typeof(uShopPanel), "Update"), HarmonyPrefix]
    static bool UpdateShop(uShopPanel __instance)
    {
        var s = active;
        if (s == null || s.Panel.Pointer != __instance.Pointer) return true;
        try
        {
            if (s.Menu) return s.Tick();
            if (__instance.m_enabelPanel) return true;
            // Keep the scenario callback pending while the player chooses another section.
            s.Show();
            return false;
        }
        catch (Exception e) { log.LogError(e); return Exit(__instance); }
    }

    static bool Exit(uShopPanel panel)
    {
        Reset();
        panel.m_enabelPanel = false;
        panel.m_shopPanelOpenStart = true;
        return true;
    }

    [HarmonyPatch(typeof(uShopPanel), "OnDestroy"), HarmonyPrefix]
    static void DestroyShop(uShopPanel __instance)
    {
        if (active?.Panel.Pointer == __instance.Pointer) Reset();
    }

    static void Reset()
    {
        var s = active;
        active = null;
        if (s?.Root != null) UnityEngine.Object.Destroy(s.Root);
    }

    sealed class Session
    {
        public readonly uShopPanel Panel;
        public readonly int Seller;
        readonly Stock[] catalogs = ReadStock();
        public Stock StockForSelection => catalogs[Index];
        public int Index;
        public bool Menu;
        public GameObject Root;
        int ready, pending = -1;
        Image cursor;
        RectTransform frameRect;
        readonly Text[] labels = new Text[Names.Length];
        Font font;
        bool Available(int i) => i == Names.Length-1 || catalogs[i]?.Count > 0;

        public Session(uShopPanel panel, int seller)
        {
            Panel = panel;
            Seller = seller;
            while (!Available(Index)) Index++;
            font = panel.m_itemPanel.m_haveText.font;
        }

        public void Show()
        {
            if (!Root) Build();
            Root.SetActive(true);
            Localize();
            Menu = true;
            Panel.m_enabelPanel = true;
            Panel.m_shopPanelOpenStart = true;
            ready = Time.frameCount + 2;
            Draw();
        }

        public bool Tick()
        {
            if (Time.frameCount < ready) return false;
            if (pending >= 0)
            {
                Index = pending;
                pending = -1;
                if (Index == Names.Length-1) return Exit(Panel);
                Root.SetActive(false);
                Menu = false;
                for (int i = 0; i < StockForSelection.Count; i++) StockForSelection[i].m_sellerNo = Seller;
                Panel.Open(Shop.BUY, Seller);
                return false;
            }
            int old = Index;
            int delta = PadManager.IsRepeat(Button.dUp) || PadManager.IsRepeat(Button.slUp) ? -1 :
                PadManager.IsRepeat(Button.dDown) || PadManager.IsRepeat(Button.slDown) ? 1 : 0;
            if (delta != 0)
                do { Index = (Index + delta + Names.Length) % Names.Length; } while (!Available(Index));
            bool click = Input.GetMouseButtonDown(0);
            var mouse = (Vector2)Input.mousePosition;
            int hover = -1;
            if ((click || mouse != lastMouse) && RectTransformUtility.ScreenPointToLocalPointInRectangle(frameRect, mouse, null, out var point) && point.x >= 6 && point.x <= 517)
                for (int i=0; i<labels.Length; i++)
                    if (Available(i) && Mathf.Abs(point.y + frameRect.rect.height / 2 - RowY(i)) < Step / 2)
                        Index = hover = i;
            lastMouse = mouse;
            if (old != Index) { Draw(); CriSoundManager.PlayCommonSe("S_005"); }
            if (PadManager.IsTrigger(Button.bCANCEL)) pending = Names.Length-1;
            else if (click ? hover >= 0 : PadManager.IsTrigger(Button.bOK)) pending = Index;
            if (pending >= 0) CriSoundManager.PlayCommonSe(pending == Names.Length-1 ? "S_002" : "S_001");
            return false;
        }
        Vector2 lastMouse = (Vector2)Input.mousePosition;

        void Draw()
        {
            cursor.rectTransform.anchoredPosition = new Vector2(0, RowY(Index));
            for (int i=0; i<labels.Length; i++)
                labels[i].color = Available(i) ? Color.white : Color.gray;
        }

        // Common selection window coordinates use a 960 x 540 reference canvas.
        const float Step = 32f;
        const float FramePadding = 10f;
        static float RowY(int i) => (Names.Length - 1) * Step / 2 - i * Step;

        static T Element<T>(Transform parent, string name, float width, float height, float y) where T : Graphic
        {
            var obj = new GameObject(name);
            var graphic = obj.AddComponent<T>();
            var rt = graphic.rectTransform;
            rt.SetParent(parent,false);
            rt.sizeDelta = new Vector2(width,height);
            rt.anchoredPosition = new Vector2(0,y);
            graphic.raycastTarget = false;
            return graphic;
        }

        // Birdramon can rebuild the common list. Use loaded sprites independently of its hierarchy.
        static Image Skin(Transform parent, string name, Sprite sprite, float width, float height, Color color)
        {
            var image = Element<Image>(parent, name, width, height, 0);
            image.color = color;
            if (sprite)
            {
                image.sprite = sprite;
                image.type = name == "Caption" ? Image.Type.Simple : Image.Type.Sliced;
            }
            return image;
        }
        // The game uses bitmap fonts. Size the actual glyphs in reference-canvas units.
        static void FitText(Text label, bool caption, ref float scale)
        {
            var rt = label.rectTransform;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            label.resizeTextForBestFit = false;
            label.alignment = caption ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft;
            if (!caption)
            {
                rt.pivot = new Vector2(0,.5f);
                rt.anchoredPosition = new Vector2(-232,rt.anchoredPosition.y);
            }
            var gen = label.cachedTextGeneratorForLayout;
            float unit = label.pixelsPerUnit;
            float top = float.NegativeInfinity, bottom = float.PositiveInfinity;
            if (unit > 0 && gen.Populate(label.text, label.GetGenerationSettings(rt.rect.size)))
            {
                var verts = gen.GetVerticesArray();
                for (int i=0; verts != null && i+3<verts.Length; i+=4)
                {
                    float a = verts[i].position.y, b = verts[i+2].position.y;
                    if (a == b) continue;
                    top = Mathf.Max(top, Mathf.Max(a,b));
                    bottom = Mathf.Min(bottom, Mathf.Min(a,b));
                }
            }
            bool measured = top > bottom;
            // Use the first row as the shared size so descenders never shrink a single row.
            if (scale <= 0)
                scale = measured ? Mathf.Min(1, (caption ? 32f : 13.5f)*unit/(top-bottom)) : .5f;
            rt.localScale = new Vector3(scale,scale,1);
            float glyphCenter = measured ? (top+bottom)*.5f*scale/unit : -8f;
            rt.anchoredPosition += new Vector2(0, (caption ? 2 : 0) - glyphCenter);
        }

        static Sprite frame, highlight, caption;

        static Material cursorMaterial;

        // The native list draws the cursor with additive blending over the frame.
        static void ApplyCursorMaterial(Image image)
        {
            if (!highlight) return;
            if (!cursorMaterial)
            {
                foreach (var material in Resources.FindObjectsOfTypeAll<Material>())
                {
                    if (!material || material.name != "ui_Additive") continue;
                    cursorMaterial = material;
                    break;
                }
            }
            if (cursorMaterial) image.material = cursorMaterial;
        }

        static void LoadSkin()
        {
            if (frame && highlight && caption) return;

            foreach (var sprite in Resources.FindObjectsOfTypeAll<Sprite>())
            {
                if (!sprite) continue;
                switch (sprite.name)
                {
                    case "ui_common_select_window_item03_3": frame = sprite; break;
                    case "ui_common_select_window_add_cursor": highlight = sprite; break;
                    case "ui_common_select_window_caption_base00": caption = sprite; break;
                }
                if (frame && highlight && caption) break;
            }
        }

        // Names are stable CFG section keys. Only the displayed labels follow the game locale.
        static string[] MenuLabels(int language, string evolution)
        {
            string Evo(string fallback) => string.IsNullOrWhiteSpace(evolution) ? fallback : evolution.Trim();
            return language switch
            {
                10 => new[] { Names[0], Names[1], Names[2], Evo("Digivolution") + " Items", Names[4], Names[5], Names[6] },
                22 => new[] { "回復アイテム", "戦闘アイテム", "能力アップチップ", Evo("進化") + "アイテム", "食べ物", "海賊アイテム", "やめる" },
                14 => new[] { "Objets de soin", "Objets de combat", "Puces de stats", "Objets de " + Evo("Digivolution").ToLowerInvariant(), "Nourriture", "Objets de pirate", "Quitter" },
                15 => new[] { "Heilitems", "Kampfitems", "Statuschips", "Items zur " + Evo("Digitation"), "Nahrung", "Piratengegenstände", "Verlassen" },
                21 => new[] { "Oggetti curativi", "Oggetti da battaglia", "Chip statistiche", "Oggetti per la " + Evo("Digievoluzione").ToLowerInvariant(), "Cibo", "Oggetti dei pirati", "Esci" },
                34 => new[] { "Objetos curativos", "Objetos de combate", "Chips de atributos", "Objetos de " + Evo("Digievolución").ToLowerInvariant(), "Comida", "Objetos piratas", "Salir" },
                42 => new[] { "Objetos de curación", "Objetos de combate", "Chips de atributos", "Objetos de " + Evo("Digievolución").ToLowerInvariant(), "Comida", "Objetos piratas", "Salir" },
                28 => new[] { "Itens de recuperação", "Itens de batalha", "Chips de atributos", "Itens de " + Evo("Digievolução").ToLowerInvariant(), "Comida", "Itens de pirata", "Sair" },
                23 => new[] { "회복 아이템", "전투 아이템", "능력치 강화 칩", Evo("진화") + " 아이템", "음식", "해적 아이템", "나가기" },
                41 => new[] { "回復道具", "戰鬥道具", "能力提升晶片", Evo("進化") + "道具", "食物", "海盜道具", "離開" },
                _ => Names
            };
        }

        Text hint;
        void Localize()
        {
            if (Language.s_LocalizeFont18) font = Language.s_LocalizeFont18;
            string evo = Language.m_language != null && Language.m_language.ContainsKey("lang_common")
                ? Language.GetString(1403431960u) : null;
            var display = MenuLabels((int)Language.systemLaungage, evo == Language.error_mes ? null : evo);
            float rowScale = 0;
            for (int i=0; i<labels.Length; i++)
            {
                var label = labels[i];
                label.rectTransform.anchoredPosition = new Vector2(0,RowY(i));
                label.font = font;
                label.text = display[i];
                FitText(label,false,ref rowScale);
            }
            hint.rectTransform.anchoredPosition = Vector2.zero;
            hint.font = font;
            hint.text = Language.GetStringWithButtonIcon(3134744343u);
            float hintScale = 0;
            FitText(hint,true,ref hintScale);
        }

        void Build()
        {
            LoadSkin();
            if (Language.s_LocalizeFont18) font = Language.s_LocalizeFont18;
            if (!font) throw new InvalidOperationException("Shop font unavailable");
            Root = new GameObject("AgumonGigaShop");
            var canvas = Root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 30000;
            var scaler = Root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(960,540);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            // Copy only visual resources. The original list and its input state stay untouched.
            var box = Skin(Root.transform,"Frame",frame,523.7f,Step * Names.Length + 2 * FramePadding, frame ? Color.white : new Color(.07f,.13f,.16f,.86f));
            var rect = frameRect = box.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0,1);
            rect.anchoredPosition = new Vector2(11,-18);
            cursor = Skin(rect,"Cursor",highlight,510,32, highlight ? new Color(.7872718f,.8455882f,.721237f,1) : new Color(.82f,.66f,.2f,.72f));
            ApplyCursorMaterial(cursor);
            for (int i=0; i<Names.Length; i++)
            {
                labels[i] = Element<Text>(rect,Names[i],460,Step,RowY(i));
                labels[i].fontSize = 18;
            }
            var strip = Skin(Root.transform,"Caption",caption,0,64,new Color(.127f,.15f,.162f,caption ? 1f : .65f));
            strip.rectTransform.anchorMin = Vector2.zero;
            strip.rectTransform.anchorMax = new Vector2(1,0);
            strip.rectTransform.anchoredPosition = new Vector2(0,14);
            hint = Element<Text>(strip.transform,"Commands",900,40,0);
            hint.fontSize = 18;
        }
    }
}

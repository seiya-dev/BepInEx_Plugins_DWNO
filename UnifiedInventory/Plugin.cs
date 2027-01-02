using System;
using BepInEx;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;
using Items = Il2CppSystem.Collections.Generic.List<ItemData>;
using Kind = ParameterItemData.KindIndexBit;
using Mode = uFieldItemPanel.Type;

namespace UnifiedInventory;

[BepInPlugin(Id, "UnifiedInventory", "1.0.1")]
[BepInProcess("Digimon World Next Order.exe")]
public sealed class Plugin : BasePlugin
{
    const string Id = "SeiyaDev.DWNO.UnifiedInventory";
    const uint ItemsLabel = 1488434183;
    const Kind Regular = Kind.KindBattleBit | Kind.KindOtherBit | Kind.KindRecoveryBit |
                         Kind.KindFoodBit | Kind.KindEvolutionBit;
    static ManualLogSource log;
    static Layout active;

    public override void Load()
    {
        log = Log;
        Harmony.CreateAndPatchAll(typeof(Plugin), Id);
    }

    // Before the first localization pass, the prefab still contains its lookup key.
    static string ResolveOriginalTitle(string text)
    {
        if (text != "item_category_0") return text;
        string title = Language.GetString(text);
        return string.IsNullOrEmpty(title) || title == Language.error_mes || title == text ? "Normal" : title;
    }

    // The game has already collected its five lists, but has not picked
    // the initial tab, sorted its entries or created any rows yet.
    [HarmonyPatch(typeof(uItemBase), "enablePanel")]
    [HarmonyPrefix]
    static void Open(uItemBase __instance, bool __0)
    {
        var panel = __instance.TryCast<uFieldItemPanel>();
        if (!panel) return;
        try
        {
            if (active != null && (!active.panel || active.panel == panel))
            {
                if (active.panel) active.Restore();
                active = null;
            }
            if (!__0) return;
            if (panel.m_type == Mode.Event)
            {
                // TalkMain uses the original category indices for item selection.
                if (!panel.m_tabCursorObject) return;
                var tab = panel.m_tabCursorObject.transform.parent.Find("Consumption/Text");
                if (!tab) return;
                var label = tab.GetComponent<Text>();
                if (!label) return;
                string title = ResolveOriginalTitle(label.text);
                if (title != label.text) label.text = title;
#if DEBUG_LOGS
                log.LogInfo($"Dialogue inventory opened with first tab '{title}'.");
#endif
                return;
            }
            if (panel.m_type is not (Mode.Care or Mode.Camp or Mode.Digivice)) return;
            var tabs = panel.m_itemTabList;
            if (tabs == null || tabs.Length != 5 || !panel.m_tabCursorObject) return;

            // Ask the game for one filtered view in bag order. Native navigation
            // skips empty lists, preserving indices 3 and 4 for Material and Valuable.
            var items = StorageData.m_ItemStorageData.GetItemListKindBit(Regular);
            if (items == null) return;
            int expected = (tabs[0]?.Count ?? 0) + (tabs[1]?.Count ?? 0) + (tabs[2]?.Count ?? 0);
            if (items.Count != expected)
            {
                log.LogWarning($"Unexpected inventory size ({items.Count}/{expected}). Keeping original tabs.");
                return;
            }
            // Share each ItemData so using or discarding food updates both views.
            var foodIds = new System.Collections.Generic.HashSet<uint>();
            var originalFood = tabs[1];
            if (originalFood != null)
                for (int i = 0; i < originalFood.Count; i++) foodIds.Add(originalFood[i].m_itemID);
            var ingredients = new Items();
            for (int i = 0; i < items.Count; i++)
            {
                var item = items[i];
                if (foodIds.Contains(item.m_itemID)) ingredients.Add(item);
            }
            if (ingredients.Count != (originalFood?.Count ?? 0)) return;
            var emptyEvolution = new Items();
            var layout = new Layout(panel);
            active = layout;
            layout.Apply();
            tabs[0] = items;
            tabs[1] = ingredients;
            tabs[2] = emptyEvolution;
            if (panel.m_lastTab == 2) panel.m_lastTab = 0;
            log.LogDebug($"Merged {items.Count} entries in {panel.m_type}.");
        }
        catch (Exception ex)
        {
            log.LogWarning(ex);
            if (active != null && active.panel == panel) { active.Restore(); active = null; }
        }
    }

    // Closing the bag normally writes every tab to storage. Only Items owns
    // the food rows. Drop the secondary view before either pass runs.
    [HarmonyPatch(typeof(uItemBase), "RemoveItemStorage")]
    [HarmonyPrefix]
    static void BeforeWrite(uItemBase __instance)
    {
        if (active == null || active.panel != __instance) return;
        var tabs = __instance.m_itemTabList;
        if (tabs != null && tabs.Length == 5 && tabs[2] != null && tabs[2].Count == 0)
            tabs[1] = tabs[2];
    }

    [HarmonyPatch(typeof(uItemBase), "SetMaterialTabObject")]
    [HarmonyPrefix]
    static void SelectTab(uItemBase __instance, ref int __0)
    {
        if (active != null && active.panel == __instance) active.Position(__0);
    }

    sealed class Layout
    {
        internal readonly uFieldItemPanel panel;
        readonly RectTransform first, food, material, valuable, cursor;
        readonly Transform evolution;
        readonly Text label;
        readonly string original;
        readonly bool showFood, showEvolution;
        readonly float size, offset, step;
        readonly Vector2[] positions, sizes;
        readonly RectTransform[] visible;

        internal Layout(uFieldItemPanel panel)
        {
            this.panel = panel;
            cursor = panel.m_tabCursorObject.GetComponent<RectTransform>();
            var root = cursor.parent;
            first = root.Find("Consumption").GetComponent<RectTransform>();
            material = root.Find("Material").GetComponent<RectTransform>();
            valuable = root.Find("Valuable").GetComponent<RectTransform>();
            food = root.Find("Food").GetComponent<RectTransform>();
            evolution = root.Find("Evolution");
            label = first.Find("Text").GetComponent<Text>();
            original = label.text;
            showFood = food.gameObject.activeSelf;
            showEvolution = evolution.gameObject.activeSelf;
            size = panel.m_tabSize;
            offset = panel.m_tabOffset;
            step = (valuable.anchoredPosition.x - material.anchoredPosition.x) * 5f / 4f;
            visible = new[] { first, food, material, valuable, cursor };
            positions = Array.ConvertAll(visible, r => r.anchoredPosition);
            sizes = Array.ConvertAll(visible, r => r.sizeDelta);
        }

        internal void Apply()
        {
            string title = Language.GetString(ItemsLabel);
            label.text = string.IsNullOrEmpty(title) || title == Language.error_mes ? "Items" : title;
            food.gameObject.SetActive(true);
            evolution.gameObject.SetActive(false);
            for (int i = 0; i < visible.Length; i++)
            {
                visible[i].sizeDelta = sizes[i] + new Vector2(step * 0.2f, 0);
                if (i < 4) visible[i].anchoredPosition = new Vector2((i - 1.5f) * step, positions[i].y);
            }
            panel.m_tabSize = 0;
            Position(panel.m_lastTab);
        }

        internal void Position(int tab)
        {
            int column = tab switch { 1 => 1, 3 => 2, 4 => 3, _ => 0 };
            float x = visible[column].anchoredPosition.x;
            panel.m_tabOffset = x;
            cursor.anchoredPosition = new Vector2(x, cursor.anchoredPosition.y);
        }

        internal void Restore()
        {
            panel.m_tabSize = size;
            panel.m_tabOffset = offset;
            if (!cursor) return;
            for (int i = 0; i < visible.Length; i++)
            {
                visible[i].anchoredPosition = positions[i];
                visible[i].sizeDelta = sizes[i];
            }
            label.text = ResolveOriginalTitle(original);
            food.gameObject.SetActive(showFood);
            evolution.gameObject.SetActive(showEvolution);
        }
    }
}

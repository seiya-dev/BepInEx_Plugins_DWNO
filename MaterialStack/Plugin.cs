using System;
using System.Collections.Generic;
using BepInEx;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using Bag = Il2CppSystem.Collections.Generic.List<ItemData>;
using Storage = ItemStorageData.StorageType;

namespace MaterialStack;

[BepInPlugin(Id, "MaterialStack", "1.0.0")]
[BepInProcess("Digimon World Next Order.exe")]
public sealed class Plugin : BasePlugin
{
    private const string Id = "SeiyaDev.DWNO.MaterialStack";
    private const int StackSize = 999;
    private const int SavedSlots = 200;
    private static ManualLogSource logger;

    public override void Load()
    {
        logger = Log;
        Harmony.CreateAndPatchAll(typeof(Plugin), Id);
        Log.LogInfo($"MaterialStack 1.0.0 loaded (stack size {StackSize})");
    }

    // The vanilla UI disables both quantity labels for materials and key items.
    // Restore only the material labels in the player's field inventory.
    private static void ShowCount(UnityEngine.UI.Text label, int count)
    {
        if (label == null) return;
        label.text = count.ToString(System.Globalization.CultureInfo.InvariantCulture);
        label.gameObject.SetActive(true);
    }

    [HarmonyPatch(typeof(uItemBase), "SetItemContent",
        new Type[] { typeof(uItemParts), typeof(ItemData), typeof(ParameterItemData), typeof(bool) },
        new ArgumentType[] { ArgumentType.Ref, ArgumentType.Ref, ArgumentType.Ref, ArgumentType.Normal })]
    [HarmonyPostfix]
    private static void AfterRow(uItemBase __instance, ref uItemParts __0,
        ref ItemData __1, ref ParameterItemData __2)
    {
        if (__0 == null || __1 == null || __2 == null || __1.m_itemNum <= 0 ||
            __instance.TryCast<uCarePanelItem>() == null || !__2.IsKindMaterial()) return;
        // CreateItem hides the normal quantity frame for materials and valuables.
        var frame = __0.m_base2;
        if (frame != null) frame.SetActive(true);
        ShowCount(__0.m_number, __1.m_itemNum);
    }

    // The selection overlay has a separate version with a quantity frame.
    [HarmonyPatch(typeof(uItemBase), "SetMaterialTabObject")]
    [HarmonyPostfix]
    private static void AfterMaterialTab(uItemBase __instance, ref int __0)
    {
        const int MaterialTab = 3;
        if (__0 != MaterialTab || __instance.TryCast<uCarePanelItem>() == null ||
            !__instance.m_materialTabObjectActive) return;
        var normal = __instance.m_scrollViewCursorImage;
        var plain = __instance.m_scrollViewCursorMaterial;
        if (normal == null || plain == null) return;
        plain.SetActive(false);
        normal.SetActive(true);
    }

    [HarmonyPatch(typeof(uItemBase), "MoveCursor")]
    [HarmonyPostfix]
    private static void AfterCursor(uItemBase __instance, int __0)
    {
        if (__0 < 0 || __instance.TryCast<uCarePanelItem>() == null) return;
        // MoveCursor uses its incoming index, including during sorting and tab changes.
        var list = __instance.m_itemList;
        if (list == null || __0 >= list.Count) return;
        var item = list[__0];
        if (item == null || item.m_itemID == Slot.Empty || item.m_itemNum <= 0) return;
        var param = ParameterItemData.GetParam(item.m_itemID);
        if (param == null || !param.IsKindMaterial()) return;
        var label = __instance.m_panel3ItemNumText;
        if (label == null) return;
        var panel = __instance.m_panel3ItemNumberBase;
        if (panel != null) panel.SetActive(true);
        ShowCount(label, item.m_itemNum);
        // Keep the game's cached count in sync when returning to the Normal tab.
        __instance.m_panel3ItemNum = item.m_itemNum;
    }

    // Resource nodes commit a whole list. Wait until the game has copied it.
    [HarmonyPatch(typeof(ItemStorageData), "SaveItemList",
        new Type[] { typeof(Storage), typeof(Bag) },
        new ArgumentType[] { ArgumentType.Normal, ArgumentType.Ref })]
    [HarmonyPostfix]
    private static void AfterPickup(ItemStorageData __instance, Storage __0)
    {
        if (__0 == Storage.MATERIAL) Apply(__instance);
    }

    // Scripted grants use the single-item overload with index -1.
    [HarmonyPatch(typeof(ItemStorageData), "SaveItemData", new Type[] { typeof(ItemData), typeof(int) })]
    [HarmonyPostfix]
    private static void AfterGrant(ItemStorageData __instance, ItemData __0, int __1)
    {
        if (__1 == -1 && __0 != null && __0.m_itemNum > 0)
            Apply(__instance, __0.m_itemID);
    }

    // Both 100-slot segments are present only after the extension is read.
    [HarmonyPatch(typeof(ItemStorageData), "ReadSaveDataUpdate002")]
    [HarmonyPostfix]
    private static void AfterRead(ItemStorageData __instance, bool __result)
    {
        if (__result) Apply(__instance);
    }

    [HarmonyPatch(typeof(ItemStorageData), "_RemoveMaterialOrKeyItem")]
    [HarmonyPrefix]
    private static bool BeforeRemove(ItemStorageData __instance, ItemData __0, int __1, Storage __2)
    {
        if (__2 != Storage.MATERIAL || __0 == null || __1 <= 0) return true;
        return !Apply(__instance, __0.m_itemID, __1);
    }

    private static bool Apply(ItemStorageData storage, uint target = Slot.Empty, int remove = 0)
    {
        try
        {
            var tables = storage.m_itemDataListTbl;
            if (tables == null || tables.Length <= (int)Storage.MATERIAL) return false;
            var bag = tables[(int)Storage.MATERIAL];
            if (bag == null || bag.Count == 0 || bag.Count > SavedSlots) return false;
            var rows = new ItemData[bag.Count];
            var before = new Slot[rows.Length];
            bool found = target == Slot.Empty;
            for (int i = 0; i < rows.Length; i++)
            {
                var item = rows[i] = bag[i];
                if (item == null) return false;
                uint id = item.m_itemID;
                int count = item.m_itemNum;
                if (count < 0 || (id == Slot.Empty) != (count == 0)) return false;
                before[i] = new Slot(id, count);
                if (id == target && (remove == 0 || count > 1)) found = true;
            }
            if (!found || (remove > 0 && target == Slot.Empty)) return false;
            Slot[] after = Pack(before, StackSize, target, remove);
            int k = 0;
            try
            {
                for (; k < rows.Length; k++)
                    if (before[k] != after[k]) Write(rows[k], after[k]);
            }
            catch
            {
                for (int i = k; i >= 0; i--)
                    if (before[i] != after[i]) Write(rows[i], before[i]);
                throw;
            }
            return true;
        }
        catch (Exception ex)
        {
            logger.LogError(ex);
            return false;
        }
    }

    private static void Write(ItemData row, Slot value)
    {
        row.m_itemID = value.Id;
        row.m_itemNum = value.Count;
    }

    internal readonly record struct Slot(uint Id, int Count)
    {
        public const uint Empty = uint.MaxValue;
    }

    // Never change a bundle ID into its base ID. Keep the first occurrence
    // of each stack in order, and leave the physical list length unchanged.
    internal static Slot[] Pack(Slot[] input, int max, uint target = Slot.Empty, int remove = 0)
    {
        var result = new Slot[input.Length];
        Array.Fill(result, new Slot(Slot.Empty, 0));
        var open = new Dictionary<uint, int>();
        int used = 0;
        foreach (var slot in input)
        {
            uint id = slot.Id;
            int count = slot.Count;
            if (id == Slot.Empty) continue;
            if (id == target && remove > 0)
            {
                int taken = Math.Min(remove, count);
                count -= taken;
                remove -= taken;
            }
            if (count == 0) continue;
            if (open.TryGetValue(id, out int index))
            {
                int n = Math.Min(count, max - result[index].Count);
                result[index] = new Slot(id, result[index].Count + n);
                count -= n;
                if (result[index].Count == max) open.Remove(id);
            }
            if (count == 0) continue;
            if (count < max) open[id] = used;
            result[used++] = new Slot(id, count);
        }
        return result;
    }
}

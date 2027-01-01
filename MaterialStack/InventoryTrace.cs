#if DEBUG_LOGS
using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx.Logging;
using HarmonyLib;
using Slot = MaterialStack.Plugin.Slot;
using Storage = ItemStorageData.StorageType;

namespace MaterialStack;

internal static class InventoryTrace
{
    static ManualLogSource log;

    internal static void Install(Harmony harmony, ManualLogSource logger)
    {
        log = logger;
        harmony.PatchAll(typeof(InventoryTrace));
    }

    // Only copy scalar values. The native lists and rows can be reused during a save.
    sealed record Snapshot(string Action, Dictionary<uint, int> Counts);

    static Dictionary<uint, int> PlayerCounts()
    {
        var items = StorageData.m_ItemStorageData.m_itemDataListTbl[(int)Storage.PLAYER];
        var counts = new Dictionary<uint, int>();
        for (int i = 0, n = items.Count; i < n; i++)
        {
            var row = items[i];
            if (row == null || row.m_itemID == Slot.Empty || row.m_itemNum <= 0) continue;
            uint id = row.m_itemID;
            counts[id] = counts.GetValueOrDefault(id) + row.m_itemNum;
        }
        return counts;
    }

    [HarmonyPatch(typeof(uShopPanelItem), "UpdateItemList", new[] { typeof(bool) })]
    [HarmonyPrefix]
    static void BeforeShop(uShopPanelItem __instance, bool __0, out Snapshot __state)
    {
        __state = null;
        if (!__0) return; // UI refresh without committing a transaction.
        try
        {
            var item = __instance.GetSelectItemData();
            var quantity = __instance.m_shopPanelNumChange;
            __state = new Snapshot($"shop {__instance.m_shopType} id=0x{item?.m_itemID:X8} " +
                $"qty={quantity?.m_num} cost={quantity?.m_totalMoney}", PlayerCounts());
        }
        catch (Exception ex) { log.LogWarning($"Shop trace: {ex.Message}"); }
    }

    [HarmonyPatch(typeof(uShopPanelItem), "UpdateItemList", new[] { typeof(bool) })]
    [HarmonyPostfix]
    static void AfterShop(Snapshot __state) => Report(__state);

    [HarmonyPatch(typeof(uItemPickPanel), "PickDefault")]
    [HarmonyPrefix]
    static void BeforeField(out Snapshot __state)
    {
        __state = null;
        try { __state = new Snapshot("field pickup", PlayerCounts()); }
        catch (Exception ex) { log.LogWarning($"Field trace: {ex.Message}"); }
    }

    [HarmonyPatch(typeof(uItemPickPanel), "PickDefault")]
    [HarmonyPostfix]
    static void AfterField(uItemPickPanel __instance, Snapshot __state)
    {
        try
        {
            var ids = __instance.m_itemIds;
            Report(__state, ids == null ? "unknown" : Ids((uint[])ids));
        }
        catch (Exception ex) { log.LogWarning($"Field result trace: {ex.Message}"); }
    }

    static void Report(Snapshot before, string ids = null)
    {
        if (before == null) return;
        try
        {
            var after = PlayerCounts();
            var changes = new List<string>();
            foreach (var id in before.Counts.Keys.Union(after.Keys))
            {
                int old = before.Counts.GetValueOrDefault(id), now = after.GetValueOrDefault(id);
                if (old != now) changes.Add($"0x{id:X8} {old}->{now}");
            }
            string request = ids == null ? before.Action : $"{before.Action} ids={ids}";
            string result = changes.Count == 0 ? "unchanged" : string.Join(", ", changes);
            log.LogInfo($"{DateTime.Now:HH:mm:ss.fff} {request} PLAYER {result}");
        }
        catch (Exception ex) { log.LogWarning($"Result trace: {ex.Message}"); }
    }

    static string Ids(uint[] ids) => "[" + string.Join(", ", ids.GroupBy(id => id)
        .Select(group => $"0x{group.Key:X8} x{group.Count()}")) + "]";

    internal static void Drops(uint point, uint[] taken, uint[] left, bool retry) =>
        log.LogInfo($"Point {point}: retry={retry} taken={Ids(taken)} left={Ids(left)}");

    internal static void Packing(Slot[] before, Slot[] after, uint target, int remove, bool pickup)
    {
        var action = pickup ? "pickup" : target == Slot.Empty ? "load" :
            remove > 0 ? $"remove 0x{target:X8} x{remove}" : $"grant 0x{target:X8}";
        int used = before.Count(s => s.Id != Slot.Empty);
        int packed = after.Count(s => s.Id != Slot.Empty);
        log.LogInfo($"MATERIAL {action}: slots={used}->{packed}/{before.Length} " +
            $"units={before.Sum(s => (long)s.Count)}->{after.Sum(s => (long)s.Count)}");
    }
}
#endif

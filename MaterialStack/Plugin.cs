using System;
using System.Reflection;
using DropArray = Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<uint>;
using System.Collections.Generic;
using BepInEx;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using Bag = Il2CppSystem.Collections.Generic.List<ItemData>;
using Storage = ItemStorageData.StorageType;

namespace MaterialStack;

[BepInPlugin(Id, "MaterialStack", "1.0.2")]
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
        var roll = FindMaterialRoll();
        if (roll == null)
        {
            Log.LogError("No unique PickMaterial callback found. MaterialStack disabled.");
            return;
        }
        var harmony = new Harmony(Id);
        harmony.Patch(roll, new HarmonyMethod(typeof(Plugin), nameof(BeginRoll)),
            new HarmonyMethod(typeof(Plugin), nameof(FinishRoll)));
        harmony.PatchAll(typeof(Plugin));
#if DEBUG_LOGS
        InventoryTrace.Install(harmony, Log);
        Log.LogInfo($"Inventory diagnostics enabled. Callback {roll.DeclaringType?.Name}.{roll.Name}");
#endif
        Log.LogInfo($"MaterialStack 1.0.2 loaded (stack size {StackSize})");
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

    // Only the two gathering checks may use room inside stacks. Keep the
    // normal free-slot count for the HUD, shops and every other caller.
    [ThreadStatic] private static uItemPickPanel gathering;

    [HarmonyPatch(typeof(uItemPickPanel), "PickMaterial")]
    [HarmonyPrefix, HarmonyPriority(Priority.First)]
    private static void BeginPickupCheck(uItemPickPanel __instance) => gathering = __instance;

    [HarmonyPatch(typeof(uItemPickPanel), "PickMaterial")]
    [HarmonyFinalizer]
    private static void EndPickupCheck() => gathering = null;

    [HarmonyPatch(typeof(uItemPickPanel), "GetRequestItemPickCount")]
    [HarmonyPrefix, HarmonyPriority(Priority.First)]
    private static void BeginQuantityCheck(uItemPickPanel __instance)
    {
        gathering = __instance;
        estimatingYield = true;
    }

    [HarmonyPatch(typeof(uItemPickPanel), "GetRequestItemPickCount")]
    [HarmonyFinalizer]
    private static void EndQuantityCheck()
    {
        gathering = null;
        estimatingYield = false;
    }

    // Exact drops only live until the next load. The game saves its own attempt count.
    private sealed record Remainder(int NaturalAttempts, int Spent, int BatchSize, uint[] Ids);
    [ThreadStatic] private static int attemptsBefore;
    private static readonly Dictionary<uint, Remainder> pending = new();
    [ThreadStatic] private static uItemPickPanel rolling;
    [ThreadStatic] private static bool estimatingYield;

    private static Slot[] Snapshot(ItemStorageData storage)
    {
        int capacity = storage.GetTypeMaxNum(Storage.MATERIAL);
        var bag = storage.m_itemDataListTbl[(int)Storage.MATERIAL];
        if (capacity <= 0 || capacity > SavedSlots || bag == null || bag.Count < capacity) return null;
        var slots = new Slot[capacity];
        for (int i = 0; i < capacity; i++)
        {
            var item = bag[i];
            if (item == null || item.m_itemNum < 0 ||
                (item.m_itemID == Slot.Empty) != (item.m_itemNum == 0)) return null;
            slots[i] = new Slot(item.m_itemID, item.m_itemNum);
        }
        return slots;
    }

    [HarmonyPatch(typeof(ItemStorageData), "GetEmptyNum", new Type[] { typeof(Storage) })]
    [HarmonyPostfix]
    private static void CheckStackRoom(ItemStorageData __instance, Storage __0, ref int __result)
    {
        if (__0 != Storage.MATERIAL || gathering == null || __result < 0 || (!estimatingYield && __result > 0)) return;
        try
        {
            var point = gathering.m_targetItemPickPoint?.TryCast<ItemPickPointTimeRebirth>();
            if (point == null || point.remainderPickCount <= 0) return;
            var slots = Snapshot(__instance);
            if (slots == null) return;
            uint[] ids;
            if (pending.TryGetValue(point.id, out var saved))
                ids = saved.Ids;
            else
            {
                var data = point.m_parameterMaterialPickPointData;
                if (data == null) return;
                int n = data.GetItemDataLength();
                if (n <= 0 || n > 8) return;
                ids = new uint[n];
                for (int i = 0; i < n; i++) ids[i] = data.GetItemData(i).id;
            }
            // Let the native yield calculation run before limiting it by available space.
            if (Split(slots, ids).taken.Length > 0) __result = estimatingYield ? SavedSlots : 1;
        }
        catch (Exception ex) { logger.LogWarning(ex); }
    }

    // The callback rolls the loot (including OneHitResource), assigns m_itemIds,
    // then requests the material list before copying the IDs and showing the result.
    [HarmonyPatch(typeof(uItemPickPanel), "GetRequestItemPickCount")]
    [HarmonyPostfix]
    private static void ExpectDrop(uItemPickPanel __instance, ref int __result)
    {
        rolling = __instance;
        var point = __instance.m_targetItemPickPoint?.TryCast<ItemPickPointTimeRebirth>();
        attemptsBefore = point == null ? 0 : point.remainderPickCount;
        // A zero-size request consumes the reserved visit without rolling extra items.
        if (point != null && pending.ContainsKey(point.id)) __result = 0;
    }

    [HarmonyPatch(typeof(ItemStorageData), "GetItemListKindBit",
        new Type[] { typeof(Storage), typeof(ParameterItemData.KindIndexBit) })]
    [HarmonyPostfix]
    private static void FilterDrops(ItemStorageData __instance, Storage __0, ParameterItemData.KindIndexBit __1, Bag __result)
    {
        if (rolling == null || __0 != Storage.MATERIAL || (int)__1 != 32) return;
        pickupBuffer = __result;
        var panel = rolling;
        rolling = null;
        try
        {
            var point = panel.m_targetItemPickPoint?.TryCast<ItemPickPointTimeRebirth>();
            if (point == null || point.m_materialPickPointData == null) return;
            uint key = point.id;
            pending.TryGetValue(key, out var saved);
            uint[] drops = saved?.Ids ?? (uint[])panel.m_itemIds;
            if (drops == null || drops.Length == 0) return;
            var slots = Snapshot(__instance);
            if (slots == null) return;
            var (taken, left) = Split(slots, drops);
#if DEBUG_LOGS
            InventoryTrace.Drops(key, taken, left, saved != null);
#endif
            if (saved == null && left.Length == 0) return;
            int attempts = saved?.NaturalAttempts ?? Math.Max(0, point.remainderPickCount);
            panel.m_itemIds = new DropArray(taken);
            // OneHitResource can consume multiple attempts in one batch.
            // Keep a partially used attempt available, with no extra attempts on retries.
            int spent = saved?.Spent ?? Math.Max(0, attemptsBefore - attempts);
            int batchSize = saved?.BatchSize ?? drops.Length;
            int restored = (int)(((long)spent * left.Length + batchSize - 1) / batchSize);
            if (left.Length == 0) pending.Remove(key);
            else pending[key] = new Remainder(attempts, spent, batchSize, left);
            point.m_materialPickPointData.m_remainderPickCount = attempts + restored;
#if DEBUG_LOGS
            logger.LogInfo($"Point {key}: attempts {attemptsBefore} -> {attempts + restored}");
#endif
        }
        catch (Exception ex) { logger.LogError(ex); }
    }

    [HarmonyPatch(typeof(ItemPickPointTimeRebirth), "Rebirth")]
    [HarmonyPostfix]
    private static void OnRespawn(ItemPickPointTimeRebirth __instance) => pending.Remove(__instance.id);

    [HarmonyPatch(typeof(StorageData), "InitializePlayerData")]
    [HarmonyPostfix]
    private static void OnNewGame() => ResetPending();

    [HarmonyPatch(typeof(StorageData), "ClearSaveDataForRetryNewGame")]
    [HarmonyPostfix]
    private static void OnRetry() => ResetPending();

    private static void ResetPending()
    {
        rolling = gathering = null;
        pickupBuffer = null;
        attemptsBefore = 0;
        estimatingYield = false;
        pending.Clear();
    }

    // Shops and ordinary pickups also call SaveItemList(ref List<ItemData>).
    // Leave that shared native method untouched. Only the material callback
    // appends drops to this temporary list, then copies up to the bag limit.
    [ThreadStatic] private static Bag pickupBuffer;

    // IL2CPP can renumber the closure and its callback between builds.
    private static MethodInfo FindMaterialRoll()
    {
        const BindingFlags visibility = BindingFlags.Public | BindingFlags.NonPublic;
        MethodInfo match = null;
        foreach (var type in typeof(uItemPickPanel).GetNestedTypes(visibility))
        foreach (var method in type.GetMethods(visibility | BindingFlags.Instance | BindingFlags.DeclaredOnly))
        {
            if (!method.Name.StartsWith("_PickMaterial_b__", StringComparison.Ordinal) ||
                method.ReturnType != typeof(void) || method.GetParameters().Length != 0) continue;
            if (match != null) return null;
            match = method;
        }
        return match;
    }

    private static void BeginRoll()
    {
        rolling = null;
        pickupBuffer = null;
    }

    private static void FinishRoll()
    {
        var buffer = pickupBuffer;
        pickupBuffer = null;
        rolling = null;
        if (buffer == null) return;
        bool applied = Apply(StorageData.m_ItemStorageData, pickup: buffer);
#if DEBUG_LOGS
        logger.LogInfo($"Material pickup: buffer={buffer.Count}, packed={applied}");
#endif
    }

    // Scripted grants use the single-item overload with index -1.
    [HarmonyPatch(typeof(ItemStorageData), "SaveItemData", new Type[] { typeof(ItemData), typeof(int) })]
    [HarmonyPostfix]
    private static void AfterGrant(ItemStorageData __instance, ItemData __0, int __1)
    {
        if (__1 == -1 && __0 != null && __0.m_itemNum > 0 &&
            ParameterItemData.GetParam(__0.m_itemID)?.IsKindMaterial() == true)
            Apply(__instance, __0.m_itemID);
    }

    // Both 100-slot segments are present only after the extension is read.
    [HarmonyPatch(typeof(ItemStorageData), "ReadSaveDataUpdate002")]
    [HarmonyPostfix]
    private static void AfterRead(ItemStorageData __instance, bool __result)
    {
        if (!__result) return;
        ResetPending();
        Apply(__instance);
    }

    [HarmonyPatch(typeof(ItemStorageData), "_RemoveMaterialOrKeyItem")]
    [HarmonyPrefix]
    private static bool BeforeRemove(ItemStorageData __instance, ItemData __0, int __1, Storage __2)
    {
        if (__2 != Storage.MATERIAL || __0 == null || __1 <= 0) return true;
        return !Apply(__instance, __0.m_itemID, __1);
    }

    private static bool Apply(ItemStorageData storage, uint target = Slot.Empty, int remove = 0, Bag pickup = null)
    {
        try
        {
            var tables = storage.m_itemDataListTbl;
            if (tables == null || tables.Length <= (int)Storage.MATERIAL) return false;
            var bag = tables[(int)Storage.MATERIAL];
            if (bag == null || bag.Count == 0 || bag.Count > SavedSlots) return false;
            int capacity = pickup == null ? bag.Count : storage.GetTypeMaxNum(Storage.MATERIAL);
            if (capacity <= 0 || capacity > bag.Count) return false;
            var rows = new ItemData[capacity];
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
            // The game already committed the first capacity entries. Only
            // recover the tail that did not fit before stacking.
            var input = before;
            if (pickup != null && pickup.Count > capacity)
            {
                input = new Slot[pickup.Count];
                before.CopyTo(input, 0);
                for (int i = capacity; i < input.Length; i++)
                {
                    var item = pickup[i];
                    if (item == null || item.m_itemNum <= 0 || item.m_itemID == Slot.Empty) return false;
                    input[i] = new Slot(item.m_itemID, item.m_itemNum);
                }
            }
            Slot[] after = Pack(input, StackSize, target, remove);
            if (after.Length > capacity && after[capacity].Id != Slot.Empty)
            {
                logger.LogWarning("Material batch exceeds bag capacity.");
                return false;
            }
#if DEBUG_LOGS
            InventoryTrace.Packing(before, after, target, remove, pickup != null);
#endif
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

    // Each unit either fits a stack of its own ID, opens one free slot,
    // or remains at the node. Preserve the order of both output sequences.
    internal static (uint[] taken, uint[] left) Split(Slot[] slots, uint[] drops)
    {
        int empty = 0;
        var room = new Dictionary<uint, int>();
        foreach (var s in slots)
        {
            if (s.Id == Slot.Empty) { empty++; continue; }
            room.TryGetValue(s.Id, out int n);
            room[s.Id] = n + Math.Max(0, StackSize - s.Count);
        }
        var taken = new List<uint>();
        var left = new List<uint>();
        foreach (uint id in drops)
        {
            room.TryGetValue(id, out int free);
            if (free == 0 && empty > 0) { empty--; free = StackSize; }
            if (free == 0) { left.Add(id); continue; }
            room[id] = free - 1;
            taken.Add(id);
        }
        return (taken.ToArray(), left.ToArray());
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

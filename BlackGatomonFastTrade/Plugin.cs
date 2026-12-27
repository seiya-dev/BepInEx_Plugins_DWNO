using System;
using System.Globalization;
using System.Text.RegularExpressions;
using BepInEx;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;

namespace BlackGatomonFastTrade;

[BepInPlugin(Id, "BlackGatomonFastTrade", "1.0.0")]
[BepInProcess("Digimon World Next Order.exe")]
public sealed class Plugin : BasePlugin
{
    const string Id = "SeiyaDev.DWNO.BlackGatomonFastTrade";
    static BepInEx.Logging.ManualLogSource log;
    public override void Load()
    {
        log = Log;
        Harmony.CreateAndPatchAll(typeof(Plugin), Id);
    }

    sealed class Reward
    {
        public readonly int Rate;
        public readonly string Event;
        public readonly string Key;
        public readonly uint[] Items;
        public Reward(int rate, string block, string key, params uint[] items)
        {
            Rate = rate;
            Event = block;
            Key = key;
            Items = items;
        }
    }

    const uint Red = 0x056A0703, Dark = 0x066A08FF, Blue = 0x066A08F8;
    static readonly Reward[] rewards = {
        new(2000, "EVENT060", "EV_SUB_3130_030_0080", Red, Dark, Blue),
        new(5000, "EVENT070", "EV_SUB_3130_030_0090", Red, 0x066A08FD, 0x066A08FC),
        new(5000, "EVENT080", "EV_SUB_3130_030_0090", Dark, 0x066A08FE, 0x066A08F9),
        new(5000, "EVENT090", "EV_SUB_3130_030_0090", Blue, 0x066A08FB, 0x066A08FA),
        new(10000, "EVENT100", "EV_SUB_3130_030_0100", 0x066A08F5)
    };

    // Match the removal records and
    // following dialogue before handling any additional sets. Never edit the script.
    static Reward Match(CCsvbVForm form, CCsvbVForm.SCsvbVRecAccessInfo record)
    {
        var bytes = form.m_CsvbBinary;
        // GET_MONEY, ADD_INT_AREA, SET_MONEY. The amount precedes SET_MONEY.
        int p = (int)form.GetVRecDataPos(record) - 4;
        if (p < 76 || p > bytes.Length - 28) return null;
        uint Word(int at) => (uint)(bytes[at] | bytes[at+1]<<8 | bytes[at+2]<<16 | bytes[at+3]<<24);
        uint rate = Word(p);
        // A manual sale pays first, then removes one copy of the selected item.
        if (rate == 300 && p <= bytes.Length - 92)
        {
            uint id = Word(p - 16);
            if (Word(p + 12) != id || Word(p + 16) != 1) return null;
            foreach (var set in rewards)
                if (Array.IndexOf(set.Items, id) >= 0
                    && form.GetStringValueInVRec(Word(p + 80)) == "EV_SUB_3130_010"
                    && form.GetStringValueInVRec(Word(p + 84)) == "EVENT120"
                    && form.GetStringValueInVRec(Word(p + 88)) == "OUT_SUB_3130")
                    return new Reward(300, "EVENT120", "EV_SUB_3130_030_0150", id);
            return null;
        }
        foreach (var r in rewards)
        {
            int start = p - 12 - 64 * r.Items.Length;
            if (rate != r.Rate || start < 0) continue;
            int i = 0;
            for (; i < r.Items.Length; i++)
                if (Word(start + 64*i) != r.Items[i] || Word(start + 64*i + 4) != 1) break;
            if (i == r.Items.Length && form.GetStringValueInVRec(Word(p+16)) == "EV_SUB_3130_010"
                && form.GetStringValueInVRec(Word(p+20)) == r.Event
                && form.GetStringValueInVRec(Word(p+24)) == "ST_SUB_3130") return r;
        }
        return null;
    }

    static int Count(ItemStorageData bag, uint id) =>
        bag.GetItemData(ItemStorageData.StorageType.PLAYER, ref id)?.m_itemNum ?? 0;

    static void SellRemaining(Reward r, ItemStorageData bag, PlayerData player)
    {
        int sets = int.MaxValue;
        var before = new int[r.Items.Length];
        for (int i = 0; i < before.Length; i++)
            sets = Math.Min(sets, before[i] = Count(bag, r.Items[i]));
        // The game has already taken the first automatic set, but the manual
        // removal command still needs one item after SET_MONEY.
        if (r.Event == "EVENT120") sets--;
        if (sets <= 0) return;
        int payment = checked(sets * r.Rate);
        try
        {
            for (int i = 0; i < before.Length; i++)
            {
                bag.AddItemPlayer(r.Items[i], -sets);
                if (Count(bag, r.Items[i]) != before[i] - sets)
                    throw new InvalidOperationException("Unexpected pirate item count");
            }
        }
        catch
        {
            for (int i = 0; i < before.Length; i++)
            {
                int missing = before[i] - Count(bag, r.Items[i]);
                if (missing > 0) bag.AddItemPlayer(r.Items[i], missing);
            }
            throw;
        }
        player.AddMoney(payment);
    }

    static string message;
    static int credited;

    [HarmonyPatch(typeof(CScenarioScript), "CmdExeSetMoney"), HarmonyPrefix]
    static void Before(CScenarioScript __instance, CCsvbVForm.SCsvbVRecAccessInfo __0,
        out (Reward reward, uint balance) __state)
    {
        message = null;
        __state = default;
        try
        {
            var r = Match(__instance.Csvb, __0);
            if (r != null) __state = (r, StorageData.m_playerData.GetMoney());
        }
        catch (Exception e) { log.LogWarning(e.Message); }
    }

    [HarmonyPatch(typeof(CScenarioScript), "CmdExeSetMoney"), HarmonyPostfix]
    static void After((Reward reward, uint balance) __state)
    {
        var r = __state.reward;
        if (r == null) return;
        try
        {
            var player = StorageData.m_playerData;
            SellRemaining(r, StorageData.m_ItemStorageData, player);
            credited = (int)player.GetMoney() - (int)__state.balance;
            if (credited >= 0 && credited != r.Rate) message = r.Key;
        }
        catch (Exception e) { log.LogWarning(e.Message); }
    }

    static readonly Regex Number = new(@"[0-9０-９]+(?:[., \u00a0][0-9０-９]+)*");
    static string Format(string text, int amount)
    {
        return Number.Replace(text, m => {
            var original = m.Value;
            int sep = original.IndexOfAny(new[] { ',', '.', ' ', '\u00a0' });
            var digits = amount.ToString(CultureInfo.InvariantCulture);
            // The single-item message starts at 300, without a thousands separator.
            string separator = sep >= 0 ? original[sep].ToString() : (int)Language.systemLaungage switch
            {
                10 => ",",
                15 or 21 or 28 => ".",
                14 or 34 => "\u00a0",
                42 => " ",
                _ => ""
            };
            if (separator.Length > 0)
                for (int i = digits.Length - 3; i > 0; i -= 3)
                    digits = digits.Insert(i, separator);
            if (original[0] >= '０')
            {
                var chars = digits.ToCharArray();
                for (int i = 0; i < chars.Length; i++) chars[i] = (char)(chars[i] + '０' - '0');
                digits = new string(chars);
            }
            return digits;
        }, 1);
    }

    // EventCommand.LanguageConversion passes the dialogue key as the second argument.
    [HarmonyPatch(typeof(Language), "GetString", new Type[] { typeof(string), typeof(string) }), HarmonyPostfix]
    static void Display(string __1, ref string __result)
    {
        if (message != null && __1 == message && !string.IsNullOrEmpty(__result))
            __result = Format(__result, credited);
    }
}

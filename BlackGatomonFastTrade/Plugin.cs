using System;
using System.Globalization;
using System.Text.RegularExpressions;
using BepInEx;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using UnityEngine;

namespace BlackGatomonFastTrade;

[BepInPlugin(Id, "BlackGatomonFastTrade", "1.0.2")]
[BepInProcess("Digimon World Next Order.exe")]
public sealed class Plugin : BasePlugin
{
    // DWNO uses Unity's Unknown slot for Latin American Spanish (ns).
    const SystemLanguage SpanishLatinAmerica = SystemLanguage.Unknown;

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
    // Highest priority first. Each reward retains the game's item order.
    static readonly Reward[] rewards = {
        new(10000, "EVENT100", "EV_SUB_3130_030_0100", 0x066A08F5),
        new(5000, "EVENT070", "EV_SUB_3130_030_0090", Red, 0x066A08FD, 0x066A08FC),
        new(5000, "EVENT080", "EV_SUB_3130_030_0090", Dark, 0x066A08FE, 0x066A08F9),
        new(5000, "EVENT090", "EV_SUB_3130_030_0090", Blue, 0x066A08FB, 0x066A08FA),
        new(2000, "EVENT060", "EV_SUB_3130_030_0080", Red, Dark, Blue)
    };

    // Check both the removal records and the following dialogue.
    static Reward Match(CCsvbVForm form, CCsvbVForm.SCsvbVRecAccessInfo record)
        => MatchPayment(form, (int)form.GetVRecDataPos(record) - 4);

    // GET_MONEY, ADD_INT_AREA, SET_MONEY. The amount precedes SET_MONEY.
    static Reward MatchPayment(CCsvbVForm form, int p)
    {
        var bytes = form.m_CsvbBinary;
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

    // ST_SUB_3130 restarts after each turn-in. Let the original script skip
    // a lower-priority branch before it spends any flags or awards money.
    [HarmonyPatch(typeof(CScenarioScript), "CmdIfCmpItemNum"), HarmonyPostfix]
    static void Prioritize(CScenarioScript __instance, CCsvbVForm.SCsvbVRecAccessInfo __0,
        ref CScenarioScriptBase.RetVal __result)
    {
        if (__result != CScenarioScriptBase.RetVal.TRUE) return;
        try
        {
            var form = __instance.Csvb;
            var bytes = form.m_CsvbBinary;
            int first = (int)form.GetVRecDataPos(__0);
            // Each three-item branch has three 12-byte comparisons, three
            // 64-byte removals and 12 bytes of money commands before the rate.
            const int rateOffset = 3 * 12 + 3 * 64 + 12;
            if (first < 0 || first > bytes.Length - rateOffset - 28) return;
            uint Word(int at) => (uint)(bytes[at] | bytes[at+1]<<8 | bytes[at+2]<<16 | bytes[at+3]<<24);
            if (Word(first) is not (Red or Dark or Blue)) return;
            var current = MatchPayment(form, first + rateOffset);
            if (current == null || current.Items.Length != 3) return;
            for (int i = 0; i < 3; i++)
            {
                int pos = first + i * 12;
                if (Word(pos) != current.Items[i] || Word(pos + 4) != 5 || Word(pos + 8) != 1) return;
            }

            var bag = StorageData.m_ItemStorageData;
            foreach (var candidate in rewards)
            {
                if (candidate == current) return;
                if (Array.TrueForAll(candidate.Items, id => Count(bag, id) > 0))
                {
                    __result = CScenarioScriptBase.RetVal.FALSE;
                    return;
                }
            }
        }
        catch (Exception e) { log.LogWarning(e.Message); }
    }

    static int SellRemaining(Reward r, ItemStorageData bag, PlayerData player)
    {
        int sets = int.MaxValue;
        var before = new int[r.Items.Length];
        for (int i = 0; i < before.Length; i++)
            sets = Math.Min(sets, before[i] = Count(bag, r.Items[i]));
        // The game has already taken the first automatic set, but the manual
        // removal command still needs one item after SET_MONEY.
        if (r.Event == "EVENT120") sets--;
        if (sets <= 0) return 0;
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
        return sets;
    }

    static string message;
    static int saleTotal;

    [HarmonyPatch(typeof(CScenarioScript), "CmdExeSetMoney"), HarmonyPrefix]
    static void Before(CScenarioScript __instance, CCsvbVForm.SCsvbVRecAccessInfo __0,
        out Reward __state)
    {
        message = null;
        __state = default;
        try
        {
            __state = Match(__instance.Csvb, __0);
        }
        catch (Exception e) { log.LogWarning(e.Message); }
    }

    [HarmonyPatch(typeof(CScenarioScript), "CmdExeSetMoney"), HarmonyPostfix]
    static void After(Reward __state)
    {
        var r = __state;
        if (r == null) return;
        try
        {
            int extra = SellRemaining(r, StorageData.m_ItemStorageData, StorageData.m_playerData);
            // The script pays for one unit. Quote the full batch even at the Bit cap.
            if (extra == 0) return;
            saleTotal = checked((extra + 1) * r.Rate);
            message = r.Key;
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
            string separator = sep >= 0 ? original[sep].ToString() : Language.systemLaungage switch
            {
                SystemLanguage.English => ",",
                SystemLanguage.German or SystemLanguage.Italian or SystemLanguage.Portuguese => ".",
                SystemLanguage.French or SystemLanguage.Spanish => "\u00a0",
                SpanishLatinAmerica => " ",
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
            __result = Format(__result, saleTotal);
    }
}

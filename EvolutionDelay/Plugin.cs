using System;
using BepInEx;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;

namespace EvolutionDelay;

[BepInPlugin(Id, "EvolutionDelay", "1.0.0")]
[BepInProcess("Digimon World Next Order.exe")]
public sealed class Plugin : BasePlugin
{
    const string Id = "SeiyaDev.DWNO.EvolutionDelay";
    const int DelayMinutes = 60;
    const int MinutesPerDay = 1440;
    const uint NoEvolution = uint.MaxValue;

    sealed class Delay
    {
        public uint Form, Generation;
        public double Started;
        public bool Skipped;
    }

    static readonly Delay[] pending = new Delay[2];
    static ManualLogSource log;

    public override void Load()
    {
        log = Log;
        Harmony.CreateAndPatchAll(typeof(Plugin), Id);
        log.LogInfo($"EvolutionDelay loaded ({DelayMinutes} in-game minutes per partner)");
    }

    // Use the world clock, independent of training bonuses to biological age.
    static double Now(WorldData world) =>
        (double)world.m_totalDay * MinutesPerDay + world.m_time;

    [HarmonyPatch(typeof(PartnerCtrl), "StartEvolution", new[] { typeof(uint), typeof(bool) })]
    [HarmonyPostfix]
    static void Evolved(PartnerCtrl __instance, uint __0, bool __1)
    {
        var data = __instance.m_data;
        if (data == null || (uint)data.m_no >= pending.Length) return;
        int slot = data.m_no;
        pending[slot] = null;
        if (__1 || __0 == NoEvolution) return; // Explicit item evolution.
        var partner = StorageData.GetPartnerData((AppInfo.PARTNER_NO)slot);
        var world = StorageData.m_worldData;
        if (world == null || partner?.m_commonData?.m_baseID != __0) return;
        pending[slot] = new Delay {
            Form = __0, Generation = partner.m_GenerationNum, Started = Now(world)
        };
        log.LogInfo($"Partner {slot + 1} evolved to {__0}. Automatic evolution paused.");
    }

    // Only the no-argument overload selects a natural evolution in the field.
    [HarmonyPatch(typeof(PartnerCtrl), "CheckEvolution", new Type[0])]
    [HarmonyPrefix]
    static bool Check(PartnerCtrl __instance, ref uint __result)
    {
        if (pending[0] == null && pending[1] == null) return true;
        var data = __instance.m_data;
        if (data == null || (uint)data.m_no >= pending.Length) return true;
        int slot = data.m_no;
        var delay = pending[slot];
        if (delay == null) return true;
        var partner = data.m_partnerData;
        var world = StorageData.m_worldData;
        if (partner == null || world == null || !Active(delay, partner, Now(world)))
        {
            pending[slot] = null;
            return true;
        }
        delay.Skipped = true;
        __result = NoEvolution;
        return false;
    }

    static bool Active(Delay delay, PlayerData.PartnerData partner, double now) =>
        partner.m_lifetime > 0 && partner.m_GenerationNum == delay.Generation &&
        partner.m_commonData?.m_baseID == delay.Form &&
        now >= delay.Started && now - delay.Started < DelayMinutes;

    // Older partners are normally checked only when their age changes.
    // Invalidate only the field's cached check after a deferred check expires.
    [HarmonyPatch(typeof(MainGameField), "_EvolutionCheck"), HarmonyPrefix]
    static void Resume(MainGameField __instance)
    {
        if (pending[0] == null && pending[1] == null) return;
        var world = StorageData.m_worldData;
        if (world == null) return;
        double now = Now(world);
        for (int i = 0; i < pending.Length; i++)
        {
            var delay = pending[i];
            if (delay == null || (now >= delay.Started && now - delay.Started < DelayMinutes)) continue;
            pending[i] = null;
            if (!delay.Skipped || now < delay.Started) continue;
            var partner = StorageData.GetPartnerData((AppInfo.PARTNER_NO)i);
            var ages = __instance.m_partnerLastAge;
            if (partner?.m_GenerationNum == delay.Generation && partner.m_commonData?.m_baseID == delay.Form &&
                ages != null && ages.Length > i && partner.m_age > 0)
                ages[i] = -1;
        }
    }

    [HarmonyPatch(typeof(StorageData), "_ReadGameData"), HarmonyPrefix]
    static void ResetOnLoad() => Array.Clear(pending, 0, pending.Length);

    [HarmonyPatch(typeof(StorageData), "InitializePlayerData"), HarmonyPrefix]
    static void ResetOnNewGame() => Array.Clear(pending, 0, pending.Length);
}


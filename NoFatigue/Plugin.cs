using BepInEx;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using PartnerData = PlayerData.PartnerData;

namespace NoFatigue;

[BepInPlugin(Id, "NoFatigue", "1.0.0")]
[BepInProcess("Digimon World Next Order.exe")]
public sealed class Plugin : BasePlugin
{
    const string Id = "SeiyaDev.DWNO.NoFatigue";

    public override void Load()
    {
        Harmony.CreateAndPatchAll(typeof(Plugin), Id);
        Log.LogInfo("NoFatigue ready.");
    }

    [HarmonyPatch(typeof(PartnerData), nameof(PartnerData.SetFatigue))]
    [HarmonyPrefix]
    static void SetZero(ref int __0) => __0 = 0;

    [HarmonyPatch(typeof(PartnerData), nameof(PartnerData.AddFatigue))]
    [HarmonyPrefix]
    static void PreventGain(PartnerData __instance, ref int __0)
    {
        __instance.m_fatigue = 0;
        __0 = 0;
    }

    // Battles accumulate fatigue separately before applying it to partner data.
    [HarmonyPatch(typeof(PartnerCtrl), nameof(PartnerCtrl.AddFatigue))]
    [HarmonyPrefix]
    static void PreventBattleGain(PartnerCtrl __instance, ref int __0)
    {
        __instance.m_battleFatigue = 0;
        __0 = 0;
    }

    [HarmonyPatch(typeof(PartnerCtrl), nameof(PartnerCtrl.Initialize))]
    [HarmonyPrefix]
    static void ClearLoadedFatigue(DigimonGameData __0)
    {
        var partner = __0?.m_partnerData;
        if (partner != null) partner.m_fatigue = 0;
    }

    // Catch direct field changes during the game's periodic fatigue update.
    [HarmonyPatch(typeof(PartnerCtrl), "_UpdateFeelParamFatigue")]
    [HarmonyPostfix]
    static void ClearFatigue(PartnerCtrl __instance)
    {
        if (__instance.m_battleFatigue != 0) __instance.m_battleFatigue = 0;
        var partner = __instance.gameData?.m_partnerData;
        if (partner != null && partner.m_fatigue != 0) partner.m_fatigue = 0;
    }
}

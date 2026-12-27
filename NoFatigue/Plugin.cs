using BepInEx;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using PartnerData = PlayerData.PartnerData;

namespace NoFatigue;

[BepInPlugin(Id, "NoFatigue", "1.0.1")]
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

    // The result screen caches its own fatigue gain before calling AddFatigue.
    // Leave the first six arguments (stat gains) untouched.
    [HarmonyPatch(typeof(uResultPanelDigimonBase), nameof(uResultPanelDigimonBase.SetRiseData))]
    [HarmonyPrefix]
    static void PreventResultFatigue(uResultPanelDigimonBase __instance, ref int __6)
    {
        __6 = 0;
        var partner = __instance.m_partnerCtrl?.gameData?.m_partnerData;
        if (partner != null) partner.m_fatigue = 0;
    }

    // Battle results read the counter directly before SetRiseData.
    [HarmonyPatch(typeof(uResultPanelDigimon), nameof(uResultPanelDigimon.UpdateStatus))]
    [HarmonyPrefix]
    static void ClearBattleResult(uResultPanelDigimon __instance)
    {
        var ctrl = __instance.m_partnerCtrl;
        if (ctrl) ctrl.m_battleFatigue = 0;
    }

    [HarmonyPatch(typeof(uResultPanelDigimonBase), nameof(uResultPanelDigimonBase.SetRiseData))]
    [HarmonyPostfix]
    static void ResetGauge(uResultPanelDigimonBase __instance)
    {
        const int fatigue = 6;
        var start = __instance.m_defaultValues;
        var gain = __instance.m_riseValues;
        if (start != null && start.Length > fatigue) start[fatigue] = 0;
        if (gain != null && gain.Length > fatigue) gain[fatigue] = 0;

        var slider = __instance.m_slider;
        if (!slider) return;
        slider.normalizedValue = 0f;
        // The results slider has a separate two-unit marker even at zero.
        var marker = slider.handleRect;
        if (marker && marker != slider.transform && slider.normalizedValue == 0f)
            marker.gameObject.SetActive(false);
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

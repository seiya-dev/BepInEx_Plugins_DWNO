using UnityEngine;
using UnityEngine.UI;
using BepInEx;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using System;
using static PlayerData;
using Il2CppInterop.Runtime.InteropTypes.Arrays;

namespace BigStats;

[BepInPlugin(GUID, PluginName, PluginVersion)]
[BepInProcess("Digimon World Next Order.exe")]
public class Plugin : BasePlugin
{
    internal const string GUID = "SeiyaDev.DWNO.BigStats";
    internal const string PluginName = "BigStats";
    internal const string PluginVersion = "1.2.1";

    private const int OriginalHpMpCap = 99_999;
    private const int OriginalStatCap = 9_999;

    private const int HpMpCap = 999_999;
    private const int StatCap = 99_999;

    // Registration narrows these stats to Int16 before the native clamp.
    // Repair only the registered copy, while the partner still has full Int32 values.
    [HarmonyPatch(typeof(VsBattleData), nameof(VsBattleData.RegisterDigimon))]
    [HarmonyPostfix]
    public static void RegisterDigimon_Postfix(VsBattleData __instance, bool __result,
        int __0, AppInfo.PARTNER_NO __1)
    {
        if (!__result) return;

        var partners = StorageData.m_playerData?.m_partners;
        var team = __instance.DigimonDataArray;
        int partnerIndex = (int)__1;
        if (partners == null || (uint)partnerIndex >= partners.Length ||
            team == null || (uint)__0 >= team.Length) return;

        var source = partners[partnerIndex]?.m_commonData;
        if (source == null) return;
        var entry = team[__0];
        if (entry.id != source.m_baseID) return;

        if (source.m_forcefulness > OriginalStatCap) entry.SetForcefulness(OriginalStatCap);
        if (source.m_robustness > OriginalStatCap) entry.SetRobustness(OriginalStatCap);
        if (source.m_cleverness > OriginalStatCap) entry.SetCleverness(OriginalStatCap);
        if (source.m_rapidity > OriginalStatCap) entry.SetRapidity(OriginalStatCap);
        team[__0] = entry;
    }

    private static int AddCapped(int current, int delta, int cap)
    {
        return (int)Math.Clamp((long)current + delta, int.MinValue, cap);
    }

    [HarmonyPatch(typeof(DigimonCommonData), "SetDefaultParameter")]
    [HarmonyPostfix]
    public static void SetDefaultParameter_Postfix(DigimonCommonData __instance)
    {
        var d = __instance;
        var stats = ParameterDigimonData.GetParam(d.m_baseID);
        if (stats == null) return;

        // Preserve the game's minimums and all unrelated initialization.
        if (d.m_hpMax == OriginalHpMpCap && stats.m_hp > d.m_hpMax)
            d.m_hp = d.m_hpMax = Math.Min(stats.m_hp, HpMpCap);
        if (d.m_mpMax == OriginalHpMpCap && stats.m_mp > d.m_mpMax)
            d.m_mp = d.m_mpMax = Math.Min(stats.m_mp, HpMpCap);
        if (d.m_forcefulness == OriginalStatCap && stats.m_forcefulness > d.m_forcefulness)
            d.m_forcefulness = Math.Min(stats.m_forcefulness, StatCap);
        if (d.m_robustness == OriginalStatCap && stats.m_robustness > d.m_robustness)
            d.m_robustness = Math.Min(stats.m_robustness, StatCap);
        if (d.m_cleverness == OriginalStatCap && stats.m_cleverness > d.m_cleverness)
            d.m_cleverness = Math.Min(stats.m_cleverness, StatCap);
        if (d.m_rapidity == OriginalStatCap && stats.m_rapidity > d.m_rapidity)
            d.m_rapidity = Math.Min(stats.m_rapidity, StatCap);
    }

    public struct Pools
    {
        public int Hp, Mp;
    }

    // Save the pools before the native skill can apply the original cap.
    [HarmonyPatch(typeof(DigimonCtrl), "SetTensionAbnormal")]
    [HarmonyPrefix]
    public static void SetTensionAbnormal_Prefix(DigimonCtrl __instance, out Pools __state)
    {
        var d = __instance.m_data?.m_commonData;
        __state = new Pools { Hp = d?.m_hp ?? 0, Mp = d?.m_mp ?? 0 };
    }

    private static int BoostedMax(int origin, float rate)
        => (int)Math.Clamp(origin * rate, 0f, (float)HpMpCap);

    private static int ApplyBoost(int before, int heal, int max, int boosted)
    {
        // Direct healing precedes the one-time bonus of half the pre-boost max.
        int healed = heal > 0 ? (int)Math.Min(max, (long)before + heal) : before;
        return (int)MathF.Min(healed + max * 0.5f, boosted);
    }

    [HarmonyPatch(typeof(DigimonCtrl), "SetTensionAbnormal")]
    [HarmonyPostfix]
    public static void SetTensionAbnormal_Postfix(DigimonCtrl __instance, bool __result, Pools __state)
    {
        if (!__result) return;
        var data = __instance.m_data;
        var d = data.m_commonData;
        var skill = ParameterHighTensionSkill.GetParam(data.m_defaultData.m_highTension);
        if (skill == null) return;

        if (skill.m_maxHpTime > 0 && d.m_hp == OriginalHpMpCap)
        {
            int boosted = BoostedMax(__instance.m_originHp, __instance.m_maxHpRate);
            if (boosted > OriginalHpMpCap)
                d.m_hp = ApplyBoost(__state.Hp, skill.m_healHp, d.m_hpMax, boosted);
        }
        if (skill.m_maxMpTime > 0 && d.m_mp == OriginalHpMpCap)
        {
            int boosted = BoostedMax(__instance.m_originMp, __instance.m_maxMpRate);
            if (boosted > OriginalHpMpCap)
                d.m_mp = ApplyBoost(__state.Mp, skill.m_healMp, d.m_mpMax, boosted);
        }
    }

    [HarmonyPatch(typeof(DigimonCtrl), "UpdateAbnormal")]
    [HarmonyPostfix]
    public static void UpdateAbnormal_Postfix(DigimonCtrl __instance)
    {
        var d = __instance.m_data?.m_commonData;
        if (d == null || (d.m_hpMax != OriginalHpMpCap && d.m_mpMax != OriginalHpMpCap)) return;
        var timers = d.m_BattleTensionAbnormaly;
        const int hp = (int)ParameterAttackData.TensionAbnormalIndex.Abnormal_HPMaxUp;
        const int mp = (int)ParameterAttackData.TensionAbnormalIndex.Abnormal_MPMaxUp;
        if (timers == null || timers.Length <= mp) return;
        // Never heal on frame updates. Let the original code handle expiration.
        if (d.m_hpMax == OriginalHpMpCap && timers[hp] > 0)
            d.m_hpMax = Math.Max(OriginalHpMpCap, BoostedMax(__instance.m_originHp, __instance.m_maxHpRate));
        if (d.m_mpMax == OriginalHpMpCap && timers[mp] > 0)
            d.m_mpMax = Math.Max(OriginalHpMpCap, BoostedMax(__instance.m_originMp, __instance.m_maxMpRate));
    }


    // Preserve the native order of single-precision operations and truncate after capping.
    private static int ExEValue(int first, int second, int baseStat, float trustBonus, float rate, int cap)
    {
        float total = (first + second + baseStat * trustBonus) * rate;
        return (int)MathF.Min(total, cap);
    }

    // InitializeMiracle calls InitializeMiracleDefault. Apply the correction only once.
    [HarmonyPatch(typeof(DigimonGameData), "InitializeMiracleDefault")]
    [HarmonyPostfix]
    public static void InitializeMiracleDefault_Postfix(DigimonGameData __instance, uint digimonID,
        Il2CppReferenceArray<DigimonGameData> partnerData, float abilityRate)
    {
        if (partnerData == null || partnerData.Length < 2 || !float.IsFinite(abilityRate))
            return;

        var a = partnerData[0]?.m_commonData;
        var b = partnerData[1]?.m_commonData;
        var d = __instance.m_commonData;
        var stats = __instance.m_defaultData;
        var player = StorageData.m_playerData;
        if (a == null || b == null || d == null || stats == null || player == null ||
            d.Pointer == a.Pointer || d.Pointer == b.Pointer)
            return;

        float bonus = player.m_partnersTrust * 0.5f * 0.01f;
        // The game initializes both pools to full. Only replace values at the old limits.
        if (d.m_hpMax == OriginalHpMpCap)
            d.m_hp = d.m_hpMax = ExEValue(a.m_hpMax, b.m_hpMax, stats.m_hp, bonus, abilityRate, HpMpCap);
        if (d.m_mpMax == OriginalHpMpCap)
            d.m_mp = d.m_mpMax = ExEValue(a.m_mpMax, b.m_mpMax, stats.m_mp, bonus, abilityRate, HpMpCap);
        if (d.m_forcefulness == OriginalStatCap)
            d.m_forcefulness = ExEValue(a.m_forcefulness, b.m_forcefulness, stats.m_forcefulness, bonus, abilityRate, StatCap);
        if (d.m_robustness == OriginalStatCap)
            d.m_robustness = ExEValue(a.m_robustness, b.m_robustness, stats.m_robustness, bonus, abilityRate, StatCap);
        if (d.m_cleverness == OriginalStatCap)
            d.m_cleverness = ExEValue(a.m_cleverness, b.m_cleverness, stats.m_cleverness, bonus, abilityRate, StatCap);
        if (d.m_rapidity == OriginalStatCap)
            d.m_rapidity = ExEValue(a.m_rapidity, b.m_rapidity, stats.m_rapidity, bonus, abilityRate, StatCap);
    }


    public override void Load()
    {
        // Plugin startup logic
        Log.LogInfo($"Plugin {GUID} is loaded!");
        try
        {
            Il2CppInterop.Runtime.Injection.ClassInjector.RegisterTypeInIl2Cpp<DigitBackground>();
            digitEffectReady = true;
        }
        catch (Exception ex)
        {
            Log.LogWarning("Care and battle backgrounds unavailable: " + ex.Message);
        }
        Harmony.CreateAndPatchAll(typeof(Plugin));
    }

    // Each extra digit adds 12 UI units. Keep the edges nearest the slash fixed.
    private static bool digitEffectReady;
    private const float DigitWidth = 12f;

    private static Image FindImage(Transform parent, string path)
    {
        var child = parent.Find(path);
        return child ? child.GetComponent<Image>() : null;
    }

    private static void ExtendBackground(Image image, Sprite sprite, bool growRight)
    {
        if (!image || !sprite || image.sprite == sprite) return;
        var rect = image.rectTransform;
        float extra = sprite.rect.width - rect.sizeDelta.x;
        if (Math.Abs(extra - DigitWidth) > 0.1f) return;
        image.sprite = sprite;
        rect.sizeDelta = new Vector2(sprite.rect.width, rect.sizeDelta.y);
        var pos = rect.anchoredPosition;
        pos.x += extra * (growRight ? rect.pivot.x : rect.pivot.x - 1f);
        rect.anchoredPosition = pos;
    }

    [HarmonyPatch(typeof(uPartnerStatusPanelStatus), "SetStatus")]
    [HarmonyPostfix]
    private static void FitPartnerStatus(uPartnerStatusPanelStatus __instance)
    {
        var images = __instance.transform.Find("Base/Image");
        if (!images) return;
        var age = FindImage(images, "Age_Base");
        var hp = FindImage(images, "HP_Current_Base");
        if (!age || !age.sprite || !hp || !hp.sprite) return;

        // Reuse the five-digit sprite before switching HP and MP to the age sprite.
        if (hp.sprite != age.sprite)
            for (int i = 1; i <= 4; i++)
                ExtendBackground(FindImage(images, "Number_Base_" + i), hp.sprite, false);

        ExtendBackground(hp, age.sprite, false);
        ExtendBackground(FindImage(images, "HP_Max_Base"), age.sprite, true);
        ExtendBackground(FindImage(images, "MP_Current_Base"), age.sprite, false);
        ExtendBackground(FindImage(images, "MP_Max_Base"), age.sprite, true);
    }

    [HarmonyPatch(typeof(uCarePanel), "enablePanel")]
    [HarmonyPostfix]
    private static void FitCare(uCarePanel __instance, bool __0)
    {
        if (!digitEffectReady || !__0 || __instance.m_hpmpPanel == null) return;
        foreach (var panel in __instance.m_hpmpPanel)
        {
            if (!panel) continue;
            foreach (string row in new[] { "HP", "MP" })
            {
                var parent = panel.transform.Find(row);
                if (!parent) continue;
                var current = FindImage(parent, "Base1");
                var maximum = FindImage(parent, "Base2");
                if (!current || !maximum) continue;

                // Move each value and its background together. Use fixed targets
                // so reopening Care never accumulates offsets.
                SetCareX(parent.Find("Mark"), -80f);
                SetCareX(parent.Find("slash"), 21f);
                SetCareX(current.transform, 19f);
                SetCareX(parent.Find(row + "_Value_Current"), -21.7f);
                SetCareX(maximum.transform, 94f);
                SetCareX(parent.Find(row + "_Value_Max"), 60.5f);
                AttachDigits(current);
                AttachDigits(maximum);
            }
        }
    }

    private static void SetCareX(Transform field, float x)
    {
        if (!field) return;
        var rect = field.GetComponent<RectTransform>();
        if (!rect) return;
        var pos = rect.anchoredPosition;
        pos.x = x;
        rect.anchoredPosition = pos;
    }

    private static void AttachDigits(Image image)
    {
        if (!image || image.GetComponent<DigitBackground>()) return;
        image.gameObject.AddComponent<DigitBackground>();
        image.SetVerticesDirty();
    }

    [HarmonyPatch(typeof(uBattlePanelDigimon), "enablePanel")]
    [HarmonyPostfix]
    private static void FitBattle(uBattlePanelDigimon __instance, bool __0)
    {
        if (!digitEffectReady || !__0) return;
        var panel = FindImage(__instance.transform, "Panel");
        if (!panel) return;
        AttachDigits(panel);
        foreach (string path in new[] { "HP/HP_Value", "MP/MP_Value" })
        {
            var field = __instance.transform.Find(path);
            if (!field) continue;
            var rect = field.GetComponent<RectTransform>();
            var scale = rect.localScale;
            const float width = 5f / 6f;
            if (Math.Abs(scale.x - 1f) > 0.001f) continue;
            var pos = rect.anchoredPosition;
            pos.x += (1f - width) * rect.rect.width * (1f - rect.pivot.x);
            rect.anchoredPosition = pos;
            scale.x = width;
            rect.localScale = scale;
        }
    }


    private static readonly string[] ResultFields = { "HP", "MP", "Attack", "Defense", "Wisdom", "Speed" };

    [HarmonyPatch(typeof(uResultPanelDigimon), "enablePanel")]
    [HarmonyPostfix]
    private static void FitBattleResults(uResultPanelDigimon __instance, bool __0)
    {
        if (!digitEffectReady || !__0) return;
        var backgrounds = __instance.transform.Find("Value_Base");
        if (!backgrounds) return;
        foreach (var field in ResultFields)
            AttachDigits(FindImage(backgrounds, field));
    }

    [HarmonyPatch(typeof(uResultPanelDigimonBase), "SetRiseData")]
    [HarmonyPostfix]
    public static void SetRiseData_Postfix(uResultPanelDigimonBase __instance)
    {
        var before = __instance.m_defaultValues;
        var rise = __instance.m_riseValues;
        var stats = __instance.m_partnerCtrl?.m_data?.m_partnerData?.m_commonData;
        if (stats == null || before == null || before.Length < 6 ||
            rise == null || rise.Length < 6) return;

        // SetRiseData clips the UI at the original limits but applies the
        // full reward to PartnerData. Only repair those clipped entries.
        var texts = __instance.m_riseTexts;
        for (int i = 0; i < 6; i++)
        {
            int oldCap = i < 2 ? OriginalHpMpCap : OriginalStatCap;
            if ((long)before[i] + rise[i] != oldCap) continue;

            int current = i switch
            {
                0 => stats.m_hpMax,
                1 => stats.m_mpMax,
                2 => stats.m_forcefulness,
                3 => stats.m_robustness,
                4 => stats.m_cleverness,
                _ => stats.m_rapidity
            };
            if (current <= oldCap) continue;
            rise[i] = current - before[i];
            if (texts != null && i < texts.Length && texts[i])
                texts[i].text = rise[i].ToString("+0;-0;+0");
        }
    }

    [HarmonyPatch(typeof(DigimonCtrl), "CommonParameterUp", new Type[] { typeof(Il2CppStructArray<int>) })]
    [HarmonyPrefix]
    public static bool CommonParameterUp_Prefix(Il2CppStructArray<int> up, DigimonCtrl __instance)
    {
        DigimonCommonData commonData = __instance.m_data.m_commonData;
        commonData.m_hpMax = AddCapped(commonData.m_hpMax, up[0], HpMpCap);
        commonData.m_mpMax = AddCapped(commonData.m_mpMax, up[1], HpMpCap);
        commonData.m_forcefulness = AddCapped(commonData.m_forcefulness, up[2], StatCap);
        commonData.m_robustness = AddCapped(commonData.m_robustness, up[3], StatCap);
        commonData.m_cleverness = AddCapped(commonData.m_cleverness, up[4], StatCap);
        commonData.m_rapidity = AddCapped(commonData.m_rapidity, up[5], StatCap);
        return false;
    }

    [HarmonyPatch(typeof(PartnerData), "SetDiathesisHp")]
    [HarmonyPrefix]
    public static bool SetDiathesisHp_Prefix(int _value, PartnerData __instance)
    {
        __instance.m_diathesisHp = Math.Min(_value, HpMpCap);
        return false;
    }

    [HarmonyPatch(typeof(DigimonCommonData), "SetHpMax")]
    [HarmonyPrefix]
    public static bool SetHpMax_Prefix(int value, DigimonCommonData __instance)
    {
        __instance.m_hpMax = Math.Min(value, HpMpCap);
        return false;
    }

    [HarmonyPatch(typeof(DigimonCommonData), "AddHpMax")]
    [HarmonyPrefix]
    public static bool AddHpMax_Prefix(int value, DigimonCommonData __instance)
    {
        __instance.m_hpMax = AddCapped(__instance.m_hpMax, value, HpMpCap);
        return false;
    }

    [HarmonyPatch(typeof(PartnerData), "SetDiathesisMp")]
    [HarmonyPrefix]
    public static bool SetDiathesisMp_Prefix(int _value, PartnerData __instance)
    {
        __instance.m_diathesisMp = Math.Min(_value, HpMpCap);
        return false;
    }

    [HarmonyPatch(typeof(DigimonCommonData), "SetMpMax")]
    [HarmonyPrefix]
    public static bool SetMpMax_Prefix(int value, DigimonCommonData __instance)
    {
        __instance.m_mpMax = Math.Min(value, HpMpCap);
        return false;
    }

    [HarmonyPatch(typeof(DigimonCommonData), "AddMpMax")]
    [HarmonyPrefix]
    public static bool AddMpMax_Prefix(int value, DigimonCommonData __instance)
    {
        __instance.m_mpMax = AddCapped(__instance.m_mpMax, value, HpMpCap);
        return false;
    }

    [HarmonyPatch(typeof(PartnerData), "SetDiathesisForcefulness")]
    [HarmonyPrefix]
    public static bool SetDiathesisForcefulness_Prefix(int _value, PartnerData __instance)
    {
        __instance.m_diathesisForcefulness = Math.Min(_value, StatCap);
        return false;
    }

    [HarmonyPatch(typeof(DigimonCommonData), "SetForcefulness")]
    [HarmonyPrefix]
    public static bool SetForcefulness_Prefix(int value, DigimonCommonData __instance)
    {
        __instance.m_forcefulness = Math.Min(value, StatCap);
        return false;
    }

    [HarmonyPatch(typeof(DigimonCommonData), "AddForcefulness")]
    [HarmonyPrefix]
    public static bool AddForcefulness_Prefix(int value, DigimonCommonData __instance)
    {
        __instance.m_forcefulness = AddCapped(__instance.m_forcefulness, value, StatCap);
        return false;
    }

    [HarmonyPatch(typeof(PartnerData), "SetDiathesisRobustness")]
    [HarmonyPrefix]
    public static bool SetDiathesisRobustness_Prefix(int _value, PartnerData __instance)
    {
        __instance.m_diathesisRobustness = Math.Min(_value, StatCap);
        return false;
    }

    [HarmonyPatch(typeof(DigimonCommonData), "SetRobustness")]
    [HarmonyPrefix]
    public static bool SetRobustness_Prefix(int value, DigimonCommonData __instance)
    {
        __instance.m_robustness = Math.Min(value, StatCap);
        return false;
    }

    [HarmonyPatch(typeof(DigimonCommonData), "AddRobustness")]
    [HarmonyPrefix]
    public static bool AddRobustness_Prefix(int value, DigimonCommonData __instance)
    {
        __instance.m_robustness = AddCapped(__instance.m_robustness, value, StatCap);
        return false;
    }

    [HarmonyPatch(typeof(PartnerData), "SetDiathesisCleverness")]
    [HarmonyPrefix]
    public static bool SetDiathesisCleverness_Prefix(int _value, PartnerData __instance)
    {
        __instance.m_diathesisCleverness = Math.Min(_value, StatCap);
        return false;
    }

    [HarmonyPatch(typeof(DigimonCommonData), "SetCleverness")]
    [HarmonyPrefix]
    public static bool SetCleverness_Prefix(int value, DigimonCommonData __instance)
    {
        __instance.m_cleverness = Math.Min(value, StatCap);
        return false;
    }

    [HarmonyPatch(typeof(DigimonCommonData), "AddCleverness")]
    [HarmonyPrefix]
    public static bool AddCleverness_Prefix(int value, DigimonCommonData __instance)
    {
        __instance.m_cleverness = AddCapped(__instance.m_cleverness, value, StatCap);
        return false;
    }

    [HarmonyPatch(typeof(PartnerData), "SetDiathesisRapidity")]
    [HarmonyPrefix]
    public static bool SetDiathesisRapidity_Prefix(int _value, PartnerData __instance)
    {
        __instance.m_diathesisRapidity = Math.Min(_value, StatCap);
        return false;
    }

    [HarmonyPatch(typeof(DigimonCommonData), "SetRapidity")]
    [HarmonyPrefix]
    public static bool SetRapidity_Prefix(int value, DigimonCommonData __instance)
    {
        __instance.m_rapidity = Math.Min(value, StatCap);
        return false;
    }

    [HarmonyPatch(typeof(DigimonCommonData), "AddRapidity")]
    [HarmonyPrefix]
    public static bool AddRapidity_Prefix(int value, DigimonCommonData __instance)
    {
        __instance.m_rapidity = AddCapped(__instance.m_rapidity, value, StatCap);
        return false;
    }
}

// Modify only the original Image. Visibility, fades and lifetime stay with the game.
public sealed class DigitBackground : BaseMeshEffect
{
    public DigitBackground(IntPtr pointer) : base(pointer) { }

    public override void ModifyMesh(VertexHelper mesh)
    {
        if (!isActiveAndEnabled || mesh == null || mesh.currentVertCount != 4) return;
        UIVertex lo = default, hi = default;
        mesh.PopulateUIVertex(ref lo, 0);
        mesh.PopulateUIVertex(ref hi, 2);
        if (hi.position.x <= lo.position.x || hi.position.y <= lo.position.y) return;

        var rect = GetComponent<RectTransform>().rect;
        var x = rect.xMin;
        var y = rect.yMin;
        var right = hi.position.x;
        var left = lo.position.x;
        var top = hi.position.y;
        var bottom = lo.position.y;

        UIVertex Point(float px, float py, float sample)
        {
            var v = lo;
            v.position = new Vector3(px, py, lo.position.z);
            var uv = v.uv0;
            uv.x = lo.uv0.x + (hi.uv0.x - lo.uv0.x) * (sample - left) / (right - left);
            uv.y = lo.uv0.y + (hi.uv0.y - lo.uv0.y) * (py - bottom) / (top - bottom);
            v.uv0 = uv;
            return v;
        }

        void Quad(float x0, float x1, float y0, float y1, float u0, float u1)
        {
            int n = mesh.currentVertCount;
            mesh.AddVert(Point(x0, y0, u0));
            mesh.AddVert(Point(x0, y1, u0));
            mesh.AddVert(Point(x1, y1, u1));
            mesh.AddVert(Point(x1, y0, u1));
            mesh.AddTriangle(n, n + 1, n + 2);
            mesh.AddTriangle(n + 2, n + 3, n);
        }

        if (rect.width == 72f && rect.height == 32f)
        {
            // Care: repeat the middle digit, expanding away from the slash.
            float dx = gameObject.name == "Base1" ? -12f : 0f;
            float mid = x + 42f + dx;
            mesh.Clear();
            Quad(left + dx, mid, bottom, top, left, x + 42f);
            Quad(mid, right + dx + 12f, bottom, top, x + 30f, right);
        }
        else if (rect.height == 36f && (rect.width == 88f || rect.width == 72f))
        {
            // Battle results: repeat one 15-unit cell, preserving the right edge.
            const float pitch = 15f;
            float seam = x + 36f;
            mesh.Clear();
            Quad(left - pitch, seam, bottom, top, left, seam + pitch);
            Quad(seam, right, bottom, top, seam, right);
        }
        else if (rect.width == 236f && rect.height == 100f)
        {
            // Battle: only the two number rows in the localized panel atlas.
            float a = x + 120f, b = x + 195f, mid = (a + b) / 2f;
            float low = y + 20f, high = y + 60f;
            if (left >= a || right <= b || bottom >= low || top <= high) return;
            mesh.Clear();
            Quad(left, right, bottom, low, left, right);
            Quad(left, a, low, high, left, a);
            Quad(a, mid, low, high, a, a + 45f);
            Quad(mid, b, low, high, b - 45f, b);
            Quad(b, right, low, high, b, right);
            Quad(left, right, high, top, left, right);
        }
    }
}

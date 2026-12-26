using System;
using BepInEx;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace ExtendedStatus;

[BepInPlugin("SeiyaDev.DWNO.ExtendedStatus", "ExtendedStatus", "1.0.1")]
[BepInProcess("Digimon World Next Order.exe")]
[BepInIncompatibility("Yashajin.DWNO.ShowHiddenParameters")]
public sealed class Plugin : BasePlugin
{
    static BepInEx.Logging.ManualLogSource logger;
    public override void Load()
    {
        logger = Log;
        Harmony.CreateAndPatchAll(typeof(Plugin));
    }

    const string TableName = "ExtendedStatusPanel";
    // History already has the localized caption for the same actions, including Square/X.
    const uint HistoryToggleCaption = 2688650950u;
    static bool showTable = true;

    [HarmonyPatch(typeof(uPartnerPanel), "PanelChange"), HarmonyPostfix]
    static void StatusCaption(uPartnerPanel __instance, uPartnerPanel.State __0)
    {
        if (__0 != uPartnerPanel.State.Status) return;
        var caption = __instance.m_CaptionPanel;
        if (caption) caption.SetCaption(HistoryToggleCaption);
    }

    [HarmonyPatch(typeof(uPartnerStatusPanel), "InputCheck"), HarmonyPostfix]
    static void ToggleTable(uPartnerStatusPanel __instance)
    {
        if (__instance.m_State != uPartnerStatusPanel.PartnerStatusState.Nomal ||
            !PadManager.IsTrigger(PadManager.BUTTON.bSquare)) return;

        var status = __instance.m_Status;
        if (!status) return;
        var table = status.transform.Find("Base/Image/" + TableName);
        if (!table) return;
        showTable = !showTable;
        table.gameObject.SetActive(showTable);
        // Match History's Description Display On/Off sounds.
        CriSoundManager.PlayCommonSe(showTable ? "S_001" : "S_002");
    }

    // Labels follow the current game language on every status refresh.
    static string[] FallbackLabels(int language) => language switch
    {
        22 => new[] { "世代", "勝利数", "育成ミス", "誕生から", "進化年齢まで", "残り寿命", "Bonus", "食事", "日", "素質" },
        14 => new[] { "Génération", "Victoires", "EE", "Temps vécu", "Âge évol. dans", "Vie restante", "Bonus", "Repas", "j", "Potentiel" },
        15 => new[] { "Generation", "Siege", "TV", "Lebenszeit", "Bis Evo-Alter", "Restzeit", "Bonus", "Essen", "T", "Potenzial" },
        21 => new[] { "Generazione", "Vittorie", "AF", "Età esatta", "Età evo. tra", "Vita residua", "Bonus", "Cibo", "g", "Potenziale" },
        34 or 42 => new[] { "Generación", "Victorias", "EF", "Edad exacta", "Edad evo. en", "Vida restante", "Bonificación", "Comida", "d", "Potencial" },
        28 => new[] { "Geração", "Vitórias", "FT", "Idade exata", "Idade evo. em", "Vida restante", "Bônus", "Comida", "d", "Potencial" },
        23 => new[] { "세대", "승리 수", "육성 실수", "생존 시간", "진화 연령까지", "남은 수명", "Bonus", "음식", "일", "자질" },
        41 => new[] { "世代", "勝利次數", "培育失誤", "出生時間", "距進化年齡", "剩餘壽命", "Bonus", "食物", "天", "資質" },
        _ => new[] { "Generation", "Wins", "TF", "Age", "Evo. age in", "Lifespan", "Bonus", "Food", "d", "Diathesis" }
    };

    static string Localized(uint key, string fallback)
    {
        if (Language.m_language == null || !Language.m_language.ContainsKey("lang_common"))
            return fallback;
        string text = Language.GetString(key);
        return string.IsNullOrWhiteSpace(text) || text == Language.error_mes ? fallback : text.Trim();
    }

    static string[] Labels(int language)
    {
        var labels = FallbackLabels(language);
        // Some locales provide an ordinal suffix instead of a standalone label.
        if (language is not (15 or 22 or 23 or 41))
            labels[0] = Localized(2799754625, labels[0]);
        labels[1] = Localized(2697085159, labels[1]);
        labels[3] = Localized(2289634461, labels[3]);
        labels[2] = Localized(3853522995, labels[2]);
        if (language is 22 or 23 or 41)
            labels[5] = Localized(1161907960, labels[5]);
        labels[6] = Localized(4284048867u, labels[6]);
        return labels;
    }

    // PartnerCtrl.CheckEvolution compares minutes since birth with this stage table.
    // Reaching the threshold only clears the age requirement.
    static readonly int[] EvolutionAgeMinutes = { 180, 720, 5760, 10080, 15840, 20160 };

    static string UntilEvolutionAge(int stage, float age, string day)
    {
        if ((uint)stage >= EvolutionAgeMinutes.Length) return "-";
        return Duration(MathF.Ceiling(EvolutionAgeMinutes[stage] - age), day);
    }

    static string Duration(float minutes, string day)
    {
        int n = Math.Max(0, (int)minutes);
        return $"{n / 1440}{day} {n / 60 % 24:00}:{n % 60:00}";
    }

    static T Copy<T>(T template, Transform parent, string key) where T : Component
    {
        var existing = parent.Find(key);
        if (existing) return existing.GetComponent<T>();
        var obj = Object.Instantiate(template.gameObject, parent, false);
        obj.name = key;
        obj.SetActive(true);
        return obj.GetComponent<T>();
    }

    [HarmonyPatch(typeof(uPartnerStatusPanelStatus), "SetStatus"), HarmonyPostfix]
    static void Refresh(uPartnerStatusPanelStatus __instance, int __0)
    {
        try
        {
            // The status selector and the controller array use opposite orders.
            var ctrl = MainGameManager.GetPartnerCtrl(__0 == 0 ? 1 : 0);
            var data = ctrl?.gameData;
            var p = data?.m_partnerData;
            if (p == null) return;
            var root = __instance.transform;
            var frame = root.Find("Base/Image/Image10")?.GetComponent<Image>();
            var digits = root.Find("Base/Image/Age_Base")?.GetComponent<Image>();
            var threeDigits = root.Find("Base/Image/Active_Time_Base1")?.GetComponent<Image>();
            var number = root.Find("Value/Attack")?.GetComponent<Text>();
            var title = root.Find("Base/Text/Attack")?.GetComponent<Text>();
            if (!frame || !digits || !number || !title) return;

            // Image10 has a right pivot and half scale. Keep its left edge fixed.
            var rect = frame.rectTransform;
            rect.sizeDelta = new Vector2(534, rect.sizeDelta.y);
            rect.anchoredPosition = new Vector2(437, rect.anchoredPosition.y);
            int[] values = { p.m_mood, p.m_breeding, p.m_curse, p.m_fatigue };
            for (int i = 0; i < values.Length; i++)
            {
                // Active repeats this native three-digit sprite across the time range.
                if (threeDigits && threeDigits.sprite)
                {
                    var bg = Copy(digits, digits.transform.parent, "ExtendedDigits" + i);
                    bg.type = Image.Type.Simple;
                    bg.sprite = threeDigits.sprite;
                    bg.raycastTarget = false;
                    bg.rectTransform.sizeDelta = threeDigits.sprite.rect.size;
                    bg.rectTransform.anchoredPosition = new Vector2(413, -318 - 30 * i);
                }
                var value = Copy(number, number.transform.parent, "ExtendedValue" + i);
                value.rectTransform.anchoredPosition = number.rectTransform.anchoredPosition + new Vector2(258, -30 * i);
                value.font = number.font;
                value.text = values[i].ToString();
                value.raycastTarget = false;
            }

            var panel = Copy(frame, frame.transform.parent, TableName);
            panel.gameObject.SetActive(showTable);
            panel.raycastTarget = false;
            panel.rectTransform.anchoredPosition = new Vector2(923, -364);
            panel.rectTransform.sizeDelta = new Vector2(1000, 312);
            var labels = Labels((int)Language.systemLaungage);
            var countdown = UntilEvolutionAge(data.m_defaultData?.m_growth ?? -1, p.m_time_from_birth, labels[8]);
            string[] details = { p.m_GenerationNum.ToString(),
                p.m_battleWin.ToString(), p.m_trainingFailure.ToString(),
                Duration(p.m_time_from_birth, labels[8]), countdown, Duration(p.m_lifetime, labels[8]) };
            int[] diathesis = { p.m_diathesisHp, p.m_diathesisMp, p.m_diathesisForcefulness,
                p.m_diathesisRobustness, p.m_diathesisCleverness, p.m_diathesisRapidity };
            // These fields also carry inherited bonuses after rebirth.
            int[] bonuses = { p.m_chipHpMax, p.m_chipMpMax, p.m_chipForcefulness,
                p.m_chipRobustness, p.m_chipCleverness, p.m_chipRapidity };
            int[] meals = { p.m_mealCorrectionHp, p.m_mealCorrectionMp, p.m_mealCorrectionForcefulness,
                p.m_mealCorrectionRobustness, p.m_mealCorrectionVleverness, p.m_mealCorrectionRapidity };
            string[] stats = {
                Localized(2678514476, "HP"), Localized(2678514477, "MP"),
                Localized(2678514478, "STR"), Localized(2678514479, "STA"),
                Localized(2678514472, "WIS"), Localized(2678514473, "SPD")
            };
            var cyan = new Color(.45f, .94f, 1f, 1f);
            void Cell(string key, string text, float x, float y, float width, bool right)
            {
                // Clone the plain numeric Text to avoid automatic TextLocalize rewrites.
                var cell = Copy(number, panel.transform, key);
                var r = cell.rectTransform;
                r.anchorMin = r.anchorMax = new Vector2(0, 1);
                r.pivot = new Vector2(right ? 1f : 0f, .5f);
                r.localScale = Vector3.one;
                r.sizeDelta = new Vector2(width, 36);
                r.anchoredPosition = new Vector2(right ? x + width : x, -y);
                cell.font = title.font;
                cell.fontSize = 26;
                cell.alignment = right ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft;
                cell.resizeTextForBestFit = false;
                cell.horizontalOverflow = HorizontalWrapMode.Overflow;
                cell.verticalOverflow = VerticalWrapMode.Overflow;
                cell.raycastTarget = false;
                cell.color = right ? Color.white : cyan;
                cell.text = text;
                // The game's bitmap fonts do not support Unity Best Fit.
                float naturalWidth = cell.preferredWidth;
                if (naturalWidth > width)
                    r.localScale = new Vector3(width / naturalWidth, 1, 1);
            }
            void StatNumber(string key, int amount, float x, float y)
            {
                // Both the numeric text and the six-cell sprite inherit the panel's half scale.
                // Keep their original relative offsets, including the numeric font baseline.
                const float scale = 1.28f;
                var origin = new Vector2(0, 1);
                var bg = Copy(digits, panel.transform, key + "Base");
                var r = bg.rectTransform;
                r.anchorMin = r.anchorMax = origin;
                r.localScale = new Vector3(scale, scale, 1);
                // The label font draws 15 panel units below its rect center.
                r.anchoredPosition = new Vector2(x, -y - 15f);
                bg.raycastTarget = false;

                var value = Copy(number, panel.transform, key);
                var v = value.rectTransform;
                v.anchorMin = v.anchorMax = origin;
                v.localScale = number.rectTransform.localScale * scale;
                v.anchoredPosition = r.anchoredPosition + new Vector2(-11, 17.5f) * scale;
                value.raycastTarget = false;
                value.font = number.font;
                value.text = Math.Abs((long)amount).ToString();
                // Use the interface font for signs, outside the six digit cells.
                Cell(key + "Sign", amount < 0 ? "-" : "", x - 134, y, 24, true);
            }
            Cell("Diathesis", labels[9], 529, 45, 128, true);
            Cell("Bonus", labels[6], 662, 45, 133, true);
            Cell("Food", labels[7], 800, 45, 133, true);
            for (int i = 0; i < 6; i++)
            {
                int y = 51 + i * 36;
                Cell("Label" + i, labels[i], 63, y, 182, false);
                Cell("Value" + i, details[i], 249, y, 161, true);
                y = 77 + 32 * i;
                Cell("Stat" + i, stats[i], 443, y, 86, false);
                StatNumber("Inherited" + i, diathesis[i], 665, y);
                StatNumber("Bonus" + i, bonuses[i], 803, y);
                StatNumber("Meal" + i, meals[i], 941, y);
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex);
        }
    }
}

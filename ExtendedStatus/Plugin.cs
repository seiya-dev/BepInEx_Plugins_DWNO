using System;
using BepInEx;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace ExtendedStatus;

[BepInPlugin("SeiyaDev.DWNO.ExtendedStatus", "ExtendedStatus", "1.0.3")]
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
        22 => new[] { "勝利数", "育成ミス", "誕生から", "残り寿命", "進化年齢まで", "ボーナス", "食事", "日", "素質" },
        14 => new[] { "Victoires", "EE", "Temps vécu", "Vie restante", "Âge évol. dans", "Bonus", "Repas", "j", "Potentiel" },
        15 => new[] { "Siege", "TV", "Lebenszeit", "Restzeit", "Bis Evo-Alter", "Bonus", "Essen", "T", "Potenzial" },
        21 => new[] { "Vittorie", "AF", "Età esatta", "Vita residua", "Età evo. tra", "Bonus", "Cibo", "g", "Potenziale" },
        34 or 42 => new[] { "Victorias", "EF", "Edad exacta", "Vida restante", "Edad evo. en", "Bonificación", "Comida", "d", "Potencial" },
        28 => new[] { "Vitórias", "FT", "Idade exata", "Vida restante", "Idade evo. em", "Bônus", "Comida", "d", "Potencial" },
        23 => new[] { "승리 수", "육성 실수", "생존 시간", "남은 수명", "진화 연령까지", "Bonus", "음식", "일", "자질" },
        41 => new[] { "勝利次數", "培育失誤", "出生時間", "剩餘壽命", "距進化年齡", "Bonus", "食物", "天", "資質" },
        _ => new[] { "Wins", "TF", "Age", "Lifespan", "Evo. age in", "Bonus", "Food", "d", "Diathesis" }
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
        labels[0] = Localized(2697085159, labels[0]);
        labels[2] = Localized(2289634461, labels[2]);
        labels[1] = Localized(3853522995, labels[1]);
        if (language is 22 or 23 or 41)
            labels[3] = Localized(1161907960, labels[3]);
        // The Japanese table also spells this heading in English.
        if (language != 22) labels[5] = Localized(4284048867u, labels[5]);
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
            var countdown = UntilEvolutionAge(data.m_defaultData?.m_growth ?? -1, p.m_time_from_birth, labels[7]);
            string[] details = {
                p.m_battleWin.ToString(), p.m_trainingFailure.ToString(),
                Duration(p.m_time_from_birth, labels[7]), Duration(p.m_lifetime, labels[7]), countdown };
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
            const float statCenter = 473f;
            void Cell(string key, string text, float x, float y, float width, bool right, bool center = false, float maxHeight = 29f, float maxScale = 1.12f)
            {
                // Clone the plain numeric Text to avoid automatic TextLocalize rewrites.
                var cell = Copy(number, panel.transform, key);
                var r = cell.rectTransform;
                r.anchorMin = r.anchorMax = new Vector2(0, 1);
                r.pivot = new Vector2(center ? .5f : right ? 1f : 0f, .5f);
                r.localScale = Vector3.one;
                r.sizeDelta = new Vector2(width, 36);
                r.anchoredPosition = new Vector2(right ? x + width : x, -y);
                cell.font = title.font;
                cell.fontSize = 26;
                cell.alignment = center ? TextAnchor.MiddleCenter : right ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft;
                cell.resizeTextForBestFit = false;
                cell.horizontalOverflow = HorizontalWrapMode.Overflow;
                cell.verticalOverflow = VerticalWrapMode.Overflow;
                cell.raycastTarget = false;
                cell.color = right ? Color.white : cyan;
                cell.text = text;
                if (string.IsNullOrEmpty(text)) return;

                // Measure the actual glyph quads. Bitmap fonts ignore Unity Best Fit.
                float widthFit = Mathf.Min(maxScale, width / Mathf.Max(1f, cell.preferredWidth));
                r.localScale = new Vector3(widthFit, 1, 1);
                var generator = cell.cachedTextGeneratorForLayout;
                if (!generator.Populate(text, cell.GetGenerationSettings(r.rect.size))) return;
                var verts = generator.GetVerticesArray();
                if (verts == null) return;
                float low = float.PositiveInfinity, high = float.NegativeInfinity;
                for (int v = 0; v + 3 < verts.Length; v += 4)
                {
                    float top = verts[v].position.y, bottom = verts[v + 2].position.y;
                    if (top == bottom) continue;
                    low = Mathf.Min(low, Mathf.Min(top, bottom));
                    high = Mathf.Max(high, Mathf.Max(top, bottom));
                }
                if (high <= low) return;
                float units = cell.pixelsPerUnit;
                if (units <= 0f) return;
                float scale = Mathf.Min(maxScale, maxHeight * units / (high - low));
                r.localScale = new Vector3(Mathf.Min(widthFit, scale), scale, 1);
                // Keep all text centered on the same baseline as the native icons.
                var pos = r.anchoredPosition;
                pos.y = -y - 15f - (high + low) * .5f * scale / units;
                r.anchoredPosition = pos;
            }
            bool StatIcon(int index, int y)
            {
                string key = "StatIcon" + index;
                var source = root.Find(index == 0 ? "Base/Image/HP_Mark" : "Base/Image/MP_Mark")?.GetComponent<Image>();
                var sprite = source ? source.overrideSprite ?? source.sprite : null;
                if (!sprite)
                {
                    var previous = panel.transform.Find(key);
                    if (previous) previous.gameObject.SetActive(false);
                    return false;
                }

                // Reuse a plain Image with the game's localized HP or MP sprite.
                var image = Copy(digits, panel.transform, key);
                image.type = Image.Type.Simple;
                image.overrideSprite = null;
                image.sprite = sprite;
                image.color = Color.white;
                image.preserveAspect = true;
                image.raycastTarget = false;
                var r = image.rectTransform;
                r.anchorMin = r.anchorMax = new Vector2(0, 1);
                r.pivot = new Vector2(.5f, .5f);
                r.localScale = Vector3.one;
                r.sizeDelta = new Vector2(60, 39);
                // Match the visible center of the bitmap text in the same row.
                r.anchoredPosition = new Vector2(statCenter, -y - 15);
                image.gameObject.SetActive(true);
                return true;
            }

            Cell("Diathesis", labels[8], 529, 45, 128, true);
            Cell("Bonus", labels[5], 662, 45, 133, true);
            Cell("Food", labels[6], 800, 45, 133, true);
            for (int i = 0; i < details.Length; i++)
            {
                int y = 51 + i * 45;
                Cell("Label" + i, labels[i], 63, y, 170, false, maxHeight: 36f, maxScale: 1f);
                Cell("Value" + i, details[i], 249, y, 161, true, maxHeight: 36f, maxScale: 1f);
            }
            for (int i = 0; i < stats.Length; i++)
            {
                int y = 77 + 32 * i;
                bool useIcon = i < 2 && StatIcon(i, y);
                Cell("Stat" + i, useIcon ? "" : stats[i], statCenter, y, 76, false, center: true);
                Cell("Inherited" + i, diathesis[i].ToString(), 529, y, 128, true);
                Cell("Bonus" + i, bonuses[i].ToString(), 662, y, 133, true);
                Cell("Meal" + i, meals[i].ToString(), 800, y, 133, true);
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex);
        }
    }
}

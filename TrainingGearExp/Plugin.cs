using BepInEx;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace TrainingGearExp;

[BepInPlugin(Id, "TrainingGearExp", "1.0.0")]
[BepInProcess("Digimon World Next Order.exe")]
public sealed class Plugin : BasePlugin
{
    const string Id = "SeiyaDev.DWNO.TrainingGearExp";
    const string Label = "TrainingGearExp";

    public override void Load()
    {
        logger = Log;
        Harmony.CreateAndPatchAll(typeof(Plugin), Id);
        Log.LogInfo("Training equipment experience display ready.");
    }

    static string Progress(uint id)
    {
        var gear = uTrainingBase.GetTrainingData(id);
        if (gear == null) return null;
        int grade = gear.m_current_grade;
        if (grade >= uTrainingBase.MAX_GRADE && grade > 0) return "MAX";
        if (grade < 1) return null;

        // Use the same per-equipment threshold as AddTrainingExp.
        var upgrades = uTrainingBase.GetParameterTrainingGradeUpData(id);
        var step = upgrades?.GetParameterTrainingGradeUpMaterialsData(grade);
        if (step == null || step.m_grade_up_experience <= 0) return null;
        return $"{gear.m_training_exp}/{step.m_grade_up_experience}";
    }

    static BepInEx.Logging.ManualLogSource logger;
    static int lastCount = -1;
    static bool errorLogged;

    [HarmonyPatch(typeof(uTrainingPanelCommand), nameof(uTrainingPanelCommand.enablePanel))]
    [HarmonyPostfix]
    static void Open(uTrainingPanelCommand __instance, bool __0)
    {
        if (__0) Refresh(__instance);
    }

    [HarmonyPatch(typeof(uTrainingPanelCommand), nameof(uTrainingPanelCommand.SetContent))]
    [HarmonyPostfix]
    static void Refresh(uTrainingPanelCommand __instance)
    {
        var cards = __instance.m_trainingContents;
        if (cards == null) return;
        try
        {
            Font font = null;
            var sides = __instance.m_trainingInformations;
            if (sides != null)
                foreach (var side in sides)
                    if (side && side._refTextValue_Name && side._refTextValue_Name.font)
                    {
                        font = side._refTextValue_Name.font;
                        break;
                    }
            int shown = 0;
            foreach (var card in cards)
            {
                if (!card || card.index == ParameterTrainingData.TrainingKindIndex.Rest) continue;
                if (Draw(card, font)) shown++;
            }
            if (shown != lastCount)
            {
                logger.LogInfo($"Equipment counters displayed: {shown}/6.");
                lastCount = shown;
            }
        }
        catch (System.Exception ex)
        {
            if (!errorLogged) logger.LogError(ex);
            errorLogged = true;
        }
    }

    // The empty track is baked into the 182 x 82 icon. Draw the surrounding
    // regions from the live localized sprite, leaving the EXP slot transparent.
    static void CutTrack(Image icon, bool cut)
    {
        const string parts = "TrainingGearExpArt";
        var root = icon.rectTransform;
        var group = root.Find(parts);
        var sprite = icon.overrideSprite ?? icon.sprite;
        if (!cut || !sprite)
        {
            if (group) group.gameObject.SetActive(false);
            icon.enabled = true;
            return;
        }

        if (!group)
        {
            var obj = new GameObject(parts, Il2CppInterop.Runtime.Il2CppType.Of<RectTransform>());
            var rect = obj.GetComponent<RectTransform>();
            rect.SetParent(root, false);
            rect.SetAsFirstSibling();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            group = rect;
        }

        var uv = UnityEngine.Sprites.DataUtility.GetOuterUV(sprite);
        var pad = UnityEngine.Sprites.DataUtility.GetPadding(sprite);
        var size = sprite.rect.size;
        float left = pad.x / size.x, bottom = pad.y / size.y;
        float right = 1f - pad.z / size.x, top = 1f - pad.w / size.y;
        void Slice(string key, float x0, float y0, float x1, float y1, float glowStart = -1f, float opacity = 1f)
        {
            var child = group.Find(key);
            RawImage image;
            if (child) image = child.GetComponent<RawImage>();
            else
            {
                var obj = new GameObject(key, Il2CppInterop.Runtime.Il2CppType.Of<RectTransform>());
                obj.transform.SetParent(group, false);
                image = obj.AddComponent<RawImage>();
                image.raycastTarget = false;
            }
            var r = image.rectTransform;
            r.anchorMin = new Vector2(x0, y0);
            r.anchorMax = new Vector2(x1, y1);
            r.offsetMin = r.offsetMax = Vector2.zero;
            float dx = (uv.z - uv.x) / (right - left);
            float dy = (uv.w - uv.y) / (top - bottom);
            image.texture = sprite.texture;
            var tint = icon.color;
            tint.a *= opacity;
            image.color = tint;
            if (glowStart >= 0f)
            {
                // Sample at pixel centers to avoid bleeding from the gauge.
                x0 = glowStart / 364f;
                x1 = (glowStart + 19f) / 364f;
                y0 = y1 = 122.5f / 164f;
            }
            image.uvRect = new Rect(uv.x + (x0 - left) * dx, uv.y + (y0 - bottom) * dy,
                (x1 - x0) * dx, (y1 - y0) * dy);
        }
        // Keep the native glow above the track. Repeat the last clean
        // diagonal gradient from this icon's atlas, including its original alpha.
        const float a = 132f / 364f, b = 266f / 364f;
        // Keep both rules and the brightest part of their glow from row 60.
        const float lo = 104f / 164f, hi = 122f / 164f;
        Slice("Left", left, bottom, a, top);
        // Continue the square's own right-edge glow through the former EXP track.
        Slice("SquareGlow", a, lo, 151f / 364f, hi, 132f);
        Slice("Right", b, bottom, right, top);
        Slice("Top", a, hi, b, top);
        Slice("Bottom", a, bottom, b, lo);
        for (int i = 0; i <= 17; i++)
        {
            float edge = (264f - i) / 364f;
            float upper = (122f - i) / 164f;
            float lower = (121f - i) / 164f;
            Slice("Bevel" + i, edge, lower, b, upper);
            Slice("Glow" + i, edge - 19f / 364f, lower, edge, upper, 246f);
        }
        // Fade the last three clean rows toward the text. Row 56 still
        // contains dark gauge pixels on the WIS and STA icons.
        Slice("RuleInner", a, lo, 246f / 364f, 105f / 164f, opacity: .85f);
        Slice("RuleMiddle", a, 105f / 164f, 247f / 364f, 106f / 164f, opacity: .55f);
        Slice("RuleOuter", a, 106f / 164f, 248f / 364f, 107f / 164f, opacity: .25f);
        group.gameObject.SetActive(true);
        icon.enabled = false;
    }


    static bool Draw(TrainingContent card, Font font)
    {
        var bar = card.m_trainingExpGaugeUI;
        if (!bar)
        {
            if (lastCount < 0) logger.LogWarning($"Missing gauge on {card.name}");
            return false;
        }
        if (!card.m_trainingIcon || !bar.fillRect) return false;
        var root = card.m_trainingIcon.rectTransform;

        var existing = root.Find(Label);
        var value = card.m_trainingLavelUI;
        if (!font && card.m_trainingIcon)
            font = card.m_trainingIcon.GetComponentInChildren<Text>(true)?.font;
        string progress = Progress(card.id);
        if (progress == null || !font || !value)
        {
            if (lastCount < 0)
                logger.LogWarning($"{card.name} id={card.id}, level={card.level}, EXP={progress ?? "unknown"}, font={font != null}, value={value != null}");
            if (existing) existing.gameObject.SetActive(false);
            CutTrack(card.m_trainingIcon, false);
            bar.fillRect.gameObject.SetActive(true);
            return false;
        }

        var text = existing ? existing.GetComponent<Text>()
            : Object.Instantiate(value.gameObject, root, false).GetComponent<Text>();
        text.gameObject.name = Label;
        text.enabled = true;
        text.font = font;
        text.material = null;
        text.fontSize = 16;
        text.color = Color.white;
        text.alignment = TextAnchor.MiddleCenter;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.resizeTextForBestFit = false;
        text.raycastTarget = false;
        text.text = progress;
        var rect = text.rectTransform;
        rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
        rect.pivot = new Vector2(.5f, .5f);
        const float width = 52f;
        rect.sizeDelta = new Vector2(width, 20);
        text.gameObject.SetActive(true);
        rect.localScale = Vector3.one;
        float scale = Mathf.Min(.78f, 12.5f / Mathf.Max(1f, text.preferredHeight));
        float fit = width / Mathf.Max(1f, text.preferredWidth);
        rect.localScale = new Vector3(Mathf.Min(scale, fit), scale, 1);
        rect.anchoredPosition = new Vector2(4f, 17.5f + 7.5f * scale);
        CutTrack(card.m_trainingIcon, true);
        // Render the counter over the completed frame and its glow.
        rect.SetAsLastSibling();
        if (bar.fillRect) bar.fillRect.gameObject.SetActive(false);
        return true;
    }
}

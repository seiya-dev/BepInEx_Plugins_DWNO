using System;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using Status = uDigiviceTamerPanelStatus;

namespace GameProgress;

internal sealed class ProgressView
{
    internal Status Owner { get; }
    readonly uDigiviceTamerPanel panel;
    readonly Transform original;
    readonly string oldCaption;
    readonly Text[] labels = new Text[Page.Size], values = new Text[Page.Size];
    readonly GameObject[] rows = new GameObject[Page.Size];
    readonly Report report;
    GameObject root;
    Text heading, position, detail;
    int tab, part;

    internal ProgressView(uDigiviceTamerPanel panel)
    {
        this.panel = panel;
        Owner = panel.m_status;
        original = Owner.transform.Find("Anim/Status");
        oldCaption = panel.m_caption.m_Caption.text;
        report = new Report();
    }

    internal void Open()
    {
        root = Object.Instantiate(original.Find("Play_Time").gameObject, original.parent, false);
        root.name = "GameProgressPages";
        var anchor = root.GetComponent<RectTransform>();
        anchor.anchorMin = anchor.anchorMax = new Vector2(0, 1);
        anchor.anchoredPosition = new Vector2(434, -79);
        root.transform.Find("Base").gameObject.SetActive(false);
        root.transform.Find("Value").gameObject.SetActive(false);

        heading = Label(anchor, "Heading", TextAnchor.MiddleLeft);
        position = Label(anchor, "Page", TextAnchor.MiddleRight);
        detail = Label(anchor, "Detail", TextAnchor.MiddleCenter);
        for (int i = 0; i < Page.Size; ++i)
        {
            var row = Object.Instantiate(original.Find("Play_Time").gameObject, anchor, false);
            row.name = "Row" + i;
            row.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -42 - 43 * i);
            row.transform.Find("Value").gameObject.SetActive(false);
            row.transform.Find("Base/Text").gameObject.SetActive(false);
            labels[i] = Label(row.transform, "Label", TextAnchor.MiddleLeft);
            values[i] = Label(row.transform, "Count", TextAnchor.MiddleRight);
            rows[i] = row;
        }
        Draw();
        Owner.m_KeyCursorController.m_IsMove = false;
        Owner.m_KeyCursorController.SetActive(false);
        original.gameObject.SetActive(false);
        root.SetActive(true);
    }

    Text Label(Transform parent, string name, TextAnchor alignment)
    {
        var t = Object.Instantiate(Owner.m_StatusPlayTimeValue.gameObject, parent, false).GetComponent<Text>();
        t.name = name;
        t.font = Owner.m_StatusPlayTimeText.font;
        t.fontSize = Owner.m_StatusPlayTimeText.fontSize;
        t.alignment = alignment;
        t.resizeTextForBestFit = false;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        t.rectTransform.anchorMin = t.rectTransform.anchorMax = new Vector2(.5f, .5f);
        t.rectTransform.pivot = new Vector2(alignment == TextAnchor.MiddleRight ? 1 :
            alignment == TextAnchor.MiddleLeft ? 0 : .5f, .5f);
        t.rectTransform.sizeDelta = new Vector2(300, 50);
        return t;
    }

    // Bitmap fonts have different baselines across languages. Fit their actual glyph bounds.
    static void Set(Text t, string value, float x, float y, float width, float height, Color color)
    {
        t.text = value;
        t.color = color;
        var rt = t.rectTransform;
        rt.localScale = Vector3.one;
        float scale = .5f, offset = 0;
        var gen = t.cachedTextGeneratorForLayout;
        if (value.Length > 0 && gen.Populate(value, t.GetGenerationSettings(rt.rect.size)))
        {
            float low = float.PositiveInfinity, high = float.NegativeInfinity;
            var verts = gen.GetVerticesArray();
            for (int v = 0; v + 3 < verts.Length; v += 4)
            {
                float a = verts[v].position.y, b = verts[v + 2].position.y;
                if (a == b) continue;
                low = Mathf.Min(low, Mathf.Min(a, b));
                high = Mathf.Max(high, Mathf.Max(a, b));
            }
            if (low < high && t.pixelsPerUnit > 0)
            {
                scale = height * t.pixelsPerUnit / (high - low);
                offset = (high + low) * .5f * scale / t.pixelsPerUnit;
            }
        }
        rt.localScale = new Vector3(Mathf.Min(scale, width / Mathf.Max(1f, t.preferredWidth)), scale, 1);
        rt.anchoredPosition = new Vector2(x, y - offset);
    }

    internal bool Move(int delta, int step)
    {
        if (delta != 0)
        {
            tab = (tab + delta + report.Pages.Count) % report.Pages.Count;
            part = 0;
        }
        else
        {
            var count = report.Pages[tab].Parts;
            if (step == 0 || count == 1) return false;
            part = (part + step + count) % count;
        }
        Draw();
        return true;
    }

    void Draw()
    {
        var page = report.Pages[tab];
        var cyan = new Color(.38f, .94f, 1f);
        page.Headings.TryGetValue(part, out var title);
        Set(heading, title ?? page.Title, -141, 0, 219, 16, cyan);
        Set(position, Loc.Ratio(tab + 1, report.Pages.Count), 141, 0, 58, 12, Color.white);
        for (int i = 0; i < Page.Size; ++i)
        {
            int index = part * Page.Size + i;
            bool show = index < page.Rows.Count && page.Rows[index].Key.Length != 0;
            rows[i].SetActive(show);
            if (!show) continue;
            var (key, value) = page.Rows[index];
            Set(labels[i], key, -130, 0, 169, 11, Color.white);
            Set(values[i], value, 130, 0, 82, 11, cyan);
        }
        bool more = page.Parts > 1;
        Set(detail, more ? Loc.Ratio(part + 1, page.Parts) : string.Empty, 0, -382, 180, 11, Color.white);
        panel.m_caption.m_Caption.text = Language.ReplaceButtonIcon(more ? Loc.CaptionWithDetails : Loc.Caption);
#if DEBUG_LOGS
        Plugin.Logger.LogInfo($"Game Progress {page.Title} {part + 1}/{page.Parts}, {page.Rows.Count} rows");
#endif
    }

    internal void Close()
    {
        if (root)
        {
            root.SetActive(false);
            Object.Destroy(root);
        }
        if (original) original.gameObject.SetActive(true);
        if (Owner) Owner.m_KeyCursorController.SetActive(true);
        if (panel && panel.m_caption && panel.m_caption.m_Caption)
            panel.m_caption.m_Caption.text = oldCaption;
    }
}

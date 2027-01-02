using System;
using UnityEngine;
using KeyKind = OptionData.KeyConfigDataKind;

namespace ControllerIcons;

internal static class Loc
{
    internal static void CorrectPrompts(TextAsset asset)
    {
        if (!asset) return;
        string name = asset.name;
        if (name is not ("lang_00_brp" or "lang_00_es" or "lang_00_it" or "lang_00_ns")) return;
        var tables = Language.m_language;
        if (tables == null || !tables.TryGetValue(name, out var table)) return;
        var rows = table.GetParams();
        if (rows == null) return;

        // Only replace known mistranslations. Preserve custom translations and spacing elsewhere.
        void Fix(string key, string original, string corrected)
        {
            uint id = Language.makeHash(key);
            int lo = 0, hi = rows.Length - 1;
            while (lo <= hi)
            {
                int mid = lo + (hi - lo) / 2;
                var row = rows[mid];
                uint code = row.lang_code;
                if (code < id) lo = mid + 1;
                else if (code > id) hi = mid - 1;
                else
                {
                    string value = row.str;
                    if (value != null && value.Contains(original)) row.str = value.Replace(original, corrected);
                    return;
                }
            }
        }

        switch (name)
        {
            case "lang_00_brp": // Tactics tutorial
                Fix("$tutorial_c031_001", "<icon>△</icon> para abrir o Menu de Táticas", "<icon>□</icon> para abrir o Menu de Táticas");
                break;
            case "lang_00_es": // material_caption
                Fix("material_caption", "<icon>○</icon> Aceptar  <icon>×</icon> Atrás", "<icon>△</icon><icon>×</icon> Atrás");
                break;
            case "lang_00_it": // digime_caption_list
                Fix("digime_caption_list", "<icon>○</icon> Ordina", "<icon>△</icon> Ordina  <icon>○</icon> OK");
                break;
            case "lang_00_ns":
                Fix("ijigen_box_battle_caption2", "<icon>△</icon> Nombre/ID en Línea  <icon>○</icon> Resultados", "<icon>○</icon> Resultados");
                Fix("panel_keyconfig_caption", "<icon>□</icon>Predeterminado", "<icon>△</icon>Predeterminado");
                break;
        }
    }

    // Key Config stores localized strings separately from the footer icons.
    // Use the game's PC icon tags, which the patched font maps by button position.
    // The PC font renders these tags as A, B, X, Y, LB and RB on Xbox.
    static readonly string[] pcButtonTags = { "○", "×", "□", "△", "L", "R" };

    static string StickCaption()
    {
        // The game only translates complete directions. Compare the two sides
        // to find the noun in both "Left Stick" and "Stick gauche" word orders.
        string left = Language.GetString("panel_keyconfig_LS_U");
        string right = Language.GetString("panel_keyconfig_RS_U");
        if (string.IsNullOrEmpty(left) || string.IsNullOrEmpty(right) ||
            left == Language.error_mes || right == Language.error_mes) return "Stick";

        left = left.TrimEnd('↑', ' ');
        right = right.TrimEnd('↑', ' ');
        // Japanese and Traditional Chinese attach L/R directly to the noun.
        if (left.StartsWith("L", StringComparison.Ordinal) && right.StartsWith("R", StringComparison.Ordinal)
            && left.Length > 1 && left.Substring(1) == right.Substring(1))
            return left.Substring(1).Trim();

        string[] words = right.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        foreach (string word in left.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            if (Array.IndexOf(words, word) >= 0) return word;
        return "Stick";
    }

    internal static (bool CaptionFirst, bool Hyphenated) ApplyKeyLabels(Il2CppSystem.Collections.Generic.List<string> labels)
    {
        int count = Math.Min(labels.Count, (int)KeyKind.MAX);
        string caption = null;
        bool captionFirst = false;
        for (int i = 0; i < Math.Min(count, pcButtonTags.Length); i++)
        {
            var kind = (KeyKind)i;
            // Always start from the original translation, even when reopening the panel.
            string text = Language.GetString("panel_keyconfig_" + kind);
            if (string.IsNullOrEmpty(text) || text == Language.error_mes) continue;
            string key = kind.ToString();
            int pos = text.EndsWith(key, StringComparison.Ordinal) ? text.Length - key.Length :
                text.StartsWith(key, StringComparison.Ordinal) ? 0 : -1;
            if (pos < 0) continue;
            string noun = text.Remove(pos, key.Length);
            // Match the native button order ("A Button" vs "Bouton A") on
            // every open, including after an in-session language change.
            if (caption == null)
            {
                string label = noun.Trim();
                if (label.Length > 0)
                {
                    caption = label;
                    captionFirst = pos > 0;
                }
            }
            // The atlas already accounts for the profile and SwapConfirmCancel.
            var button = Language.ReplaceButtonIcon("<icon>" + pcButtonTags[i] + "</icon>");
            labels[i] = noun.Insert(pos, button);
        }

        // Keep the separator next to the icon, as in the game's "A-Taste".
        bool hyphenated = !string.IsNullOrEmpty(caption) && (captionFirst ? caption[^1] : caption[0]) == '-';
        string stick = StickCaption();
        if (hyphenated) stick = captionFirst ? stick + "-" : "-" + stick;
        for (int i = (int)KeyKind.LS_U; i <= (int)KeyKind.RS_R && i < count; i++)
            labels[i] = stick;

        // Use the same localized noun as the face buttons ("A Button",
        // "Botón A", "A-Taste", "Aボタン"). Keep the direction in the icon.
        for (int i = (int)KeyKind.CROSS_U; i <= (int)KeyKind.CROSS_R && i < count; i++)
            labels[i] = caption ?? "Button";
        return (captionFirst, hyphenated);
    }
}

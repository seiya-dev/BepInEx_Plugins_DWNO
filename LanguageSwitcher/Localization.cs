using System;
using System.Collections.Generic;
using UnityEngine;

namespace LanguageSwitcher;

internal static class Loc
{
    // DWNO uses Unity's Unknown slot for Latin American Spanish (ns).
    const SystemLanguage SpanishLatinAmerica = SystemLanguage.Unknown;

    // A null selection follows the Steam client.
    internal static readonly (string Name, SystemLanguage? Code)[] Languages =
    {
        ("English", SystemLanguage.English),
        ("Japanese", SystemLanguage.Japanese),
        ("French", SystemLanguage.French),
        ("German", SystemLanguage.German),
        ("Italian", SystemLanguage.Italian),
        ("Spanish", SystemLanguage.Spanish),
        ("Spanish (LA)", SpanishLatinAmerica),
        ("Portuguese (BR)", SystemLanguage.Portuguese),
        ("Korean", SystemLanguage.Korean),
        ("Chinese (TW)", SystemLanguage.ChineseTraditional),
        ("Steam", null)
    };

    // The two suffixes identify the language being named and the display locale.
    // lang_common has no separate self-name for Latin American Spanish.
    static readonly Dictionary<SystemLanguage, (string Key, string Label)> Labels = new()
    {
        [SystemLanguage.English] = ("agree_window_language_en_en", "Text Language"),
        [SystemLanguage.Japanese] = ("agree_window_language_jp_jp", "表示言語"),
        [SystemLanguage.French] = ("agree_window_language_fr_fr", "Langue du texte"),
        [SystemLanguage.German] = ("agree_window_language_de_de", "Textsprache"),
        [SystemLanguage.Italian] = ("agree_window_language_it_it", "Lingua del testo"),
        [SystemLanguage.Spanish] = ("agree_window_language_es_es", "Idioma del texto"),
        [SpanishLatinAmerica] = (null, "Idioma del texto"),
        [SystemLanguage.Portuguese] = ("agree_window_language_brp_brp", "Idioma do texto"),
        [SystemLanguage.Korean] = ("agree_window_language_kr_kr", "텍스트 언어"),
        [SystemLanguage.ChineseTraditional] = ("agree_window_language_tc_tc", "顯示語言")
    };

    internal static string TextLanguage =>
        Labels.TryGetValue(Language.systemLaungage, out var labels) ? labels.Label : Labels[SystemLanguage.English].Label;

    internal static string DisplayName(int selected)
    {
        if (Languages[selected].Code is not SystemLanguage code) return Languages[selected].Name;
        // The Spanish key in the Latin American table explicitly says Spain.
        if (code == SpanishLatinAmerica) return "Español (Latinoamérica)";
        string name = Languages[selected].Name;
        if (Language.m_language != null && Language.m_language.ContainsKey("lang_common"))
        {
            string value = Language.GetString(Labels[code].Key);
            if (!string.IsNullOrEmpty(value) && value != Language.error_mes) name = value;
        }
        // Keep the region in the config key only.
        const string region = " (BR)";
        return code == SystemLanguage.Portuguese && name.EndsWith(region, StringComparison.Ordinal)
            ? name[..^region.Length] : name;
    }

    internal static string ProgressMessage(SystemLanguage targetCode) => targetCode switch
    {
        SystemLanguage.Japanese => "表示言語を切り替えています...",
        SystemLanguage.French => "Changement de la langue du texte...",
        SystemLanguage.German => "Textsprache wird geändert...",
        SystemLanguage.Italian => "Cambio della lingua del testo...",
        SystemLanguage.Spanish or SpanishLatinAmerica => "Cambiando el idioma del texto...",
        SystemLanguage.Portuguese => "Alterando o idioma do texto...",
        SystemLanguage.Korean => "텍스트 언어를 변경하는 중입니다...",
        SystemLanguage.ChineseTraditional => "正在切換顯示語言...",
        _ => "Changing text language..."
    };

    // Graphics stores translated options in-place during Setup. Rebuild them
    // from the prefab keys, since a short string such as "ON" is ambiguous.
    static readonly string[] GraphicsTitles = {
        "panel_graphics_item_03",
        "panel_graphics_item_02",
        "panel_graphics_item_01",
        "panel_graphics_item_00"
    };

    internal static bool HasGraphicsTitle(int type) => type >= 0 && type < GraphicsTitles.Length;
    internal static string GraphicsTitle(int type) => Language.GetString(GraphicsTitles[type]);
    internal static bool IsGraphicsKey(string value) => value.StartsWith("panel_graphics_", StringComparison.Ordinal);
    internal static string ScreenMode(int index) => Language.GetString("panel_graphics_param_screenmode_0" + index);
    internal static string GraphicsOff => Language.GetString("panel_graphics_param_01");
    internal static string GraphicsOn => Language.GetString("panel_graphics_param_00");
    internal static string KeyLabel(OptionData.KeyConfigDataKind kind) => Language.GetString("panel_keyconfig_" + kind);
}

using System;
using UnityEngine;

namespace SleepSave;

internal static class Loc
{
    const string Slot = "Sleep + Save";
    static string Sleep => Language.GetString("care_cmd_1");
    internal static string CareChoice => LocalizedSlot(false);
    internal static string CampChoice => LocalizedSlot(true);

    internal static bool MatchesSleep(string text)
    {
        var expected = Sleep;
        return !Valid(expected) || text.Trim() == expected.Trim();
    }

    // LanguageSwitcher replaces the tables when changing languages in-game.
    static IntPtr tableId;
    static SystemLanguage languageCode;
    static string careChoice, campChoice;

    static string LocalizedSlot(bool camp)
    {
        var tables = Language.m_language;
        if (tables == null) return Slot;
        var code = Language.systemLaungage;
        if (tables.Pointer != tableId || code != languageCode || careChoice == null)
        {
            if (!tables.ContainsKey("lang_common")) return Slot;
            string save = Language.GetString("digi_top_command_7");
            string sleep = Sleep;
            string tent = Language.GetString("camp_ui_3");
            if (!Valid(save) || !Valid(sleep) || !Valid(tent)) return Slot;
            careChoice = sleep + " + " + save;
            campChoice = tent + " + " + save;
            tableId = tables.Pointer;
            languageCode = code;
        }
        return camp ? campChoice : careChoice;
    }

    static bool Valid(string value) => !string.IsNullOrWhiteSpace(value) && value != Language.error_mes;
}

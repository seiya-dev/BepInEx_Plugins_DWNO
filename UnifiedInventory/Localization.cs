namespace UnifiedInventory;

internal static class Loc
{
    internal static string Items
    {
        get
        {
            string title = Language.GetString("camp_ui_1");
            return string.IsNullOrEmpty(title) || title == Language.error_mes ? "Items" : title;
        }
    }

    // Before the first localization pass, the prefab still contains its lookup key.
    internal static string OriginalTitle(string text)
    {
        if (text != "item_category_0") return text;
        string title = Language.GetString(text);
        return string.IsNullOrEmpty(title) || title == Language.error_mes || title == text ? "Normal" : title;
    }
}

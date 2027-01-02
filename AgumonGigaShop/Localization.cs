using UnityEngine;

namespace AgumonGigaShop;

internal static class Loc
{
    // DWNO uses Unity's Unknown slot for Latin American Spanish (ns).
    const SystemLanguage SpanishLatinAmerica = SystemLanguage.Unknown;

    // Stable CFG section keys and UI object names, independent of the display language.
    internal static readonly string[] SectionKeys = { "Recovery Items", "Battle Items", "Stat Chips", "Digivolution Items", "Food", "Pirate Items", "Leave" };

    internal static string Hint => Language.GetStringWithButtonIcon("RESTAURANT_CAPTION_1");

    internal static string[] MenuLabels
    {
        get
        {
            string evolution = Language.m_language != null && Language.m_language.ContainsKey("lang_common")
                ? Language.GetString("item_category_2") : null;
            if (evolution == Language.error_mes) evolution = null;
            string Evo(string fallback) => string.IsNullOrWhiteSpace(evolution) ? fallback : evolution.Trim();
            return Language.systemLaungage switch
            {
                SystemLanguage.English => new[] { SectionKeys[0], SectionKeys[1], SectionKeys[2], Evo("Digivolution") + " Items", SectionKeys[4], SectionKeys[5], SectionKeys[6] },
                SystemLanguage.Japanese => new[] { "回復アイテム", "戦闘アイテム", "能力アップチップ", Evo("進化") + "アイテム", "食べ物", "海賊アイテム", "やめる" },
                SystemLanguage.French => new[] { "Objets de soin", "Objets de combat", "Puces de stats", "Objets de " + Evo("Digivolution").ToLowerInvariant(), "Nourriture", "Objets de pirate", "Quitter" },
                SystemLanguage.German => new[] { "Heilitems", "Kampfitems", "Statuschips", "Items zur " + Evo("Digitation"), "Nahrung", "Piratengegenstände", "Verlassen" },
                SystemLanguage.Italian => new[] { "Oggetti curativi", "Oggetti da battaglia", "Chip statistiche", "Oggetti per la " + Evo("Digievoluzione").ToLowerInvariant(), "Cibo", "Oggetti dei pirati", "Esci" },
                SystemLanguage.Spanish => new[] { "Objetos curativos", "Objetos de combate", "Chips de atributos", "Objetos de " + Evo("Digievolución").ToLowerInvariant(), "Comida", "Objetos piratas", "Salir" },
                SpanishLatinAmerica => new[] { "Objetos de curación", "Objetos de combate", "Chips de atributos", "Objetos de " + Evo("Digievolución").ToLowerInvariant(), "Comida", "Objetos piratas", "Salir" },
                SystemLanguage.Portuguese => new[] { "Itens de recuperação", "Itens de batalha", "Chips de atributos", "Itens de " + Evo("Digievolução").ToLowerInvariant(), "Comida", "Itens de pirata", "Sair" },
                SystemLanguage.Korean => new[] { "회복 아이템", "전투 아이템", "능력치 강화 칩", Evo("진화") + " 아이템", "음식", "해적 아이템", "나가기" },
                SystemLanguage.ChineseTraditional => new[] { "回復道具", "戰鬥道具", "能力提升晶片", Evo("進化") + "道具", "食物", "海盜道具", "離開" },
                _ => SectionKeys
            };
        }
    }
}

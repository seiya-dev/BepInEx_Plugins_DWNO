using System;
using UnityEngine;

namespace ExtendedStatus;

internal static class Loc
{
    // DWNO uses Unity's Unknown slot for Latin American Spanish (ns).
    const SystemLanguage SpanishLatinAmerica = SystemLanguage.Unknown;

    // History already has the localized caption for the same actions, including Square/X.
    internal static uint HistoryToggleCaption => Language.makeHash("partner_caption_4_0");

    static SystemLanguage Code => Language.systemLaungage;

    static string Pick(string en, string ja, string fr, string de, string it,
        string es, string ptBr, string ko, string zhTw) => Code switch
    {
        SystemLanguage.Japanese => ja,
        SystemLanguage.French => fr,
        SystemLanguage.German => de,
        SystemLanguage.Italian => it,
        SystemLanguage.Spanish or SpanishLatinAmerica => es,
        SystemLanguage.Portuguese => ptBr,
        SystemLanguage.Korean => ko,
        SystemLanguage.ChineseTraditional => zhTw,
        _ => en
    };

    static string Native(string key, string fallback)
    {
        if (Language.m_language == null || !Language.m_language.ContainsKey("lang_common"))
            return fallback;
        string text = Language.GetString(key);
        return string.IsNullOrWhiteSpace(text) || text == Language.error_mes ? fallback : text.Trim();
    }

    internal static string Dash => "-";

    static string Wins =>
        Native("evo_dojo_win", Pick("Wins", "勝利数", "Victoires", "Siege", "Vittorie", "Victorias", "Vitórias", "승리 수", "勝利次數"));

    static string TrainingFailures =>
        Native("evo_dojo_upbringing_miss", Pick("TF", "育成ミス", "EE", "TV", "AF", "EF", "FT", "육성 실수", "培育失誤"));

    static string Age =>
        Native("partner_age", Pick("Age", "誕生から", "Temps vécu", "Lebenszeit", "Età esatta", "Edad exacta", "Idade exata", "생존 시간", "出生時間"));

    static string Lifespan =>
        Code is SystemLanguage.Japanese or SystemLanguage.Korean or SystemLanguage.ChineseTraditional
            ? Native("RESTAURANT_OTHER_PARAM_0", LifespanFallback) : LifespanFallback;
    static string LifespanFallback =>
        Pick("Lifespan", "残り寿命", "Vie restante", "Restzeit", "Vita residua", "Vida restante", "Vida restante", "남은 수명", "剩餘壽命");

    static string EvolutionAge =>
        Pick("Evo. age in", "進化年齢まで", "Âge évol. dans", "Bis Evo-Alter", "Età evo. tra", "Edad evo. en", "Idade evo. em", "진화 연령까지", "距進化年齡");

    // The Japanese table also spells this heading in English.
    internal static string Bonus =>
        Code == SystemLanguage.Japanese ? BonusFallback : Native("training_009", BonusFallback);
    static string BonusFallback =>
        Pick("Bonus", "ボーナス", "Bonus", "Bonus", "Bonus", "Bonificación", "Bônus", "Bonus", "Bonus");

    internal static string Food =>
        Pick("Food", "食事", "Repas", "Essen", "Cibo", "Comida", "Comida", "음식", "食物");

    static string Day =>
        Pick("d", "日", "j", "T", "g", "d", "d", "일", "天");

    internal static string Diathesis =>
        Pick("Diathesis", "素質", "Potentiel", "Potenzial", "Potenziale", "Potencial", "Potencial", "자질", "資質");

    internal static string[] Details => new[] { Wins, TrainingFailures, Age, Lifespan, EvolutionAge };

    internal static string[] Stats => new[]
    {
        Native("CARE_TRAINING_UP_0", "HP"), Native("CARE_TRAINING_UP_1", "MP"),
        Native("CARE_TRAINING_UP_2", "STR"), Native("CARE_TRAINING_UP_3", "STA"),
        Native("CARE_TRAINING_UP_4", "WIS"), Native("CARE_TRAINING_UP_5", "SPD")
    };

    internal static string Duration(float minutes)
    {
        int n = Math.Max(0, (int)minutes);
        return $"{n / 1440}{Day} {n / 60 % 24:00}:{n % 60:00}";
    }
}

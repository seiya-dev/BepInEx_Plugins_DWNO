using UnityEngine;

namespace GameProgress;

internal static class Loc
{
    // DWNO uses Unity's Unknown slot for Latin American Spanish (ns).
    const SystemLanguage SpanishLatinAmerica = SystemLanguage.Unknown;

    // Resolve each label when the menu opens, including after a language change.
    static string Native(string key, string fallback)
    {
        if (Language.m_language == null || !Language.m_language.ContainsKey("lang_common"))
            return fallback;
        var text = Language.GetString(key);
        return string.IsNullOrWhiteSpace(text) || text == Language.error_mes ? fallback : text.Trim();
    }

    static string Pick(string en, string ja, string fr, string de, string it,
        string es, string esLatam, string ptBr, string ko, string zhTw) =>
        Language.systemLaungage switch
        {
            SystemLanguage.Japanese => ja,
            SystemLanguage.French => fr,
            SystemLanguage.German => de,
            SystemLanguage.Italian => it,
            SystemLanguage.Spanish => es,
            SpanishLatinAmerica => esLatam,
            SystemLanguage.Portuguese => ptBr,
            SystemLanguage.Korean => ko,
            SystemLanguage.ChineseTraditional => zhTw,
            _ => en
        };

    internal static string Dash => "-";
    internal static string ExtraChapter => "EX";
    internal static string Caption => $"<icon>L</icon>  <icon>R</icon> {Pages}    <icon>×</icon> {Back}";
    internal static string CaptionWithDetails =>
        $"<icon>L</icon>  <icon>R</icon> {Pages}    <icon>LS↑↓</icon> {Details}    <icon>×</icon> {Back}";

    internal static string ChapterNumber(int number) => string.Format(ChapterFormat, number);
    internal static string Ratio(int count, int max) => $"{count} / {max}";
    internal static string BuildingLevel(int current, int max) => $"{Level} {Ratio(current, max)}";
    internal static string Percent(double value) => $"{value:0.#}%";
    internal static string ItemCount(string item, int count) => $"{item} x{count}";
    internal static string ItemPair(string first, string second) => $"{first} + {second}";
    internal static string Number(long n) =>
        n.ToString("N0", System.Globalization.CultureInfo.InvariantCulture).Replace(',', ' ');
    internal static string Reward(int goal, string item) => $"{Number(goal)} - {item}";
    internal static string Bits(int value) => $"{Number(value)} Bit";
    internal static string FishUnlock(int level, string fish) => $"{Level} {level} - {ItemCount(fish, 2)}";
    internal static string CoinReward => $"{WaruSeadramon} - {Number(2000)} {LuckyCoins}";
    internal static string StatReward(bool all, int goal, int chips) =>
        $"{(all ? AllStats : AnyStat)} {Reward(goal, ItemCount(WisdomChip, chips))}";
    internal static string HpMp => "HP / MP";
    internal static string StrSta => "STR / STA";
    internal static string WisSpd => "WIS / SPD";
    internal static string TimesTen => "x10";

    // English, Japanese, French, German, Italian, Spanish, Latin American Spanish,
    // Brazilian Portuguese, Korean, Traditional Chinese.
    internal static string GameProgress => Pick(
        "Game Progress", "プレイ記録", "Progression", "Fortschritt", "Progressi",
        "Progreso", "Progreso", "Progresso", "게임 진행도", "遊戲進度");
    internal static string Overview => Pick(
        "Overview", "基本情報", "Aperçu", "Übersicht", "Riepilogo",
        "Resumen", "Resumen", "Resumo", "개요", "概覽");
    internal static string Story => Pick(
        "Story", "ストーリー", "Histoire", "Story", "Storia",
        "Historia", "Historia", "História", "스토리", "故事");
    internal static string Town => Pick(
        "Town", "街", "Ville", "Stadt", "Città",
        "Ciudad", "Ciudad", "Cidade", "마을", "城鎮");
    internal static string TownRewards => Pick(
        "Town Rewards", "街の報酬", "Récompenses en ville", "Stadtbelohnungen", "Premi in città",
        "Premios de la ciudad", "Premios de la ciudad", "Prêmios da cidade", "마을 보상", "城鎮獎勵");
    internal static string Collection => Pick(
        "Collection", "コレクション", "Collection", "Sammlung", "Collezione",
        "Colección", "Colección", "Coleção", "수집", "收藏");
    internal static string Exploration => Pick(
        "Exploration", "探索", "Exploration", "Erkundung", "Esplorazione",
        "Exploración", "Exploración", "Exploração", "탐험", "探索");
    internal static string BattleRecords => Pick(
        "Battle Records", "戦闘記録", "Bilan des combats", "Kampfstatistik", "Statistiche lotte",
        "Registro de combates", "Registro de batallas", "Registro de batalhas", "전투 기록", "戰鬥紀錄");
    internal static string SideQuests => Pick(
        "Side Quests", "サブクエスト", "Quêtes annexes", "Nebenquests", "Missioni secondarie",
        "Misiones secundarias", "Misiones secundarias", "Missões secundárias", "서브 퀘스트", "支線任務");

    static string Pages => Pick(
        "Pages", "ページ切替", "Pages", "Seiten", "Pagine",
        "Páginas", "Páginas", "Páginas", "페이지", "切換頁面");
    static string Details => Pick(
        "Details", "詳細", "Détails", "Details", "Dettagli",
        "Detalles", "Detalles", "Detalhes", "상세 정보", "詳細資訊");
    static string Back => Pick(
        "Back", "戻る", "Retour", "Zurück", "Indietro",
        "Atrás", "Volver", "Voltar", "취소", "返回");

    internal static string DataUnavailable => Pick(
        "Data Unavailable", "データなし", "Données indisponibles", "Keine Daten", "Dati non disponibili",
        "Datos no disponibles", "Datos no disponibles", "Dados indisponíveis", "데이터 없음", "無資料");
    internal static string Cleared => Pick(
        "Cleared", "クリア", "Terminé", "Erledigt", "Completata",
        "Completada", "Completada", "Concluída", "완료", "已完成");
    internal static string Active => Pick(
        "Active", "進行中", "En cours", "Aktiv", "In corso",
        "En curso", "En curso", "Em curso", "진행 중", "進行中");
    internal static string Pending => Pick(
        "Pending", "未取得", "En attente", "Offen", "In attesa",
        "Pendiente", "Pendiente", "Pendente", "미획득", "未取得");

    internal static string Chapter => Pick(
        "Chapter", "章", "Chapitre", "Kapitel", "Capitolo",
        "Capítulo", "Capítulo", "Capítulo", "장", "章節");
    static string ChapterFormat => Pick(
        "Chapter {0}", "第{0}章", "Chapitre {0}", "Kapitel {0}", "Capitolo {0}",
        "Capítulo {0}", "Capítulo {0}", "Capítulo {0}", "제{0}장", "第{0}章");
    internal static string ChapterEX => Pick(
        "Chapter EX", "EXシナリオ", "Chapitre EX", "Kapitel EX", "Capitolo EX",
        "Capítulo EX", "Capítulo EX", "Capítulo EX", "EX 시나리오", "EX章");
    internal static string Difficulty => Pick(
        "Difficulty", "難易度", "Difficulté", "Schwierigkeit", "Difficoltà",
        "Dificultad", "Dificultad", "Dificuldade", "난이도", "難易度");
    internal static string Beginner => Pick(
        "Beginner", "ビギナー", "Débutant", "Anfänger", "Principiante",
        "Principiante", "Principiante", "Iniciante", "초보자", "初學者");
    internal static string Easy => Pick(
        "Easy", "イージー", "Facile", "Leicht", "Facile",
        "Fácil", "Fácil", "Fácil", "쉬움", "簡單");
    internal static string Normal => Pick(
        "Normal", "ノーマル", "Normal", "Normal", "Normale",
        "Normal", "Normal", "Normal", "보통", "普通");
    internal static string Hard => Pick(
        "Hard", "ハード", "Difficile", "Schwer", "Difficile",
        "Difícil", "Difícil", "Difícil", "어려움", "困難");
    internal static string Epilogue => Pick(
        "Epilogue", "エピローグ", "Épilogue", "Epilog", "Epilogo",
        "Epílogo", "Epílogo", "Epílogo", "에필로그", "尾聲");
    internal static string SpecialDigiEggNotice => Pick(
        "Special DigiEgg Notice", "特別なデジタマのお知らせ", "Avis de Digi-œuf spécial", "Info zum Spezial-DigiEi", "Avviso Digiuovo speciale",
        "Aviso de Digihuevo especial", "Aviso de Digihuevo especial", "Aviso de Digiovo especial", "특별한 디지타마 안내", "特殊數碼蛋通知");
    internal static string ExtraScenarios => Pick(
        "Extra Scenarios", "追加シナリオ", "Scénarios bonus", "Zusatzszenarien", "Scenari extra",
        "Historias extra", "Historias extra", "Histórias extras", "추가 시나리오", "追加劇情");
    internal static string ToiletCrisis => Pick(
        "Toilet Crisis", "トイレの危機", "Crise des toilettes", "Toilettenkrise", "Emergenza bagno",
        "Crisis de los baños", "Crisis de los baños", "Crise dos banheiros", "화장실 위기", "廁所危機");
    internal static string ThreeGodsOfDestruction => Pick(
        "Three Gods of Destruction", "三大破壊神", "Les trois dieux destructeurs", "Drei Götter der Zerstörung", "Tre dei della distruzione",
        "Tres dioses de la destrucción", "Tres dioses de la destrucción", "Três deuses da destruição", "세 파괴신", "三大破壞神");
    internal static string MameoBattle => Pick(
        "Mameo Battle", "マメオとの戦い", "Combat contre Mameo", "Kampf gegen Mameo", "Lotta con Mameo",
        "Combate contra Mameo", "Batalla contra Mameo", "Batalha contra Mameo", "콩알맨과의 전투", "與豆男對戰");
    internal static string Meicrackmon => Pick(
        "Meicrackmon", "メイクラックモン", "Meicrackmon", "Maycrackmon", "Maycrackmon",
        "Maycrackmon", "Maycrackmon", "Maycrackmon", "메이크랙몬", "大緬因貓獸");
    internal static string Darkness => Pick(
        "Darkness", "闇", "Ténèbres", "Finsternis", "Oscurità",
        "Oscuridad", "Oscuridad", "Escuridão", "어둠", "黑暗");

    internal static string Prosperity => Pick(
        "Prosperity", "繁栄度", "Prospérité", "Wohlstand", "Prosperità",
        "Prosperidad", "Prosperidad", "Prosperidade", "번영도", "繁榮度");
    internal static string JijimonReports => Pick(
        "Jijimon Reports", "ジジモンの報告", "Rapports de Jijimon", "Jijimons Berichte", "Rapporti di Jijimon",
        "Informes de Jijimon", "Informes de Jijimon", "Relatórios de Jijimon", "할배몬의 보고", "公公獸的報告");
    internal static string DojoBlockNotice => Pick(
        "Dojo Block Notice", "道場の進化ブロック通知", "Avis de blocage du dojo", "Dojo-Sperrhinweis", "Avviso di blocco del dojo",
        "Aviso de bloqueo del dojo", "Aviso de bloqueo del dojo", "Aviso de bloqueio do dojo", "도장 진화 제한 안내", "道場進化封鎖通知");
    internal static string RinasProsperityGift => Pick(
        "Rina's Prosperity Gift", "リナの繁栄度報酬", "Cadeau de prospérité de Rina", "Rinas Wohlstandsgeschenk", "Premio prosperità di Rina",
        "Regalo de prosperidad de Rina", "Regalo de prosperidad de Rina", "Presente de prosperidade da Rina", "리나의 번영도 보상", "莉娜的繁榮獎勵");
    static string Level => Pick(
        "Lv.", "Lv", "Niv.", "Lv.", "Liv.",
        "Nv.", "Nv.", "Nv.", "Lv.", "Lv.");

    internal static string PartnerInteractions => Pick(
        "Partner Interactions", "パートナーとの交流回数", "Échanges avec les partenaires", "Partnerinteraktionen", "Interazioni con i partner",
        "Interacciones con compañeros", "Interacciones con compañeros", "Interações com parceiros", "파트너 교류 횟수", "夥伴互動次數");
    internal static string OldestPartnerDays => Pick(
        "Oldest Partner (Days)", "最高年齢（日）", "Âge record (jours)", "Höchstalter (Tage)", "Età massima (giorni)",
        "Edad máxima (días)", "Edad máxima (días)", "Idade máxima (dias)", "최고 나이(일)", "最高年齡（天）");
    internal static string ColosseumClears => Pick(
        "Colosseum Clears", "コロシアムクリア数", "Épreuves du Colisée réussies", "Erfolge im Kolosseum", "Prove del Colosseo superate",
        "Pruebas del coliseo superadas", "Pruebas del coliseo superadas", "Provas do Coliseu concluídas", "콜로세움 클리어 수", "競技場通關數");
    internal static string ColosseumVictories => Pick(
        "Colosseum Victories", "コロシアム勝利数", "Victoires au Colisée", "Siege im Kolosseum", "Vittorie al Colosseo",
        "Victorias en el coliseo", "Victorias en el coliseo", "Vitórias no Coliseu", "콜로세움 승리 수", "競技場勝利次數");
    internal static string FishingRewards => Pick(
        "Fishing Rewards", "釣り報酬", "Récompenses de pêche", "Angelbelohnungen", "Premi di pesca",
        "Recompensas de pesca", "Recompensas de pesca", "Recompensas de pesca", "낚시 보상", "釣魚獎勵");
    internal static string ItemShop => Pick(
        "Item Shop", "アイテム屋", "Boutique d’objets", "Item-Laden", "Negozio di oggetti",
        "Tienda de objetos", "Tienda de objetos", "Loja de itens", "아이템 상점", "道具店");
    internal static string StayInArea => Pick(
        "Stay in the Fishing Hole", "釣り堀から出ない", "Rester dans la zone", "Im Angelgebiet bleiben", "Resta nella zona di pesca",
        "No salgas de la zona", "No salgas de la zona", "Não saia da área", "낚시터를 떠나지 않기", "不可離開釣魚池");
    internal static string NoReload => Pick(
        "Do Not Load a Save", "セーブデータをロードしない", "Ne pas charger de partie", "Keinen Spielstand laden", "Non caricare salvataggi",
        "No cargues la partida", "No cargues la partida", "Não carregue o jogo", "저장 데이터 불러오기 금지", "不可讀取存檔");
    internal static string ItemCountOne => "x1";
    internal static string Exchange(string fish, int count, string gear) => $"{ItemCount(fish, count)} - {gear}";
    internal static string Upgrade(int level, string tent, int cost) => $"{Level} {level} - {tent} ({Bits(cost)})";
    internal static string FishingHole => Pick(
        "Fishing Hole", "釣り堀", "Étang de pêche", "Angelteich", "Laghetto di pesca",
        "Estanque de pesca", "Estanque de pesca", "Lago de pesca", "낚시터", "釣魚池");
    internal static string MetMegaSeadramon => Pick(
        "Met MegaSeadramon", "メガシードラモンと会話", "MegaSeadramon rencontré", "MegaSeadramon getroffen", "MegaSeadramon incontrato",
        "MegaSeadramon conocido", "MegaSeadramon conocido", "MegaSeadramon encontrado", "메가시드라몬과 대화", "已與超海龍獸交談");
    internal static string LuckyCoins => Pick(
        "Lucky Coins", "ラッキーコイン", "jetons chance", "Glücksmünzen", "monete fortunate",
        "monedas de la suerte", "monedas de la suerte", "moedas da sorte", "럭키 코인", "幸運硬幣");
    internal static string CurrentBits => Pick(
        "Bit on Hand", "所持金", "Bit en poche", "Bit im Besitz", "Bit disponibili",
        "Bit disponibles", "Bit disponibles", "Bit disponíveis", "보유 Bit", "持有金額");
    internal static string MaxedFacilities => Pick(
        "Max-Level Facilities", "最高レベルの施設", "Bâtiments au niveau max.", "Gebäude auf Maximalstufe", "Edifici al livello massimo",
        "Edificios al nivel máximo", "Edificios al nivel máximo", "Prédios no nível máximo", "최고 레벨 시설", "滿級設施");
    internal static string AllMiniChips => Pick(
        "All 6 Chip Minis", "ミニチップ全6種", "6 types de mini-puces", "Alle 6 Mini-Chips", "Tutti i 6 mini chip",
        "Los 6 minichips", "Los 6 minichips", "Os 6 minichips", "미니 칩 6종", "全部6種迷你晶片");
    internal static string AllChips => Pick(
        "All 6 Chips", "チップ全6種", "6 types de puces", "Alle 6 Chips", "Tutti i 6 chip",
        "Los 6 chips", "Los 6 chips", "Os 6 chips", "칩 6종", "全部6種晶片");
    internal static string WarehouseSlots => Pick(
        "Warehouse Slots Used", "倉庫の使用枠", "Places occupées au dépôt", "Belegte Lagerplätze", "Spazi occupati in deposito",
        "Espacios usados en el almacén", "Espacios usados en el almacén", "Espaços usados no depósito", "창고 사용 칸", "倉庫已用欄位");
    internal static string MarketSales => Pick(
        "Stock Market Sales (Bit)", "相場の売上累計", "Ventes en bourse (Bit)", "Börsenerlöse (Bit)", "Vendite in borsa (Bit)",
        "Ventas en bolsa (Bit)", "Ventas en bolsa (Bit)", "Vendas na bolsa (Bit)", "거래소 누적 매출", "交易所累計銷售額");
    internal static string TamerLevel => Pick(
        "Tamer Level", "テイマーレベル", "Niveau de dresseur", "Tamer-Level", "Livello domatore",
        "Nivel de domador", "Nivel de domador", "Nível de domador", "테이머 레벨", "馴獸師等級");
    internal static string HpMpGoal => Pick(
        "HP / MP Threshold", "HP・MPの条件値", "Seuil PV / PM", "HP-/MP-Schwelle", "Soglia HP / MP",
        "Umbral de PS / PM", "Umbral de PS / PM", "Limite de HP / MP", "HP / MP 기준", "HP / MP 門檻");
    internal static string AnyStat => Pick(
        "Any Stat", "いずれか", "Une stat", "Ein Wert", "Una stat.",
        "Una estad.", "Una estad.", "Um atributo", "한 능력치", "任一能力");
    internal static string AllStats => Pick(
        "All Stats", "すべて", "Toutes", "Alle Werte", "Tutte",
        "Todas", "Todas", "Todos", "모든 능력치", "全部能力");
    internal static string RewardsClaimed => Pick(
        "Rewards Claimed", "獲得報酬数", "Récompenses reçues", "Belohnungen erhalten", "Premi riscossi",
        "Recompensas recibidas", "Recompensas recibidas", "Prêmios recebidos", "획득한 보상", "已領取獎勵");
    internal static string Claimed => Pick(
        "Claimed", "取得済み", "Reçu", "Erhalten", "Riscosso",
        "Recibido", "Recibido", "Recebido", "획득 완료", "已領取");
    internal static string GoalMet => Pick(
        "Goal Met", "条件達成", "But atteint", "Ziel erreicht", "Raggiunto",
        "Logrado", "Logrado", "Atingido", "목표 달성", "已達標");

    internal static string DigimonRaised => Pick(
        "Digimon Raised", "育成したデジモン", "Digimon élevés", "Aufgezogene Digimon", "Digimon allevati",
        "Digimon criados", "Digimon criados", "Digimon criados", "육성한 디지몬", "培育過的數碼寶貝");
    internal static string RaisedOrDefeated => Pick(
        "Raised or Defeated", "育成または撃破", "Élevés ou vaincus", "Aufgezogen oder besiegt", "Allevati o sconfitti",
        "Criados o derrotados", "Criados o derrotados", "Criados ou derrotados", "육성 또는 격파", "培育或擊敗");
    internal static string DigimonDefeated => Pick(
        "Digimon Defeated", "撃破したデジモン", "Digimon vaincus", "Besiegte Digimon", "Digimon sconfitti",
        "Digimon derrotados", "Digimon derrotados", "Digimon derrotados", "쓰러뜨린 디지몬", "擊敗過的數碼寶貝");
    internal static string DigimonCards => Pick(
        "Digimon Cards", "デジモンカード", "Cartes Digimon", "Digimon-Karten", "Carte Digimon",
        "Cartas Digimon", "Cartas Digimon", "Cartas Digimon", "디지몬 카드", "數碼寶貝卡片");
    internal static string AttackSkills => Pick(
        "Attack Skills", "攻撃スキル", "Compétences d'attaque", "Angriffstechniken", "Abilità di attacco",
        "Habilidades de ataque", "Habilidades de ataque", "Habilidades de ataque", "공격 스킬", "攻擊技能");
    internal static string TamerSkills => Pick(
        "Tamer Skills", "テイマースキル", "Compétences de dresseur", "Zähmerfähigkeiten", "Abilità Domatore",
        "Habilidades de entrenador", "Habilidades de entrenamiento", "Habilidades de Domador", "테이머 스킬", "馴獸師技能");

    internal static string Unvisited => Pick(
        "Unvisited", "未訪問", "Non visité", "Unbesucht", "Non visitata",
        "Sin visitar", "Sin visitar", "Não visitada", "미방문", "未造訪");
    internal static string Visited => Pick(
        "Visited", "訪問済み", "Visité", "Besucht", "Visitata",
        "Visitada", "Visitada", "Visitada", "방문 완료", "已造訪");
    internal static string AreasVisited => Pick(
        "Areas Visited", "訪問エリア数", "Zones visitées", "Besuchte Gebiete", "Aree visitate",
        "Zonas visitadas", "Zonas visitadas", "Áreas visitadas", "방문한 지역", "已造訪區域");

    internal static string BattlesWon => Pick(
        "Battles Won", "戦闘勝利数", "Combats gagnés", "Gewonnene Kämpfe", "Lotte vinte",
        "Combates ganados", "Batallas ganadas", "Batalhas vencidas", "승리한 전투", "戰鬥勝利次數");
    internal static string Battles => Pick(
        "Battles", "戦闘回数", "Combats", "Kämpfe", "Lotte",
        "Combates", "Batallas", "Batalhas", "전투 횟수", "戰鬥次數");
    internal static string Victories => Pick(
        "Victories", "勝利数", "Victoires", "Siege", "Vittorie",
        "Victorias", "Victorias", "Vitórias", "승리 횟수", "勝利次數");
    internal static string WinRate => Pick(
        "Win Rate", "勝率", "Taux de victoire", "Siegesquote", "Percentuale vittorie",
        "Porcentaje de victorias", "Porcentaje de victorias", "Taxa de vitórias", "승률", "勝率");
    internal static string EnemiesDefeated => Pick(
        "Enemies Defeated", "敵撃破数", "Ennemis vaincus", "Besiegte Gegner", "Nemici sconfitti",
        "Enemigos derrotados", "Enemigos derrotados", "Inimigos derrotados", "쓰러뜨린 적", "擊敗敵人數");

    internal static string QuestClears => Pick(
        "Quest Clears", "クリアしたクエスト", "Quêtes terminées", "Erledigte Quests", "Missioni completate",
        "Misiones completadas", "Misiones completadas", "Missões concluídas", "완료한 퀘스트", "已完成任務");
    internal static string InProgress => Pick(
        "In Progress", "進行中", "En cours", "In Arbeit", "In corso",
        "En curso", "En curso", "Em andamento", "진행 중", "進行中");
    internal static string NoProgressRecorded => Pick(
        "No Progress Recorded", "進行記録なし", "Sans progression", "Kein Fortschritt", "Nessun progresso",
        "Sin progreso registrado", "Sin progreso registrado", "Sem progresso registrado", "진행 기록 없음", "無進度紀錄");

    internal static string CherubimonGood => Pick(
        "Cherubimon (Good)", "ケルビモン（善）", "Cherubimon (bon)", "Cherubimon (Gut)", "Cherubimon (Buono)",
        "Cherubimon (Bueno)", "Cherubimon (Bueno)", "Cherubimon (Bom)", "켈비몬(선)", "基路比獸（善）");
    internal static string RedGoldVeedramon => Pick(
        "Red (Gold) Veedramon", "レッド（ゴールド）ブイドラモン", "Red (Gold) Veedramon", "Red (Gold) Veedramon", "Red (Gold) Veedramon",
        "Red (Gold) Veedramon", "Red (Gold) Veedramon", "Red (Gold) Veedramon", "레드(골드)브이드라몬", "紅色（黃金）V龍獸");
    internal static string Belphemon => Pick(
        "Belphemon", "ベルフェモン", "Belphemon", "Belphemon", "Belphemon",
        "Belphemon", "Belphemon", "Belphemon", "벨페몬", "貝爾菲獸");

    // Game UI
    internal static string BusinessDistrict => Native("area_name_0120", "Business District");
    internal static string DimensionalDistrict => Native("area_name_0160", "Dimensional District");
    internal static string EntertainmentDistrict => Native("area_name_0140", "Entertainment District");
    internal static string Map => Native("digi_top_command_3", "Map");
    internal static string No => Native("dialog_no_0", "No");
    internal static string Yes => Native("dialog_yes_0", "Yes");

    // Town rewards
    internal const string DigifryKey = "item_food_073";
    internal static string Digifry => Native(DigifryKey, "Digifry");
    internal const string DigicrucianKey = "item_food_074";
    internal static string Digicrucian => Native(DigicrucianKey, "Digicrucian");
    internal const string DigikoiKey = "item_food_075";
    internal static string Digikoi => Native(DigikoiKey, "Digikoi");
    internal const string DigitroutKey = "item_food_079";
    internal static string Digitrout => Native(DigitroutKey, "Digitrout");
    internal const string BlackDigitroutKey = "item_food_080";
    internal static string BlackDigitrout => Native(BlackDigitroutKey, "Black Digitrout");
    internal const string DigiloachKey = "item_food_081";
    internal static string Digiloach => Native(DigiloachKey, "Digiloach");
    internal const string DigiarowanaKey = "item_food_084";
    internal static string Digiarowana => Native(DigiarowanaKey, "Digiarowana");
    internal const string GoodRodKey = "item_keyitem_002";
    internal static string GoodRod => Native(GoodRodKey, "Good Fishing Rod");
    internal const string FeatherLureKey = "item_keyitem_003";
    internal static string FeatherLure => Native(FeatherLureKey, "Feather Lure");
    internal const string SnakeLureKey = "item_keyitem_004";
    internal static string SnakeLure => Native(SnakeLureKey, "Snake Lure");
    internal const string FrogLureKey = "item_keyitem_005";
    internal static string FrogLure => Native(FrogLureKey, "Frog Lure");
    internal const string CrayfishLureKey = "item_keyitem_006";
    internal static string CrayfishLure => Native(CrayfishLureKey, "Crayfish Lure");
    internal const string TentKey = "item_keyitem_007";
    internal static string Tent => Native(TentKey, "Tent");
    internal const string PremiumTentKey = "item_keyitem_008";
    internal static string PremiumTent => Native(PremiumTentKey, "Premium Tent");
    internal const string MasterTentKey = "item_keyitem_009";
    internal static string MasterTent => Native(MasterTentKey, "Master Tent");
    internal const string DigitunaKey = "item_food_087";
    internal const string DigisnakeheadKey = "item_food_086";
    internal static string Digituna => Native(DigitunaKey, "Digituna");
    internal static string Digisnakehead => Native(DigisnakeheadKey, "Digisnakehead");
    internal static string MpChip => Native("item_other_006", "MP Chip");
    internal static string StrengthChip => Native("item_other_007", "Strength Chip");
    internal static string WisdomChip => Native("item_other_009", "Wisdom Chip");
    internal static string Ossoculite => Native("item_evolution_059", "Ossoculite");
    internal static string Extracaptivite => Native("item_evolution_060", "Extracaptivite");
    internal static string Vertecandescite => Native("item_evolution_062", "Vertecandescite");
    internal static string Scitiferinice => Native("item_evolution_077", "Scitiferinice");
    internal static string Altisolumice => Native("item_evolution_078", "Altisolumice");
    internal static string Noxipretiosice => Native("item_evolution_083", "Noxipretiosice");
    internal static string Nymphalice => Native("item_evolution_084", "Nymphalice");
    internal static string Auriferinice => Native("item_evolution_115", "Auriferinice");
    internal static string Risicoelice => Native("item_evolution_119", "Risicoelice");
    internal static string Gravivestitine => Native("item_evolution_138", "Gravivestitine");
    internal static string Sophicoeline => Native("item_evolution_139", "Sophicoeline");
    internal static string Tenebrivirine => Native("item_evolution_144", "Tenebrivirine");
    internal static string Iramagine => Native("item_evolution_159", "Iramagine");
    internal static string Impudentine => Native("item_evolution_178", "Impudentine");
    internal static string Dirumpimpetice => Native("item_evolution_090", "Dirumpimpetice");
    internal static string Ferrumachinice => Native("item_evolution_066", "Ferrumachinice");
    internal static string Fortidracine => Native("item_evolution_124", "Fortidracine");
    internal static string Hebetimpetine => Native("item_evolution_150", "Hebetimpetine");
    internal static string Infinitine => Native("item_evolution_152", "Infinitine");
    internal static string Lanceaesquetrine => Native("item_evolution_137", "Lanceaesquetrine");
    internal static string Machinimarine => Native("item_evolution_162", "Machinimarine");
    internal static string Parvularmice => Native("item_evolution_087", "Parvularmice");
    internal static string RottingMelon => Native("item_food_019", "Rotting Melon");
    internal static string Salicelerine => Native("item_evolution_188", "Salicelerine");
    internal static string Solluxine => Native("item_evolution_125", "Solluxine");
    internal static string SpeedChip => Native("item_other_010", "Speed Chip");
    internal static string StaminaChip => Native("item_other_008", "Stamina Chip");
    internal static string Tormentilupine => Native("item_evolution_126", "Tormentilupine");

    // Characters
    internal static string AeroVeedramon => Native("e017", "AeroVeedramon");
    internal static string Agumon => Native("c046", "Agumon");
    internal static string AgumonBlack => Native("c030", "Agumon (Black)");
    internal static string Agunimon => Native("e059", "Agunimon");
    internal static string Alphamon => Native("f064", "Alphamon");
    internal static string Angemon => Native("d004", "Angemon");
    internal static string Antylamon => Native("e013", "Antylamon");
    internal static string Arresterdramon => Native("f076", "Arresterdramon");
    internal static string BanchoLeomon => Native("f032", "BanchoLeomon");
    internal static string Barbamon => Native("f043", "Barbamon");
    internal static string Beelzemon => Native("f030", "Beelzemon");
    internal static string BelphemonSM => Native("f042", "Belphemon SM");
    internal static string Birdramon => Native("d003", "Birdramon");
    internal static string Biyomon => Native("c003", "Biyomon");
    internal static string BlackWarGreymon => Native("f049", "BlackWarGreymon");
    internal static string Boltmon => Native("f035", "Boltmon");
    internal static string BomberNanimon => Native("d038", "BomberNanimon");
    internal static string Chaosmon => Native("g017", "Chaosmon");
    internal static string Cherubimon => Native("f016", "Cherubimon");
    internal static string ClearAgumon => Native("c039", "ClearAgumon");
    internal static string Craniamon => Native("f048", "Craniamon");
    internal static string Creepymon => Native("f036", "Creepymon");
    internal static string Darkdramon => Native("f073", "Darkdramon");
    internal static string DemiDevimon => Native("c027", "DemiDevimon");
    internal static string Devimon => Native("d019", "Devimon");
    internal static string Dianamon => Native("f072", "Dianamon");
    internal static string Doumon => Native("e052", "Doumon");
    internal static string Dynasmon => Native("f060", "Dynasmon");
    internal static string EmperorGreymon => Native("f074", "EmperorGreymon");
    internal static string Etemon => Native("e055", "Etemon");
    internal static string ExVeemon => Native("d009", "ExVeemon");
    internal static string Examon => Native("f044", "Examon");
    internal static string Fugamon => Native("d047", "Fugamon");
    internal static string Gabumon => Native("c047", "Gabumon");
    internal static string Gankoomon => Native("f046", "Gankoomon");
    internal static string GaoGamon => Native("d016", "GaoGamon");
    internal static string Gaomon => Native("c016", "Gaomon");
    internal static string Gargomon => Native("d013", "Gargomon");
    internal static string Garudamon => Native("e003", "Garudamon");
    internal static string Garurumon => Native("d002", "Garurumon");
    internal static string Goblimon => Native("c025", "Goblimon");
    internal static string Gomamon => Native("c006", "Gomamon");
    internal static string Gotsumon => Native("c024", "Gotsumon");
    internal static string GranKuwagamon => Native("f040", "GranKuwagamon");
    internal static string GrapLeomon => Native("e030", "GrapLeomon");
    internal static string Greymon => Native("d001", "Greymon");
    internal static string GreymonBlue => Native("d053", "Greymon (Blue)");
    internal static string Guardromon => Native("d034", "Guardromon");
    internal static string Gumdramon => Native("c044", "Gumdramon");
    internal static string Hackmon => Native("c029", "Hackmon");
    internal static string Hagurumon => Native("c023", "Hagurumon");
    internal static string HerculesKabuterimon => Native("f007", "HerculesKabuterimon");
    internal static string Ikkakumon => Native("d006", "Ikkakumon");
    internal static string Imperialdramon => Native("card_349", "Imperialdramon");
    internal static string Infermon => Native("e054", "Infermon");
    internal static string Jesmon => Native("f065", "Jesmon");
    internal static string Justimon => Native("f023", "Justimon");
    internal static string Kabuterimon => Native("d005", "Kabuterimon");
    internal static string Kentaurosmon => Native("f047", "Kentaurosmon");
    internal static string Kuwagamon => Native("d033", "Kuwagamon");
    internal static string Kyubimon => Native("d015", "Kyubimon");
    internal static string LadyDevimon => Native("e019", "LadyDevimon");
    internal static string Leomon => Native("d024", "Leomon");
    internal static string Leopardmon => Native("f059", "Leopardmon");
    internal static string Leviamon => Native("f033", "Leviamon");
    internal static string Lilithmon => Native("f022", "Lilithmon");
    internal static string Lillymon => Native("e007", "Lillymon");
    internal static string Lopmon => Native("c014", "Lopmon");
    internal static string LordKnightmon => Native("f034", "LordKnightmon");
    internal static string Lucemon => Native("c028", "Lucemon");
    internal static string LucemonFM => Native("e024", "Lucemon FM");
    internal static string LucemonSM => Native("f026", "Lucemon SM");
    internal static string MachGaogamon => Native("e015", "MachGaogamon");
    internal static string MagnaAngemon => Native("e004", "MagnaAngemon");
    internal static string MagnaGarurumon => Native("f075", "MagnaGarurumon");
    internal static string Magnamon => Native("f012", "Magnamon");
    internal static string Mamemon => Native("e021", "Mamemon");
    internal static string MarineAngemon => Native("f011", "MarineAngemon");
    internal static string MegaGargomon => Native("f015", "MegaGargomon");
    internal static string MegaKabuterimon => Native("e005", "MegaKabuterimon");
    internal static string MegaKabuterimonBlue => Native("e047", "MegaKabuterimon (Blue)");
    internal static string MegaSeadramon => Native("e036", "MegaSeadramon");
    internal static string Megadramon => Native("e028", "Megadramon");
    internal static string Meicoomon => Native("d065", "Meicoomon");
    internal static string Meramon => Native("d025", "Meramon");
    internal static string MetalEtemon => Native("f054", "MetalEtemon");
    internal static string MetalGarurumon => Native("f003", "MetalGarurumon");
    internal static string MetalGreymon => Native("e001", "MetalGreymon");
    internal static string MetalMamemon => Native("e022", "MetalMamemon");
    internal static string MetalSeadramon => Native("f039", "MetalSeadramon");
    internal static string MetalTyrannomon => Native("e025", "MetalTyrannomon");
    internal static string Meteormon => Native("e044", "Meteormon");
    internal static string Minervamon => Native("f071", "Minervamon");
    internal static string MirageGaogamon => Native("f018", "MirageGaogamon");
    internal static string Monzaemon => Native("e056", "Monzaemon");
    internal static string Myotismon => Native("e018", "Myotismon");
    internal static string Nanimon => Native("d029", "Nanimon");
    internal static string Numemon => Native("d059", "Numemon");
    internal static string Ogremon => Native("d023", "Ogremon");
    internal static string Okuwamon => Native("e037", "Okuwamon");
    internal static string OmegaShoutmon => Native("f077", "OmegaShoutmon");
    internal static string Omegamon => Native("g001", "Omegamon");
    internal static string Ophanimon => Native("f056", "Ophanimon");
    internal static string Paildramon => Native("e009", "Paildramon");
    internal static string Palmon => Native("c007", "Palmon");
    internal static string Patamon => Native("c004", "Patamon");
    internal static string Phoenixmon => Native("f005", "Phoenixmon");
    internal static string Piedmon => Native("f025", "Piedmon");
    internal static string PlatinumNumemon => Native("f055", "PlatinumNumemon");
    internal static string Psychemon => Native("c033", "Psychemon");
    internal static string Rapidmon => Native("e012", "Rapidmon");
    internal static string Renamon => Native("c015", "Renamon");
    internal static string Rina => Native("z001", "Rina");
    internal static string Rosemon => Native("f009", "Rosemon");
    internal static string RosemonBurstMode => Native("g016", "Rosemon Burst Mode");
    internal static string RustTyranomon => Native("f027", "RustTyranomon");
    internal static string Sakuyamon => Native("f017", "Sakuyamon");
    internal static string Samudramon => Native("f028", "Samudramon");
    internal static string Seadramon => Native("d032", "Seadramon");
    internal static string Seraphimon => Native("f006", "Seraphimon");
    internal static string ShineGreymon => Native("f002", "ShineGreymon");
    internal static string SkullGreymon => Native("e026", "SkullGreymon");
    internal static string SnowGoblimon => Native("c041", "SnowGoblimon");
    internal static string Stingmon => Native("d011", "Stingmon");
    internal static string Sukamon => Native("d061", "Sukamon");
    internal static string Susanomon => Native("f068", "Susanomon");
    internal static string Tentomon => Native("c005", "Tentomon");
    internal static string Terriermon => Native("c013", "Terriermon");
    internal static string Titamon => Native("f045", "Titamon");
    internal static string Togemon => Native("d007", "Togemon");
    internal static string ToyAgumon => Native("c026", "ToyAgumon");
    internal static string ToyAgumonBlack => Native("c038", "ToyAgumon (Black)");
    internal static string Tsukaimon => Native("c034", "Tsukaimon");
    internal static string Turuiemon => Native("d014", "Turuiemon");
    internal static string Tyrannomon => Native("d021", "Tyrannomon");
    internal static string Veedramon => Native("d020", "Veedramon");
    internal static string Veemon => Native("c009", "Veemon");
    internal static string Vegiemon => Native("d027", "Vegiemon");
    internal static string VenomMyotismon => Native("f021", "VenomMyotismon");
    internal static string Vikemon => Native("f008", "Vikemon");
    internal static string WarGreymon => Native("f001", "WarGreymon");
    internal static string WaruSeadramon => Native("e053", "WaruSeadramon");
    internal static string WereGarurumon => Native("e002", "WereGarurumon");
    internal static string Wizardmon => Native("d018", "Wizardmon");
    internal static string Woodmon => Native("d037", "Woodmon");
    internal static string Wormmon => Native("c011", "Wormmon");
    internal static string Youkomon => Native("d049", "Youkomon");
    internal static string Zudomon => Native("e006", "Zudomon");
}

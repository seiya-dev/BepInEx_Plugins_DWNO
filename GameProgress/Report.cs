using System;
using System.Collections.Generic;
using static StorageData;
using Facility = ParameterTownGradeUpData.TownGradeUpKindIndex;
using Map = AppInfo.MAP;

namespace GameProgress;

internal sealed class Page
{
    internal const int Size = 8;
    internal readonly string Title;
    internal readonly Dictionary<int, string> Headings = new();
    internal readonly List<(string Key, string Value)> Rows = new();
    internal int Parts => Math.Max(1, (Rows.Count + Size - 1) / Size);
    internal Page(string title) => Title = title;
    internal void Add(string name, object value) =>
        Rows.Add((name ?? Loc.Dash, value?.ToString() ?? Loc.Dash));
    internal void Group()
    {
        while (Rows.Count % Size != 0) Add(string.Empty, string.Empty);
    }
}

// Snapshot the current slot only when the player opens Game Progress.
internal sealed class Report
{
    internal readonly List<Page> Pages = new();
    readonly CBitFlag flags = m_ScenarioProgressData.m_ScenarioFlag;
    bool Has(int bit) => flags[(uint)bit];
    static string State(bool done, bool started) => done ? Loc.Cleared : started ? Loc.Active : Loc.Dash;
    static string Yes(bool on) => on ? Loc.Yes : Loc.No;

    internal Report()
    {
        var summary = new Page(Loc.Overview);
        Pages.Add(summary);
        Section(Loc.Story, p => Story(p, summary));
        Section(Loc.Town, p => Town(p, summary));
        Section(Loc.TownRewards, TownRewards);
        Section(Loc.Collection, p => Collection(p, summary));
        Section(Loc.Exploration, p => Exploration(p, summary));
        Section(Loc.BattleRecords, p => Battles(p, summary));
        Section(Loc.SideQuests, p => Quests(p, summary));
    }

    void Section(string title, Action<Page> fill)
    {
        var page = new Page(title);
        Pages.Add(page);
        try { fill(page); }
        catch (Exception ex)
        {
            Plugin.Logger.LogWarning($"{title}: {ex}");
            page.Add(Loc.DataUnavailable, Loc.Dash);
        }
    }

    void Story(Page page, Page summary)
    {
        var chapter = (int)m_ScenarioProgressData.m_ChapterNo;
        string label = chapter == 4 ? Loc.ExtraChapter : (uint)chapter < 4 ? (chapter + 1).ToString() : Loc.Dash;
        summary.Add(Loc.Chapter, label);
        summary.Add(Loc.Difficulty, (int)m_playerData.Difficulty switch
        {
            0 => Loc.Easy, 1 => Loc.Normal, 2 => Loc.Hard, 3 => Loc.Beginner, _ => Loc.Dash
        });
        int[] ends = { 52, 108, 127, 152, 305 };
        for (int i = 0; i < ends.Length; i++)
            page.Add(i == 4 ? Loc.ChapterEX : Loc.ChapterNumber(i + 1),
                State(Has(ends[i]), chapter == i));
        page.Add(Loc.Epilogue, Yes(Has(3190)));
        page.Add(Loc.SpecialDigiEggNotice, Yes(Has(306)));
        page.Group();
        page.Add(Loc.ExtraScenarios, string.Empty);
        page.Add(Loc.Rina, State(Has(173), Has(174)));
        page.Add(Loc.Meicoomon, State(Has(199), Has(191)));
        page.Add(Loc.ToiletCrisis, State(Has(222), Has(205)));
        page.Add(Loc.ThreeGodsOfDestruction, State(Has(244), Has(231)));
        page.Add(Loc.MameoBattle, State(Has(246), Has(245)));
        page.Add(Loc.Meicrackmon, State(Has(260), Has(251)));
        page.Add(Loc.Darkness, State(Has(280), Has(271)));
    }

    void Town(Page page, Page summary)
    {
        const int maxProsperity = 200; // Cap in PlayerData.set_m_TownDevelopPoint.
        var prosperity = Loc.Ratio((int)m_playerData.m_TownDevelopPoint, maxProsperity);
        summary.Add(Loc.Prosperity, prosperity);
        page.Add(Loc.Prosperity, prosperity);
        page.Add(Loc.BusinessDistrict, Yes(Has(3196)));
        page.Add(Loc.EntertainmentDistrict, Yes(Has(3197)));
        page.Add(Loc.DimensionalDistrict, Yes(Has(3198)));
        var missing = new List<string>();
        foreach (var (name, bit) in Milestones.Reports)
            if (!Has(bit)) missing.Add(name());
        int total = Milestones.Reports.Length;
        page.Add(Loc.JijimonReports, Loc.Ratio(total - missing.Count, total));
        page.Add(Loc.DojoBlockNotice, Yes(Has(3034)));
        page.Add(Loc.RinasProsperityGift, Yes(Has(3191)));
        page.Group();
        foreach (var building in m_gradeUpData.ToArray())
        {
            if (building == null || building.m_id == 0) continue;
            var param = ParameterTownGradeUpData.GetParam(building.m_id);
            if (param == null || param.maxGrade <= 0) continue;
            var name = param.GetName();
            if (!string.IsNullOrWhiteSpace(name) && name != Language.error_mes)
                page.Add(name, Loc.BuildingLevel(building.m_current_grade, param.maxGrade));
        }
        if (missing.Count == 0) return;
        page.Group();
        foreach (var name in missing)
        {
            if (page.Rows.Count % Page.Size == 0)
                page.Headings[page.Rows.Count / Page.Size] = Loc.JijimonReports;
            page.Add(name, Loc.Pending);
        }
    }

    sealed record Reward(bool Claimed, string Text, bool Ready);
    sealed record RewardGroup(string Name, (string Label, string Value)[] Stats, Reward[] Rewards,
        RewardGroup[] Details = null)
    {
        internal int Claimed
        {
            get
            {
                int count = 0;
                foreach (var reward in Rewards) if (reward.Claimed) count++;
                return count;
            }
        }
    }

    RewardGroup Tiers(string name, string stat, long current, (int Bit, int Goal, string Item)[] tiers) =>
        new(name, new[] { (stat, Loc.Number(current)) }, Array.ConvertAll(tiers,
            t => new Reward(Has(t.Bit), Loc.Reward(t.Goal, t.Item), current >= t.Goal)));

    static int Grade(Facility kind) => m_gradeUpData.GetTownGradeUpData(kind)?.m_current_grade ?? 0;

    static int MaxedFacilities()
    {
        // Gumdramon checks the 19 individual facilities, excluding the plaza and city upgrade.
        int count = 0;
        for (var kind = Facility.JijimonHome; kind < Facility.Max; kind++)
        {
            if (kind == Facility.OpenSpace) continue;
            var building = m_gradeUpData.GetTownGradeUpData(kind);
            if (building == null || building.m_id == 0) continue;
            int max = ParameterTownGradeUpData.GetParam(building.m_id)?.maxGrade ?? 0;
            if (max > 0 && building.m_current_grade == max) count++;
        }
        return count;
    }

    static int Carried(string key)
    {
        uint id = Language.makeHash(key);
        return m_ItemStorageData.GetItemData(ItemStorageData.StorageType.PLAYER, ref id)?.m_itemNum ?? 0;
    }

    static bool OwnsKeyItem(string key)
    {
        uint id = Language.makeHash(key);
        return (m_ItemStorageData.GetItemData(ItemStorageData.StorageType.KEY_ITEM, ref id)?.m_itemNum ?? 0) > 0;
    }

    RewardGroup FishingRewards()
    {
        var anglers = new[] { MegaSeadramonRewards(), SeadramonRewards(), GomamonRewards(), VikemonRewards() };
        var rewards = new List<Reward>();
        foreach (var angler in anglers) rewards.AddRange(angler.Rewards);
        return new(Loc.FishingRewards, Array.Empty<(string, string)>(), rewards.ToArray(), anglers);
    }

    RewardGroup SeadramonRewards()
    {
        bool ready = Carried(Loc.DigifryKey) > 0 && Carried(Loc.DigicrucianKey) > 0 && Carried(Loc.DigikoiKey) > 0;
        return new(Loc.Seadramon, new[]
        {
            (Loc.Digifry, Loc.ItemCountOne), (Loc.Digicrucian, Loc.ItemCountOne), (Loc.Digikoi, Loc.ItemCountOne)
        }, new[] { new Reward(OwnsKeyItem(Loc.FeatherLureKey), Loc.FeatherLure, ready) });
    }

    RewardGroup GomamonRewards()
    {
        Reward Exchange(string fishKey, string fish, string lureKey, string lure) =>
            new(OwnsKeyItem(lureKey), Loc.Exchange(fish, 10, lure), Has(1431) && Carried(fishKey) >= 10);
        return new(Loc.Gomamon, Array.Empty<(string, string)>(), new[]
        {
            Exchange(Loc.DigiloachKey, Loc.Digiloach, Loc.SnakeLureKey, Loc.SnakeLure),
            Exchange(Loc.DigitroutKey, Loc.Digitrout, Loc.FrogLureKey, Loc.FrogLure),
            Exchange(Loc.DigiarowanaKey, Loc.Digiarowana, Loc.CrayfishLureKey, Loc.CrayfishLure)
        });
    }

    RewardGroup VikemonRewards()
    {
        // Vikemon's challenge resets on leaving the area or loading a save.
        return new(Loc.Vikemon, new[]
        {
            (Loc.StayInArea, string.Empty), (Loc.NoReload, string.Empty)
        }, new[] { new Reward(OwnsKeyItem(Loc.GoodRodKey), Loc.Exchange(Loc.BlackDigitrout, 3, Loc.GoodRod),
            Has(1261) && Carried(Loc.BlackDigitroutKey) >= 3) });
    }

    RewardGroup TentRewards()
    {
        int shop = Grade(Facility.ItemShop);
        uint money = m_playerData.GetMoney();
        // Greymon takes back the previous tent on each upgrade.
        bool master = OwnsKeyItem(Loc.MasterTentKey);
        bool premium = master || OwnsKeyItem(Loc.PremiumTentKey);
        bool tent = premium || Has(3228) || OwnsKeyItem(Loc.TentKey);
        return new(Loc.Greymon, new[]
        {
            (Loc.ItemShop, Loc.BuildingLevel(shop, 5)), (Loc.CurrentBits, Loc.Number(money))
        }, new[]
        {
            new Reward(tent, Loc.Tent, Has(1043)),
            new Reward(premium, Loc.Upgrade(3, Loc.PremiumTent, 10000), tent && shop >= 3 && money >= 10000),
            new Reward(master, Loc.Upgrade(4, Loc.MasterTent, 50000), premium && shop >= 4 && money >= 50000)
        });
    }

    RewardGroup MegaSeadramonRewards()
    {
        int grade = Grade(Facility.FishingPond);
        int tuna = Carried(Loc.DigitunaKey), snakehead = Carried(Loc.DigisnakeheadKey);
        bool quest = Has(1509), met = Has(3328);
        return new(Loc.MegaSeadramon, new[]
        {
            (Loc.FishingHole, Loc.BuildingLevel(grade, 5)),
            (Loc.WaruSeadramon, Yes(quest)), (Loc.MetMegaSeadramon, Yes(met))
        }, new[]
        {
            new Reward(Has(3046), Loc.FishUnlock(4, Loc.Digituna), grade >= 4 && tuna >= 2),
            new Reward(Has(3047), Loc.FishUnlock(5, Loc.Digisnakehead), grade >= 5 && snakehead >= 2),
            new Reward(Has(3048), Loc.CoinReward, quest && met)
        });
    }

    RewardGroup RecordRewards()
    {
        var p = m_playerData;
        // HP and MP thresholds are ten times the other four stat thresholds.
        int[] best = { p.m_bestHp / 10, p.m_bestMp / 10, p.m_bestForcefulness,
            p.m_bestRobustness, p.m_bestCleverness, p.m_bestRapidity };
        Reward Record(int bit, int goal, bool all, int chips) =>
            new(Has(bit), Loc.StatReward(all, goal, chips),
                all ? Array.TrueForAll(best, n => n >= goal) : Array.Exists(best, n => n >= goal));
        return new(Loc.LucemonFM, new[]
        {
            (Loc.HpMp, Loc.Ratio(p.m_bestHp, p.m_bestMp)),
            (Loc.StrSta, Loc.Ratio(p.m_bestForcefulness, p.m_bestRobustness)),
            (Loc.WisSpd, Loc.Ratio(p.m_bestCleverness, p.m_bestRapidity)),
            (Loc.HpMpGoal, Loc.TimesTen)
        }, new[]
        {
            Record(3171, 1000, false, 2), Record(3172, 1000, true, 4),
            Record(3173, 5000, false, 6), Record(3174, 5000, true, 8)
        });
    }

    void TownRewards(Page page)
    {
        // The two Colosseum scripts award their flags in descending order.
        var groups = new[]
        {
            Tiers(Loc.MetalGarurumon, Loc.AttackSkills, m_playerData.CountingAttackFlagNum(true), new[]
            {
                (3126, 30, Loc.ItemCount(Loc.StaminaChip, 2)), (3127, 40, Loc.ItemCount(Loc.StaminaChip, 4)),
                (3128, 50, Loc.ItemCount(Loc.StaminaChip, 6)), (3129, 60, Loc.ItemCount(Loc.StaminaChip, 8))
            }),
            Tiers(Loc.WarGreymon, Loc.PartnerInteractions, m_playerData.GetEducationTotalCount(), new[]
            {
                (3131, 50, Loc.RottingMelon), (3132, 100, Loc.ItemCount(Loc.RottingMelon, 2)),
                (3133, 200, Loc.ItemCount(Loc.RottingMelon, 3)), (3134, 300, Loc.ItemCount(Loc.RottingMelon, 5))
            }),
            Tiers(Loc.MetalTyrannomon, Loc.OldestPartnerDays, m_playerData.m_bestAge, new[]
            {
                (3136, 15, Loc.Dirumpimpetice), (3137, 20, Loc.ItemPair(Loc.Parvularmice, Loc.Ferrumachinice)),
                (3138, 30, Loc.ItemPair(Loc.Tormentilupine, Loc.Machinimarine)), (3139, 40, Loc.ItemPair(Loc.Hebetimpetine, Loc.Infinitine))
            }),
            Tiers(Loc.MirageGaogamon, Loc.ColosseumClears, m_colosseumData.GetColosseumTotalClearCount(), new[]
            {
                (3144, 40, Loc.ItemCount(Loc.SpeedChip, 2)), (3143, 50, Loc.ItemCount(Loc.SpeedChip, 4)),
                (3142, 60, Loc.ItemCount(Loc.SpeedChip, 6)), (3141, 70, Loc.ItemCount(Loc.SpeedChip, 8))
            }),
            Tiers(Loc.Agunimon, Loc.ColosseumVictories, m_colosseumData.GetColosseumTotalWinCount(), new[]
            {
                (3149, 25, Loc.Fortidracine), (3148, 50, Loc.Lanceaesquetrine),
                (3147, 75, Loc.Solluxine), (3146, 100, Loc.Salicelerine)
            }),
            Tiers(Loc.MachGaogamon, Loc.DigimonRaised, m_playerData.GetNumReleaseEvoFlag(), new[]
            {
                (3037, 50, Loc.Bits(20000)), (3038, 100, Loc.Bits(50000)),
                (3039, 150, Loc.Bits(100000)), (3040, 200, Loc.Bits(300000))
            }),
            FishingRewards(),
            TentRewards(),
            Tiers(Loc.Veedramon, Loc.BattlesWon, m_BattleRecord.GetWinCount(), new[]
            {
                (3051, 100, Loc.ItemCount(Loc.StrengthChip, 2)), (3052, 300, Loc.ItemCount(Loc.StrengthChip, 4)),
                (3053, 500, Loc.ItemCount(Loc.StrengthChip, 6)), (3054, 1000, Loc.ItemCount(Loc.StrengthChip, 8))
            }),
            Tiers(Loc.PlatinumNumemon, Loc.CurrentBits, m_playerData.GetMoney(), new[]
            {
                (3061, 100000, Loc.ItemCount(Loc.Ossoculite, 2)), (3062, 1000000, Loc.ItemCount(Loc.Extracaptivite, 2)),
                (3063, 5000000, Loc.ItemCount(Loc.Vertecandescite, 2)), (3064, 9990000, Loc.ItemCount(Loc.Impudentine, 2))
            }),
            Tiers(Loc.Gumdramon, Loc.MaxedFacilities, MaxedFacilities(), new[]
            {
                (3077, 1, Loc.AllMiniChips), (3078, 5, Loc.ItemCount(Loc.AllMiniChips, 2)),
                (3079, 10, Loc.ItemCount(Loc.AllMiniChips, 3)), (3080, 15, Loc.ItemCount(Loc.AllChips, 2)),
                (3081, 19, Loc.ItemCount(Loc.AllChips, 6))
            }),
            Tiers(Loc.MegaGargomon, Loc.WarehouseSlots, m_ItemStorageData.GetActiveItemListNum(ItemStorageData.StorageType.SHOP), new[]
            {
                (3086, 100, Loc.ItemPair(Loc.Scitiferinice, Loc.Altisolumice)), (3087, 150, Loc.Auriferinice),
                (3088, 200, Loc.Sophicoeline), (3089, 250, Loc.Gravivestitine)
            }),
            Tiers(Loc.DemiDevimon, Loc.MarketSales, m_tradeData.m_totalTradeSale, new[]
            {
                (3106, 10000, Loc.Risicoelice), (3107, 50000, Loc.Noxipretiosice), (3108, 100000, Loc.Nymphalice),
                (3109, 500000, Loc.Tenebrivirine), (3110, 1000000, Loc.Iramagine)
            }),
            Tiers(Loc.Stingmon, Loc.TamerLevel, m_playerData.GetLevel(), new[]
            {
                (3121, 20, Loc.ItemCount(Loc.MpChip, 2)), (3122, 30, Loc.ItemCount(Loc.MpChip, 4)),
                (3123, 40, Loc.ItemCount(Loc.MpChip, 6)), (3124, 50, Loc.ItemCount(Loc.MpChip, 8))
            }),
            RecordRewards()
        };

        int claimed = 0, total = 0;
        foreach (var group in groups)
        {
            int count = group.Claimed;
            page.Add(group.Name, Loc.Ratio(count, group.Rewards.Length));
            claimed += count;
            total += group.Rewards.Length;
        }
        page.Add(Loc.RewardsClaimed, Loc.Ratio(claimed, total));

        foreach (var group in groups)
        {
            if (group.Details == null) ShowRewards(page, group);
            else foreach (var detail in group.Details) ShowRewards(page, detail, group.Name);
        }
    }

    static void ShowRewards(Page page, RewardGroup group, string category = null)
    {
        page.Group();
        page.Headings[page.Rows.Count / Page.Size] = group.Name;
        if (category != null) page.Add(category, Loc.Ratio(group.Claimed, group.Rewards.Length));
        foreach (var (label, value) in group.Stats) page.Add(label, value);
        foreach (var reward in group.Rewards)
        {
            string state = reward.Claimed ? Loc.Claimed : reward.Ready ? Loc.GoalMet : Loc.Pending;
            page.Add(reward.Text, state);
        }
    }

    void Collection(Page page, Page summary)
    {
        int raised = 0, known = 0, defeated = 0, opponents = 0, total = 0;
        var ids = AppMainScript.parameterManager.digimonIdList;
        var player = m_playerData;
        var battles = m_BattleRecord;
        for (int i = 0; i < ids.Count; ++i)
        {
            var id = ids[i];
            var mon = ParameterDigimonData.GetParam(id);
            if (mon == null || (mon.IsDlc() && !mon.IsFlagOn(ParameterDigimonData.Flags.isDisp))) continue;
            bool partner = player.IsEvolutionFlag_ID(id);
            bool enemy = battles.GetEnemyKillCount(id) > 0 ||
                (Milestones.BattleAliases.TryGetValue(id, out uint alternate) && battles.GetEnemyKillCount(alternate) > 0);
            if (partner) raised++;
            // Include extra encounters recorded in saves with modified battles.
            if (enemy || !Milestones.NonOpponents.Contains(id)) opponents++;
            if (enemy) defeated++;
            if (partner || enemy) known++;
            total++;
        }
        summary.Add(Loc.DigimonRaised, Loc.Ratio(raised, total));
        page.Add(Loc.DigimonRaised, Loc.Ratio(raised, total));
        page.Add(Loc.RaisedOrDefeated, Loc.Ratio(known, total));
        page.Add(Loc.DigimonDefeated, Loc.Ratio(defeated, opponents));
        var cards = m_digimonCardFlag;
        int obtained = 0;
        // Card zero is reserved and set by the constructor in every new game.
        for (uint i = 1; i < cards.recordMax; ++i)
            if (cards.IsGetFlag(i)) obtained++;
        var cardCount = Loc.Ratio(obtained, cards.recordMax - 1);
        summary.Add(Loc.DigimonCards, cardCount);
        page.Add(Loc.DigimonCards, cardCount);
        var attacks = player.m_AttacSkillkFlag;
        // GetNumFlags includes storage padding. Apply the game's skill index check.
        int techniques = 0, max = 0;
        uint capacity = attacks.GetNumFlags();
        for (uint i = 0; i < capacity; i++)
        {
            if (!PlayerData.IsEnableBit_AttackSkillFlag(i)) continue;
            max++;
            if (attacks[i]) techniques++;
        }
        page.Add(Loc.AttackSkills, Loc.Ratio(techniques, max));
        // The Tamer status screen uses 71, excluding the placeholder skill.
        page.Add(Loc.TamerSkills, Loc.Ratio(ParameterTamerSkill.GetLearningSkillNum(), 71));
    }

    static void Exploration(Page page, Page summary)
    {
        var regions = AppMainScript.parameterManager.areaNameDataArray;
        int visited = 0, total = 0;
        var details = new List<(string Region, List<(string, string)> Areas)>();
        // Digivice stores map discovery for maps 1..10 only. Exclude Floatia and the EX dungeons.
        for (int id = 2; id <= 10; id++)
        {
            var map = (Map)id;
            var data = regions[ParameterMapName.GetMapNameParamIdx(map)];
            if (data == null) continue;
            string region = ParameterMapName.GetMapName(map);
            var areas = new List<(string, string)>();
            int reached = 0;
            for (int i = 0; i < data.GetRecordMax(-1); ++i)
            {
                var area = data.GetParams(i);
                if (area == null || area.m_AreaNo <= 0) continue;
                uint number = (uint)area.m_AreaNo;
                bool here = m_AreaArrivalFlag.IsAreaArrivalFlag(map, number);
                int rate = m_digiviceMapData.GetArrivaleRateValue(map, number);
                if (here) reached++;
                areas.Add((ParameterAreaName.GetAreaName(map, number),
                    !here ? Loc.Unvisited : (uint)rate <= 100 ? Loc.Percent(rate) : Loc.Visited));
            }
            if (areas.Count == 0) continue;
            visited += reached;
            total += areas.Count;
            page.Add(region, Loc.Ratio(reached, areas.Count));
            details.Add((region, areas));
        }
        summary.Add(Loc.AreasVisited, Loc.Ratio(visited, total));
        foreach (var group in details)
        {
            for (int i = 0; i < group.Areas.Count; ++i)
            {
                if (i % (Page.Size - 1) == 0)
                {
                    page.Group();
                    page.Add(group.Region, Loc.Map);
                }
                var (area, status) = group.Areas[i];
                page.Add(area, status);
            }
        }
    }

    void Battles(Page page, Page summary)
    {
        var record = m_BattleRecord;
        var count = record.GetBattleCount();
        var wins = record.GetWinCount();
        summary.Add(Loc.BattlesWon, wins);
        page.Add(Loc.Battles, count);
        page.Add(Loc.Victories, wins);
        page.Add(Loc.WinRate, count == 0 ? Loc.Dash : Loc.Percent(100.0 * wins / count));
        page.Add(Loc.EnemiesDefeated, record.GetTotalEnemyKillCount());
        page.Add(Loc.ColosseumVictories, m_colosseumData.GetColosseumTotalWinCount());
        // Each tournament has one permanent clear flag, regardless of rematches.
        int tournaments = AppMainScript.parameterManager.colosseumData?.GetRecordMax(-1) ?? 0;
        if (tournaments <= 0) tournaments = 70; // Base game tournament table.
        page.Add(Loc.ColosseumClears, Loc.Ratio(m_colosseumData.GetColosseumTotalClearCount(), tournaments));
    }

    void Quests(Page page, Page summary)
    {
        var completed = new List<string>();
        var active = new List<string>();
        var unmarked = new List<string>();
        foreach (var q in Milestones.Quests)
        {
            if (Has(q.Complete)) completed.Add(q.Name());
            else if (Array.Exists(q.Stages, Has)) active.Add(q.Name());
            else unmarked.Add(q.Name());
        }
        var fraction = Loc.Ratio(completed.Count, Milestones.Quests.Length);
        summary.Add(Loc.QuestClears, fraction);
        page.Add(Loc.QuestClears, fraction);
        page.Add(Loc.InProgress, active.Count);
        page.Add(Loc.NoProgressRecorded, unmarked.Count);
        page.Group();
        foreach (var name in active) page.Add(name, Loc.Active);
        foreach (var name in unmarked) page.Add(name, Loc.Dash);
        foreach (var name in completed) page.Add(name, Loc.Cleared);
    }
}


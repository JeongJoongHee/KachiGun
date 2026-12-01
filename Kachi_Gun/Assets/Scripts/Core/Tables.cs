using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using UnityEngine;

namespace KachiGun
{
    // ---------- 표 한 줄씩 (칸 이름은 xlsx 그대로, 뒤의 "(초)" 같은 단위 표시만 떼고 읽음) ----------
    public class WeaponRow
    {
        public int code, grade; public string type, name;
        public double atk; public float interval, spread, splash, range; public int count, pierce;
        public double mergeWeight = 1;   // 뽑기·합성 때 그 등급 안에서 이 종류가 나올 비중 (Merge_Weight, 10-24: 일반탄 18 · 레이저/미사일 14)
    }
    public class GradeRow { public int idx; public string name; public Color color; public int maxEnchant; public double enchantMul = 1, salvage; }
    public class BulletRow { public string type, kind, sprite, icon; public float speed, maxSpeed, accel, turn, hitBonus, rangeBonus, jitter; }
    public class SkinRow { public int id, recChapter; public string name, sprite, acquire; public double price, atk, spd, gold; public bool IsEvent => acquire == "Event"; }   // 11-24 acquire = Acquire_Type (Event = 이벤트에서만 얻음)
    public class ZombieRow
    {
        public string id, name; public double hpMul, goldMul; public int minChapter;
        public float speed, speedMin, speedMax, scale, weight, stopMin, stopMax, height, radius, shadowW, shadowH;
        public string role;                     // 표 Role (보물 = 돈가방: 스테이지 종류 수에 안 셈)
        public string biome, move, effect;      // 11-11: 배경(그 배경에서 더 많이) · 움직임(Hop 깡총 · Slide 미끄럼) · 효과(Blast 죽으면 펑)
        public bool Hop => move == "Hop";
        public bool Slide => move == "Slide";
        public bool Blast => effect == "Blast";
    }
    public class MissionRow
    {
        public string id, name, statKey; public double baseReward, addPer10;   // 보상 = 다이아로 친 값 (다이아 Mission_Gem_Ratio + 나머지는 골드)
        public int maxTier;                     // 0 = 끝없이, N = N단계까지 (스테이지 미션은 750 에서 끝)
        public long[] targets;                  // 단계별 목표 (Mission_Tier 표에 칸이 있으면 그것, 없으면 Mission_Master 미리 정한 값)
        public double extraMul = 2; public long extraAdd;   // 표 끝 너머 단계
    }
    public class StageRow
    {
        public int idx, chapter, sub, quota, maxAlive; public bool boss; public string bossId;
        public float spawn, bossScale, bossTime;
        public double hp, gold, hpGrowth, goldGrowth, bossHp, bossGold;
    }
    public class ChapterRow { public int chapter; public string biome, zombieTint, mapSprite; public Color tint; }   // 11-11 좀비 색(green·red·blue·purple) · 배경 판
    public class UpgradeRow { public int lv; public double cost, costGrowth, atk, statGrowth, spd, spdAdd, spdGrowth, gold, goldGrowth; }   // atk·spd·gold = %, spdGrowth > 0 = 공속도 곱으로 오름
    public class ChallengeRow { public int chapter, count; public float time; public double hp, reward; }
    public class BossRaidRow { public int lv, recChapter; public string bossId; public double hp, reward, rewardAdd; public float time, scale; }
    public class OreRow { public string kind, name, sprite; public double hp, reward; public int count; public float scale, radius, near, far; }
    public class MineTierRow { public int tier, chapter; public double mul; }
    public class BuffRow { public string id, name; public double mul, duration, maxStack, cooldown; }
    public class ShopRow { public int index, tab; public string id, category, name, desc, priceType, priceValue, reward, tabName; public double bonusGems; }   // 11-17 tab · tabName = 상점 탭 (Tab · Tab_Name 칸)
    public class UnlockRow { public string id, name, type, lockMsg, bannerMsg, introText;   // introText = 11-20 열릴 때 카피바라 안내 (UnlockIntroPopup)
        public int stageIdx; public double value; }
    public class SupplyRow { public int id, unlockChapter; public string grade, name, icon, acquire; public double cost, atk, spd, gold, boss; public bool IsEvent => acquire == "Event"; }   // icon = Supply 표 Icon 칸 (Art/Supply/ 의 그림 이름, 10-24)
    public class EnchantRow { public int lv; public double gems, gold, atk, spd, boss, rate; }
    /// <summary>11-18 카피친구 (Friend.xlsx Friend_List): stat = Atk · Spd · Gold · Boss, 효과 = bonus x 레벨(%), unlockLv = 이 친구 던전 단계부터 나옴</summary>
    public class FriendRow { public int id, unlockLv; public string name, stat, icon; public double bonus, weight, cardMul = 1; }   // 11-18 2차 cardMul = 레벨마다 필요한 카드 배율 (하위 친구일수록 큼)

    // 11-20 2차 업데이트 (업데이트/2차 업데이트/2차_업데이트_기획서.md) — tools/update2_1120.py 가 만든 표
    /// <summary>분대 탄종 시너지 (Synergy.xlsx Bullet_Synergy): rule = Same · Has · Set · Distinct, types = 탄종들, key = 효과 종류</summary>
    public class SynergyRow { public string id, name, desc, rule, key; public string[] types; public int priority; public double v1, v2; }
    /// <summary>좀비 도감 단계 (Codex.xlsx Zombie_Codex)</summary>
    public class CodexTierRow { public bool boss; public int tier; public long target; public double gems; public int rp; }
    /// <summary>전술 연구소 (Codex.xlsx Research_Tree): 효과 = valBase + valPer x (Lv-1), 비용 = costBase → costMax 고르게</summary>
    public class ResearchRow { public string id, branch, name, desc, icon, shortDesc; public int maxLv; public double costBase, costMax, valBase, valPer, val2Base, val2Per; }
    /// <summary>일일 균열 변이 (Rift.xlsx Rift_Affix)</summary>
    public class AffixRow { public string id, name, desc, good; public double v1, v2; }
    /// <summary>유물 (Rift.xlsx Relic_Master): 효과 Lv1 → Lv10 고르게</summary>
    public class RelicRow { public int index; public string id, grade, name, desc, key, icon; public double weight, v1, v10, w1, w10, x1, x10; }   // x = Val3 (11-20 밸런스: 왕관 치명타 피해)
    /// <summary>11-20 본진 시스템.docx: 업데이트 내용 (Notes.xlsx Patch_Notes) — 같은 Version 줄을 Order 순으로 묶어 한 판</summary>
    public class PatchNoteRow { public string ver, date, text; public int order; }
    // 11-24 이벤트 1차 (Event.xlsx — tools/event_1st_tables.py)
    /// <summary>이벤트 규칙: 시작 ≤ 지금 &lt; 끝 (한국 시간 고정) · gemLimit 0 = 교환 제한 없음</summary>
    public class EventConfig { public string id, title; public bool on; public long startUnix, endUnix; public int missionDays, pity, adDaily, gemCost, gemLimit, expireGems; }
    public class EventMissionRow { public int order, target, coin; public string id, name, type; }
    public class EventPoolRow { public string id, tier, name, type; public int rewardId; public double amount, weight, dupGems; }
    public class EventMileRow { public int pulls, rewardId; public string name, type; public double amount, dupGems; }

    /// <summary>
    /// 기획 표 (원본 = Kachi_Gun/Table/*.xlsx → [카치건 → 표 변환] 또는 재생할 때 자동으로 Resources/Tables/*.csv).
    /// 시트 하나 = csv 하나. 표 끝(750 스테이지·강화 1500 레벨 등)을 넘으면 마지막 줄의 성장률로 이어서 계산.
    /// </summary>
    public static partial class Tables
    {
        static bool loaded;
        static readonly Dictionary<string, double> config = new();
        static readonly Dictionary<string, string> player = new();
        static readonly Dictionary<int, WeaponRow> weapons = new();
        public static readonly List<WeaponRow> Weapons = new();
        static readonly List<GradeRow> grades = new();
        static string[] gradeNames = { "D" };
        static readonly Dictionary<string, BulletRow> bullets = new();
        public static readonly List<SkinRow> Skins = new();
        public static readonly List<ZombieRow> Zombies = new();
        public static readonly List<MissionRow> Missions = new();
        static readonly List<StageRow> stages = new();
        static readonly List<ChapterRow> chapters = new();
        static readonly List<UpgradeRow> upgrades = new();
        static readonly List<ChallengeRow> challenges = new();
        static readonly List<BossRaidRow> bossRaids = new();
        public static readonly List<OreRow> Ores = new();
        static readonly List<MineTierRow> mineTiers = new();
        static readonly Dictionary<string, BuffRow> buffs = new();
        public static readonly List<ShopRow> Shop = new();
        public static readonly List<UnlockRow> Unlocks = new();
        public static readonly List<SupplyRow> Supplies = new();
        static readonly List<EnchantRow> enchants = new();
        public static readonly List<FriendRow> Friends = new();
        static readonly List<int> friendNeed = new();   // 11-18 Friend_Level: [lv-1] = 그 레벨이 되는 데 드는 카드
        // 11-20 2차 업데이트
        public static readonly List<SynergyRow> Synergies = new();
        public static readonly List<CodexTierRow> CodexTiers = new();
        public static readonly List<ResearchRow> Research = new();
        public static readonly List<AffixRow> Affixes = new();
        public static readonly List<RelicRow> Relics = new();
        public static readonly List<PatchNoteRow> PatchNotes = new();   // 11-20 업데이트 내용
        public static readonly List<(string id, string wave, double weight)> RiftZombies = new();
        // 11-24 이벤트 1차
        public static EventConfig Event;
        public static readonly List<EventMissionRow> EventMissions = new();
        public static readonly List<EventPoolRow> EventPool = new();
        public static readonly List<EventMileRow> EventMiles = new();
        static readonly List<int> relicNeed = new();    // [lv-1] = 그 레벨이 되는 데 드는 조각 (Lv1 = 0)

        public static void Load()
        {
            if (loaded) return;
            loaded = true;

            foreach (var r in Read("Global_Config")) config[r.S("Key")] = r.D("Value");
            foreach (var r in Read("Player_Base")) player[r.S("Param_Key")] = r.S("Value");

            // 총알 등급 · 종류
            foreach (var r in Read("Weapon_Grade_Growth"))
                grades.Add(new GradeRow { idx = r.I("Grade_Idx"), name = r.S("Grade_Name"), color = r.Hex("Grade_Color_Hex", Color.white) });
            grades.Sort((a, b) => a.idx.CompareTo(b.idx));
            foreach (var r in Read("Grade_Enchant_Multiplier"))
            {
                var g = grades.Find(x => x.idx == r.I("Grade_Idx"));
                if (g == null) continue;
                g.maxEnchant = r.I("Max_Enchant_Lv"); g.enchantMul = r.D("Enchant_Effect_Mul", 1); g.salvage = r.D("Salvage_Gems_Reward");
            }
            if (grades.Count > 0) gradeNames = grades.ConvertAll(g => g.name).ToArray();
            foreach (var r in Read("Weapon_Master"))
            {
                var w = new WeaponRow
                {
                    code = r.I("Code"), grade = r.I("Grade_Idx"), type = r.S("Type"), name = r.S("Name"), atk = r.D("Atk"), interval = r.F("Interval"),
                    count = Math.Max(1, r.I("Count")), spread = r.F("Spread"), pierce = Math.Max(1, r.I("Pierce")), splash = r.F("Splash"), range = r.F("Range"),
                    mergeWeight = Math.Max(0, r.D("Merge_Weight", 1))
                };
                Weapons.Add(w);
                weapons[Code(w.grade, w.type)] = w;
            }
            foreach (var r in Read("Bullet_Spec"))
                bullets[r.S("Type")] = new BulletRow
                {
                    type = r.S("Type"), kind = r.S("Bullet_Kind"), speed = r.F("Base_Speed"), maxSpeed = r.F("Max_Speed"), accel = r.F("Accel"),
                    turn = r.F("Homing_TurnRate"), hitBonus = r.F("Hit_Radius_Bonus"), rangeBonus = r.F("Range_Bonus"), jitter = r.F("Random_Angle_Jitter"),
                    sprite = r.S("Sprite_Path"), icon = r.S("Icon_Path")
                };

            foreach (var r in Read("Skin_Table"))
                Skins.Add(new SkinRow
                {
                    id = r.I("Id"), name = r.S("Name"), recChapter = r.I("Recommended_Chapter"), price = r.D("Price_Gems"),
                    atk = r.D("Atk_Bonus"), spd = r.D("Spd_Bonus"), gold = r.D("Gold_Bonus"), sprite = r.S("Char_Sprite"), acquire = r.S("Acquire_Type")
                });

            foreach (var r in Read("Zombie_Master"))
            {
                float sp = r.F("Speed");
                Zombies.Add(new ZombieRow
                {
                    id = r.S("Id"), name = r.S("Name"), minChapter = r.I("MinChapter"), weight = r.F("Base_Weight"),
                    hpMul = r.D("HpMul", 1), goldMul = r.D("GoldMul", 1), speed = sp,
                    speedMin = r.F("Actual_Speed_Min", sp * 0.935f), speedMax = r.F("Actual_Speed_Max", sp * 1.265f), scale = r.F("Scale", 1),
                    stopMin = r.F("StopDist_Min", 2f), stopMax = r.F("StopDist_Max", 4.6f), height = r.F("Height", 1.35f), radius = r.F("Radius", 0.5f),
                    shadowW = r.F("Shadow_W", 0.8f), shadowH = r.F("Shadow_H", 0.22f),
                    biome = r.S("Biome"), move = r.S("Move"), effect = r.S("Effect"), role = r.S("Role")
                });
            }

            // 스테이지 · 챕터 · 강화
            foreach (var r in Read("Stage_Table"))
                stages.Add(new StageRow
                {
                    idx = r.I("Stage_Idx"), chapter = r.I("Chapter"), sub = r.I("Sub_Stage"), boss = r.S("Is_Boss_Stage").ToUpper() == "Y",
                    quota = r.I("Kills_Quota", 20), maxAlive = r.I("Max_Alive", 8), spawn = r.F("Spawn_Interval", 0.7f),
                    hp = r.D("Base_Zombie_HP"), gold = r.D("Base_Zombie_Gold"), hpGrowth = r.D("Hp_Growth_Rate", 1), goldGrowth = r.D("Gold_Growth_Rate", 1),
                    bossId = r.S("Boss_Id"), bossHp = r.D("Boss_HP"), bossGold = r.D("Boss_Gold"), bossScale = r.F("Boss_Scale", 1.7f), bossTime = r.F("Boss_Time_Sec", 30)
                });
            stages.Sort((a, b) => a.idx.CompareTo(b.idx));
            foreach (var r in Read("Chapter_Summary"))
                chapters.Add(new ChapterRow { chapter = r.I("Chapter"), biome = r.S("Biome_Name"), tint = r.Hex("Map_Tint_Hex", Color.white), zombieTint = r.S("Zombie_Tint"), mapSprite = r.S("Map_Sprite") });
            chapters.Sort((a, b) => a.chapter.CompareTo(b.chapter));
            foreach (var r in Read("Gold_Upgrade"))
                upgrades.Add(new UpgradeRow
                {
                    lv = r.I("Lv"), cost = r.D("Upgrade_Cost"), costGrowth = r.D("Cost_Growth_Rate", 1),
                    atk = r.D("Atk_Power"), statGrowth = r.D("Stat_Growth_Rate", 1), spd = r.D("Atk_Speed"), spdAdd = r.D("Spd_Add_Per_Lv"), spdGrowth = r.D("Spd_Growth_Rate"),
                    gold = r.D("Money_Gain"), goldGrowth = r.D("Gold_Growth_Rate", 1)
                });
            upgrades.Sort((a, b) => a.lv.CompareTo(b.lv));

            // 던전
            foreach (var r in Read("Challenge"))
                challenges.Add(new ChallengeRow
                {
                    chapter = r.I("Challenge_Chapter"), time = r.F("Time_Limit", 60), count = r.I("Zombie_Count", 24),
                    hp = r.D("Base_Zombie_HP"), reward = r.D("Reward_Gems")
                });
            challenges.Sort((a, b) => a.chapter.CompareTo(b.chapter));
            foreach (var r in Read("Boss_Dungeon"))
                bossRaids.Add(new BossRaidRow
                {
                    lv = r.I("Save_bossLv"), recChapter = r.I("Recommended_Chapter"), bossId = r.S("Boss_Id"), hp = r.D("Boss_HP"),
                    time = r.F("Time_Limit", 60), scale = r.F("Boss_Scale", 2.3f), reward = r.D("Reward_Gems"), rewardAdd = r.D("Reward_Add_Gems")
                });
            bossRaids.Sort((a, b) => a.lv.CompareTo(b.lv));
            foreach (var r in Read("Mine_Ore_Spec"))
                Ores.Add(new OreRow
                {
                    kind = r.S("Ore_Kind"), name = r.S("Name_KR"), hp = r.D("Hit_HP"), reward = r.D("Base_Reward_Gems"), count = r.I("Spawn_Count"),
                    scale = r.F("Scale", 1), radius = r.F("Hitbox_Radius", 0.55f), near = r.F("Spawn_X_Near"), far = r.F("Spawn_X_Far", 1), sprite = r.S("Sprite_Path")
                });
            foreach (var r in Read("Mine_Scaling"))
                mineTiers.Add(new MineTierRow { tier = mineTiers.Count + 1, chapter = r.I("Unlock_Chapter"), mul = r.D("Reward_Multiplier", 1) });
            mineTiers.Sort((a, b) => a.chapter.CompareTo(b.chapter));

            // 미션
            var tierRows = Read("Mission_Tier");
            foreach (var r in Read("Mission_Master"))
            {
                var m = new MissionRow
                {
                    id = r.S("Mission_Id"), name = r.S("Mission_Name"), statKey = r.S("Save_Stat_Key"),
                    baseReward = r.Has("Base_Reward_Value") ? r.D("Base_Reward_Value") : r.D("Base_Reward_Gems"), addPer10 = r.D("Reward_Add_Per_10Tier"),
                    extraMul = r.D("Default_Growth_Rate", 2), maxTier = r.I("Max_Tier")
                };
                string col = Title(m.id) + "_Target";        // kill → Kill_Target
                if (tierRows.Count > 0 && tierRows[0].Has(col))
                {
                    m.targets = tierRows.ConvertAll(t => (long)Math.Round(t.D(col))).ToArray();
                    var last = tierRows[^1];
                    if (last.Has(Title(m.id) + "_Growth_Rate")) m.extraMul = last.D(Title(m.id) + "_Growth_Rate");
                    else if (last.Has(Title(m.id) + "_Add_Step")) m.extraAdd = Math.Max(1, (long)last.D(Title(m.id) + "_Add_Step"));
                }
                else m.targets = ParseLongs(r.S("Tier_1_7_Preset"));
                if (m.targets.Length == 0) m.targets = new long[] { 1 };
                Missions.Add(m);
            }

            foreach (var r in Read("Buff_Table"))
                buffs[r.S("Buff_Id")] = new BuffRow
                {
                    id = r.S("Buff_Id"), name = r.S("Name"), mul = r.D("Multiplier", 1), duration = r.D("Duration_Sec"),
                    maxStack = r.D("Max_Stack_Sec"), cooldown = r.D("Cooldown_Sec")
                };
            foreach (var r in Read("Shop_Products"))
                Shop.Add(new ShopRow
                {
                    index = r.I("Index"), id = r.S("Product_Id"), category = r.S("Category"), name = r.S("Name"), desc = r.S("Description"),
                    priceType = r.S("Price_Type"), priceValue = r.S("Price_Value"), bonusGems = r.D("Bonus_Gems"), reward = r.S("Reward_Multiplier_Or_Item"),
                    tab = r.I("Tab"), tabName = r.S("Tab_Name")
                });
            Shop.Sort((a, b) => a.index.CompareTo(b.index));
            foreach (var r in Read("Unlock_Roadmap"))
                Unlocks.Add(new UnlockRow
                {
                    id = r.S("Content_Id"), name = r.S("Content_Name"), type = r.S("Unlock_Condition_Type"), stageIdx = r.I("Unlock_Stage_Idx"),
                    value = r.D("Unlock_Value"), lockMsg = r.S("Lock_Toast_Message"), bannerMsg = r.S("Unlock_Banner_Message"), introText = r.S("Intro_Text")
                });
            foreach (var r in Read("Supply_Collection"))
                Supplies.Add(new SupplyRow
                {
                    id = r.I("Supply_Id"), grade = r.S("Grade"), name = r.S("Name"), unlockChapter = r.I("Unlock_Chapter"), cost = r.D("Cost_Gems"),
                    atk = r.D("Atk_Bonus"), spd = r.D("Spd_Bonus"), gold = r.D("Gold_Bonus"), boss = r.D("Boss_Dmg_Bonus"), icon = r.S("Icon"), acquire = r.S("Acquire_Type")
                });
            foreach (var r in Read("Weapon_Enchant"))
                enchants.Add(new EnchantRow
                {
                    lv = r.I("Enchant_Lv"), gems = r.D("Cost_Gems"), gold = r.D("Cost_Gold"), atk = r.D("Atk_Bonus_Pct"),
                    spd = r.D("Spd_Bonus_Pct"), boss = r.D("Boss_Dmg_Bonus_Pct"), rate = r.D("Success_Rate", 100)
                });
            enchants.Sort((a, b) => a.lv.CompareTo(b.lv));
            foreach (var r in Read("Friend_List"))
                Friends.Add(new FriendRow
                {
                    id = r.I("Friend_Id"), name = r.S("Name"), stat = r.S("Stat"), bonus = r.D("Bonus_Per_Lv"), unlockLv = Math.Max(1, r.I("Unlock_Dgn_Lv", 1)),
                    weight = Math.Max(0, r.D("Weight", 1)), icon = r.S("Icon"), cardMul = Math.Max(0.1, r.D("Card_Mul", 1))
                });
            Friends.Sort((a, b) => a.id.CompareTo(b.id));
            var fl = Read("Friend_Level");
            fl.Sort((a, b) => a.I("Lv").CompareTo(b.I("Lv")));
            foreach (var r in fl) friendNeed.Add(Math.Max(1, r.I("Cards_Need", 1)));

            // 11-20 2차 업데이트
            foreach (var r in Read("Bullet_Synergy"))
                Synergies.Add(new SynergyRow
                {
                    id = r.S("Id"), name = r.S("Name"), desc = r.S("Desc"), rule = r.S("Rule_Type"), key = r.S("Effect_Key"),
                    types = r.S("Types").Split(new[] { '|' }, StringSplitOptions.RemoveEmptyEntries), priority = r.I("Priority"), v1 = r.D("Value1"), v2 = r.D("Value2")
                });
            foreach (var r in Read("Zombie_Codex"))
                CodexTiers.Add(new CodexTierRow { boss = r.S("Role_Type") == "Boss", tier = r.I("Tier"), target = (long)r.D("Kill_Target"), gems = r.D("Reward_Gems"), rp = r.I("Reward_RP") });
            CodexTiers.Sort((a, b) => a.tier.CompareTo(b.tier));
            foreach (var r in Read("Research_Tree"))
                Research.Add(new ResearchRow
                {
                    id = r.S("Id"), branch = r.S("Branch"), name = r.S("Name"), desc = r.S("Desc"), icon = r.S("Icon"), maxLv = Math.Max(1, r.I("Max_Lv", 10)),
                    costBase = r.D("Cost_Base", 1), costMax = r.D("Cost_Max", 1), valBase = r.D("Val_Base"), valPer = r.D("Val_Per_Lv"), val2Base = r.D("Val2_Base"), val2Per = r.D("Val2_Per_Lv"), shortDesc = r.S("Short")
                });
            foreach (var r in Read("Rift_Affix"))
                Affixes.Add(new AffixRow { id = r.S("Id"), name = r.S("Name"), desc = r.S("Desc"), good = r.S("Good_For"), v1 = r.D("Val1"), v2 = r.D("Val2") });
            foreach (var r in Read("Rift_Zombies")) RiftZombies.Add((r.S("Id"), r.S("Wave"), Math.Max(0, r.D("Weight", 1))));
            foreach (var r in Read("Relic_Master"))
                Relics.Add(new RelicRow
                {
                    index = Relics.Count, id = r.S("Id"), grade = r.S("Grade"), name = r.S("Name"), desc = r.S("Desc"), key = r.S("Effect_Key"), icon = r.S("Icon"),
                    weight = Math.Max(0, r.D("Weight", 1)), v1 = r.D("Val_Lv1"), v10 = r.D("Val_Lv10"), w1 = r.D("Val2_Lv1"), w10 = r.D("Val2_Lv10"), x1 = r.D("Val3_Lv1"), x10 = r.D("Val3_Lv10")
                });
            var rl = Read("Relic_Level");
            rl.Sort((a, b) => a.I("Lv").CompareTo(b.I("Lv")));
            foreach (var r in rl) relicNeed.Add(Math.Max(0, r.I("Need_Pieces")));
            foreach (var r in Read("Patch_Notes"))
                if (r.S("Text").Length > 0) PatchNotes.Add(new PatchNoteRow { ver = r.S("Version"), date = r.S("Date"), text = r.S("Text"), order = r.I("Order") });
            LoadEvent();
            LoadSurvival();   // 12-01 4차 업데이트 생존의 던전
        }

        /// <summary>11-24 이벤트 1차 표 (시작·끝을 못 읽으면 이벤트를 끔)</summary>
        static void LoadEvent()
        {
            var cf = Read("Event_Config");
            if (cf.Count > 0 && KstUnix(cf[0].S("Start_KST"), out long st) && KstUnix(cf[0].S("End_KST"), out long en))
                Event = new EventConfig
                {
                    id = cf[0].S("Event_Id"), title = cf[0].S("Title"), on = cf[0].I("Enabled") == 1, startUnix = st, endUnix = en,
                    missionDays = Math.Max(1, cf[0].I("Total_Mission_Days", 14)), pity = Math.Max(1, cf[0].I("Pity_Target", 300)),
                    adDaily = Math.Max(0, cf[0].I("Ad_Coin_Daily")), gemCost = Math.Max(1, cf[0].I("Diamond_Coin_Cost", 100)),
                    gemLimit = Math.Max(0, cf[0].I("Diamond_Coin_Limit")), expireGems = Math.Max(0, cf[0].I("Expire_Gem_Per_Coin"))
                };
            foreach (var r in Read("Event_Mission"))
                EventMissions.Add(new EventMissionRow { order = r.I("Order"), id = r.S("Mission_Id"), name = r.S("Name"), type = r.S("Type"), target = Math.Max(1, r.I("Target", 1)), coin = Math.Max(0, r.I("Coin_Reward", 1)) });
            EventMissions.Sort((a, b) => a.order.CompareTo(b.order));
            foreach (var r in Read("Event_Gacha_Pool"))
                EventPool.Add(new EventPoolRow { id = r.S("Id"), tier = r.S("Tier"), name = r.S("Name"), type = r.S("Reward_Type"), rewardId = r.I("Reward_Id"), amount = r.D("Amount"), weight = Math.Max(0, r.D("Weight")), dupGems = r.D("Dup_Gems") });
            foreach (var r in Read("Event_Milestone"))
                EventMiles.Add(new EventMileRow { pulls = r.I("Pulls"), name = r.S("Name"), type = r.S("Reward_Type"), rewardId = r.I("Reward_Id"), amount = r.D("Amount"), dupGems = r.D("Dup_Gems") });
            EventMiles.Sort((a, b) => a.pulls.CompareTo(b.pulls));
        }

        /// <summary>"2026-11-27 00:00" (한국 시간) → 유닉스 초 — 폰의 시간대 설정과 상관없이 같은 순간</summary>
        public static bool KstUnix(string s, out long unix)
        {
            unix = 0;
            if (!DateTime.TryParseExact(s, "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d)) return false;
            unix = new DateTimeOffset(d, TimeSpan.FromHours(9)).ToUnixTimeSeconds();
            return true;
        }

        // =====================================================================
        // 11-20 2차 업데이트: 도감 · 연구소 · 균열 · 유물
        // =====================================================================
        /// <summary>도감 단계 (tier 1~5) 줄</summary>
        public static CodexTierRow CodexTier(bool boss, int tier) { Load(); return CodexTiers.Find(c => c.boss == boss && c.tier == tier); }
        public static int CodexMaxTier(bool boss) { Load(); int m = 0; foreach (var c in CodexTiers) if (c.boss == boss) m = Math.Max(m, c.tier); return m; }
        public static ResearchRow ResearchOf(string id) { Load(); return Research.Find(r => r.id == id); }
        /// <summary>그 연구를 lv 레벨로 올리는 비용 (RP)</summary>
        public static int ResearchCost(ResearchRow r, int lv) => (int)Math.Round(r.costBase + (r.costMax - r.costBase) * (Math.Max(1, lv) - 1) / Math.Max(1, r.maxLv - 1));
        public static double ResearchVal(ResearchRow r, int lv) => lv <= 0 ? 0 : r.valBase + r.valPer * (lv - 1);
        public static double ResearchVal2(ResearchRow r, int lv) => lv <= 0 ? 0 : r.val2Base + r.val2Per * (lv - 1);
        /// <summary>유물 최대 레벨 (Relic_Level 줄 수)</summary>
        public static int RelicMaxLv { get { Load(); return relicNeed.Count > 0 ? relicNeed.Count : 10; } }
        /// <summary>lv 레벨이 되는 데 드는 조각 (Lv1 = 0)</summary>
        public static int RelicNeed(int lv) { Load(); return relicNeed.Count == 0 ? lv : relicNeed[Mathf.Clamp(lv - 1, 0, relicNeed.Count - 1)]; }
        public static double RelicVal(RelicRow r, int lv) => lv <= 0 ? 0 : r.v1 + (r.v10 - r.v1) * (lv - 1) / Math.Max(1, RelicMaxLv - 1);
        public static double RelicVal2(RelicRow r, int lv) => lv <= 0 ? 0 : r.w1 + (r.w10 - r.w1) * (lv - 1) / Math.Max(1, RelicMaxLv - 1);
        public static double RelicVal3(RelicRow r, int lv) => lv <= 0 ? 0 : r.x1 + (r.x10 - r.x1) * (lv - 1) / Math.Max(1, RelicMaxLv - 1);
        /// <summary>업데이트 내용의 가장 새 판 번호 (표 맨 위 판 · 없으면 "")</summary>
        public static string LatestNotes { get { Load(); return PatchNotes.Count > 0 ? PatchNotes[0].ver : ""; } }
        /// <summary>균열 단계(1부터) → 맞먹는 스테이지 번호 (Lv.1 = 30-1)</summary>
        public static int RiftStage(int lv) => Math.Max(0, (Ci("Rift_Ch_Base") + Ci("Rift_Ch_Step") * Math.Max(1, lv) - 1) * 5);
        /// <summary>균열 보스 체력 = 그 스테이지 좀비 체력 x 그 챕터 보스 배율 x Rift_Boss_Hp_Mul (친구 던전과 같은 식)</summary>
        public static double RiftBossHp(int lv)
        {
            int idx = RiftStage(lv);
            var b = Stage(idx / 5 * 5 + 4);
            double mul = b.bossHp > 0 && b.hp > 0 ? b.bossHp / b.hp : C("BossHpMul", 15);
            return Stage(idx).hp * mul * C("Rift_Boss_Hp_Mul", 1);
        }
        public static int RiftShards(int lv) => Ci("Rift_Shards") + Ci("Rift_Shards_Add") * (Math.Max(1, lv) - 1);
        /// <summary>오늘의 변이 (기기 날짜 yyyyMMdd 를 씨앗으로 — 서버 없이 그날은 늘 같은 변이)</summary>
        public static AffixRow AffixOf(string day)
        {
            Load();
            if (Affixes.Count == 0) return null;
            int seed = int.TryParse(day, out var d) ? d : 0;
            return Affixes[new System.Random(seed).Next(Affixes.Count)];
        }
        /// <summary>균열 보스 (단계마다 Boss 줄을 차례로 · k = 거신 균열 두 번째 보스)</summary>
        public static string RiftBoss(int lv, int k = 0)
        {
            Load();
            var l = RiftZombies.FindAll(z => z.wave == "Boss");
            if (l.Count == 0) return "minotaur";
            return l[((Math.Max(1, lv) - 1 + k) % l.Count + l.Count) % l.Count].id;
        }

        // =====================================================================
        // 11-18 카피친구 · 친구 던전
        // =====================================================================
        /// <summary>최대 레벨 (Friend_Level 줄 수, 표가 없으면 10)</summary>
        public static int FriendMaxLv { get { Load(); return friendNeed.Count > 0 ? friendNeed.Count : 10; } }
        /// <summary>lv 레벨이 되는 데 드는 기본 카드 (lv 1 = 처음 얻을 때)</summary>
        public static int FriendNeed(int lv) { Load(); return friendNeed.Count == 0 ? lv : friendNeed[Mathf.Clamp(lv - 1, 0, friendNeed.Count - 1)]; }
        /// <summary>11-18 2차 "하위 카피친구일수록 필요 개수 상승": 그 친구가 lv 레벨이 되는 데 드는 카드 = 기본 x Card_Mul (Lv.1 은 늘 1장)</summary>
        public static int FriendNeed(FriendRow r, int lv) => lv <= 1 || r == null ? FriendNeed(lv) : Math.Max(1, (int)Math.Round(FriendNeed(lv) * r.cardMul));
        /// <summary>친구 던전 단계(1부터) → 맞먹는 스테이지 번호(0부터). 11-18 2차 사용자 "스테이지 = 앞자리(챕터)": 던전 N = 챕터 2N 의 첫 스테이지 (던전 1 = 2-1 · 13 = 26-1)</summary>
        public static int FriendDgnStage(int lv) => Math.Max(0, (Math.Max(1, lv) * Math.Max(1, (int)Math.Round(C("FriendDgn_Stage_Mul", 2))) - 1) * 5);
        /// <summary>친구 던전 보스 한 마리 체력 = 그 스테이지 좀비 체력 x 그 챕터 보스 배율(보스 HP ÷ 같은 줄 좀비 HP) x FriendDgn_Hp_Mul</summary>
        public static double FriendDgnHp(int lv)
        {
            int idx = FriendDgnStage(lv);
            var b = Stage(idx / 5 * 5 + 4);
            double mul = b.bossHp > 0 && b.hp > 0 ? b.bossHp / b.hp : C("BossHpMul", 15);
            return Stage(idx).hp * mul * C("FriendDgn_Hp_Mul", 1);
        }
        /// <summary>이기면 받는 카드 수</summary>
        public static int FriendDgnCards(int lv)
        {
            // 11-18 2차 "던전 레벨이 오를수록 + n장씩": FriendDgn_Cards_Step 단계마다 + FriendDgn_Cards_Add 장
            int step = (int)Math.Round(C("FriendDgn_Cards_Step", 5)), add = (int)Math.Round(C("FriendDgn_Cards_Add", 1));
            return Math.Max(1, (int)Math.Round(C("FriendDgn_Cards", 3)) + (step > 0 ? (Math.Max(1, lv) - 1) / step * add : 0));
        }
        /// <summary>그 단계에서 나올 수 있는 친구 (Unlock_Dgn_Lv 이하)</summary>
        public static List<FriendRow> FriendsAt(int lv) { Load(); return Friends.FindAll(f => f.unlockLv <= Math.Max(1, lv)); }
        /// <summary>친구 던전 보스 순서 = 스테이지 보스 순환(9마리) — 단계마다 한 칸씩 밀림</summary>
        public static string FriendDgnBoss(int lv, int k)
        {
            int c = ((Math.Max(1, lv) - 1 + k) % BossCycle + BossCycle) % BossCycle;
            string id = Stage(c * 5 + 4).bossId;
            return string.IsNullOrEmpty(id) || id == "-" ? "ogre" : id;
        }

        // =====================================================================
        // 설정값 (Global_Config · Player_Base)
        // =====================================================================
        public static double C(string key)
        {
            Load();
            if (config.TryGetValue(key, out var v)) return v;
            Debug.LogError("Global_Config 에 없는 키: " + key);
            return 0;
        }
        /// <summary>없으면 def (새로 더한 키)</summary>
        public static double C(string key, double def) { Load(); return config.TryGetValue(key, out var v) ? v : def; }
        public static float Cf(string key) => (float)C(key);
        public static int Ci(string key) => (int)Math.Round(C(key));

        /// <summary>Player_Base 숫자 (없으면 def)</summary>
        public static float P(string key, float def)
        {
            Load();
            return player.TryGetValue(key, out var s) && float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var v) ? v : def;
        }

        /// <summary>Player_Base "0.13, 0.512" 같은 두 수</summary>
        public static Vector2 PV(string key, Vector2 def)
        {
            Load();
            if (!player.TryGetValue(key, out var s)) return def;
            var p = s.Split(',');
            if (p.Length < 2) return def;
            bool ok = float.TryParse(p[0].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var x)
                    & float.TryParse(p[1].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var y);
            return ok ? new Vector2(x, y) : def;
        }

        // =====================================================================
        // 스테이지 · 챕터
        // =====================================================================
        /// <summary>보스가 돌아가는 수 (11-11 6종 → 11-15 9종: + 미노타우르스 · 와이번 · 용). 표 끝 너머 보스도 이 주기로 — tools/zombie_add_1115.py BOSS_CYCLE 과 같게</summary>
        public const int BossCycle = 9;

        public static StageRow Stage(int idx)
        {
            Load();
            if (idx < 0) idx = 0;
            if (stages.Count == 0) return new StageRow { idx = idx, quota = 20, maxAlive = 8, spawn = 0.7f, hp = 150, gold = 30, bossTime = 30, bossScale = 1.7f, bossId = "ogre" };
            if (idx < stages.Count && stages[idx].idx == idx) return stages[idx];
            var found = stages.Find(s => s.idx == idx);
            if (found != null) return found;
            // 표 끝 너머: 마지막 챕터의 같은 서브 스테이지에서 마지막 성장률로 늘림
            var last = stages[^1];
            int sub = idx % 5 + 1;
            var b = stages.FindLast(s => s.sub == sub) ?? last;
            int n = idx - b.idx;
            double hg = Math.Pow(last.hpGrowth, n), gg = Math.Pow(last.goldGrowth, n);
            return new StageRow
            {
                // 11-11 보스는 BossCycle 챕터마다 돌아감 → 표 끝 너머도 BossCycle x 5 스테이지씩 앞으로 당겨 같은 자리의 보스
                idx = idx, chapter = idx / 5 + 1, sub = sub, boss = b.boss, bossId = b.boss ? Stage(idx - BossCycle * 5 * ((idx - last.idx + BossCycle * 5 - 1) / (BossCycle * 5))).bossId : b.bossId,
                quota = b.quota, maxAlive = b.maxAlive, spawn = b.spawn,
                hp = b.hp * hg, gold = b.gold * gg, hpGrowth = last.hpGrowth, goldGrowth = last.goldGrowth,
                bossHp = b.bossHp * hg, bossGold = b.bossGold * gg, bossScale = b.bossScale, bossTime = b.bossTime
            };
        }

        public static ChapterRow Chapter(int ch)
        {
            Load();
            if (chapters.Count == 0) return new ChapterRow { chapter = ch, biome = "", tint = Color.white, zombieTint = "", mapSprite = "side_map" };
            var r = chapters.Find(c => c.chapter == ch);
            return r ?? chapters[(Math.Max(1, ch) - 1) % chapters.Count];
        }

        /// <summary>하단 골드 강화 Lv 줄 (atk·spd·gold = %, 공격력·공격속도·돈 획득량 셋이 같은 줄을 씀)</summary>
        public static UpgradeRow Upgrade(int lv)
        {
            Load();
            if (lv < 0) lv = 0;
            if (upgrades.Count == 0) return new UpgradeRow { lv = lv, cost = 50 * Math.Pow(1.38, lv), atk = 100, spd = 100, gold = 100 };
            if (lv < upgrades.Count && upgrades[lv].lv == lv) return upgrades[lv];
            var last = upgrades[^1];
            if (lv < last.lv) return upgrades.Find(u => u.lv == lv) ?? last;
            int n = lv - last.lv;
            return new UpgradeRow
            {
                lv = lv, costGrowth = last.costGrowth, statGrowth = last.statGrowth, spdAdd = last.spdAdd, spdGrowth = last.spdGrowth, goldGrowth = last.goldGrowth,
                cost = last.cost * Math.Pow(last.costGrowth, n), atk = last.atk * Math.Pow(last.statGrowth, n),
                spd = last.spdGrowth > 0 ? last.spd * Math.Pow(last.spdGrowth, n) : last.spd + last.spdAdd * n, gold = last.gold * Math.Pow(last.goldGrowth, n)
            };
        }

        // =====================================================================
        // 던전
        // =====================================================================
        public static ChallengeRow Challenge(int ch)
        {
            Load();
            var r = challenges.Find(c => c.chapter == ch);
            if (r != null) return r;
            if (challenges.Count == 0) return new ChallengeRow { chapter = ch, time = 60, count = 24, hp = Stage((ch - 1) * 5).hp * 1.2, reward = 30 };
            var last = challenges[^1];
            double k = Stage((ch - 1) * 5).hp / Math.Max(1e-9, Stage((last.chapter - 1) * 5).hp);
            return new ChallengeRow { chapter = ch, time = last.time, count = last.count, hp = last.hp * k, reward = last.reward };
        }

        /// <summary>보스 던전 (lv = 세이브의 bossLv, 0 = Lv.1)</summary>
        public static BossRaidRow BossRaid(int lv)
        {
            Load();
            var r = bossRaids.Find(b => b.lv == lv);
            if (r != null) return r;
            if (bossRaids.Count == 0) return new BossRaidRow { lv = lv, bossId = "ogre", hp = Stage(45 + lv * 2).hp * 25, time = 60, scale = 2.3f, reward = 50 + lv * 10 };
            var last = bossRaids[^1];
            var prev = bossRaids.Count > 1 ? bossRaids[^2] : last;
            int n = lv - last.lv;
            double g = prev.hp > 0 ? last.hp / prev.hp : 1.1;
            var cyc = bossRaids.Find(b => b.lv == lv - BossCycle * ((n + BossCycle - 1) / BossCycle));     // 11-11 보스가 레벨마다 돌아감 (11-15 9마리)
            return new BossRaidRow { lv = lv, bossId = cyc != null ? cyc.bossId : last.bossId, hp = last.hp * Math.Pow(g, n), time = last.time, scale = last.scale, reward = last.reward + last.rewardAdd * n, rewardAdd = last.rewardAdd };
        }

        /// <summary>광산 보상 배율 (지금 챕터에 맞는 단계)</summary>
        public static double MineMul(int chapter)
        {
            Load();
            double m = 1;
            foreach (var t in mineTiers) if (t.chapter <= chapter) m = t.mul;
            return m;
        }

        public static int MineTier(int chapter)
        {
            Load();
            int k = 1;
            for (int i = 0; i < mineTiers.Count; i++) if (mineTiers[i].chapter <= chapter) k = i + 1;
            return k;
        }

        public static BuffRow Buff(string id)
        {
            Load();
            return buffs.TryGetValue(id, out var b) ? b : new BuffRow { id = id, mul = 3, duration = 300, maxStack = 3600, cooldown = 12 };
        }

        public static UnlockRow Unlock(string id)
        {
            Load();
            return Unlocks.Find(u => u.id == id);
        }

        // =====================================================================
        // 미션
        // =====================================================================
        public static long MissionTarget(int i, int tier)
        {
            var m = Missions[i];
            if (tier < m.targets.Length) return m.targets[tier];
            int n = tier - (m.targets.Length - 1);
            long last = m.targets[^1];
            if (m.extraAdd > 0) return last + m.extraAdd * n;
            double v = last * Math.Pow(Math.Max(1.01, m.extraMul), n);
            return v > 4e18 ? (long)4e18 : (long)Math.Round(v);
        }

        /// <summary>보상 = 기본 + 10단계마다 더하기 (1~10단계 = 기본)</summary>
        public static double MissionReward(int i, int tier) => Missions[i].baseReward + Missions[i].addPer10 * (tier / 10);

        /// <summary>모든 단계를 끝낸 미션 (Max_Tier 가 있는 것만)</summary>
        public static bool MissionDone(int i, int tier) => Missions[i].maxTier > 0 && tier >= Missions[i].maxTier;

        // =====================================================================
        // 총알 (코드 = 등급 x 10 + 종류 번호)
        // =====================================================================
        public static readonly string[] Types = { "single", "shotgun", "fast", "pierce", "laser", "missile" };
        public static int Code(int grade, string type) => grade * 10 + Array.IndexOf(Types, type);
        public static int GradeOf(int code) => code / 10;
        public static string TypeOf(int code) => Types[code % 10];

        /// <summary>등급 이름 D · C · B · A · S · SS · SSS · R · SR · SSR · U · SU · SSU (Weapon_Grade_Growth)</summary>
        public static string[] Grades { get { Load(); return gradeNames; } }
        public static int MaxGrade { get { Load(); return gradeNames.Length - 1; } }
        public static string GradeName(int g) { var n = Grades; return n[Mathf.Clamp(g, 0, n.Length - 1)]; }
        public static GradeRow Grade(int g)
        {
            Load();
            if (grades.Count == 0) return new GradeRow { idx = g, name = "D", color = Color.white, maxEnchant = 150 };
            return grades[Mathf.Clamp(g, 0, grades.Count - 1)];
        }
        public static Color GradeColor(int g) => Grade(g).color;

        public static WeaponRow Weapon(int code)
        {
            Load();
            if (code < 0) return null;
            if (weapons.TryGetValue(code, out var w)) return w;
            // 표에 없는 등급(최고 등급 위): 그 종류의 가장 높은 줄을 2배씩
            int g = GradeOf(code); string t = TypeOf(code);
            WeaponRow top = null;
            foreach (var x in Weapons) if (x.type == t && x.grade < g && (top == null || x.grade > top.grade)) top = x;
            if (top == null) return null;
            double mul = Math.Pow(2, g - top.grade);
            return new WeaponRow { code = code, grade = g, type = t, name = top.name, atk = top.atk * mul, interval = top.interval, count = top.count, spread = top.spread, pierce = top.pierce, splash = top.splash, range = top.range };
        }

        public static List<string> TypesOfGrade(int grade)
        {
            Load();
            int g = Math.Min(grade, MaxGrade);
            var l = new List<string>();
            foreach (var w in Weapons) if (w.grade == g && !l.Contains(w.type)) l.Add(w.type);
            if (l.Count == 0) l.Add("single");
            return l;
        }

        /// <summary>그 등급에서 나올 종류 하나 (Weapon_Master 의 Merge_Weight 비중대로, 뽑기·합성)</summary>
        public static string RandomType(int grade)
        {
            var types = TypesOfGrade(grade);
            int g = Math.Min(grade, MaxGrade);
            double sum = 0;
            foreach (var t in types) sum += weapons.TryGetValue(Code(g, t), out var w) ? w.mergeWeight : 1;
            if (sum <= 0) return types[UnityEngine.Random.Range(0, types.Count)];
            double x = UnityEngine.Random.value * sum;
            foreach (var t in types)
            {
                x -= weapons.TryGetValue(Code(g, t), out var w) ? w.mergeWeight : 1;
                if (x < 0) return t;
            }
            return types[types.Count - 1];
        }

        /// <summary>11-24 확률 표시 (결함 검증 의견 "추천대로"): 그 등급 랜덤 총알의 종류별 확률 % — RandomType 과 같은 비중 (총알 코드, %)</summary>
        public static List<KeyValuePair<int, double>> TypeRates(int grade)
        {
            var types = TypesOfGrade(grade);
            int g = Math.Min(grade, MaxGrade);
            var ws = new List<double>(); double sum = 0;
            foreach (var t in types) { double w = weapons.TryGetValue(Code(g, t), out var r) ? r.mergeWeight : 1; ws.Add(w); sum += w; }
            var l = new List<KeyValuePair<int, double>>();
            for (int i = 0; i < types.Count; i++) l.Add(new KeyValuePair<int, double>(Code(grade, types[i]), sum > 0 ? ws[i] / sum * 100 : 100.0 / types.Count));
            return l;
        }

        public static string WeaponName(int code)
        {
            var w = Weapon(code);
            if (w == null) return "?";
            string g = GradeName(GradeOf(code));
            // 10-24: 표 이름에 등급이 이미 붙어 있으면(기본탄_D) 표 이름 그대로, 아니면 "등급 이름"
            return NameHasGrade(w.name, g) ? L.T(w.name) : $"{g} {L.T(w.name)}";
        }

        /// <summary>총알 이름이 "…_등급" 으로 끝나는지 (Weapon_Master 의 Name 칸, 10-24 사용자 이름 규칙)</summary>
        public static bool NameHasGrade(string name, string grade) => !string.IsNullOrEmpty(name) && name.EndsWith("_" + grade);

        public static string TypeLabel(string t) => L.T(t switch
        {
            "single" => "단발", "shotgun" => "산탄", "fast" => "속사", "pierce" => "관통", "laser" => "레이저", "missile" => "미사일", _ => t
        });

        public static BulletRow Bullet(string type)
        {
            Load();
            return bullets.TryGetValue(type, out var b) ? b : new BulletRow { type = type, kind = "Normal", speed = 19, maxSpeed = 19, hitBonus = 0.05f, rangeBonus = 2, sprite = "Bullet/bullet_basic", icon = "UI/icon_pistol" };
        }

        public static ZombieRow Zombie(string id)
        {
            Load();
            foreach (var z in Zombies) if (z.id == id) return z;
            return Zombies[0];
        }

        // =====================================================================
        // 총알 슬롯 강화 (Weapon_Enchant: 1~150 레벨, 장착한 총알 등급이 최대 레벨·효과 배율을 정함)
        // =====================================================================
        public static int EnchantTop { get { Load(); return enchants.Count > 0 ? enchants[^1].lv : 0; } }
        /// <summary>lv 레벨의 효과·비용 (lv 0 = 효과 없음)</summary>
        public static EnchantRow Enchant(int lv)
        {
            Load();
            if (lv <= 0 || enchants.Count == 0) return new EnchantRow { lv = 0, rate = 100 };
            return enchants.Find(e => e.lv == lv) ?? enchants[^1];
        }

        // =====================================================================
        // CSV 읽기
        // =====================================================================
        public class Row
        {
            readonly Dictionary<string, string> d;
            public Row(Dictionary<string, string> d) { this.d = d; }
            public bool Has(string k) => d.ContainsKey(k);
            public string S(string k) => d.TryGetValue(k, out var s) ? s : "";
            public double D(string k, double def = 0) =>
                d.TryGetValue(k, out var s) && double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var v) ? v : def;
            public float F(string k, float def = 0) => (float)D(k, def);
            public int I(string k, int def = 0) => (int)Math.Round(D(k, def));
            public Color Hex(string k, Color def) => ColorUtility.TryParseHtmlString(S(k), out var c) ? c : def;
        }

        /// <summary>칸 이름 정리: "Time_Limit (초)" → "Time_Limit"</summary>
        static readonly Regex unitSuffix = new(@"\s*\(.*\)\s*$");
        static string Head(string h) => unitSuffix.Replace(h.Trim(), "").Trim();

        /// <summary>다른 곳(다국어 L)에서 표 읽기</summary>
        public static List<Row> ReadTable(string name) => Read(name);

        static List<Row> Read(string name)
        {
            var list = new List<Row>();
            var ta = Resources.Load<TextAsset>("Tables/" + name);
            if (ta == null) { Debug.LogError("표 없음: Tables/" + name + " (Table 폴더의 xlsx 를 [카치건 → 표 변환])"); return list; }
            var lines = SplitLines(ta.text.TrimStart('﻿'));
            string[] head = null;
            foreach (var raw in lines)
            {
                if (string.IsNullOrWhiteSpace(raw)) continue;
                var cells = SplitCsv(raw);
                if (head == null) { head = Array.ConvertAll(cells, Head); continue; }
                var d = new Dictionary<string, string>();
                for (int i = 0; i < head.Length; i++)
                    if (head[i].Length > 0 && !d.ContainsKey(head[i])) d[head[i]] = i < cells.Length ? cells[i].Trim() : "";
                list.Add(new Row(d));
            }
            return list;
        }

        /// <summary>줄 나누기 (따옴표 안의 줄바꿈은 칸 안의 글자)</summary>
        static List<string> SplitLines(string text)
        {
            var l = new List<string>();
            var sb = new System.Text.StringBuilder();
            bool q = false;
            foreach (char ch in text)
            {
                if (ch == '"') q = !q;
                if (!q && (ch == '\n' || ch == '\r')) { if (sb.Length > 0) l.Add(sb.ToString()); sb.Clear(); continue; }
                sb.Append(ch);
            }
            if (sb.Length > 0) l.Add(sb.ToString());
            return l;
        }

        static string[] SplitCsv(string line)
        {
            var res = new List<string>();
            var sb = new System.Text.StringBuilder();
            bool q = false;
            for (int i = 0; i < line.Length; i++)
            {
                char ch = line[i];
                if (q)
                {
                    if (ch == '"' && i + 1 < line.Length && line[i + 1] == '"') { sb.Append('"'); i++; }
                    else if (ch == '"') q = false;
                    else sb.Append(ch);
                }
                else if (ch == '"') q = true;
                else if (ch == ',') { res.Add(sb.ToString()); sb.Clear(); }
                else sb.Append(ch);
            }
            res.Add(sb.ToString());
            return res.ToArray();
        }

        static string Title(string id) => string.IsNullOrEmpty(id) ? id : char.ToUpperInvariant(id[0]) + id.Substring(1);

        static long[] ParseLongs(string s)
        {
            var l = new List<long>();
            foreach (var p in s.Split('|'))
                if (double.TryParse(p.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var v)) l.Add((long)Math.Round(v));
            return l.ToArray();
        }
    }
}

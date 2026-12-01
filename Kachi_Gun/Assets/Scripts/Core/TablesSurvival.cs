using System;
using System.Collections.Generic;
using UnityEngine;

namespace KachiGun
{
    // 12-01 4차 업데이트 생존의 던전 (Survival.xlsx — tools/survival_1201.py)
    public class SurvConceptRow { public int id, clearGems; public string name, element, gimmick, map; public Color tint; public string[] normals, heavies, elites, bosses; public double clearAtk; }
    public class SurvStageRow
    {
        public int id, concept, sub, chapter, waves, perWave, firstGems;
        public string subType, name, subGimmick, stat;      // stat = Atk · Gold · Spd · Crit · Base · Boss
        public float heavyPct, elitePct; public double hpMul, siege, statVal;
        /// <summary>"1-3"</summary>
        public string Label => $"{concept}-{sub}";
    }
    public class SurvBuffRow
    {
        public string id, cat, type, branch, req, icon, name, desc, gimmick;   // cat = Bullet · Uni · Base · Counter
        public int tier, reqLv, minLv, maxLv; public float weight; public double v1, v1m, v2, v2m;
        public bool T3 => tier == 3;
        double At(double a, double b, int lv) => lv <= 0 ? 0 : maxLv <= 1 || id == "base_repair" ? a : a + (b - a) * (Math.Min(lv, maxLv) - 1) / (maxLv - 1);
        public double V1(int lv) => At(v1, v1m, lv);
        public double V2(int lv) => At(v2, v2m, lv);
        /// <summary>그 레벨의 설명 (값 넣음)</summary>
        public string Text(int lv) => L.F(desc, Show(V1(lv), v1), Show(V2(lv), v2));
        /// <summary>1 · 2 처럼 개수인 값은 버림 (쌍열 1 → 2 사이의 1.5 = 1)</summary>
        static string Show(double v, double basis) => basis >= 1 && basis <= 2 && Math.Abs(basis - Math.Round(basis)) < 1e-9 ? Math.Floor(v + 1e-6).ToString("0") : v.ToString(v < 10 ? "0.##" : "0.#", System.Globalization.CultureInfo.InvariantCulture);
    }
    public class SurvGimmickRow { public string id, element, name, desc, c1, c2, hint; public double p1, p2, p3; }

    public static partial class Tables
    {
        public static readonly List<SurvConceptRow> SurvConcepts = new();
        public static readonly List<SurvStageRow> SurvStages = new();
        public static readonly List<SurvBuffRow> SurvBuffs = new();
        public static readonly List<SurvGimmickRow> SurvGimmicks = new();
        static readonly List<int> survExp = new();   // [lv-1] = lv → lv+1 에 드는 경험치

        static void LoadSurvival()
        {
            string[] Ids(string s) => s.Split(new[] { '|' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (var r in Read("Survival_Concept"))
                SurvConcepts.Add(new SurvConceptRow
                {
                    id = r.I("Concept_Id"), name = r.S("Name"), element = r.S("Element"), gimmick = r.S("Gimmick_Id"), map = r.S("Map_Sprite"), tint = r.Hex("Tint_Hex", Color.white),
                    normals = Ids(r.S("Normals")), heavies = Ids(r.S("Heavies")), elites = Ids(r.S("Elites")), bosses = Ids(r.S("Boss_Id")), clearAtk = r.D("Clear_Atk_Pct"), clearGems = r.I("Clear_Gems")
                });
            SurvConcepts.Sort((a, b) => a.id.CompareTo(b.id));
            foreach (var r in Read("Survival_Stage"))
                SurvStages.Add(new SurvStageRow
                {
                    id = r.I("Stage_Id"), concept = r.I("Concept_Id"), sub = r.I("Sub_Idx"), subType = r.S("Sub_Type"), name = r.S("Sub_Name"), chapter = Math.Max(1, r.I("Base_Chapter", 30)),
                    waves = Math.Max(1, r.I("Waves", 4)), perWave = Math.Max(1, r.I("Per_Wave", 60)), heavyPct = r.F("Heavy_Pct"), elitePct = r.F("Elite_Pct"), hpMul = r.D("Hp_Mul", 1), siege = r.D("Siege_Mul", 1),
                    subGimmick = r.S("Sub_Gimmick"), stat = r.S("Stat_Type"), statVal = r.D("Stat_Val"), firstGems = r.I("First_Gems")
                });
            SurvStages.Sort((a, b) => a.id.CompareTo(b.id));
            foreach (var r in Read("Survival_Buff"))
                SurvBuffs.Add(new SurvBuffRow
                {
                    id = r.S("Id"), cat = r.S("Category"), type = r.S("Bullet_Type"), tier = r.I("Tier"), branch = r.S("Branch"), req = r.S("Req_Id"), reqLv = r.I("Req_Lv"), minLv = Math.Max(1, r.I("Min_Char_Lv", 1)),
                    maxLv = Math.Max(1, r.I("Max_Lv", 1)), weight = Math.Max(0, r.F("Weight", 1)), icon = r.S("Icon"), name = r.S("Name"), desc = r.S("Desc"), v1 = r.D("V1"), v1m = r.D("V1_Max"), v2 = r.D("V2"), v2m = r.D("V2_Max"), gimmick = r.S("Gimmick")
                });
            foreach (var r in Read("Survival_Gimmick"))
                SurvGimmicks.Add(new SurvGimmickRow { id = r.S("Gimmick_Id"), element = r.S("Element"), name = r.S("Name"), desc = r.S("Desc"), c1 = r.S("Counter_Id1"), c2 = r.S("Counter_Id2"), hint = r.S("Hint"), p1 = r.D("Param1"), p2 = r.D("Param2"), p3 = r.D("Param3") });
            var ex = Read("Survival_Exp");
            ex.Sort((a, b) => a.I("Lv").CompareTo(b.I("Lv")));
            foreach (var r in ex) survExp.Add(Math.Max(0, r.I("Req_Exp")));
        }

        public static SurvConceptRow SurvConcept(int id) { Load(); return SurvConcepts.Find(c => c.id == id); }
        public static SurvStageRow SurvStage(int id) { Load(); return id >= 0 && id < SurvStages.Count ? SurvStages[id] : null; }
        public static SurvBuffRow SurvBuff(string id) { Load(); return SurvBuffs.Find(b => b.id == id); }
        public static SurvGimmickRow SurvGimmick(string id) { Load(); return SurvGimmicks.Find(g => g.id == id); }
        /// <summary>lv → lv+1 에 드는 경험치</summary>
        public static int SurvExp(int lv) { Load(); return lv >= 1 && lv <= survExp.Count ? survExp[lv - 1] : 0; }
        /// <summary>그 스테이지 좀비 기본 체력 (기준 챕터 첫 스테이지 x 배율)</summary>
        public static double SurvHp(SurvStageRow s) => Stage((s.chapter - 1) * 5).hp * C("Surv_Hp_Mul", 0.5) * s.hpMul;
        /// <summary>권장 전투력 = 기준 챕터 보스를 시간 안에 잡는 초당 피해 (전투력 = 초당 피해 바탕이라 그대로 비교)</summary>
        public static double SurvRecPower(SurvStageRow s)
        {
            var b = Stage((s.chapter - 1) * 5 + 4);
            double hp = b.bossHp > 0 ? b.bossHp : b.hp * C("BossHpMul", 15);
            return hp / Math.Max(1, b.bossTime) * C("Surv_Rec_Mul", 1) * C("Power_Mul", 1);
        }
    }
}

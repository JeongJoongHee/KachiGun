using System;
using System.Collections.Generic;

namespace KachiGun
{
    /// <summary>
    /// 11-20 2차 업데이트 (업데이트/2차 업데이트/2차_업데이트_기획서.md): 분대 탄종 시너지 · 전술 연구소 · 유물 효과를 합친 전투 값.
    ///   시너지 = 장착 3칸 탄종 조합 (Bullet_Synergy, Priority 가장 큰 하나 · 8-1 부터) — 카피바라 왕관(Crown)이 수치를 키움
    ///   연구 = 도감에서 모은 연구 포인트로 올린 레벨 (Research_Tree)
    ///   유물 = 장착 칸(2~4)에 낀 유물의 고유 효과 (Relic_Master) + 가진 유물 레벨 합 x Relic_Own_Atk (보유 효과, 장착 안 해도)
    /// 값은 모두 % 또는 배율. 쓰는 곳: Stats(공격력·공속·골드·보스) · GameManager.Damage(치명타·처형·번개·빙결) · Capy.Fire(산탄·관통·미사일·탄창)
    /// </summary>
    public static class Tactics
    {
        static SaveData S => SaveData.Cur;

        /// <summary>그 기능이 열렸는지 (Unlock_Roadmap · GameManager 없이도 — 방치 보상·시험)</summary>
        public static bool Open(string id) { var u = Tables.Unlock(id); return u == null || S.bestEver >= u.stageIdx; }
        public static bool SynergyOpen => Open("synergy");
        public static bool CodexOpen => Open("codex");
        public static bool RiftOpen => Open("rift");

        // =====================================================================
        // 시너지
        // =====================================================================
        /// <summary>장착 칸 3개의 탄종으로 맞는 시너지 (3칸이 다 차야 · Priority 가장 큰 것). 없으면 null</summary>
        public static SynergyRow Match(IList<int> slots, bool ignoreGrade = false)
        {
            if (slots == null || slots.Count < 3) return null;
            var t = new string[3];
            for (int i = 0; i < 3; i++) { if (slots[i] < 0) return null; t[i] = Tables.TypeOf(slots[i]); }
            // 11-20 2차 수정 "SSS등급 이상의 장비에서만": 세 칸 모두 Synergy_Min_Grade 이상
            if (!ignoreGrade) for (int i = 0; i < 3; i++) if (Tables.GradeOf(slots[i]) < MinGrade) return null;
            SynergyRow best = null;
            foreach (var r in Tables.Synergies)
            {
                if (!Fits(r, t)) continue;
                if (best == null || r.priority > best.priority) best = r;
            }
            return best;
        }

        static bool Fits(SynergyRow r, string[] t)
        {
            switch (r.rule)
            {
                case "Same": return r.types.Length > 0 && t[0] == r.types[0] && t[1] == r.types[0] && t[2] == r.types[0];
                case "Has": foreach (var x in r.types) if (Array.IndexOf(t, x) < 0) return false; return r.types.Length > 0;
                case "Set":
                    if (r.types.Length != 3 || t[0] == t[1] || t[1] == t[2] || t[0] == t[2]) return false;
                    foreach (var x in r.types) if (Array.IndexOf(t, x) < 0) return false;
                    return true;
                case "Distinct": return t[0] != t[1] && t[1] != t[2] && t[0] != t[2];
            }
            return false;
        }

        /// <summary>시너지가 켜지는 최소 등급 (6 = SSS)</summary>
        public static int MinGrade => Math.Max(0, Tables.Ci("Synergy_Min_Grade"));

        static SaveData synOf; static long synKey = long.MinValue; static SynergyRow syn;
        /// <summary>지금 켜진 시너지 (8-1 전 = 없음). 장착이 바뀔 때만 다시 셈</summary>
        public static SynergyRow Active
        {
            get
            {
                var s = S;
                long k = (SynergyOpen ? 1 : 2) + 7L * (s.slots.Count > 0 ? s.slots[0] + 2 : 0) + 1009L * (s.slots.Count > 1 ? s.slots[1] + 2 : 0) + 1000003L * (s.slots.Count > 2 ? s.slots[2] + 2 : 0);
                if (ReferenceEquals(s, synOf) && k == synKey) return syn;
                synOf = s; synKey = k;
                syn = SynergyOpen ? Match(s.slots) : null;
                return syn;
            }
        }

        /// <summary>시너지 증폭 (카피바라 왕관 · 없으면 1)</summary>
        public static double Crown { get { double v = Relic("Crown"); return v > 0 ? v : 1; } }

        /// <summary>켜진 시너지 효과 값 (key 가 다르면 0). 왕관 배율을 곱함 — 횟수(Wave 의 몇 번 · Missile 의 몇 발마다)와 레이저 굵기는 그대로</summary>
        public static double Syn(string key, int which)
        {
            var r = Active;
            if (r == null || r.key != key) return 0;
            double v = which == 1 ? r.v1 : r.v2;
            bool fixedVal = (key == "Wave" && which == 1) || ((key == "Missile" || key == "LaserBoss") && which == 2);
            if (key == "Pellet" && which == 2) return 1 + (v - 1) * Crown;   // 넉백 배율은 늘어난 몫만
            return fixedVal ? v : v * Crown;
        }

        /// <summary>시너지 설명 글 (왕관 배율 반영 · 지금 언어)</summary>
        public static string SynText(SynergyRow r, bool withCrown = true)
        {
            if (r == null) return "";
            double c = withCrown ? Crown : 1;
            bool f1 = r.key == "Wave", f2 = r.key == "Missile" || r.key == "LaserBoss";
            double v1 = f1 ? r.v1 : r.v1 * c, v2 = r.key == "Pellet" ? 1 + (r.v2 - 1) * c : f2 ? r.v2 : r.v2 * c;
            if (r.key == "Pellet" || r.key == "Pierce") v1 = Math.Round(v1);
            return L.F(r.desc, v1.ToString("0.#"), v2.ToString("0.##"));
        }

        // =====================================================================
        // 연구소
        // =====================================================================
        public static int ResLv(string id) { int i = S.researchIds.IndexOf(id); return i >= 0 && i < S.researchLv.Count ? S.researchLv[i] : 0; }
        /// <summary>11-20 2차 수정: 연구는 장착 칸(처음 1 · 상점 연구 슬롯으로 5까지)에 낀 것만 효과</summary>
        public static bool ResOn(string id) { int i = S.researchEq.IndexOf(id); return i >= 0 && i < ResearchSlotsOpen; }
        public static int ResearchSlotsOpen
        {
            get
            {
                int n = Math.Max(1, Tables.Ci("Research_Slots_Free"));
                for (int k = n + 1; k <= SaveData.ResearchSlotCount; k++) { if (S.iapOnce.Contains("research_slot_" + k)) n = k; else break; }
                return Math.Min(n, SaveData.ResearchSlotCount);
            }
        }
        public static double Res(string id) { var r = Tables.ResearchOf(id); return r == null || !ResOn(id) ? 0 : Tables.ResearchVal(r, ResLv(id)); }
        public static double Res2(string id) { var r = Tables.ResearchOf(id); return r == null || !ResOn(id) ? 0 : Tables.ResearchVal2(r, ResLv(id)); }

        // =====================================================================
        // 유물
        // =====================================================================
        public static int RelicLv(int k) => k >= 0 && k < S.relicLv.Count ? S.relicLv[k] : 0;
        /// <summary>열린 장착 칸 수: 처음 2 · 균열 Relic_Slot3_Lv 깸 3 · Relic_Slot4_Lv 깸 4</summary>
        public static int RelicSlotsOpen => Math.Min(SaveData.RelicSlotCount, 2 + (S.riftBest >= Tables.Ci("Relic_Slot3_Lv") ? 1 : 0) + (S.riftBest >= Tables.Ci("Relic_Slot4_Lv") ? 1 : 0));
        /// <summary>장착(열린 칸)한 유물 중 그 효과(Effect_Key)의 값 (없으면 0)</summary>
        public static double Relic(string key) { var r = Equipped(key, out int lv); return r == null ? 0 : Tables.RelicVal(r, lv); }
        public static double Relic2(string key) { var r = Equipped(key, out int lv); return r == null ? 0 : Tables.RelicVal2(r, lv); }
        static RelicRow Equipped(string key, out int lv)
        {
            lv = 0;
            var s = S;
            if (s.relicSlots == null) return null;
            int open = RelicSlotsOpen;
            for (int i = 0; i < open && i < s.relicSlots.Count; i++)
            {
                int k = s.relicSlots[i];
                if (k < 0 || k >= Tables.Relics.Count) continue;
                var r = Tables.Relics[k];
                if (r.key != key) continue;
                lv = RelicLv(k);
                return lv > 0 ? r : null;
            }
            return null;
        }
        /// <summary>보유 효과: 모든 유물 레벨 합 x Relic_Own_Atk (%)</summary>
        public static double RelicOwnAtk { get { int n = 0; foreach (var l in S.relicLv) n += Math.Max(0, l); return n * Tables.C("Relic_Own_Atk", 2); } }

        // =====================================================================
        // 합친 값
        // =====================================================================
        /// <summary>치명타 확률 (%)</summary>
        public static double CritChance => Math.Min(100, Res("res_crit_rate") + Relic("Crit") + Syn("Crit", 1) + Syn("Hunter", 1));
        /// <summary>치명타 피해 배율 (1.5 = 150%)</summary>
        public static double CritMul => (Tables.C("Crit_Base_Mul", 150) + Res("res_crit_dmg") + Syn("Crit", 2)) / 100.0;
        /// <summary>치명타를 평균 낸 피해 배율 (방치 보상 · 분대 초당 피해)</summary>
        public static double ExpectedCritMul => 1 + CritChance / 100.0 * Math.Max(0, CritMul - 1);
        /// <summary>번개 · 빙결 · 연쇄 폭발 확률 배율 (차원 시계)</summary>
        public static double ProcMul { get { double v = Relic("Clock"); return v > 0 ? v : 1; } }
        public static double ChainChance => Res("res_chain") * ProcMul;
        public static double FrostChance => Res("res_frost") * ProcMul;
        public static double CorpseChance => Res("res_corpse") * ProcMul;
        public static double ExecPct => Res("res_exec");
        /// <summary>빙결 탄두로 빙결된 적이 받는 피해 + (%, 연구를 장착했을 때만)</summary>
        public static double FrostDmgPct => ResOn("res_frost") && ResLv("res_frost") > 0 ? Tables.C("Frost_Dmg_Bonus", 10) : 0;
        public static double HornPct => Relic("Horn");
        public static double AtkPct => RelicOwnAtk + Syn("Tactical", 1);
        public static double GoldPct => Syn("Tactical", 2);
        public static double SpdPct => Syn("Speed", 1);
        public static double BossPct => Syn("LaserBoss", 1) + Syn("Heavy", 1);
        /// <summary>보스전 · 던전 제한 시간 더하기 (초)</summary>
        public static float TimeBonus => (float)(Relic("Time") + Syn("Hunter", 2));
        public static int ExtraPellets => (int)Math.Round(Syn("Pellet", 1));
        public static float KnockMul { get { double v = Syn("Pellet", 2); return v > 0 ? (float)v : 1f; } }
        public static int ExtraPierce => (int)Math.Round(Syn("Pierce", 1));
        public static double PierceStep => Syn("Pierce", 2) / 100.0;
        public static float BeamThick { get { double v = Syn("LaserBoss", 2); return v > 0 ? (float)v : 1f; } }
        public static float ExplodeRadiusMul => (float)(1 + (Syn("Missile", 1) + Relic("Keg")) / 100.0);
        public static double ExplodeDmgMul => 1 + (Syn("Heavy", 2) + Relic2("Keg")) / 100.0;
        public static int BigMissileEvery => (int)Math.Round(Syn("Missile", 2));
        public static int WaveEvery => (int)Math.Round(Syn("Wave", 1));
        public static double WavePct => Syn("Wave", 2);
        public static int MagEvery { get { double v = Relic("Mag"); return v > 0 ? Math.Max(1, (int)Math.Round(v)) : 0; } }
        public static double TreasureWeightMul => 1 + (Res("res_treasure") + Relic2("Pouch")) / 100.0;
        public static double TreasureGoldMul => 1 + Res2("res_treasure") / 100.0;
        public static double PouchGoldMul => 1 + Relic("Pouch") / 100.0;
        public static float AdvanceMul => (float)(1 + Relic("Advance") / 100.0);
        public static double CrystalSlow => Relic("Crystal");
        public static double CloverSalvage => 1 + Relic("Clover") / 100.0;
        public static double CloverMerge => Relic2("Clover");
        public static double DragonPct => Relic("Dragon");
        public static double OfflineHours => Res("res_offline");
        public static double OfflineRatePct => Res2("res_offline");
    }
}

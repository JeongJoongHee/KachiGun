using System;
using System.Collections.Generic;

namespace KachiGun
{
    /// <summary>
    /// 11-20 2차 업데이트 (업데이트/2차 업데이트/2차_업데이트_기획서.md): 분대 탄종 시너지 · 전술 연구소 · 유물 효과를 합친 전투 값.
    ///   시너지 = 장착 3칸 탄종 조합 (Bullet_Synergy, Priority 가장 큰 하나 · 15-1 부터)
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

        /// <summary>켜진 시너지 효과 값 (key 가 다르면 0) — 11-20 밸런스: 왕관이 시너지를 키우던 것은 없앰 (왕관 = 공격력·공속·치명타)</summary>
        public static double Syn(string key, int which)
        {
            var r = Active;
            if (r == null || r.key != key) return 0;
            return which == 1 ? r.v1 : r.v2;
        }

        /// <summary>시너지 설명 글 (지금 언어)</summary>
        public static string SynText(SynergyRow r, bool withCrown = true)
        {
            if (r == null) return "";
            double v1 = r.v1, v2 = r.v2;
            if (r.key == "Pierce") v1 = Math.Round(v1);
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
        public static double Relic3(string key) { var r = Equipped(key, out int lv); return r == null ? 0 : Tables.RelicVal3(r, lv); }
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
        // 합친 값 — 11-20 밸런스(밸런스_검증.html 의견): 시너지 10종 = 각자 DPS +20% 쯤 · 연구 = 보스전 DPS +10% 쯤 · 유물 12종 새 효과
        //   공격력·보스·일반 몬스터 피해는 서로 독립 곱 (다른 % 와 더해서 묽어지지 않게 — 검증 C-4)
        // =====================================================================
        /// <summary>치명타 확률 (%): 연구 치명타 훈련 · 치명타 증폭(덤) · 정밀 사격(덤) · 약점 포착 · 송곳니(덤) · 왕관</summary>
        public static double CritChance => Math.Min(100, Res("res_crit_rate") + Res2("res_crit_dmg") + Syn("CritDmg", 2) + Syn("Crit", 1) + Relic2("Fang") + Relic2("Crown"));
        /// <summary>치명타 피해 배율 (1.5 = 150%)</summary>
        public static double CritMul => (Tables.C("Crit_Base_Mul", 150) + Res("res_crit_dmg") + Syn("CritDmg", 1) + Relic("Fang") + Relic3("Crown") + Stats.SurvCrit) / 100.0;   // 12-01 생존의 던전 치명타 피해
        /// <summary>치명타를 평균 낸 피해 배율 (방치 보상 · 분대 초당 피해)</summary>
        public static double ExpectedCritMul => 1 + CritChance / 100.0 * Math.Max(0, CritMul - 1);
        public static double ChainChance => Res("res_chain");
        public static double FrostChance => Res("res_frost");
        public static double CorpseChance => Res("res_corpse");
        public static double ExecPct => Res("res_exec");
        /// <summary>빙결 탄두로 빙결된 적이 받는 피해 + (%, 연구를 장착했을 때만)</summary>
        public static double FrostDmgPct => ResOn("res_frost") && ResLv("res_frost") > 0 ? Tables.C("Frost_Dmg_Bonus", 10) : 0;
        /// <summary>공격력 배율 (유물 보유 · 화력 지원 · 왕관 — 서로 곱)</summary>
        public static double AtkMul => (1 + RelicOwnAtk / 100) * (1 + Syn("Atk", 1) / 100) * (1 + Relic("Crown") / 100);
        public static double SpdMul => (1 + Syn("Speed", 1) / 100) * (1 + Relic("Crown") / 100);
        /// <summary>골드 배율 (전술 분대 · 도적의 주머니 — 스테이지 · 방치 · 미션 모두. 검증 C-3)</summary>
        public static double GoldMul => (1 + Syn("Gold", 1) / 100) * (1 + Relic("Pouch") / 100);
        /// <summary>보스에게 주는 피해 배율 (프리즘 과부하 · 광전사의 뿔)</summary>
        public static double BossDmgMul => (1 + Syn("LaserBoss", 1) / 100) * (1 + Relic("Horn") / 100) * (1 + Stats.SurvBoss / 100);   // 12-01 생존의 던전 보스 피해 (따로 곱)
        /// <summary>일반 몬스터(보스 아님)에게 주는 피해 배율 (융단 폭격 · 화약통 인형)</summary>
        public static double NormalDmgMul => (1 + Syn("NormalDmg", 1) / 100) * (1 + Relic("Keg") / 100);
        /// <summary>탄종 피해 배율 (근접 제압 = 산탄 · 관통 일섬 = 관통)</summary>
        public static double TypeDmgMul(string type) => type == "shotgun" ? 1 + Syn("Knock", 2) / 100 : type == "pierce" ? 1 + Syn("Pierce", 2) / 100 : 1;
        /// <summary>보스전 · 던전 제한 시간 더하기 (초)</summary>
        public static float TimeBonus => (float)Relic("Time");
        public static float KnockMul { get { double v = Syn("Knock", 1); return v > 0 ? (float)v : 1f; } }
        public static int ExtraPierce => (int)Math.Round(Syn("Pierce", 1));
        public static float BeamThick { get { double v = Syn("LaserBoss", 2); return v > 0 ? (float)v : 1f; } }
        /// <summary>제압 사격: 명중할 때 감속 확률 (%) · 감속된 적이 받는 피해 + (%)</summary>
        public static double SlowChance => Syn("Slow", 1);
        public static double SlowDmgPct => Syn("Slow", 2);
        public static double TreasureWeightMul => 1 + Res("res_treasure") / 100.0;
        public static double TreasureGoldMul => 1 + Res2("res_treasure") / 100.0;
        /// <summary>단단한 방패: 본진 체력 + (%)</summary>
        public static double ShieldPct => Relic("Shield");
        /// <summary>얼음 수정: 본진을 때린 좀비가 확률(%)로 Crystal_Time 초 동안 공격 속도 - Val2 %</summary>
        public static double CrystalChance => Relic("Crystal");
        public static double CrystalSlow => Relic2("Crystal");
        public static double CloverMerge => Relic("Clover");
        public static double DragonPct => Relic("Dragon");
        /// <summary>차원 시계: 용의 심장을 한 번 더 쓸 확률 (%)</summary>
        public static double ClockPct => Relic("Clock");
        /// <summary>무한의 카피바라: 환영 카피 피해 (리더 총 피해의 %)</summary>
        public static double PhantomPct => Relic("Phantom");
        public static double OfflineHours => Res("res_offline");
        public static double OfflineRatePct => Res2("res_offline");
    }
}

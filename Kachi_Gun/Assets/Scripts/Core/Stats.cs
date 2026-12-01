using System;

namespace KachiGun
{
    /// <summary>
    /// 강화·스킨·보급품·슬롯 강화·버프를 합친 최종 수치.
    /// 공격력 = 총알 공격력 x 골드 강화(Gold_Upgrade) x (1+스킨 합) x (1+보급품 합) x (1+카피친구 합) x (1+유물 보유·전술 분대 시너지, 11-20) x 슬롯 강화 x 버프
    /// 보스 피해 = 위 x (1 + 보급품 보스 피해 + 카피친구 보스 피해 + 슬롯 강화 보스 피해)
    /// </summary>
    public static class Stats
    {
        static SaveData S => SaveData.Cur;

        // ---------- 하단 골드 강화 3종 (Gold_Upgrade 표, % 값) ----------
        public static double Cost(int lv) => Math.Round(Tables.Upgrade(lv).cost);
        public static double Power(int lv) => Tables.Upgrade(lv).atk;
        public static double Speed(int lv) => Tables.Upgrade(lv).spd;
        public static double Money(int lv) => Tables.Upgrade(lv).gold;

        // ---------- 스킨 보유 효과 (가진 것 전부 합산, %) ----------
        public static double SkinAtk { get { Sums(); return sAtk; } }
        public static double SkinSpd { get { Sums(); return sSpd; } }
        public static double SkinGold { get { Sums(); return sGold; } }
        static SkinRow Skin(int id) { foreach (var r in Tables.Skins) if (r.id == id) return r; return null; }

        // ---------- 보급품 보유 효과 (가진 것 전부 합산, %) ----------
        public static double SupplyAtk { get { Sums(); return pAtk; } }
        public static double SupplySpd { get { Sums(); return pSpd; } }
        public static double SupplyGold { get { Sums(); return pGold; } }
        public static double SupplyBoss { get { Sums(); return pBoss; } }

        // ---------- 11-18 카피친구 보유 효과 (레벨 x Bonus_Per_Lv, %) ----------
        public static double FriendAtk { get { Sums(); return fAtk; } }
        public static double FriendSpd { get { Sums(); return fSpd; } }
        public static double FriendGold { get { Sums(); return fGold; } }
        public static double FriendBoss { get { Sums(); return fBoss; } }
        /// <summary>그 친구 지금 레벨의 효과 (%)</summary>
        public static double FriendBonus(FriendRow r, int lv) => r.bonus * lv;
        public static double FriendBonus(FriendRow r) => FriendBonus(r, FriendLv(r));
        public static int FriendLv(FriendRow r) { int i = r.id - 1; return i >= 0 && i < S.friendLv.Count ? S.friendLv[i] : 0; }
        public static int FriendCards(FriendRow r) { int i = r.id - 1; return i >= 0 && i < S.friendCards.Count ? S.friendCards[i] : 0; }

        // 11-08: 스킨·보급품 합은 가진 목록이 바뀔 때만 다시 셈 (전엔 총알 한 발·좀비 한 마리마다 표 전체를 돌았음)
        //        목록 내용으로 지문을 만들어 비교 — 개수가 같아도 내용이 바뀌면(세이브 바꾸기·시험) 다시 셈
        static SaveData sumOf; static long sumKey = long.MinValue;
        static double vAtk, vSpd, vGold, vBoss, vCrit, vBase;   // 12-01 생존의 던전 영구 능력치 (%)
        static double sAtk, sSpd, sGold, pAtk, pSpd, pGold, pBoss, fAtk, fSpd, fGold, fBoss;
        static void Sums()
        {
            var s = S;
            long k = 17;
            foreach (var i in s.skins) k = k * 31 + i + 1;
            k = k * 131 + 7;
            foreach (var i in s.supplies) k = k * 31 + i + 1;
            k = k * 137 + 11;
            foreach (var i in s.friendLv) k = k * 31 + i + 1;
            k = k * 139 + 13 + s.survivalCleared;
            foreach (var i in s.survivalConceptClaimed) k = k * 31 + i + 1;
            if (ReferenceEquals(s, sumOf) && k == sumKey) return;
            sumOf = s; sumKey = k;
            sAtk = sSpd = sGold = 0;
            foreach (var i in s.skins) { var r = Skin(i); if (r == null) continue; sAtk += r.atk; sSpd += r.spd; sGold += r.gold; }
            pAtk = pSpd = pGold = pBoss = 0;
            foreach (var r in Tables.Supplies) if (s.supplies.Contains(r.id)) { pAtk += r.atk; pSpd += r.spd; pGold += r.gold; pBoss += r.boss; }
            vAtk = vSpd = vGold = vBoss = vCrit = vBase = 0;
            foreach (var v in Tables.SurvStages)
            {
                if (v.id >= s.survivalCleared) break;
                switch (v.stat) { case "Atk": vAtk += v.statVal; break; case "Spd": vSpd += v.statVal; break; case "Gold": vGold += v.statVal; break; case "Boss": vBoss += v.statVal; break; case "Crit": vCrit += v.statVal; break; case "Base": vBase += v.statVal; break; }
            }
            foreach (var v in Tables.SurvConcepts) if (s.survivalConceptClaimed.Contains(v.id)) vAtk += v.clearAtk;   // 구역 정복 보상
            fAtk = fSpd = fGold = fBoss = 0;
            foreach (var r in Tables.Friends)
            {
                int lv = r.id - 1 < s.friendLv.Count && r.id >= 1 ? s.friendLv[r.id - 1] : 0;
                if (lv <= 0) continue;
                double b = FriendBonus(r, lv);
                switch (r.stat) { case "Atk": fAtk += b; break; case "Spd": fSpd += b; break; case "Gold": fGold += b; break; case "Boss": fBoss += b; break; }
            }
        }

        // ---------- 12-01 생존의 던전: 깬 스테이지 · 정복 보상의 영구 능력치 (%) — 합 = 보급품 25종의 70% (사용자 결정) ----------
        public static double SurvAtk { get { Sums(); return vAtk; } }
        public static double SurvSpd { get { Sums(); return vSpd; } }
        public static double SurvGold { get { Sums(); return vGold; } }
        public static double SurvBoss { get { Sums(); return vBoss; } }
        public static double SurvCrit { get { Sums(); return vCrit; } }
        public static double SurvBase { get { Sums(); return vBase; } }

        // ---------- 총알 슬롯 강화 (장착 칸마다, 효과 = 표 값 x 장착한 총알 등급 배율) ----------
        /// <summary>그 칸에 장착한 총알 등급이 허용하는 최대 강화 레벨</summary>
        public static int SlotMax(int slot)
        {
            int code = S.slots[slot];
            int g = code >= 0 ? Tables.GradeOf(code) : 0;
            return Math.Min(Tables.EnchantTop, Tables.Grade(g).maxEnchant);
        }
        /// <summary>11-05 밤 사용자 "슬롯 강화 기능은 제거": 꺼 두면 강화 버튼·+N 표시가 없고, 옛 세이브의 강화 레벨도 효과 0.
        /// 코드·Weapon_Enchant 표는 남겨 둠 (true 로 바꾸면 효과는 돌아오지만 강화 버튼은 다시 만들어야 함)</summary>
        public static readonly bool SlotEnchantOn = false;
        /// <summary>실제로 적용되는 강화 레벨 (낮은 등급 총알로 바꾸면 그 등급 최대까지만)</summary>
        public static int SlotLvEff(int slot) => SlotEnchantOn ? Math.Min(S.slotLv[slot], SlotMax(slot)) : 0;
        static double SlotGradeMul(int slot) { int c = S.slots[slot]; return Tables.Grade(c >= 0 ? Tables.GradeOf(c) : 0).enchantMul; }
        public static double SlotAtkPct(int slot) => Tables.Enchant(SlotLvEff(slot)).atk * SlotGradeMul(slot);
        public static double SlotSpdPct(int slot) => Tables.Enchant(SlotLvEff(slot)).spd * SlotGradeMul(slot);
        public static double SlotBossPct(int slot) => Tables.Enchant(SlotLvEff(slot)).boss * SlotGradeMul(slot);

        // ---------- 버프 (Buff_Table) ----------
        public static bool BuffAtk => S.buffAtkEnd > SaveData.NowD;
        /// <summary>12-01 지금 공격력에 들어가는 광고 버프 (생존의 던전에선 안 씀 — 사용자 결정)</summary>
        public static bool BuffAtkOn => BuffAtk && (GameManager.I == null || GameManager.I.mode != GameManager.Mode.Survival);
        public static bool BuffGold => S.buffGoldEnd > SaveData.NowD;

        // ---------- 최종 ----------
        public static double AtkMul => Power(S.lvAtk) / 100.0 * (1 + SkinAtk / 100) * (1 + SupplyAtk / 100) * (1 + FriendAtk / 100) * (1 + SurvAtk / 100) * Tactics.AtkMul * (BuffAtkOn ? Tables.Buff("buff_atk").mul : 1);
        public static double SpdMul => Speed(S.lvSpd) / 100.0 * (1 + SkinSpd / 100) * (1 + SupplySpd / 100) * (1 + FriendSpd / 100) * (1 + SurvSpd / 100) * Tactics.SpdMul;
        public static double GoldMul => Money(S.lvGold) / 100.0 * (1 + SkinGold / 100) * (1 + SupplyGold / 100) * (1 + FriendGold / 100) * (1 + SurvGold / 100) * Tactics.GoldMul * (BuffGold ? Tables.Buff("buff_gold").mul : 1);

        /// <summary>slot = 쏘는 카피바라의 장착 칸 (-1 = 슬롯 강화 없음). 공속 상한을 넘은 만큼 1:1 로 곱함</summary>
        public static double Damage(WeaponRow w, int slot = -1) => w.atk * AtkMul * (slot >= 0 ? 1 + SlotAtkPct(slot) / 100 : 1) * SpeedOverflow(w, slot) * Tactics.TypeDmgMul(w.type);   // 11-20 근접 제압 · 관통 일섬
        public static double BossMul(int slot = -1) => 1 + (SupplyBoss + FriendBoss + (slot >= 0 ? SlotBossPct(slot) : 0)) / 100;   // 11-20 시너지·유물 보스 피해는 GameManager.Damage 에서 따로 곱 (Tactics.BossDmgMul)

        public static float MinInterval => Tables.P("Min_Fire_Interval", 0.06f);
        /// <summary>상한 없이 계산한 발사 간격</summary>
        public static double RawInterval(WeaponRow w, int slot) => w.interval / (SpdMul * (slot >= 0 ? 1 + SlotSpdPct(slot) / 100 : 1));
        /// <summary>실제 발사 간격 (최소 Min_Fire_Interval)</summary>
        public static float Interval(WeaponRow w, int slot = -1) => Math.Max(MinInterval, (float)RawInterval(w, slot));
        /// <summary>공속이 상한(Min_Fire_Interval)을 넘으면 넘친 배율 그대로 공격력 배율로 (1 = 안 넘침). 초당 피해가 상한 없이 공속에 비례</summary>
        public static double SpeedOverflow(WeaponRow w, int slot = -1)
        {
            double raw = RawInterval(w, slot);
            return raw < MinInterval ? MinInterval / raw : 1;
        }

        // ---------- 스테이지 (Stage_Table) ----------
        /// <summary>돈 배율에서 잠깐 켜는 골드 버프를 뺀 값 (방치 보상용)</summary>
        public static double GoldMulBase => GoldMul / (BuffGold ? Tables.Buff("buff_gold").mul : 1);

        /// <summary>분대 초당 피해 (장착 3칸 합, 버프 뺌) — 방치 보상의 처치 속도 계산용 (balance_sim.py 의 dps 와 같은 생각) · 일반 좀비 기준(치명타 평균 · 일반 몬스터 피해)</summary>
        public static double SquadDps()
        {
            double d = SquadCombatDps() * Tactics.ExpectedCritMul * Tactics.NormalDmgMul;   // 11-20 치명타 평균 · 융단 폭격 · 화약통 인형
            if (BuffAtkOn) d /= Tables.Buff("buff_atk").mul;
            return d;
        }

        /// <summary>11-20 검증 C-2: 전투 효과(용의 심장 · 환영 카피)용 분대 초당 피해 — 공격 버프는 넣고 치명타 평균은 뺌 (화염구가 따로 치명타를 굴리지 않음)</summary>
        public static double SquadCombatDps()
        {
            double d = 0;
            for (int i = 0; i < S.slots.Count; i++)
            {
                var w = Tables.Weapon(S.slots[i]);
                if (w == null) continue;
                d += Damage(w, i) * Math.Max(1, w.count) / Math.Max(0.01f, Interval(w, i));
            }
            return d;
        }

        /// <summary>
        /// 11-30 사용자 "전투력 시스템": 지금 능력치를 총 전투력 하나로 (화면 = HUD 다이아 아래).
        ///   바탕 = 장착 총알 3칸의 초당 피해(총알 공격력 x 발수 ÷ 발사 간격, 골드 강화 · 코스튬 · 보급품 · 카피친구 · 유물 보유 · 시너지 포함)
        ///   + 환영 카피 · 화염구 · 연쇄 번개의 초당 피해 평균 · 치명타 평균
        ///   x (일반 몬스터 피해와 보스 피해를 Power_Boss_W 비율로 섞은 값) x 빙결 · 감속 평균 x 본진 체력(단단한 방패 x Power_Base_W)
        ///   x Power_Mul. 잠깐 켜는 광고 공격 버프는 뺌(켜고 끌 때 숫자가 출렁이지 않게). 골드 · 방치 · 관통/범위로 여럿 맞히는 몫은 안 셈
        /// </summary>
        public static double CombatPower()
        {
            double sum = 0, lead = 0, hits = 0;
            for (int i = 0; i < S.slots.Count; i++)
            {
                var w = Tables.Weapon(S.slots[i]);
                if (w == null) continue;
                double rate = Math.Max(1, w.count) / Math.Max(0.01, (double)Interval(w, i)), d = Damage(w, i) * rate;
                sum += d; hits += rate;
                if (lead <= 0) lead = d;   // 맨 앞 칸 = 리더 (리더 칸이 비면 다음 카피바라 — Squad.Leader 와 같음)
            }
            if (sum <= 0) return 0;
            if (BuffAtkOn) { double b = Tables.Buff("buff_atk").mul; sum /= b; lead /= b; }

            double gun = sum;
            if (Tactics.PhantomPct > 0)
            {
                double t = Math.Max(0.5, Tables.C("Phantom_Time", 5));
                gun += lead * Tactics.PhantomPct / 100 * t / (t + Math.Max(1, Tables.C("Phantom_Gap", 15)));
            }
            double total = gun * Tactics.ExpectedCritMul;
            if (Tactics.DragonPct > 0) total += sum * Tactics.DragonPct / 100 * (1 + Tactics.ClockPct / 100) / Math.Max(1, Tables.C("Dragon_Gap", 10));
            if (Tactics.ChainChance > 0)
            {
                double p = hits * Tactics.ChainChance / 100, n = p / (1 + p * Math.Max(0.01, Tables.C("Proc_Cooldown", 0.08)));
                total += n * sum / hits * Tables.C("Chain_Mul", 0.8);
            }

            double boss = BossMul() * Tactics.BossDmgMul * (1 + Tactics.ExecPct / 100 * Tables.C("Exec_Hp", 15) / 100);
            double bw = Math.Min(1, Math.Max(0, Tables.C("Power_Boss_W", 0.5)));
            total *= Tactics.NormalDmgMul * (1 - bw) + boss * bw;
            total *= 1 + Uptime(hits, Tactics.FrostChance, Tables.C("Frost_Time", 1.5)) * Tactics.FrostDmgPct / 100;
            total *= 1 + Uptime(hits, Tactics.SlowChance, Tables.C("Syn_Slow_Time", 2)) * Tactics.SlowDmgPct / 100;
            total *= 1 + (Tactics.ShieldPct + SurvBase) / 100 * Math.Max(0, Tables.C("Power_Base_W", 0.1));
            return total * Tables.C("Power_Mul", 1);
        }
        /// <summary>한 발마다 확률(%)로 sec 초 걸리는 효과가 걸려 있는 시간 비율 (0~1)</summary>
        static double Uptime(double hitsPerSec, double chancePct, double sec) => chancePct <= 0 ? 0 : 1 - Math.Exp(-hitsPerSec * chancePct / 100 * sec);

        public static double ZombieHp(int idx) => Tables.Stage(idx).hp;
        public static double ZombieGold(int idx) => Tables.Stage(idx).gold;
    }
}

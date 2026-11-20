using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace KachiGun
{
    /// <summary>
    /// 11-20 2차 업데이트 (업데이트/2차 업데이트/2차_업데이트_기획서.md) — 규칙만 (화면은 UI/Update2Popups.cs, 합친 값은 Core/Tactics.cs)
    ///   안 3: 분대 탄종 시너지(8-1) · 좀비 도감 & 전술 연구소(15-1) — 치명타 · 보스 처형 · 연쇄 번개 · 빙결 · 연쇄 폭발 · 보물 추적 · 보급 최적화
    ///   안 5: 차원 균열(30-1, 웨이브 3개 60초 · 일일 변이) · 유물 12종(균열의 파편으로 소환 · 장착 2~4칸 · 보유 효과)
    /// </summary>
    public partial class GameManager
    {
        // =====================================================================
        // 전투 효과
        // =====================================================================
        float chainReadyAt, corpseReadyAt, dragonT, dragonAgainT, phantomT;
        static readonly List<Target> buf2 = new();
        static float ProcCd => Mathf.Max(0.01f, (float)Tables.C("Proc_Cooldown", 0.08));

        void Update2Tick(float dt) { DragonTick(dt); PhantomTick(dt); BaseTick(dt); }

        /// <summary>보스 체력에 따른 배율: 보스 처형(Exec_Hp 이하) — 11-20 밸런스: 광전사의 뿔은 늘 보스 피해 + (Tactics.BossDmgMul)</summary>
        double BossPhaseMul(Zombie z)
        {
            double r = z.maxHp > 0 ? z.hp / z.maxHp : 1, m = 1;
            if (Tactics.ExecPct > 0 && r <= Tables.C("Exec_Hp", 15) / 100)
            {
                m *= 1 + Tactics.ExecPct / 100;
                if (!z.execShown) { z.execShown = true; Fx.I?.Text(z.Center + Vector2.up * 0.9f, L.T("처형!"), new Color(1f, 0.35f, 0.3f), 54, 1.1f); }
            }
            return m;
        }

        /// <summary>차원 균열 중갑 변이: 관통 · 레이저 · 치명타 = Val2 배 · 나머지 = Val1 배</summary>
        double ArmorMul(int src, bool crit)
        {
            if (riftAffix == null || riftAffix.id != "affix_armor") return 1;
            return src == SrcPierce || src == SrcLaser || crit ? riftAffix.v2 : riftAffix.v1;
        }

        /// <summary>맞은 뒤: 연쇄 번개 (Proc_Cooldown 마다 한 번) · 빙결 · 제압 사격 감속</summary>
        void AfterHit(Zombie z, double dmg)
        {
            double cc = Tactics.ChainChance;
            if (cc > 0 && Time.time >= chainReadyAt && Random.value * 100 < cc)
            {
                chainReadyAt = Time.time + ProcCd;
                Chain(z, dmg * Tables.C("Chain_Mul", 0.8));
            }
            if (!z.Alive) return;
            double fc = Tactics.FrostChance;
            if (fc > 0 && Random.value * 100 < fc) Freeze(z);
            double sc = Tactics.SlowChance;
            if (sc > 0 && Random.value * 100 < sc) { slowCount++; z.Slow((float)Math.Min(90, Tables.C("Syn_Slow_Pct", 40)) / 100f, (float)Tables.C("Syn_Slow_Time", 2)); }
        }

        /// <summary>시험용 카운터</summary>
        public int chainCount, frostCount, corpseCount, slowCount, dragonCount, cloverCount, phantomCount;

        /// <summary>연쇄 번개: 하늘에서 맞은 적에게 한 번 + 주변 Chain_Targets 마리로 옮겨 감
        /// (11-20 밸런스 "보스전 DPS +10%": 보스 혼자여도 맞은 적은 꼭 맞음)</summary>
        void Chain(Zombie from, double dmg)
        {
            chainCount++;
            int n = Mathf.Max(0, Tables.Ci("Chain_Targets"));
            float rad = Mathf.Max(0.5f, (float)Tables.C("Chain_Radius", 3.2));
            Vector2 c0 = from.Center;
            Fx.I?.Bolt(c0 + new Vector2(-0.4f, 2.6f), c0);
            double bm = Stats.BossMul();
            buf2.Clear();
            foreach (var t in Target.All) if (t is Zombie o && o != from && o.Alive && (o.Center - c0).sqrMagnitude <= rad * rad) buf2.Add(o);
            buf2.Sort((a, b) => (a.Center - c0).sqrMagnitude.CompareTo((b.Center - c0).sqrMagnitude));
            var hit = new List<Target> { from };
            for (int i = 0; i < n && i < buf2.Count; i++) hit.Add(buf2[i]);
            buf2.Clear();
            Vector2 prev = c0;
            for (int i = 0; i < hit.Count; i++)
            {
                var t = hit[i];
                if (i > 0) { Fx.I?.Bolt(prev, t.Center); prev = t.Center; }
                if (t && t.Alive) Damage(t, dmg, c0, bm, false, SrcProc);
            }
        }

        void Freeze(Zombie z)
        {
            frostCount++;
            double pct = z.isBoss ? Tables.C("Frost_Boss_Slow", 15) : Tables.C("Frost_Slow", 40);
            if (riftAffix != null && riftAffix.id == "affix_haste" && mode == Mode.Rift) pct *= riftAffix.v2;   // 질주 균열 = 빙결 효과 2배
            z.Freeze((float)Math.Min(90, pct) / 100f, (float)Tables.C("Frost_Time", 1.5));
        }

        /// <summary>연쇄 폭발: 죽은 좀비 자리에서 펑 (그 좀비 최대 체력 x Corpse_Hp_Pct)</summary>
        void CorpseBlast(Zombie z)
        {
            double p = Tactics.CorpseChance;
            if (p <= 0 || Time.time < corpseReadyAt || Random.value * 100 >= p) return;
            corpseReadyAt = Time.time + ProcCd;
            corpseCount++;
            float rad = (float)Tables.C("Corpse_Radius", 1.6);
            Vector2 c = z.Center;
            Fx.I?.Boom(c, rad);
            double dmg = z.maxHp * Tables.C("Corpse_Hp_Pct", 15) / 100;
            buf2.Clear();
            foreach (var t in Target.All) if (t != z && t is Zombie && t.Alive && (t.Center - c).magnitude <= rad + t.radius) buf2.Add(t);
            var hit = new List<Target>(buf2); buf2.Clear();
            foreach (var t in hit) if (t && t.Alive) Damage(t, dmg, c, 1, false, SrcExplode);
        }

        /// <summary>행운의 클로버: 합성할 때 확률로 D 등급 총알 하나 더 (빈 칸이 있을 때)</summary>
        void CloverBonus()
        {
            double p = Tactics.CloverMerge;
            if (p <= 0 || Random.value * 100 >= p) return;
            int e = S.inv.IndexOf(-1);
            if (e < 0) return;
            S.inv[e] = Tables.Code(0, Tables.RandomType(0));
            cloverCount++;
            HUD.I?.Toast(L.T("행운의 클로버! D 등급 총알 +1"));
        }

        static BulletRow fireSpec;
        /// <summary>용의 심장: Dragon_Gap 초마다 하늘에서 화염구가 떨어짐 (분대 전투 초당 피해 x Dragon % 범위 피해 · 치명타 없음 — 검증 C-2).
        /// 차원 시계 = Clock % 확률로 Dragon_Again 초 뒤 한 번 더</summary>
        void DragonTick(float dt)
        {
            double pct = Tactics.DragonPct;
            if (pct <= 0 || mode == Mode.Mine || !CanShoot || traveling) { dragonT = 0; dragonAgainT = 0; return; }
            if (dragonAgainT > 0) { dragonAgainT -= dt; if (dragonAgainT <= 0) DropFireball(pct, false); }
            dragonT += dt;
            if (dragonT < Mathf.Max(1f, (float)Tables.C("Dragon_Gap", 10))) return;
            if (DropFireball(pct, true)) dragonT = 0;
        }

        public int dragonAgainCount;
        bool DropFireball(double pct, bool first)
        {
            var lead = Squad.I ? Squad.I.Leader : null;
            if (!lead || lead.weapon == null) return false;
            var tgt = Target.Nearest(lead.transform.position, lead.weapon.range * 1.4f);
            if (tgt == null || !(tgt is Zombie)) return false;
            dragonCount++;
            if (!first) dragonAgainCount++;
            fireSpec ??= new BulletRow { type = "fire", kind = "Missile", speed = 9, maxSpeed = 16, accel = 16, turn = 9, hitBonus = 0.2f, sprite = "Gen/fireball" };
            Vector2 at = tgt.Center, from = at + new Vector2(-1.6f, 6.5f);
            var b = Bullet.Fire(fireSpec, from, (at - from).normalized, Stats.SquadCombatDps() * pct / 100, 1, 12f, Stats.BossMul(), -1);
            b.src = SrcProc;
            b.homing = tgt;
            b.splash = (float)Tables.C("Dragon_Radius", 2.2);
            b.transform.localScale = Vector3.one * 1.6f;
            AudioManager.Play(AudioManager.Sfx.BossAppear);
            if (first && Tactics.ClockPct > 0 && Random.value * 100 < Tactics.ClockPct) dragonAgainT = Mathf.Max(0.1f, (float)Tables.C("Dragon_Again", 0.6));
            return true;
        }

        // ---------- 무한의 카피바라: Phantom_Gap 초마다 환영 카피가 Phantom_Time 초 동안 지원 사격 (리더 총 · 피해 = 리더 x Phantom %) ----------
        public Capy phantom;
        float phantomLeft;
        void PhantomTick(float dt)
        {
            double pct = Tactics.PhantomPct;
            var lead = Squad.I ? Squad.I.Leader : null;
            bool can = pct > 0 && mode != Mode.Mine && !traveling && lead && lead.weapon != null;
            if (phantom)
            {
                phantomLeft -= dt;
                if (!can || phantomLeft <= 0) { EndPhantom(); return; }
                phantom.transform.position = (Vector2)lead.transform.position + PhantomOffset;
                return;
            }
            if (!can || !CanShoot) { phantomT = 0; return; }
            phantomT += dt;
            if (phantomT < Mathf.Max(1f, (float)Tables.C("Phantom_Gap", 15))) return;
            phantomT = 0;
            phantomCount++;
            phantom = Capy.Make(-1, Squad.I.transform);
            phantom.name = "Phantom";
            phantom.SetWeapon(lead.weaponCode);
            phantom.MakeGhost(pct / 100);
            phantom.transform.position = (Vector2)lead.transform.position + PhantomOffset;
            phantomLeft = Mathf.Max(0.5f, (float)Tables.C("Phantom_Time", 5));
            Fx.I?.Boom(phantom.transform.position + Vector3.up * 0.5f, 0.6f);
        }
        void EndPhantom()
        {
            if (!phantom) return;
            Fx.I?.Boom(phantom.transform.position + Vector3.up * 0.5f, 0.5f);
            Destroy(phantom.gameObject);
            phantom = null;
        }
        static Vector2 PhantomOffset => new((float)Tables.C("Phantom_X", -0.7), (float)Tables.C("Phantom_Y", 0.85));

        // =====================================================================
        // 좀비 도감 (15-1)
        // =====================================================================
        public bool CodexOpen => Unlocked("codex");
        public static bool IsBossRow(ZombieRow z) => z != null && z.role == "보스전용";
        public long CodexKills(string id) { int i = S.codexIds.IndexOf(id); return i >= 0 ? S.codexKills[i] : 0; }
        public int CodexClaimed(string id) { int i = S.codexIds.IndexOf(id); return i >= 0 ? S.codexClaimed[i] : 0; }

        void CodexAdd(ZombieRow r)
        {
            if (r == null || string.IsNullOrEmpty(r.id)) return;
            int i = S.codexIds.IndexOf(r.id);
            if (i < 0) { S.codexIds.Add(r.id); S.codexKills.Add(0); S.codexClaimed.Add(0); i = S.codexIds.Count - 1; }
            S.codexKills[i]++;
        }

        /// <summary>다음에 받을 단계 줄 (다 받았으면 null)</summary>
        public CodexTierRow CodexNext(ZombieRow z) => Tables.CodexTier(IsBossRow(z), CodexClaimed(z.id) + 1);
        public bool CodexReady(ZombieRow z) { var t = CodexNext(z); return t != null && CodexKills(z.id) >= t.target; }
        public bool AnyCodexReady { get { if (!CodexOpen) return false; foreach (var z in Tables.Zombies) if (CodexReady(z)) return true; return false; } }

        /// <summary>그 좀비의 받을 수 있는 단계를 모두 받음</summary>
        public int ClaimCodex(string id, ref double gems, ref int rp)
        {
            var z = Tables.Zombies.Find(x => x.id == id);
            if (z == null || !CodexOpen) return 0;
            int n = 0;
            while (CodexReady(z))
            {
                var t = CodexNext(z);
                int i = S.codexIds.IndexOf(id);
                S.codexClaimed[i]++;
                gems += t.gems; rp += t.rp; n++;
            }
            return n;
        }

        /// <summary>[모두 받기] — 받은 단계 수 (0 = 받을 것 없음)</summary>
        public int ClaimAllCodex(out double gems, out int rp)
        {
            gems = 0; rp = 0; int n = 0;
            foreach (var z in Tables.Zombies) n += ClaimCodex(z.id, ref gems, ref rp);
            if (n > 0) GiveCodex(gems, rp);
            return n;
        }

        public int ClaimCodexOne(string id, out double gems, out int rp)
        {
            gems = 0; rp = 0;
            int n = ClaimCodex(id, ref gems, ref rp);
            if (n > 0) GiveCodex(gems, rp);
            return n;
        }

        void GiveCodex(double gems, int rp)
        {
            S.gems += gems; S.researchRp += rp;
            AudioManager.Play(AudioManager.Sfx.Coin);
            HUD.I?.Bump(true);
            HUD.I?.Toast(L.T("다이아") + $" +{Num.Gem(gems)} · RP +{rp}");
            S.SaveSoon();
            Notify();
        }

        // =====================================================================
        // 전술 연구소 (15-1)
        // =====================================================================
        public bool ResearchCan(ResearchRow r) { int lv = Tactics.ResLv(r.id); return CodexOpen && lv < r.maxLv && S.researchRp >= Tables.ResearchCost(r, lv + 1); }
        public bool AnyResearchReady { get { if (!CodexOpen) return false; foreach (var r in Tables.Research) if (ResearchCan(r)) return true; return false; } }

        public string ResearchUp(string id)
        {
            if (!CodexOpen) return LockMsg("codex");
            var r = Tables.ResearchOf(id);
            if (r == null) return L.T("없는 연구입니다");
            int lv = Tactics.ResLv(id);
            if (lv >= r.maxLv) return L.T("최대 레벨입니다");
            int cost = Tables.ResearchCost(r, lv + 1);
            if (S.researchRp < cost) return L.F("연구 포인트가 부족합니다 ({0}/{1})", S.researchRp, cost);
            S.researchRp -= cost;
            int i = S.researchIds.IndexOf(id);
            if (i < 0) { S.researchIds.Add(id); S.researchLv.Add(0); i = S.researchIds.Count - 1; }
            S.researchLv[i] = lv + 1;
            if (lv == 0) EquipResearch(id);   // 처음 연구한 것은 빈 칸이 있으면 바로 장착
            AudioManager.Play(AudioManager.Sfx.Upgrade);
            S.SaveSoon();
            Notify();
            return null;
        }

        // ---------- 11-20 2차 수정: 연구 장착 칸 5개 (처음 1칸 · 상점 연구 슬롯 2900~5900원) — 장착한 연구만 효과 ----------
        public bool ResearchEquipped(string id) => Tactics.ResOn(id);
        public string EquipResearch(string id)
        {
            if (Tactics.ResLv(id) <= 0) return L.T("먼저 연구해서 Lv.1 을 만드세요");
            if (ResearchEquipped(id)) return null;
            int open = Tactics.ResearchSlotsOpen;
            for (int i = 0; i < open; i++)
                if (string.IsNullOrEmpty(S.researchEq[i])) { S.researchEq[i] = id; AudioManager.Play(AudioManager.Sfx.UiClick); S.SaveSoon(); Notify(); return null; }
            return L.T("연구 칸이 가득 찼습니다 (해제하거나 상점에서 칸 추가)");
        }
        public string UnequipResearch(string id)
        {
            int i = S.researchEq.IndexOf(id);
            if (i < 0) return "";
            S.researchEq[i] = "";
            S.SaveSoon(); Notify();
            return null;
        }

        /// <summary>쓴 연구 포인트 합 (초기화하면 돌려받음)</summary>
        public int ResearchSpent { get { int n = 0; foreach (var r in Tables.Research) { int lv = Tactics.ResLv(r.id); for (int k = 1; k <= lv; k++) n += Tables.ResearchCost(r, k); } return n; } }
        public bool ResearchResetFree => SaveData.IsLaterDay(SaveData.Today, S.researchResetDay);

        /// <summary>[연구 초기화]: 하루 1번 무료 · 그 뒤 Research_Reset_Gems 다이아 → 쓴 포인트를 모두 돌려받음</summary>
        public string ResearchReset()
        {
            int spent = ResearchSpent;
            if (spent <= 0) return L.T("되돌릴 연구가 없습니다");
            bool free = ResearchResetFree;
            double cost = Tables.C("Research_Reset_Gems", 100);
            if (!free && S.gems < cost) return L.T("다이아가 부족합니다");
            if (free) S.researchResetDay = SaveData.Today; else S.gems -= cost;
            for (int i = 0; i < S.researchLv.Count; i++) S.researchLv[i] = 0;
            for (int i = 0; i < S.researchEq.Count; i++) S.researchEq[i] = "";
            S.researchRp += spent;
            AudioManager.Play(AudioManager.Sfx.Merge);
            S.SaveSoon();
            Notify();
            return null;
        }

        // =====================================================================
        // 유물 (30-1)
        // =====================================================================
        public bool RiftOpen => Unlocked("rift");
        /// <summary>11-20 수정_01 "유물은 스테이지 35 부터": 유물 탭 · 소환 · 광고 파편 (차원 균열은 45-1 그대로)</summary>
        public bool RelicOpen => Unlocked("relic");
        public bool RelicReady(RelicRow r) { int lv = Tactics.RelicLv(r.index); return lv > 0 && lv < Tables.RelicMaxLv && S.relicPieces[r.index] >= Tables.RelicNeed(lv + 1); }
        /// <summary>11-20 2차 수정: 광고 무료 파편 남은 횟수 (하루 AdShards_Daily · 균열이 열린 뒤)</summary>
        public int ShardAdLeft { get { S.RefreshDaily(); return RelicOpen ? Math.Max(0, Tables.Ci("AdShards_Daily") - S.shardAdUsed) : 0; } }
        public bool AnyRelicReady { get { if (!RelicOpen) return false; if (ShardAdLeft > 0 || S.riftShards >= Tables.Ci("Relic_Pull_Cost")) return true; foreach (var r in Tables.Relics) if (RelicReady(r)) return true; return false; } }
        public int RelicPityLeft => Math.Max(1, Tables.Ci("Relic_Pity") - S.relicPity);

        /// <summary>소환 결과 한 칸: kind 0 = 새 유물 · 1 = 조각 +1 · 2 = 최대 레벨이라 파편 돌려받음</summary>
        public struct RelicGot { public int k, kind; }
        public readonly List<RelicGot> lastPull = new();

        /// <summary>[1회] · [10회] 소환 (균열의 파편)</summary>
        public string SummonRelic(int n)
        {
            if (!RelicOpen) return LockMsg("relic");
            int cost = n >= 10 ? Tables.Ci("Relic_Pull10_Cost") : Tables.Ci("Relic_Pull_Cost") * n;
            if (S.riftShards < cost) return L.F("균열의 파편이 부족합니다 ({0}/{1})", S.riftShards, cost);
            S.riftShards -= cost;
            PullRelics(n);
            return null;
        }

        /// <summary>11-20 2차 수정 "무료 유물이 아닌 파편 소환으로 · 하루 3회 · 1회당 파편 40개" — 상점 무료 탭 · 유물 창</summary>
        public string AdShards(Action done = null)
        {
            if (!RelicOpen) return LockMsg("relic");
            if (ShardAdLeft <= 0) return L.T("오늘은 다 받았습니다 (내일 다시)");
            AdService.Show("free_shards", () =>
            {
                int n = Tables.Ci("AdShards_Amount");
                S.shardAdUsed++; S.riftShards += n;
                AudioManager.Play(AudioManager.Sfx.Coin);
                HUD.I?.Toast(L.T("균열의 파편") + " +" + n);
                S.SaveSoon(); Notify(); done?.Invoke();
            });
            return null;
        }

        void PullRelics(int n)
        {
            lastPull.Clear();
            int pity = Mathf.Max(1, Tables.Ci("Relic_Pity"));
            double rr = Tables.C("Relic_Rate_Rare", 60), re = Tables.C("Relic_Rate_Epic", 30), rl = Tables.C("Relic_Rate_Legend", 10);
            for (int i = 0; i < n; i++)
            {
                S.relicPity++;
                string g;
                if (S.relicPity >= pity) g = "Legend";
                else { double x = Random.value * (rr + re + rl); g = x < rl ? "Legend" : x < rl + re ? "Epic" : "Rare"; }
                if (g == "Legend") S.relicPity = 0;
                var pool = Tables.Relics.FindAll(r => r.grade == g);
                if (pool.Count == 0) pool = Tables.Relics;
                if (pool.Count == 0) break;
                double sum = 0; foreach (var r in pool) sum += r.weight;
                double y = Random.value * sum;
                var pick = pool[pool.Count - 1];
                foreach (var r in pool) { if (y < r.weight) { pick = r; break; } y -= r.weight; }
                int k = pick.index, lv = S.relicLv[k], kind;
                if (lv <= 0) { S.relicLv[k] = 1; kind = 0; AutoEquip(k); }
                else if (lv >= Tables.RelicMaxLv && S.relicPieces[k] >= 0) { S.riftShards += Tables.Ci("Relic_Max_Refund"); kind = 2; }
                else { S.relicPieces[k]++; kind = 1; }
                lastPull.Add(new RelicGot { k = k, kind = kind });
            }
            AudioManager.Play(AudioManager.Sfx.Merge);
            S.SaveSoon();
            Notify();
        }

        /// <summary>처음 얻은 유물은 빈 장착 칸이 있으면 바로 끼움</summary>
        void AutoEquip(int k)
        {
            int open = Tactics.RelicSlotsOpen;
            for (int i = 0; i < open; i++) if (S.relicSlots[i] < 0) { S.relicSlots[i] = k; return; }
        }

        public string RelicLevelUp(int k)
        {
            if (k < 0 || k >= Tables.Relics.Count) return L.T("없는 유물입니다");
            int lv = S.relicLv[k];
            if (lv <= 0) return L.T("아직 없는 유물입니다");
            if (lv >= Tables.RelicMaxLv) return L.T("최대 레벨입니다");
            int need = Tables.RelicNeed(lv + 1);
            if (S.relicPieces[k] < need) return L.F("조각이 부족합니다 ({0}/{1})", S.relicPieces[k], need);
            S.relicPieces[k] -= need;
            S.relicLv[k] = lv + 1;
            AudioManager.Play(AudioManager.Sfx.Upgrade);
            S.SaveSoon();
            Notify();
            return null;
        }

        public bool RelicEquipped(int k) { int open = Tactics.RelicSlotsOpen; for (int i = 0; i < open; i++) if (S.relicSlots[i] == k) return true; return false; }

        public string EquipRelic(int k)
        {
            if (k < 0 || k >= Tables.Relics.Count || S.relicLv[k] <= 0) return L.T("아직 없는 유물입니다");
            if (RelicEquipped(k)) return null;
            int open = Tactics.RelicSlotsOpen;
            for (int i = 0; i < open; i++)
                if (S.relicSlots[i] < 0) { S.relicSlots[i] = k; S.SaveSoon(); Notify(); return null; }
            return L.T("장착 칸이 가득 찼습니다 (먼저 하나를 해제하세요)");
        }

        public string UnequipRelic(int k)
        {
            int i = S.relicSlots.IndexOf(k);
            if (i < 0) return "";
            S.relicSlots[i] = -1;
            S.SaveSoon();
            Notify();
            return null;
        }

        // =====================================================================
        // 차원 균열 (30-1): 웨이브 1 잡졸 → 2 엘리트 → 3 보스 (거신 균열 = 보스 2마리) · 60초 · 일일 변이
        // =====================================================================
        public int riftRunLv, riftWave;
        float riftNextT;
        public AffixRow riftAffix;
        double riftBonusGems, riftBonusGold; int riftBonusShards;
        /// <summary>시험용: 오늘의 변이를 이 Id 로 (null = 날짜대로)</summary>
        public static string TestAffix;
        public AffixRow TodayAffix => TestAffix != null ? Tables.Affixes.Find(a => a.id == TestAffix) : Tables.AffixOf(SaveData.Today);
        public int RiftWaves => riftAffix != null && riftAffix.id == "affix_titan" ? Mathf.Max(1, (int)riftAffix.v1) : 3;
        public int RiftTopLv => S.riftBest + 1;
        public int RiftSelLv => S.riftSel > 0 ? Math.Min(S.riftSel, RiftTopLv) : RiftTopLv;
        public void RiftSelect(int lv) { lv = Mathf.Clamp(lv, 1, RiftTopLv); S.riftSel = lv == RiftTopLv ? 0 : lv; Notify(); }
        public int RiftAdLeft { get { S.RefreshDaily(); return Math.Max(0, Tables.Ci("Rift_Ad_Daily") - S.riftAdUsed); } }
        public int RiftTickets { get { S.RefreshDaily(); return S.riftTickets; } }
        /// <summary>그 단계를 처음 깨면 받는 보너스가 있는 단계인지 (Rift_First_Step 마다)</summary>
        public bool RiftFirstBonus(int lv) { int st = Mathf.Max(1, Tables.Ci("Rift_First_Step")); return lv > S.riftBest && lv % st == 0; }

        public string StartRift()
        {
            if (!RiftOpen) return LockMsg("rift");
            if (mode != Mode.Stage) return L.T("지금은 들어갈 수 없습니다");
            int lv = RiftSelLv;
            if (RiftTickets > 0) { S.riftTickets--; BeginRift(lv); return null; }
            if (RiftAdLeft <= 0) return L.T("오늘 입장을 다 썼습니다");
            AdService.Show("rift_dungeon", () => { S.riftAdUsed++; BeginRift(lv); });
            return null;
        }

        void BeginRift(int lv)
        {
            riftAffix = TodayAffix;   // BeginDungeon 의 시간 더하기 전에 (변이는 시간에 안 닿음)
            BeginDungeon(Mode.Rift, Mathf.Max(5f, Tables.Cf("Rift_Time")));
            riftRunLv = lv; riftWave = 0; riftNextT = 0;
            S.SaveSoon();
            HUD.I?.Banner(L.F("차원 균열 Lv.{0}", lv) + (riftAffix != null ? "\n<size=34>" + L.T(riftAffix.name) + "</size>" : ""), new Color(0.82f, 0.68f, 1f));
            NextRiftWave();
        }

        ZombieRow RiftPick(string wave)
        {
            var l = Tables.RiftZombies.FindAll(z => z.wave == wave);
            if (l.Count == 0) return Tables.Zombies[0];
            double sum = 0; foreach (var z in l) sum += z.weight;
            double x = Random.value * sum;
            foreach (var z in l) { if (x < z.weight) return Tables.Zombie(z.id); x -= z.weight; }
            return Tables.Zombie(l[l.Count - 1].id);
        }

        void NextRiftWave()
        {
            riftNextT = 0;
            if (mode != Mode.Rift || dungeonOver) return;
            riftWave++;
            int lv = riftRunLv, idx = Tables.RiftStage(lv), ch = idx / 5 + 1;
            string aff = riftAffix != null ? riftAffix.id : "";
            bool titan = aff == "affix_titan";
            if (titan || riftWave >= 3)
            {
                var r = Tables.Zombie(Tables.RiftBoss(lv, titan ? riftWave - 1 : 0));
                float sc = Mathf.Max(1.5f, Tables.Stage(idx / 5 * 5 + 4).bossScale);
                var bz = Zombie.Spawn(r, Field.I.RandomRoad(0.5f, 0.62f, 1.4f), Tables.RiftBossHp(lv), 0, sc, true, PickTint(ch, true));
                bz.standStill = true;
                if (aff == "affix_haste") bz.SpeedMul((float)riftAffix.v1);
                dungeonTotal = 1;
                AudioManager.Play(AudioManager.Sfx.BossAppear);
                HUD.I?.Banner(L.T("균열 보스!") + (titan ? $" {riftWave}/{RiftWaves}" : ""), new Color(1f, 0.45f, 0.4f));
                return;
            }
            bool elite = riftWave == 2;
            int n = elite ? Tables.Ci("Rift_W2") : Tables.Ci("Rift_W1");
            double hp = Tables.Stage(idx).hp * Tables.C("Rift_Hp_Mul", 1) * (elite ? Tables.C("Rift_Elite_Hp", 4) : 1);
            if (aff == "affix_swarm") { n = Mathf.Max(1, Mathf.RoundToInt(n * (float)riftAffix.v1)); hp *= riftAffix.v2; }
            float scale = elite ? (float)Tables.C("Rift_Elite_Scale", 1.25) : 1f;
            var money = Tables.Zombies.Find(z => z.role == "보물");
            for (int i = 0; i < n; i++)
            {
                var r = !elite && aff == "affix_gold" && money != null && Random.value * 100 < riftAffix.v1 ? money : RiftPick(elite ? "Elite" : "Normal");
                var p = Field.I.RandomRoad(i < n / 3 ? 0.55f : 0.25f, 1f, 0.6f);
                var z = Zombie.Spawn(r, p, hp * r.hpMul, 0, scale, false, PickTint(ch, false));
                if (aff == "affix_haste") z.SpeedMul((float)riftAffix.v1);
            }
            dungeonTotal = n;
            HUD.I?.Banner(L.F("웨이브 {0}/{1}", riftWave, RiftWaves), new Color(0.82f, 0.68f, 1f));
        }

        void RiftKilled()
        {
            if (dungeonOver || riftNextT > 0) return;
            if (DungeonLeft > 0) return;
            if (riftWave < RiftWaves) riftNextT = Mathf.Max(0.05f, (float)Tables.C("Rift_Wave_Gap", 0.8));
            else EndDungeon(true);
        }

        /// <summary>결과: 이기면 파편 (거신 = x Val2) · 처음 깬 5단계마다 다이아 + 파편 · 황금 균열 = 골드</summary>
        void EndRift(bool win)
        {
            string title = win ? L.F("차원 균열 Lv.{0} 돌파!", riftRunLv) : FailTitle;
            double shards = 0;
            riftBonusGems = 0; riftBonusShards = 0; riftBonusGold = 0;
            if (win)
            {
                shards = Tables.RiftShards(riftRunLv) * (riftAffix != null && riftAffix.id == "affix_titan" ? riftAffix.v2 : 1);
                shards = Math.Round(shards);
                if (RiftFirstBonus(riftRunLv)) { riftBonusGems = Tables.C("Rift_First_Gems", 300); riftBonusShards = Tables.Ci("Rift_First_Shards"); }
                if (riftAffix != null && riftAffix.id == "affix_gold") riftBonusGold = Stats.ZombieGold(Tables.RiftStage(riftRunLv)) * riftAffix.v2 * Stats.GoldMul;
            }
            AudioManager.Play(win ? AudioManager.Sfx.Victory : AudioManager.Sfx.Fail);
            ResultPopup.ShowRift(title, win, shards, riftBonusGems, riftBonusShards, riftBonusGold);
        }

        void ClaimRift(double shards, bool win)
        {
            if (!win) return;
            S.riftShards += (int)Math.Round(shards) + riftBonusShards;
            S.gems += riftBonusGems;
            S.gold += riftBonusGold;
            if (riftRunLv > S.riftBest) { S.riftBest = riftRunLv; S.riftSel = 0; }
            riftBonusGems = 0; riftBonusShards = 0; riftBonusGold = 0;
        }

        /// <summary>시험용: 지금 웨이브 좀비를 모두 잡음</summary>
        public void KillAllForTest() { foreach (var t in Target.All.ToArray()) if (t && t.Alive) t.Hit(t.hp + 1, t.Pos + Vector2.right, false); }
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace KachiGun
{
    /// <summary>12-01 생존의 던전 좀비 한 마리의 상태 (그 판에서만)</summary>
    public class SurvMark
    {
        public int exp = 1;
        public bool elite, leader, mini, dashed, aura;
        public int shield;                 // 남은 방어막 타수
        public float shieldT;              // 다음 방어막까지
        public float burnEnd, armorHitEnd, weakEnd, healBlockEnd;
        public double burnDps;
        public int breakStack;             // 장갑 분쇄기
        public double focus;               // 레이저 열선 집중 (0~)
        public float focusT;
        public SpriteRenderer ring, bubble;
    }

    /// <summary>
    /// 12-01 4차 업데이트 생존의 던전 한 판 (업데이트/4차 업데이트/생존의_던전_기획서.md 5 · 6장) — 레벨 · 버프 · 기믹 · 파훼.
    ///   판이 끝나면 사라짐(SurvivalRun.Cur = null) → 게임의 다른 모드에는 아무 영향 없음.
    ///   쏘기 = Capy.Fire → Shape/Tag · 맞기 = GameManager.Damage → Modify/AfterHit · 본진 = BaseWall.Hit → OnBaseHit · 웨이브 = GameManagerSurvival
    /// </summary>
    public class SurvivalRun
    {
        public static SurvivalRun Cur;
        /// <summary>지금 맞히는 총알의 탄종 번호 (Tables.Types 자리, -1 = 총알 아님: 번개 · 화상 · 장판)</summary>
        public static int hitType = -1;
        /// <summary>범위(폭발 · 레이저 · 관통)로 같이 맞는 두 번째부터 — Surv_Aoe_Mul 배 (전투력은 한 마리 기준이라 범위 총알만 너무 쉬워서, 자동 플레이로 맞춤)</summary>
        public static bool second;

        public readonly SurvStageRow st;
        public readonly SurvConceptRow con;
        public int lv = 1, exp, pending, kills;
        public int rerollFree, rerollAd;
        public int wave, spawnLeft;
        public float time;
        public readonly Dictionary<string, int> buffs = new();
        public readonly List<string> order = new();      // 고른 순서
        public readonly List<string> gimmicks = new();   // 지금 걸린 기믹
        public readonly HashSet<string> types = new();   // 장착 탄종
        public double shield;                            // 본진 보호막 (요새 충격포)
        public static int MaxLv => Math.Max(2, Tables.Ci("Surv_Max_Lv"));

        static GameManager GM => GameManager.I;

        public SurvivalRun(SurvStageRow s)
        {
            st = s;
            con = Tables.SurvConcept(s.concept);
            rerollFree = Tables.Ci("Surv_Reroll_Free");
            rerollAd = Tables.Ci("Surv_Reroll_Ad");
            foreach (var c in SaveData.Cur.slots) if (c >= 0) types.Add(Tables.TypeOf(c));
        }

        // =====================================================================
        // 버프 값
        // =====================================================================
        public int Lv(string id) => buffs.TryGetValue(id, out var l) ? l : 0;
        public bool Has(string id) => buffs.ContainsKey(id);
        double V(string id) { int l = Lv(id); return l <= 0 ? 0 : Tables.SurvBuff(id).V1(l); }
        double V2(string id) { int l = Lv(id); return l <= 0 ? 0 : Tables.SurvBuff(id).V2(l); }
        int N(string id) => (int)Math.Floor(V(id) + 1e-6);
        /// <summary>궁극 진화 배율 (궁극 과부하)</summary>
        double Over => Has("c_over") ? V("c_over") : 1;

        // =====================================================================
        // 기믹
        // =====================================================================
        public bool G(string id) => gimmicks.Contains(id);
        /// <summary>메인 기믹 세기 (X-4 · X-5 더 셈 · 만능 적응 모듈이 줄임)</summary>
        public double GP => (st.sub >= 4 ? Tables.C("Surv_Gimmick_Sub4", 1.25) : 1) * (con.gimmick == "chaos" ? 1 - V("c_adapt") / 100 : 1);
        static double P1(string g) => Tables.SurvGimmick(g)?.p1 ?? 0;
        static double P2(string g) => Tables.SurvGimmick(g)?.p2 ?? 0;
        static double P3(string g) => Tables.SurvGimmick(g)?.p3 ?? 0;
        static readonly string[] Mains = { "poison", "cold", "wind", "steel", "fire", "regen", "dark", "shock", "swarm" };

        /// <summary>웨이브가 바뀔 때: 혼돈 = 무작위 2가지 · 나머지 = 구역 기믹 + (X-4) 서브 기믹</summary>
        public void RollGimmicks()
        {
            var old = new List<string>(gimmicks);
            gimmicks.Clear();
            if (con.gimmick == "chaos")
            {
                var l = new List<string>(Mains);
                l.Remove("swarm");   // 마릿수는 판 시작 때 정해져서
                for (int i = 0; i < Math.Max(1, (int)P1("chaos")) && l.Count > 0; i++) { int k = Random.Range(0, l.Count); gimmicks.Add(l[k]); l.RemoveAt(k); }
            }
            else gimmicks.Add(con.gimmick);
            if (st.subGimmick.Length > 0) gimmicks.Add(st.subGimmick);
            changed = old.Count > 0 && con.gimmick == "chaos";
        }
        public bool changed;

        // ---------- 시간 흐름 ----------
        float coldT, coldEnd, fogT, fogEnd, dotT, orbitT, pulseCd, rodCd, poisonEnd, heatT;
        int pulseUsed;
        Capy ghost;
        public bool ColdNow => Time.time < coldEnd;
        public void PoisonBase() => poisonEnd = Time.time + (float)P2("poison");
        public bool PoisonNow => Time.time < poisonEnd;

        public void Tick(float dt)
        {
            time += dt;
            var bw = BaseWall.I;
            // 한파
            if (G("cold"))
            {
                coldT += dt;
                if (coldT >= P2("cold")) { coldT = 0; coldEnd = Time.time + (float)P3("cold"); HUD.I?.Banner(L.T("한파!"), new Color(0.65f, 0.88f, 1f)); Fx.I?.Wave(Field.I.Home, 6f); }
            }
            // 산성 안개
            if (G("sub_fog"))
            {
                fogT += dt;
                if (fogT >= P1("sub_fog")) { fogT = 0; fogEnd = Time.time + 3f; HUD.I?.Banner(L.T("산성 안개!"), new Color(0.75f, 0.95f, 0.5f)); }
                if (Time.time < fogEnd && bw) bw.RunDamage(bw.maxHp * P2("sub_fog") / 100 / 3 * dt * BaseTaken * PoisonTaken);
            }
            // 부식 독
            if (PoisonNow && bw) bw.RunDamage(bw.maxHp * P1("poison") / 100 * GP * dt * PoisonTaken);
            // 본진 회복
            if (bw && bw.hp > 0 && bw.hp < bw.maxHp && Has("base_regen")) bw.RunHeal(bw.maxHp * V("base_regen") / 100 * (1 + V2("c_coat") / 100) * dt);
            // 위기 충격 방벽
            if (bw && Has("base_pulse"))
            {
                double r = bw.maxHp > 0 ? bw.hp / bw.maxHp : 1;
                int step = r <= 0.25 ? 2 : r <= 0.5 ? 1 : 0;
                if (step > pulseUsed && Time.time > pulseCd) { pulseUsed = step; pulseCd = Time.time + 2f; Pulse(); }
                if (r > 0.7) pulseUsed = 0;
            }
            GhostTick();
            OrbitTick(dt);
            ZoneTick(dt);
            DelayTick(dt);
            dotT += dt;
            if (dotT >= 0.25f) { MarkTick(dotT); dotT = 0; }
        }

        /// <summary>끝날 때 (환영 · 장판 그림 치움)</summary>
        public void Dispose()
        {
            if (ghost) UnityEngine.Object.Destroy(ghost.gameObject);
            ghost = null;
            foreach (var z in zones) if (z.sr) UnityEngine.Object.Destroy(z.sr.gameObject);
            zones.Clear(); delays.Clear();
        }

        // =====================================================================
        // 경험치 · 레벨
        // =====================================================================
        public int NeedExp => lv >= MaxLv ? 0 : Tables.SurvExp(lv);
        public float Exp01 => lv >= MaxLv ? 1f : NeedExp > 0 ? Mathf.Clamp01(exp / (float)NeedExp) : 0f;

        public void AddExp(int n)
        {
            if (n <= 0 || lv >= MaxLv) return;
            exp += n;
            while (lv < MaxLv && exp >= NeedExp) { exp -= NeedExp; lv++; pending++; }
            if (lv >= MaxLv) exp = 0;
        }

        // =====================================================================
        // 버프 고르기 (3택1)
        // =====================================================================
        public readonly List<SurvBuffRow> offer = new();
        public int OfferLv => lv - pending + 1;   // 지금 고르는 레벨업이 몇 레벨짜리인지
        static bool CounterLv(int l) => l == 3 || l == 6 || l == 10;

        public bool Eligible(SurvBuffRow b, int charLv)
        {
            if (Lv(b.id) >= b.maxLv || charLv < b.minLv) return false;
            if (b.req.Length > 0 && Lv(b.req) < b.reqLv) return false;
            if (b.cat == "Bullet")
            {
                if (!types.Contains(b.type)) return false;
                // 분기 하나만 (다른 분기의 Tier 2 를 집었으면 이쪽은 안 나옴)
                if (b.tier >= 2) foreach (var o in Tables.SurvBuffs) if (o.cat == "Bullet" && o.type == b.type && o.tier == 2 && o.branch != b.branch && Has(o.id)) return false;
                return true;
            }
            if (b.cat == "Counter")
            {
                if (b.gimmick == con.gimmick) return true;
                return con.gimmick == "chaos" && gimmicks.Contains(b.gimmick);
            }
            return true;
        }

        bool AnyCounter { get { foreach (var id in order) if (Tables.SurvBuff(id).cat == "Counter") return true; return false; } }

        float Weight(SurvBuffRow b)
        {
            float w = b.weight;
            var bw = BaseWall.I;
            double r = bw && bw.maxHp > 0 ? bw.hp / bw.maxHp : 1;
            if (b.cat == "Base" && r <= 0.6) w *= 2f;
            if (b.id == "base_repair" && r > 0.9) w *= 0.25f;
            if (b.cat == "Bullet") { if (Lv(b.id) > 0) w *= 1.4f; if (b.tier == 2) w *= 1.5f; if (b.T3) w *= 3f; }
            return w;
        }

        SurvBuffRow Draw(Predicate<SurvBuffRow> ok)
        {
            float sum = 0;
            var pool = new List<SurvBuffRow>();
            foreach (var b in Tables.SurvBuffs) if (!offer.Contains(b) && Eligible(b, OfferLv) && ok(b)) { pool.Add(b); sum += Weight(b); }
            if (pool.Count == 0) return null;
            float x = Random.value * sum;
            foreach (var b in pool) { x -= Weight(b); if (x <= 0) return b; }
            return pool[pool.Count - 1];
        }

        /// <summary>카드 3장 뽑기: 탄종 · 공용/본진 · 파훼/궁극/자유 (Lv.3 · 6 · 10 은 파훼 확정 — 아직 하나도 없으면)</summary>
        public void RollOffer()
        {
            offer.Clear();
            void Add(SurvBuffRow b) { if (b != null) offer.Add(b); }
            bool mustCounter = CounterLv(OfferLv) && !AnyCounter;
            Add(Draw(b => b.cat == "Bullet" && !b.T3));
            Add(Draw(b => b.cat == "Uni" || b.cat == "Base"));
            if (mustCounter) Add(Draw(b => b.cat == "Counter"));
            else Add(Draw(b => b.T3) ?? Draw(b => b.cat == "Counter" ? Random.value < 0.6f : b.cat != "Bullet" || Random.value < 0.8f));
            while (offer.Count < 3) { var b = Draw(_ => true); if (b == null) break; offer.Add(b); }
            // 순서를 섞어 늘 같은 자리에 같은 종류가 나오지 않게
            for (int i = offer.Count - 1; i > 0; i--) { int j = Random.Range(0, i + 1); (offer[i], offer[j]) = (offer[j], offer[i]); }
        }

        public void Pick(SurvBuffRow b)
        {
            if (b == null) return;
            buffs[b.id] = Lv(b.id) + 1;
            order.Add(b.id);
            pending = Math.Max(0, pending - 1);
            offer.Clear();
            var bw = BaseWall.I;
            if (b.id == "base_repair" && bw) { repairs++; bw.RunSync(); bw.RunHeal(bw.maxHp * b.v1 / 100); }
            else if (b.id == "base_fortify" && bw) bw.RunSync();
            if (b.id == "c_heat" || b.id == "c_coat") { coldEnd = 0; }
        }
        int repairs;

        /// <summary>시험 · 자동 시뮬레이션: smart = 궁극 → 첫 파훼 → 진행 중 테크 → 화력, 아니면 아무거나</summary>
        public SurvBuffRow AutoChoice(bool smart)
        {
            if (offer.Count == 0) return null;
            if (!smart) return offer[Random.Range(0, offer.Count)];
            SurvBuffRow best = null; float bs = float.MinValue;
            var bw = BaseWall.I;
            double r = bw && bw.maxHp > 0 ? bw.hp / bw.maxHp : 1;
            foreach (var b in offer)
            {
                float s = b.T3 ? 100 : b.cat == "Counter" ? (Lv(b.id) == 0 ? (AnyCounter ? 62 : 90) : 45) : b.cat == "Bullet" ? (b.tier == 2 ? 66 : 50) + Lv(b.id) * 4
                        : b.id == "uni_atk" ? 60 : b.id == "uni_multi" ? 70 : b.id == "uni_spd" ? 58 : b.cat == "Uni" ? 48 : 20;
                if (b.cat == "Base" && r < 0.6) s += 45;
                if (b.id == "base_repair" && r < 0.45) s += 30;
                if (s > bs) { bs = s; best = b; }
            }
            return best;
        }

        // =====================================================================
        // 쏘기
        // =====================================================================
        static int TypeIdx(string type) => Array.IndexOf(Tables.Types, type);

        /// <summary>발사 간격 (한 판 공속 버프 · 한파). 상한 아래로 내려간 몫은 Shape 에서 공격력으로</summary>
        public float Interval(WeaponRow w, int slot)
        {
            double raw = Stats.RawInterval(w, slot) / SpdMul(w.type);
            return Math.Max(Stats.MinInterval, (float)raw);
        }
        double SpdMul(string type)
        {
            double m = 1 + V("uni_spd") / 100;
            if (type == "fast") m *= 1 + V("f_rate") / 100;
            m *= 1 + V2("c_heat") / 100;
            if (ColdNow) m *= Math.Max(0.2, 1 - P1("cold") / 100 * GP * (1 - V("c_heat") / 100));
            return m;
        }
        double ExtraOverflow(WeaponRow w, int slot)
        {
            double raw = Stats.RawInterval(w, slot) / SpdMul(w.type), min = Stats.MinInterval;
            return (raw < min ? min / raw : 1) / Stats.SpeedOverflow(w, slot);
        }

        public float RangeMul(string type)
        {
            double m = 1;
            if (G("fire") && !Has("c_scope")) m *= Math.Max(0.5, 1 - P2("fire") / 100 * GP);
            if (Has("c_scope")) m *= 1 + V("c_scope") / 100;
            if (type == "shotgun") m *= 1 + V2("g_knock") / 100;
            return (float)m;
        }

        public struct Shot { public int count, pierce; public float spread, splash, range, size, speed, thick; public double dmg; }

        /// <summary>한 번 쏠 때의 값 (발수 · 관통 · 범위 · 피해)</summary>
        public void Shape(WeaponRow w, int slot, ref Shot s)
        {
            string t = w.type;
            double d = s.dmg * (1 + V("uni_atk") / 100) * ExtraOverflow(w, slot);
            int extra = 0;
            if (Has("uni_multi")) { extra += N("uni_multi"); d *= V2("uni_multi") / 100; }
            switch (t)
            {
                case "single":
                    d *= 1 + V2("s_aim") / 100;
                    s.size *= 1 + (float)V("s_cal") / 100;
                    break;
                case "shotgun":
                    extra += N("g_mag"); d *= 1 + V2("g_mag") / 100;
                    break;
                case "fast":
                    if (Has("f_twin")) { extra += N("f_twin"); d *= V2("f_twin") / 100; }
                    if (Has("f_gat")) extra += 1;
                    if (Has("f_heat")) d *= 1 + Math.Min(V("f_heat"), 12 * heatT) / 100;
                    break;
                case "pierce":
                    s.pierce += N("p_drill"); s.speed *= 1 + (float)V2("p_drill") / 100;
                    if (Has("p_big")) { s.size *= 1 + (float)V("p_big") / 100; d *= 1 + V2("p_big") / 100; }
                    if (Has("p_dim")) { s.pierce = 999; s.range = 40f; d *= Over; }
                    break;
                case "laser":
                    s.thick *= 1 + (float)V("l_lens") / 100; d *= 1 + V2("l_lens") / 100;
                    break;
                case "missile":
                    if (Has("m_multi")) { extra += N("m_multi"); d *= V2("m_multi") / 100; }
                    s.splash *= 1 + (float)V("m_he") / 100; d *= 1 + V2("m_he") / 100;
                    break;
            }
            if (Has("c_pen") && t != "laser" && t != "missile") s.pierce += (int)V2("c_pen");
            if (Has("c_spread")) { s.splash *= 1 + (float)V2("c_spread") / 100; s.thick *= 1 + (float)V2("c_spread") / 100; }
            s.count += extra;
            if (extra > 0 && t != "laser") s.spread = Mathf.Max(s.spread, Mathf.Min(40f, 4f * (s.count - 1)));
            s.dmg = d;
        }

        readonly Dictionary<int, int> shotNo = new();
        /// <summary>그 카피바라가 몇 번째로 쏘는지 (1부터)</summary>
        public int NextShot(int slot) { shotNo.TryGetValue(slot, out var n); shotNo[slot] = ++n; return n; }

        /// <summary>날아가는 총알에 그 판의 성질을 붙임</summary>
        public void Tag(Bullet b, WeaponRow w, ref Shot s, int shot, double bm)
        {
            b.wtype = TypeIdx(w.type);
            if (s.size > 1.01f) { b.transform.localScale *= s.size; b.hitBonus += 0.16f * (s.size - 1f); }
            b.speed *= s.speed; b.life = s.range / Mathf.Max(0.5f, b.speed);
            int ric = Has("c_spread") ? N("c_spread") : 0; double ricMul = 0.8;
            switch (w.type)
            {
                case "single":
                    if (Has("s_storm")) { ric += N("s_storm"); ricMul = 1 + V2("s_storm") / 100 * Over; }
                    else if (Has("s_ric")) ric += N("s_ric");
                    break;
                case "fast":
                    if (Has("f_gat") && shot % 10 == 0) b.burst = 1.6f;
                    break;
                case "pierce":
                    b.pierceStep += V("p_spin") / 100;
                    if (Has("p_frag")) b.frag = V("p_frag") / 100;
                    if (Has("p_dim")) b.trail = true;
                    break;
                case "missile":
                    if (Has("m_nuke") && shot % 4 == 0) { b.nuke = true; b.dmg *= V("m_nuke") / 100 * Over; b.splash *= 2f; b.transform.localScale *= 1.8f; }
                    break;
            }
            if (ric > 0 && w.type != "missile") { b.ric = ric; b.ricMul = ricMul; }
        }

        /// <summary>쏜 뒤: 요새 충격포 · 드래곤 브레스 · 블레이드 샤워 · 가열</summary>
        public void AfterFire(Capy c, WeaponRow w, Vector2 m, Vector2 dir, ref Shot s, int shot, double bm)
        {
            if (w.type == "fast") heatT = Mathf.Min(20f, heatT + Interval(w, c.slot));
            if (w.type == "shotgun" && Has("g_fort") && shot % 5 == 0)
            {
                var bw = BaseWall.I;
                if (bw) shield = Math.Min(bw.maxHp * 0.3, shield + bw.maxHp * V("g_fort") / 100 * Over);
                float x = BaseWall.FrontX;
                foreach (var t in Target.All) if (t is Zombie z && z.Alive && !z.isBoss && z.Pos.x < x + 3.2f) z.Push(new Vector2(6.5f, 0));
                Fx.I?.Wave(new Vector2(x, Field.I.Home.y), 2.6f);
            }
            if (w.type == "shotgun" && Has("g_dragon"))
            {
                flame ??= new BulletRow { type = "flame", kind = "Normal", speed = 12, maxSpeed = 12, hitBonus = 0.2f, sprite = "Gen/fireball" };
                for (int i = -1; i <= 1; i++)
                {
                    var b = Bullet.Fire(flame, m, Rot(dir, i * 13f), s.dmg * V("g_dragon") / 100 * Over, 4, s.range, bm, -1);
                    b.wtype = TypeIdx("shotgun"); b.src = GameManager.SrcBullet; b.transform.localScale = Vector3.one * 0.55f;
                }
            }
            if (w.type == "pierce" && Has("p_blade") && shot % 3 == 0)
                for (int i = 0; i < 5; i++) Shard(m, Rot(dir, Random.Range(-34f, 34f)), s.dmg * V2("p_blade") / 100 * Over, bm, s.range, 4);
        }
        static BulletRow flame, shardSpec;

        void Shard(Vector2 p, Vector2 dir, double dmg, double bm, float range, int pierce)
        {
            shardSpec ??= new BulletRow { type = "shard", kind = "Pellet", speed = 17, maxSpeed = 17, hitBonus = 0.08f, sprite = "Bullet/bullet_basic" };
            var b = Bullet.Fire(shardSpec, p, dir, dmg, pierce, range, bm, 0);
            b.wtype = TypeIdx("pierce"); b.src = GameManager.SrcPierce;
        }

        /// <summary>관통탄이 좀비를 꿰뚫음: 위아래 파편</summary>
        public void Eject(Bullet b, Vector2 p, Vector2 dir)
        {
            for (int k = -1; k <= 1; k += 2) Shard(p, Rot(dir, k * 80f), b.dmg * b.frag, b.bossMul, 3.2f, 2);
        }

        /// <summary>레이저 한 줄 뒤: 프리즘 굴절 (첫 명중 자리에서 갈래)</summary>
        public void Refract(Vector2 from, Vector2 dir, float len, double dmg, float hitBonus, double bm, int grade)
        {
            bool solar = Has("l_solar");
            if (!solar && !Has("l_prism")) return;
            Target first = null; float bd = float.MaxValue;
            foreach (var t in Target.All)
            {
                if (!t.Alive) continue;
                Vector2 d = t.Center - from;
                float along = Vector2.Dot(d, dir);
                if (along < 0 || along > len || (d - dir * along).magnitude > t.radius + hitBonus) continue;
                if (along < bd) { bd = along; first = t; }
            }
            if (first == null) return;
            int n = solar ? N("l_solar") : N("l_prism");
            double mul = (solar ? V2("l_solar") * Over : V2("l_prism")) / 100;
            Vector2 p = from + dir * bd;
            for (int i = 0; i < n; i++)
            {
                float a = (i - (n - 1) * 0.5f) * (solar ? 34f : 28f) + (n % 2 == 1 && i == n / 2 ? 14f : 0f);
                var d2 = Rot(dir, a);
                Fx.I?.Beam(p, d2, 4.2f, grade, 0.6f);
                hitType = TypeIdx("laser");
                Bullet.LaserHit(p, d2, 4.2f, dmg * mul, hitBonus, bm);
                hitType = -1;
            }
        }

        /// <summary>미사일이 터짐: 자탄 · 불길 · 핵</summary>
        public void OnMissile(Bullet b, Vector2 c)
        {
            bool carpet = Has("m_carpet");
            if (carpet || Has("m_sub"))
            {
                int n = carpet ? N("m_carpet") : N("m_sub");
                double d = b.dmg * (carpet ? V2("m_carpet") * Over : V2("m_sub")) / 100;
                for (int i = 0; i < n; i++)
                {
                    var p = c + Random.insideUnitCircle * Mathf.Max(1f, b.splash);
                    Delay(0.08f + 0.05f * i, () => Splash(p, 0.95f, d, b.bossMul, carpet ? 0.6f : 0f));
                }
            }
            if (Has("m_track")) Zone(c, b.splash * 0.7f, b.dmg * V2("m_track") / 100, b.bossMul, 2f, false, new Color(1f, 0.5f, 0.2f, 0.5f));
            if (b.nuke) Zone(c, b.splash * 0.9f, b.dmg * 0.25, b.bossMul, 4f, true, new Color(1f, 0.35f, 0.15f, 0.6f));
        }

        // =====================================================================
        // 맞기
        // =====================================================================
        static bool Is(int type, string name) => type >= 0 && Tables.Types[type] == name;
        static bool Big(Zombie z) => z.isBoss || z.sm != null && (z.sm.elite || z.sm.leader);

        public double CritChance(int type)
        {
            double c = V("uni_crit") + V("c_holy");
            if (Is(type, "single")) c += V("s_aim");
            if (Is(type, "pierce") && Has("p_blade")) c = (c + Tactics.CritChance) * 2 - Tactics.CritChance + 10;
            return c;
        }
        /// <summary>치명타 피해 배율에 더하는 값 (1 = +100%)</summary>
        public double CritDmg(int type) => (V2("uni_crit") + (Is(type, "single") ? V2("s_cal") : 0)) / 100;

        /// <summary>맞기 전: 회피 · 방어막 · 기믹 · 버프 피해. 음수 = 빗나감 (피해 없음)</summary>
        public double Modify(Zombie z, double dmg, int src, bool crit)
        {
            var m = z.sm; if (m == null) return dmg;
            int type = hitType;
            bool bullet = src == GameManager.SrcBullet || src == GameManager.SrcPierce;
            if (bullet && G("dark") && !Has("c_holy") && !z.isBoss && Random.value * 100 < P1("dark") * GP)
            {
                if (Random.value < 0.25f) Fx.I?.Text(z.Center + Vector2.up * 0.5f, L.T("회피"), new Color(0.8f, 0.7f, 1f), 30, 0.5f);
                return -1;
            }
            if (m.shield > 0 && src != GameManager.SrcProc)
            {
                m.shield -= Math.Max(1, Has("c_emp") ? N("c_emp") : 1);
                if (m.shield > 0) return -1;
                m.shieldT = (float)P2("shock");
                if (m.bubble) m.bubble.enabled = false;
                Fx.I?.Spark(z.Center, true);
                if (Has("c_emp")) foreach (var t in Target.All) if (t is Zombie o && o.Alive && !o.isBoss && (o.Pos - z.Pos).sqrMagnitude < 4f) o.Stun((float)V2("c_emp"));
            }
            double d = second ? dmg * Tables.C("Surv_Aoe_Mul", 0.35) : dmg;
            if (Big(z)) d *= 1 + V("uni_boss") / 100;
            if (m.elite || m.leader) d *= 1 + V("c_snipe") / 100;
            if (z.isBoss && Has("c_reap")) d *= 1 + V2("c_reap") / 100;
            d *= (1 + V("c_purify") / 100) * (1 + V("c_ray") / 100);
            if (Big(z)) { if (Is(type, "single")) d *= 1 + V("s_weak") / 100; if (Is(type, "missile")) d *= 1 + V("m_track") / 100; }
            // 중장갑
            if (G("steel"))
            {
                double cut = (src == GameManager.SrcPierce || src == GameManager.SrcLaser ? P2("steel") : P1("steel")) / 100 * GP;
                if (Has("c_pen")) cut *= 1 - V("c_pen") / 100;
                if (Is(type, "pierce") && Has("p_big")) cut *= 0.5;
                d *= 1 - Math.Min(0.85, cut);
            }
            if (Has("c_break"))
            {
                d *= 1 + m.breakStack * 0.08;
                int max = (int)Math.Round(V("c_break") / 8);
                if (m.breakStack < max && src != GameManager.SrcProc) m.breakStack++;
            }
            if (m.weakEnd > Time.time) d *= 1 + V2("m_nuke") / 100;
            // 레이저 열선 집중
            if (Is(type, "laser") && Has("l_focus"))
            {
                if (Time.time - m.focusT > 1.2f) m.focus = 0;
                m.focusT = Time.time;
                d *= 1 + m.focus / 100;
                m.focus = Math.Min(V("l_focus"), m.focus + 10);
            }
            // 넉백
            double kb = 1;
            if (Is(type, "shotgun")) kb *= (1 + V("g_knock") / 100) * (1 + V("g_push") / 100);
            kb *= 1 + V2("c_purify") / 100;
            if (Has("c_field")) kb *= V("c_field");
            z.runKnock = (float)kb;
            return d;
        }

        /// <summary>맞은 뒤 (피해가 들어간 다음): 화상 · 감속 · 번개 · 처형 · 충격파</summary>
        public void AfterHit(Zombie z, double baseDmg, int src, bool crit, double bossMul)
        {
            var m = z.sm; if (m == null) return;
            int type = hitType;
            bool proc = src == GameManager.SrcProc;
            if (z.Alive && !proc)
            {
                if (G("cold") && Has("c_ray")) Burn(m, baseDmg * 0.3, 2f);
                if (Is(type, "shotgun"))
                {
                    if (Has("g_push")) z.Slow(SlowK(V2("g_push")), 2f);
                    if (Has("g_burn")) Burn(m, baseDmg * V("g_burn") / 100 / 3, 3f);
                    if (Has("g_dragon")) Burn(m, baseDmg * 0.2, 3f);
                }
                if (Is(type, "laser"))
                {
                    if (Has("l_scorch")) Burn(m, baseDmg * V("l_scorch") / 100 / 1.5, 1.5f);
                    if (Has("l_solar")) Burn(m, baseDmg * 0.35, 2f);
                }
                if (Has("c_cryo")) { z.Slow(SlowK(V("c_cryo")), 1.5f); if (m.dashed) { m.dashed = false; z.runMul = 1f; } }
                if (Has("c_block")) m.healBlockEnd = Time.time + 4f;
                // 처형
                if (!z.isBoss && !m.leader)
                {
                    double r = z.maxHp > 0 ? z.hp / z.maxHp : 1;
                    if (Has("c_reap") && r * 100 <= V("c_reap") || Is(type, "single") && Has("s_exec") && r * 100 <= V2("s_exec")) { Fx.I?.Spark(z.Center, true); z.Hit(z.hp + 1, z.Pos + Vector2.left, false); }
                }
            }
            if (proc) return;
            if (Is(type, "single") && crit && Has("s_exec")) Splash(z.Center, 1.5f, baseDmg * V("s_exec") / 100 * Over, bossMul, 0f, z);
            if (Is(type, "fast") && (Has("f_shock") || Has("f_tesla")) && Time.time >= boltCd && Random.value * 100 < V("f_shock"))
            {
                boltCd = Time.time + 0.06f;
                Bolts(z, baseDmg * V2("f_shock") / 100 * (Has("f_tesla") ? Over : 1), bossMul, Has("f_tesla") ? N("f_tesla") : 3, Has("f_tesla") ? (float)V2("f_tesla") : 0f);
            }
        }
        float boltCd;
        float SlowK(double pct) => Mathf.Clamp01((float)(G("cold") && !Has("c_ray") ? pct * 0.35 : pct) / 100f);
        static void Burn(SurvMark m, double dps, float time) { m.burnDps = Math.Max(m.burnEnd > Time.time ? m.burnDps : 0, dps); m.burnEnd = Math.Max(m.burnEnd, Time.time + time); }

        static readonly List<Zombie> buf = new();
        void Bolts(Zombie from, double dmg, double bm, int n, float stun)
        {
            buf.Clear();
            foreach (var t in Target.All) if (t is Zombie o && o != from && o.Alive && (o.Pos - from.Pos).sqrMagnitude < 9f) buf.Add(o);
            buf.Sort((a, b) => (a.Pos - from.Pos).sqrMagnitude.CompareTo((b.Pos - from.Pos).sqrMagnitude));
            var hit = buf.GetRange(0, Math.Min(n, buf.Count));
            Vector2 prev = from.Center;
            foreach (var o in hit)
            {
                Fx.I?.Bolt(prev, o.Center); prev = o.Center;
                if (stun > 0) o.Stun(stun);
                Proc(o, dmg, bm);
            }
        }

        /// <summary>번개 · 화상 · 폭발 피해 (다시 번개를 부르지 않음)</summary>
        static void Proc(Target t, double dmg, double bm)
        {
            if (!t || !t.Alive) return;
            int keep = hitType; bool ks = second; hitType = -1; second = false;
            GM.Damage(t, dmg, t.Pos + Vector2.left, bm, false, GameManager.SrcProc);
            hitType = keep; second = ks;
        }

        static readonly List<Target> sb = new();
        public void Splash(Vector2 c, float rad, double dmg, double bm, float stun = 0f, Zombie except = null)
        {
            Fx.I?.Boom(c, rad, -1, true);
            var hit = new List<Target>();
            foreach (var t in Target.All) if (t.Alive && t != except && (t.Center - c).magnitude <= rad + t.radius) hit.Add(t);
            foreach (var t in hit) { if (stun > 0 && t is Zombie z && !z.isBoss) z.Stun(stun); Proc(t, dmg, bm); }
        }

        // =====================================================================
        // 쓰러짐
        // =====================================================================
        public void Killed(Zombie z)
        {
            kills++;
            var m = z.sm; if (m == null) return;
            AddExp(m.exp);
            // 자폭
            if (G("fire") && z.Pos.x < BaseWall.FrontX + P3("fire") && BaseWall.I)
            {
                Fx.I?.Boom(z.Center, 1f, -1, true);
                BaseWall.I.RunDamage(BaseWall.I.maxHp * P1("fire") / 100 * GP * BaseTaken * (1 - V("c_fwall") / 100) * (Big(z) ? 2 : 1));
            }
            if (Has("c_fwall") && G("fire") && !z.isBoss) Blast(z, 1.5f, V2("c_fwall") / 100);
            if (Has("g_dragon") && m.burnEnd > Time.time) Blast(z, 1.5f, V2("g_dragon") / 100 * Over);
            if (Has("c_chain")) Blast(z, 1.6f, V("c_chain") / 100);
            if ((m.elite || m.leader) && Has("c_snipe"))
                foreach (var t in Target.All) if (t is Zombie o && o.Alive && !o.isBoss && (o.Pos - z.Pos).sqrMagnitude < 9f) { o.Push(new Vector2(5f, 0)); o.Slow(SlowK(50), 2f); }
            // 망령 분열
            if (G("dark") && !m.mini && !z.isBoss && !m.leader && !Has("c_chain") && GM.mode == GameManager.Mode.Survival)
            {
                int n = Math.Min((int)P2("dark"), Math.Max(0, Tables.Ci("Surv_Alive_Max") + 10 - GM.DungeonLeft));
                var gr = Tables.Zombie("ghost");
                for (int i = 0; i < n; i++)
                {
                    var p = z.Pos + new Vector2(Random.Range(0.1f, 0.6f), i % 2 == 0 ? 0.35f : -0.35f);
                    Delay(0.15f, () => { if (Cur == this && GM.mode == GameManager.Mode.Survival) GM.SpawnSurv(gr, p, z.maxHp * P3("dark") / Math.Max(0.1, gr.hpMul), 0.7f, 0, mini: true); });
                }
            }
        }
        float blastCd;
        void Blast(Zombie z, float rad, double pct)
        {
            if (Time.time < blastCd) return;
            blastCd = Time.time + 0.03f;
            var c = z.Center; double d = z.maxHp * pct;
            Delay(0.06f, () => Splash(c, rad, d, 1, 0f, z));
        }

        // =====================================================================
        // 본진
        // =====================================================================
        public double BaseHpMul => (1 + V("base_fortify") / 100) * (1 + 0.10 * repairs);
        public double BaseTaken => (1 - V2("base_fortify") / 100) * (1 - V("c_rod") / 100);
        double PoisonTaken => 1 - V("c_coat") / 100;

        /// <summary>좀비가 본진을 때림 → 실제 피해</summary>
        public double OnBaseHit(Zombie z, double dmg)
        {
            double d = dmg * Tables.C("Surv_Siege", 0.35) * st.siege * BaseTaken;
            if (G("shock")) d *= 1 + P3("shock") / 100 * GP;
            if (G("sub_siege")) d *= 1 + P1("sub_siege") / 100;
            if (z && z.sm != null) { if (z.sm.elite) d *= 1.6; if (z.sm.leader) d *= 3; if (z.sm.aura && G("swarm")) d *= 1.5; }
            if (G("poison")) poisonEnd = Time.time + (float)P2("poison");
            if (z && z.Alive && Has("base_thorns"))
            {
                z.SlowAttack((float)V2("base_thorns") / 100f, 2f);
                Proc(z, Math.Min(z.maxHp * V("base_thorns") / 100 * (Big(z) ? 0.25 : 1), z.maxHp), 1);
            }
            if (Has("c_rod") && Time.time >= rodCd)
            {
                rodCd = Time.time + 0.8f;
                int n = 0;
                double dm = Stats.SquadCombatDps() * V2("c_rod") / 100;
                foreach (var t in Target.All.ToArray()) { if (!(t is Zombie o) || !o.Alive || Random.value < 0.5f) continue; Fx.I?.Bolt(o.Center + new Vector2(-0.4f, 2.6f), o.Center); Proc(o, dm, 1); if (++n >= 5) break; }
            }
            return d;
        }
        /// <summary>보호막이 먼저 막음</summary>
        public double Absorb(double d) { if (shield <= 0) return d; double a = Math.Min(shield, d); shield -= a; return d - a; }

        void Pulse()
        {
            float tm = (float)V("base_pulse");
            foreach (var t in Target.All) if (t is Zombie z && z.Alive) { if (!z.isBoss) z.Push(new Vector2(8f, 0)); z.Freeze(z.isBoss ? 0.3f : 0.95f, tm); if (!z.isBoss) z.Stun(tm); }
            Fx.I?.Wave(new Vector2(BaseWall.FrontX, Field.I.Home.y), 8f);
            HUD.I?.Banner(L.T("위기 충격 방벽!"), new Color(0.6f, 0.9f, 1f));
        }

        // =====================================================================
        // 좀비 상태 (0.25초마다): 화상 · 재생 · 방어막 · 질주 · 오라 · 감속 지대
        // =====================================================================
        static readonly List<Zombie> zs = new();
        void MarkTick(float dt)
        {
            if (heatT > 0) heatT = Mathf.Max(0, heatT - dt * 0.5f);
            zs.Clear();
            foreach (var t in Target.All) if (t is Zombie z && z.Alive && z.sm != null) zs.Add(z);
            bool auraOn = G("swarm") || G("sub_aura");
            float aR = (float)(G("swarm") ? P3("swarm") : P2("sub_aura")), aK = (float)(G("swarm") ? P2("swarm") * GP : P1("sub_aura")) / 100f;
            float wallX = BaseWall.FrontX;
            foreach (var z in zs)
            {
                if (!z.Alive) continue;
                var m = z.sm;
                if (m.burnEnd > Time.time && m.burnDps > 0) Proc(z, m.burnDps * dt, 1);
                if (!z.Alive) continue;
                if (G("regen") && z.hp < z.maxHp)
                {
                    double k = P1("regen") / 100 * GP * (z.isBoss ? 0.4 : 1);
                    if (m.healBlockEnd > Time.time) k *= 1 - V("c_block") / 100;
                    z.Heal(z.maxHp * k * dt);
                }
                if (G("shock") && !m.mini)
                {
                    if (m.shield <= 0) { m.shieldT -= dt; if (m.shieldT <= 0) GiveShield(z); }
                }
                else if (m.shield > 0) { m.shield = 0; if (m.bubble) m.bubble.enabled = false; }
                // 이동 배율
                float mul = 1f;
                if (G("wind") && !z.isBoss)
                {
                    mul *= 1f + (float)(P1("wind") / 100 * GP);
                    if (!m.dashed && z.hp < z.maxHp * 0.5 && !Has("c_cryo")) { m.dashed = true; }
                    if (m.dashed) mul *= (float)P2("wind");
                }
                m.aura = false;
                if (auraOn && !m.elite && !m.leader && !z.isBoss)
                    foreach (var e in zs) if (e.Alive && (e.sm.elite || e.sm.leader) && (e.Pos - z.Pos).sqrMagnitude < aR * aR) { m.aura = true; break; }
                if (m.aura) mul *= 1f + aK;
                if (Has("c_field") && z.Pos.x < wallX + 1.8f && !z.isBoss) mul *= 0.5f;
                z.runMul = mul;
            }
            zs.Clear();
        }

        public void GiveShield(Zombie z)
        {
            var m = z.sm;
            m.shield = Math.Max(1, (int)Math.Round(P1("shock") * GP * (z.isBoss ? 2.5 : m.leader || m.elite ? 1.8 : 1)));
            if (!m.bubble)
            {
                var g = new GameObject("Bubble");
                g.transform.SetParent(z.transform, false);
                g.transform.localPosition = new Vector3(0, z.height * 0.5f, 0);
                g.transform.localScale = new Vector3(z.radius * 3.6f, z.height * 1.35f, 1);
                m.bubble = g.AddComponent<SpriteRenderer>();
                m.bubble.sprite = Art.Ring; m.bubble.color = new Color(0.55f, 0.85f, 1f, 0.85f); m.bubble.sortingOrder = 19000;
            }
            m.bubble.enabled = true;
        }

        // =====================================================================
        // 환영 · 궤도포 · 장판 · 늦은 일
        // =====================================================================
        void GhostTick()
        {
            if (!Has("uni_ghost")) return;
            var lead = Squad.I ? Squad.I.Leader : null;
            if (!lead || lead.weapon == null) return;
            if (!ghost)
            {
                ghost = Capy.Make(-2, Squad.I.transform);
                ghost.name = "SurvGhost";
                ghost.SetWeapon(lead.weaponCode);
                ghost.MakeGhost(V("uni_ghost") / 100);
                Fx.I?.Boom(lead.transform.position + Vector3.up * 0.5f, 0.6f, -1, true);
            }
            ghost.dmgMul = V("uni_ghost") / 100;
            ghost.transform.position = (Vector2)lead.transform.position + new Vector2(0.85f, 0.15f);
        }
        public bool GhostOn => ghost;

        void OrbitTick(float dt)
        {
            if (!Has("l_orbit")) return;
            orbitT += dt;
            if (orbitT < V("l_orbit")) return;
            Zombie best = null;
            foreach (var t in Target.All) if (t is Zombie z && z.Alive && z.Pos.x < Field.I.ViewHalfW && (best == null || z.hp > best.hp)) best = z;
            if (best == null) return;
            orbitT = 0;
            var c = best.Center;
            Fx.I?.Beam(c + new Vector2(0, 9f), Vector2.down, 9f, 6, 4f);
            Fx.I?.Wave(c, 1.4f);
            Splash(c, 1.3f, Stats.SquadCombatDps() * V2("l_orbit") / 100 * (1 + V("uni_atk") / 100) * (1 + V2("l_lens") / 100) * Over, Stats.BossMul());
        }

        class ZoneFx { public Vector2 p; public float r, until, next; public double dmg, bm; public bool weak; public SpriteRenderer sr; }
        readonly List<ZoneFx> zones = new();
        /// <summary>장판: 초당 dmg 피해 (weak = 방어력 감소)</summary>
        public void Zone(Vector2 p, float r, double dps, double bm, float time, bool weak, Color c)
        {
            if (zones.Count > 24) return;
            var go = new GameObject("SurvZone");
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = Art.Glow; sr.color = c; sr.sortingOrder = -25000;
            go.transform.position = p;
            go.transform.localScale = new Vector3(r * 2.6f, r * 1.9f, 1);
            zones.Add(new ZoneFx { p = p, r = r, until = Time.time + time, dmg = dps, bm = bm, weak = weak, sr = sr });
        }
        void ZoneTick(float dt)
        {
            for (int i = zones.Count - 1; i >= 0; i--)
            {
                var z = zones[i];
                if (Time.time >= z.until) { if (z.sr) UnityEngine.Object.Destroy(z.sr.gameObject); zones.RemoveAt(i); continue; }
                if (Time.time < z.next) continue;
                z.next = Time.time + 0.25f;
                sb.Clear();
                foreach (var t in Target.All) if (t.Alive && (t.Pos - z.p).magnitude <= z.r + t.radius * 0.5f) sb.Add(t);
                foreach (var t in sb.ToArray()) { if (z.weak && t is Zombie o && o.sm != null) o.sm.weakEnd = Time.time + 0.5f; Proc(t, z.dmg * 0.25, z.bm); }
            }
        }
        /// <summary>차원 뚫기 드릴: 지나간 자리에 회전 피해</summary>
        public void Trail(Bullet b)
        {
            if (Time.time < b.trailT) return;
            b.trailT = Time.time + 0.16f;
            Zone(b.transform.position, 0.7f, b.dmg * V("p_dim") / 100, b.bossMul, (float)V2("p_dim"), false, new Color(0.7f, 0.6f, 1f, 0.45f));
        }

        readonly List<(float at, Action a)> delays = new();
        void Delay(float s, Action a) => delays.Add((Time.time + s, a));
        void DelayTick(float dt)
        {
            for (int i = 0; i < delays.Count;)
            {
                if (Time.time < delays[i].at) { i++; continue; }
                var a = delays[i].a;
                delays.RemoveAt(i);
                a();
            }
        }

        static Vector2 Rot(Vector2 v, float deg) { float r = deg * Mathf.Deg2Rad, c = Mathf.Cos(r), s = Mathf.Sin(r); return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c); }
    }
}

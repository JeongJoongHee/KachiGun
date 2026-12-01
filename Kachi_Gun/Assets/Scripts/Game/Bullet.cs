using System.Collections.Generic;
using UnityEngine;

namespace KachiGun
{
    /// <summary>날아가는 총알 (단발·속사·산탄·관통 드릴·미사일). 레이저는 즉시 판정(LaserHit)</summary>
    public class Bullet : MonoBehaviour
    {
        public enum Kind { Normal, Small, Pellet, Drill, Missile }
        static readonly Stack<Bullet> pool = new();

        public Kind kind;
        public double dmg;
        public int pierceLeft;
        public float life, speed, splash, maxSpeed, accel, turn, hitBonus;
        public double bossMul = 1;          // 보스 피해 배율 (쏜 카피바라의 보급품·슬롯 강화)
        public int grade;                   // 총알 등급 (오오라·폭발 색)
        public int src;                     // 11-20 피해 종류 (GameManager.Src*)
        public double pierceStep;           // 11-20 관통 일섬: 꿰뚫을 때마다 피해 + 이 몫
        int hits;
        // 12-01 생존의 던전 (SurvivalRun.Tag): 탄종 번호 · 도탄 · 파편 · 폭발탄 · 지나간 자리 · 핵
        public int wtype = -1, ric;
        int ricHits;
        public double ricMul = 1, frag;
        public float burst, trailT;
        public bool trail, nuke;
        SpriteRenderer auraOut, auraIn;     // 11-04 요청_02: A 등급부터 일반탄 네온 오오라 (등급 색)
        float auraT;
        public Target homing;
        Vector2 dir;
        SpriteRenderer sr;
        readonly HashSet<Target> hitSet = new();
        static readonly List<Target> hitBuf = new();   // 11-08: 레이저·폭발 판정용 (쏠 때마다 배열을 새로 만들었음)

        public static Kind KindOf(string bulletKind) => bulletKind switch
        {
            "Small" => Kind.Small, "Pellet" => Kind.Pellet, "Drill" => Kind.Drill, "Missile" => Kind.Missile, _ => Kind.Normal
        };

        /// <summary>spec = Bullet_Spec 줄 (속도·가속·유도·판정 크기·그림). range = 날아가는 거리</summary>
        public static Bullet Fire(BulletRow spec, Vector2 pos, Vector2 dir, double dmg, int pierce, float range, double bossMul = 1, int grade = 0)
        {
            Bullet b = pool.Count > 0 ? pool.Pop() : null;
            if (b == null)
            {
                var go = new GameObject("Bullet");
                b = go.AddComponent<Bullet>();
                b.sr = go.AddComponent<SpriteRenderer>();
            }
            b.gameObject.SetActive(true);
            var k = KindOf(spec.kind);
            b.kind = k; b.grade = grade; b.dmg = dmg; b.pierceLeft = pierce; b.dir = dir.normalized; b.homing = null; b.splash = 0; b.bossMul = bossMul;
            b.wtype = -1; b.ric = 0; b.ricMul = 1; b.frag = 0; b.burst = 0; b.trail = false; b.nuke = false; b.trailT = 0; b.ricHits = 0;
            b.src = k == Kind.Drill ? GameManager.SrcPierce : k == Kind.Missile ? GameManager.SrcMissile : GameManager.SrcBullet; b.pierceStep = 0; b.hits = 0;   // 11-20 검증 C-1: 미사일 = SrcMissile (번개 · 빙결이 걸림)
            b.speed = Mathf.Max(0.5f, spec.speed); b.maxSpeed = Mathf.Max(b.speed, spec.maxSpeed); b.accel = spec.accel; b.turn = spec.turn; b.hitBonus = spec.hitBonus;
            string path = string.IsNullOrEmpty(spec.sprite) ? "Bullet/bullet_basic" : spec.sprite;
            b.hitSet.Clear();
            b.transform.position = pos;
            switch (k)
            {
                case Kind.Pellet: b.sr.sprite = Art.Get(path, 190f); break;
                case Kind.Drill: b.sr.sprite = Art.Get(path, 220f); break;
                case Kind.Missile: b.sr.sprite = Art.Get(path, 260f, new Vector2(0.75f, 0.5f)); break;
                case Kind.Small: b.sr.sprite = Art.Get(path, 300f, new Vector2(0.85f, 0.5f)); break;
                default: b.sr.sprite = Art.Get(path, 230f, new Vector2(0.85f, 0.5f)); break;
            }
            b.life = range / b.speed;
            b.sr.sortingOrder = 20000;
            b.transform.localScale = Vector3.one * (k == Kind.Drill ? 0.8f : 1f);   // 11-04 요청_02: 관통탄 크기 0.8배 (맞는 판정은 그대로)
            b.SetAura(k != Kind.Missile && grade >= AuraGrade);
            b.Face();
            return b;
        }

        /// <summary>네온 오오라가 붙는 등급 (A = 3)</summary>
        public const int AuraGrade = 3;

        /// <summary>총알 그림 뒤에 등급 색 빛 두 겹 (바깥 넓게 흐리게 · 안쪽 진하게) — 총알 방향으로 길쭉하게</summary>
        void SetAura(bool on)
        {
            if (!on) { if (auraOut) { auraOut.enabled = false; auraIn.enabled = false; } return; }
            if (!auraOut)
            {
                auraOut = NewGlow("AuraOut", 19998);
                auraIn = NewGlow("AuraIn", 19999);
            }
            var c = Tables.GradeColor(grade);
            Vector2 size = sr.sprite ? (Vector2)sr.sprite.bounds.size : new Vector2(0.3f, 0.15f);
            float big = 1f + Mathf.Clamp(grade - AuraGrade, 0, 6) * 0.08f;   // 등급이 높을수록 조금 더 크게
            auraOut.transform.localScale = new Vector3(size.x * 2.2f + 0.25f, size.y * 3.2f + 0.25f, 1) * big;
            auraIn.transform.localScale = new Vector3(size.x * 1.5f + 0.08f, size.y * 1.9f + 0.08f, 1) * big;
            auraOut.transform.localPosition = auraIn.transform.localPosition = new Vector3(size.x * (0.5f - sr.sprite.pivot.x / sr.sprite.rect.width), 0, 0);
            auraOut.color = new Color(c.r, c.g, c.b, 0.55f);
            auraIn.color = Color.Lerp(c, Color.white, 0.35f) * new Color(1, 1, 1, 0.9f);
            auraOut.enabled = auraIn.enabled = true;
            auraT = Random.value * 6f;
        }

        SpriteRenderer NewGlow(string n, int order)
        {
            var go = new GameObject(n);
            go.transform.SetParent(transform, false);
            var g = go.AddComponent<SpriteRenderer>();
            g.sprite = Art.Glow;
            g.sortingOrder = order;
            return g;
        }

        void Face() => transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);

        void Update()
        {
            float dt = Time.deltaTime;
            life -= dt;
            if (auraOut && auraOut.enabled) { auraT += dt * 14f; var c = auraOut.color; c.a = 0.45f + 0.15f * Mathf.Sin(auraT); auraOut.color = c; }   // 네온 일렁임
            if (life <= 0) { if (kind == Kind.Missile) Explode(); Recycle(); return; }

            if (kind == Kind.Missile && homing != null && homing.Alive)
            {
                Vector2 want = (homing.Center - (Vector2)transform.position).normalized;
                dir = Vector3.RotateTowards(dir, want, dt * turn, 0).normalized;
                Face();
                speed = Mathf.Min(speed + dt * accel, maxSpeed);
            }

            Vector2 p0 = transform.position;
            Vector2 p1 = p0 + dir * speed * dt;
            transform.position = p1;
            if (trail && SurvivalRun.Cur != null) SurvivalRun.Cur.Trail(this);

            // 맞았는지: 선분과 대상 원
            foreach (var t in Target.All)
            {
                if (!t.Alive || hitSet.Contains(t)) continue;
                if (DistToSeg(t.Center, p0, p1) > t.radius + hitBonus &&
                    DistToSeg(t.Pos + Vector2.up * 0.25f, p0, p1) > t.radius) continue;
                if (kind == Kind.Missile) { Explode(); Recycle(); return; }
                hitSet.Add(t);
                SurvivalRun.hitType = wtype;
                SurvivalRun.second = hits > 0 && ricHits < hits;   // 꿰뚫은 뒤 (도탄은 빼고)
                GameManager.I.Damage(t, dmg * (1 + pierceStep * hits), p0, bossMul, true, src);
                SurvivalRun.hitType = -1; SurvivalRun.second = false;
                hits++;
                Fx.I?.Spark(p1, kind == Kind.Drill);
                var run = SurvivalRun.Cur;
                if (run != null && wtype >= 0)
                {
                    if (frag > 0) run.Eject(this, p1, dir);
                    if (burst > 0) run.Splash(p1, burst, dmg * 1.5, bossMul, 0f, t as Zombie);
                    if (ric > 0 && Bounce()) { dmg *= ricMul; ric--; ricHits = hits; continue; }   // 도탄: 관통을 쓰지 않고 다음 적에게
                }
                pierceLeft--;
                if (pierceLeft <= 0) { Recycle(); return; }
            }
        }

        /// <summary>12-01 도탄: 아직 안 맞은 가장 가까운 적 쪽으로 꺾음 (없으면 false)</summary>
        bool Bounce()
        {
            Target best = null; float bd = 4.5f * 4.5f;
            Vector2 p = transform.position;
            foreach (var t in Target.All)
            {
                if (!t.Alive || hitSet.Contains(t)) continue;
                float d = (t.Center - p).sqrMagnitude;
                if (d < bd) { bd = d; best = t; }
            }
            if (best == null) return false;
            dir = (best.Center - p).normalized;
            life = Mathf.Max(life, 5f / Mathf.Max(1f, speed));
            Face();
            return true;
        }

        void Explode()
        {
            Vector2 c = transform.position;
            Fx.I?.Boom(c, splash, grade);
            var run = SurvivalRun.Cur;
            SurvivalRun.hitType = wtype;
            var hb = run != null ? new List<Target>(Target.All) : hitBuf;   // 생존: 연쇄 폭발 안에서 또 터질 수 있어 따로
            if (run == null) { hitBuf.Clear(); hitBuf.AddRange(Target.All); }
            Target main = null;   // 생존: 직접 맞은 하나만 피해 그대로, 나머지는 Surv_Aoe_Mul
            if (run != null) { float bd = float.MaxValue; foreach (var t in hb) { if (!t.Alive) continue; float d = (t.Center - c).sqrMagnitude; if (d < bd) { bd = d; main = t; } } }
            foreach (var t in hb)
                if (t.Alive && (t.Center - c).magnitude <= splash + t.radius)
                {
                    SurvivalRun.second = run != null && t != main;
                        GameManager.I.Damage(t, dmg, c, bossMul, false, src);   // 11-04 요청_02: 미사일은 넉백 없음 · 11-20 피해 종류 = 쏜 쪽이 정함 (화염구 = SrcProc)
                    SurvivalRun.second = false;
                }
            SurvivalRun.hitType = -1;
            if (run != null && wtype >= 0) run.OnMissile(this, c);
        }

        void Recycle()
        {
            gameObject.SetActive(false);
            homing = null;
            pool.Push(this);
        }

        public static void LaserHit(Vector2 from, Vector2 dir, float len, double dmg, float hitBonus = 0.25f, double bossMul = 1)
        {
            Vector2 to = from + dir.normalized * len;
            hitBuf.Clear(); hitBuf.AddRange(Target.All);
            Target main = null;
            if (SurvivalRun.Cur != null)
            {
                float bd = float.MaxValue;
                foreach (var t in hitBuf) { if (!t.Alive || DistToSeg(t.Center, from, to) > t.radius + hitBonus) continue; float d = (t.Center - from).sqrMagnitude; if (d < bd) { bd = d; main = t; } }
            }
            foreach (var t in SurvivalRun.Cur != null ? new List<Target>(hitBuf) : hitBuf)
                if (t.Alive && DistToSeg(t.Center, from, to) <= t.radius + hitBonus)
                {
                    SurvivalRun.second = SurvivalRun.Cur != null && t != main;
                    GameManager.I.Damage(t, dmg, from, bossMul, true, GameManager.SrcLaser);
                    SurvivalRun.second = false;
                }
        }

        public static void ClearAll()
        {
            foreach (var b in FindObjectsByType<Bullet>(FindObjectsSortMode.None))
                if (b.gameObject.activeSelf) b.Recycle();
        }

        static float DistToSeg(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float t = ab.sqrMagnitude < 1e-6f ? 0 : Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            return (p - (a + ab * t)).magnitude;
        }
    }
}

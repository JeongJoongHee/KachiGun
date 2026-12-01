using System.Collections.Generic;
using UnityEngine;

namespace KachiGun
{
    /// <summary>
    /// 11-20 본진 시스템 (업데이트/2차 업데이트/본진 시스템.docx): 카피바라 앞줄에 나무 덩굴 울타리(배리어) · 본진 체력.
    ///   좀비(보스 제외)가 울타리까지 오면 멈춰서 Base_Hit_Gap 초마다 때림 → 본진 체력이 줄어듦 (한 대 = Base_Hit_Dmg x 좀비 체력 배율)
    ///   본진 체력이 0 → 스테이지 실패: 마지막으로 깬 스테이지로 물러나 반복 사냥 (GameManager.BaseBroken) · 던전이면 그 판 실패
    ///   Base_Regen_Delay 초 동안 안 맞으면 초마다 Base_Regen_Pct % 씩 차오름 · 스테이지가 바뀌면 가득
    ///   단단한 방패(유물) = 체력 + % · 얼음 수정(유물) = 때린 좀비를 확률로 Crystal_Time 초 동안 공격 속도 감소
    /// 그림: Art/Gen/barrier.png (tools/update2_icons.py) 를 흙 띠 높이만큼 세로로 쌓음 · 체력 막대는 울타리 위
    /// Config Base_On 0 = 예전 (좀비가 분대 앞에서 멈춰 꿈틀대기만)
    /// </summary>
    public class BaseWall : MonoBehaviour
    {
        public static BaseWall I;
        public static bool On => Tables.C("Base_On", 1) >= 0.5;
        public double hp, maxHp;
        float lastHitT = -99f, shakeT;
        readonly List<SpriteRenderer> segs = new();
        readonly List<float> segX = new();
        readonly List<SpriteRenderer> wheels = new();
        float lastScroll, wheelAngle;
        /// <summary>시험용: 바퀴 수 · 지금 돈 각도</summary>
        public int WheelCount => wheels.Count;
        public float WheelAngle => wheelAngle;

        /// <summary>땅이 흐른 만큼(분대가 걸어간 만큼) 바퀴를 굴림 — 오른쪽으로 가니 시계 방향</summary>
        void RollWheels()
        {
            if (Field.I == null) return;
            float d = Field.I.ScrollTotal - lastScroll;
            lastScroll = Field.I.ScrollTotal;
            if (wheels.Count == 0 || Mathf.Abs(d) < 1e-5f) return;
            float r = Mathf.Max(0.05f, (float)Tables.C("Base_Wheel", 0.62) * 0.5f);
            wheelAngle -= d / r * Mathf.Rad2Deg;
            foreach (var w in wheels) if (w) w.transform.localRotation = Quaternion.Euler(0, 0, wheelAngle);
        }
        HpBar bar;
        Transform root;
        bool shown;
        public int hits;   // 시험용: 맞은 수

        public static BaseWall Ensure()
        {
            if (!I) { var go = new GameObject("BaseWall"); I = go.AddComponent<BaseWall>(); }
            return I;
        }

        void Awake() { I = this; }

        /// <summary>최대 체력 = Base_Hp x (1 + 단단한 방패 %)</summary>
        public static double MaxHp => Tables.C("Base_Hp", 100) * (1 + (Tactics.ShieldPct + Stats.SurvBase) / 100) * (SurvivalRun.Cur != null ? SurvivalRun.Cur.BaseHpMul : 1);   // 12-01 생존의 던전 영구 본진 체력 · 한 판 요새
        public void Refill() { maxHp = MaxHp; hp = maxHp; lastHitT = -99f; UpdateBar(); }

        /// <summary>울타리 앞면 x (분대 맨 앞 카피바라 + Base_Gap)</summary>
        public static float FrontX
        {
            get
            {
                var sq = Squad.I;
                float front = Field.I ? Field.I.Home.x : 0f;
                if (sq != null && sq.cats.Count > 0) { front = float.MinValue; foreach (var c in sq.cats) front = Mathf.Max(front, c.transform.position.x); }
                return front + (float)Tables.C("Base_Gap", 1.0);
            }
        }

        /// <summary>지금 울타리가 있는 판인지 (광산 · 이동 연출 · 꺼짐 = 없음)</summary>
        public static bool Active => Visible && !GameManager.I.traveling;
        /// <summary>울타리가 보이는 판 (광산 · 꺼짐 = 없음) — 11-20 수정_01: 다음 맵으로 달려갈 때도 보이며 바퀴로 굴러감</summary>
        public static bool Visible
        {
            get
            {
                var gm = GameManager.I;
                // 11-20 의견 "보스전 · 친구 던전 · 차원 균열엔 본진 없어야": 스테이지 · 도전만
                return On && gm != null && (gm.mode == GameManager.Mode.Stage || gm.mode == GameManager.Mode.Challenge || gm.mode == GameManager.Mode.Survival) && Field.I != null;
            }
        }

        /// <summary>좀비 한 대 (보스는 안 때림). false = 맞을 수 없음</summary>
        public bool Hit(Zombie z, double dmg)
        {
            if (!Active || hp <= 0) return false;
            hits++;
            if (GameManager.Demo || GameManager.HoldFire || Invincible) return true;   // 시험 촬영 · 사격 멈춤 중엔 체력이 안 줆
            if (FarmSafe) return true;   // 결함_01: 반복 사냥 중엔 무적
            var run = SurvivalRun.Cur;
            if (run != null) { dmg = run.Absorb(run.OnBaseHit(z, dmg)); if (hp <= 0) return true; }   // 12-01 생존의 던전 (가시 반격 중에 무너졌을 수도)
            hp -= dmg;
            lastHitT = Time.time;
            shakeT = 0.18f;
            UpdateBar();
            if (hp <= 0)
            {
                hp = 0;
                GameManager.I.BaseBroken();
            }
            return true;
        }
        /// <summary>12-01 생존의 던전: 좀비 주먹이 아닌 피해 (독 · 안개 · 자폭 · 보스 충격파)</summary>
        public void RunDamage(double d)
        {
            if (!Active || hp <= 0 || d <= 0 || Invincible || GameManager.Demo || GameManager.HoldFire) return;
            var run = SurvivalRun.Cur;
            if (run != null) d = run.Absorb(d);
            hp -= d;
            lastHitT = Time.time;
            UpdateBar();
            if (hp <= 0) { hp = 0; GameManager.I.BaseBroken(); }
        }
        public void RunHeal(double d) { if (hp <= 0 || d <= 0) return; hp = System.Math.Min(maxHp, hp + d); UpdateBar(); }
        /// <summary>최대 체력이 바뀜 (비율 그대로)</summary>
        public void RunSync() { double m = MaxHp; if (maxHp > 0 && System.Math.Abs(m - maxHp) > 1e-6) { hp = hp / maxHp * m; maxHp = m; UpdateBar(); } }
        public double Ratio => maxHp > 0 ? hp / maxHp : 1;
        /// <summary>시험용: 체력이 줄지 않음</summary>
        public static bool Invincible;
        /// <summary>결함_01 (11-20 사용자 "스테이지를 못 깨서 이전 스테이지로 넘어가면 본진은 무적 · 그 지역에서만 파밍"):
        ///   스테이지 반복 사냥(본진 붕괴로 물러남 · 보스 실패) 중엔 본진이 안 무너짐 — 전엔 또 무너져 계속 뒤로 밀렸음.
        ///   [다음 스테이지 도전] · [보스 도전] 을 누르면 다시 체력이 닮</summary>
        public static bool FarmSafe => GameManager.I != null && GameManager.I.mode == GameManager.Mode.Stage && GameManager.I.BossFarm && !GameManager.I.bossPhase;

        void Update()
        {
            bool vis = Visible;
            if (vis != shown) Show(vis);
            if (!vis) return;
            RollWheels();
            float dt = Time.deltaTime;
            if (maxHp <= 0) Refill();
            double m = MaxHp;
            if (System.Math.Abs(m - maxHp) > 1e-6) { hp = hp / maxHp * m; maxHp = m; UpdateBar(); }   // 방패를 끼고 빼면 비율 그대로
            // 안 맞은 지 Base_Regen_Delay 초 → 초마다 Base_Regen_Pct %
            if (hp < maxHp && Time.time - lastHitT > Tables.C("Base_Regen_Delay", 3))
            {
                hp = System.Math.Min(maxHp, hp + maxHp * Tables.C("Base_Regen_Pct", 2) / 100 * dt);
                UpdateBar();
            }
            Place(dt);
        }

        void Show(bool on)
        {
            shown = on;
            if (on && root == null) Build();
            if (root) root.gameObject.SetActive(on);
            if (on) Place(0);
        }

        void Build()
        {
            root = new GameObject("Wall").transform;
            root.SetParent(transform, false);
            var sp = Art.Get("Gen/barrier", 190f, new Vector2(0.5f, 0.06f));
            float top = Field.I.RoadTop + 0.55f, bottom = Field.I.RoadBottom - 0.35f;
            float step = Mathf.Max(0.3f, (float)Tables.C("Base_Seg_Step", 0.62));
            int n = Mathf.Max(2, Mathf.CeilToInt((top - bottom) / step) + 1);
            for (int i = 0; i < n; i++)
            {
                var g = new GameObject("Seg" + i);
                g.transform.SetParent(root, false);
                var s = g.AddComponent<SpriteRenderer>();
                s.sprite = sp;
                s.flipX = i % 2 == 1;
                float y = top - i * step;
                float x = Mathf.Sin(i * 1.7f) * 0.07f;
                g.transform.localPosition = new Vector3(x, y, 0);
                segs.Add(s); segX.Add(x);
            }
            // 11-20 수정_01 "울타리가 그냥 이동하는 게 어색 → 양쪽(위 · 아래 끝)에 바퀴를 달아 굴러가며 이동"
            float wd = (float)Tables.C("Base_Wheel", 0.62);
            if (wd > 0.05f)
            {
                var ws = Art.Get("Gen/wheel", 128f / wd);
                foreach (float wy in new[] { top, top - (n - 1) * step })
                {
                    var g = new GameObject("Wheel");
                    g.transform.SetParent(root, false);
                    g.transform.localPosition = new Vector3(0f, wy + wd * 0.18f, 0);   // 11-20 의견 "바퀴는 울타리 양쪽을 다 감싸게 크게": 가운데에
                    var sr = g.AddComponent<SpriteRenderer>();
                    sr.sprite = ws;
                    wheels.Add(sr);
                }
            }
            lastScroll = Field.I.ScrollTotal;
            bar = HpBar.Make(root, top + 1.25f, 1.3f, false);
            Refill();
        }

        void Place(float dt)
        {
            if (!root) return;
            float x = FrontX - 0.15f;
            float k = 0;
            if (shakeT > 0) { shakeT -= dt; k = Mathf.Sin(Time.time * 70f) * 0.05f * Mathf.Clamp01(shakeT / 0.18f); }
            // 11-20 의견 "이동할 때 너무 멈춰 있는 느낌 → 아주 살짝 흔들": 걸어가는(땅이 흐르는) 동안 덜컹덜컹
            var gm = GameManager.I;
            float bob = 0f, tilt = 0f;
            if (gm != null && gm.advancing) { float t = Time.time; bob = Mathf.Abs(Mathf.Sin(t * 9f)) * 0.045f; tilt = Mathf.Sin(t * 4.5f) * 1.2f; }
            root.position = new Vector3(x + k, bob, 0);
            root.localRotation = Quaternion.Euler(0, 0, tilt);
            for (int i = 0; i < segs.Count; i++)
                segs[i].sortingOrder = Mathf.RoundToInt(-(segs[i].transform.position.y) * 100f) - 2;
            foreach (var w in wheels) if (w) w.sortingOrder = Mathf.RoundToInt(-(w.transform.position.y) * 100f) - 6;   // 울타리 뒤 (기둥이 바퀴 앞에)
            if (bar) bar.SetOrder(32000);
        }

        void UpdateBar()
        {
            if (bar == null) return;
            float r = maxHp > 0 ? (float)(hp / maxHp) : 1f;
            bar.Set(r);
            bar.gameObject.SetActive(r < 0.999f || SurvivalRun.Cur != null);   // 가득이면 막대를 숨겨 화면을 덜 어지럽게
        }

        /// <summary>시험용: 울타리 칸 수</summary>
        public int SegCount => segs.Count;
        public bool Shown => shown;
    }
}

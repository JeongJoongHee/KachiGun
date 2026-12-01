using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace KachiGun
{
    /// <summary>
    /// 게임 진행: 스테이지(N-1~N-5, N-5 끝에 변이 오우거 보스) · 도전(60초 섬멸) · 다이아 광산(고정 피해 1) · 보스 던전.
    /// 총알 뽑기/합성·스킨·미션 규칙도 여기서 처리하고, 화면은 HUD 가 그린다.
    /// </summary>
    public partial class GameManager : MonoBehaviour   // 11-20 2차 업데이트 = GameManager2.cs
    {
        public enum Mode { Stage, Challenge, Mine, Boss, Friend, Rift, Survival }   // 11-18 Friend = 친구 던전 · 11-20 Rift = 차원 균열
        public static GameManager I;
        public Mode mode = Mode.Stage;
        public event Action Changed;          // 골드·레벨 등 화면 갱신
        public event Action StageChanged;

        static SaveData S => SaveData.Cur;
        float spawnT, saveT, dailyT;
        public Zombie boss;
        public bool bossPhase;
        public float bossTime;            // 보스 남은 시간
        public bool upgradeHint;          // 보스 실패 뒤 강화 안내 화살표 (강화하면 꺼짐)
        public bool BossFarm => S.bossFarm;
        public float BossTimeMax { get { float t = Tables.Stage(S.stage).bossTime; return (t > 0 ? t : Tables.Cf("BossTime")) + Tactics.TimeBonus; } }   // 11-20 모래시계 · 약점 포착

        // 던전
        public float dungeonTime;
        public double dungeonGems;
        public int dungeonChapter, dungeonTotal;
        bool dungeonOver;
        public bool eco;

        public bool CanShoot => !dungeonOver && !Demo && !HoldFire;
        public static bool Demo;   // 시험 촬영(PlayTest.RunZombie): 좀비 생성·사격 멈춤
        public static bool HoldFire;   // 스토어 촬영(PlayTest.RunStore, 11-07): 좀비가 화면 안으로 걸어 들어올 때까지 사격만 멈춤 — 게임에선 늘 false
        public bool InputAllowed => !eco && !(HUD.I && HUD.I.PopupOpen);

        void Awake() { I = this; Tables.Load(); SurvivalRun.Cur = null; Time.timeScale = 1f; }   // 12-01 생존의 던전 중에 화면을 다시 만들어도 멈춘 채로 남지 않게

        void Start()
        {
            S.RefreshDaily();
            S.ClampTimers();
            ApplyTint();
            Squad.I.Rebuild();
            Squad.I.ResetPosition();
            BaseWall.Ensure();   // 11-20 본진
            StageChanged += AudioManager.RefreshBgm;
            StageChanged?.Invoke();
            EventTick();   // 11-24 이벤트 1차: 참여 시작 · 끝났으면 정산
            StartCoroutine(OfflineAtStart());
        }

        public void Notify()
        {
            // 11-13 산 총알이 인벤토리가 가득 차 기다리던 중이면, 합성·분해·장착으로 빈 칸이 생기는 순간 넣음
            if (S.pendingBullets.Count > 0 && S.DeliverPending()) { S.SaveSoon(); HUD.I?.Toast(L.T("기다리던 총알이 인벤토리에 들어갔습니다")); }
            Changed?.Invoke();
        }

        void Update()
        {
            float dt = Time.deltaTime;
            saveT += Time.unscaledDeltaTime;
            if (saveT > 5f) { saveT = 0; S.Save(false); }   // 11-08: 자동 저장은 메모리에만 (저장소 쓰기는 30초마다 · 나갈 때 바로)
            dailyT += Time.unscaledDeltaTime;
            if (dailyT > 10f) { dailyT = 0; S.RefreshDaily(); S.ClampTimers(); CheckAttend(false); EventTick(); }   // 켜 둔 채 날이 바뀜 → 창이 없을 때 출석 창

            switch (mode)
            {
                case Mode.Stage: StageTick(dt); AutoUpgradeTick(); break;
                default: DungeonTick(dt); break;
            }
            Update2Tick(dt);   // 11-20 용의 심장 · 처형 등 (GameManager2.cs)
        }

        // =====================================================================
        // 스테이지
        // =====================================================================
        // 11-05 몰려오기: 일반 스테이지 좀비 수 = 표 값 x Horde_Mul (처치 목표·동시 최대·나오는 속도),
        // 좀비 하나 체력·골드는 ÷ Horde_Mul → 스테이지 전체 체력·골드는 그대로. Horde_Pack_Min~Max 마리씩 무리로 나옴.
        // 보스전 동안은 예전대로(표 값 그대로 한 마리씩) — 졸개가 많아져 보스가 어려워지지 않게.
        public static float HordeMul => Mathf.Max(1f, (float)Tables.C("Horde_Mul", 1));
        public int Quota { get { int q = Tables.Stage(S.stage).quota; if (q <= 0) q = Tables.Ci("KillsPerStage"); return Mathf.Max(1, Mathf.RoundToInt(q * HordeMul)); } }
        public float StageProgress => bossPhase ? Mathf.Clamp01(bossTime / BossTimeMax) : S.bossFarm ? 1f : Mathf.Clamp01(S.kills / (float)Quota);

        // 11-08: 무리(6~10마리)를 한 프레임에 다 만들면 그 프레임이 무거움 → 줄을 세워 한 프레임에 2마리씩 (오른쪽 화면 밖이라 보이는 건 같음)
        //   s = 줄 설 때 땅이 흘러간 거리 (11-15 전진: 나올 때까지 땅이 흐른 만큼 같이 왼쪽으로)
        readonly Queue<(Vector2 p, float hm, float s)> spawnQueue = new();
        const int SpawnPerFrame = 2;

        // =====================================================================
        // 11-15 연출 (사용자 "카피바라가 전진하고 좀비떼가 뭉쳐 있게 · 보스전엔 보스만 + 말풍선 · 보스를 잡으면 다음 맵으로 이동")
        //   Advance_On 1 = 앞(사정거리 x Advance_Engage) 에 좀비가 없으면 분대가 걸어 나감(땅이 왼쪽으로 Advance_Speed 칸/초 흐름),
        //     좀비는 Horde_Pack_Min~Max 마리씩 뭉친 무리(반지름 Horde_Clump_Radius x √마릿수)로 오른쪽에 Horde_Pack_Gap 칸 간격으로 기다리며
        //     다 같이 Horde_Approach_Speed 칸/초로 천천히 다가옴 · 0 = 예전 (분대 고정, 좀비가 걸어옴)
        //   Boss_Only 1 = 보스전엔 졸개가 물러나고 보스만 · 보스 말풍선(Speech_Lines BossIntro·BossTaunt·BossHurt·BossDie·BossWin)
        //   Travel_On 1 = 보스를 잡으면 Travel_Time 초 동안 분대가 달려 나가며(최고 Travel_Speed) 땅이 어두워졌다 다음 맵으로 밝아짐
        // =====================================================================
        public static bool AdvanceOn => Tables.C("Advance_On", 1) >= 0.5;
        public bool AdvanceMode => AdvanceOn && mode == Mode.Stage;
        public static bool BossOnly => Tables.C("Boss_Only", 1) >= 0.5;
        public static bool TravelOn => Tables.C("Travel_On", 1) >= 0.5;
        public static float AdvanceSpeed => Mathf.Max(0.1f, (float)Tables.C("Advance_Speed", 1.6));
        public bool advancing;          // 분대가 걷는 중 (땅이 흐름)
        /// <summary>11-20 의견: 그 스테이지에서 좀비를 만나 멈춰 섬 (스테이지가 끝날 때까지) · 스테이지를 깬 뒤 걸어가는 남은 시간</summary>
        public bool stageHold;
        /// <summary>결함_01: 지금 좀비를 만나 서 있는지 (AdvanceTick 이 매 프레임 · 카피바라 화난 얼굴도 이걸 봄)</summary>
        public bool engagedNow;
        public float stageWalkT;
        public int haltCount;   // 시험용
        public static bool StageHoldOn => Tables.C("Stage_Hold", 1) >= 0.5;
        public bool traveling;          // 보스 처치 뒤 다음 맵으로 이동 중
        float travelT, travelSpeed;
        bool travelSwapped;
        string travelBanner;
        /// <summary>지금 분대가 걷는 빠르기 (걷기 그림 빠르기용)</summary>
        public float WalkSpeedNow => traveling ? travelSpeed : AdvanceSpeed;
        bool bossIntroDone, bossHurtSaid;
        float bossTalkT;
        readonly List<int> bandBag = new();

        void StageTick(float dt)
        {
            if (traveling) { TravelTick(dt); return; }
            float sc = Field.I.ScrollTotal;
            for (int i = 0; i < SpawnPerFrame && spawnQueue.Count > 0; i++) { var q = spawnQueue.Dequeue(); SpawnZombie(q.p - new Vector2(sc - q.s, 0), q.hm); }
            int alive = spawnQueue.Count;   // 줄 선 좀비도 있는 셈
            foreach (var t in Target.All) if (t is Zombie z && z.Alive && !z.isBoss) alive++;

            var st = Tables.Stage(S.stage);
            if (!bossPhase && !S.bossFarm && S.kills >= Quota)
            {
                if (st.boss) StartBoss();
                else { AdvanceStage(); return; }
            }

            // 11-20 본진_밸런스 의견: 스테이지를 깨면 잠깐 앞으로 걸어감(Stage_Walk_Time) — 그동안 좀비가 안 나옴 (전진 연출)
            if (AdvanceMode && stageWalkT > 0 && !bossPhase)
            {
                stageWalkT -= dt;
                advancing = true;
                if (!Demo) Field.I.Scroll(AdvanceSpeed * dt);
                return;
            }
            if (AdvanceMode) AdvanceTick(dt); else advancing = engagedNow = false;

            // 보스 제한 시간: 못 잡으면 보스가 물러나고 반복 사냥 (11-15 전진 중 = 아직 보스에게 다가가는 중이면 시간이 안 감)
            if (bossPhase)
            {
                BossTalkTick(dt);
                // 결함_01 (11-20): 보스가 울타리에 막혀 분대가 계속 "다가가는 중"이 되면 시간이 안 갔음
                //   → 보스가 화면 안에 들어왔으면 걷고 있어도 시간이 감 (화면 밖에서 다가가는 동안만 멈춤)
                bool approaching = AdvanceMode && advancing && !(boss && boss.Pos.x <= Field.I.ViewHalfW - 0.3f);
                if (!approaching) bossTime -= dt;
                if (bossTime <= 0) { BossFail(); return; }
            }

            spawnT -= dt;
            if (spawnT > 0 || Demo) return;
            if (bossPhase)
            {
                if (BossOnly) return;   // 11-15 보스전엔 보스만
                if (alive < st.maxAlive) { spawnT = st.spawn * Random.Range(0.7f, 1.3f); SpawnZombie(Field.I.SpawnPoint(), 1f); }
                return;
            }
            float hm = HordeMul;
            // 11-15 우르르(Horde_Form 1): 화면에 더 많이 — 동시 최대 x Horde_Screen_Mul (처치 목표·한 마리 체력은 그대로)
            float fill = AdvanceMode && WideHorde ? Mathf.Max(1f, (float)Tables.C("Horde_Screen_Mul", 1.6)) : 1f;
            int room = Mathf.RoundToInt(st.maxAlive * hm * fill) - alive;
            int left = S.bossFarm ? int.MaxValue : Quota - S.kills - alive;
            int pMin = Mathf.Max(1, Tables.Ci("Horde_Pack_Min")), pMax = Mathf.Max(pMin, Tables.Ci("Horde_Pack_Max"));
            int need = Mathf.Min(pMin, left);       // 자리가 무리 하나만큼 빌 때까지 기다림 (한 마리씩 흘러나오지 않게)
            if (need <= 0 || room < need) return;
            int n = Mathf.Min(Random.Range(pMin, pMax + 1), Mathf.Min(room, left));
            if (AdvanceMode)
            {
                // 11-15 뭉친 무리: 앞 무리 뒤 Horde_Pack_Gap 칸에 놓을 자리가 있을 때만 (분대가 걸어가면 땅과 같이 다가옴)
                if (WideHorde ? SpawnWide(n, hm) : SpawnClump(n, hm)) spawnT = WideHorde ? 0.12f : 0.3f;
                return;
            }
            SpawnPack(n, hm);
            spawnT = st.spawn / hm * n * Random.Range(0.8f, 1.2f);   // 평균 나오는 속도 = 표 속도 x Horde_Mul
        }

        /// <summary>11-15 분대 앞 사정거리 x Advance_Engage 안에 좀비가 있으면 멈춰 쏘고, 없으면 걸어 나감 (땅이 왼쪽으로 흐름)</summary>
        void AdvanceTick(float dt)
        {
            // 11-20 의견 "스테이지가 넘어가면 '좀비다! 잠시 멈춰!' 하고 자리를 고정해 전투 → 모두 잡으면 다시 전진":
            //   한 번 좀비를 만나면(Engaged) 그 스테이지가 끝날 때까지 서서 싸움 · 보스전은 예전대로(보스에게 다가감)
            bool eng = Engaged();
            engagedNow = eng;
            if (eng && !stageHold && !bossPhase && StageHoldOn)
            {
                stageHold = true;
                if (!S.bossFarm) { haltCount++; Speech.Say("Halt"); }
            }
            advancing = bossPhase || !StageHoldOn ? !eng : !stageHold && !eng;
            if (advancing && !Demo) Field.I.Scroll(AdvanceSpeed * dt);
            // 혹시 분대 뒤로 지나간 좀비(위·아래 끝에서 사정거리 밖)는 치움 — 보상 없음
            float back = -Field.I.ViewHalfW - 2f;
            foreach (var t in Target.All.ToArray())
                if (t is Zombie z && z.Alive && !z.isBoss && z.Pos.x < back) Destroy(z.gameObject);
        }

        /// <summary>싸울 거리에 좀비가 있나: 어느 카피바라든 (사정거리 x Advance_Engage) 안 · 또는 맨 앞 카피바라와 가로 1칸 안 (위·아래 끝 좀비)</summary>
        public bool Engaged()
        {
            var cats = Squad.I ? Squad.I.cats : null;
            if (cats == null || cats.Count == 0) return true;
            float k = Mathf.Clamp((float)Tables.C("Advance_Engage", 0.5), 0.1f, 1f);
            float front = float.MinValue;
            foreach (var c in cats) front = Mathf.Max(front, c.transform.position.x);
            float edge = Field.I.ViewHalfW - 0.3f;
            // 결함_01 (11-20): 좀비(보스 포함)는 울타리 앞에서 막혀 더 못 옴 → 울타리 앞까지 온 좀비 · 멈출 자리에 선 보스는 "만남"
            //   (전엔 땅이 흐르며 좀비가 분대 1칸 안까지 밀려와서 만났는데, 울타리가 막은 뒤로는 사정거리가 짧으면 영영 못 만나 계속 걸었음)
            float wallX = BaseWall.Visible ? BaseWall.FrontX : float.MaxValue;
            float bossStop = AdvanceMode ? Mathf.Max(1f, (float)Tables.C("Boss_Stop_Dist", 4.0)) : 1f;
            foreach (var t in Target.All)
            {
                if (!(t is Zombie z) || !z.Alive) continue;
                Vector2 zp = z.Pos;
                if (zp.x > edge) continue;              // 아직 화면 밖
                if (zp.x - front <= 1f) return true;
                if (zp.x <= wallX + z.radius + 0.4f) return true;
                if (z.isBoss && zp.x - front <= bossStop + 0.4f) return true;
                foreach (var c in cats)
                {
                    if (c.weapon == null) continue;
                    float r = c.weapon.range * k;
                    if ((zp - (Vector2)c.transform.position).sqrMagnitude <= r * r) return true;
                }
            }
            return false;
        }

        /// <summary>11-15 뭉친 무리 하나: 앞 무리(가장 오른쪽 좀비)보다 Horde_Pack_Gap 칸 뒤, 높이는 흙 띠 세 칸(위·가운데·아래)을 돌아가며.
        /// 무리 안은 타원(가로 R · 세로 0.8R, R = Horde_Clump_Radius x √n)에 서로 0.5칸 이상 떨어지게. false = 아직 놓을 때가 아님</summary>
        /// <summary>11-15 사용자 "좀비가 우르르 · 한 무리씩 말고 넓게 퍼져서 꽉 찬 느낌" — Horde_Form 1 = 우르르 · 0 = 뭉친 무리(SpawnClump)</summary>
        public static bool WideHorde => Tables.C("Horde_Form", 1) >= 0.5;

        /// <summary>11-15 우르르: 흙 띠 위아래 전체를 n 칸으로 나눠 칸마다 한 마리(칸 안에서 흔듦) · 앞뒤는 Horde_Wide_Depth 칸 안에 흩음.
        /// 다음 줄은 맨 뒤 좀비보다 Horde_Wide_Gap 칸 뒤(음수 = 겹침)에서 시작 → 끊김 없는 한 덩어리. 화면 오른쪽 끝 + Horde_Wide_Ahead 칸까지만 미리 깔아 둠</summary>
        bool SpawnWide(int n, float hm)
        {
            float far = float.MinValue, sc = Field.I.ScrollTotal;
            foreach (var t in Target.All) if (t is Zombie z && z.Alive && !z.isBoss) far = Mathf.Max(far, z.Pos.x);
            foreach (var q in spawnQueue) far = Mathf.Max(far, q.p.x - (sc - q.s));
            float vw = Field.I.ViewHalfW;
            float depth = Mathf.Max(0.5f, (float)Tables.C("Horde_Wide_Depth", 2.4));
            float x0 = Mathf.Max(vw + 0.6f, far + (float)Tables.C("Horde_Wide_Gap", -0.8));
            if (x0 > vw + (float)Tables.C("Horde_Wide_Ahead", 3.0)) return false;
            float y0 = Field.I.RoadBottom, y1 = Field.I.RoadTop, h = (y1 - y0) / n;
            var lanes = new List<int>();
            for (int i = 0; i < n; i++) lanes.Add(i);
            for (int i = n - 1; i > 0; i--) { int j = Random.Range(0, i + 1); (lanes[i], lanes[j]) = (lanes[j], lanes[i]); }
            var pts = new List<Vector2>(n);
            for (int i = 0; i < n; i++)
                pts.Add(new Vector2(x0 + Random.Range(0f, depth), Mathf.Clamp(y0 + h * (lanes[i] + 0.5f + Random.Range(-0.45f, 0.45f)), y0, y1)));
            pts.Sort((a, b) => a.x.CompareTo(b.x));
            foreach (var p in pts) spawnQueue.Enqueue((p, hm, sc));
            return true;
        }

        bool SpawnClump(int n, float hm)
        {
            float far = float.MinValue, sc = Field.I.ScrollTotal;
            foreach (var t in Target.All) if (t is Zombie z && z.Alive && !z.isBoss) far = Mathf.Max(far, z.Pos.x);
            foreach (var q in spawnQueue) far = Mathf.Max(far, q.p.x - (sc - q.s));
            float R = Mathf.Max(0.3f, (float)Tables.C("Horde_Clump_Radius", 0.5)) * Mathf.Sqrt(n);
            float gap = Mathf.Max(0f, (float)Tables.C("Horde_Pack_Gap", 3.5));
            float vw = Field.I.ViewHalfW;
            float x = Mathf.Max(vw + 1.2f + R, far + gap + R);
            if (x > vw + 8.5f) return false;       // 앞에 무리가 충분히 기다리는 중
            if (bandBag.Count == 0) { bandBag.Add(0); bandBag.Add(1); bandBag.Add(2); for (int i = 2; i > 0; i--) { int j = Random.Range(0, i + 1); (bandBag[i], bandBag[j]) = (bandBag[j], bandBag[i]); } }
            int band = bandBag[bandBag.Count - 1]; bandBag.RemoveAt(bandBag.Count - 1);
            float y0 = Field.I.RoadBottom, y1 = Field.I.RoadTop;
            float cy = Mathf.Lerp(y0 + R * 0.6f, y1 - R * 0.6f, (band + Random.Range(0.2f, 0.8f)) / 3f);
            var pts = new List<Vector2>(n);
            for (int i = 0; i < n; i++)
            {
                Vector2 best = new(x, cy); float bestD = -1f;
                for (int k = 0; k < 14; k++)
                {
                    var u = Random.insideUnitCircle;
                    var p = new Vector2(x + u.x * R, Mathf.Clamp(cy + u.y * R * 0.8f, y0, y1));
                    float d = float.MaxValue; foreach (var q in pts) d = Mathf.Min(d, (q - p).magnitude);
                    if (d > bestD) { bestD = d; best = p; }
                    if (d >= 0.5f) break;   // 11-15 "더 떼로 뭉쳐 있게" 0.6 → 0.5칸
                }
                pts.Add(best);
            }
            pts.Sort((a, b) => a.x.CompareTo(b.x));
            foreach (var p in pts) spawnQueue.Enqueue((p, hm, sc));
            return true;
        }

        /// <summary>무리 (11-05 2차): 흙 띠 높이를 n 칸으로 나눠 칸마다 한 마리씩(칸 안에서 조금 흔듦) → 한곳에 쏠리지 않고 위아래 고르게.
        /// 앞뒤는 0 ~ Horde_Pack_Depth 칸 사이로 흩어져 줄줄이 들이닥침. 좀비는 나온 높이 그대로 걸어옴.</summary>
        void SpawnPack(int n, float hm)
        {
            float y0 = Field.I.SpawnPoint(-999f).y, y1 = Field.I.SpawnPoint(999f).y;
            float depth = Tables.C("Horde_Pack_Depth", 2.0) > 0 ? Tables.Cf("Horde_Pack_Depth") : 2f;
            var lanes = new List<int>();
            for (int i = 0; i < n; i++) lanes.Add(i);
            for (int i = n - 1; i > 0; i--) { int j = Random.Range(0, i + 1); (lanes[i], lanes[j]) = (lanes[j], lanes[i]); }
            float h = (y1 - y0) / n;
            for (int i = 0; i < n; i++)
            {
                float y = y0 + h * (lanes[i] + 0.5f + Random.Range(-0.4f, 0.4f));
                var p = Field.I.SpawnPoint(y) + new Vector2(Random.Range(0f, depth), 0);
                spawnQueue.Enqueue((p, hm, Field.I.ScrollTotal));
            }
        }

        void SpawnZombie(Vector2 p, float hm)
        {
            var r = PickZombie(S.Chapter, S.stage);
            Zombie.Spawn(r, p, Stats.ZombieHp(S.stage) * r.hpMul / hm, Stats.ZombieGold(S.stage) * r.goldMul / hm, tint: PickTint(S.Chapter, false));
        }

        /// <summary>11-11: 나올 비중 = 표 Base_Weight x 배경이 맞으면 Zombie_Biome_Mul x 처음 나온 뒤 Zombie_New_Chapters 챕터 동안 Zombie_New_Mul
        /// (새 얼굴 비중은 MinChapter 가 Zombie_New_From 이상인 좀비만 — 처음 5챕터의 원래 좀비 섞임은 그대로)</summary>
        public static float ZombieWeight(ZombieRow z, int chapter, string biome)
        {
            if (z.minChapter > chapter || z.weight <= 0) return 0;
            float w = z.weight;
            if (!string.IsNullOrEmpty(z.biome) && z.biome == biome) w *= (float)Tables.C("Zombie_Biome_Mul", 1);
            if (z.minChapter >= Tables.C("Zombie_New_From", 6) && chapter - z.minChapter < Tables.C("Zombie_New_Chapters", 0)) w *= (float)Tables.C("Zombie_New_Mul", 1);
            return w;
        }

        /// <summary>11-11 한 스테이지에 나오는 일반 좀비 = Stage_Kinds_Min ~ Max 종 (너무 정신없지 않게).
        /// 스테이지 번호(key)로 정해서 다시 와도 같음 · 그 챕터에 처음 나오는 좀비는 꼭 넣고 나머지는 나올 비중대로 뽑음 ·
        /// 돈가방(Role 보물)은 Treasure_Outside_Kinds = 1 이면 종류 수에 안 세고 원래 확률대로 가끔 끼어듦</summary>
        public static List<ZombieRow> StageKinds(int chapter, int key)
        {
            long ck = (long)key * 1000 + chapter;
            if (kindsCache.TryGetValue(ck, out var got)) return got;
            string biome = Tables.Chapter(chapter).biome;
            bool treasureOut = Tables.C("Treasure_Outside_Kinds", 1) > 0;
            var pool = new List<ZombieRow>();
            foreach (var z in Tables.Zombies)
                if (ZombieWeight(z, chapter, biome) > 0 && !(treasureOut && z.role == "보물")) pool.Add(z);
            var rng = new System.Random(key * 7919 + chapter * 31 + 17);
            int lo = Mathf.Max(1, (int)Tables.C("Stage_Kinds_Min", 3)), hi = Mathf.Max(lo, (int)Tables.C("Stage_Kinds_Max", 5));
            int n = Mathf.Min(pool.Count, lo + rng.Next(hi - lo + 1));
            var pick = new List<ZombieRow>();
            // 이 챕터가 첫 등장인 새 좀비 = 꼭
            for (int i = pool.Count - 1; i >= 0 && pick.Count < n; i--)
                if (pool[i].minChapter == chapter && chapter >= Tables.C("Zombie_New_From", 6)) { pick.Add(pool[i]); pool.RemoveAt(i); }
            while (pick.Count < n && pool.Count > 0)
            {
                float sum = 0;
                foreach (var z in pool) sum += ZombieWeight(z, chapter, biome);
                float k = (float)rng.NextDouble() * sum;
                int at = pool.Count - 1;
                for (int i = 0; i < pool.Count; i++) { k -= ZombieWeight(pool[i], chapter, biome); if (k <= 0) { at = i; break; } }
                pick.Add(pool[at]); pool.RemoveAt(at);
            }
            if (kindsCache.Count > 64) kindsCache.Clear();
            kindsCache[ck] = pick;
            return pick;
        }
        static readonly Dictionary<long, List<ZombieRow>> kindsCache = new Dictionary<long, List<ZombieRow>>();

        /// <summary>스테이지(key)의 3~5종 안에서 나올 비중대로 한 마리. 돈가방은 그 챕터 전체 비중 중 제 몫(원래 확률) 그대로</summary>
        public static ZombieRow PickZombie(int chapter, int key)
        {
            string biome = Tables.Chapter(chapter).biome;
            if (Tables.C("Treasure_Outside_Kinds", 1) > 0)
            {
                float all = 0, tre = 0; ZombieRow tz = null;
                foreach (var z in Tables.Zombies)
                {
                    float w = ZombieWeight(z, chapter, biome);
                    if (z.role == "보물") w *= (float)Tactics.TreasureWeightMul;   // 11-20 보물 추적 · 도적의 주머니
                    all += w;
                    if (w > 0 && z.role == "보물") { tre += w; if (tz == null || Random.value < w / tre) tz = z; }
                }
                if (tz != null && Random.value * all < tre) return tz;
            }
            var kinds = StageKinds(chapter, key);
            float sum = 0;
            foreach (var z in kinds) sum += ZombieWeight(z, chapter, biome);
            float r = Random.value * sum;
            foreach (var z in kinds)
            {
                r -= ZombieWeight(z, chapter, biome);
                if (r <= 0) return z;
            }
            return kinds.Count > 0 ? kinds[kinds.Count - 1] : Tables.Zombies[0];
        }

        /// <summary>11-11 색 변형: 챕터 색(Chapter_Summary Zombie_Tint) — 일반 좀비는 Tint_Chance 확률, 보스는 늘 (0 = 원래 초록)</summary>
        public static int PickTint(int chapter, bool boss)
        {
            int k = Art.TintIndex(Tables.Chapter(chapter).zombieTint);
            if (k == 0) return 0;
            return boss || Random.value < Tables.C("Tint_Chance", 1) ? k : 0;
        }

        /// <summary>보스 실패: 보스는 오른쪽으로 물러남(보상 없음) → 지금 스테이지 반복 사냥, [보스 도전] 버튼</summary>
        public void BossFail()
        {
            if (!bossPhase) return;
            bossPhase = false;
            if (boss) { Speech.SayBoss("BossWin", boss); boss.Retreat(); }
            boss = null;
            S.bossFarm = true;
            upgradeHint = true;
            S.Save();
            AudioManager.Play(AudioManager.Sfx.Fail);
            HUD.I?.Banner(L.T("보스 실패! 강화 후 다시 도전하세요"), new Color(1f, 0.55f, 0.45f));
            StageChanged?.Invoke();
            Notify();
        }

        /// <summary>[보스 도전] 버튼</summary>
        public string ChallengeBoss()
        {
            if (mode != Mode.Stage || bossPhase) return null;
            if (!S.bossFarm) return L.T("아직 보스를 만날 때가 아닙니다");
            if (FarmRetryNext) { S.bossFarm = false; AdvanceStage(); return null; }   // 11-20 본진이 무너져 물러났던 것 → 그 다음 스테이지로
            S.bossFarm = false;
            StartBoss();
            return null;
        }

        void StartBoss()
        {
            bossPhase = true;
            stageHold = false;
            bossTime = BossTimeMax;
            bossIntroDone = bossHurtSaid = false;
            bossTalkT = BossTalkGap();
            if (BossOnly)
            {
                // 11-15 보스만: 남은 졸개는 오른쪽으로 물러남(보상 없음) · 줄 선 좀비도 안 나옴
                spawnQueue.Clear();
                foreach (var t in Target.All.ToArray()) if (t is Zombie z && z.Alive && !z.isBoss) z.Retreat();
            }
            var st = Tables.Stage(S.stage);
            var r = Tables.Zombie(string.IsNullOrEmpty(st.bossId) || st.bossId == "-" ? "ogre" : st.bossId);
            var p = Field.I.SpawnPoint();
            if (AdvanceMode) p = new Vector2(Field.I.ViewHalfW + 1.8f, Mathf.Clamp(Field.I.Home.y, Field.I.RoadBottom, Field.I.RoadTop));   // 분대 가운데 높이에서 기다림
            double hp = st.bossHp > 0 ? st.bossHp : st.hp * Tables.C("BossHpMul");
            double gold = st.bossGold > 0 ? st.bossGold : st.gold * Tables.C("BossGoldMul");
            boss = Zombie.Spawn(r, p, hp, gold, st.bossScale > 0 ? st.bossScale : Tables.Cf("BossScale"), true, PickTint(S.Chapter, true));
            AudioManager.Play(AudioManager.Sfx.BossAppear);
            HUD.I?.Banner(L.T("보스 등장!"), new Color(1f, 0.4f, 0.3f));
            // 11-15 카피바라 "보스다!" 는 보스가 화면에 들어와 한마디 한 뒤 받아침 (BossTalkTick → Speech.BossIntro)
            StageChanged?.Invoke();
        }

        static float BossTalkGap() => Random.Range((float)Tables.C("Boss_Speech_Min", 6), Mathf.Max((float)Tables.C("Boss_Speech_Min", 6), (float)Tables.C("Boss_Speech_Max", 9)));

        /// <summary>11-15 보스 말풍선: 화면에 들어오면 BossIntro(→ 카피바라가 받아침) · 싸우는 동안 Boss_Speech_Min~Max 초마다 BossTaunt · 체력 절반 아래 BossHurt 한 번</summary>
        void BossTalkTick(float dt)
        {
            if (boss == null || !boss.Alive) return;
            if (!bossIntroDone)
            {
                if (boss.Pos.x < Field.I.ViewHalfW - 1.4f) { bossIntroDone = true; Speech.BossIntro(boss); }
                return;
            }
            if (!bossHurtSaid && boss.hp < boss.maxHp * 0.5)
            {
                bossHurtSaid = true;
                Speech.SayBoss("BossHurt", boss);
                bossTalkT = BossTalkGap();
                return;
            }
            if (AdvanceMode && advancing) return;
            bossTalkT -= dt;
            if (bossTalkT > 0) return;
            bossTalkT = BossTalkGap();
            Speech.SayBoss("BossTaunt", boss, false);
        }

        /// <summary>11-15 보스 처치 뒤 다음 맵으로: 잠깐 서 있다(Travel_Time 의 35%, 최대 1.3초 — 보스가 쓰러지며 한마디) → 분대가 점점 빨리 달려 나감(최고 Travel_Speed)
        /// → 땅이 어두워짐 → 다 덮이면 쓰러진 좀비를 치우고 새 맵·스테이지 알림 → 밝아지며 천천히 걷기로</summary>
        void TravelTick(float dt)
        {
            travelT += dt;
            float T = Mathf.Max(1.5f, (float)Tables.C("Travel_Time", 3.2));
            float wait = Mathf.Min(1.3f, T * 0.35f);
            float u = (travelT - wait) / (T - wait);
            if (u < 0f) { advancing = false; return; }
            if (!advancing)
            {
                // 달리기 시작: 보스 마지막 말풍선을 거두고 리더가 "스테이지 클리어!" (같이 띄우면 서로 겹침)
                Speech.I?.Clear();
                Speech.Say("Clear");
            }
            advancing = true;
            float v0 = AdvanceSpeed, v1 = Mathf.Max(v0, (float)Tables.C("Travel_Speed", 7));
            float ramp = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(u / 0.35f)) * (1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((u - 0.75f) / 0.25f)));
            travelSpeed = Mathf.Lerp(v0, v1, ramp);
            Field.I.Scroll(travelSpeed * dt);
            float a = u < 0.4f ? 0f : u < 0.58f ? (u - 0.4f) / 0.18f : u < 0.64f ? 1f : Mathf.Clamp01(1f - (u - 0.64f) / 0.22f);
            Field.I.SetFade(a);
            if (!travelSwapped && u >= 0.6f)
            {
                travelSwapped = true;
                ClearTargets();        // 쓰러진 좀비·보스는 어두울 때 치움
                ApplyTint();
                HUD.I?.Banner(travelBanner, Color.white);
            }
            if (u >= 1f) EndTravel();
        }

        /// <summary>이동 연출 끝 (던전에 들어가면 바로 끝냄 — 아직 안 바꾼 맵은 그 자리에서 바꿈)</summary>
        void EndTravel()
        {
            if (!traveling) return;
            traveling = false;
            if (!travelSwapped) { travelSwapped = true; ApplyTint(); }
            Field.I.SetFade(0);
            spawnT = 0;
        }

        public void AdvanceStage() => AdvanceStage(false);

        /// <summary>11-20 치트(카치건 > 치트 창에서만 부름 — 게임 화면엔 버튼 없음): 그 챕터의 첫 스테이지로 바로 이동.
        /// matchBest = 해금 기준(bestEver)도 그 스테이지로 맞춤 (뒤로 가면 기능이 다시 잠김) · false = 더 멀리 간 기록만 늘림</summary>
        public void CheatJumpChapter(int chapter, bool matchBest)
        {
            if (mode != Mode.Stage) ExitDungeon();
            EndTravel();
            ClearTargets();
            int idx = Math.Max(0, (chapter - 1) * 5);
            S.stage = idx; S.kills = 0; S.bossFarm = false;
            bossPhase = false; boss = null; upgradeHint = false;
            S.bestEver = matchBest ? idx : Math.Max(S.bestEver, idx);
            spawnT = 0;
            RefillBase();
            ApplyTint();
            Squad.I.ResetPosition();
            S.Save();
            HUD.I?.Banner("Stage " + SaveData.StageName(idx) + "\n<size=34>" + L.T(Tables.Chapter(S.Chapter).biome) + "</size>", Color.white);
            StageChanged?.Invoke();
            Notify();
        }

        /// <summary>fromBoss = 보스를 잡고 넘어감 (11-15 Travel_On 이면 다음 맵 이동 연출)</summary>
        public void AdvanceStage(bool fromBoss)
        {
            int before = S.stage;
            S.stage++;
            S.kills = 0;
            S.bossFarm = false;
            upgradeHint = false;
            bossPhase = false;
            boss = null;
            S.statStages++;
            S.bestEver = Math.Max(S.bestEver, S.stage);
            stageHold = false;
            if (!fromBoss && AdvanceMode && StageHoldOn) { stageWalkT = Mathf.Max(0f, (float)Tables.C("Stage_Walk_Time", 1.8)); spawnQueue.Clear(); spawnT = 0; }
            RefillBase();   // 11-20 본진 체력 가득
            bool newChapter = S.stage / 5 != before / 5;
            string biome = L.T(Tables.Chapter(S.Chapter).biome);
            string banner = "Stage " + SaveData.StageName(S.stage) + (newChapter && biome.Length > 0 ? "\n<size=34>" + biome + "</size>" : "");
            if (fromBoss && AdvanceMode && TravelOn)
            {
                // 11-15 다음 맵 이동: 맵 바꾸기·알림은 땅이 어두워졌을 때 (TravelTick)
                traveling = true; travelT = 0; travelSwapped = false; travelBanner = banner; advancing = false;
                spawnQueue.Clear();
            }
            else
            {
                if (newChapter) ApplyTint();
                HUD.I?.Banner(banner, Color.white);
                Speech.Say("Clear");      // 11-11 요청_04 "스테이지 클리어!" 말풍선 (11-15 이동 연출이면 달리기 시작할 때)
            }
            S.Save();
            StageChanged?.Invoke();
            Notify();
        }

        // 11-11 해금 알림(글 + 버튼 빛)은 HUD.CheckUnlockFx 가 버튼이 열리는 순간을 보고 띄움 (다이아로 여는 총알 메뉴도 같이)

        public void ApplyTint()
        {
            Color c = mode switch
            {
                Mode.Mine => new Color(0.55f, 0.62f, 0.85f),
                Mode.Challenge => new Color(1f, 0.82f, 0.8f),
                Mode.Boss => new Color(0.8f, 0.68f, 0.68f),
                Mode.Friend => new Color(0.9f, 0.86f, 0.72f),
                Mode.Rift => new Color(0.8f, 0.72f, 0.98f),   // 11-20 차원 균열 = 보랏빛
                Mode.Survival => SurvivalRun.Cur != null ? SurvivalRun.Cur.con.tint : Color.white,   // 12-01 구역 색
                _ => Field.ChapterTint(S.Chapter),
            };
            Field.I.SetMap(mode == Mode.Survival && SurvivalRun.Cur != null ? SurvivalRun.Cur.con.map : Tables.Chapter(S.Chapter).mapSprite);   // 11-11 챕터 좀비 색에 맞춘 배경 판 (세모 나무 · 죽은 나무 · 황폐)
            Field.I.Tint(c);
        }

        // =====================================================================
        // 피해·처치
        // =====================================================================
        /// <summary>bossMul = 쏜 카피바라의 보스 피해 배율 (보급품 + 슬롯 강화)</summary>
        /// <summary>11-20 src = 피해 종류 (Src* — 차원 균열 중갑 변이 · 연쇄 번개/폭발이 또 번개를 부르지 않게)</summary>
        public const int SrcBullet = 0, SrcPierce = 1, SrcLaser = 2, SrcExplode = 3, SrcProc = 4, SrcMissile = 5;   // 11-20 검증 C-1: 미사일 폭발 = SrcMissile (드럼통 · 연쇄 폭발 = SrcExplode)

        public void Damage(Target t, double dmg, Vector2 from, double bossMul = 1, bool knock = true, int src = SrcBullet)
        {
            if (mode == Mode.Mine) { t.Hit(1, from, knock); return; }     // 광산 = 고정 피해 1 (11-20 치명타 · 연구 효과 없음)
            // 11-20 2차 업데이트: 치명타 → 보스(처형 · 프리즘 · 광전사의 뿔) / 일반(융단 폭격 · 화약통) → 빙결 · 감속 → 균열 중갑 → 맞음 → 번개 · 빙결 · 감속 (GameManager2.cs)
            double baseDmg = dmg;
            var run = mode == Mode.Survival ? SurvivalRun.Cur : null;   // 12-01 생존의 던전 한 판 버프
            double critPct = Tactics.CritChance + (run != null ? run.CritChance(SurvivalRun.hitType) : 0);
            bool crit = src != SrcProc && critPct > 0 && Random.value * 100 < critPct;
            if (crit) dmg *= Tactics.CritMul + (run != null ? run.CritDmg(SurvivalRun.hitType) : 0);
            var z = t as Zombie;
            if (z != null) dmg *= z.isBoss ? bossMul * BossPhaseMul(z) * Tactics.BossDmgMul : Tactics.NormalDmgMul;
            if (z != null && z.Frozen) dmg *= 1 + Tactics.FrostDmgPct / 100;   // 11-20 2차 수정: 빙결된 적 +10%
            if (z != null && z.Slowed && Tactics.SlowDmgPct > 0) dmg *= 1 + Tactics.SlowDmgPct / 100;   // 11-20 제압 사격: 감속된 적 +%
            if (mode == Mode.Rift) dmg *= ArmorMul(src, crit);
            if (run != null && z != null) { dmg = run.Modify(z, dmg, src, crit); if (dmg < 0) return; }   // 회피 · 방어막 = 피해 없음
            Fx.critHit = crit;
            t.Hit(dmg, from, knock);
            Fx.critHit = false;
            if (run != null && z != null) { z.runKnock = 1f; run.AfterHit(z, baseDmg, src, crit, bossMul); }
            if (z != null && src != SrcProc && src != SrcExplode) AfterHit(z, baseDmg);
        }

        public void OnTargetDead(Target t)
        {
            if (t is Zombie z)
            {
                S.statKills++;
                EventAdd(EvKill);           // 11-24 이벤트 미션: 어디서 잡아도
                CodexAdd(z.row);            // 11-20 좀비 도감: 어디서 잡아도
                if (mode != Mode.Mine) CorpseBlast(z);   // 11-20 연쇄 폭발
                if (mode == Mode.Rift) { RiftKilled(); return; }
                if (mode == Mode.Survival) { SurvKilled(z); return; }   // 12-01
                if (mode == Mode.Stage)
                {
                    double g = z.gold * Stats.GoldMul * (z.row != null && z.row.role == "보물" ? Tactics.TreasureGoldMul : 1);   // 11-20 보물 추적 (도적의 주머니는 GoldMul 에 — 방치 · 미션도)
                    Fx.I?.Money(z.Center, g, z.isBoss ? 5 : 2);
                    if (z.isBoss) { Speech.SayBoss("BossDie", z); S.statBossKills++; AdvanceStage(true); return; }
                    if (!bossPhase && !S.bossFarm) S.kills++;   // 반복 사냥 중엔 골드만
                    // 11-07: 처치마다 StageChanged(화면 전체 다시 그림)를 부르지 않음 — 진행 막대는 HUD 가 0.1초마다 갱신
                }
                else if (mode == Mode.Challenge || mode == Mode.Boss)
                {
                    int left = 0;
                    foreach (var o in Target.All) if (o.Alive) left++;
                    if (left == 0) EndDungeon(true);
                }
                else if (mode == Mode.Friend && z.isBoss)
                {
                    // 11-18 친구 던전: 보스를 잡으면 잠깐 뒤 다음 보스 · 마지막 보스면 이김
                    int left = 0;
                    foreach (var o in Target.All) if (o.Alive) left++;
                    if (left == 0) { if (friendSpawned < dungeonTotal) friendNextT = FriendNextDelay; else EndDungeon(true); }
                }
            }
            else if (t is Ore o && mode == Mode.Mine)
            {
                if (o.reward > 0)
                {
                    dungeonGems += o.reward;
                    Fx.I?.Text(o.Center + Vector2.up * 0.4f, "+" + o.reward.ToString("0.#"), new Color(0.5f, 0.85f, 1f), 40, 0.9f);
                }
                // 11-05 보상 있는 광석(다이아)을 모두 깨면 잠깐 뒤 자동으로 끝 (회색 바위 = 보상 0 은 안 셈)
                if (MineRewardLeft == 0 && mineDoneT <= 0) mineDoneT = MineDoneDelay;
            }
        }

        // =====================================================================
        // 강화
        // =====================================================================
        public bool TryUpgrade(int which, bool auto = false)
        {
            int lv = which == 0 ? S.lvAtk : which == 1 ? S.lvSpd : S.lvGold;
            double cost = Stats.Cost(lv);
            if (S.gold < cost) return false;
            S.gold -= cost;
            if (which == 0) S.lvAtk++; else if (which == 1) S.lvSpd++; else S.lvGold++;
            if (!S.tutorialDone) S.tutorialDone = true;
            upgradeHint = false;
            if (!auto) AudioManager.Play(AudioManager.Sfx.Upgrade);   // 자동강화는 조용히 (0.5초마다 울리면 시끄러움)
            Notify();
            return true;
        }

        // 자동강화 패키지 (10-30, 상품 auto_upgrade): 켜 두면 0.5초마다 공격·속도·돈 중 가장 싼 강화를 골드가 되는 만큼 하나씩
        float autoT;
        public bool AutoUpgradeOn => S.autoUpgrade && S.autoOn;

        void AutoUpgradeTick()
        {
            if (!AutoUpgradeOn) return;
            autoT += Time.unscaledDeltaTime;
            if (autoT < 0.5f) return;
            autoT = 0;
            int best = 0;
            double bestCost = double.MaxValue;
            int[] lv = { S.lvAtk, S.lvSpd, S.lvGold };
            for (int i = 0; i < 3; i++) { double c = Stats.Cost(lv[i]); if (c < bestCost) { bestCost = c; best = i; } }
            TryUpgrade(best, true);
        }

        /// <summary>HUD [자동강화]: 가졌으면 켜기/끄기, 아니면 구매</summary>
        public void AutoUpgradeButton()
        {
            if (!S.autoUpgrade) { Iap.Buy("auto_upgrade"); return; }
            S.autoOn = !S.autoOn;
            HUD.I?.Toast(S.autoOn ? L.T("자동강화 켬") : L.T("자동강화 끔"));
            Notify();
        }

        // =====================================================================
        // 기능 열림 (기획서 3장)
        // =====================================================================
        // 기능 열림 = Unlock_Roadmap 표 (Stage = 그 스테이지까지 가 봤으면, Gems_Or_Challenge = 다이아를 모았거나 도전을 깼으면)
        public bool Unlocked(string id)
        {
            var u = Tables.Unlock(id);
            if (u == null) return true;
            if (u.type == "Gems_Or_Challenge") return S.weaponUnlocked || S.challengeCleared.Count > 0 || S.gems >= u.value;
            return S.bestEver >= u.stageIdx;
        }
        /// <summary>잠겨 있을 때 토스트 글</summary>
        public string LockMsg(string id) { var u = Tables.Unlock(id); return u != null && u.lockMsg.Length > 0 ? L.T(u.lockMsg) : L.T("아직 열리지 않았습니다"); }

        public bool WeaponOpen => Unlocked("weapon");
        public bool SkinOpen => Unlocked("skin");
        public bool MenuOpen => Unlocked("mission");
        public bool MineOpen => Unlocked("mine");
        public bool FishOpen => Unlocked("supply");
        public bool BossRaidOpen => Unlocked("boss_raid");

        // =====================================================================
        // 총알: 뽑기 · 합성 · 장착 (기획서 6장)
        // =====================================================================
        public string Gacha()
        {
            double cost = Tables.C("GachaCost");
            if (S.gems < cost) return L.T("다이아가 부족합니다");
            int empty = S.inv.IndexOf(-1);
            if (empty < 0) return L.T("인벤토리가 가득 찼습니다");
            S.gems -= cost;
            S.inv[empty] = Tables.Code(0, Tables.RandomType(0));   // Merge_Weight 비중
            S.weaponUnlocked = true;
            AudioManager.Play(AudioManager.Sfx.Merge);
            S.SaveSoon();   // 11-12 다이아가 움직인 동작은 곧 저장소에 (아래 분해·구매·미션도)
            Notify();
            return null;
        }

        /// <summary>11-14 사용자 "같은 무기가 아니어도 합성": Global_Config Merge_Same_Grade 1 = 같은 등급이면 종류가 달라도 합성 · 0 = 같은 탄알끼리만(11-04)</summary>
        public static bool MergeAnyType => Tables.C("Merge_Same_Grade", 1) >= 0.5;
        /// <summary>두 총알을 합성할 수 있는 짝인지 (등급 · 종류 규칙만 — 최고 등급은 따로)</summary>
        public static bool CanMergePair(int ca, int cb) => ca >= 0 && cb >= 0 && (MergeAnyType ? Tables.GradeOf(ca) == Tables.GradeOf(cb) : ca == cb);

        /// <summary>인벤토리 a 칸을 b 칸에 겹치기: 합성할 수 있는 짝(CanMergePair)이면 한 단계 위 등급의 랜덤 종류로 합성.
        /// 11-04 요청_02: 등급이 같아도 종류가 다르면 합성 안 됨 → 11-14 같은 등급이면 종류가 달라도 합성 (Merge_Same_Grade)</summary>
        public string Merge(int a, int b)
        {
            if (a == b) return "";
            int ca = S.inv[a], cb = S.inv[b];
            if (ca < 0) return "";
            if (cb < 0) { S.inv[b] = ca; S.inv[a] = -1; Notify(); return null; }   // 빈칸으로 옮기기
            int g = Tables.GradeOf(ca);
            if (g != Tables.GradeOf(cb)) { S.inv[a] = cb; S.inv[b] = ca; Notify(); return null; }  // 등급 다르면 자리 바꾸기
            if (!CanMergePair(ca, cb)) return L.T("같은 탄알끼리만 합성할 수 있습니다");
            if (g >= Tables.MaxGrade) return L.T("최고 등급입니다");
            S.inv[a] = -1;
            S.inv[b] = Tables.Code(g + 1, Tables.RandomType(g + 1));   // 한 단계 위 등급, Merge_Weight 비중 (10-24: 일반탄 각 18% · 레이저/미사일 각 14%)
            S.statMerges++;
            CloverBonus();   // 11-20 행운의 클로버
            AudioManager.Play(AudioManager.Sfx.Merge);
            Notify();
            return null;
        }

        /// <summary>11-05 [일괄 합성] (추가 요청/UI 수정.png "조건이 맞는 1단계씩만"): 인벤토리의 합성할 수 있는 짝(11-14: 같은 등급) 두 개씩 한 번만 합성.
        /// 이번에 새로 나온 총알은 다시 합치지 않음(한 번 누르면 한 단계) · 장착 중인 총알 · 최고 등급은 빼고. 결과는 앞 칸에. 돌려줌 = 결과가 생긴 칸들</summary>
        public List<int> MergeAll()
        {
            var made = new List<int>();
            var snap = new List<int>(S.inv);
            var used = new bool[snap.Count];
            for (int i = 0; i < snap.Count; i++)
            {
                int c = snap[i];
                if (c < 0 || used[i] || Tables.GradeOf(c) >= Tables.MaxGrade) continue;
                for (int j = i + 1; j < snap.Count; j++)
                {
                    if (used[j] || !CanMergePair(c, snap[j])) continue;
                    used[i] = used[j] = true;
                    int g = Tables.GradeOf(c);
                    S.inv[j] = -1;
                    S.inv[i] = Tables.Code(g + 1, Tables.RandomType(g + 1));   // Merge 와 같은 규칙
                    S.statMerges++;
                    CloverBonus();
                    made.Add(i);
                    break;
                }
            }
            if (made.Count > 0) { AudioManager.Play(AudioManager.Sfx.Merge); Notify(); }
            return made;
        }

        /// <summary>11-05 [분해] 여러 개 고르기: 고른 인벤토리 칸들을 한 번에 분해 → 받은 다이아 합</summary>
        public double SalvageMany(IEnumerable<int> invIdx)
        {
            double sum = 0; int n = 0;
            foreach (int i in invIdx)
            {
                if (i < 0 || i >= S.inv.Count || S.inv[i] < 0) continue;
                sum += Tables.Grade(Tables.GradeOf(S.inv[i])).salvage;
                S.inv[i] = -1; n++;
            }
            if (n == 0) return 0;
            S.gems += sum;
            S.SaveSoon();
            AudioManager.Play(AudioManager.Sfx.Coin);
            HUD.I?.Bump(true);
            Notify();
            return sum;
        }

        /// <summary>인벤토리 총알 분해 → 다이아 (Grade_Enchant_Multiplier 의 Salvage_Gems_Reward)</summary>
        public string Salvage(int invIdx)
        {
            int c = S.inv[invIdx];
            if (c < 0) return "";
            double g = Tables.Grade(Tables.GradeOf(c)).salvage;
            S.inv[invIdx] = -1;
            S.gems += g;
            S.SaveSoon();
            AudioManager.Play(AudioManager.Sfx.Coin);
            HUD.I?.Bump(true);
            Notify();
            return null;
        }

        // =====================================================================
        // 총알 슬롯 강화 (Weapon_Enchant) — 장착 칸 3개마다 레벨, 다이아 + 골드, 성공 확률
        // =====================================================================
        /// <summary>ok = 성공 여부. 돌려주는 글 = 못 한 이유(null = 시도함)</summary>
        public string EnchantSlot(int slot, out bool ok)
        {
            ok = false;
            if (!Stats.SlotEnchantOn) return L.T("슬롯 강화는 없어졌습니다");   // 11-05 밤 제거
            int code = S.slots[slot];
            if (code < 0) return L.T("총알을 장착한 칸만 강화할 수 있습니다");
            int lv = S.slotLv[slot], max = Stats.SlotMax(slot);
            if (lv >= Tables.EnchantTop) return L.T("최고 강화입니다");
            if (lv >= max) return L.F("{0} 등급 총알은 +{1} 까지 — 더 높은 등급을 장착하세요", Tables.GradeName(Tables.GradeOf(code)), max);
            var e = Tables.Enchant(lv + 1);
            if (S.gems < e.gems) return L.T("다이아가 부족합니다");
            if (S.gold < e.gold) return L.T("골드가 부족합니다");
            S.gems -= e.gems;
            S.gold -= e.gold;
            ok = Random.value * 100 < e.rate;
            if (ok) S.slotLv[slot] = lv + 1;
            S.SaveSoon();
            AudioManager.Play(ok ? AudioManager.Sfx.Upgrade : AudioManager.Sfx.Fail);
            Notify();
            return null;
        }

        // =====================================================================
        // 보급품 (Supply_Collection) — 다이아로 사면 보유 효과(공격·속도·돈·보스 피해) 합산
        // =====================================================================
        public int BestChapter => S.bestEver / 5 + 1;
        public string BuySupply(int id)
        {
            var r = Tables.Supplies.Find(x => x.id == id);
            if (r == null) return "";
            if (S.supplies.Contains(id)) return L.T("이미 가진 보급품입니다");
            if (r.IsEvent) return L.T("이벤트에서만 얻을 수 있습니다");
            if (BestChapter < r.unlockChapter) return L.F("챕터 {0} 에서 열립니다", r.unlockChapter);
            if (S.gems < r.cost) return L.T("다이아가 부족합니다");
            S.gems -= r.cost;
            S.supplies.Add(id);
            S.SaveSoon();
            AudioManager.Play(AudioManager.Sfx.Upgrade);
            Notify();
            return null;
        }

        // =====================================================================
        // 상점: 다이아로 사는 골드 상자 (Shop_Products 의 Gems 가격, 'StageGold * 600' = 지금 스테이지 좀비 600마리 골드)
        // =====================================================================
        public string BuyShop(ShopRow r)
        {
            double price = Digits(r.priceValue);
            if (S.gems < price) return L.T("다이아가 부족합니다");
            int k = r.reward.IndexOf('*');
            double n = k >= 0 ? Digits(r.reward.Substring(k + 1)) : 600;
            double g = Stats.ZombieGold(S.stage) * n * Stats.GoldMul;
            S.gems -= price;
            S.gold += g;
            S.SaveSoon();
            AudioManager.Play(AudioManager.Sfx.Coin);
            HUD.I?.Bump(false);
            HUD.I?.Toast(L.T("골드") + " +" + Num.F(g));
            Notify();
            return null;
        }

        /// <summary>"100 다이아" → 100, "$1.99" → 1.99</summary>
        public static double Digits(string s)
        {
            var sb = new System.Text.StringBuilder();
            foreach (char ch in s ?? "")
            {
                if (char.IsDigit(ch) || ch == '.') sb.Append(ch);
                else if (ch == ',') continue;
                else if (sb.Length > 0) break;
            }
            return double.TryParse(sb.ToString(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var v) ? v : 0;
        }

        /// <summary>인벤토리 칸 → 장착 칸 (장착 칸에 있던 것은 인벤토리로)</summary>
        public string Equip(int invIdx, int slot)
        {
            int c = S.inv[invIdx];
            if (c < 0) return "";
            S.inv[invIdx] = S.slots[slot];
            S.slots[slot] = c;
            CompactSlots();
            Squad.I.Rebuild();
            Notify();
            return null;
        }

        /// <summary>장착 해제 (최소 1개는 장착해야 함)</summary>
        public string Unequip(int slot, int toInv = -1)
        {
            if (S.slots[slot] < 0) return "";
            int n = 0; foreach (var s in S.slots) if (s >= 0) n++;
            if (n <= 1) return L.T("최소 1개의 총알을 장착해야 합니다");
            if (toInv < 0) toInv = S.inv.IndexOf(-1);
            if (toInv < 0) return L.T("인벤토리가 가득 찼습니다");
            if (S.inv[toInv] >= 0) return L.T("빈 칸에만 놓을 수 있습니다");
            S.inv[toInv] = S.slots[slot];
            S.slots[slot] = -1;
            CompactSlots();
            Squad.I.Rebuild();
            Notify();
            return null;
        }

        public void SwapSlots(int a, int b)
        {
            (S.slots[a], S.slots[b]) = (S.slots[b], S.slots[a]);
            CompactSlots();
            Squad.I.Rebuild();
            Notify();
        }

        /// <summary>리더 칸(0)이 비지 않게 앞으로 당긴다</summary>
        void CompactSlots()
        {
            var l = new List<int>();
            foreach (var s in S.slots) if (s >= 0) l.Add(s);
            for (int i = 0; i < S.slots.Count; i++) S.slots[i] = i < l.Count ? l[i] : -1;
        }

        // =====================================================================
        // 쿠폰 (11-12): Coupon_List 표(Table/Coupon.xlsx) — 서버 없이 앱 안 표로 확인 · 같은 쿠폰은 세이브(클라우드)마다 한 번
        //   Code(대소문자 · 띄어쓰기 무시) · Reward_Type(Gems · Gold) · Reward_Value · Start_Date/End_Date(yyyy-MM-dd, 폰 날짜 · 비우면 제한 없음)
        //   새 쿠폰은 표에 줄만 더하면 되지만 앱 안 표라 업데이트에 실어야 폰에 들어감
        // =====================================================================
        public static string CouponKey(string code) => (code ?? "").Replace(" ", "").Replace("-", "").Trim().ToUpperInvariant();

        /// <summary>쿠폰 쓰기 — 성공이면 null + reward 에 받은 글자, 실패면 안내 글자</summary>
        public string UseCoupon(string code, out string reward)
        {
            reward = null;
            string key = CouponKey(code);
            if (key.Length == 0) return L.T("쿠폰 번호를 넣어 주세요");
            Tables.Row row = null;
            foreach (var r in Tables.ReadTable("Coupon_List")) if (CouponKey(r.S("Code")) == key) { row = r; break; }
            if (row == null) return L.T("없는 쿠폰 번호입니다");
            if (S.coupons.Contains(key)) return L.T("이미 사용한 쿠폰입니다");
            string today = DateTime.Now.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
            string from = row.S("Start_Date"), to = row.S("End_Date");
            if (from.Length > 0 && string.CompareOrdinal(today, from) < 0) return L.T("아직 사용할 수 없는 쿠폰입니다");
            if (to.Length > 0 && string.CompareOrdinal(today, to) > 0) return L.T("기간이 지난 쿠폰입니다");
            double v = row.D("Reward_Value");
            string type = row.S("Reward_Type");
            if (v <= 0) return L.T("없는 쿠폰 번호입니다");
            if (type == "Gems") { S.gems += v; reward = L.T("다이아") + " " + v.ToString("N0", System.Globalization.CultureInfo.InvariantCulture); }
            else if (type == "Gold") { S.gold += v; reward = L.T("골드") + " " + Num.F(v); }
            else return L.T("없는 쿠폰 번호입니다");
            S.coupons.Add(key);
            S.SaveSoon();
            AudioManager.Play(AudioManager.Sfx.Upgrade);
            Notify();
            Debug.Log($"[Coupon] {key} → {type} {v}");
            return null;
        }

        // =====================================================================
        // 스킨 (기획서 7.1 — 가진 스킨 능력치는 전부 합산)
        // =====================================================================
        public string BuySkin(int id)
        {
            var r = Tables.Skins.Find(x => x.id == id);
            if (r == null) return "";
            if (S.skins.Contains(id)) { S.skin = id; Squad.I.SetSkin(id); Notify(); return null; }
            if (r.IsEvent) return L.T("이벤트에서만 얻을 수 있습니다");
            if (S.gems < r.price) return L.T("다이아가 부족합니다");
            S.gems -= r.price;
            S.skins.Add(id);
            S.skin = id;
            S.SaveSoon();
            Squad.I.SetSkin(id);
            AudioManager.Play(AudioManager.Sfx.Upgrade);
            Notify();
            return null;
        }

        // =====================================================================
        // 버프 (광고 5분, 연속 시청 시 시간 누적, 재시청 대기 12초)
        // =====================================================================
        public string Buff(bool atk)
        {
            S.ClampTimers();
            double now = SaveData.NowD;
            double cool = atk ? S.buffAtkCool : S.buffGoldCool;
            if (cool > now) return L.F("{0}초 뒤에 다시 볼 수 있습니다", Math.Ceiling(cool - now));
            var b = Tables.Buff(atk ? "buff_atk" : "buff_gold");
            AdService.Show(b.id, () =>
            {
                // 연속 시청 = 시간 누적 (최대 Max_Stack_Sec 까지)
                double t = SaveData.NowD;
                double cap = b.maxStack > 0 ? t + b.maxStack : double.MaxValue;
                if (atk) { S.buffAtkEnd = Math.Min(Math.Max(S.buffAtkEnd, t) + b.duration, cap); S.buffAtkCool = t + b.cooldown; }
                else { S.buffGoldEnd = Math.Min(Math.Max(S.buffGoldEnd, t) + b.duration, cap); S.buffGoldCool = t + b.cooldown; }
                Notify();
            });
            return null;
        }

        // =====================================================================
        // 미션 (기획서 10.1 — 단계별 반복)
        // =====================================================================
        /// <summary>미션 진행 값 (Mission_Master 의 Save_Stat_Key)</summary>
        public long MissionValue(int i) => Tables.Missions[i].statKey switch
        {
            "statKills" => S.statKills, "statStages" => S.statStages, "statMines" => S.statMines,
            "statBossKills" => S.statBossKills, "statMerges" => S.statMerges, _ => 0
        };

        // 처치 미션 목표는 몰려오기 배수만큼 (좀비가 Horde_Mul 배로 많아져도 단계 속도는 그대로)
        public long MissionTarget(int i)
        {
            long t = Tables.MissionTarget(i, S.missionTier[i]);
            return Tables.Missions[i].statKey == "statKills" ? (long)Math.Round(t * (double)HordeMul) : t;
        }
        public bool MissionDone(int i) => Tables.MissionDone(i, S.missionTier[i]);

        // 보상 = 다이아로 친 값(Mission_Master). 10-24 사용자 요청: 한 번에 한 종류만 — 단계마다 골드 → 다이아 → 골드 … 번갈아.
        // 두 단계를 합친 양은 예전(다이아 Mission_Gem_Ratio 30% + 골드 70%)과 같게: 다이아 차례 = 값 x 0.3 x 2, 골드 차례 = 값 x 0.7 x 2.
        // 골드 1다이아어치 = 지금 스테이지 좀비 Gem_Gold_Kills(6)마리 골드 x 돈 배율 (상점 골드 상자 100다이아 = 600마리와 같은 비율)
        static double GemRatio => Tables.C("Mission_Gem_Ratio", 0.3);
        /// <summary>이번 단계 보상이 다이아인지 (짝수 단계 0·2·4… = 골드, 홀수 = 다이아)</summary>
        public bool MissionIsGem(int i) => S.missionTier[i] % 2 == 1;
        public double MissionGems(int i) => MissionIsGem(i) ? Math.Max(1, Math.Round(Tables.MissionReward(i, S.missionTier[i]) * GemRatio * 2)) : 0;
        public double MissionGold(int i) => MissionIsGem(i) ? 0 : Tables.MissionReward(i, S.missionTier[i]) * (1 - GemRatio) * 2 * Tables.C("Gem_Gold_Kills", 6) * Stats.ZombieGold(S.stage) * Stats.GoldMul;
        /// <summary>[받기] 버튼·토스트 글자: "다이아 N" 또는 "골드 M"</summary>
        public string MissionRewardText(int i) => MissionIsGem(i) ? $"{L.T("다이아")} {Num.Gem(MissionGems(i))}" : $"{L.T("골드")} {Num.F(MissionGold(i))}";

        public bool MissionReady(int i) => !MissionDone(i) && MissionValue(i) >= MissionTarget(i);

        public string ClaimMission(int i)
        {
            if (MissionDone(i)) return L.T("모든 단계를 끝냈습니다");
            if (!MissionReady(i)) return L.T("아직 달성하지 못했습니다");
            bool gem = MissionIsGem(i);
            double gems = MissionGems(i), gold = MissionGold(i);
            S.gems += gems;
            S.gold += gold;
            S.missionTier[i]++;
            S.SaveSoon();
            AudioManager.Play(AudioManager.Sfx.Coin);
            HUD.I?.Bump(gem);
            HUD.I?.Toast(gem ? L.T("다이아") + " +" + Num.Gem(gems) : L.T("골드") + " +" + Num.F(gold));
            Notify();
            return null;
        }

        // =====================================================================
        // 광고 무료 다이아 (상점 · 하루 AdGems_Daily 번, 한 번에 AdGems_Amount)
        // =====================================================================
        public int AdGemsLeft { get { S.RefreshDaily(); return Math.Max(0, (int)Tables.C("AdGems_Daily", 3) - S.adGemUsed); } }

        public string AdGems()
        {
            if (AdGemsLeft <= 0) return L.T("오늘은 다 받았습니다 (내일 다시)");
            AdService.Show("free_gems", () =>
            {
                double g = Tables.C("AdGems_Amount", 40);
                S.adGemUsed++;
                S.gems += g;
                AudioManager.Play(AudioManager.Sfx.Coin);
                HUD.I?.Bump(true);
                HUD.I?.Toast(L.T("다이아") + " +" + Num.Gem(g));
                S.Save();
                Notify();
            });
            return null;
        }

        public bool AnyMissionReady { get { for (int i = 0; i < Tables.Missions.Count; i++) if (MissionReady(i)) return true; return false; } }

        // =====================================================================
        // 11-18 무료 총알 (상점 무료 탭 · 하루 AdBullets_Daily 번, 한 번에 D 등급 AdBullets_Amount 개 = 뽑기와 같은 비중)
        //   기획(업데이트/1차 업데이트): 인벤토리가 꽉 차 있으면 "꽉 찼다" 알림 + 광고 횟수는 줄어듦 → 들어갈 자리만큼만 받고 나머지는 사라짐
        //   11-18 2차: 광고 1번에 1개 · 꽉 차 있으면 광고 전에 알림만 (AdBullets_FullBlock 0 = 1차처럼 광고 진행·횟수 차감)
        // =====================================================================
        public int AdBulletsLeft { get { S.RefreshDaily(); return Math.Max(0, Tables.Ci("AdBullets_Daily") - S.adBulletUsed); } }

        public string AdBullets()
        {
            if (AdBulletsLeft <= 0) return L.T("오늘은 다 받았습니다 (내일 다시)");
            // 11-18 2차 사용자 "광고 보기 전에 (인벤토리가 꽉 차있으면 보상을 받을 수 없습니다.) 토스트" — AdBullets_FullBlock 1 = 광고 안 나옴 · 횟수 그대로
            if (S.inv.IndexOf(-1) < 0)
            {
                string full = L.T("인벤토리가 꽉 차있으면 보상을 받을 수 없습니다.");
                if (Tables.C("AdBullets_FullBlock", 1) >= 0.5) return full;
                HUD.I?.Toast(full);
            }
            AdService.Show("free_bullets", () => GiveAdBullets());
            return null;
        }

        /// <summary>광고를 본 뒤: 횟수 +1 → 빈 인벤토리 칸에 D 등급 총알 (돌려주는 값 = 받은 개수)</summary>
        public int GiveAdBullets()
        {
            S.adBulletUsed++;
            int n = Math.Max(1, Tables.Ci("AdBullets_Amount")), got = 0;
            for (int i = 0; i < n; i++)
            {
                int e = S.inv.IndexOf(-1);
                if (e < 0) break;
                S.inv[e] = Tables.Code(0, Tables.RandomType(0));
                got++;
            }
            if (got > 0) { S.weaponUnlocked = true; AudioManager.Play(AudioManager.Sfx.Merge); }
            HUD.I?.Toast(got == n ? L.F("총알 {0}개를 인벤토리에 넣었습니다", got)
                       : got == 0 ? L.T("인벤토리가 꽉 차 있어 총알을 받지 못했습니다")
                       : L.F("인벤토리가 꽉 차서 총알 {0}개만 받았습니다", got));
            S.SaveSoon();
            Notify();
            return got;
        }

        // =====================================================================
        // 11-18 카피친구 · 친구 던전 (업데이트/1차 업데이트/261118.pptx)
        //   친구 던전에서 보스 FriendDgn_Bosses 마리를 FriendDgn_Time 초 안에 모두 잡으면 카피친구 카드 → 친구마다 카드를 모아 레벨 업(최대 Friend_Level 줄 수)
        //   던전 N 단계 = 스테이지 N x FriendDgn_Stage_Mul 번째의 체력 (1:2, 던전 1 = 1-2) · 하루 무료 FriendDgn_Tickets + 광고 FriendDgn_Ad_Daily
        //   지면 티켓은 돌아오지 않음 · 깬 단계 아래로는 언제든 골라서 다시 (◀ ▶)
        // =====================================================================
        public bool FriendOpen => Unlocked("friend");
        public int friendRunLv, friendSpawned;
        float friendNextT;
        const float FriendNextDelay = 0.7f;
        readonly List<int> friendReward = new();
        public IReadOnlyList<int> FriendReward => friendReward;

        /// <summary>고를 수 있는 가장 높은 단계 = 깬 단계 + 1</summary>
        public int FriendTopLv => S.friendBest + 1;
        /// <summary>지금 고른 단계 (고른 적이 없으면 다음 단계)</summary>
        public int FriendSelLv => S.friendSel > 0 ? Math.Min(S.friendSel, FriendTopLv) : FriendTopLv;
        /// <summary>◀ ▶ (1 ~ 깬 단계 + 1)</summary>
        public void FriendSelect(int lv)
        {
            lv = Mathf.Clamp(lv, 1, FriendTopLv);
            S.friendSel = lv == FriendTopLv ? 0 : lv;
            Notify();
        }
        public int FriendAdLeft { get { S.RefreshDaily(); return Math.Max(0, Tables.Ci("FriendDgn_Ad_Daily") - S.friendAdUsed); } }
        public int FriendTickets { get { S.RefreshDaily(); return S.friendTickets; } }

        /// <summary>입장: 무료 입장이 남았으면 그걸 쓰고, 없으면 광고 보고 (하루 FriendDgn_Ad_Daily 번)</summary>
        public string StartFriend()
        {
            if (!FriendOpen) return LockMsg("friend");
            if (mode != Mode.Stage) return L.T("지금은 들어갈 수 없습니다");
            int lv = FriendSelLv;
            if (FriendTickets > 0)
            {
                S.friendTickets--;
                BeginFriend(lv);
                return null;
            }
            if (FriendAdLeft <= 0) return L.T("오늘 입장을 다 썼습니다");
            AdService.Show("friend_dungeon", () => { S.friendAdUsed++; BeginFriend(lv); });
            return null;
        }

        void BeginFriend(int lv)
        {
            BeginDungeon(Mode.Friend, Mathf.Max(5f, Tables.Cf("FriendDgn_Time")));
            friendRunLv = lv;
            friendSpawned = 0;
            friendNextT = 0;
            friendReward.Clear();
            dungeonTotal = Math.Max(1, Tables.Ci("FriendDgn_Bosses"));
            EventAdd(EvFriend);   // 11-24 입장(무료 · 광고)할 때 셈
            S.SaveSoon();
            SpawnFriendBoss();
            HUD.I?.Banner(L.F("친구 던전 Lv.{0}", lv), new Color(1f, 0.8f, 0.45f));
        }

        void SpawnFriendBoss()
        {
            friendNextT = 0;
            if (mode != Mode.Friend || dungeonOver || friendSpawned >= dungeonTotal) return;
            int idx = Tables.FriendDgnStage(friendRunLv);
            var r = Tables.Zombie(Tables.FriendDgnBoss(friendRunLv, friendSpawned));
            float sc = Mathf.Max(1.5f, Tables.Stage(idx / 5 * 5 + 4).bossScale);
            var z = Zombie.Spawn(r, Field.I.RandomRoad(0.5f, 0.62f, 1.4f), Tables.FriendDgnHp(friendRunLv), 0, sc, true, PickTint(idx / 5 + 1, true));
            z.standStill = true;
            friendSpawned++;
            AudioManager.Play(AudioManager.Sfx.BossAppear);
            if (friendSpawned > 1) HUD.I?.Banner(L.F("보스 {0}/{1}", friendSpawned, dungeonTotal), new Color(1f, 0.55f, 0.4f));
        }

        /// <summary>남은 보스 (지금 싸우는 것 포함)</summary>
        public int FriendBossLeft { get { int n = dungeonTotal - friendSpawned; foreach (var t in Target.All) if (t.Alive) n++; return n; } }

        /// <summary>이긴 단계의 카드 = FriendDgnCards 장, 그 단계에서 나오는 친구(Unlock_Dgn_Lv 이하) 중 Weight 비중으로</summary>
        public static List<int> RollFriendCards(int lv)
        {
            var pool = Tables.FriendsAt(lv);
            var got = new List<int>();
            if (pool.Count == 0) return got;
            double sum = 0; foreach (var f in pool) sum += f.weight;
            int n = Tables.FriendDgnCards(lv);
            for (int i = 0; i < n; i++)
            {
                double x = UnityEngine.Random.value * sum;
                var pick = pool[^1];
                foreach (var f in pool) { if (x < f.weight) { pick = f; break; } x -= f.weight; }
                got.Add(pick.id);
            }
            return got;
        }

        /// <summary>카드 넣기: 처음 얻은 친구 = Lv.1 (카드 1장), 이미 있으면 모아 둠 · 깬 단계 기록</summary>
        public void GiveFriendCards(IEnumerable<int> ids, int lv)
        {
            foreach (var id in ids)
            {
                int i = id - 1;
                if (i < 0) continue;
                while (S.friendLv.Count <= i) { S.friendLv.Add(0); S.friendCards.Add(0); }
                if (S.friendLv[i] <= 0) S.friendLv[i] = 1; else S.friendCards[i]++;
            }
            if (lv > S.friendBest) { S.friendBest = lv; S.friendSel = 0; }
            S.SaveSoon();
        }

        public FriendRow Friend(int id) => Tables.Friends.Find(f => f.id == id);
        /// <summary>레벨 업할 수 있음 (가졌고 · 최대가 아니고 · 다음 레벨 카드가 모임)</summary>
        public bool FriendReady(FriendRow r) { int lv = Stats.FriendLv(r); return lv > 0 && lv < Tables.FriendMaxLv && Stats.FriendCards(r) >= Tables.FriendNeed(r, lv + 1); }
        public bool AnyFriendReady { get { foreach (var r in Tables.Friends) if (FriendReady(r)) return true; return false; } }

        public string FriendLevelUp(int id)
        {
            var r = Friend(id);
            if (r == null) return L.T("없는 친구입니다");
            int lv = Stats.FriendLv(r);
            if (lv <= 0) return L.F("친구 던전 Lv.{0} 부터 만날 수 있어요", r.unlockLv);
            if (lv >= Tables.FriendMaxLv) return L.T("최대 레벨입니다");
            int need = Tables.FriendNeed(r, lv + 1);
            if (Stats.FriendCards(r) < need) return L.F("카드가 부족합니다 ({0}/{1})", Stats.FriendCards(r), need);
            S.friendCards[id - 1] -= need;
            S.friendLv[id - 1] = lv + 1;
            AudioManager.Play(AudioManager.Sfx.Upgrade);
            S.SaveSoon();
            Notify();
            return null;
        }

        // =====================================================================
        // 던전 공통
        // =====================================================================
        /// <summary>도전할 수 있는 가장 낮은 챕터 (지금 챕터까지, 이미 깬 챕터 제외). 없으면 0</summary>
        public int ChallengeChapter
        {
            get
            {
                for (int c = 1; c <= S.Chapter; c++) if (!S.challengeCleared.Contains(c)) return c;
                return 0;
            }
        }

        public string StartChallenge()
        {
            int ch = ChallengeChapter;
            if (ch == 0) return L.T("다음 챕터에서 새 도전이 열립니다");
            var row = Tables.Challenge(ch);
            BeginDungeon(Mode.Challenge, row.time);
            dungeonChapter = ch;
            int n = row.count;
            double hp = row.hp;
            for (int i = 0; i < n; i++)
            {
                var r = PickZombie(ch, 100000 + ch);   // 도전도 3~5종 (스테이지와 다른 번호)
                // 멀리(오른쪽)에 많이: AI 가 가까운 것만 쫓으면 동선이 낭비되도록
                var p = Field.I.RandomRoad(i < n / 3 ? 0.55f : 0.15f, 1f, 0.6f);
                var z = Zombie.Spawn(r, p, hp * r.hpMul, 0, tint: PickTint(ch, false));
                z.standStill = true;
            }
            dungeonTotal = n;
            HUD.I?.Banner(L.F("도전 {0} — 모두 처치!", ch), new Color(1f, 0.85f, 0.4f));
            return null;
        }

        public string StartMine()
        {
            if (!MineOpen) return LockMsg("mine");
            S.RefreshDaily();
            if (S.mineTickets <= 0) return L.T("오늘 티켓을 다 썼습니다");
            S.mineTickets--;
            S.statMines++;
            EventAdd(EvMine);
            BeginDungeon(Mode.Mine, Tables.Cf("MineTime"));
            dungeonGems = 0;
            mineDoneT = 0;
            // Mine_Ore_Spec 줄마다 Spawn_Count 개 (Spawn_X_Near~Far: 0 = 분대 바로 앞 ~ 1 = 오른쪽 끝), 보상 x Mine_Scaling 배율
            // 큰 보석 = 오른쪽 끝(멀리) 밀집, 작은 보석 = 곳곳, 회색 바위 = 분대 가까이(AI 가 먼저 때리는 함정)
            double mul = Tables.MineMul(S.Chapter);
            foreach (var o in Tables.Ores)
                for (int i = 0; i < o.count; i++) Ore.Spawn(o, Field.I.RandomRoad(o.near, o.far, o.scale >= 1 ? 0.7f : 0.6f), mul);
            HUD.I?.Banner(L.T("비밀던전"), new Color(0.5f, 0.85f, 1f));
            return null;
        }

        public string StartBossRaid()
        {
            if (!BossRaidOpen) return LockMsg("boss_raid");
            S.RefreshDaily();
            if (S.bossTickets <= 0) return L.T("오늘 티켓을 다 썼습니다");
            S.bossTickets--;
            EventAdd(EvBoss);
            var row = Tables.BossRaid(S.bossLv);
            BeginDungeon(Mode.Boss, row.time);
            var r = Tables.Zombie(string.IsNullOrEmpty(row.bossId) ? "ogre" : row.bossId);
            var z = Zombie.Spawn(r, Field.I.RandomRoad(0.5f, 0.62f, 1.4f), row.hp, 0, row.scale, true, PickTint(Mathf.Max(1, row.recChapter), true));
            z.standStill = true;
            dungeonTotal = 1;
            AudioManager.Play(AudioManager.Sfx.BossAppear);
            HUD.I?.Banner(L.F("보스 던전 Lv.{0}", S.bossLv + 1), new Color(1f, 0.4f, 0.3f));
            return null;
        }

        void BeginDungeon(Mode m, float time)
        {
            EndTravel();
            advancing = false;
            Fx.I?.FlushMoney();
            ClearTargets();
            mode = m;
            dungeonTime = time + (m != Mode.Mine ? Tactics.TimeBonus : 0);   // 11-20 모래시계 · 약점 포착 (광산 제외)
            dungeonOver = false;
            bossPhase = false; boss = null;
            Squad.I.ResetPosition();
            RefillBase();   // 11-20 본진
            ApplyTint();
            StageChanged?.Invoke();
        }

        /// <summary>비밀던전에 남은 보상 있는 광석 수</summary>
        public int MineRewardLeft { get { int n = 0; foreach (var t in Target.All) if (t is Ore o && o.Alive && o.reward > 0) n++; return n; } }
        const float MineDoneDelay = 0.8f;   // 마지막 +다이아 글자를 보고 끝나게
        float mineDoneT;

        void DungeonTick(float dt)
        {
            if (dungeonOver) return;
            if (mode == Mode.Survival) { SurvivalTick(dt); return; }   // 12-01 GameManagerSurvival.cs
            if (mode == Mode.Mine && mineDoneT > 0)
            {
                mineDoneT -= dt;
                if (mineDoneT <= 0) { EndDungeon(true); return; }
            }
            if (mode == Mode.Friend && friendNextT > 0)
            {
                friendNextT -= dt;
                if (friendNextT <= 0) SpawnFriendBoss();
            }
            if (mode == Mode.Rift && riftNextT > 0)
            {
                riftNextT -= dt;
                if (riftNextT <= 0) NextRiftWave();
            }
            dungeonTime -= dt;
            if (dungeonTime <= 0)
            {
                dungeonTime = 0;
                EndDungeon(mode == Mode.Mine);   // 광산은 시간 끝 = 정상 종료
            }
        }

        public int DungeonLeft { get { int n = 0; foreach (var t in Target.All) if (t.Alive) n++; return n; } }

        void EndDungeon(bool win)
        {
            if (dungeonOver) return;
            dungeonOver = true;
            double reward = 0;
            string title;
            if (mode == Mode.Challenge) { title = win ? L.F("도전 {0} 성공!", dungeonChapter) : FailTitle; if (win) reward = Tables.Challenge(dungeonChapter).reward; }
            else if (mode == Mode.Mine) { title = L.T("채굴 끝!"); reward = Math.Round(dungeonGems, 1); }
            else if (mode == Mode.Rift) { EndRift(win); return; }   // 11-20 GameManager2.cs
            else if (mode == Mode.Survival) { EndSurvival(win); return; }   // 12-01
            else if (mode == Mode.Friend)
            {
                // 11-18 이기면 카드를 여기서 정해 결과 창에 보여 주고, [받기] 때 넣음 · 지면 티켓은 돌아오지 않음 (기획 6번)
                title = win ? L.F("친구 던전 Lv.{0} 성공!", friendRunLv) : FailTitle;
                friendReward.Clear();
                if (win) friendReward.AddRange(RollFriendCards(friendRunLv));
                AudioManager.Play(win ? AudioManager.Sfx.Victory : AudioManager.Sfx.Fail);
                HUD.I?.ShowFriendResult(title, win, friendReward);
                return;
            }
            else { title = win ? L.T("보스 처치!") : FailTitle; if (win) reward = Tables.BossRaid(S.bossLv).reward; }
            AudioManager.Play(win ? AudioManager.Sfx.Victory : AudioManager.Sfx.Fail);
            HUD.I?.ShowResult(title, win, reward);
        }

        /// <summary>결과 창에서 받기 (광고 = 배율)</summary>
        public void ClaimDungeon(double reward, bool win)
        {
            if (mode == Mode.Friend)
            {
                if (win) GiveFriendCards(friendReward, friendRunLv);
                friendReward.Clear();
                // 11-20 밸런스 의견 "친구 던전을 못 깨면 이전 단계 선택": 지면 바로 앞 단계를 골라 둠 (던전 창 화살표로 다시 바꿀 수 있음)
                if (!win && friendRunLv > 1)
                {
                    FriendSelect(friendRunLv - 1);
                    HUD.I?.Toast(L.F("다음 입장은 Lv.{0} 으로 골라 두었어요 (던전 창 화살표로 바꿀 수 있어요)", friendRunLv - 1));
                }
            }
            else if (mode == Mode.Survival) { }   // 12-01 보상은 이긴 순간에 줌 (EndSurvival)
            else if (mode == Mode.Rift) ClaimRift(reward, win);   // 11-20 파편 (광고 = 배율) · 첫 돌파 보너스
            else if (win || mode == Mode.Mine)
            {
                S.gems += reward;
                if (mode == Mode.Challenge && win && !S.challengeCleared.Contains(dungeonChapter)) S.challengeCleared.Add(dungeonChapter);
                if (mode == Mode.Boss && win) { S.bossLv++; S.statBossKills++; }
            }
            ExitDungeon();
        }

        public void ExitDungeon()
        {
            CloseSurvival();   // 12-01
            ClearTargets();
            mode = Mode.Stage;
            dungeonOver = false;
            Squad.I.ResetPosition();
            RefillBase();
            ApplyTint();
            S.Save();
            StageChanged?.Invoke();
            Notify();
        }

        public void ClearTargets()
        {
            spawnQueue.Clear();
            foreach (var t in Target.All.ToArray()) if (t) Destroy(t.gameObject);
            Target.All.Clear();
            Bullet.ClearAll();
        }

        // =====================================================================
        // 방치 보상 (11-04): 게임을 끄거나 백그라운드에 두는 동안에도 마지막 스테이지에서 사냥한 셈 치고 골드를 줌
        //   초당 골드 = 처치 속도 x 그 스테이지 좀비 골드 x 돈 배율(버프 뺌) x Offline_Rate
        //   처치 속도 = min(분대 초당 피해 ÷ 좀비 체력, 1 ÷ 등장 간격) — balance_sim.py 반복 사냥과 같은 식
        //   비운 시간은 Offline_MaxHours 까지 · Offline_MinMinutes 보다 짧으면 안 줌(광고·결제 창으로 잠깐 나간 것)
        // =====================================================================
        public double OfflineGoldPerSec
        {
            get
            {
                var st = Tables.Stage(S.stage);
                double hp = Stats.ZombieHp(S.stage);
                double byDps = hp > 0 ? Stats.SquadDps() / hp : 0;
                double bySpawn = 1.0 / Math.Max(0.05, st.spawn);
                return Math.Min(byDps, bySpawn) * Stats.ZombieGold(S.stage) * Stats.GoldMulBase * (Tables.C("Offline_Rate", 0.5) + Tactics.OfflineRatePct / 100);   // 11-20 보급 최적화
            }
        }

        public static double OfflineMaxSec => (Tables.C("Offline_MaxHours", 8) + Tactics.OfflineHours) * 3600;   // 11-20 보급 최적화

        bool offlineReady;   // 첫 프레임 뒤(HUD 다 만든 뒤)부터

        /// <summary>마지막 저장 시각부터 지금까지 오래 비웠으면 방치 보상 창 (true = 창 띄움). 한 번 계산하면 소진(두 번 안 줌).
        /// 11-12: 지난번에 창만 띄우고 못 받은 시간(S.offlinePendingSec — 창이 뜬 채로 앱이 꺼짐)이 있으면 그것도 같이</summary>
        public bool CheckOffline()
        {
            if (!offlineReady || HUD.I == null) return false;
            long last = S.loadedLastSeen > 0 ? S.loadedLastSeen : S.lastSeen;
            S.loadedLastSeen = 0;
            S.lastSeen = Math.Max(S.lastSeen, SaveData.Now);   // 11-07 앞으로만 (시간을 뒤로 돌려도 줄지 않음)
            long away = last > 0 ? SaveData.Now - last : 0;
            if (away < Tables.C("Offline_MinMinutes", 5) * 60) away = 0;   // 잠깐 나갔다 옴 · 기기 시간을 뒤로 돌린 경우(음수)
            double pend = OfflinePopup.OpenUnclaimed ? 0 : S.offlinePendingSec;   // 창이 떠 있으면 창이 그 시간을 이미 들고 있음
            double sec = Math.Min(away + pend, OfflineMaxSec);
            if (sec <= 0 || OfflineGoldPerSec * sec <= 0) return false;
            OfflinePopup.Show(away, sec);
            return true;
        }

        System.Collections.IEnumerator OfflineAtStart()
        {
            yield return null;   // HUD 가 다 만들어진 뒤
            offlineReady = true;
            if (SaveData.LoadedFromBackup) { SaveData.LoadedFromBackup = false; HUD.I?.Toast(L.T("세이브를 읽지 못해 예비 세이브로 불러왔습니다")); }
            if (CloudSync.pendingToast != null) { HUD.I?.Toast(CloudSync.pendingToast); CloudSync.pendingToast = null; }
            CheckOffline();
            CheckAttend(true);   // 방치 보상 창 위에 출석 창 (출석부터 받고 → 방치 보상)
            CloudSync.AutoStart();   // 11-07 클라우드: 연결해 둔 기기면 자동 로그인 → 클라우드와 맞춤
            AppUpdateCheck.Start();  // 11-12 새 버전이 있으면 다른 창이 닫힌 뒤 [업데이트] 창 (실행에 한 번)
        }

        // =====================================================================
        // 출석 (11-04): 하루 한 번(기기 날짜) 접속 창 — Attend_Gems_1·2·3 다이아를 차례로, 다 받으면 1일차부터 다시 (11-14 7일: 100·200·300·500·700·1000·1500)
        //   빠진 날이 있어도 끊기지 않고 다음 칸 · 처음 켠 날부터 · 스테이지 화면에서만(던전 중엔 끝난 뒤)
        // =====================================================================
        public static int AttendDays => Math.Max(1, Tables.Ci("Attend_Days"));
        public static double AttendGems(int i) => Tables.C("Attend_Gems_" + (i + 1), 100 * (i + 1));

        /// <summary>오늘 출석을 아직 안 받았으면 출석 창 (true = 띄움). overPopups = 다른 창이 떠 있어도 (켤 때·돌아올 때)</summary>
        public bool CheckAttend(bool overPopups)
        {
            if (!offlineReady || HUD.I == null || S.AttendToday) return false;
            if (mode != Mode.Stage) return false;   // 11-04 밤: 처음 켰을 때부터 (전엔 첫 강화·메뉴 열린 뒤부터라 처음엔 안 떴음)
            var cur = HUD.I.Get<AttendPopup>();
            if (cur != null && cur.gameObject.activeSelf) return false;
            if (!overPopups && HUD.I.PopupOpen) return false;
            AttendPopup.Show();
            return true;
        }

        /// <summary>오늘 출석 받기: 다이아 지급 · 받은 칸 번호(0부터) 돌려줌, 이미 받았으면 -1</summary>
        public int ClaimAttend()
        {
            if (S.AttendToday) return -1;
            int i = S.attendCount % AttendDays;
            S.gems += AttendGems(i);
            S.attendCount++;
            S.attendDay = SaveData.Today;
            S.Save();
            Notify();
            return i;
        }

        void OnApplicationPause(bool p)
        {
            if (p) { Fx.I?.FlushMoney(); S.Save(); }
            else { CheckOffline(); CheckAttend(true); }   // 백그라운드에서 돌아옴 — 나갈 때 저장한 시각부터 (켤 때 불리는 것은 offlineReady 전이라 무시)
        }
        void OnApplicationQuit() { Fx.I?.FlushMoney(); S.Save(); }
    }
}

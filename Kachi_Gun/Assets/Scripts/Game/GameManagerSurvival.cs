using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace KachiGun
{
    /// <summary>
    /// 12-01 4차 업데이트 생존의 던전 (업데이트/4차 업데이트/생존의_던전_기획서.md + 사용자 의견) — 입장 · 웨이브 · 보스 · 보상 (한 판 버프 = SurvivalRun.cs)
    ///   30-1 에 열림 · 구역 10 x 서브 5 = 50스테이지 차례로 · 하루 무료 2 + 광고 1 (지거나 포기해도 돌아오지 않음)
    ///   분대는 자리 고정 · 본진 체력 0 = 패배 · 지금 능력치 그대로 (광고 공격 x2 만 뺌)
    ///   처음 깬 스테이지마다 영구 능력치 1줄 · X-5 다이아 · 구역 5/5 정복 보상(공격력 + 다이아)은 로비에서 직접 받기
    /// </summary>
    public partial class GameManager
    {
        public static bool SurvOn => Tables.C("Surv_On", 1) >= 0.5 && Tables.SurvStages.Count > 0;
        public bool SurvOpen => SurvOn && Unlocked("survival");
        public int SurvTotal => Tables.SurvStages.Count;
        /// <summary>도전할 수 있는 가장 높은 번호 (다 깼으면 마지막)</summary>
        public int SurvTop => Math.Min(S.survivalCleared, SurvTotal - 1);
        public int SurvSel => S.survivalSel >= 0 ? Math.Min(S.survivalSel, SurvTop) : SurvTop;
        public void SurvSelect(int id) { S.survivalSel = Mathf.Clamp(id, 0, SurvTop); Notify(); }
        public int SurvTickets { get { S.RefreshDaily(); return S.survivalTickets; } }
        public int SurvAdLeft { get { S.RefreshDaily(); return Math.Max(0, Tables.Ci("Surv_Ad_Daily") - S.survivalAdUsed); } }
        public bool SurvCleared(int id) => id < S.survivalCleared;

        // ---------- 정복 보상 (구역 5/5) ----------
        public bool SurvConceptDone(int c) => S.survivalCleared >= c * 5;
        public bool SurvConceptReady(int c) => SurvConceptDone(c) && !S.survivalConceptClaimed.Contains(c);
        public bool AnySurvConceptReady { get { for (int c = 1; c <= Tables.SurvConcepts.Count; c++) if (SurvConceptReady(c)) return true; return false; } }
        public string ClaimSurvConcept(int c)
        {
            var r = Tables.SurvConcept(c);
            if (r == null || !SurvConceptDone(c)) return L.T("아직 정복하지 못했습니다");
            if (S.survivalConceptClaimed.Contains(c)) return L.T("이미 받았습니다");
            S.survivalConceptClaimed.Add(c);
            S.gems += r.clearGems;
            AudioManager.Play(AudioManager.Sfx.Upgrade);
            HUD.I?.Bump(true);
            HUD.I?.Toast(L.F("구역 정복! 공격력 +{0}% · 다이아 +{1}", r.clearAtk.ToString("0.#"), r.clearGems));
            S.SaveSoon();
            Notify();
            return null;
        }

        /// <summary>"공격력 +8.3%"</summary>
        public static string SurvStatText(string stat, double v) => SurvStatName(stat) + " +" + v.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + "%";
        public static string SurvStatName(string stat)
        {
            switch (stat)
            {
                case "Atk": return L.T("공격력");
                case "Gold": return L.T("골드 획득량");
                case "Spd": return L.T("공격속도");
                case "Crit": return L.T("치명타 피해");
                case "Base": return L.T("본진 체력");
                case "Boss": return L.T("보스 피해");
            }
            return stat;
        }

        // ---------- 입장 ----------
        public string StartSurvival(int id)
        {
            if (!SurvOpen) return LockMsg("survival");
            if (mode != Mode.Stage) return L.T("지금은 들어갈 수 없습니다");
            if (id < 0 || id > SurvTop) return L.T("앞 스테이지를 먼저 깨야 합니다");
            if (SurvTickets > 0) { S.survivalTickets--; BeginSurvival(id); return null; }
            if (SurvAdLeft <= 0) return L.T("오늘 입장을 다 썼습니다");
            AdService.Show("survival_dungeon", () => { if (mode != Mode.Stage) return; S.survivalAdUsed++; BeginSurvival(id); });
            return null;
        }

        public SurvivalRun Surv => SurvivalRun.Cur;
        float survSpawnT, survGap, survSlamT;
        bool survBossPhase;
        int survTotalWaves, survPerWave;
        /// <summary>시험 · 자동 시뮬레이션: 레벨업 창 없이 바로 고름 (0 = 창 · 1 = 똑똑하게 · 2 = 아무거나)</summary>
        public static int SurvAuto;
        /// <summary>시험: 마지막 판 결과</summary>
        public bool survLastWin;
        public int survLastLv;
        public float survLastTime;
        public double survLastBase;

        public void BeginSurvival(int id)
        {
            var st = Tables.SurvStage(id);
            if (st == null) return;
            S.survivalSel = id;
            SurvivalRun.Cur = new SurvivalRun(st);
            BeginDungeon(Mode.Survival, Mathf.Max(60f, Tables.Cf("Surv_Time_Max")));
            S.SaveSoon();
            survBossPhase = false; survGap = 0; survSlamT = 0;
            survTotalWaves = st.waves;
            Surv.wave = 0;
            HUD.I?.Banner(st.Label + " " + L.T(st.name) + "\n<size=34>" + L.T(Surv.con.name) + " · " + L.T(st.subType) + "</size>", Surv.con.tint);
            NextSurvWave();
            RefillBase();
            StageChanged?.Invoke();
            Notify();
        }

        public int SurvWaves => survTotalWaves;
        public bool SurvBossPhase => survBossPhase;
        /// <summary>이 웨이브에서 남은 좀비 (아직 안 나온 것 포함)</summary>
        public int SurvLeft => (Surv != null ? Surv.spawnLeft : 0) + DungeonLeft;
        /// <summary>판 진행도 0~1 (위 막대)</summary>
        public float SurvProgress
        {
            get
            {
                if (Surv == null) return 0;
                float n = survTotalWaves + (Surv.st.sub == 5 ? 1 : 0);
                float per = survPerWave > 0 ? 1f - Mathf.Clamp01(SurvLeft / (float)survPerWave) : 0;
                if (survBossPhase) per = boss && boss.maxHp > 0 ? 1f - Mathf.Clamp01((float)(boss.hp / boss.maxHp)) : 1f;
                return Mathf.Clamp01((Surv.wave - 1 + per) / n);
            }
        }

        double SurvWaveMul(int wave)
        {
            double a = Math.Max(0.01, Tables.C("Surv_Wave_Start", 0.45)), b = Math.Max(a, Tables.C("Surv_Wave_End", 2.6));
            float k = survTotalWaves <= 1 ? 1f : Mathf.Clamp01((wave - 1) / (float)(survTotalWaves - 1));
            return a * Math.Pow(b / a, k);
        }

        void NextSurvWave()
        {
            var r = Surv;
            if (r == null || dungeonOver) return;
            r.wave++;
            r.RollGimmicks();
            survGap = 0; survSpawnT = 0;
            float swarm = r.G("swarm") ? (float)Tables.SurvGimmick("swarm").p1 : 1f;
            r.spawnLeft = survPerWave = Mathf.RoundToInt(r.st.perWave * swarm);
            if (r.wave > 1)
            {
                string sub = r.changed ? "\n<size=34>" + SurvGimmickNames() + "</size>" : "";
                HUD.I?.Banner(L.F("웨이브 {0}/{1}", r.wave, survTotalWaves) + sub, new Color(1f, 0.9f, 0.55f));
            }
        }

        public string SurvGimmickNames()
        {
            var l = new List<string>();
            if (Surv != null) foreach (var g in Surv.gimmicks) { var row = Tables.SurvGimmick(g); if (row != null) l.Add(L.T(row.name)); }
            return string.Join(" · ", l);
        }

        static string PickId(string[] ids) => ids.Length == 0 ? "basic" : ids[Random.Range(0, ids.Length)];

        /// <summary>좀비 한 마리 (kind 0 일반 · 1 중갑 · 2 엘리트 · 3 정예 리더)</summary>
        void SpawnSurvKind(int kind)
        {
            var r = Surv;
            var row = Tables.Zombie(PickId(kind == 0 ? r.con.normals : kind == 1 ? r.con.heavies : r.con.elites));
            double hp = Tables.SurvHp(r.st) * SurvWaveMul(Mathf.Min(r.wave, survTotalWaves));
            if (r.G("swarm")) hp /= 1.5;
            float scale = 1f;
            int exp = 1;
            if (kind == 1) exp = Tables.Ci("Surv_Heavy_Exp");
            else if (kind == 2) { hp *= Tables.C("Surv_Elite_Hp", 5) / Math.Max(1, row.hpMul); scale = 1.28f; exp = Tables.Ci("Surv_Elite_Exp"); }
            else if (kind == 3) { hp *= Tables.C("Surv_Leader_Hp", 14) / Math.Max(1, row.hpMul); scale = 1.7f; exp = Tables.Ci("Surv_Leader_Exp"); }
            var z = SpawnSurv(row, Field.I.SpawnPoint() + new Vector2(Random.Range(0f, 0.6f), 0), hp, scale, exp, kind == 2, kind == 3);
            if (kind >= 2) ElitePaint(z);
        }

        /// <summary>생존의 던전 좀비 만들기 (SurvMark 를 붙임)</summary>
        public Zombie SpawnSurv(ZombieRow row, Vector2 p, double hp, float scale, int exp, bool elite = false, bool leader = false, bool mini = false, bool isBoss = false)
        {
            var z = Zombie.Spawn(row, p, hp * row.hpMul, 0, scale, isBoss, PickTint(Surv.st.chapter, isBoss));
            z.sm = new SurvMark { exp = exp, elite = elite, leader = leader, mini = mini, shieldT = Random.Range(0.5f, 2.5f) };
            return z;
        }

        /// <summary>엘리트 표시: 발밑 붉은 빛 (지휘관) · 정예 리더 = 금빛</summary>
        void ElitePaint(Zombie z)
        {
            var g = new GameObject("EliteGlow");
            g.transform.SetParent(z.transform, false);
            g.transform.localPosition = new Vector3(0, 0.15f, 0);
            g.transform.localScale = new Vector3(2.2f, 1.0f, 1) * (z.sm.leader ? 1.4f : 1f);
            var s = g.AddComponent<SpriteRenderer>();
            s.sprite = Art.Glow;
            s.color = z.sm.leader ? new Color(1f, 0.75f, 0.2f, 0.75f) : new Color(1f, 0.35f, 0.25f, 0.65f);
            s.sortingOrder = -20000;
            z.sm.ring = s;
        }

        void SurvivalTick(float dt)
        {
            var r = Surv;
            if (r == null) { ExitDungeon(); return; }
            // 레벨업: 그 자리에서 멈추고 3장 중 하나 (사용자 결정 "즉시 일시정지 3택1")
            if (r.pending > 0)
            {
                if (SurvAuto > 0)
                {
                    while (r.pending > 0)
                    {
                        r.RollOffer();
                        var c = r.AutoChoice(SurvAuto == 1);
                        if (c == null) { r.pending = 0; break; }
                        r.Pick(c);
                    }
                }
                else if (!SurvivalBuffPopup.IsOpen)
                {
                    r.RollOffer();
                    if (r.offer.Count == 0) r.pending = 0;
                    else { SurvivalBuffPopup.Show(); return; }
                }
            }
            r.Tick(dt);
            if (dungeonOver || mode != Mode.Survival) return;
            dungeonTime -= dt;
            if (dungeonTime <= 0) { dungeonTime = 0; EndDungeon(false); return; }
            if (Demo) return;

            if (survBossPhase) { SurvBossTick(dt); return; }
            // 나오기: 한 웨이브가 Surv_Wave_Time 초에 걸쳐 · 화면 동시 최대까지
            if (r.spawnLeft > 0)
            {
                survSpawnT -= dt;
                int max = Mathf.Max(10, Tables.Ci("Surv_Alive_Max"));
                float gap = Mathf.Max(0.02f, (float)Tables.C("Surv_Wave_Time", 18) / Mathf.Max(1, survPerWave));
                int guard = 0;
                while (survSpawnT <= 0 && r.spawnLeft > 0 && guard++ < 3)
                {
                    if (DungeonLeft >= max) { survSpawnT = 0.1f; break; }
                    survSpawnT += gap * Random.Range(0.7f, 1.3f);
                    r.spawnLeft--;
                    bool lead = r.spawnLeft == 0 && r.wave == survTotalWaves && (r.st.sub == 1 || r.st.sub == 3);
                    float x = Random.value;
                    SpawnSurvKind(lead ? 3 : x < r.st.elitePct ? 2 : x < r.st.elitePct + r.st.heavyPct ? 1 : 0);
                }
                return;
            }
            if (DungeonLeft > 0) { survGap = 0; return; }
            survGap += dt;
            if (survGap < Tables.C("Surv_Wave_Gap", 1.5)) return;
            if (r.wave < survTotalWaves) NextSurvWave();
            else if (r.st.sub == 5) SurvBossStart();
            else EndDungeon(true);
        }

        readonly List<Zombie> survBosses = new();
        void SurvBossStart()
        {
            var r = Surv;
            survBossPhase = true; survSlamT = 0; survGap = 0;
            r.wave = survTotalWaves + 1;
            r.RollGimmicks();
            survBosses.Clear();
            double hp = Tables.SurvHp(r.st) * SurvWaveMul(survTotalWaves) * Tables.C("Surv_Boss_Hp", 60) / Math.Max(1, r.con.bosses.Length);
            for (int i = 0; i < r.con.bosses.Length; i++)
            {
                float y = Mathf.Lerp(Field.I.RoadBottom, Field.I.RoadTop, r.con.bosses.Length == 1 ? 0.45f : 0.2f + 0.5f * i);
                var z = SpawnSurv(Tables.Zombie(r.con.bosses[i]), new Vector2(Field.I.ViewHalfW + 1.4f, y), hp, 1.75f, 0, isBoss: true);
                survBosses.Add(z);
                if (i == 0) boss = z;
            }
            AudioManager.Play(AudioManager.Sfx.BossAppear);
            HUD.I?.Banner(L.T("지배자 등장!") + "\n<size=34>" + L.T(boss.row.name) + (r.changed ? " · " + SurvGimmickNames() : "") + "</size>", new Color(1f, 0.45f, 0.35f));
        }

        /// <summary>보스: Surv_Slam_Gap 초마다 공성 충격파(본진 최대 체력 %) + 호위 좀비</summary>
        void SurvBossTick(float dt)
        {
            var r = Surv;
            Zombie lead = null;
            foreach (var b in survBosses) if (b && b.Alive) { lead = b; break; }
            if (lead == null)
            {
                survGap += dt;
                if (survGap > 1.0f) EndDungeon(true);
                return;
            }
            boss = lead;
            if (lead.Pos.x > Field.I.ViewHalfW - 0.5f) return;   // 아직 들어오는 중
            survSlamT += dt;
            if (survSlamT < Mathf.Max(2f, (float)Tables.C("Surv_Slam_Gap", 9))) return;
            survSlamT = 0;
            Fx.I?.Wave(lead.Center, 4.5f);
            Fx.I?.CamShake(0.25f);
            HUD.I?.Banner(L.T("공성 충격파!"), new Color(1f, 0.5f, 0.35f));
            // 충격파도 강철 덩굴 요새 · 피뢰침이 줄여 줌
            if (BaseWall.I) BaseWall.I.RunDamage(BaseWall.I.maxHp * Tables.C("Surv_Slam_Pct", 9) / 100 * r.BaseTaken);
            if (r.G("poison")) r.PoisonBase();
            if (dungeonOver || Surv == null) return;
            int n = Mathf.Min(Tables.Ci("Surv_Summon"), Mathf.Max(0, Tables.Ci("Surv_Alive_Max") - DungeonLeft));
            for (int i = 0; i < n; i++) SpawnSurvKind(Random.value < 0.2f ? 1 : 0);
        }

        void SurvKilled(Zombie z)
        {
            if (Surv == null) return;
            Surv.Killed(z);
            if (!z.isBoss || !survBossPhase) return;
            // 마지막 보스가 쓰러지면 남은 호위는 물러나고 곧 승리
            foreach (var b in survBosses) if (b && b.Alive) return;
            survGap = 0;
            foreach (var t in Target.All) if (t is Zombie o && o.Alive) o.Retreat();
        }

        // ---------- 끝 ----------
        void EndSurvival(bool win)
        {
            var r = Surv;
            Time.timeScale = 1f;
            survLastWin = win;
            survLastLv = r != null ? r.lv : 0;
            survLastTime = r != null ? r.time : 0;
            survLastBase = BaseWall.I ? BaseWall.I.Ratio : 0;
            if (r == null) { ExitDungeon(); return; }
            SurvivalBuffPopup.ForceClose();
            var bp = HUD.I ? HUD.I.Get<SurvivalBuildPopup>() : null;
            if (bp && bp.gameObject.activeSelf) bp.Close();
            string title = win ? L.F("생존의 던전 {0} 돌파!", r.st.Label) : FailTitle;
            string body;
            double gems = 0;
            if (win)
            {
                if (r.st.id == S.survivalCleared)
                {
                    S.survivalCleared++;
                    S.survivalSel = -1;
                    gems = r.st.firstGems;
                    S.gems += gems;
                    body = L.T("영구 능력치") + "\n" + SurvStatText(r.st.stat, r.st.statVal)
                         + (gems > 0 ? "\n<size=34>" + L.T("다이아") + " +" + gems.ToString("0") + "</size>" : "")
                         + (SurvConceptReady(r.st.concept) ? "\n<size=28><color=#B07A10>" + L.T("구역 정복! 로비에서 정복 보상을 받으세요") + "</color></size>" : "");
                }
                else body = L.T("이미 깬 스테이지예요") + "\n<size=32>" + L.T("영구 능력치는 처음 한 번만 받아요") + "</size>";
                S.Save();
            }
            else
            {
                var g = Tables.SurvGimmick(r.con.gimmick);
                body = L.F("웨이브 {0} · Lv.{1} 까지 버텼어요", Math.Min(r.wave, survTotalWaves), r.lv) + "\n<size=30>"
                     + (g != null ? L.F("추천 파훼: {0}", L.T(g.hint)) + "\n" : "") + L.T("강화하거나 다른 버프를 골라 다시 도전!") + "</size>";
            }
            AudioManager.Play(win ? AudioManager.Sfx.Victory : AudioManager.Sfx.Fail);
            ResultPopup.ShowSurvival(title, win, body);
            Notify();
        }

        /// <summary>판을 닫음 (나가기 · 포기)</summary>
        void CloseSurvival()
        {
            if (SurvivalRun.Cur == null) return;
            Time.timeScale = 1f;
            SurvivalBuffPopup.ForceClose();
            SurvivalRun.Cur.Dispose();
            SurvivalRun.Cur = null;
            survBossPhase = false; boss = null;
            survBosses.Clear();
        }
    }
}

using System.Collections;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace KachiGun.EditorTools
{
    /// <summary>
    /// 12-01 4차 업데이트 자동 시험 — 생존의 던전 · 빨간 점 · 던전 좀비 화면 안 · 카피바라 대사 30컨셉 (PlayTest 10-2e)
    /// + 밸런스 자동 플레이(RunSurvSim): 스테이지 x 총알 조합 x 전투력 비율 x 고르기(똑똑하게/아무거나) → [SURV] 줄
    /// </summary>
    public static class SurvSim
    {
        public const string Key = "KachiGun.SurvSim";
        public static bool On => SessionState.GetBool(Key, false);
        public static void Run() { SessionState.SetBool(Key, true); PlayTest.Run(); }
    }

    public partial class PlayTestRunner
    {
        Button Btn(string n) { var g = GameObject.Find(n); return g ? g.GetComponent<Button>() : null; }
        static bool DotOn(string nav) { var g = GameObject.Find(nav); var d = g ? g.transform.Find("Dot") : null; return d && d.gameObject.activeSelf; }

        IEnumerator SurvivalTour()
        {
            var S = SaveData.Cur; var GM = GameManager.I; var H = HUD.I;
            int be0 = S.bestEver, st0 = S.stage; double gems0 = S.gems, buff0 = S.buffAtkEnd;
            var slotBak = new List<int>(S.slots); int la0 = S.lvAtk, ls0 = S.lvSpd;
            GM.ClearTargets();

            // ---------- 표 ----------
            int cb = 0, cu = 0, cs = 0, cc = 0; bool art = true;
            foreach (var b in Tables.SurvBuffs)
            {
                if (b.cat == "Bullet") cb++; else if (b.cat == "Uni") cu++; else if (b.cat == "Base") cs++; else if (b.cat == "Counter") cc++;
                art &= Resources.Load<Texture2D>("Art/Survival/" + b.icon) != null;
            }
            foreach (var g in Tables.SurvGimmicks) art &= Resources.Load<Texture2D>("Art/Survival/g_" + g.id) != null;
            art &= Resources.Load<Texture2D>("Art/Survival/nav_survival") != null;
            for (int c = 1; c <= 10; c++) art &= Resources.Load<Texture2D>($"Art/Survival/map_z{c:00}") != null;
            foreach (var c in Tables.SurvConcepts) { art &= Resources.Load<Texture2D>("Art/Map/" + c.map) != null; foreach (var z in c.normals) art &= Tables.Zombie(z).id == z; foreach (var z in c.heavies) art &= Tables.Zombie(z).id == z; foreach (var z in c.elites) art &= Tables.Zombie(z).id == z; foreach (var z in c.bosses) art &= Tables.Zombie(z).id == z; }
            Check(Tables.SurvConcepts.Count == 10 && Tables.SurvStages.Count == 50 && cb == 36 && cu == 6 && cs == 5 && cc == 20 && Tables.SurvGimmicks.Count == 13,
                  $"생존 표: 구역 {Tables.SurvConcepts.Count} · 스테이지 {Tables.SurvStages.Count} · 버프 {cb}+{cu}+{cs}+{cc} · 기믹 {Tables.SurvGimmicks.Count}");
            Check(art, "생존 그림: 버프 · 기믹 · 하단 버튼 · 맵 · 좀비/보스 이름 모두 있음");
            Check(Tables.SurvStage(0).chapter == 30 && Tables.SurvStage(49).chapter == 200, $"난이도 1-1 = Ch.{Tables.SurvStage(0).chapter} · 10-5 = Ch.{Tables.SurvStage(49).chapter} (사용자 의견)");
            // 영구 능력치 합 = 보급품(상점 25종) 합의 70%
            double pa = 0, ps = 0, pg = 0, pb = 0; foreach (var r in Tables.Supplies) if (!r.IsEvent) { pa += r.atk; ps += r.spd; pg += r.gold; pb += r.boss; }
            int cl0 = S.survivalCleared; var cc0 = new List<int>(S.survivalConceptClaimed);
            S.survivalCleared = 50; S.survivalConceptClaimed.Clear(); for (int i = 1; i <= 10; i++) S.survivalConceptClaimed.Add(i);
            bool near(double a, double b) => System.Math.Abs(a / b - 0.7) < 0.002;
            int gemsAll = 0; foreach (var r in Tables.SurvStages) gemsAll += r.firstGems; foreach (var r in Tables.SurvConcepts) gemsAll += r.clearGems;
            Check(near(Stats.SurvAtk, pa) && near(Stats.SurvSpd, ps) && near(Stats.SurvGold, pg) && near(Stats.SurvBoss, pb) && gemsAll == 7900,
                  $"영구 능력치 합 = 보급품의 70%: 공격 {Stats.SurvAtk:0.#}/{pa:0.#} · 공속 {Stats.SurvSpd:0.#}/{ps:0.#} · 골드 {Stats.SurvGold:0.#}/{pg:0.#} · 보스 {Stats.SurvBoss:0.#}/{pb:0.#} · 치피 +{Stats.SurvCrit} · 본진 +{Stats.SurvBase} · 다이아 {gemsAll}");
            S.survivalCleared = cl0; S.survivalConceptClaimed.Clear(); S.survivalConceptClaimed.AddRange(cc0);

            // ---------- 아래 6버튼 · 잠김 · 빨간 점 ----------
            S.bestEver = 144; GM.Notify(); yield return Wait(0.25f);
            var nav = GameObject.Find("Nav_survival");
            Check(nav && nav.transform.Find("Lock").gameObject.activeSelf && !DotOn("Nav_survival"), "30-1 전: [생존] 잠김 · 빨간 점 없음");
            nav.GetComponent<Button>().onClick.Invoke(); yield return Wait(0.15f);
            Check(!(H.Get<SurvivalPopup>()?.gameObject.activeSelf ?? false) && (H.ToastText ?? "").Contains("30-1"), $"잠긴 [생존] 누름 → \"{H.ToastText}\"");
            S.bestEver = 145; S.survivalDay = ""; S.RefreshDaily(); GM.Notify(); yield return Wait(0.3f);
            Check(!nav.transform.Find("Lock").gameObject.activeSelf && DotOn("Nav_survival") && S.survivalTickets == 2, $"30-1: [생존] 열림 · 무료 입장 {S.survivalTickets} · 빨간 점");
            {
                var names = new[] { "weapon", "collection", "friend", "boss", "mine", "survival" };
                float canvasW = ((RectTransform)H.root).rect.width, last = float.MinValue; bool okNav = true; string pos = "";
                foreach (var n in names)
                {
                    var rt0 = (RectTransform)GameObject.Find("Nav_" + n).transform;
                    float l = rt0.anchoredPosition.x - rt0.sizeDelta.x / 2, r = l + rt0.sizeDelta.x;
                    okNav &= l >= last && l >= -canvasW / 2 + 4 && r <= canvasW / 2 - 4; last = r; pos += $"{l:0}~{r:0} ";
                }
                Check(okNav, $"아래 6버튼 겹침 없음 · 화면 안 (너비 {canvasW:0}): {pos}");
            }
            nav.GetComponent<Button>().onClick.Invoke(); yield return Wait(0.4f);
            var sp = H.Get<SurvivalPopup>();
            Check(sp && sp.gameObject.activeSelf && sp.ShownStage == 0 && sp.GoText == L.T("출격"), $"[생존] → 로비 (고른 스테이지 {sp.ShownStage} · {sp.GoText})");
            Capture("30a_surv_lobby");
            sp.Go(4); yield return Wait(0.15f); Capture("30b_surv_lobby_locked");
            Check(sp.ShownConcept == 4 && sp.GoText == L.T("잠김") && sp.CapyNode == 0, "잠긴 구역도 맵 스크롤 구경 · 출격은 잠김 · 카피바라는 열린 노드 유지");
            CloseAll(); yield return Wait(0.2f);
            Check(!DotOn("Nav_survival"), "4차 의견 \"방문하면 레드닷 사라지게\": 생존 로비를 봤더니 빨간 점 꺼짐 (입장은 그대로 남음)");

            // 다른 빨간 점도: 열면 꺼지고 까닭이 바뀌면 다시
            S.bestEver = 200; S.mineTickets = 2; S.bossTickets = 3; S.friendTickets = 2; S.riftTickets = 2; Dots.ResetAll(); GM.Notify(); yield return Wait(0.25f);
            bool d0 = DotOn("Nav_mine") && DotOn("Nav_boss") && DotOn("Nav_friend") && DotOn("Challenge") && DotOn("Nav_survival");
            ConfirmPopup.Dungeon(ConfirmPopup.Kind.Mine); CloseAll(); ConfirmPopup.Dungeon(ConfirmPopup.Kind.Boss); CloseAll(); ConfirmPopup.Dungeon(ConfirmPopup.Kind.Challenge); CloseAll();
            H.Open<FriendDungeonPopup>(); yield return Wait(0.15f);
            var riftTabDot = GameObject.Find("Tab_rift")?.transform.Find("Dot");
            bool riftDotBefore = riftTabDot && riftTabDot.gameObject.activeSelf;
            CloseAll(); H.Open<RiftPopup>(); CloseAll(); yield return Wait(0.2f);
            H.Open<FriendDungeonPopup>(); yield return Wait(0.15f);
            riftTabDot = GameObject.Find("Tab_rift")?.transform.Find("Dot");
            bool riftDotAfter = riftTabDot && riftTabDot.gameObject.activeSelf;
            CloseAll(); yield return Wait(0.2f);
            bool d1 = DotOn("Nav_mine") || DotOn("Nav_boss") || DotOn("Nav_friend") || DotOn("Challenge");
            Check(d0 && !d1 && riftDotBefore && !riftDotAfter, $"빨간 점: 처음 모두 켜짐 {d0} · 열어 본 뒤 모두 꺼짐 {!d1} · 균열 탭은 그 탭을 봐야 꺼짐 ({riftDotBefore} → {riftDotAfter})");
            // 미션: 보면 꺼지고, 다음 단계가 준비되면 다시 켜짐
            var mt = new List<int>(S.missionTier); long mk = S.statKills;
            S.statKills = (long)1e9; GM.Notify(); Dots.ResetAll(); yield return Wait(0.2f);
            bool m0 = DotOn("Mission");
            H.Open<MissionPopup>(); CloseAll(); yield return Wait(0.2f);
            bool m1 = DotOn("Mission");
            GM.ClaimMission(0); yield return Wait(0.2f);
            bool m2 = DotOn("Mission");
            Check(m0 && !m1 && m2, $"미션 빨간 점: 받을 게 있음 {m0} → 열어 봄 {m1} → 다음 단계가 준비됨 {m2}");
            for (int i = 0; i < mt.Count; i++) S.missionTier[i] = mt[i]; S.statKills = mk;
            Dots.ResetAll();

            // ---------- 입장 · HUD ----------
            S.slots[0] = Tables.Code(6, "shotgun"); S.slots[1] = Tables.Code(6, "pierce"); S.slots[2] = Tables.Code(6, "laser"); Squad.I.Rebuild();
            S.survivalTickets = 2; S.survivalAdUsed = 0; S.survivalSel = -1;
            S.buffAtkEnd = SaveData.NowD + 300; double atkBuffed = Stats.AtkMul;
            string e0 = GM.StartSurvival(3);
            Check(e0 != null && GM.mode == GameManager.Mode.Stage, $"앞 스테이지를 안 깨면 못 들어감: {e0}");
            Check(GM.StartSurvival(0) == null && GM.mode == GameManager.Mode.Survival && S.survivalTickets == 1 && GM.Surv != null, $"1-1 입장 · 남은 무료 입장 {S.survivalTickets}");
            Check(System.Math.Abs(atkBuffed / Stats.AtkMul - Tables.Buff("buff_atk").mul) < 1e-6, $"광고 공격 x2 는 생존에서 안 씀 (x{atkBuffed / Stats.AtkMul:0.##} 차이) — 사용자 결정");
            yield return Wait(0.5f);
            var cats = Squad.I.cats; Vector2 p0 = cats[0].transform.position;
            Check(BaseWall.Visible && BaseWall.I.Shown && H.SurvHud.Shown && GameObject.Find("DungeonHud") == null && !cats[0].moving, $"본진 울타리 · 생존 HUD \"{H.SurvHud.WaveText}\" · 분대 자리 고정");
            yield return Wait(2.5f);
            Check(((Vector2)cats[0].transform.position - p0).magnitude < 0.01f && GM.DungeonLeft > 3, $"좀비가 몰려옴 {GM.DungeonLeft}마리 · 분대는 그대로");
            Capture("30c_surv_battle");

            // ---------- 레벨업 3택1 (즉시 멈춤) ----------
            GameManager.HoldFire = true;
            GM.Surv.AddExp(6 - GM.Surv.exp); yield return Wait(0.45f);
            var bp = H.Get<SurvivalBuffPopup>();
            Check(SurvivalBuffPopup.IsOpen && Time.timeScale == 0f && GM.Surv.offer.Count == 3, $"레벨업 → 즉시 멈춤(timeScale {Time.timeScale}) · 카드 {GM.Surv.offer.Count}장: {bp.CardText(0)} · {bp.CardText(1)} · {bp.CardText(2)}");
            Capture("30d_surv_buff");
            float tm0 = GM.Surv.time; yield return Wait(0.3f);
            H.Back(); yield return Wait(0.1f);
            Check(SurvivalBuffPopup.IsOpen && GM.Surv.time == tm0, "멈춘 동안 시간이 안 감 · 뒤로 가기로 안 닫힘");
            int rf = GM.Surv.rerollFree, ra = GM.Surv.rerollAd;
            bp.RerollBtn.onClick.Invoke(); yield return Wait(0.3f);
            int rf2 = GM.Surv.rerollFree; bp.RerollBtn.onClick.Invoke(); yield return Wait(0.3f);
            int ra2 = GM.Surv.rerollAd; bp.RerollBtn.onClick.Invoke(); yield return Wait(0.3f);
            Check(rf == 1 && rf2 == 0 && ra == 1 && ra2 == 0 && GM.Surv.rerollAd == 0, $"다시 뽑기: 무료 {rf}→{rf2} · 광고 {ra}→{ra2} · 그 뒤엔 안 됨");
            var pick = GM.Surv.offer[1];
            bp.CardBtn(1).onClick.Invoke(); yield return Wait(0.3f);
            Check(!SurvivalBuffPopup.IsOpen && Time.timeScale == 1f && GM.Surv.Lv(pick.id) == 1 && GM.Surv.lv == 2, $"카드 누름 → {L.T(pick.name)} Lv.1 · 게임 다시 흐름");
            GM.Surv.AddExp(8 + 10 + 12); yield return Wait(0.4f);
            int picks = 0;
            while (SurvivalBuffPopup.IsOpen && picks < 10) { bp.Choose(0); picks++; yield return Wait(0.3f); }
            Check(picks == 3 && GM.Surv.lv == 5 && GM.Surv.order.Count == 4 && Time.timeScale == 1f, $"한꺼번에 3레벨 → 차례로 {picks}번 고름 · Lv.{GM.Surv.lv}");
            H.Open<SurvivalBuildPopup>(); yield return Wait(0.3f);
            var bd = H.Get<SurvivalBuildPopup>();
            Check(bd.Rows >= 3 && Time.timeScale == 0f && bd.GimText.Contains(L.T("부식 독액")), $"[내 빌드]: {bd.Rows}줄 · 기믹 설명 · 멈춤");
            Capture("30e_surv_build");
            CloseAll(); yield return Wait(0.1f);
            Check(Time.timeScale == 1f, "[내 빌드] 닫으면 다시 흐름");

            // ---------- 카드 규칙 ----------
            {
                var run = GM.Surv; var types = new HashSet<string>(); int t3early = 0, dup = 0, must = 0, mustOk = 0;
                for (int k = 0; k < 300; k++)
                {
                    var r2 = new SurvivalRun(Tables.SurvStage(15));
                    r2.lv = 2 + k % 19; r2.pending = 1;
                    r2.RollOffer();
                    var seen = new HashSet<string>(); bool cnt = false;
                    foreach (var b in r2.offer) { if (!seen.Add(b.id)) dup++; if (b.cat == "Bullet") types.Add(b.type); if (b.T3) t3early++; cnt |= b.cat == "Counter"; }
                    if (r2.OfferLv == 3 || r2.OfferLv == 6 || r2.OfferLv == 10) { must++; if (cnt) mustOk++; }
                }
                Check(types.SetEquals(new[] { "shotgun", "pierce", "laser" }) && t3early == 0 && dup == 0 && must > 0 && must == mustOk, $"카드: 장착 탄종만({string.Join(",", types)}) · 선행 없는 궁극 0 · 겹침 0 · Lv.3/6/10 파훼 확정 {mustOk}/{must}");
                var r3 = new SurvivalRun(Tables.SurvStage(15)) { lv = 13, pending = 1 };
                r3.buffs["p_drill"] = 1; r3.buffs["p_big"] = 2; r3.RollOffer();
                bool t3 = r3.offer.Exists(b => b.id == "p_dim");
                bool branch = r3.Eligible(Tables.SurvBuff("p_frag"), 13);
                Check(t3 && !branch && !new SurvivalRun(Tables.SurvStage(15)).Eligible(Tables.SurvBuff("p_dim"), 13), $"Tier 2 Lv.2 + Lv.12 → 궁극 진화가 나옴({t3}) · 다른 분기는 안 나옴({!branch})");
            }

            // ---------- 기믹 · 파훼 (표적 한 마리씩) ----------
            GM.ClearTargets(); GM.Surv.spawnLeft = 0;   // 표적이 살아 있는 동안 웨이브가 안 넘어감
            GameManager.Demo = true;
            BaseWall.Invincible = true;
            var zr = Tables.Zombie("basic");
            Zombie Dum(float dx = 3f, double hp = 1e12) { var z = GM.SpawnSurv(zr, new Vector2(BaseWall.FrontX + dx, Field.I.Home.y), hp, 1f, 0); z.standStill = true; return z; }
            SurvivalRun Use(int stage) { var r = new SurvivalRun(Tables.SurvStage(stage)); SurvivalRun.Cur = r; r.wave = 1; r.RollGimmicks(); r.spawnLeft = 0; return r; }
            double HitBy(Zombie z, double d, int src = GameManager.SrcBullet, int type = -1) { double h0 = z.hp; SurvivalRun.hitType = type; GM.Damage(z, d, z.Pos + Vector2.left, 1, false, src); SurvivalRun.hitType = -1; return h0 - z.hp; }
            var keepRun = GM.Surv;
            {
                var r = Use(15); var z = Dum();
                double a = HitBy(z, 100), pi = HitBy(z, 100, GameManager.SrcPierce);
                r.buffs["c_pen"] = 2; double b = HitBy(z, 100);
                r.buffs["c_break"] = 2; for (int i = 0; i < 20; i++) HitBy(z, 1); double c = HitBy(z, 100);
                Check(System.Math.Abs(a - 45) < 0.5 && System.Math.Abs(pi - 70) < 0.5 && System.Math.Abs(b - 94.5) < 0.5 && c > b * 1.6, $"철갑: 100 → {a:0.#} (관통 {pi:0.#}) · 철갑 관통탄 {b:0.#} · 장갑 분쇄기 {c:0.#}");
                Destroy(z.gameObject);
            }
            {
                var r = Use(30); var z = Dum(); int miss = 0;
                for (int i = 0; i < 400; i++) if (HitBy(z, 1) <= 0) miss++;
                r.buffs["c_holy"] = 1; int miss2 = 0; for (int i = 0; i < 100; i++) if (HitBy(z, 1) <= 0) miss2++;
                Check(miss > 80 && miss < 165 && miss2 == 0, $"암흑: 400발 중 회피 {miss} (30%) · 성광 필중탄 뒤 {miss2}");
                int n0 = GM.DungeonLeft; r.buffs.Clear(); z.Hit(z.hp + 1, z.Pos + Vector2.left, false); yield return Wait(0.5f);
                Check(GM.DungeonLeft == n0 + 1, $"암흑: 쓰러지면 작은 망령 2 (남은 {n0} → {GM.DungeonLeft})");
                GM.ClearTargets();
            }
            {
                var r = Use(35); var z = Dum(); r.GiveShield(z); int hits = 0; while (HitBy(z, 10) <= 0 && hits < 50) hits++;
                var z2 = Dum(4f); r.buffs["c_emp"] = 2; r.GiveShield(z2); int hits2 = 0; while (HitBy(z2, 10) <= 0 && hits2 < 50) hits2++;
                Check(hits == 7 && hits2 == 2, $"전격: 방어막 {hits + 1}대 · 고주파 파쇄탄(x3) {hits2 + 1}대 만에 깨짐");
                GM.ClearTargets();
            }
            {
                var r = Use(25); var z = Dum(3f, 1000); z.hp = 500; GameManager.Demo = false; yield return Wait(1.1f); double heal = z.hp - 500;
                r.buffs["c_block"] = 2; HitBy(z, 1); z.hp = 500; yield return Wait(1.1f); double heal2 = z.hp - 500; GameManager.Demo = true;
                Check(heal > 15 && heal < 50 && heal2 < heal * 0.3, $"재생: 1초에 +{heal:0} (3%) · 치유 억제탄 뒤 +{heal2:0}");
                r.buffs["c_reap"] = 1; z.hp = 200; HitBy(z, 1); Check(!z.Alive, "사신의 처형: 체력 25% 아래 즉시 처치"); GM.ClearTargets();
            }
            {
                var r = Use(5); GameManager.Demo = false; float iv0 = r.Interval(cats[1].weapon, 1); yield return WaitUntil(() => r.ColdNow, 12f); float iv1 = r.Interval(cats[1].weapon, 1);
                r.buffs["c_heat"] = 2; float iv2 = r.Interval(cats[1].weapon, 1); GameManager.Demo = true;
                Check(r.ColdNow && (iv1 > iv0 * 1.3f || iv0 <= Stats.MinInterval + 1e-4f) && iv2 < iv1 + 1e-4f, $"냉기: 10초 한파 → 발사 간격 {iv0:0.000} → {iv1:0.000} · 발열 코어 {iv2:0.000}");
            }
            {
                var r = Use(10); var z = Dum(3f, 1000); GameManager.Demo = false; yield return Wait(0.4f); float m1x = z.runMul; z.hp = 400; yield return Wait(0.4f); float m2x = z.runMul; GameManager.Demo = true;
                Check(Mathf.Abs(m1x - 1.45f) < 0.02f && m2x > 2.2f, $"질풍: 이동 x{m1x:0.00} · 체력 절반 아래 돌진 x{m2x:0.00}"); GM.ClearTargets();
            }
            {
                var r = Use(0); BaseWall.Invincible = false; BaseWall.I.Refill(); var z = Dum(0.8f, 1e30); GameManager.Demo = false; GameManager.HoldFire = false;
                double h0 = BaseWall.I.hp; BaseWall.I.Hit(z, 10); double one = h0 - BaseWall.I.hp; GameManager.Demo = false; BaseWall.I.Hit(z, 10); yield return Wait(1.0f); double poi = h0 - BaseWall.I.hp;
                r.buffs["c_coat"] = 2; double h1 = BaseWall.I.hp; BaseWall.I.Hit(z, 10); double after1 = BaseWall.I.hp; yield return Wait(1.0f); double poi2 = after1 - BaseWall.I.hp;
                Check(poi > one + 0.5 && poi2 < poi * 0.6, $"맹독: 맞은 뒤 1초 동안 독으로 더 깎임 (전체 {poi:0.0}) · 해독 코팅 뒤 {poi2:0.00}");
                r.buffs["base_thorns"] = 1; double zh = z.hp; BaseWall.I.Hit(z, 10); Check(zh - z.hp > z.maxHp * 0.05, $"가시 덩굴: 때린 좀비 체력 -{(zh - z.hp) / z.maxHp:P0}");
                double mx = BaseWall.I.maxHp; BaseWall.I.hp = mx * 0.3; r.pending = 1; r.Pick(Tables.SurvBuff("base_repair")); r.pending = 1; r.Pick(Tables.SurvBuff("base_fortify"));
                Check(BaseWall.I.maxHp > mx * 1.4 && BaseWall.I.Ratio > 0.6, $"긴급 수리 + 요새: 본진 최대 {mx:0} → {BaseWall.I.maxHp:0} · {BaseWall.I.Ratio:P0}");
                BaseWall.Invincible = true; GM.ClearTargets(); GameManager.Demo = true;
            }
            {
                var r = Use(20); float rg = r.RangeMul("single"); r.buffs["c_scope"] = 1; float rg2 = r.RangeMul("single");
                Check(Mathf.Abs(rg - 0.8f) < 0.01f && Mathf.Abs(rg2 - 1.25f) < 0.01f, $"화염: 사정거리 x{rg:0.00} · 장거리 조준경 x{rg2:0.00}");
                BaseWall.Invincible = false; BaseWall.I.Refill(); GameManager.Demo = false; var z = Dum(1.0f, 10); double h0 = BaseWall.I.hp; z.Hit(100, z.Pos + Vector2.left, false); double cut = h0 - BaseWall.I.hp; GameManager.Demo = true; BaseWall.Invincible = true;
                Check(cut > 0, $"화염: 본진 앞에서 쓰러지면 자폭 -{cut:0.0}"); GM.ClearTargets();
            }
            SurvivalRun.Cur = keepRun;

            // ---------- 버프 67종을 모두 최대로 · 여섯 탄종 (예외 없이) ----------
            GameManager.HoldFire = false; GameManager.Demo = false; GameManager.SurvAuto = 1;
            {
                int err0 = errors;
                string[][] loads = { new[] { "single", "shotgun", "fast" }, new[] { "pierce", "laser", "missile" } };
                for (int li = 0; li < 2; li++)
                    for (int br = 0; br < 2; br++)
                    {
                        for (int k = 0; k < 3; k++) S.slots[k] = Tables.Code(6, loads[li][k]);
                        Squad.I.Rebuild(); GM.ClearTargets();
                        var r = Use(45 + br); r.gimmicks.Clear(); foreach (var g in new[] { "poison", "cold", "wind", "steel", "fire", "regen", "dark", "shock", "sub_aura" }) r.gimmicks.Add(g);
                        foreach (var b in Tables.SurvBuffs) { if (b.cat == "Bullet" && (!r.types.Contains(b.type) || b.tier >= 2 && b.branch != (br == 0 ? "A" : "B"))) continue; r.buffs[b.id] = b.maxLv >= 99 ? 3 : b.maxLv; }
                        for (int k = 0; k < 24; k++) { var row = Tables.Zombie(k % 2 == 0 ? "basic" : "armor"); var z = GM.SpawnSurv(row, Field.I.SpawnPoint() - new Vector2(k * 0.12f, 0), Stats.SquadCombatDps() * 1.2, 1f, 1, k % 6 == 0); }
                        BaseWall.Invincible = true;
                        yield return Wait(2.6f);
                        if (br == 0) Capture("30f_surv_allbuffs_" + li);
                        yield return Wait(1.5f);
                        r.Dispose();
                    }
                Check(errors == err0, $"모든 버프 최대 · 기믹 9가지 겹침 · 탄종 6 x 분기 2 전투 (오류 {errors - err0})");
            }
            SurvivalRun.Cur = keepRun; BaseWall.Invincible = false;
            GM.ExitDungeon(); yield return Wait(0.3f);
            Check(GM.mode == GameManager.Mode.Stage && SurvivalRun.Cur == null && !H.SurvHud.Shown && Time.timeScale == 1f, "나가기 → 스테이지 · 한 판 상태 사라짐");

            // ---------- 이김: 처음 깨면 영구 능력치 ----------
            S.lvAtk = 400; S.lvSpd = 100;
            S.survivalTickets = 2; S.buffAtkEnd = 0; double atk1 = Stats.AtkMul, pw1 = Stats.CombatPower();
            GameManager.SurvAuto = 1; BaseWall.Invincible = true;
            GM.StartSurvival(0);
            Time.timeScale = 4f;
            float t0 = Time.realtimeSinceStartup; int levelUps = 0;
            while (GM.mode == GameManager.Mode.Survival && !(H.Get<ResultPopup>()?.gameObject.activeSelf ?? false) && Time.realtimeSinceStartup - t0 < 70f) { GM.KillAllForTest(); levelUps = Mathf.Max(levelUps, GM.Surv != null ? GM.Surv.lv : 0); yield return Wait(0.15f); }
            Time.timeScale = 1f; yield return Wait(0.3f);
            Capture("30g_surv_win");
            var st1 = Tables.SurvStage(0);
            Check(GM.survLastWin && S.survivalCleared == 1 && System.Math.Abs(Stats.SurvAtk - st1.statVal) < 1e-6 && System.Math.Abs(Stats.AtkMul / atk1 - (1 + st1.statVal / 100)) < 1e-6,
                  $"1-1 돌파 → 영구 공격력 +{Stats.SurvAtk}% · 공격력 x{Stats.AtkMul / atk1:0.0000} · 레벨 {levelUps}");
            H.Get<ResultPopup>().Close(); yield return Wait(0.3f);
            Check(GM.mode == GameManager.Mode.Stage && Stats.CombatPower() > pw1, $"결과 닫음 → 스테이지 · 전투력 {Num.F4(pw1)} → {Num.F4(Stats.CombatPower())}");
            // 이미 깬 스테이지 = 확인 창 · 전체 맵에서 카피바라가 다음 노드로 이동 & 선택 이동 확인
            H.Open<SurvivalPopup>(); yield return Wait(0.55f);
            Check(sp.ShownStage == 1 && sp.CapyNode == 1, $"1-1 돌파 뒤 로비 → 카피바라가 1-2로 이동 (노드 {sp.CapyNode})");
            sp.SelectStage(0); yield return Wait(0.45f);
            Check(sp.ShownStage == 0 && sp.CapyNode == 0, $"열린 노드 1-1 선택 → 카피바라가 1-1로 이동 (노드 {sp.CapyNode})");
            int tk = S.survivalTickets; Btn("SurvGo").onClick.Invoke(); yield return Wait(0.3f);
            Check(H.Get<ConfirmPopup>().gameObject.activeSelf && S.survivalTickets == tk, "이미 깬 스테이지 [출격] → 한 번 물어봄 (입장 그대로)");
            CloseAll();

            // ---------- X-5 보스 · 충격파 · 정복 보상 ----------
            S.survivalCleared = 4; S.survivalTickets = 0; S.survivalAdUsed = 0; double g1 = S.gems;
            H.Open<SurvivalPopup>(); yield return Wait(0.2f);
            Check(sp.ShownStage == 4 && sp.GoText == L.T("광고 보고 출격"), $"무료 입장을 다 쓰면 [{sp.GoText}]"); Capture("30h_surv_lobby_boss");
            Btn("SurvGo").onClick.Invoke(); yield return Wait(0.3f);
            Check(GM.mode == GameManager.Mode.Survival && S.survivalAdUsed == 1 && GM.SurvAdLeft == 0, "광고 입장 1번 · 남은 광고 0");
            Time.timeScale = 4f; t0 = Time.realtimeSinceStartup;
            while (!GM.SurvBossPhase && Time.realtimeSinceStartup - t0 < 60f) { GM.KillAllForTest(); yield return Wait(0.12f); }
            Time.timeScale = 1f;
            Check(GM.SurvBossPhase && GM.boss && GM.boss.isBoss && GM.boss.row.id == "ogre", $"마지막 웨이브 뒤 지배자 {(GM.boss ? L.T(GM.boss.row.name) : "없음")}");
            if (GM.boss) GM.boss.hp = GM.boss.maxHp = 1e40;
            BaseWall.Invincible = false; BaseWall.I.Refill(); double bh = BaseWall.I.hp; GameManager.HoldFire = false;
            yield return WaitUntil(() => (H.ToastText ?? "").Contains(L.T("공성 충격파!")), 25f);
            Check((H.ToastText ?? "").Contains(L.T("공성 충격파!")) && BaseWall.I.hp < bh && GM.DungeonLeft > 1, $"공성 충격파 → 본진 {bh:0} → {BaseWall.I.hp:0} · 호위 {GM.DungeonLeft - 1}");
            Capture("30i_surv_boss");
            BaseWall.Invincible = true;
            if (GM.boss) GM.boss.Hit(GM.boss.hp + 1, GM.boss.Pos + Vector2.left, false);
            yield return WaitUntil(() => H.Get<ResultPopup>().gameObject.activeSelf, 6f);
            Check(GM.survLastWin && S.survivalCleared == 5 && System.Math.Abs(S.gems - g1 - Tables.SurvStage(4).firstGems) < 1e-6 && GM.SurvConceptReady(1), $"1-5 돌파 → 다이아 +{S.gems - g1:0} · 1구역 정복 보상 대기");
            Capture("30j_surv_win_boss");
            H.Get<ResultPopup>().Close(); yield return Wait(0.3f);
            double atk2 = Stats.SurvAtk, g2 = S.gems;
            H.Open<SurvivalPopup>(); sp.Go(1); yield return Wait(0.3f); Capture("30k_surv_conquer");
            Btn("SurvClaim").onClick.Invoke(); yield return Wait(0.2f);
            Check(System.Math.Abs(Stats.SurvAtk - atk2 - Tables.SurvConcept(1).clearAtk) < 1e-6 && S.gems - g2 == Tables.SurvConcept(1).clearGems && GM.ClaimSurvConcept(1) != null, $"정복 보상: 공격력 +{Stats.SurvAtk - atk2:0.#}% · 다이아 +{S.gems - g2:0} · 두 번 안 줌");
            CloseAll(); BaseWall.Invincible = false;
            Check(GM.StartSurvival(5) != null && GM.mode == GameManager.Mode.Stage, "오늘 입장(무료 2 + 광고 1)을 다 쓰면 못 들어감");
            S.survivalDay = "20200101"; S.RefreshDaily();
            Check(S.survivalTickets == 2 && S.survivalAdUsed == 0, "다음 날 입장 다시 채움");

            // ---------- 짐: 본진 붕괴 ----------
            GameManager.SurvAuto = 1;
            GM.StartSurvival(5); yield return Wait(0.5f);
            int bc = GM.baseBreakCount; BaseWall.I.RunDamage(BaseWall.I.maxHp * 2); yield return Wait(0.4f);
            Check(GM.baseBreakCount == bc + 1 && !GM.survLastWin && H.Get<ResultPopup>().gameObject.activeSelf && H.Get<ResultPopup>().title.text == L.T("본진 붕괴!") && S.survivalCleared == 5, "본진 체력 0 → 본진 붕괴 (기록 그대로)");
            Capture("30l_surv_lose");
            H.Get<ResultPopup>().Close(); yield return Wait(0.3f);
            GameManager.SurvAuto = 0;

            // ---------- 4차 의견: 던전 좀비가 화면 밖으로 나가지 않게 (균열 걷는 좀비 · 큰 보스 · 생존) ----------
            {
                float w = Field.I.ViewHalfW;
                S.bestEver = 220; S.riftTickets = 2; S.riftSel = 0; GameManager.HoldFire = true;
                GM.StartRift(); yield return Wait(0.6f);
                foreach (var t in Target.All) if (t is Zombie z) z.hp = z.maxHp = 1e30;
                float mx = float.MinValue, mn = float.MaxValue;
                for (int k = 0; k < 60; k++)
                {
                    foreach (var t in Target.All.ToArray()) if (t is Zombie z && z.Alive) { z.Push(new Vector2(k < 30 ? 9f : -14f, k % 2 == 0 ? 3f : -3f)); }
                    yield return null;
                    foreach (var t in Target.All) if (t is Zombie z && z.Alive) { mx = Mathf.Max(mx, z.Pos.x); mn = Mathf.Min(mn, z.Pos.x); }
                }
                Check(mx <= w - 0.75f && mn >= -w + 0.4f, $"균열 좀비를 60번 세게 밀쳐도 화면 안 (x {mn:0.00} ~ {mx:0.00} · 화면 ±{w:0.00})");
                GM.ExitDungeon(); yield return Wait(0.2f);
                S.bossTickets = 2; GM.StartBossRaid(); yield return Wait(0.3f);
                Zombie bz = null; foreach (var t in Target.All) if (t is Zombie z) bz = z;
                bz.hp = bz.maxHp = 1e30; bz.transform.position = new Vector3(w + 1f, bz.Pos.y, 0); yield return null; yield return null;
                Check(bz.Pos.x <= w - 0.75f, $"보스 던전 보스를 화면 밖에 놓아도 안으로 (x {bz.Pos.x:0.00})");
                GM.ExitDungeon(); yield return Wait(0.2f);
                S.survivalTickets = 2; GM.StartSurvival(5); GameManager.SurvAuto = 1; yield return Wait(4f);
                BaseWall.Invincible = true;
                foreach (var t in Target.All) if (t is Zombie z) z.hp = z.maxHp = 1e30;
                float far = float.MinValue; var inside = new List<Zombie>(); foreach (var t in Target.All) if (t is Zombie z && z.Alive && z.Pos.x < w - 1.2f) inside.Add(z);
                for (int k = 0; k < 40; k++) { foreach (var z in inside) z.Push(new Vector2(12f, 0)); yield return null; foreach (var z in inside) far = Mathf.Max(far, z.Pos.x); }
                Check(inside.Count > 0 && far <= w - 0.35f, $"생존: 들어온 좀비 {inside.Count}마리는 밀쳐도 화면 안 (가장 오른쪽 {far:0.00} / {w:0.00})");
                GM.ExitDungeon(); GameManager.SurvAuto = 0; BaseWall.Invincible = false; GameManager.HoldFire = false; yield return Wait(0.2f);
            }

            // ---------- 카피바라 대사 30컨셉 ----------
            {
                var concepts = new HashSet<string>(); foreach (var r in Tables.ReadTable("Speech_Lines")) if (r.S("Concept").Length > 0) concepts.Add(r.S("Concept"));
                int rn = 0; foreach (var l in Speech.Lines) if (l.trigger == "Random") rn++;
                var lastQ = new Queue<string>(); int rep = 0;
                GameManager.HoldFire = true; GM.ClearTargets();
                for (int k = 0; k < 60; k++) { Speech.I.Clear(); Speech.Say("Random"); var tx = Speech.I.ActiveText; if (lastQ.Contains(tx)) rep++; lastQ.Enqueue(tx); while (lastQ.Count > 10) lastQ.Dequeue(); }
                Speech.I.Clear(); GameManager.HoldFire = false;
                Check(concepts.Count == 30 && rn == 60 && rep == 0, $"카피바라 대사: 컨셉 {concepts.Count} · 가끔 대사 {rn} · 최근 10개 안에 되풀이 {rep}");
            }

            // 되돌리기
            S.survivalCleared = 0; S.survivalConceptClaimed.Clear(); S.survivalSel = -1; S.survivalTickets = 2; S.survivalAdUsed = 0;
            S.bestEver = be0; S.stage = st0; S.gems = gems0; S.buffAtkEnd = buff0; S.lvAtk = la0; S.lvSpd = ls0; S.bossFarm = false; S.riftTickets = 0;
            for (int i = 0; i < 3; i++) S.slots[i] = slotBak[i];
            Squad.I.Rebuild(); GM.ClearTargets(); GM.ApplyTint(); Dots.ResetAll(); GM.Notify();
            BaseWall.I?.Refill();
            yield return Wait(0.3f);
        }

        // =====================================================================
        // 밸런스 자동 플레이
        // =====================================================================
        static int GradeFor(int ch) => ch < 42 ? 5 : ch < 54 ? 6 : ch < 66 ? 7 : ch < 78 ? 8 : ch < 102 ? 9 : ch < 114 ? 10 : ch < 138 ? 11 : 12;

        /// <summary>전투력이 권장 x ratio 가 되게 골드 강화 레벨을 맞춤</summary>
        static void SetPower(double want)
        {
            int lo = 0, hi = 6000;
            while (lo < hi) { int m = (lo + hi) / 2; S.lvAtk = S.lvSpd = m; if (Stats.CombatPower() < want) lo = m + 1; else hi = m; }
            S.lvAtk = S.lvSpd = lo;
        }

        IEnumerator SurvSimTour()
        {
            UnlockIntroPopup.AutoSkip = true;
            string env(string k, string d) { var v = System.Environment.GetEnvironmentVariable(k); return string.IsNullOrEmpty(v) ? d : v; }
            var stages = System.Array.ConvertAll(env("SURV_STAGES", "0,4,17,22,36,45,49").Split(','), int.Parse);
            var ratios = System.Array.ConvertAll(env("SURV_RATIOS", "1.2,0.75,0.45").Split(','), x => double.Parse(x, System.Globalization.CultureInfo.InvariantCulture));
            string[] loads = env("SURV_LOADS", "single|fast|shotgun;missile|laser|pierce").Split(';');
            int reps = int.Parse(env("SURV_REPS", "2"));
            S.bestEver = S.stage = 700; S.gold = 1e30;
            Application.targetFrameRate = -1; QualitySettings.vSyncCount = 0;
            AudioListener.volume = 0;
            foreach (int sid in stages)
                foreach (var ld in loads)
                    foreach (var ratio in ratios)
                        foreach (int policy in new[] { 1, 2 })
                        {
                            int win = 0; float lv = 0, tm = 0; double hp = 0; float wv = 0;
                            for (int k = 0; k < reps; k++)
                            {
                                var st = Tables.SurvStage(sid);
                                var ty = ld.Split('|'); int g = GradeFor(st.chapter);
                                for (int i = 0; i < 3; i++) S.slots[i] = Tables.Code(g, ty[i]);
                                Squad.I.Rebuild();
                                SetPower(Tables.SurvRecPower(st) * ratio);
                                S.survivalCleared = sid; S.survivalTickets = 2;
                                GameManager.SurvAuto = policy;
                                GM.StartSurvival(sid);
                                Time.captureDeltaTime = 1f / 30f;
                                float guard = Time.realtimeSinceStartup; int waveMax = 0;
                                while (GM.mode == GameManager.Mode.Survival && !HUD.I.Get<ResultPopup>().gameObject.activeSelf && Time.realtimeSinceStartup - guard < 240f) { if (GM.Surv != null) waveMax = GM.Surv.wave; yield return null; }
                                Time.captureDeltaTime = 0;
                                if (GM.survLastWin) win++;
                                lv += GM.survLastLv; tm += GM.survLastTime; hp += GM.survLastBase; wv += waveMax;
                                if (HUD.I.Get<ResultPopup>().gameObject.activeSelf) HUD.I.Get<ResultPopup>().Close(); else GM.ExitDungeon();
                                yield return null; yield return null;
                            }
                            Debug.Log($"[SURV] {sid / 5 + 1}-{sid % 5 + 1} {ld} x{ratio:0.00} {(policy == 1 ? "smart" : "random")} win {win}/{reps} lv {lv / reps:0.0} time {tm / reps:0} base {hp / reps * 100:0}% wave {wv / reps:0.0}");
                        }
            Log($"DONE errors={errors}");
            SessionState.SetBool(SurvSim.Key, false);
            PlayTest.Finish(errors);
        }
    }
}

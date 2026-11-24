using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace KachiGun.EditorTools
{
    /// <summary>11-24 이벤트 1차 자동 시험: 표(사용자 의견 수치) · 기간 · HUD 가로 줄 · 미션 5종 → 다음 일차 · 뽑기 확률 · 누적 보상 · 중복 ·
    /// 코인 수급 · 컬렉션 표시 · 끝난 뒤 정산 · 옛 세이브. 끝나면 세이브를 통째로 되돌림</summary>
    public partial class PlayTestRunner
    {
        IEnumerator EventTour()
        {
            var S = SaveData.Cur; var GM = GameManager.I;
            string bak = S.ToJson();
            BaseWall.Invincible = true;
            var e = Tables.Event;
            CloseAll();

            // ---------- 표 ----------
            Check(e != null && e.on && e.id == "xmas_2026" && e.missionDays == 14 && e.pity == 300 && e.adDaily == 1 && e.gemCost == 100 && e.gemLimit == 300 && e.expireGems == 30,
                  "이벤트 표: 14일차 · 천장 300 · 광고 코인 하루 1 · 코인 = 다이아 100 · 교환 한도 300 · 정산 30");
            Tables.KstUnix("2026-11-25 00:00", out long start); Tables.KstUnix("2026-12-16 00:00", out long end);
            Check(e.startUnix == new DateTimeOffset(2026, 11, 24, 15, 0, 0, TimeSpan.Zero).ToUnixTimeSeconds() && e.startUnix == start && e.endUnix == end && end - start == 21 * 86400,
                  "기간: 한국 시간 11-25 00:00 ~ 12-16 00:00 = 21일 (11-24 밤 사용자 \"11월 25일 시작\")");
            double sum = 0; foreach (var r in Tables.EventPool) sum += r.weight;
            var bb = Tables.EventPool.Find(r => r.id == "ev_p_bul_d"); var bc = Tables.EventPool.Find(r => r.id == "ev_p_bul_c");
            Check(Tables.EventPool.Count == 10 && Math.Abs(sum - 100) < 1e-9 && bb.tier == "Common" && bb.rewardId == 0 && bb.weight == 16 && bc.tier == "Rare" && bc.rewardId == 1 && bc.weight == 8,
                  "확률표 합 100% · 사용자 의견: 일반 = D 총알 16% · 희귀 = C 총알 8%");
            var santa = Tables.Skins.Find(x => x.id == 18); var box = Tables.Supplies.Find(x => x.id == 26);
            Check(santa != null && santa.IsEvent && santa.atk == 80 && santa.spd == 40 && santa.gold == 20, "산타클로스: 공격력 80 · 공격속도 40 · 금전 20");
            Check(box != null && box.IsEvent && box.atk == 10 && box.spd == 2.5 && box.gold == 5 && box.boss == 2.5, "선물 상자: 공격력 10 · 속도 2.5 · 금전 5 · 보스 2.5");
            string miles = ""; foreach (var m in Tables.EventMiles) miles += $"{m.pulls}:{m.type}{m.rewardId} ";
            Check(miles.Trim() == "30:Bullet30 70:Bullet40 150:Bullet50 250:Bullet54 300:Skin18 300:Supply26", "누적 보상: 30 A 기본 · 70 S 기본 · 150 SS 기본 · 250 SS 레이저 · 300 산타 + 상자 — " + miles);
            bool art = Art.HasSkinArt(18) && Art.FaceAngry(18) != null && SupplyPopup.Icon(box) != null && Resources.Load<TextAsset>("Art/Rig/c_18") != null;
            foreach (var n in new[] { "reward_gold_s", "reward_gold_l", "reward_gem_s", "reward_gem_l", "reward_shard", "reward_cards", "reward_card", "reward_ammo", "reward_medal", "icon_event", "event_coin", "event_banner", "gacha_machine", "gacha_handle", "gacha_balls", "capsule_common", "capsule_rare", "capsule_jackpot", "capsule_common_top", "capsule_rare_bot", "capsule_jackpot_top" })
                art &= Resources.Load<Texture2D>("Art/Event/" + n) != null;
            Check(art, "그림: 산타(몸 · 총 · 화난 얼굴 · 뼈대) · 선물 상자 · 뽑기통 · 캡슐 · 보상 아이콘 9장(11-24 퀄업)");

            // ---------- 기간 ----------
            S.bestEver = Mathf.Max(S.bestEver, 220); GM.Notify();   // 던전 전부 열림
            S.eventId = ""; S.eventSettled = false;
            GameManager.EventClockOverride = start - 1; GM.EventTick(); HUD.I.Refresh();
            var row = HUD.I.root.Find("EventBtn");   // 11-24 상품 칸을 뺀 뒤엔 이벤트 아이콘으로
            Check(!GM.EventOn && S.eventId == "" && row && !row.gameObject.activeSelf, "시작 1초 전: 이벤트 없음 · 아이콘 없음");
            GameManager.EventClockOverride = start; GM.EventTick(); HUD.I.Refresh();
            Check(GM.EventOn && S.eventId == e.id && GM.EventOpenDays == 1 && GM.EventDaysLeft == 21 && row.gameObject.activeSelf, $"시작 순간: 이벤트 열림 · D-{GM.EventDaysLeft} · 1일차");
            GameManager.EventClockOverride = end - 1;
            Check(GM.EventOn && GM.EventDaysLeft == 1, $"끝나기 1초 전: 아직 진행 · D-{GM.EventDaysLeft}");
            GameManager.EventClockOverride = start + 3600;

            // HUD: 이벤트 = 자동강화 아래 · 990원/폭탄 = 미션 오른쪽 · 상품 = 미션 아래 (사용자 의견)
            var mission = HUD.I.root.Find("Mission") as RectTransform;
            Rect Wr(Transform t) { var c = new Vector3[4]; ((RectTransform)t).GetWorldCorners(c); return Rect.MinMaxRect(c[0].x, c[0].y, c[2].x, c[2].y); }
            var evBtn = HUD.I.root.Find("EventBtn"); var auto = HUD.I.root.Find("AutoUpgrade");
            var evR = Wr(evBtn);
            Check(auto && evR.yMax < Wr(auto).yMin && Mathf.Abs(evR.center.x - Wr(auto).center.x) < 0.2f * evR.width, "HUD: 이벤트 아이콘 = 자동강화 아래");
            Check(!HUD.I.root.Find("EventRow") && !HUD.I.root.Find("EventPrize0"), "HUD: 미션 아래 산타 · 선물 상자 칸 없음 (11-24 사용자 \"아이콘 제거\")");

            // 11-24 SSS 랜덤 총알 아이콘: 990원 → 폭탄 → SSS 순서로 미션 오른쪽 한 줄 · [보스 도전] 버튼과 안 겹침 · 누르면 구매 · 3번 사면 숨김
            {
                var sssRow = Tables.Shop.Find(x => x.id == HUD.SssId);
                var on0 = new List<string>(S.iapOnce); long seen0 = S.starterSeenAt; bool farm0 = S.bossFarm; bool phase0 = GM.bossPhase;
                S.iapOnce.RemoveAll(x => x == "starter_ss_missile" || x == "buy:" + HUD.SssId || x.StartsWith("bomb:"));
                S.starterSeenAt = SaveData.Now; S.bossFarm = false; GM.bossPhase = false; HUD.I.Refresh();
                var stB = HUD.I.root.Find("Starter/Pulse/StarterBtn"); var bmB = HUD.I.root.Find("GemBomb/GemBombBtn");
                var ssRoot = HUD.I.root.Find("SssBullet"); var ssB = ssRoot ? ssRoot.Find("SssBtn") : null;
                bool all3 = stB && stB.gameObject.activeInHierarchy && bmB && bmB.gameObject.activeInHierarchy && ssB && ssB.gameObject.activeInHierarchy;
                string capT = "", priceT = "";
                if (ssRoot) foreach (var t in ssRoot.GetComponentsInChildren<Text>(true)) { if (t.text.Contains(L.T("랜덤 총알"))) capT = t.text; if (t.text.EndsWith(L.T("원")) || t.text.Contains("KRW")) priceT = t.text; }
                if (all3)
                {
                    var mr = Wr(mission); var sr = Wr(stB); var br = Wr(bmB); var xr = Wr(ssB);
                    bool row1 = Mathf.Abs(xr.center.y - mr.center.y) < 0.2f * mr.height && Mathf.Abs(br.center.y - mr.center.y) < 0.2f * mr.height;
                    Check(row1 && sr.xMin > mr.xMax && br.xMin > sr.xMax && xr.xMin > br.xMax,
                        $"HUD: SSS 랜덤 총알 = 다이아 폭탄 오른쪽 같은 줄 · 글 \"{capT}\" · 가격 {priceT}");
                }
                else Check(false, $"HUD: 990원 · 폭탄 · SSS 셋 다 보여야 함 (990원 {stB && stB.gameObject.activeInHierarchy} · 폭탄 {bmB && bmB.gameObject.activeInHierarchy} · SSS {ssB && ssB.gameObject.activeInHierarchy})");
                Check(capT == L.F("{0} 랜덤 총알", "SSS") && priceT == ShopPopup.KrwText("2900"), $"SSS 아이콘 글: \"{capT}\" / \"{priceT}\" (상점 줄 sss_random_bullet 과 같은 2,900원)");
                yield return Wait(0.2f);
                Capture("50_event_hud");
                // 반복 사냥 중: [보스 도전] 버튼이 나와도 SSS 판 · 글이 겹치지 않음
                S.bossFarm = true; HUD.I.Refresh(); yield return null; HUD.I.Refresh();
                var bossB = (Button)typeof(HUD).GetField("bossBtn", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(HUD.I);
                bool clear = bossB && bossB.gameObject.activeInHierarchy && ssB && !Wr(ssB).Overlaps(Wr(bossB.transform)) && !Wr(stB).Overlaps(Wr(bossB.transform)) && !Wr(bmB).Overlaps(Wr(bossB.transform));
                Check(clear, $"반복 사냥 중 [보스 도전] 버튼과 990원 · 폭탄 · SSS 판이 안 겹침 (보스 도전 아래 {(bossB ? Wr(bossB.transform).yMin : 0):0.00} · SSS 위 {(ssB ? Wr(ssB).yMax : 0):0.00})");
                yield return Wait(0.2f);
                Capture("50b_event_hud_bossfarm");
                S.bossFarm = false; HUD.I.Refresh();
                // 누르면 구매 (배치 시험 = 바로 지급) · 3번 사면 홈 아이콘이 사라짐
                int inv0 = 0; foreach (var c in S.inv) if (c >= 0 && Tables.GradeOf(c) == 6) inv0++; foreach (var c in S.slots) if (c >= 0 && Tables.GradeOf(c) == 6) inv0++;
                for (int k = 0; k < 3; k++) { var b = HUD.I.root.Find("SssBullet/SssBtn"); if (b && b.gameObject.activeInHierarchy) b.GetComponent<Button>().onClick.Invoke(); HUD.I.Refresh(); }
                int inv1 = 0; foreach (var c in S.inv) if (c >= 0 && Tables.GradeOf(c) == 6) inv1++; foreach (var c in S.slots) if (c >= 0 && Tables.GradeOf(c) == 6) inv1++; foreach (var c in S.pendingBullets) if (Tables.GradeOf(c) == 6) inv1++;
                Check(inv1 - inv0 == 3 && Iap.RandLeft(sssRow) == 0 && !HUD.I.root.Find("SssBullet").gameObject.activeSelf, $"SSS 아이콘 3번 누름 → SSS 총알 +{inv1 - inv0} · 남은 횟수 {Iap.RandLeft(sssRow)} · 아이콘 숨김");
                S.iapOnce.Clear(); S.iapOnce.AddRange(on0); S.starterSeenAt = seen0; S.bossFarm = farm0; GM.bossPhase = phase0; HUD.I.Refresh();
            }

            // ---------- 미션: 매일 한 일차씩 열림 · 앞을 다 깨지 않아도 넘어감 · 던전은 3 x 일차 누적 ----------
            int iLogin = 0, iKill = 1, iMine = 2, iBoss = 3, iFriend = 4;
            GM.EventTick();
            Check(S.eventProg[iLogin] == 1 && GM.EventMissionReady(1, iLogin) && GM.EventDot, "접속 = 그날 달성 · 빨간 점");
            int c0 = S.eventCoins;
            Check(GM.EventClaimMission(1, iLogin) == null && S.eventCoins == c0 + 1 && GM.EventClaimedAt(1, iLogin) && GM.EventClaimMission(1, iLogin) != null, "미션 받기: 코인 +1 · 두 번 못 받음");
            Check(GM.EventClaimMission(1, iKill) != null && S.eventCoins == c0 + 1, "달성 전엔 못 받음");
            Check(!GM.EventMissionReady(2, iLogin) && GM.EventClaimMission(2, iLogin) != null, "아직 안 열린 2일차는 못 받음");
            S.eventProg[iKill] = 0;   // 시험 중에도 전투가 돌아 실제 처치가 먼저 쌓여 있을 수 있음
            for (int i = 0; i < 1999; i++) GM.EventAdd(GameManager.EvKill);
            Check(S.eventProg[iKill] == 1999 && !GM.EventMissionReady(1, iKill), "좀비 1,999마리 = 아직");
            var tgt = Tables.Zombies[0];
            var zz = Zombie.Spawn(tgt, Field.I.RandomRoad(0.5f, 0.6f, 1f), 1, 0);
            GM.OnTargetDead(zz);
            Check(S.eventProg[iKill] == 2000 && GM.EventMissionReady(1, iKill), "실제 처치로 2,000마리 달성");
            for (int i = 0; i < 50; i++) GM.EventAdd(GameManager.EvKill);
            Check(S.eventProg[iKill] == 2000, "처치는 열린 일차만큼만 쌓임 (1일째 = 2,000)");
            bool noAds0 = S.noAds; S.noAds = true;
            S.statMines = Math.Max(1, S.statMines); S.bossLv = Math.Max(1, S.bossLv); S.friendBest = Math.Max(1, S.friendBest);
            S.mineTickets = 9; S.bossTickets = 9; S.friendTickets = 9;
            GM.SweepMine(); CloseAll();
            Check(S.eventProg[iMine] == 1 && !GM.EventMissionReady(1, iMine) && GM.EventShowTarget(iMine, 1) == 2, "비밀던전 소탕 = 누적 +1 · 1일차 목표 2번 (1번은 아직) — 11-24 사용자 \"던전은 다 2번\"");
            Check(GM.StartMine() == null && S.eventProg[iMine] == 2 && GM.EventMissionReady(1, iMine), "비밀던전 입장 = 누적 +1 · 2번 = 1일차 달성");
            GM.ExitDungeon(); yield return Wait(0.2f); CloseAll();
            GM.SweepBoss(); CloseAll();
            Check(S.eventProg[iBoss] == 1, "보스 던전 소탕 = 누적 +1");
            Check(GM.StartBossRaid() == null && S.eventProg[iBoss] == 2, "보스 던전 입장 = 누적 +1");
            GM.ExitDungeon(); yield return Wait(0.2f); CloseAll();
            GM.SweepFriend(); CloseAll();
            Check(S.eventProg[iFriend] == 1, "친구 던전 소탕 = 누적 +1");
            Check(GM.StartFriend() == null && S.eventProg[iFriend] == 2, "친구 던전 입장 = 누적 +1");
            GM.ExitDungeon(); yield return Wait(0.2f); CloseAll();
            S.noAds = noAds0;
            var pop = EventPopup.OpenTab(1);
            yield return Wait(0.3f);
            Capture("51_event_missions");

            // 다 깨지 않아도 다음 날 2일차가 열림
            Check(GM.EventOpenDays == 1 && !GM.EventDayDone(1), "1일째: 1일차만 열림 · 아직 다 안 깸");
            GameManager.EventClockOverride = start + 86400 + 60; GM.EventTick();
            Check(GM.EventOpenDays == 2 && !GM.EventDayDone(1) && S.eventProg[iLogin] == 2 && GM.EventMissionReady(2, iLogin), "다 깨지 않아도 다음 날 2일차가 열림 · 접속 2일");
            Check(GM.EventMissionReady(1, iKill) && GM.EventClaimMission(1, iKill) == null, "지난 일차 미션도 나중에 받을 수 있음");
            for (int i = 0; i < 2000; i++) GM.EventAdd(GameManager.EvKill);
            Check(GM.EventShowValue(iKill, 2) == 2000 && GM.EventMissionReady(2, iKill), "2일차 처치 2,000 (누적 4,000)");
            // 안 열렸던 던전을 나중에 깨면 1일차부터 / 2 · 4 · 6 ... 28
            S.eventProg[iBoss] = 0;
            Check(!GM.EventMissionReady(1, iBoss), "보스 던전 0번 = 1일차 미달성");
            S.eventProg[iBoss] = 2;
            Check(GM.EventMissionReady(1, iBoss) && !GM.EventMissionReady(2, iBoss), "나중에 2번 깨면 1일차부터 달성");
            S.eventProg[iBoss] = 4;
            Check(GM.EventMissionReady(2, iBoss) && GM.EventShowTarget(iBoss, 2) == 4 && GM.EventShowTarget(iBoss, 14) == 28 && GM.EventShowTarget(iFriend, 14) == 28 && GM.EventShowTarget(iMine, 14) == 28, "던전 목표 = 일차 x 2 (2일차 4번 · 14일차 28번 · 비밀 · 보스 · 친구 모두)");
            pop.TapDay(5);
            Check(pop.SelDay != 5, "안 열린 일차는 고를 수 없음");
            pop.TapDay(2); pop.Refresh();
            Check(pop.SelDay == 2, "일차 칸을 눌러 2일차 보기");

            // 14일차 끝: 접속 14일 · 처치 28,000 · 던전 28번
            GameManager.EventClockOverride = start + 13 * 86400 + 60; GM.EventTick();
            S.eventCoins = 0;
            S.eventProg[iLogin] = 14; S.eventProg[iKill] = 28000; S.eventProg[iMine] = 28; S.eventProg[iBoss] = 28; S.eventProg[iFriend] = 28;
            for (int d = 0; d < 14; d++) S.eventClaimed[d] = 0;
            for (int d = 1; d <= 14; d++) for (int i = 0; i < 5; i++) GM.EventClaimMission(d, i);
            Check(GM.EventMissionCoins == 70 && S.eventCoins == 70 && !GM.EventMissionDot, "14일차까지 다 받으면 무료 70코인");
            GameManager.EventClockOverride = start + 3600;
            pop.ShowTab(0); yield return Wait(0.1f);

            // ---------- 뽑기 ----------
            var cnt = new Dictionary<string, int>();
            for (int i = 0; i < 2000; i++) { var r = GameManager.EventRoll((i + 0.5) / 2000); cnt[r.id] = cnt.TryGetValue(r.id, out var v) ? v + 1 : 1; }
            bool exact = true; foreach (var r in Tables.EventPool) exact &= cnt.TryGetValue(r.id, out var v) && v == (int)Math.Round(r.weight * 20);
            Check(exact, "뽑기 비중이 표와 정확히 같음 (산타 0.5% · 상자 1.0% …)");
            S.skins.Remove(18); S.supplies.Remove(26); if (S.skin == 18) S.skin = 0;
            S.eventCoins = 11; S.eventPulls = 0;
            var got = new List<EventPrize>();
            Check(GM.EventPull(12, got) != null && S.eventCoins == 11 && S.eventPulls == 0, "코인이 모자라면 못 뽑음");
            pop.ShowTab(0); yield return Wait(0.2f);
            Capture("52_event_gacha");
            {   // 11-24 결함 검증 의견 "추천대로": 확률 정보에 랜덤 총알 종류별 · 친구 카드 친구별 · 상점 SSS 랜덤 총알 [확률]
                bool sum100 = true;
                foreach (int g in new[] { 0, 1, 6 }) { double s2 = 0; var tr = Tables.TypeRates(g); foreach (var kv in tr) s2 += kv.Value; sum100 &= tr.Count >= 2 && Math.Abs(s2 - 100) < 1e-6; }
                var rp2 = HUD.I.Open<EventRatePopup>(); yield return null;
                string txt = ""; foreach (var t in rp2.GetComponentsInChildren<Text>(true)) txt += t.text + "\n";
                bool evRates = txt.Contains(L.F("{0} 랜덤 총알 종류", Tables.GradeName(0))) && txt.Contains(L.F("{0} 랜덤 총알 종류", Tables.GradeName(1))) && txt.Contains(L.T("카피친구 랜덤 카드"))
                               && txt.Contains(Tables.WeaponName(Tables.TypeRates(1)[0].Key));
                Capture("52b_event_rates");
                rp2.Close();
                var sssR = Tables.Shop.Find(x => x.id == HUD.SssId);
                var shop = HUD.I.Open<ShopPopup>(); shop.ShowTab(sssR.tab); yield return null;
                Transform rateB = null; foreach (var t in shop.GetComponentsInChildren<Button>(true)) if (t.name == "RateBtn") rateB = t.transform;
                if (rateB) rateB.GetComponent<Button>().onClick.Invoke();
                yield return null;
                var bp = HUD.I.Get<RandBulletRatePopup>();
                int lines = 0; if (bp) foreach (var t in bp.GetComponentsInChildren<Text>(true)) if (t.text.EndsWith("%")) lines++;
                bool shopRates = rateB && bp && bp.gameObject.activeSelf && lines == Tables.TypeRates(6).Count;
                Capture("52c_shop_sss_rates");
                if (bp) bp.Close(); shop.Close();
                Check(sum100 && evRates && shopRates, $"확률 표시: 랜덤 총알 종류별(D · C · SSS 합 100%) · 친구 카드 친구별 · 상점 SSS [확률] 창 {lines}종");
                pop = EventPopup.OpenTab(0);
            }
            pop.Pull(1);
            Check(pop.Busy && S.eventCoins == 10 && S.eventPulls == 1 && pop.LastPrizes.Count == 1, "1회 뽑기: 코인 -1 · 누적 +1 · 보상 먼저 지급");
            yield return Wait(0.55f);
            Capture("53_event_anim");
            yield return WaitUntil(() => pop.ResultOpen, 5f);
            Check(pop.ResultOpen && pop.ResultCells == 1, "연출 끝 → 결과 1칸");
            Capture("54_event_result1");
            pop.CloseResult(); yield return null;
            pop.Pull(10); yield return null; pop.SkipAnim();
            yield return WaitUntil(() => pop.ResultOpen, 3f);
            Check(pop.ResultOpen && pop.ResultCells == 10 && S.eventCoins == 0 && S.eventPulls == 11, "10회 뽑기 + 화면 눌러 건너뛰기 → 결과 10칸");
            yield return Wait(0.15f);
            {   // 11-24 보상 아이콘 퀄업: 결과 칸 그림이 옛 그림(동전 · 다이아 한 알 · 권총)이 아니라 새 보상 그림 · 총알은 메달 위에
                int oldPic = 0, newPic = 0;
                foreach (var im in pop.GetComponentsInChildren<Image>(true))
                {
                    if (im.name != "Pic" || !im.sprite) continue;
                    string sn = im.sprite.name;
                    if (sn == "UI/icon_money" || sn == "UI/icon_gem" || sn == "UI/icon_pistol" || sn == "Relic/shard" || sn == "Friend/friend_card") oldPic++;
                    if (sn.StartsWith("Event/reward_")) newPic++;
                }
                Check(oldPic == 0 && newPic >= 8, $"10회 결과 칸 그림 = 새 보상 아이콘 {newPic}개 · 옛 아이콘 {oldPic}개");
            }
            Capture("55_event_result10");
            pop.CloseResult(); yield return null;

            // 연출 중에 창을 닫아도 보상은 그대로 · 다시 열림
            S.eventCoins = 1; int pulls0 = S.eventPulls;
            pop.Pull(1); yield return Wait(0.6f); pop.Close();
            Check(!pop.Busy && !pop.gameObject.activeSelf && S.eventPulls == pulls0 + 1 && S.eventCoins == 0 && pop.transform.Find("Panel/Content/GachaView/MachineBox/Hint") == null, "연출 중 창을 닫아도 보상 유지 · 연출 흔적 없음");
            yield return null;
            pop = EventPopup.OpenTab(0);

            // ---------- 누적 보상 ----------
            for (int i = 0; i < S.inv.Count; i++) S.inv[i] = -1;
            S.pendingBullets.Clear();
            S.eventMile.Clear(); S.eventPulls = 29;
            Check(!GM.EventMileReady(30) && GM.EventClaimMile(30, got) != null, "29회 = 30회 보상 못 받음");
            S.eventPulls = 250;
            foreach (int pulls in new[] { 30, 70, 150, 250 }) { var er = GM.EventClaimMile(pulls, got); Check(er == null && got.Count == 1, $"{pulls}회 보상: {(got.Count > 0 ? got[0].label : er)}"); }
            Check(S.inv.Contains(30) && S.inv.Contains(40) && S.inv.Contains(50) && S.inv.Contains(54), "A·S·SS 기본 + SS 레이저 총알이 들어옴");
            Check(GM.EventClaimMile(30, got) != null, "같은 누적 보상은 한 번만");
            S.skins.Remove(18); S.supplies.Remove(26);   // 앞의 10회 뽑기에서 실제로 나왔을 수 있음
            double atk0 = Stats.SkinAtk, sup0 = Stats.SupplyBoss;
            S.eventPulls = 300;
            Check(GM.EventClaimMile(300, got) == null && got.Count == 2 && S.skins.Contains(18) && S.supplies.Contains(26), "300회: 산타 + 선물 상자 확정");
            Check(Math.Abs(Stats.SkinAtk - atk0 - 80) < 1e-6 && Math.Abs(Stats.SupplyBoss - sup0 - 2.5) < 1e-6, $"보유 효과가 능력치에 더해짐 (공격력 +{Stats.SkinAtk - atk0} · 보스 +{Stats.SupplyBoss - sup0})");
            double g0 = S.gems;
            S.eventMile.Remove(300);
            GM.EventClaimMile(300, got);
            Check(S.gems - g0 == 2500 && got.TrueForAll(x => x.dup), "이미 가진 산타 · 상자 → 다이아 1,500 + 1,000");

            // 산타를 실제로 입어 봄 (뼈대 · 총)
            Check(GM.BuySkin(18) == null && S.skin == 18, "산타 장착");
            pop.Close();
            yield return Wait(0.5f);
            Capture("56_event_santa");
            S.skin = 0; Squad.I.SetSkin(0);

            // ---------- 코인 수급 ----------
            S.eventCoins = 0; S.eventAdUsed = 0; S.eventAdDay = SaveData.Today; S.eventGemCoins = 0;
            Check(GM.EventAdLeft == 1 && GM.EventAdCoin() == null && S.eventCoins == 1 && GM.EventAdLeft == 0 && GM.EventAdCoin() != null && S.eventCoins == 1, "광고 코인 하루 1번");
            S.eventAdDay = "20000101";
            Check(GM.EventAdLeft == 1, "다음 날 광고 코인 다시");
            S.gems = 1000; S.eventCoins = 0;
            Check(GM.EventBuyCoins(10) == null && S.gems == 0 && S.eventCoins == 10, "다이아 1,000 → 코인 10");
            Check(GM.EventBuyCoins(1) != null && S.eventCoins == 10, "다이아가 없으면 교환 안 됨");
            S.gems = 1e6; S.eventGemCoins = e.gemLimit - 1;
            Check(GM.EventBuyCoins(2) != null && GM.EventBuyCoins(1) == null && GM.EventGemCoinsLeft == 0, $"교환 제한 {e.gemLimit}개");

            // ---------- 11-24 결함 검증: 안 열린 콘텐츠 상품 · 꽉 찬 인벤토리 · 확률 경계값 ----------
            {
                var give = typeof(GameManager).GetMethod("EventGive", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                int best0 = S.bestEver; S.bestEver = 0;   // 유물 · 친구 던전 잠김 (1-2 에서 이벤트를 시작한 사람)
                bool locked = !GM.RelicOpen && !GM.FriendOpen;
                double gd = S.gems;
                var ps = (EventPrize)give.Invoke(GM, new object[] { "Rare", "RiftShards", 0, 60.0, 80.0, "균열의 파편" });
                var pf = (EventPrize)give.Invoke(GM, new object[] { "Common", "FriendCards", 0, 2.0, 50.0, "카피친구 랜덤 카드" });
                S.bestEver = best0;
                var skDup = new EventPrize { type = "Skin", code = 18, dup = true, amount = 1500, baseAmount = 1500 };
                var tmp = UIKit.Rect(HUD.I.root, "TmpPic");
                foreach (var p in new[] { ps, pf, skDup }) EventPopup.PrizePic(tmp, p.type, p.code, Vector2.zero, 100, p.dup, p.baseAmount);
                var pics = tmp.GetComponentsInChildren<Image>(true);
                string pn = string.Join(" · ", Array.ConvertAll(pics, x => x.sprite ? x.sprite.name.Replace("Event/", "") : "?"));
                UnityEngine.Object.DestroyImmediate(tmp.gameObject);
                Check(locked && ps.dup && pf.dup && S.gems - gd == 130 && ps.label.Contains("80") && pf.label.Contains("50")
                      && pics.Length == 3 && pics[0].sprite.name == "Event/reward_gem_s" && pics[1].sprite.name == "Event/reward_gem_s" && pics[2].sprite.name == "Event/reward_gem_l",
                      $"안 열린 유물 · 친구 던전 상품 = 다이아 80 · 50 (그림 {pn} — 다이아 알 · 알 · 산타 겹침 1,500 = 주머니)");
                var sl0 = new List<int>(S.slots); var iv0 = new List<int>(S.inv); var pd0 = new List<int>(S.pendingBullets);
                for (int i = 0; i < S.slots.Count; i++) if (S.slots[i] < 0) S.slots[i] = 0;
                for (int i = 0; i < S.inv.Count; i++) if (S.inv[i] < 0) S.inv[i] = 0;
                var pb = (EventPrize)give.Invoke(GM, new object[] { "Common", "RandBullet", 0, 1.0, 0.0, "D등급 랜덤 총알" });
                bool waited = S.pendingBullets.Count == pd0.Count + 1 && S.pendingBullets[^1] == pb.code && pb.type == "Bullet" && Tables.GradeOf(pb.code) == 0;
                S.slots.Clear(); S.slots.AddRange(sl0); S.inv.Clear(); S.inv.AddRange(iv0); S.pendingBullets.Clear(); S.pendingBullets.AddRange(pd0);
                Check(waited, "장착 칸 · 인벤토리가 꽉 차도 뽑은 총알은 기다림 칸에 (잃지 않음)");
                Check(GameManager.EventRoll(0) == Tables.EventPool[0] && GameManager.EventRoll(1.0) == Tables.EventPool[^1] && GameManager.EventRoll(0.999999) == Tables.EventPool[^1],
                      "확률 경계값: 0 = 첫 줄 · 1.0(Random.value 최댓값) = 마지막 줄 (오류 없음)");
            }

            // ---------- 컬렉션 ----------
            S.skins.Remove(18); S.supplies.Remove(26); S.gems = 1e6;
            Check(GM.BuySkin(18) != null && !S.skins.Contains(18) && GM.BuySupply(26) != null && !S.supplies.Contains(26), "이벤트 상품은 다이아로 못 삼");
            var sp = HUD.I.Open<SkinPopup>();
            var cellT = sp.transform.Find("Panel/Content/Scroll/Inner/Skin18");
            bool sText = false;
            if (cellT) foreach (var t in cellT.GetComponentsInChildren<Text>()) sText |= t.text == L.T("이벤트 획득");
            Check(cellT && cellT.gameObject.activeSelf && sText, "코스튬 창: 산타 = 가격 대신 이벤트 획득");
            sp.GetType().GetMethod("Tap", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(sp, new object[] { 18 });
            var cp = HUD.I.Get<ConfirmPopup>();
            Check(cp && cp.gameObject.activeSelf && cp.BoxText.Contains("80") && BtnOf(cp, L.T("이벤트로 이동")) != null, "안 가진 산타 누르면 보유 효과 + [이벤트로 이동]");
            yield return Wait(0.2f);
            Capture("57_event_collection");
            cp.Close(); sp.Close();
            var su = HUD.I.Open<SupplyPopup>();
            var suT = su.transform.Find("Panel/Content/Scroll/Inner/Supply26");
            bool uText = false;
            if (suT) foreach (var t in suT.GetComponentsInChildren<Text>()) uText |= t.text == L.T("이벤트 획득");
            Check(suT && suT.gameObject.activeSelf && uText, "보급품 창: 선물 상자 = 이벤트 획득");
            su.Close();

            // ---------- 끝난 뒤 ----------
            S.eventCoins = 7; S.eventPulls = 70; S.eventMile.Clear(); S.eventMile.Add(30);
            for (int d = 0; d < 14; d++) S.eventClaimed[d] = 0;
            for (int i = 0; i < 5; i++) S.eventProg[i] = 0;
            S.eventProg[0] = 1; S.eventProg[1] = Tables.EventMissions[1].target;   // 1일차 접속 · 처치 달성했지만 안 받음
            for (int i = 0; i < S.inv.Count; i++) S.inv[i] = -1;
            S.gems = 0;
            GameManager.EventClockOverride = end;
            GM.EventTick(); HUD.I.Refresh();
            Check(!GM.EventOn && S.eventSettled && S.eventCoins == 0 && S.gems == 9 * 30 && !evBtn.gameObject.activeSelf, $"끝: 코인 7 + 안 받은 미션 2 = 다이아 {S.gems} · 아이콘 숨김");
            Check(S.eventMile.Contains(70) && S.inv.Contains(40), "끝: 달성하고 안 받은 70회 보상도 지급");
            cp = HUD.I.Get<ConfirmPopup>();
            Check(cp && cp.gameObject.activeSelf, "끝: 정산 안내 창");
            yield return Wait(0.2f);
            Capture("58_event_settle");
            cp.Close();
            double g1 = S.gems; GM.EventTick(); GM.EventSettle();
            Check(S.gems == g1, "정산은 한 번만");
            GameManager.EventClockOverride = start + 3600;
            Check(!GM.EventOn, "시계를 되돌려도 정산한 이벤트는 다시 안 열림");
            GameManager.EventClockOverride = end;
            sp = HUD.I.Open<SkinPopup>();
            Check(cellT && !cellT.gameObject.activeSelf, "끝난 뒤 안 가진 산타는 코스튬 창에서 사라짐 (이전 모양)");
            sp.Close();
            su = HUD.I.Open<SupplyPopup>();
            Check(suT && !suT.gameObject.activeSelf, "끝난 뒤 안 가진 선물 상자도 사라짐");
            su.Close();
            S.skins.Add(18);
            sp = HUD.I.Open<SkinPopup>();
            Check(cellT && cellT.gameObject.activeSelf, "끝난 뒤에도 가진 산타는 그대로");
            sp.Close();

            // 11-24 결함 검증: 다음 빌드에서 표의 Enabled 를 0 으로 꺼도, 참여한 세이브는 끝나면 정산 (전엔 정산이 영영 안 됨)
            CloseAll();
            S.eventSettled = false; S.eventCoins = 3; S.gems = 0; e.on = false;
            GameManager.EventClockOverride = end + 60; GM.EventTick();
            bool offSettled = S.eventSettled && S.eventCoins == 0 && S.gems == 3 * e.expireGems;
            e.on = true;
            Check(offSettled, $"표에서 이벤트를 꺼도 참여한 세이브는 끝나면 정산 (코인 3 = 다이아 {S.gems})");
            CloseAll();
            // 끝난 뒤 처음 설치(참여 안 함): 참여 칸을 만들지 않고 아무것도 주지 않음
            S.eventId = ""; S.eventSettled = false; S.eventCoins = 0; S.gems = 0;
            GM.EventTick(); HUD.I.Refresh();
            Check(S.eventId == "" && !GM.EventOn && S.gems == 0 && GM.EventNoticeForTest == null && !evBtn.gameObject.activeSelf, "끝난 뒤 처음 설치: 이벤트 없음 · 정산 창 없음");
            S.eventId = e.id; S.eventSettled = true;   // 아래 저장 · 읽기 검사는 정산한 세이브로

            // ---------- 옛 세이브 ----------
            var oldSave = SaveData.ParseFixed("{\"gold\":5,\"gems\":7,\"inv\":[-1],\"slots\":[0]}");
            Check(oldSave != null && oldSave.eventId == "" && oldSave.eventLoginDay == 0 && oldSave.eventProg.Count == 5 && oldSave.eventClaimed.Count == 14, "옛 세이브(이벤트 칸 없음)도 읽힘");
            var back = SaveData.ParseFixed(S.ToJson());
            Check(back != null && back.eventSettled && back.eventId == e.id, "이벤트 칸 저장 · 읽기");

            // 되돌림
            GameManager.EventClockOverride = 0;
            CloseAll();
            JsonUtility.FromJsonOverwrite(bak, S);
            Squad.I.SetSkin(S.skin);
            Squad.I.Rebuild();
            GM.ApplyTint();
            GM.Notify();
            yield return Wait(0.2f);
        }
    }
}

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace KachiGun.EditorTools
{
    /// <summary>11-20 2차 업데이트 자동 시험 (PlayTest 10-2c) — 11-20 2차 수정(수정.docx · 기획서 의견) 기준:
    /// 표 · 시너지(SSS 이상 · 15-1) · 치명타/처형/번개/빙결/연쇄 폭발 · 도감(25-1) · 연구소(장착 칸 · 연구 슬롯 결제) · 차원 균열(45-1) · 유물 · 무료 파편 · SSS 랜덤 총알 · 보스 체력 막대.
    /// 끝나면 세이브의 2차 칸 · 진행도 · 장착 · 결제 기록을 되돌려 뒤 시험에 영향이 없게</summary>
    public partial class PlayTestRunner
    {
        IEnumerator Update2Tour()
        {
            var S = SaveData.Cur; var GM = GameManager.I;
            int be0 = S.bestEver, stage0 = S.stage; double gems0 = S.gems;
            var slotBak = new List<int>(S.slots); var invBak = new List<int>(S.inv); var onceBak = new List<string>(S.iapOnce);
            // ---------- 표 ----------
            Check(Tables.Synergies.Count == 10 && Tables.Research.Count == 8 && Tables.Relics.Count == 12 && Tables.Affixes.Count == 5 && Tables.RelicMaxLv == 10 && Tables.CodexTiers.Count == 10,
                  $"2차 표: 시너지 {Tables.Synergies.Count} · 연구 {Tables.Research.Count} · 유물 {Tables.Relics.Count} · 변이 {Tables.Affixes.Count} · 유물 최대 Lv.{Tables.RelicMaxLv}");
            Check(Tables.Unlock("synergy")?.stageIdx == 70 && Tables.Unlock("codex")?.stageIdx == 120 && Tables.Unlock("rift")?.stageIdx == 220, "해금 (2차 수정): 시너지 15-1 · 도감·연구소 25-1 · 차원 균열 45-1");
            Check(Tables.Zombie("skeleton").minChapter == 45 && Tables.Zombie("eyeball").minChapter == 100 && Tables.Zombie("golem").minChapter == 75, "판타지 좀비 12종 45~100 챕터 (5챕터 간격)");
            int need = 0; for (int lv = 2; lv <= 10; lv++) need += Tables.RelicNeed(lv);
            int rpAll = 0; foreach (var r in Tables.Research) for (int lv = 1; lv <= r.maxLv; lv++) rpAll += Tables.ResearchCost(r, lv);
            int rpGet = 0; foreach (var z in Tables.Zombies) for (int t = 1; t <= 5; t++) rpGet += Tables.CodexTier(GameManager.IsBossRow(z), t).rp;
            Check(need == 99 && Tables.Zombies.Count == 59 && rpGet == 590 && rpAll <= rpGet && Tables.C("Relic_Pity") == 100 && Tables.C("Relic_Rate_Legend") == 1,
                  $"유물 만렙 조각 {need} · 천장 100 · 전설 1% · 도감 RP 합 {rpGet} · 연구 전부 {rpAll} RP");
            bool art = Resources.Load<Texture2D>("Art/Relic/shard") && Resources.Load<Texture2D>("Art/Gen/fireball");
            foreach (var r in Tables.Relics) art &= Resources.Load<Texture2D>("Art/Relic/" + r.icon) != null;
            foreach (var r in Tables.Research) art &= Resources.Load<Texture2D>("Art/Research/" + r.icon) != null;
            Check(art, "그림: 유물 12 · 연구 8 · 파편 · 화염구");
            // 11-20 치트 창 챕터 점프
            GM.CheatJumpChapter(45, true); yield return Wait(0.3f);
            Check(S.stage == 220 && S.bestEver == 220 && S.kills == 0 && !S.bossFarm && GM.mode == GameManager.Mode.Stage && GM.RiftOpen, $"치트 챕터 점프 45 → {SaveData.StageName(S.stage)} · 균열 열림");
            GM.CheatJumpChapter(3, true); yield return Wait(0.2f);
            Check(S.stage == 10 && S.bestEver == 10 && !GM.RiftOpen, "치트 챕터 점프 3 (해금도 맞춤) → 3-1 · 균열 다시 잠김");
            S.stage = stage0; S.bestEver = be0; GM.ApplyTint(); GM.Notify(); yield return Wait(0.2f);

            // ---------- 시너지 (15-1 · 세 칸 모두 SSS 이상) ----------
            SynergyRow M(string a, string b, string c, int g = 6) => Tactics.Match(new List<int> { Tables.Code(g, a), Tables.Code(g, b), Tables.Code(g, c) });
            string Id(SynergyRow r) => r == null ? "-" : r.id;
            Check(Id(M("single", "single", "single")) == "syn_single3" && Id(M("missile", "laser", "single")) == "syn_heavy" && Id(M("missile", "laser", "missile")) == "syn_heavy"
                  && Id(M("single", "pierce", "laser")) == "syn_hunter" && Id(M("shotgun", "fast", "pierce")) == "syn_suppress" && Id(M("single", "fast", "shotgun")) == "syn_tactical"
                  && M("single", "single", "fast") == null && Tactics.Match(new List<int> { Tables.Code(6, "single"), Tables.Code(6, "single"), -1 }) == null,
                  "시너지 판정: 같은 3 · 화력 지원 · 약점 포착 · 제압 사격 · 전술 분대 · 두 종류 = 없음 · 빈 칸 = 없음");
            Check(M("single", "single", "single", 5) == null && Id(Tactics.Match(new List<int> { Tables.Code(5, "single"), Tables.Code(5, "single"), Tables.Code(5, "single") }, true)) == "syn_single3",
                  "SS 등급(SSS 아래)이면 조합이 맞아도 시너지 없음 (수정.docx \"SSS등급 이상에서만\")");
            void Equip(string a, string b, string c, int g = 6) { S.slots[0] = Tables.Code(g, a); S.slots[1] = Tables.Code(g, b); S.slots[2] = Tables.Code(g, c); Squad.I.Rebuild(); GM.Notify(); }
            S.bestEver = 69; Equip("single", "single", "single");
            Check(Tactics.Active == null && Tactics.CritChance == 0, "15-1 전엔 시너지 없음 (SSS 단발 x3 이어도)");
            S.bestEver = 70; GM.Notify();
            Check(Id(Tactics.Active) == "syn_single3" && System.Math.Abs(Tactics.CritChance - 1) < 1e-6 && System.Math.Abs(Tactics.CritMul - 1.6) < 1e-6,
                  $"15-1 정밀 사격: 치명타 {Tactics.CritChance}% · 치명 피해 {Tactics.CritMul * 100:0}%");
            Equip("single", "single", "fast"); double spd0 = Stats.SpdMul, atk0 = Stats.AtkMul;
            Equip("fast", "fast", "fast"); double spdK = Stats.SpdMul / spd0;
            Equip("single", "fast", "shotgun"); double atkK = Stats.AtkMul / atk0, goldK = Tactics.GoldPct;
            Check(System.Math.Abs(spdK - 1.10) < 1e-6 && System.Math.Abs(atkK - 1.10) < 1e-6 && goldK == 10, $"탄막 폭주 공속 x{spdK:0.00} · 전술 분대 공격력 x{atkK:0.00} · 골드 +{goldK}%");
            Equip("shotgun", "shotgun", "shotgun");
            Check(Tactics.ExtraPellets == 3 && System.Math.Abs(Tactics.KnockMul - 1f) < 1e-4, "근접 제압: 산탄 +3발 (넉백은 그대로)");
            Equip("missile", "missile", "missile");
            Check(System.Math.Abs(Tactics.ExplodeRadiusMul - 1.10f) < 1e-4 && Tactics.BigMissileEvery == 0, "융단 폭격: 폭발 범위 x1.1 (대형 미사일 없음)");
            Equip("laser", "laser", "laser");
            Check(System.Math.Abs(Tactics.BeamThick - 1f) < 1e-4 && Tactics.BossPct == 10, "프리즘 과부하: 보스 피해 +10% · 레이저 굵기 그대로");
            Equip("shotgun", "fast", "pierce");
            Check(Tactics.WaveEvery == 100 && Tactics.WavePct == 200, "제압 사격: 100발마다 충격파 200%");
            Equip("single", "pierce", "laser"); float bt0 = Tables.Stage(S.stage).bossTime;
            Check(System.Math.Abs(GM.BossTimeMax - ((bt0 > 0 ? bt0 : Tables.Cf("BossTime")) + 3)) < 1e-3 && System.Math.Abs(Tactics.CritChance - 1) < 1e-6, $"약점 포착: 보스전 {GM.BossTimeMax:0}초 (+3) · 치명타 1%");
            H.Open<WeaponPopup>(); yield return Wait(0.35f);
            var wp = H.Get<WeaponPopup>();
            Check(wp.SynergyShown.Contains(L.T("약점 포착")) && GameObject.Find("Tab_rift") && GameObject.Find("Tab_synergy") && GameObject.Find("SynergyBar"), $"총알 창: 탭 [총알|시너지|유물] · 시너지 띠 \"{wp.SynergyShown}\"");
            Capture("22a_weapon_synergy");
            Equip("single", "pierce", "laser", 5); H.Get<WeaponPopup>().Refresh(); yield return Wait(0.2f);
            Check(wp.SynergyShown.Contains("SSS"), $"SS 등급이면 띠에 \"{wp.SynergyShown}\"");
            Equip("single", "pierce", "laser");
            GameObject.Find("SynergyBar").GetComponent<Button>().onClick.Invoke(); yield return Wait(0.35f);
            Check(H.Get<SynergyListPopup>() && H.Get<SynergyListPopup>().gameObject.activeSelf && !wp.gameObject.activeSelf, "시너지 띠 → [시너지] 탭 (조합 정보)");
            Capture("22b_synergy_list");
            CloseAll();

            // ---------- 치명타 · 처형 · 번개 · 빙결 · 연쇄 폭발 (연구 = 장착한 것만 · 시험은 연구 칸 5개를 잠시 엶) ----------
            for (int k = 2; k <= 5; k++) S.iapOnce.Add("research_slot_" + k);
            Equip("single", "single", "fast");   // 시너지 없음
            bool farm0 = S.bossFarm; S.bossFarm = true;   // 표적을 잡아도 스테이지 처치 수가 안 올라가게
            GameManager.Demo = true;
            GM.ClearTargets();
            var row = Tables.Zombie("basic");
            Zombie Dummy(Vector2 p, double hp, bool boss = false) { var z = Zombie.Spawn(row, p, hp, 0, boss ? 1.6f : 1f, boss); z.standStill = true; return z; }
            void SetRes(string id, int lv)
            {
                int i = S.researchIds.IndexOf(id); if (i < 0) { S.researchIds.Add(id); S.researchLv.Add(lv); } else S.researchLv[i] = lv;
                int e = S.researchEq.IndexOf(id);
                if (lv > 0 && e < 0) { int f = S.researchEq.IndexOf(""); if (f >= 0) S.researchEq[f] = id; }
                if (lv <= 0 && e >= 0) S.researchEq[e] = "";
            }
            SetRes("res_crit_rate", 10); SetRes("res_crit_dmg", 10);
            var dz = Dummy(new Vector2(3, Field.I.Home.y), 1e12);
            int normal = 0, crit = 0, other = 0;
            for (int i = 0; i < 400; i++)
            {
                double before = dz.hp;
                GM.Damage(dz, 100, dz.Pos + Vector2.left, 1, false);
                double d = before - dz.hp;
                if (System.Math.Abs(d - 100) < 1e-6) normal++; else if (System.Math.Abs(d - 200) < 1e-6) crit++; else other++;
            }
            Check(crit > 15 && normal > 300 && other == 0 && System.Math.Abs(Tactics.CritChance - 10) < 1e-6, $"치명타 Lv.10 (10% · 200%): 400번 중 치명타 {crit} · 보통 {normal} · 그 밖 {other}");
            yield return Wait(0.1f);
            Capture("22c_crit_numbers");
            SetRes("res_crit_rate", 0); SetRes("res_crit_dmg", 0); SetRes("res_exec", 10);
            var bz = Dummy(new Vector2(4, Field.I.Home.y), 1000, true);
            bz.hp = 190;
            double b0 = bz.hp; GM.Damage(bz, 10, bz.Pos + Vector2.left, 1, false);
            Check(System.Math.Abs(b0 - bz.hp - 11) < 1e-6 && bz.execShown, $"보스 처형 Lv.10: 체력 19% 보스에 10 → {b0 - bz.hp:0.#} 피해 (+10%, 20% 이하) · 처형! 글자");
            Destroy(bz.gameObject); Destroy(dz.gameObject); yield return null;
            SetRes("res_exec", 0); SetRes("res_chain", 10); SetRes("res_frost", 10);
            var center = Dummy(new Vector2(2, Field.I.Home.y), 1e12);
            var near = new List<Zombie>();
            for (int i = 0; i < 4; i++) near.Add(Dummy(new Vector2(2.6f + i * 0.5f, Field.I.Home.y + (i % 2 == 0 ? 0.4f : -0.4f)), 1e12));
            int c0 = GM.chainCount, f0 = GM.frostCount;
            for (int i = 0; i < 300 && GM.chainCount == c0; i++) { GM.Damage(center, 50, center.Pos + Vector2.left, 1, false); yield return null; }
            int zapped = near.FindAll(z => z.hp < z.maxHp).Count;
            Check(GM.chainCount > c0 && zapped == 4, $"연쇄 번개 Lv.10 (5%): 터짐 · 주변 {zapped}마리 맞음 (최대 10마리)");
            for (int i = 0; i < 4; i++) for (int k = 0; k < 400 && GM.frostCount == f0; k++) GM.Damage(center, 50, center.Pos + Vector2.left, 1, false);
            yield return null;
            double fz = center.hp; GM.Damage(center, 100, center.Pos + Vector2.left, 1, false); double fd = fz - center.hp;
            Check(GM.frostCount > f0 && center.Frozen && System.Math.Abs(fd - 110) < 1e-6, $"빙결 탄두 Lv.10 (1%): 빙결 · 빙결된 적 100 → {fd} 피해 (+10%)");
            Capture("22d_chain_frost");
            SetRes("res_chain", 0); SetRes("res_frost", 0); SetRes("res_corpse", 10);
            int k0 = GM.corpseCount;
            for (int i = 0; i < 250 && GM.corpseCount == k0; i++)
            {
                var v = Dummy(new Vector2(2.2f, Field.I.Home.y), 500);
                GM.Damage(v, 1e6, v.Pos + Vector2.left, 1, false);
                yield return null;
            }
            Check(GM.corpseCount > k0, $"연쇄 폭발 Lv.10 (5%): 처치할 때 폭발");
            SetRes("res_corpse", 0);
            GM.ClearTargets();
            GameManager.Demo = false;
            S.iapOnce.Clear(); S.iapOnce.AddRange(onceBak);

            // ---------- 도감 · 연구소 (25-1) ----------
            S.codexIds.Clear(); S.codexKills.Clear(); S.codexClaimed.Clear(); S.researchIds.Clear(); S.researchLv.Clear(); S.researchRp = 0; S.researchResetDay = "";
            for (int i = 0; i < S.researchEq.Count; i++) S.researchEq[i] = "";
            S.bestEver = 119; GM.Notify();
            CollectionTabs.Open(0); yield return Wait(0.3f);
            Check(GameObject.Find("CollTab3") && GameObject.Find("CollTab3").transform.Find("Lock").gameObject.activeSelf, "25-1 전엔 컬렉션 [도감] 탭 잠김");
            CloseAll();
            S.bestEver = 120; GM.Notify();
            GameManager.Demo = true;
            var v2 = Dummy(new Vector2(30, 0), 1);
            GM.Damage(v2, 10, v2.Pos, 1, false); yield return null;
            GameManager.Demo = false;
            Check(GM.CodexKills("basic") == 1, "처치하면 도감 처치 수 +1");
            int bi = S.codexIds.IndexOf("basic"); S.codexKills[bi] = 300;
            S.codexIds.Add("ogre"); S.codexKills.Add(15); S.codexClaimed.Add(0);
            Check(GM.CodexReady(row) && GM.AnyCodexReady, "좀비 300마리 → 받을 단계 있음 (빨간 점)");
            double g1 = S.gems;
            int n1 = GM.ClaimAllCodex(out var cg, out var crp);
            Check(n1 == 4 && System.Math.Abs(cg - 160) < 1e-6 && crp == 4 && S.researchRp == 4 && S.gems - g1 == cg,
                  $"[모두 받기]: 좀비 2단계(50·250) + 오우거 2단계(5·15) → 다이아 {cg} · RP {crp}");
            S.codexKills[bi] = 1200; GM.Notify();
            CollectionTabs.Open(CollectionTabs.CodexTab); yield return Wait(0.4f);
            var cp = H.Get<CodexPopup>();
            Check(cp && cp.gameObject.activeSelf && cp.ReadyShown >= 1 && GameObject.Find("Codex_basic").transform.Find("ReadyGlow").gameObject.activeSelf, $"[도감] 탭 → 받을 칸 {cp.ReadyShown} · 금색 테두리");
            Capture("22e_codex");
            GameObject.Find("CodexTglResearch").GetComponent<Button>().onClick.Invoke(); yield return Wait(0.3f);
            Check(H.Get<ResearchPopup>().gameObject.activeSelf && !cp.gameObject.activeSelf && Tactics.ResearchSlotsOpen == 1, "토글 → 전술 연구소 · 장착 칸 1개 열림");
            S.researchRp = 40; GM.Notify();
            int cost1 = Tables.ResearchCost(Tables.ResearchOf("res_crit_rate"), 1);
            GameObject.Find("ResUp_res_crit_rate").GetComponent<Button>().onClick.Invoke(); yield return Wait(0.2f);
            Check(Tactics.ResLv("res_crit_rate") == 1 && S.researchRp == 40 - cost1 && S.researchEq[0] == "res_crit_rate" && System.Math.Abs(Tactics.CritChance - 1) < 1e-6,
                  $"[연구] 치명타 훈련 Lv.1 (RP -{cost1}) · 빈 칸에 자동 장착 · 치명타 +1%");
            double off0 = GameManager.OfflineMaxSec;
            GM.ResearchUp("res_offline"); GM.ResearchUp("res_offline");
            Check(Tactics.ResLv("res_offline") == 2 && !GM.ResearchEquipped("res_offline") && GameManager.OfflineMaxSec == off0 && GM.EquipResearch("res_offline") != null,
                  "칸이 1개라 보급 최적화는 장착 안 됨 → 효과 없음 · [장착] 누르면 \"칸이 가득\"");
            Check(Iap.NextResSlot == 2, "상점 다음 연구 슬롯 = 2번째");
            Iap.Buy("research_slot_4");
            Check(Tactics.ResearchSlotsOpen == 1, "3·4번째는 앞 칸을 먼저 사야 함");
            Iap.Buy("research_slot_2"); yield return Wait(0.2f);
            Check(Tactics.ResearchSlotsOpen == 2 && GM.EquipResearch("res_offline") == null && System.Math.Abs(GameManager.OfflineMaxSec / 3600 - (Tables.C("Offline_MaxHours", 8) + 0.8)) < 1e-6,
                  $"연구 슬롯 2번째 구매(2,900원) → 칸 2개 · 보급 최적화 장착 → 방치 최대 {GameManager.OfflineMaxSec / 3600:0.#}시간");
            H.Get<ResearchPopup>().Refresh(); yield return Wait(0.2f);
            Capture("22f_research");
            ShopPopup.OpenFor("research_slot_3"); yield return Wait(0.3f);
            var shopNames = new List<string>(); foreach (var t in H.Get<ShopPopup>().GetComponentsInChildren<Text>()) shopNames.Add(t.text);
            Check(shopNames.Contains(L.T("연구 슬롯 3번째")) && !shopNames.Contains(L.T("연구 슬롯 2번째")) && !shopNames.Contains(L.T("연구 슬롯 4번째")) && shopNames.Contains(L.T("SSS 등급 랜덤 총알")),
                  "상점 [패키지]: 다음 연구 슬롯(3번째)만 · SSS 등급 랜덤 총알");
            Capture("22o_shop_package");
            CloseAll();
            int spent = GM.ResearchSpent, rpB = S.researchRp; double gr = S.gems;
            Check(GM.ResearchReset() == null && S.researchRp == rpB + spent && Tactics.ResLv("res_crit_rate") == 0 && S.gems == gr && S.researchEq.TrueForAll(x => x == ""),
                  $"연구 초기화 (오늘 무료) → RP {spent} 돌려받음 · 장착도 비움");
            GM.ResearchUp("res_crit_rate");
            Check(GM.ResearchReset() == null && S.gems == gr - Tables.C("Research_Reset_Gems", 100), "두 번째 초기화 = 다이아 100");
            CloseAll();

            // ---------- SSS 랜덤 총알 (1,900원 · 최대 3번) ----------
            for (int i = 0; i < S.inv.Count; i++) S.inv[i] = -1;
            for (int k = 0; k < 4; k++) Iap.Buy("sss_random_bullet");
            int sss = S.inv.FindAll(c => c >= 0 && Tables.GradeOf(c) == 6).Count;
            Check(sss == 3 && Iap.RandLeft(Tables.Shop.Find(x => x.id == "sss_random_bullet")) == 0, $"SSS 랜덤 총알 4번 눌러도 3개 (한도 3) — {string.Join(", ", S.inv.FindAll(c => c >= 0).ConvertAll(c => Tables.WeaponName(c)))}");
            for (int i = 0; i < S.inv.Count; i++) S.inv[i] = invBak[i];

            // ---------- 차원 균열 · 유물 (45-1) ----------
            for (int i = 0; i < S.relicLv.Count; i++) { S.relicLv[i] = 0; S.relicPieces[i] = 0; }
            for (int i = 0; i < S.relicSlots.Count; i++) S.relicSlots[i] = -1;
            S.riftBest = 0; S.riftSel = 0; S.riftShards = 0; S.relicPity = 0; S.riftTickets = 2; S.riftAdUsed = 0; S.shardAdUsed = 0;
            S.bestEver = 219; S.stage = 219; GM.Notify(); yield return Wait(0.25f);
            Check(!GM.RiftOpen && GM.StartRift() != null, "45-1 전엔 차원 균열 잠김");
            S.bestEver = 220; S.stage = 220; GM.Notify(); yield return Wait(0.3f);
            string ut = H.ToastText;
            Check(GM.RiftOpen && ut != null && ut.Contains(L.T("차원 균열이 열렸습니다! (2부 개방)")), $"45-1 → 차원 균열 열림 알림 \"{ut}\"");
            GameObject.Find("Nav_friend").GetComponent<Button>().onClick.Invoke(); yield return Wait(0.3f);
            Check(H.Get<FriendDungeonPopup>().gameObject.activeSelf && GameObject.Find("Tab_rift"), "[던전] → 친구 던전 + 탭 [친구 던전 | 차원 균열]");
            GameObject.Find("Tab_rift").GetComponent<Button>().onClick.Invoke(); yield return Wait(0.35f);
            var rp = H.Get<RiftPopup>();
            Check(rp.gameObject.activeSelf && rp.ShownLv == 1 && rp.AffixShown.Length > 0 && GM.RiftAdLeft == 3, $"[차원 균열] 탭 → Lv.1 · 오늘의 변이 \"{GM.TodayAffix?.name}\" · 광고 입장 3");
            Check(Tables.RiftStage(1) == 220 && Tables.RiftStage(2) == 230, $"균열 Lv.1 = {SaveData.StageName(Tables.RiftStage(1))} · Lv.2 = {SaveData.StageName(Tables.RiftStage(2))}");
            Capture("22g_rift_enter");
            GameObject.Find("RiftGo").GetComponent<Button>().onClick.Invoke(); yield return Wait(0.3f);
            int waves = GM.RiftWaves;
            bool titan = GM.riftAffix != null && GM.riftAffix.id == "affix_titan";
            Check(GM.mode == GameManager.Mode.Rift && S.riftTickets == 1 && GM.riftWave == 1 && GM.DungeonLeft > 0, $"입장 → 웨이브 1/{waves} (좀비 {GM.DungeonLeft}) · 무료 {S.riftTickets} 남음");
            bool fantasy = true;
            foreach (var t in Target.All) if (t is Zombie z) fantasy &= Tables.RiftZombies.Exists(x => x.id == z.row.id) || z.row.role == "보물";
            Check(fantasy, "균열에 나오는 좀비 = 판타지 좀비 (Rift_Zombies)");
            yield return Wait(0.6f);
            Capture("22h_rift_wave1");
            for (int w = 1; w < waves; w++)
            {
                GM.KillAllForTest();
                yield return WaitUntil(() => GM.riftWave > w, 3f);
                Check(GM.riftWave == w + 1 && GM.mode == GameManager.Mode.Rift, $"웨이브 {w} 처치 → 웨이브 {GM.riftWave}");
            }
            bool bossNow = false; foreach (var t in Target.All) if (t is Zombie z && z.Alive && z.isBoss) bossNow = true;
            yield return Wait(0.4f);
            Check(bossNow && H.BossBarShown && H.BossBarText.Length > 0, $"마지막 웨이브 = 균열 보스 · 아래 보스 체력 막대 \"{H.BossBarText}\"");
            Capture("22i_rift_boss");
            GM.KillAllForTest(); yield return Wait(0.5f);
            var res = H.Get<ResultPopup>();
            Check(res.gameObject.activeSelf && !H.BossBarShown, "보스 처치 → 결과 창 · 보스 막대 사라짐");
            Capture("22j_rift_result");
            int sh0 = S.riftShards;
            res.Close(); yield return Wait(0.3f);
            int want = (int)System.Math.Round(Tables.RiftShards(1) * (titan ? GM.riftAffix.v2 : 1));
            Check(GM.mode == GameManager.Mode.Stage && S.riftShards - sh0 == want && S.riftBest == 1 && GM.RiftSelLv == 2, $"[받기] → 파편 +{S.riftShards - sh0} · 깬 단계 {S.riftBest} → 다음 Lv.{GM.RiftSelLv}");
            S.riftBest = 4; S.riftSel = 0; S.riftTickets = 1;
            Check(GM.RiftFirstBonus(5) && !GM.RiftFirstBonus(4), "Lv.5 처음 = 첫 돌파 보너스 단계");
            double gB = S.gems; int sB = S.riftShards;
            GM.StartRift(); yield return Wait(0.2f);
            for (int w = 0; w < GM.RiftWaves && GM.mode == GameManager.Mode.Rift; w++) { GM.KillAllForTest(); yield return Wait(1.0f); }
            H.Get<ResultPopup>().Close(); yield return Wait(0.3f);
            Check(S.riftBest == 5 && S.gems - gB == Tables.C("Rift_First_Gems", 300) && S.riftShards - sB >= Tables.Ci("Rift_First_Shards"),
                  $"Lv.5 첫 돌파: 다이아 +{S.gems - gB} · 파편 +{S.riftShards - sB}");
            Check(GM.StartRift() != null || S.riftAdUsed == 1, "무료 입장을 다 쓰면 광고 입장");
            if (GM.mode == GameManager.Mode.Rift) { GM.ExitDungeon(); yield return Wait(0.2f); }
            // 변이별: 군단 · 중갑 (날짜와 상관없이)
            GameManager.TestAffix = "affix_swarm"; S.riftTickets = 1; S.riftSel = 1;
            GM.StartRift(); yield return Wait(0.3f);
            int nz = 0; double hpz = 0; foreach (var t in Target.All) if (t is Zombie z && z.Alive && !z.isBoss && z.row.role != "보물") { nz++; hpz = z.maxHp / z.row.hpMul; }
            double want1 = Tables.Stage(Tables.RiftStage(1)).hp * 0.55;
            Check(GM.riftWave == 1 && GM.RiftWaves == 3 && nz == 40 && System.Math.Abs(hpz / want1 - 1) < 1e-6, $"군단 균열: 웨이브 1 잡졸 {nz}마리 (20 x2) · 체력 x0.55 · 웨이브 3개");
            yield return Wait(0.5f);
            Capture("22h2_rift_swarm");
            GM.KillAllForTest(); yield return WaitUntil(() => GM.riftWave == 2, 3f);
            int ne = 0; bool big = true; foreach (var t in Target.All) if (t is Zombie z && z.Alive) { ne++; big &= Tables.RiftZombies.Exists(x => x.id == z.row.id && x.wave == "Elite"); }
            Check(GM.riftWave == 2 && ne == 10 && big, $"웨이브 2 = 엘리트 {ne}마리 (5 x2)");
            GM.ExitDungeon(); yield return Wait(0.2f);
            GameManager.TestAffix = "affix_armor"; S.riftTickets = 1;
            GM.StartRift(); yield return Wait(0.2f);
            Zombie az = null; foreach (var t in Target.All) if (t is Zombie z && z.Alive) { az = z; break; }
            double a0 = az.hp; GM.Damage(az, 100, az.Pos + Vector2.left, 1, false, GameManager.SrcBullet); double dN = a0 - az.hp;
            a0 = az.hp; GM.Damage(az, 100, az.Pos + Vector2.left, 1, false, GameManager.SrcPierce); double dP = a0 - az.hp;
            Check(System.Math.Abs(dN - 80) < 1e-6 && System.Math.Abs(dP - 135) < 1e-6, $"중갑 균열: 일반 100 → {dN} · 관통 100 → {dP}");
            GM.ExitDungeon(); yield return Wait(0.2f);
            GameManager.TestAffix = null;

            // 유물: 소환 · 천장 100 · 자동 장착 · 레벨 업 · 칸 3개(균열 Lv.5) · 효과
            S.riftShards = 1000; S.relicPity = 0;
            Check(GM.SummonRelic(10) == null && GM.lastPull.Count == 10 && S.riftShards == 100, $"10회 소환 (파편 900) → {GM.lastPull.Count}개");
            int owned = 0; foreach (var l in S.relicLv) if (l > 0) owned++;
            int eq = 0; foreach (var k in S.relicSlots) if (k >= 0) eq++;
            Check(owned >= 1 && eq == Mathf.Min(owned, 3) && Tactics.RelicSlotsOpen == 3, $"처음 얻은 유물 {owned}종 → 빈 칸에 자동 장착 {eq} (균열 Lv.5 깸 = 칸 3개)");
            RelicPullPopup.Show(); yield return Wait(0.35f);
            Check(H.Get<RelicPullPopup>().Shown == 10, "소환 결과 창 10칸");
            Capture("22k_relic_pull");
            CloseAll();
            S.relicPity = Tables.Ci("Relic_Pity") - 1; S.riftShards = 100;
            GM.SummonRelic(1);
            Check(Tables.Relics[GM.lastPull[0].k].grade == "Legend" && S.relicPity == 0, $"천장: {Tables.Ci("Relic_Pity")}번째 = 전설 확정 ({L.T(Tables.Relics[GM.lastPull[0].k].name)})");
            for (int i = 0; i < S.relicLv.Count; i++) { S.relicLv[i] = 0; S.relicPieces[i] = 0; }
            for (int i = 0; i < S.relicSlots.Count; i++) S.relicSlots[i] = -1;
            int fang = Tables.Relics.FindIndex(r => r.id == "rel_fang"), glass = Tables.Relics.FindIndex(r => r.id == "rel_hourglass"), mag = Tables.Relics.FindIndex(r => r.id == "rel_mag");
            double crit0 = Tactics.CritChance, atkR0 = Stats.AtkMul; float bt1 = GM.BossTimeMax;
            S.relicLv[fang] = 1; S.relicLv[glass] = 10; S.relicLv[mag] = 10;
            Check(GM.EquipRelic(fang) == null && GM.EquipRelic(glass) == null && GM.EquipRelic(mag) == null, "유물 3개 장착");
            Check(System.Math.Abs(Tactics.CritChance - crit0 - 5) < 1e-6 && System.Math.Abs(GM.BossTimeMax - bt1 - 8) < 1e-3 && Tactics.MagEvery == 3
                  && System.Math.Abs(Stats.AtkMul / atkR0 - (1 + 21 * 2 / 100.0)) < 1e-6,
                  $"송곳니 치명타 +5% · 모래시계 Lv.10 보스전 +8초 · 탄창 Lv.10 = 3발마다 · 보유 효과 Lv 합 21 → 공격력 x{Stats.AtkMul / atkR0:0.00}");
            S.riftBest = 0; GM.Notify();
            Check(Tactics.RelicSlotsOpen == 2 && Tactics.MagEvery == 0, "균열 Lv.5 전엔 3번째 칸이 닫혀 효과 없음");
            S.riftBest = 5; GM.Notify();
            S.relicPieces[fang] = 1;
            Check(GM.RelicReady(Tables.Relics[fang]) && GM.RelicLevelUp(fang) == null && S.relicLv[fang] == 2 && S.relicPieces[fang] == 0, "조각 1개 → 송곳니 Lv.2");
            S.riftShards = 250; S.shardAdUsed = 0;
            H.Open<WeaponPopup>(); yield return Wait(0.25f);
            GameObject.Find("Tab_rift").GetComponent<Button>().onClick.Invoke(); yield return Wait(0.35f);
            var rlp = H.Get<RelicPopup>();
            var wdot = GameObject.Find("Nav_weapon")?.transform.Find("Dot");
            Check(rlp.gameObject.activeSelf && wdot && wdot.gameObject.activeSelf && GameObject.Find("OwnBox"), "[총알] → [유물] 탭 · 보유 효과 상자 · 아래 [총알] 버튼 빨간 점 (무료 파편 남음)");
            Capture("22l_relic");
            RelicInfoPopup.Show(fang); yield return Wait(0.3f);
            Capture("22m_relic_info");
            CloseAll();
            int shA = S.riftShards;
            Check(GM.AdShards() == null && S.riftShards - shA == 40 && GM.ShardAdLeft == 2, "광고 무료 파편 +40 (하루 3번 중 1번)");
            GM.AdShards(); GM.AdShards();
            Check(GM.ShardAdLeft == 0 && GM.AdShards() != null && S.riftShards - shA == 120, "하루 3번 다 받으면 끝 (파편 +120)");
            ShopPopup.OpenFor("free_shards_ad"); yield return Wait(0.3f);
            Capture("22n_shop_free_shards");
            CloseAll();

            // ---------- 되돌리기 ----------
            for (int i = 0; i < S.relicLv.Count; i++) { S.relicLv[i] = 0; S.relicPieces[i] = 0; }
            for (int i = 0; i < S.relicSlots.Count; i++) S.relicSlots[i] = -1;
            S.codexIds.Clear(); S.codexKills.Clear(); S.codexClaimed.Clear(); S.researchIds.Clear(); S.researchLv.Clear(); S.researchRp = 0;
            for (int i = 0; i < S.researchEq.Count; i++) S.researchEq[i] = "";
            S.riftBest = 0; S.riftSel = 0; S.riftShards = 0; S.relicPity = 0; S.riftTickets = 2; S.riftAdUsed = 0; S.shardAdUsed = 0;
            S.bestEver = be0; S.stage = stage0; S.gems = gems0; S.bossFarm = farm0;
            S.iapOnce.Clear(); S.iapOnce.AddRange(onceBak);
            for (int i = 0; i < 3; i++) S.slots[i] = slotBak[i];
            for (int i = 0; i < S.inv.Count; i++) S.inv[i] = invBak[i];
            Squad.I.Rebuild(); GM.ApplyTint(); GM.Notify();
            AudioManager.RefreshBgm(); yield return Wait(0.8f);   // 스테이지 번호를 되돌려 바뀐 배경음을 지금 바꿔 둠 (뒤 음량 시험이 겹쳐 바꾸는 중에 걸리지 않게)
        }

        static HUD H => HUD.I;
    }
}

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace KachiGun.EditorTools
{
    /// <summary>11-20 2차 업데이트 자동 시험 (PlayTest 10-2c) — 11-20 2차 수정(수정.docx · 기획서 의견) 기준:
    /// 표 · 시너지(SSS 이상 · 15-1 · 11-20 밸런스 새 효과) · 치명타/처형/번개/빙결/연쇄 폭발/감속 · 도감(25-1) · 연구소(장착 칸 · 연구 슬롯 결제) · 차원 균열(45-1) · 유물 · 무료 파편 · SSS 랜덤 총알 · 보스 체력 막대.
    /// 끝나면 세이브의 2차 칸 · 진행도 · 장착 · 결제 기록을 되돌려 뒤 시험에 영향이 없게</summary>
    public partial class PlayTestRunner
    {
        IEnumerator Update2Tour()
        {
            var S = SaveData.Cur; var GM = GameManager.I;
            BaseWall.Invincible = true;   // 11-20 본진: 2차 시험 중엔 본진이 안 무너지게 (본진 시험 BaseTour 에서만 끔)
            int be0 = S.bestEver, stage0 = S.stage; double gems0 = S.gems;
            var slotBak = new List<int>(S.slots); var invBak = new List<int>(S.inv); var onceBak = new List<string>(S.iapOnce);
            // ---------- 표 ----------
            Check(Tables.Synergies.Count == 10 && Tables.Research.Count == 8 && Tables.Relics.Count == 12 && Tables.Affixes.Count == 5 && Tables.RelicMaxLv == 10 && Tables.CodexTiers.Count == 10,
                  $"2차 표: 시너지 {Tables.Synergies.Count} · 연구 {Tables.Research.Count} · 유물 {Tables.Relics.Count} · 변이 {Tables.Affixes.Count} · 유물 최대 Lv.{Tables.RelicMaxLv}");
            Check(Tables.Unlock("synergy")?.stageIdx == 70 && Tables.Unlock("codex")?.stageIdx == 120 && Tables.Unlock("rift")?.stageIdx == 170, "해금: 시너지 15-1 · 도감·연구소 25-1 · 차원 균열 · 유물 35-1");
            Check(Tables.Zombie("skeleton").minChapter == 45 && Tables.Zombie("eyeball").minChapter == 100 && Tables.Zombie("golem").minChapter == 75, "판타지 좀비 12종 45~100 챕터 (5챕터 간격)");
            int need = 0; for (int lv = 2; lv <= 10; lv++) need += Tables.RelicNeed(lv);
            int rpAll = 0; foreach (var r in Tables.Research) for (int lv = 1; lv <= r.maxLv; lv++) rpAll += Tables.ResearchCost(r, lv);
            int rpGet = 0; foreach (var z in Tables.Zombies) for (int t = 1; t <= 5; t++) rpGet += Tables.CodexTier(GameManager.IsBossRow(z), t).rp;
            Check(need == 99 && Tables.Zombies.Count == 59 && rpGet == 590 && rpAll <= rpGet && Tables.C("Relic_Pity") == 50 && Tables.C("Relic_Rate_Legend") == 2,
                  $"유물 만렙 조각 {need} · 천장 50 · 전설 2% (11-20 밸런스) · 도감 RP 합 {rpGet} · 연구 전부 {rpAll} RP");
            bool art = Resources.Load<Texture2D>("Art/Relic/shard") && Resources.Load<Texture2D>("Art/Gen/fireball") && Resources.Load<Texture2D>("Art/Gen/barrier");
            foreach (var r in Tables.Relics) art &= Resources.Load<Texture2D>("Art/Relic/" + r.icon) != null;
            foreach (var r in Tables.Research) art &= Resources.Load<Texture2D>("Art/Research/" + r.icon) != null;
            Check(art, "그림: 유물 12 (방패 · 환영 카피 새로) · 연구 8 · 파편 · 화염구 · 본진 울타리");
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
            Check(Id(Tactics.Active) == "syn_single3" && System.Math.Abs(Tactics.CritChance - 13) < 1e-6 && System.Math.Abs(Tactics.CritMul - 2.5) < 1e-6,
                  $"15-1 정밀 사격: 치명타 피해 {Tactics.CritMul * 100:0}% (+100) · 치명타 {Tactics.CritChance}% (덤) → 기대 피해 x{Tactics.ExpectedCritMul:0.00}");
            Equip("single", "single", "fast"); double spd0 = Stats.SpdMul, atk0 = Stats.AtkMul, gold0 = Stats.GoldMul;
            Equip("fast", "fast", "fast"); double spdK = Stats.SpdMul / spd0;
            Equip("missile", "laser", "single"); double atkK = Stats.AtkMul / atk0;
            Equip("single", "fast", "shotgun"); double goldK = Stats.GoldMul / gold0;
            Check(System.Math.Abs(spdK - 1.20) < 1e-6 && System.Math.Abs(atkK - 1.20) < 1e-6 && System.Math.Abs(goldK - 1.20) < 1e-6, $"탄막 폭주 공속 x{spdK:0.00} · 화력 지원 공격력 x{atkK:0.00} · 전술 분대 골드 x{goldK:0.00}");
            Equip("shotgun", "shotgun", "shotgun");
            Check(System.Math.Abs(Tactics.KnockMul - 1.5f) < 1e-4 && System.Math.Abs(Tactics.TypeDmgMul("shotgun") - 1.2) < 1e-6 && Tactics.TypeDmgMul("single") == 1, "근접 제압: 넉백 x1.5 · 산탄 피해 +20%");
            Equip("pierce", "pierce", "pierce");
            Check(Tactics.ExtraPierce == 2 && System.Math.Abs(Tactics.TypeDmgMul("pierce") - 1.2) < 1e-6, "관통 일섬: 관통 +2 · 관통탄 피해 +20%");
            Equip("missile", "missile", "missile");
            Check(System.Math.Abs(Tactics.NormalDmgMul - 1.2) < 1e-6 && Tactics.BossDmgMul == 1, "융단 폭격: 일반 몬스터 피해 +20% (보스는 그대로)");
            Equip("laser", "laser", "laser");
            Check(System.Math.Abs(Tactics.BeamThick - 1.2f) < 1e-4 && System.Math.Abs(Tactics.BossDmgMul - 1.2) < 1e-6 && Tactics.NormalDmgMul == 1, "프리즘 과부하: 보스 피해 +20% (따로 곱) · 레이저 굵기 x1.2");
            Equip("shotgun", "fast", "pierce");
            Check(Tactics.SlowChance == 10 && Tactics.SlowDmgPct == 20, "제압 사격: 명중 10% 확률로 감속 · 감속된 적 피해 +20%");
            Equip("single", "pierce", "laser");
            Check(Id(Tactics.Active) == "syn_hunter" && System.Math.Abs(Tactics.CritChance - 40) < 1e-6, $"약점 포착: 치명타 확률 {Tactics.CritChance}% (+40)");
            H.Open<WeaponPopup>(); yield return Wait(0.35f);
            var wp = H.Get<WeaponPopup>();
            Check(wp.SynergyShown.Contains(L.T("약점 포착")) && GameObject.Find("Tab_relic") && GameObject.Find("Tab_synergy") && wp.SynergyGlowOn && GameObject.Find("SynergyBar"), $"총알 창: 탭 [총알|시너지|유물] · 켜진 시너지 띠 = 금색 테두리 \"{wp.SynergyShown}\"");
            Capture("22a_weapon_synergy");
            Equip("single", "pierce", "laser", 5); H.Get<WeaponPopup>().Refresh(); yield return Wait(0.2f);
            Check(wp.SynergyShown.Contains("SSS"), $"SS 등급이면 띠에 \"{wp.SynergyShown}\"");
            Equip("single", "pierce", "laser");
            GameObject.Find("SynergyBar").GetComponent<Button>().onClick.Invoke(); yield return Wait(0.35f);
            Check(H.Get<SynergyListPopup>() && H.Get<SynergyListPopup>().gameObject.activeSelf && !wp.gameObject.activeSelf, "시너지 띠 → [시너지] 탭 (조합 정보)");
            var sssNote = GameObject.Find("SssNote");
            var hunterGlow = GameObject.Find("Syn_syn_hunter")?.transform.Find("ActiveGlow");
            Check(sssNote && sssNote.GetComponentInChildren<Text>().text.Contains("SSS") && hunterGlow && hunterGlow.gameObject.activeSelf,
                  "수정_01: [시너지] 탭 \"SSS 등급 총알부터 적용\" 상자 · 켜진 시너지 줄 금색 테두리");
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
                if (System.Math.Abs(d - 100) < 1e-6) normal++; else if (System.Math.Abs(d - 210) < 1e-6) crit++; else other++;
            }
            Check(crit > 70 && normal > 200 && other == 0 && System.Math.Abs(Tactics.CritChance - 30) < 1e-6 && System.Math.Abs(Tactics.CritMul - 2.1) < 1e-6,
                  $"치명타 훈련 Lv.10 (20%) + 치명타 증폭 Lv.10 (+60% · 덤 10%): 400번 중 치명타 {crit} (210) · 보통 {normal} · 그 밖 {other}");
            yield return Wait(0.1f);
            Capture("22c_crit_numbers");
            SetRes("res_crit_rate", 0); SetRes("res_crit_dmg", 0); SetRes("res_exec", 10);
            var bz = Dummy(new Vector2(4, Field.I.Home.y), 1000, true);
            bz.hp = 240;
            double b0 = bz.hp; GM.Damage(bz, 10, bz.Pos + Vector2.left, 1, false);
            Check(System.Math.Abs(b0 - bz.hp - 16) < 1e-6 && bz.execShown, $"보스 처형 Lv.10: 체력 24% 보스에 10 → {b0 - bz.hp:0.#} 피해 (+60%, 25% 이하) · 처형! 글자");
            Destroy(bz.gameObject); Destroy(dz.gameObject); yield return null;
            SetRes("res_exec", 0); SetRes("res_chain", 10);
            var center = Dummy(new Vector2(2, Field.I.Home.y), 1e12);
            var near = new List<Zombie>();
            for (int i = 0; i < 4; i++) near.Add(Dummy(new Vector2(2.6f + i * 0.5f, Field.I.Home.y + (i % 2 == 0 ? 0.4f : -0.4f)), 1e12));
            int c0 = GM.chainCount, f0 = GM.frostCount; double chainDrop = 0;
            for (int i = 0; i < 300 && GM.chainCount == c0; i++) { double hb = center.hp; GM.Damage(center, 50, center.Pos + Vector2.left, 1, false); chainDrop = hb - center.hp; yield return null; }
            int zapped = near.FindAll(z => z.hp < z.maxHp).Count;
            Check(GM.chainCount > c0 && zapped == 4 && System.Math.Abs(chainDrop - 100) < 1e-6, $"연쇄 번개 Lv.10 (10%): 맞은 적도 번개 (50 → {chainDrop}) · 주변 {zapped}마리 (최대 6)");
            SetRes("res_chain", 0); SetRes("res_frost", 10);
            for (int i = 0; i < 4; i++) for (int k = 0; k < 400 && GM.frostCount == f0; k++) GM.Damage(center, 50, center.Pos + Vector2.left, 1, false);
            yield return null;
            double fz = center.hp; GM.Damage(center, 100, center.Pos + Vector2.left, 1, false); double fd = fz - center.hp;
            Check(GM.frostCount > f0 && center.Frozen && System.Math.Abs(fd - 112) < 1e-6, $"빙결 탄두 Lv.10 (5%): 빙결 · 빙결된 적 100 → {fd} 피해 (+12%)");
            Capture("22d_chain_frost");
            SetRes("res_frost", 0); SetRes("res_corpse", 10);
            int k0 = GM.corpseCount;
            for (int i = 0; i < 250 && GM.corpseCount == k0; i++)
            {
                var v = Dummy(new Vector2(2.2f, Field.I.Home.y), 500);
                GM.Damage(v, 1e6, v.Pos + Vector2.left, 1, false);
                yield return null;
            }
            Check(GM.corpseCount > k0, $"연쇄 폭발 Lv.10 (20%): 처치할 때 폭발");
            SetRes("res_corpse", 0);
            // 11-20 제압 사격: 명중하면 감속 → 감속된 적 +20%
            S.bestEver = 70; Equip("shotgun", "fast", "pierce");
            var sz = Dummy(new Vector2(2.4f, Field.I.Home.y - 0.6f), 1e12);
            int sl0 = GM.slowCount;
            for (int i = 0; i < 400 && GM.slowCount == sl0; i++) GM.Damage(sz, 10, sz.Pos + Vector2.left, 1, false);
            double sh = sz.hp; GM.Damage(sz, 100, sz.Pos + Vector2.left, 1, false); double sd = sh - sz.hp;
            Check(GM.slowCount > sl0 && sz.Slowed && System.Math.Abs(sd - 120) < 1e-6, $"제압 사격: 명중하다 감속 · 감속된 적 100 → {sd} 피해 (+20%)");
            // 11-20 검증 C-1: 미사일 폭발에도 번개가 걸림
            Equip("single", "single", "fast"); SetRes("res_chain", 10);
            int cm0 = GM.chainCount;
            for (int i = 0; i < 400 && GM.chainCount == cm0; i++) GM.Damage(sz, 10, sz.Pos + Vector2.left, 1, false, GameManager.SrcMissile);
            Check(GM.chainCount > cm0, "미사일 폭발(SrcMissile)에도 연쇄 번개가 걸림 (검증 C-1)");
            SetRes("res_chain", 0);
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
            Check(Tactics.ResLv("res_crit_rate") == 1 && S.researchRp == 40 - cost1 && S.researchEq[0] == "res_crit_rate" && System.Math.Abs(Tactics.CritChance - 2) < 1e-6,
                  $"[연구] 치명타 훈련 Lv.1 (RP -{cost1}) · 빈 칸에 자동 장착 · 치명타 +2%");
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
            var rpop = H.Get<ResearchPopup>();
            Check(rpop.SummaryShown.Contains(L.F("치명타 확률 +{0}%", 2)) && rpop.SummaryShown.Contains(L.F("방치 +{0}시간 · +{1}%p", 0.8, 4)) && GameObject.Find("CodexTglResearch").GetComponentInChildren<Text>().text == L.T("연구소"),
                  $"수정_01 연구소: 탭 [도감 | 연구소] · 위 효과 합계 \"{rpop.SummaryShown}\"");
            Capture("22f_research");
            GameObject.Find("ResInfo_res_crit_rate").GetComponent<Button>().onClick.Invoke(); yield return Wait(0.3f);
            var rinfo = H.Get<ResearchInfoPopup>();
            Check(rinfo && rinfo.gameObject.activeSelf && rinfo.BodyText.Contains(L.T("장착 중")) && rinfo.BodyText.Contains(U2.ResDesc(Tables.ResearchOf("res_crit_rate"), 2)),
                  "연구 아이콘을 누르면 정보 창 (지금 효과 · 다음 레벨 · 비용 상자)");
            Capture("22f2_research_info");
            rinfo.Close(); yield return Wait(0.2f);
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

            // ---------- SSS 랜덤 총알 (11-20 밸런스 2,900원 · 최대 3번) ----------
            Check(Tables.Shop.Find(x => x.id == "sss_random_bullet")?.priceValue == "2900", "SSS 등급 랜덤 총알 = 2,900원 (밸런스 의견)");
            for (int i = 0; i < S.inv.Count; i++) S.inv[i] = -1;
            for (int k = 0; k < 4; k++) Iap.Buy("sss_random_bullet");
            int sss = S.inv.FindAll(c => c >= 0 && Tables.GradeOf(c) == 6).Count;
            Check(sss == 3 && Iap.RandLeft(Tables.Shop.Find(x => x.id == "sss_random_bullet")) == 0, $"SSS 랜덤 총알 4번 눌러도 3개 (한도 3) — {string.Join(", ", S.inv.FindAll(c => c >= 0).ConvertAll(c => Tables.WeaponName(c)))}");
            for (int i = 0; i < S.inv.Count; i++) S.inv[i] = invBak[i];

            // ---------- 차원 균열 · 유물 (45-1) ----------
            for (int i = 0; i < S.relicLv.Count; i++) { S.relicLv[i] = 0; S.relicPieces[i] = 0; }
            for (int i = 0; i < S.relicSlots.Count; i++) S.relicSlots[i] = -1;
            S.riftBest = 0; S.riftSel = 0; S.riftShards = 0; S.relicPity = 0; S.riftTickets = 2; S.riftAdUsed = 0; S.shardAdUsed = 0;
            S.bestEver = 169; S.stage = 169; GM.Notify(); yield return Wait(0.25f);
            Check(!GM.RiftOpen && GM.StartRift() != null, "35-1 전엔 차원 균열 잠김");
            S.bestEver = 170; S.stage = 170; GM.Notify(); yield return Wait(0.3f);
            string ut = H.ToastText;
            Check(GM.RiftOpen && ut != null && ut.Contains(L.T("차원 균열이 열렸습니다! (2부 개방)")), $"35-1 → 차원 균열 열림 알림 \"{ut}\"");
            GameObject.Find("Nav_friend").GetComponent<Button>().onClick.Invoke(); yield return Wait(0.3f);
            Check(H.Get<FriendDungeonPopup>().gameObject.activeSelf && GameObject.Find("Tab_rift"), "[던전] → 친구 던전 + 탭 [친구 던전 | 차원 균열]");
            GameObject.Find("Tab_rift").GetComponent<Button>().onClick.Invoke(); yield return Wait(0.35f);
            var rp = H.Get<RiftPopup>();
            Check(rp.gameObject.activeSelf && rp.ShownLv == 1 && rp.AffixShown.Length > 0 && GM.RiftAdLeft == 3, $"[차원 균열] 탭 → Lv.1 · 오늘의 변이 \"{GM.TodayAffix?.name}\" · 광고 입장 3");
            Check(Tables.RiftStage(1) == 170 && Tables.RiftStage(2) == 180, $"균열 Lv.1 = {SaveData.StageName(Tables.RiftStage(1))} · Lv.2 = {SaveData.StageName(Tables.RiftStage(2))}");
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
            double want1 = Tables.Stage(Tables.RiftStage(1)).hp * Tables.C("Rift_Hp_Mul", 1) * 0.55;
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
            int fang = Tables.Relics.FindIndex(r => r.id == "rel_fang"), glass = Tables.Relics.FindIndex(r => r.id == "rel_hourglass"), phan = Tables.Relics.FindIndex(r => r.id == "rel_phantom");
            double crit0 = Tactics.CritChance, cm0r = Tactics.CritMul, atkR0 = Stats.AtkMul; float bt1 = GM.BossTimeMax;
            S.relicLv[fang] = 1; S.relicLv[glass] = 10; S.relicLv[phan] = 10;
            Check(GM.EquipRelic(fang) == null && GM.EquipRelic(glass) == null && GM.EquipRelic(phan) == null, "유물 3개 장착");
            Check(System.Math.Abs(Tactics.CritChance - crit0 - 3) < 1e-6 && System.Math.Abs(Tactics.CritMul - cm0r - 0.2) < 1e-6 && System.Math.Abs(GM.BossTimeMax - bt1 - 8) < 1e-3 && Tactics.PhantomPct == 600
                  && System.Math.Abs(Stats.AtkMul / atkR0 - (1 + 21 * Tables.C("Relic_Own_Atk", 2) / 100.0)) < 1e-6,
                  $"송곳니 치명 피해 +20% · 치명 +3% · 모래시계 Lv.10 보스전 +8초 · 무한의 카피바라 Lv.10 = 리더 600% · 보유 효과 Lv 합 21 → 공격력 x{Stats.AtkMul / atkR0:0.00}");
            S.riftBest = 0; GM.Notify();
            Check(Tactics.RelicSlotsOpen == 2 && Tactics.PhantomPct == 0, "균열 Lv.5 전엔 3번째 칸이 닫혀 효과 없음");
            S.riftBest = 5; GM.Notify();
            // 무한의 카피바라: Phantom_Gap 초마다 환영 카피 (시험은 기다리는 시간을 당김)
            var fPh = typeof(GameManager).GetField("phantomT", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            int ph0 = GM.phantomCount;
            fPh.SetValue(GM, (float)Tables.C("Phantom_Gap", 15) - 0.05f);
            yield return WaitUntil(() => GM.phantom != null, 3f);
            Check(GM.phantomCount > ph0 && GM.phantom && GM.phantom.weapon != null && System.Math.Abs(GM.phantom.dmgMul - 6) < 1e-6, $"무한의 카피바라: 환영 카피 나옴 (리더 총 · 피해 x{(GM.phantom ? GM.phantom.dmgMul : 0):0.#})");
            yield return Wait(0.6f);
            Capture("22p_phantom");
            yield return WaitUntil(() => GM.phantom == null, (float)Tables.C("Phantom_Time", 5) + 1f);
            Check(GM.phantom == null, "환영 카피는 Phantom_Time 초 뒤 사라짐");
            // 용의 심장 + 차원 시계: 하늘에서 화염구 · 확률로 한 번 더
            int dragon = Tables.Relics.FindIndex(r => r.id == "rel_dragon"), clock = Tables.Relics.FindIndex(r => r.id == "rel_clock");
            GM.UnequipRelic(phan); S.relicLv[dragon] = 10; S.relicLv[clock] = 10; GM.UnequipRelic(fang); GM.EquipRelic(dragon); GM.EquipRelic(clock);
            var fDr = typeof(GameManager).GetField("dragonT", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            int dr0 = GM.dragonCount, da0 = GM.dragonAgainCount;
            for (int t = 0; t < 30 && GM.dragonAgainCount == da0; t++)
            {
                fDr.SetValue(GM, (float)Tables.C("Dragon_Gap", 10) - 0.02f);
                yield return Wait(0.75f);
            }
            Check(GM.dragonCount > dr0 && GM.dragonAgainCount > da0 && Tactics.ClockPct == 60, $"용의 심장: 화염구 {GM.dragonCount - dr0}번 · 차원 시계 Lv.10 (60%) 한 번 더 {GM.dragonAgainCount - da0}번");
            GM.UnequipRelic(dragon); GM.UnequipRelic(clock); GM.EquipRelic(fang); S.relicLv[dragon] = 0; S.relicLv[clock] = 0;
            S.relicPieces[fang] = 1;
            Check(GM.RelicReady(Tables.Relics[fang]) && GM.RelicLevelUp(fang) == null && S.relicLv[fang] == 2 && S.relicPieces[fang] == 0, "조각 1개 → 송곳니 Lv.2");
            S.riftShards = 250; S.shardAdUsed = 0; Dots.ResetAll(); GM.Notify(); yield return Wait(0.25f);
            bool wdot0 = DotOn("Nav_weapon");   // 12-01 열어 보기 전 = 켜짐
            H.Open<WeaponPopup>(); yield return Wait(0.25f);
            GameObject.Find("Tab_relic").GetComponent<Button>().onClick.Invoke(); yield return Wait(0.35f);
            var rlp = H.Get<RelicPopup>();
            var wdot = GameObject.Find("Nav_weapon")?.transform.Find("Dot");
            Check(rlp.gameObject.activeSelf && wdot0 && wdot && !wdot.gameObject.activeSelf && GameObject.Find("OwnBox"), "[총알] → [유물] 탭 · 보유 효과 상자 · 아래 [총알] 버튼 빨간 점 (무료 파편 남음) → 열어 보면 꺼짐");
            Capture("22l_relic");
            RelicInfoPopup.Show(fang); yield return Wait(0.3f);
            var rip = H.Get<RelicInfoPopup>();
            Check(GameObject.Find("NowBox") && GameObject.Find("NextBox") && GameObject.Find("OwnBoxInfo") && rip.BodyText.Contains(U2.RelicDesc(Tables.Relics[fang], 2)),
                  "수정_01 유물 정보: 지금 효과 · 다음 레벨 · 보유 효과를 네모 상자에");
            Capture("22m_relic_info");
            CloseAll();
            int shA = S.riftShards;
            Check(GM.AdShards() == null && S.riftShards - shA == 40 && GM.ShardAdLeft == 2, "광고 무료 파편 +40 (하루 3번 중 1번)");
            GM.AdShards(); GM.AdShards();
            Check(GM.ShardAdLeft == 0 && GM.AdShards() != null && S.riftShards - shA == 120, "하루 3번 다 받으면 끝 (파편 +120)");
            ShopPopup.OpenFor("free_shards_ad"); yield return Wait(0.3f);
            Capture("22n_shop_free_shards");
            CloseAll();

            yield return BaseTour(S, GM, fang);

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
            BaseWall.Invincible = false; BaseWall.I?.Refill();
            AudioManager.RefreshBgm(); yield return Wait(2.0f);   // 스테이지 번호를 되돌려 바뀐 배경음을 지금 바꿔 둠 (뒤 음량 시험이 겹쳐 바꾸는 중에 걸리지 않게)
        }

        /// <summary>11-20 본진 시스템.docx: 울타리 · 좀비가 때림 · 무너지면 앞 스테이지 반복 사냥 · 방패 · 얼음 수정 · 던전 본진 붕괴 + 업데이트 내용 · 친구 던전 실패</summary>
        IEnumerator BaseTour(SaveData S, GameManager GM, int fang)
        {
            for (int i = 0; i < S.relicSlots.Count; i++) S.relicSlots[i] = -1;
            BaseWall.Invincible = false;
            GM.CheatJumpChapter(7, true);   // 7-1 (화면 Stage 글자까지 맞게)
            yield return Wait(0.4f);
            var bw = BaseWall.I;
            float frontCat = float.MinValue; foreach (var c in Squad.I.cats) frontCat = Mathf.Max(frontCat, c.transform.position.x);
            Check(System.Math.Abs(BaseWall.FrontX - frontCat - Tables.C("Base_Gap", 2.1)) < 1e-3 && Tables.C("Base_Gap", 1) >= 2 && bw.WheelCount == 2,
                  $"수정_01 울타리: 맨 앞 카피바라와 {BaseWall.FrontX - frontCat:0.0}칸 (한 마리 들어갈 만큼) · 위 · 아래 바퀴 {bw.WheelCount}개");
            float wa0 = bw.WheelAngle; Field.I.Scroll(0.8f); yield return null; yield return null;
            Check(bw.WheelAngle < wa0 - 30f, $"분대가 걸어가면(땅 0.8칸) 바퀴가 굴러감 {wa0:0} → {bw.WheelAngle:0}도");
            {   // 11-20 의견 "좀비는 본진을 넘지 않게": 울타리 왼쪽에 놓은 좀비 · 왼쪽으로 세게 밀친 좀비도 울타리 앞으로
                var zr0 = Tables.Zombie("basic");
                var inside = Zombie.Spawn(zr0, new Vector2(BaseWall.FrontX - 1.5f, Field.I.Home.y), 1e30, 0);
                yield return null; yield return null;
                bool okPos = inside.Pos.x >= BaseWall.FrontX - 0.01f;
                Check(okPos, $"울타리 안쪽에 나온 좀비도 울타리 앞으로 (x {inside.Pos.x:0.00} · 울타리 {BaseWall.FrontX:0.00})");
                Destroy(inside.gameObject);
            }
            Check(BaseWall.On && bw && bw.Shown && bw.SegCount >= 3 && System.Math.Abs(bw.maxHp - Tables.C("Base_Hp", 100)) < 1e-6 && bw.hp > 0,
                  $"본진: 울타리 {(bw ? bw.SegCount : 0)}칸 · 체력 {(bw ? bw.hp : 0):0}/{(bw ? bw.maxHp : 0):0}");
            // 좀비가 울타리까지 와서 때림 (안 죽게 체력을 크게)
            GM.ClearTargets(); BaseWall.Invincible = false;
            var zr = Tables.Zombie("basic");
            var wallZ = new List<Zombie>();
            for (int i = 0; i < 7; i++)
                wallZ.Add(Zombie.Spawn(zr, new Vector2(BaseWall.FrontX + 1.2f + (i % 3) * 0.5f, Mathf.Lerp(Field.I.RoadBottom + 0.3f, Field.I.RoadTop - 0.3f, i / 6f)), 1e30, 0));
            int h0 = bw.hits;
            yield return WaitUntil(() => bw.hits >= h0 + 4, 8f);
            bool at = wallZ.Exists(z => z && z.AtWall);
            Check(bw.hits > h0 && bw.hp < bw.maxHp && at, $"좀비가 울타리 앞에 멈춰 때림: {bw.hits - h0}대 · 본진 {bw.hp:0}/{bw.maxHp:0}");
            yield return Wait(0.2f);
            Capture("23a_base_wall");
            // 얼음 수정 Lv.10: 때린 좀비를 확률로 공격 속도 감소
            int cr = Tables.Relics.FindIndex(r => r.id == "rel_crystal"), sh = Tables.Relics.FindIndex(r => r.id == "rel_shield");
            S.relicLv[cr] = 10; GM.EquipRelic(cr);
            yield return WaitUntil(() => wallZ.Exists(z => z && z.AttackSlowed), 10f);
            Check(wallZ.Exists(z => z && z.AttackSlowed) && Tactics.CrystalChance == 60, "얼음 수정 Lv.10 (60%): 본진을 때린 좀비 공격 속도 감소");
            // 단단한 방패 Lv.10: 본진 체력 +80%
            S.relicLv[sh] = 10; GM.EquipRelic(sh); yield return null; yield return null;
            Check(System.Math.Abs(bw.maxHp - Tables.C("Base_Hp", 100) * 1.8) < 1e-6, $"단단한 방패 Lv.10: 본진 체력 {bw.maxHp:0} (+80%)");
            GM.UnequipRelic(cr); GM.UnequipRelic(sh); S.relicLv[cr] = 0; S.relicLv[sh] = 0;
            // 무너지면 → 앞 스테이지(깬 곳)로 물러나 반복 사냥 · [다음 스테이지 도전]
            int bc = GM.baseBreakCount;
            bw.hp = 0.5;
            yield return WaitUntil(() => GM.baseBreakCount > bc, 6f);
            string bn = H.ToastText;
            Check(GM.baseBreakCount > bc && S.stage == 29 && S.bossFarm && GM.FarmRetryNext && S.bestEver == 30 && bw.hp == bw.maxHp && bn != null && bn.Contains(L.T("본진이 무너졌다!")),
                  $"본진 붕괴 → Stage {SaveData.StageName(S.stage)} 로 물러나 반복 사냥 · 알림 \"{bn?.Replace("\n", " ")}\"");
            yield return Wait(0.3f);
            var bb = GameObject.Find("BossBtn") ?? FindBtnByLabel(L.T("다음 스테이지 도전"));
            Check(bb && bb.activeInHierarchy, "[다음 스테이지 도전] 버튼");
            Capture("23b_base_broken");
            // 결함_01: 물러나 반복 사냥하는 동안엔 본진 무적 — 또 무너져 계속 뒤로 밀리지 않음
            int bc2 = GM.baseBreakCount; double hpF = bw.hp;
            for (int i = 0; i < 5; i++) bw.Hit(null, bw.maxHp * 2);
            yield return Wait(0.2f);
            Check(BaseWall.FarmSafe && bw.hp == hpF && GM.baseBreakCount == bc2 && S.stage == 29 && S.bossFarm,
                  $"결함_01 반복 사냥 중엔 본진 무적: 큰 피해 5대 → 체력 {bw.hp:0}/{bw.maxHp:0} · 그대로 Stage {SaveData.StageName(S.stage)}");
            Check(GM.ChallengeBoss() == null && S.stage == 30 && !S.bossFarm && !GM.FarmRetryNext && !BaseWall.FarmSafe, "[다음 스테이지 도전] → 다시 Stage 7-1 (무적 풀림)");
            // 1-1 에선 그 자리에서 다시
            GM.ClearTargets(); S.stage = 0; GM.Notify();
            GM.BaseBroken();
            Check(S.stage == 0 && !S.bossFarm, "1-1 에서 무너지면 그대로 다시 시작");
            S.stage = 30; GM.ClearTargets(); GM.Notify();
            // 11-20 의견 "보스전 · 친구 던전 · 차원 균열엔 본진 없어야"
            S.bestEver = 220; S.riftTickets = 1; S.riftSel = 0;
            GM.StartRift(); yield return Wait(0.3f);
            Check(GM.mode == GameManager.Mode.Rift && !BaseWall.Visible && !bw.Shown, "차원 균열엔 울타리(본진) 없음");
            GM.ExitDungeon(); yield return Wait(0.2f);
            Check(BaseWall.Visible && bw.Shown, "스테이지로 돌아오면 울타리 다시");
            S.bestEver = 30; GM.Notify();

            // ---------- 친구 던전: 지면 바로 앞 단계를 골라 둠 ----------
            int fb0 = S.friendBest, fs0 = S.friendSel;
            S.friendBest = 5; S.friendSel = 0;
            GM.mode = GameManager.Mode.Friend; GM.friendRunLv = 4;
            GM.ClaimDungeon(0, false); yield return Wait(0.1f);
            string ft = H.ToastText;
            Check(GM.mode == GameManager.Mode.Stage && GM.FriendSelLv == 3 && ft != null && ft.Contains("Lv.3"), $"친구 던전 Lv.4 실패 → 다음 입장 Lv.{GM.FriendSelLv} 로 골라 둠 \"{ft}\"");
            S.friendBest = fb0; S.friendSel = fs0;

            // ---------- 업데이트 내용 (설정 › [업데이트 내용] · 안 본 판 = 톱니 빨간 점) ----------
            S.iapOnce.RemoveAll(x => x.StartsWith("notes:")); GM.Notify(); yield return Wait(0.2f);
            Check(Tables.PatchNotes.Count >= 5 && Tables.LatestNotes == "1.0.24" && GM.NotesUnseen && H.GearDotOn, $"업데이트 내용 {Tables.PatchNotes.Count}줄 · 판 {Tables.LatestNotes} · 안 봄 = 설정 톱니 빨간 점");
            H.Open<SettingsPopup>(); yield return Wait(0.3f);
            Capture("23c_settings_notes");
            H.Open<NotesPopup>(); yield return Wait(0.35f);
            var np = H.Get<NotesPopup>();
            Check(np && np.gameObject.activeSelf && np.BodyText.Contains("1.0.24") && np.BodyText.Contains("1.0.19") && np.BodyText.Contains(L.T(Tables.PatchNotes[0].text)) && !GM.NotesUnseen,
                  "[업데이트 내용] 창: 1.0.24 (맨 위) · 1.0.19 줄들 · 본 뒤엔 빨간 점 꺼짐");
            Capture("23d_notes");
            CloseAll(); yield return Wait(0.2f);
            Check(!H.GearDotOn, "설정 톱니 빨간 점 꺼짐");

            // ---------- 11-20 의견: 새 기능이 열리면 화면이 멈추고 카피바라 얼굴 + 말풍선 설명 → [알겠어!] ----------
            int beI = S.bestEver;
            S.bestEver = 169; GM.Notify(); yield return Wait(0.3f);   // 그 앞 기능들이 열리는 건 안내 없이 (AutoSkip 켠 채)
            UnlockIntroPopup.AutoSkip = false;
            S.bestEver = 170; GM.Notify(); yield return Wait(0.4f);
            var ip = H.Get<UnlockIntroPopup>();
            Check(ip && ip.gameObject.activeSelf && (ip.Shown == "relic" || ip.Shown == "rift") && Time.timeScale == 0f && ip.TalkText == L.T(Tables.Unlock(ip.Shown).introText),
                  $"35-1 차원 균열 · 유물 열림 → 안내 창 (화면 멈춤 timeScale {Time.timeScale}) \"{ip?.TalkText}\"");
            Capture("25a_unlock_intro");
            string first = ip.Shown;
            GameObject.Find("IntroOk").GetComponent<Button>().onClick.Invoke(); yield return Wait(0.3f);
            Check(ip.gameObject.activeSelf && ip.Shown != first && Time.timeScale == 0f, $"두 개가 같이 열리면 차례로: 다음 안내 \"{ip.Shown}\"");
            Capture("25b_unlock_intro2");
            GameObject.Find("IntroOk").GetComponent<Button>().onClick.Invoke(); yield return Wait(0.3f);
            Check(!ip.gameObject.activeSelf && Time.timeScale == 1f, "[알겠어!] → 닫힘 · 게임 다시 움직임");
            int nIntro = 0; foreach (var u in Tables.Unlocks) if (!string.IsNullOrEmpty(u.introText)) nIntro++;
            Check(nIntro == Tables.Unlocks.Count, $"해금 {Tables.Unlocks.Count}개 모두 안내 글 ({nIntro})");
            UnlockIntroPopup.AutoSkip = true;
            S.bestEver = beI; GM.Notify(); yield return Wait(0.2f);

            // ---------- 11-20 의견: 스테이지에서 좀비를 만나면 "좀비다! 잠시 멈춰!" · 고정해서 싸움 → 모두 잡으면 다시 전진(잠깐 텀) ----------
            BaseWall.Invincible = true;
            GM.CheatJumpChapter(3, true); yield return Wait(0.3f);
            GameManager.HoldFire = true;   // 시험 분대가 세서 스테이지가 바로 넘어가지 않게 사격만 잠시 멈춤
            int hc0 = GM.haltCount;
            int Alive() { int n = 0; foreach (var t in Target.All) if (t is Zombie z && z.Alive) n++; return n; }
            yield return WaitUntil(() => GM.stageHold, 25f);
            yield return null; yield return null;
            Check(GM.stageHold && GM.haltCount > hc0 && !GM.advancing && Tables.C("Stage_Hold", 0) == 1, $"좀비를 만나면 멈춤 · 말풍선 \"{Speech.I.TextOf(Squad.I.Leader)}\" · 그 스테이지는 서서 싸움");
            Capture("26a_halt");
            yield return Wait(1.0f);
            Check(!GM.advancing, "앞 좀비를 잡아도 스테이지가 끝날 때까지 고정 (다시 걸어가지 않음)");
            GameManager.HoldFire = false;
            GM.ClearTargets(); S.kills = GM.Quota;
            yield return WaitUntil(() => GM.stageWalkT > 0, 3f);
            yield return Wait(0.3f);
            Check(S.stage == 11 && GM.advancing && !GM.stageHold && Alive() == 0, $"스테이지를 깨면 다시 전진 (Stage {SaveData.StageName(S.stage)}) · 걷는 동안 좀비 없음 ({Alive()})");
            Capture("26b_walk");
            yield return WaitUntil(() => GM.stageWalkT <= 0, 4f);
            yield return WaitUntil(() => Alive() > 0, 8f);
            Check(Alive() > 0, $"{Tables.C("Stage_Walk_Time", 0)}초 걸은 뒤 다음 스테이지 좀비");
            // 결함_01: 보스가 울타리 앞에 막혀도 분대가 멈추고 보스 시간이 줆 (사정거리 짧은 분대를 Advance_Engage 0.1 로 흉내 — 고치기 전엔 계속 걸으며 시간이 그대로)
            {
                var cfgD = (Dictionary<string, double>)typeof(Tables).GetField("config", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic).GetValue(null);
                double eng0 = cfgD.TryGetValue("Advance_Engage", out var e0) ? e0 : 0.5;
                cfgD["Advance_Engage"] = 0.1;
                int stD = S.stage, keD = S.kills;
                int bIdx = S.stage; while (!Tables.Stage(bIdx).boss) bIdx++;
                GameManager.HoldFire = true;
                GM.ClearTargets(); S.stage = bIdx; S.bossFarm = false; S.kills = GM.Quota; GM.Notify();
                yield return WaitUntil(() => GM.bossPhase && GM.boss && GM.boss.Pos.x <= Field.I.ViewHalfW - 0.3f, 20f);
                yield return Wait(2.5f);
                float btD = GM.bossTime;
                yield return Wait(1.5f);
                float gap = GM.boss ? GM.boss.Pos.x - BaseWall.FrontX : -1f;
                Check(GM.bossPhase && GM.boss && !GM.advancing && GM.bossTime < btD - 1f,
                      $"결함_01 보스전: 보스 앞(울타리에서 {gap:0.0}칸)에서 멈춤 · 걷지 않음 · 보스 시간 {btD:0.0} → {GM.bossTime:0.0}초");
                Capture("26c_boss_hold");
                cfgD["Advance_Engage"] = eng0;
                GM.BossFail(); GM.ClearTargets(); S.bossFarm = false; S.stage = stD; S.kills = keD; GM.Notify();
                GameManager.HoldFire = false;
                yield return Wait(0.3f);
            }
            BaseWall.Invincible = false;
            S.bestEver = beI; GM.Notify();

            // ---------- 수정_01: 유물 = 35-1 (균열 45-1 과 따로) ----------
            int beB = S.bestEver;
            S.bestEver = 169; GM.Notify();
            Check(!GM.RelicOpen && GM.SummonRelic(1) != null && GM.ShardAdLeft == 0, "34-5 까지 유물 잠김");
            S.bestEver = 170; S.shardAdUsed = 0; GM.Notify();
            Check(GM.RelicOpen && GM.RiftOpen && GM.ShardAdLeft > 0 && Tables.Unlock("relic")?.stageIdx == 170, "35-1 → 유물 · 차원 균열 같이 열림 (광고 파편 가능)");
            S.bestEver = beB; GM.Notify();

            // ---------- 수정_01: 소탕 (모든 광고 제거 패키지 · 마지막에 깬 단계) ----------
            bool noAds0 = S.noAds; int mt0 = S.mineTickets, bt0 = S.bossTickets, blv0 = S.bossLv; long sm0 = S.statMines; int fb1 = S.friendBest, ft0 = S.friendTickets, fau0 = S.friendAdUsed;
            var flv0 = new List<int>(S.friendLv); var fc0 = new List<int>(S.friendCards); double gS = S.gems;
            S.bestEver = 220; S.noAds = false; S.statMines = System.Math.Max(1L, S.statMines); S.mineTickets = 1; S.bossLv = 3; S.bossTickets = 1; S.friendBest = 5; S.friendTickets = 1;
            Check(GM.SweepMine() == GameManager.NeedNoAdsMsg && S.mineTickets == 1, "광고 제거 패키지가 없으면 소탕 안 됨");
            ConfirmPopup.Dungeon(ConfirmPopup.Kind.Mine); yield return Wait(0.3f);
            var cpop = H.Get<ConfirmPopup>();
            Check(cpop.SweepBtn && cpop.SweepBtn.gameObject.activeSelf && UIKit.LabelOf(cpop.SweepBtn).text.Contains(L.T("광고 제거 패키지")), "비밀던전 창 [시작] [소탕 (광고 제거 패키지)]");
            CloseAll(); yield return Wait(0.2f);
            S.noAds = true;
            ConfirmPopup.Dungeon(ConfirmPopup.Kind.Boss); yield return Wait(0.3f);
            Capture("24a_sweep_boss");
            CloseAll(); yield return Wait(0.2f);
            double mw = GM.MineSweepReward; int sw0 = GM.sweepCount;
            Check(GM.SweepMine() == null && S.mineTickets == 0 && System.Math.Abs(S.gems - gS - mw) < 1e-6 && mw > 0, $"비밀던전 소탕: 티켓 1 → 0 · 다이아 +{mw}");
            yield return Wait(0.3f);
            var swp = H.Get<ConfirmPopup>();
            Check(swp && swp.gameObject.activeSelf && swp.title.text == L.T("소탕 완료!") && GM.lastSweepText.Contains(Num.Gem(mw)), "소탕 결과 팝업 (받은 다이아)");
            Capture("24c_sweep_result");
            CloseAll(); yield return Wait(0.2f);
            double bw2 = GM.BossSweepReward, g2 = S.gems;
            Check(GM.SweepBoss() == null && S.bossTickets == 0 && System.Math.Abs(S.gems - g2 - bw2) < 1e-6 && System.Math.Abs(bw2 - Tables.BossRaid(2).reward * Tables.Buff("dungeon_ad_x2").mul) < 1e-6,
                  $"보스 소탕: 마지막에 깬 Lv.3 보상 x광고 배율 = 다이아 +{bw2}");
            CloseAll(); yield return Wait(0.2f);
            int cards0 = 0; foreach (var c in S.friendCards) cards0 += c; foreach (var l in S.friendLv) cards0 += l;
            H.Open<FriendDungeonPopup>(); yield return Wait(0.3f);
            var fsw = GameObject.Find("FriendSweep");
            Check(fsw && fsw.activeSelf, "친구 던전 창 [입장] [소탕 Lv.5]");
            Capture("24b_sweep_friend");
            fsw.GetComponent<Button>().onClick.Invoke(); yield return Wait(0.2f);
            int cards1 = 0; foreach (var c in S.friendCards) cards1 += c; foreach (var l in S.friendLv) cards1 += l;
            Check(S.friendTickets == 0 && cards1 - cards0 == Tables.FriendDgnCards(5) && GM.sweepCount == sw0 + 3 && GM.lastSweepText.Contains(L.F("카피친구 카드 {0}장", cards1 - cards0)),
                  $"친구 던전 소탕: 입장 1 → 0 · 카드 +{cards1 - cards0} (Lv.5) · 결과 팝업에 카드 이름");
            yield return Wait(0.3f);
            Capture("24d_sweep_friend_result");
            CloseAll(); yield return Wait(0.2f);

            // ---------- 11-30 차원 균열 소탕 ----------
            int rb0 = S.riftBest, rs0 = S.riftSel, rt0 = S.riftTickets, ra0 = S.riftAdUsed, rsh0 = S.riftShards; double rg0 = S.gold; string ta0 = GameManager.TestAffix;
            double adm = Tables.Buff("dungeon_ad_x2").mul;
            GameManager.TestAffix = "affix_armor"; S.riftSel = 0; S.riftAdUsed = 0;
            S.riftBest = 0; S.riftTickets = 2;
            Check(!GM.CanSweepRift && GM.SweepRift() != null && S.riftTickets == 2, "균열: 한 번도 못 깼으면 소탕 없음 (입장 그대로)");
            S.riftBest = 5; S.noAds = false;
            Check(GM.SweepRift() == GameManager.NeedNoAdsMsg && S.riftTickets == 2 && S.riftShards == rsh0, "균열: 광고 제거 패키지가 없으면 소탕 안 됨");
            H.Open<RiftPopup>(); yield return Wait(0.3f);
            var rsw = GameObject.Find("RiftSweep");
            Check(rsw && UIKit.LabelOf(rsw.GetComponent<Button>()).text.Contains(L.T("광고 제거 패키지")), "균열 창 [입장] [소탕 (광고 제거 패키지)]");
            Capture("24e_sweep_rift_lock");
            CloseAll(); yield return Wait(0.2f);
            S.noAds = true;
            H.Open<RiftPopup>(); yield return Wait(0.3f);
            rsw = GameObject.Find("RiftSweep");
            int expS = (int)System.Math.Round(Tables.RiftShards(5) * adm);
            Check(rsw && GM.RiftSweepShards == expS && UIKit.LabelOf(rsw.GetComponent<Button>()).text.Contains(expS.ToString()), $"균열 창 [소탕 Lv.5 · 파편 {expS}]");
            Capture("24f_sweep_rift");
            double gems1 = S.gems; int swc = GM.sweepCount;
            rsw.GetComponent<Button>().onClick.Invoke(); yield return Wait(0.3f);
            Check(S.riftTickets == 1 && S.riftAdUsed == 0 && S.riftShards == rsh0 + expS && S.gems == gems1 && S.riftBest == 5 && GM.sweepCount == swc + 1 && GM.lastSweepText.Contains("+" + expS),
                  $"균열 소탕: 무료 입장 2 → 1 · 파편 +{S.riftShards - rsh0} (Lv.5 x광고 {adm}) · 첫 돌파 보너스 없음");
            Capture("24g_sweep_rift_result");
            CloseAll(); yield return Wait(0.2f);
            // 무료를 다 쓰면 광고 입장 몫 (광고 없이) → 다 쓰면 막힘
            S.riftTickets = 0; int adN = GM.RiftAdLeft, okN = 0;
            for (int i = 0; i < adN + 2; i++) { if (GM.SweepRift() == null) okN++; CloseAll(); }
            Check(okN == adN && GM.RiftAdLeft == 0 && S.riftShards == rsh0 + expS * (1 + adN), $"균열 소탕: 광고 입장 {adN}번까지 · 그 뒤엔 막힘");
            // 변이 보상: 거신 = 파편 배율 · 황금 = 골드도
            GameManager.TestAffix = "affix_titan"; S.riftTickets = 1; var tit = GM.TodayAffix;
            Check(tit != null && GM.RiftSweepShards == (int)System.Math.Round(System.Math.Round(Tables.RiftShards(5) * tit.v2) * adm), $"거신 균열 날 소탕 파편 {GM.RiftSweepShards} (x{tit?.v2})");
            GameManager.TestAffix = "affix_gold"; double gg = S.gold, expG = GM.RiftSweepGold;
            Check(expG > 0 && GM.SweepRift() == null && System.Math.Abs(S.gold - gg - expG) <= expG * 1e-6, $"황금 균열 날 소탕 = 골드도 +{Num.F(expG)}");
            yield return Wait(0.2f); Capture("24h_sweep_rift_gold"); CloseAll();
            // 던전 안에선 안 됨 · 35-1 전엔 안 됨
            S.riftTickets = 1; GM.mode = GameManager.Mode.Rift;
            Check(GM.SweepRift() != null && S.riftTickets == 1, "던전 안에선 균열 소탕 안 됨");
            GM.mode = GameManager.Mode.Stage;
            int beR = S.bestEver; S.bestEver = 169;
            Check(!GM.CanSweepRift && GM.SweepRift() != null && S.riftTickets == 1, "35-1 전엔 균열 소탕 안 됨");
            S.bestEver = beR;
            GameManager.TestAffix = ta0; S.riftBest = rb0; S.riftSel = rs0; S.riftTickets = rt0; S.riftAdUsed = ra0; S.riftShards = rsh0; S.gold = rg0;

            // ---------- 11-30 전투력 ----------
            {
                var sl0 = new List<int>(S.slots); int la0 = S.lvAtk, ls0 = S.lvSpd, lg0 = S.lvGold; double bae0 = S.buffAtkEnd;
                var rl0 = new List<int>(S.relicLv); var re0 = new List<int>(S.relicSlots); var sup0 = new List<int>(S.supplies); var fl0 = new List<int>(S.friendLv);
                for (int i = 0; i < S.relicLv.Count; i++) S.relicLv[i] = 0;
                for (int i = 0; i < S.relicSlots.Count; i++) S.relicSlots[i] = -1;
                S.buffAtkEnd = 0; S.lvAtk = 10; S.lvSpd = 10; S.lvGold = 10;
                S.slots[0] = Tables.Code(0, "single"); S.slots[1] = -1; S.slots[2] = -1;
                double p1 = Stats.CombatPower(); var w1 = Tables.Weapon(S.slots[0]);
                Check(p1 > 0 && !double.IsNaN(p1), $"전투력: D 기본탄 1칸 = {Num.F(p1)} (표 초당 피해 {w1.atk / w1.interval:0.#})");
                S.slots[1] = Tables.Code(0, "single");
                double p2 = Stats.CombatPower();
                Check(System.Math.Abs(p2 / p1 - 2) < 1e-6, "같은 총알을 한 칸 더 장착 = 전투력 2배 (장착 총알 DPS 합)");
                S.slots[1] = Tables.Code(4, "laser");
                double p3 = Stats.CombatPower(); var w3 = Tables.Weapon(S.slots[1]);
                double want = 1 + w3.atk * w3.count / w3.interval / (w1.atk * w1.count / w1.interval);
                Check(System.Math.Abs(p3 / p1 / want - 1) < 1e-3, $"S 레이저로 바꾸면 총알 DPS 비율만큼 (x{p3 / p1:0.#} · 표 비율 x{want:0.#})");
                double ua = p3; S.lvAtk = 11; double u1 = Stats.CombatPower(); S.lvAtk = 10; S.lvSpd = 11; double u2 = Stats.CombatPower(); S.lvSpd = 10; S.lvGold = 11; double u3 = Stats.CombatPower(); S.lvGold = 10;
                Check(u1 > ua && u2 > ua && u3 == ua, "공격력 · 공속 강화 = 오름 · 금전 획득량 = 그대로");
                S.lvAtk = 50; S.lvSpd = 1400; double ov = Stats.CombatPower(); S.lvSpd = 1500; double ov2 = Stats.CombatPower(); S.lvAtk = 10; S.lvSpd = 10;
                Check(ov2 > ov, "공속이 상한을 넘어도 전투력은 계속 오름 (넘친 공속 → 공격력)");
                S.buffAtkEnd = SaveData.NowD + 600;
                Check(System.Math.Abs(Stats.CombatPower() / ua - 1) < 1e-9, "광고 공격 버프를 켜도 전투력 그대로"); S.buffAtkEnd = 0;
                var bsp = Tables.Supplies.Find(x => x.boss > 0 && !S.supplies.Contains(x.id));
                if (bsp != null) { S.supplies.Add(bsp.id); Check(Stats.CombatPower() > ua, $"보스 피해 보급품({bsp.name}) = 오름"); S.supplies.Remove(bsp.id); }
                string bad = "";
                for (int k = 0; k < Tables.Relics.Count; k++)
                {
                    S.relicSlots[0] = k; S.relicLv[k] = 3; double own = Tables.C("Relic_Own_Atk", 2);
                    double pv = Stats.CombatPower(); S.relicSlots[0] = -1; double pn = Stats.CombatPower(); S.relicLv[k] = 0;
                    bool combat = System.Array.IndexOf(new[] { "Fang", "Crown", "Horn", "Keg", "Dragon", "Phantom", "Shield" }, Tables.Relics[k].key) >= 0;
                    if (combat != (pv > pn * 1.0000001) || pn <= ua) bad += Tables.Relics[k].key + " ";
                }
                Check(bad == "", "유물: 전투 유물 7종을 장착하면 오르고 나머지는 보유 효과만" + (bad == "" ? "" : " — 다름: " + bad));
                S.slots[0] = -1; S.slots[1] = -1;
                Check(Stats.CombatPower() == 0, "총알을 다 빼면 전투력 0");
                for (int i = 0; i < sl0.Count; i++) S.slots[i] = sl0[i];
                S.lvAtk = la0; S.lvSpd = ls0; S.lvGold = lg0; S.buffAtkEnd = bae0;
                S.relicLv.Clear(); S.relicLv.AddRange(rl0); S.relicSlots.Clear(); S.relicSlots.AddRange(re0); S.supplies.Clear(); S.supplies.AddRange(sup0); S.friendLv.Clear(); S.friendLv.AddRange(fl0);
                Check(Num.F4(0) == "0" && Num.F4(999.9) == "999" && Num.F4(1310) == "1310" && Num.F4(9999.9) == "9999" && Num.F4(28740) == "28.74k" && Num.F4(226399) == "226.3k" && Num.F4(999999) == "999.9k"
                      && Num.F4(1e6) == "1.000m" && Num.F4(7104500) == "7.104m" && Num.F4(1e9) == "1.000b" && Num.F4(6.8234e15) == "6.823aa", "전투력 4자리 표기: 1310 · 28.74k · 226.3k · 7.104m · 6.823aa");
                GM.Notify(); H.Refresh(); yield return Wait(0.3f);
                Check(H.PowerShown == Num.F4(Stats.CombatPower()) && H.PowerRect && H.PowerRect.gameObject.activeInHierarchy, $"HUD 전투력 {H.PowerShown}");
                string before = H.PowerShown; S.lvAtk += 60; GM.Notify(); yield return Wait(0.4f);
                Check(H.PowerShown != before && H.PowerShown == Num.F4(Stats.CombatPower()), $"강화하면 HUD 전투력이 바로 바뀜 {before} → {H.PowerShown}");
                S.lvAtk = la0; GM.Notify();
                // 자리: 다이아 바로 아래 · 오른쪽 버튼들과 안 겹침
                var rtp = H.PowerRect; var cv = new Vector3[4]; rtp.GetWorldCorners(cv); Rect pr = new Rect(cv[0].x, cv[0].y, cv[2].x - cv[0].x, cv[2].y - cv[0].y); string ovl = "";
                foreach (var n in new[] { "Pill", "Buff", "Eco", "AutoUpgrade", "EventBtn" })
                    foreach (Transform ch in rtp.parent)
                    {
                        if (ch.name != n || ch == rtp || !(ch is RectTransform crt) || crt.anchorMin != crt.anchorMax) continue;   // 화면 전체 절전 덮개(Eco)는 빼고
                        var c2 = new Vector3[4]; crt.GetWorldCorners(c2);
                        if (new Rect(c2[0].x, c2[0].y, c2[2].x - c2[0].x, c2[2].y - c2[0].y).Overlaps(pr)) ovl += n + " ";
                    }
                Check(ovl == "", "전투력 판이 골드 · 다이아 · 오른쪽 버튼과 안 겹침" + (ovl == "" ? "" : " — " + ovl));
                yield return Wait(0.3f);
                Capture("24i_power_hud");
                // 가장 넓은 글자도 판 안에 (4자리 + 두 글자 단위)
                var ptx = H.PowerRect.GetComponentsInChildren<Text>(); Text pwt = null; foreach (var x in ptx) if (x.alignment == TextAnchor.MiddleRight) pwt = x;
                S.lvAtk = 1400; S.lvSpd = 1500; GM.Notify(); H.Refresh(); Canvas.ForceUpdateCanvases(); yield return Wait(0.3f);
                Check(pwt && pwt.cachedTextGenerator.characterCountVisible >= pwt.text.Length && pwt.cachedTextGenerator.fontSizeUsedForBestFit >= 24, $"전투력 글자가 판 안에 다 보임 \"{pwt?.text}\"");
                Capture("24j_power_wide");
                S.lvAtk = la0; S.lvSpd = ls0; GM.Notify();
            }
            S.noAds = noAds0; S.mineTickets = mt0; S.bossTickets = bt0; S.bossLv = blv0; S.statMines = sm0; S.friendBest = fb1; S.friendTickets = ft0; S.friendAdUsed = fau0;
            S.friendLv.Clear(); S.friendLv.AddRange(flv0); S.friendCards.Clear(); S.friendCards.AddRange(fc0); S.gems = gS; S.bestEver = beB; GM.Notify();
            GM.ClearTargets();
            BaseWall.Invincible = true;
        }

        static GameObject FindBtnByLabel(string label)
        {
            foreach (var t in Object.FindObjectsByType<Text>(FindObjectsSortMode.None)) if (t.text == label && t.GetComponentInParent<Button>()) return t.GetComponentInParent<Button>().gameObject;
            return null;
        }

        static HUD H => HUD.I;
    }
}

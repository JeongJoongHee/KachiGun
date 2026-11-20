using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace KachiGun.EditorTools
{
    /// <summary>11-20 2차 업데이트 자동 시험 (PlayTest 10-2c): 표 · 시너지 · 치명타/처형/번개/빙결/연쇄 폭발 · 도감 · 연구소 · 차원 균열 · 유물.
    /// 끝나면 세이브의 2차 칸 · 진행도 · 장착을 되돌려 뒤 시험에 영향이 없게</summary>
    public partial class PlayTestRunner
    {
        IEnumerator Update2Tour()
        {
            var S = SaveData.Cur; var GM = GameManager.I;
            int be0 = S.bestEver, stage0 = S.stage; double gems0 = S.gems;
            var slotBak = new List<int>(S.slots);
            // ---------- 표 ----------
            Check(Tables.Synergies.Count == 10 && Tables.Research.Count == 8 && Tables.Relics.Count == 12 && Tables.Affixes.Count == 5 && Tables.RelicMaxLv == 10 && Tables.CodexTiers.Count == 10,
                  $"2차 표: 시너지 {Tables.Synergies.Count} · 연구 {Tables.Research.Count} · 유물 {Tables.Relics.Count} · 변이 {Tables.Affixes.Count} · 유물 최대 Lv.{Tables.RelicMaxLv}");
            Check(Tables.Unlock("synergy")?.stageIdx == 35 && Tables.Unlock("codex")?.stageIdx == 70 && Tables.Unlock("rift")?.stageIdx == 145, "해금: 시너지 8-1 · 도감·연구소 15-1 · 차원 균열 30-1");
            Check(Tables.Zombie("skeleton").minChapter == 31 && Tables.Zombie("eyeball").minChapter == 86 && Tables.Zombie("golem").minChapter == 61, "판타지 좀비 12종 31~86 챕터 (5챕터 간격)");
            int need = 0; for (int lv = 2; lv <= 10; lv++) need += Tables.RelicNeed(lv);
            int rpAll = 0; foreach (var r in Tables.Research) for (int lv = 1; lv <= r.maxLv; lv++) rpAll += Tables.ResearchCost(r, lv);
            int rpGet = 0; foreach (var z in Tables.Zombies) for (int t = 1; t <= 5; t++) rpGet += Tables.CodexTier(GameManager.IsBossRow(z), t).rp;
            Check(need == 99 && Tables.Zombies.Count == 59 && rpGet == 590 && rpAll <= rpGet, $"유물 만렙 조각 {need} · 도감 RP 합 {rpGet} (좀비 {Tables.Zombies.Count}종) · 연구 전부 {rpAll} RP");
            bool art = Resources.Load<Texture2D>("Art/Relic/shard") && Resources.Load<Texture2D>("Art/Gen/fireball");
            foreach (var r in Tables.Relics) art &= Resources.Load<Texture2D>("Art/Relic/" + r.icon) != null;
            foreach (var r in Tables.Research) art &= Resources.Load<Texture2D>("Art/Research/" + r.icon) != null;
            Check(art, "그림: 유물 12 · 연구 8 · 파편 · 화염구");

            // ---------- 시너지 ----------
            SynergyRow M(string a, string b, string c) => Tactics.Match(new List<int> { Tables.Code(0, a), Tables.Code(0, b), Tables.Code(0, c) });
            string Id(SynergyRow r) => r == null ? "-" : r.id;
            Check(Id(M("single", "single", "single")) == "syn_single3" && Id(M("missile", "laser", "single")) == "syn_heavy" && Id(M("missile", "laser", "missile")) == "syn_heavy"
                  && Id(M("single", "pierce", "laser")) == "syn_hunter" && Id(M("shotgun", "fast", "pierce")) == "syn_suppress" && Id(M("single", "fast", "shotgun")) == "syn_tactical"
                  && M("single", "single", "fast") == null && Tactics.Match(new List<int> { Tables.Code(0, "single"), Tables.Code(0, "single"), -1 }) == null,
                  "시너지 판정: 같은 3 · 화력 지원(미사일+레이저+아무) · 약점 포착 · 제압 사격 · 전술 분대 · 두 종류 = 없음 · 빈 칸 = 없음");
            void Equip(string a, string b, string c) { S.slots[0] = Tables.Code(4, a); S.slots[1] = Tables.Code(4, b); S.slots[2] = Tables.Code(4, c);   // S 등급 = 6종 다 있음
            Squad.I.Rebuild(); GM.Notify(); }
            S.bestEver = 30; Equip("single", "single", "single");
            Check(Tactics.Active == null && Tactics.CritChance == 0, "8-1 전엔 시너지 없음 (단발 x3 이어도)");
            S.bestEver = 35; GM.Notify();
            Check(Id(Tactics.Active) == "syn_single3" && System.Math.Abs(Tactics.CritChance - 15) < 1e-6 && System.Math.Abs(Tactics.CritMul - 1.85) < 1e-6,
                  $"8-1 정밀 사격: 치명타 {Tactics.CritChance}% · 치명 피해 {Tactics.CritMul * 100:0}%");
            Equip("single", "single", "fast"); double spd0 = Stats.SpdMul, atk0 = Stats.AtkMul;
            Equip("fast", "fast", "fast"); double spdK = Stats.SpdMul / spd0;
            Equip("single", "fast", "shotgun"); double atkK = Stats.AtkMul / atk0, goldK = Tactics.GoldPct;
            Check(System.Math.Abs(spdK - 1.25) < 1e-6 && System.Math.Abs(atkK - 1.15) < 1e-6 && goldK == 15, $"탄막 폭주 공속 x{spdK:0.00} · 전술 분대 공격력 x{atkK:0.00} · 골드 +{goldK}%");
            Equip("shotgun", "shotgun", "shotgun");
            Check(Tactics.ExtraPellets == 2 && System.Math.Abs(Tactics.KnockMul - 1.5f) < 1e-4, "근접 제압: 산탄 +2발 · 넉백 x1.5");
            Equip("missile", "missile", "missile");
            Check(System.Math.Abs(Tactics.ExplodeRadiusMul - 1.25f) < 1e-4 && Tactics.BigMissileEvery == 5, "융단 폭격: 폭발 범위 x1.25 · 5발마다 대형 미사일");
            Equip("pierce", "pierce", "pierce");
            Check(Tactics.ExtraPierce == 3 && System.Math.Abs(Tactics.PierceStep - 0.08) < 1e-9, "관통 일섬: 관통 +3 · 꿰뚫을 때마다 +8%");
            Equip("single", "pierce", "laser"); float bt0 = Tables.Stage(S.stage).bossTime;
            Check(System.Math.Abs(GM.BossTimeMax - ((bt0 > 0 ? bt0 : Tables.Cf("BossTime")) + 3)) < 1e-3 && System.Math.Abs(Tactics.CritChance - 12) < 1e-6, $"약점 포착: 보스전 {GM.BossTimeMax:0}초 (+3) · 치명타 12%");
            H.Open<WeaponPopup>(); yield return Wait(0.35f);
            var wp = H.Get<WeaponPopup>();
            Check(wp.SynergyShown.Contains(L.T("약점 포착")) && GameObject.Find("Tab_rift") && GameObject.Find("SynergyBar"), $"총알 창: 탭 [총알|유물] · 시너지 띠 \"{wp.SynergyShown}\"");
            Capture("22a_weapon_synergy");
            GameObject.Find("SynergyBar").GetComponent<Button>().onClick.Invoke(); yield return Wait(0.35f);
            Check(H.Get<SynergyListPopup>() && H.Get<SynergyListPopup>().gameObject.activeSelf, "시너지 띠 → 시너지 목록 창");
            Capture("22b_synergy_list");
            CloseAll();

            // ---------- 치명타 · 처형 · 번개 · 빙결 · 연쇄 폭발 (스테이지에서 표적 좀비) ----------
            Equip("single", "single", "fast");   // 시너지 없음
            bool farm0 = S.bossFarm; S.bossFarm = true;   // 표적을 잡아도 스테이지 처치 수가 안 올라가게 (다음 스테이지로 안 넘어감)
            GameManager.Demo = true;
            GM.ClearTargets();
            var row = Tables.Zombie("basic");
            Zombie Dummy(Vector2 p, double hp, bool boss = false) { var z = Zombie.Spawn(row, p, hp, 0, boss ? 1.6f : 1f, boss); z.standStill = true; return z; }
            void SetRes(string id, int lv) { int i = S.researchIds.IndexOf(id); if (i < 0) { S.researchIds.Add(id); S.researchLv.Add(lv); } else S.researchLv[i] = lv; }
            SetRes("res_crit_rate", 15); SetRes("res_crit_dmg", 15);
            var dz = Dummy(new Vector2(3, Field.I.Home.y), 1e12);
            int normal = 0, crit = 0, other = 0;
            for (int i = 0; i < 300; i++)
            {
                double before = dz.hp;
                GM.Damage(dz, 100, dz.Pos + Vector2.left, 1, false);
                double d = before - dz.hp;
                if (System.Math.Abs(d - 100) < 1e-6) normal++; else if (System.Math.Abs(d - 300) < 1e-6) crit++; else other++;
            }
            Check(crit > 50 && normal > 120 && other == 0, $"치명타 Lv.15 (30% · 300%): 300번 중 치명타 {crit} · 보통 {normal} · 그 밖 {other}");
            yield return Wait(0.1f);
            Capture("22c_crit_numbers");
            SetRes("res_crit_rate", 0); SetRes("res_crit_dmg", 0); SetRes("res_exec", 10);
            var bz = Dummy(new Vector2(4, Field.I.Home.y), 1000, true);
            bz.hp = 100;
            double b0 = bz.hp; GM.Damage(bz, 10, bz.Pos + Vector2.left, 1, false);
            Check(System.Math.Abs(b0 - bz.hp - 16) < 1e-6 && bz.execShown, $"보스 처형 Lv.10: 체력 10% 보스에 10 → {b0 - bz.hp:0.#} 피해 (+60%) · 처형! 글자");
            Destroy(bz.gameObject); Destroy(dz.gameObject); yield return null;
            // 번개: 표적 주변 3마리가 같이 맞음
            SetRes("res_exec", 0); SetRes("res_chain", 10); SetRes("res_frost", 10);
            var center = Dummy(new Vector2(2, Field.I.Home.y), 1e12);
            var near = new List<Zombie>();
            for (int i = 0; i < 4; i++) near.Add(Dummy(new Vector2(2.6f + i * 0.5f, Field.I.Home.y + (i % 2 == 0 ? 0.4f : -0.4f)), 1e12));
            int c0 = GM.chainCount, f0 = GM.frostCount;
            for (int i = 0; i < 120 && GM.chainCount == c0; i++) { GM.Damage(center, 50, center.Pos + Vector2.left, 1, false); yield return null; }
            int zapped = near.FindAll(z => z.hp < z.maxHp).Count;
            Check(GM.chainCount > c0 && zapped == 3, $"연쇄 번개 Lv.10: 터짐 · 주변 {zapped}마리 맞음 (Chain_Targets 3)");
            for (int i = 0; i < 120 && GM.frostCount == f0; i++) { GM.Damage(center, 50, center.Pos + Vector2.left, 1, false); yield return null; }
            Check(GM.frostCount > f0 && center.Slowed, "빙결 탄두: 맞은 좀비가 느려짐 (파란 빛)");
            Capture("22d_chain_frost");
            // 연쇄 폭발: 처치할 때 터져 이웃이 맞음
            SetRes("res_chain", 0); SetRes("res_frost", 0); SetRes("res_corpse", 10);
            int k0 = GM.corpseCount;
            for (int i = 0; i < 80 && GM.corpseCount == k0; i++)
            {
                var v = Dummy(new Vector2(2.2f, Field.I.Home.y), 500);
                GM.Damage(v, 1e6, v.Pos + Vector2.left, 1, false);
                yield return null;
            }
            Check(GM.corpseCount > k0, $"연쇄 폭발 Lv.10 (26%): 처치할 때 폭발 ({GM.corpseCount - k0}번)");
            SetRes("res_corpse", 0);
            GM.ClearTargets();
            GameManager.Demo = false;

            // ---------- 도감 · 연구소 (15-1) ----------
            S.codexIds.Clear(); S.codexKills.Clear(); S.codexClaimed.Clear(); S.researchIds.Clear(); S.researchLv.Clear(); S.researchRp = 0; S.researchResetDay = "";
            S.bestEver = 69; GM.Notify();
            CollectionTabs.Open(0); yield return Wait(0.3f);
            Check(GameObject.Find("CollTab3") && GameObject.Find("CollTab3").transform.Find("Lock").gameObject.activeSelf, "15-1 전엔 컬렉션 [도감] 탭 잠김");
            CloseAll();
            S.bestEver = 70; GM.Notify();
            var v2 = Dummy(new Vector2(30, 0), 1);
            GM.Damage(v2, 10, v2.Pos, 1, false); yield return null;
            Check(GM.CodexKills("basic") == 1, "처치하면 도감 처치 수 +1");
            int bi = S.codexIds.IndexOf("basic"); S.codexKills[bi] = 60;
            int ri = S.codexIds.Count; S.codexIds.Add("ogre"); S.codexKills.Add(3); S.codexClaimed.Add(0);
            Check(GM.CodexReady(row) && GM.AnyCodexReady, "좀비 60마리 → 받을 단계 있음 (빨간 점)");
            double g1 = S.gems;
            int n1 = GM.ClaimAllCodex(out var cg, out var crp);
            Check(n1 == 4 && System.Math.Abs(cg - (30 + 50 + 30 + 50)) < 1e-6 && crp == 4 && S.researchRp == 4 && S.gems - g1 == cg,
                  $"[모두 받기]: 좀비 2단계 + 오우거 2단계 → 다이아 {cg} · RP {crp}");
            S.codexKills[bi] = 1200; GM.Notify();
            CollectionTabs.Open(CollectionTabs.CodexTab); yield return Wait(0.4f);
            var cp = H.Get<CodexPopup>();
            Check(cp && cp.gameObject.activeSelf && cp.ReadyShown >= 1, $"[도감] 탭 → 좀비 도감 (받을 칸 {cp.ReadyShown})");
            Capture("22e_codex");
            GameObject.Find("CodexTglResearch").GetComponent<Button>().onClick.Invoke(); yield return Wait(0.3f);
            Check(H.Get<ResearchPopup>().gameObject.activeSelf && !cp.gameObject.activeSelf, "토글 → 전술 연구소");
            S.researchRp = 30; GM.Notify();
            double cc0 = Tactics.CritChance;
            GameObject.Find("ResUp_res_crit_rate").GetComponent<Button>().onClick.Invoke(); yield return Wait(0.2f);
            Check(Tactics.ResLv("res_crit_rate") == 1 && S.researchRp == 28 && System.Math.Abs(Tactics.CritChance - cc0 - 2) < 1e-6, $"[연구] 치명타 훈련 Lv.1 (RP 30 → {S.researchRp}) · 치명타 +2%");
            GM.ResearchUp("res_offline"); GM.ResearchUp("res_offline");
            double offH = GameManager.OfflineMaxSec / 3600;
            Check(System.Math.Abs(offH - (Tables.C("Offline_MaxHours", 8) + 0.8)) < 1e-6, $"보급 최적화 Lv.2: 방치 최대 {offH:0.#}시간");
            H.Get<ResearchPopup>().Refresh(); yield return Wait(0.2f);
            Capture("22f_research");
            int spent = GM.ResearchSpent, rpB = S.researchRp; double gr = S.gems;
            Check(GM.ResearchReset() == null && S.researchRp == rpB + spent && Tactics.ResLv("res_crit_rate") == 0 && S.gems == gr, $"연구 초기화 (오늘 무료) → RP {spent} 돌려받음");
            GM.ResearchUp("res_crit_rate");
            Check(GM.ResearchReset() == null && S.gems == gr - Tables.C("Research_Reset_Gems", 100), "두 번째 초기화 = 다이아 100");
            CloseAll();

            // ---------- 차원 균열 · 유물 (30-1) ----------
            for (int i = 0; i < S.relicLv.Count; i++) { S.relicLv[i] = 0; S.relicPieces[i] = 0; }
            for (int i = 0; i < S.relicSlots.Count; i++) S.relicSlots[i] = -1;
            S.riftBest = 0; S.riftSel = 0; S.riftShards = 0; S.relicPity = 0; S.riftTickets = 2; S.riftAdUsed = 0; S.relicAdUsed = 0;
            S.bestEver = 144; S.stage = 144; GM.Notify(); yield return Wait(0.25f);
            Check(!GM.RiftOpen && GM.StartRift() != null, "30-1 전엔 차원 균열 잠김");
            S.bestEver = 145; S.stage = 145; GM.Notify(); yield return Wait(0.3f);
            string ut = H.ToastText;
            Check(GM.RiftOpen && ut != null && ut.Contains(L.T("차원 균열이 열렸습니다! (2부 개방)")), $"30-1 → 차원 균열 열림 알림 \"{ut}\"");
            GameObject.Find("Nav_friend").GetComponent<Button>().onClick.Invoke(); yield return Wait(0.3f);
            Check(H.Get<FriendDungeonPopup>().gameObject.activeSelf && GameObject.Find("Tab_rift"), "[던전] → 친구 던전 + 탭 [친구 던전 | 차원 균열]");
            GameObject.Find("Tab_rift").GetComponent<Button>().onClick.Invoke(); yield return Wait(0.35f);
            var rp = H.Get<RiftPopup>();
            Check(rp.gameObject.activeSelf && rp.ShownLv == 1 && rp.AffixShown.Length > 0, $"[차원 균열] 탭 → Lv.1 · 오늘의 변이 \"{GM.TodayAffix?.name}\"");
            Check(Tables.RiftStage(1) == 145 && Tables.RiftStage(2) == 155, $"균열 Lv.1 = {SaveData.StageName(Tables.RiftStage(1))} · Lv.2 = {SaveData.StageName(Tables.RiftStage(2))}");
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
            Check(bossNow, "마지막 웨이브 = 균열 보스");
            yield return Wait(0.4f);
            Capture("22i_rift_boss");
            GM.KillAllForTest(); yield return Wait(0.5f);
            var res = H.Get<ResultPopup>();
            Check(res.gameObject.activeSelf, "보스 처치 → 결과 창");
            Capture("22j_rift_result");
            int sh0 = S.riftShards;
            res.Close(); yield return Wait(0.3f);
            int want = (int)System.Math.Round(Tables.RiftShards(1) * (titan ? GM.riftAffix.v2 : 1));
            Check(GM.mode == GameManager.Mode.Stage && S.riftShards - sh0 == want && S.riftBest == 1 && GM.RiftSelLv == 2, $"[받기] → 파편 +{S.riftShards - sh0} · 깬 단계 {S.riftBest} → 다음 Lv.{GM.RiftSelLv}");
            // 첫 돌파 보너스 (5단계)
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
            // 변이별: 군단(잡졸 2배 · 체력 0.55) · 중갑(관통 x1.35 · 일반 x0.8) — 날짜와 상관없이 시험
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
            SetRes("res_crit_rate", 0);
            double a0 = az.hp; GM.Damage(az, 100, az.Pos + Vector2.left, 1, false, GameManager.SrcBullet); double dN = a0 - az.hp;
            a0 = az.hp; GM.Damage(az, 100, az.Pos + Vector2.left, 1, false, GameManager.SrcPierce); double dP = a0 - az.hp;
            Check(System.Math.Abs(dN - 80) < 1e-6 && System.Math.Abs(dP - 135) < 1e-6, $"중갑 균열: 일반 100 → {dN} · 관통 100 → {dP}");
            GM.ExitDungeon(); yield return Wait(0.2f);
            GameManager.TestAffix = null;

            // 유물: 소환 · 천장 · 자동 장착 · 레벨 업 · 칸 3개(균열 Lv.5) · 효과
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
            // 효과: 송곳니 Lv.1 장착 · 모래시계 Lv.10 · 보유 효과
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
            S.riftShards = 250; S.relicAdUsed = 0;
            H.Open<WeaponPopup>(); yield return Wait(0.25f);
            GameObject.Find("Tab_rift").GetComponent<Button>().onClick.Invoke(); yield return Wait(0.35f);
            var rlp = H.Get<RelicPopup>();
            var wdot = GameObject.Find("Nav_weapon")?.transform.Find("Dot");
            Check(rlp.gameObject.activeSelf && wdot && wdot.gameObject.activeSelf, "[총알] → [유물] 탭 · 아래 [총알] 버튼 빨간 점 (무료 소환 남음)");
            Capture("22l_relic");
            RelicInfoPopup.Show(fang); yield return Wait(0.3f);
            Capture("22m_relic_info");
            CloseAll();
            int pulls = GM.lastPull.Count;
            Check(GM.AdRelic() == null && GM.RelicAdLeft == 0 && GM.lastPull.Count == 1 && GM.AdRelic() != null, "광고 무료 유물 소환 하루 1번 (에디터 = 바로)");
            ShopPopup.OpenFor("free_relic_ad"); yield return Wait(0.3f);
            Capture("22n_shop_free_relic");
            CloseAll();

            // ---------- 되돌리기 (뒤 시험에 영향 없게) ----------
            for (int i = 0; i < S.relicLv.Count; i++) { S.relicLv[i] = 0; S.relicPieces[i] = 0; }
            for (int i = 0; i < S.relicSlots.Count; i++) S.relicSlots[i] = -1;
            S.codexIds.Clear(); S.codexKills.Clear(); S.codexClaimed.Clear(); S.researchIds.Clear(); S.researchLv.Clear(); S.researchRp = 0;
            S.riftBest = 0; S.riftSel = 0; S.riftShards = 0; S.relicPity = 0; S.riftTickets = 2; S.riftAdUsed = 0; S.relicAdUsed = 0;
            S.bestEver = be0; S.stage = stage0; S.gems = gems0; S.bossFarm = farm0;
            for (int i = 0; i < 3; i++) S.slots[i] = slotBak[i];
            Squad.I.Rebuild(); GM.ApplyTint(); GM.Notify();
            AudioManager.RefreshBgm(); yield return Wait(0.8f);   // 스테이지 번호를 되돌려 바뀐 배경음을 지금 바꿔 둠 (뒤 음량 시험이 겹쳐 바꾸는 중에 걸리지 않게)
        }

        static HUD H => HUD.I;
    }
}

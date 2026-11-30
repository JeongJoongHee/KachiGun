using System;
using UnityEngine;

namespace KachiGun
{
    /// <summary>
    /// 11-20 수정_01.docx "비밀던전 · 보스 · 친구 던전 소탕 — 가장 마지막에 깬 던전 기준 · 모든 광고 제거 패키지를 사면 소탕 가능"
    ///   입장 티켓(친구 던전은 무료 입장 → 다 쓰면 광고 입장, 광고 제거면 바로)을 쓰고 들어가지 않고 바로 보상:
    ///   비밀던전 = 지금 단계 광석을 모두 깬 다이아 x 광고 배율(광고 제거 = 광고 보상 바로) · 한 번은 들어가 봐야
    ///   보스 던전 = 마지막으로 깬 단계(bossLv - 1)의 보상 x 광고 배율 · 친구 던전 = 가장 높이 깬 단계의 카드
    ///   11-30 사용자 "차원균열도 소탕": 차원 균열 = 가장 높이 깬 단계의 파편 (오늘의 변이 보상 포함) x 광고 배율
    /// </summary>
    public partial class GameManager
    {
        /// <summary>모든 광고 제거 상품 Id (Shop Reward = NoAllAds)</summary>
        public static string NoAdsProductId => Tables.Shop.Find(r => r.reward == "NoAllAds")?.id ?? "remove_all_ads";
        public bool SweepOwned => S.noAds;
        static double SweepAdMul => Tables.Buff("dungeon_ad_x2").mul;
        public bool CanSweepMine => MineOpen && S.statMines > 0;
        public bool CanSweepBoss => BossRaidOpen && S.bossLv > 0;
        public bool CanSweepFriend => FriendOpen && S.friendBest > 0;
        public bool CanSweepRift => RiftOpen && S.riftBest > 0;
        public static string NeedNoAdsMsg => L.T("소탕은 모든 광고 제거 패키지가 있으면 쓸 수 있어요");

        /// <summary>비밀던전을 소탕하면 받는 다이아 (지금 단계 광석 전부 x 광고 배율)</summary>
        public double MineSweepReward
        {
            get
            {
                double sum = 0;
                foreach (var o in Tables.Ores) sum += o.reward * o.count;
                return Math.Round(sum * Tables.MineMul(S.Chapter) * SweepAdMul, 1);
            }
        }
        public double BossSweepReward => S.bossLv > 0 ? Tables.BossRaid(S.bossLv - 1).reward * SweepAdMul : 0;

        /// <summary>차원 균열을 소탕하면 받는 파편: 가장 높이 깬 단계 · 거신 균열 날은 x Val2 (직접 깬 것과 같음) x 광고 배율. 첫 돌파 보너스는 이미 받은 단계라 없음</summary>
        public int RiftSweepShards
        {
            get
            {
                if (S.riftBest <= 0) return 0;
                var a = TodayAffix;
                return (int)Math.Round(Math.Round(Tables.RiftShards(S.riftBest) * (a != null && a.id == "affix_titan" ? a.v2 : 1)) * SweepAdMul);
            }
        }
        /// <summary>황금 균열 날 소탕하면 같이 받는 골드 (직접 깬 것과 같음 · 광고 배율 없음)</summary>
        public double RiftSweepGold
        {
            get
            {
                var a = TodayAffix;
                return S.riftBest > 0 && a != null && a.id == "affix_gold" ? Stats.ZombieGold(Tables.RiftStage(S.riftBest)) * a.v2 * Stats.GoldMul : 0;
            }
        }

        string SweepCheck()
        {
            if (mode != Mode.Stage) return L.T("지금은 할 수 없습니다");
            if (!S.noAds) return NeedNoAdsMsg;
            return null;
        }

        public string SweepMine()
        {
            if (!MineOpen) return LockMsg("mine");
            var e = SweepCheck(); if (e != null) return e;
            if (S.statMines <= 0) return L.T("한 번 깬 뒤에 소탕할 수 있습니다");
            S.RefreshDaily();
            if (S.mineTickets <= 0) return L.T("오늘 티켓을 다 썼습니다");
            double g = MineSweepReward;
            S.mineTickets--; S.statMines++;
            EventAdd(EvMine);
            S.gems += g;
            SweepDone(L.T("비밀던전"), L.T("다이아") + " +" + Num.Gem(g));
            return null;
        }

        public string SweepBoss()
        {
            if (!BossRaidOpen) return LockMsg("boss_raid");
            var e = SweepCheck(); if (e != null) return e;
            if (S.bossLv <= 0) return L.T("한 번 깬 뒤에 소탕할 수 있습니다");
            S.RefreshDaily();
            if (S.bossTickets <= 0) return L.T("오늘 티켓을 다 썼습니다");
            var row = Tables.BossRaid(S.bossLv - 1);
            double g = BossSweepReward;
            S.bossTickets--; S.statBossKills++;
            EventAdd(EvBoss);
            CodexAdd(Tables.Zombie(string.IsNullOrEmpty(row.bossId) ? "ogre" : row.bossId));
            S.gems += g;
            SweepDone(L.F("보스 던전 Lv.{0}", S.bossLv), L.T("다이아") + " +" + Num.Gem(g));
            return null;
        }

        public string SweepFriend()
        {
            if (!FriendOpen) return LockMsg("friend");
            var e = SweepCheck(); if (e != null) return e;
            if (S.friendBest <= 0) return L.T("한 번 깬 뒤에 소탕할 수 있습니다");
            if (FriendTickets > 0) S.friendTickets--;
            else if (FriendAdLeft > 0) S.friendAdUsed++;   // 광고 제거 = 광고 입장도 광고 없이
            else return L.T("오늘 입장을 다 썼습니다");
            EventAdd(EvFriend);
            int lv = S.friendBest;
            var cards = RollFriendCards(lv);
            GiveFriendCards(cards, lv);
            var cnt = new System.Collections.Generic.Dictionary<int, int>(); var order = new System.Collections.Generic.List<int>();
            foreach (var c in cards) { if (!cnt.ContainsKey(c)) { cnt[c] = 0; order.Add(c); } cnt[c]++; }
            var lines = new System.Collections.Generic.List<string>();
            foreach (var c in order) { var fr = Friend(c); lines.Add((fr != null ? L.T(fr.name) : "?") + " x" + cnt[c]); }
            SweepDone(L.F("친구 던전 Lv.{0}", lv), L.F("카피친구 카드 {0}장", cards.Count) + "\n<size=30>" + string.Join(" · ", lines) + "</size>");
            return null;
        }

        public string SweepRift()
        {
            if (!RiftOpen) return LockMsg("rift");
            var e = SweepCheck(); if (e != null) return e;
            if (S.riftBest <= 0) return L.T("한 번 깬 뒤에 소탕할 수 있습니다");
            int n = RiftSweepShards; double gold = RiftSweepGold;
            if (RiftTickets > 0) S.riftTickets--;
            else if (RiftAdLeft > 0) S.riftAdUsed++;   // 광고 제거 = 광고 입장도 광고 없이
            else return L.T("오늘 입장을 다 썼습니다");
            S.riftShards += n;
            S.gold += gold;
            SweepDone(L.F("차원 균열 Lv.{0}", S.riftBest), L.T("균열의 파편") + $" +{n}" + (gold > 0 ? "\n" + L.T("골드") + " +" + Num.F(gold) : ""));
            return null;
        }

        public int sweepCount;   // 시험용
        public string lastSweepText;
        /// <summary>11-20 의견 "소탕으로 얻은 것은 팝업으로": [확인] 한 개 창</summary>
        void SweepDone(string where, string what)
        {
            sweepCount++;
            AudioManager.Play(AudioManager.Sfx.Coin);
            HUD.I?.Bump(true);
            lastSweepText = $"<size=44>{where}</size>\n\n" + L.T("받은 것") + $"\n<size=40><color=#B07A10>{what}</color></size>";
            if (HUD.I) ConfirmPopup.Ask(lastSweepText, null, "소탕 완료!", "확인");
            S.SaveSoon();
            Notify();
        }
    }
}

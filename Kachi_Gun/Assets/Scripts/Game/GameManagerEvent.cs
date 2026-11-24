using System;
using System.Collections.Generic;
using UnityEngine;

namespace KachiGun
{
    /// <summary>뽑기 · 누적 보상으로 받은 것 한 칸 (보상은 이것을 만들 때 이미 세이브에 들어감 — 연출은 보여 주기만)</summary>
    public class EventPrize
    {
        public string tier, type, label;
        public int code;             // Skin/Supply 번호 · 총알 코드 · 친구 번호
        public double amount;
        public bool dup;             // 이미 가졌거나 아직 안 열려서 다이아로 대신 받음
        public bool NewSkin => type == "Skin" && !dup;
    }

    /// <summary>
    /// 11-24 이벤트 1차: 크리스마스 산타 뽑기 (이벤트/이벤트_1차_기획서 + 사용자 의견).
    /// 11-27 00:00 ~ 12-18 00:00 (한국 시간) · 미션 14일차(하루 5개 = 코인 5) · 코인 1개 = 뽑기 1번 · 누적 30/70/150/250/300 보상 ·
    /// 광고 코인 하루 1개 · 다이아 100 = 코인 1개 · 끝나면 안 쓴 코인 1개 = 다이아 30 (받지 않은 미션 · 누적 보상도 같이 넣어 줌).
    /// 값은 전부 Table/Event.xlsx
    /// </summary>
    public partial class GameManager
    {
        public const string EvLogin = "Login", EvKill = "Kill", EvMine = "Mine", EvBoss = "Boss", EvFriend = "Friend";

        /// <summary>시험용 시계 (0 = 실제 시각)</summary>
        public static long EventClockOverride;
        public static long EventNow => EventClockOverride > 0 ? EventClockOverride : SaveData.Now;
        static EventConfig Ev => Tables.Event;

        /// <summary>이벤트 진행 중 (기간 안 · 정산 전)</summary>
        public bool EventOn
        {
            get
            {
                var e = Ev;
                if (e == null || !e.on) return false;
                long now = EventNow;
                return now >= e.startUnix && now < e.endUnix && !(S.eventId == e.id && S.eventSettled);
            }
        }

        /// <summary>남은 날 (D-21 ~ D-1, 시작 뒤 24시간마다 하나 줄어듦)</summary>
        public int EventDaysLeft => Ev == null ? 0 : (int)Math.Max(0, Math.Ceiling((Ev.endUnix - EventNow) / 86400.0));
        public bool EventAllDaysDone => Ev != null && S.eventDayIdx > Ev.missionDays;
        public int EventShownDay => Ev == null ? 1 : Math.Min(S.eventDayIdx, Ev.missionDays);

        /// <summary>컬렉션에 이벤트 칸을 보일지: 진행 중이거나 이미 가짐 (사용자 의견 "끝난 뒤엔 이전 모양으로")</summary>
        public bool EventShowInCollection(bool owned) => owned || EventOn;

        /// <summary>켤 때 · 10초마다: 처음 참여 칸 만들기 · 끝났으면 정산 · 날이 바뀌면 다음 일차(Day_Gate 1)</summary>
        public void EventTick()
        {
            var e = Ev;
            if (e == null || !e.on) return;
            if (S.eventId == e.id && !S.eventSettled && EventNow >= e.endUnix) EventSettle();
            if (!EventOn) { EventShowNotice(); return; }
            if (S.eventId != e.id) EventBegin();
            RefreshEventAd();
            EventAdvance();
            EventShowNotice();
        }

        void EventBegin()
        {
            var e = Ev;
            // 지난 이벤트를 정산하지 못하고 넘어온 세이브: 코인만 다이아로
            if (!string.IsNullOrEmpty(S.eventId) && !S.eventSettled && S.eventCoins > 0) S.gems += S.eventCoins * e.expireGems;
            S.eventId = e.id;
            S.eventCoins = 0; S.eventPulls = 0; S.eventAdUsed = 0; S.eventGemCoins = 0;
            S.eventAdDay = SaveData.Today;
            S.eventSettled = false;
            S.eventMile.Clear();
            EventOpenDay(1);
            S.SaveSoon();
        }

        void EventOpenDay(int day)
        {
            S.eventDayIdx = day;
            for (int i = 0; i < Tables.EventMissions.Count; i++)
            {
                S.eventProg[i] = Tables.EventMissions[i].type == EvLogin ? Tables.EventMissions[i].target : 0;   // 접속 하기 = 일차가 열리면 바로 달성
                S.eventClaimed[i] = 0;
            }
        }

        /// <summary>지금 일차 5개를 다 받았으면 다음 일차 (Day_Gate 1 = 시작 뒤 지난 날만큼만 열림)</summary>
        void EventAdvance()
        {
            var e = Ev;
            if (S.eventId != e.id || EventAllDaysDone || S.eventClaimed.Contains(0)) return;
            int next = S.eventDayIdx + 1;
            if (next > e.missionDays) { S.eventDayIdx = next; return; }
            if (e.dayGate == 1 && (EventNow - e.startUnix) / 86400 + 1 < next) return;
            EventOpenDay(next);
        }

        /// <summary>미션 진행 (처치 · 던전 입장 · 소탕에서 부름)</summary>
        public void EventAdd(string type, int n = 1)
        {
            var e = Ev;
            if (e == null || S.eventId != e.id || !EventOn || EventAllDaysDone) return;
            for (int i = 0; i < Tables.EventMissions.Count; i++)
            {
                var m = Tables.EventMissions[i];
                if (m.type == type && S.eventClaimed[i] == 0 && S.eventProg[i] < m.target) S.eventProg[i] = Math.Min(m.target, S.eventProg[i] + n);
            }
        }

        public bool EventMissionReady(int i) => !EventAllDaysDone && S.eventClaimed[i] == 0 && S.eventProg[i] >= Tables.EventMissions[i].target;

        public string EventClaimMission(int i)
        {
            if (!EventOn) return L.T("이벤트 기간이 아닙니다");
            if (!EventMissionReady(i)) return L.T("아직 달성하지 못했습니다");
            S.eventClaimed[i] = 1;
            S.eventCoins += Tables.EventMissions[i].coin;
            EventAdvance();
            S.SaveSoon();
            AudioManager.Play(AudioManager.Sfx.Coin);
            Notify();
            return null;
        }

        // ---------- 코인 더 얻기 ----------
        void RefreshEventAd()
        {
            string today = SaveData.Today;
            if (SaveData.IsLaterDay(today, S.eventAdDay)) { S.eventAdDay = today; S.eventAdUsed = 0; }
        }

        public int EventAdLeft { get { if (!EventOn || Ev == null) return 0; RefreshEventAd(); return Math.Max(0, Ev.adDaily - S.eventAdUsed); } }

        public string EventAdCoin()
        {
            if (!EventOn) return L.T("이벤트 기간이 아닙니다");
            if (EventAdLeft <= 0) return L.T("오늘은 다 받았습니다 (내일 다시)");
            AdService.Show("event_coin", () =>
            {
                if (!EventOn || EventAdLeft <= 0) return;   // 광고를 보는 사이 끝남 · 두 번 들어옴
                S.eventAdUsed++;
                S.eventCoins++;
                AudioManager.Play(AudioManager.Sfx.Coin);
                HUD.I?.Toast(L.T("코인") + " +1");
                S.Save();
                Notify();
            });
            return null;
        }

        /// <summary>다이아로 더 바꿀 수 있는 코인 수 (제한 0 = 많이)</summary>
        public int EventGemCoinsLeft => Ev == null ? 0 : Ev.gemLimit <= 0 ? 99999 : Math.Max(0, Ev.gemLimit - S.eventGemCoins);

        public string EventBuyCoins(int n)
        {
            if (!EventOn) return L.T("이벤트 기간이 아닙니다");
            if (n <= 0) return "";
            if (n > EventGemCoinsLeft) return L.F("교환은 코인 {0}개까지입니다", Ev.gemLimit);
            double cost = n * (double)Ev.gemCost;
            if (S.gems < cost) return L.T("다이아가 부족합니다");
            S.gems -= cost;
            S.eventCoins += n;
            S.eventGemCoins += n;
            S.Save();
            AudioManager.Play(AudioManager.Sfx.Coin);
            HUD.I?.Bump(true);
            Notify();
            return null;
        }

        // ---------- 뽑기 ----------
        /// <summary>코인 n 개로 n 번 뽑기 — 보상을 먼저 넣고 바로 저장 (연출 중에 앱이 꺼져도 잃지 않음)</summary>
        public string EventPull(int n, List<EventPrize> got)
        {
            got.Clear();
            if (!EventOn) return L.T("이벤트 기간이 아닙니다");
            if (n <= 0 || S.eventCoins < n) return L.T("코인이 부족합니다");
            S.eventCoins -= n;
            S.eventPulls += n;
            for (int i = 0; i < n; i++)
            {
                var r = EventRoll(UnityEngine.Random.value);
                got.Add(EventGive(r.tier, r.type, r.rewardId, r.amount, r.dupGems, r.name));
            }
            EventAfterGive();
            return null;
        }

        /// <summary>0 ≤ x &lt; 1 → 뽑힌 줄 (Weight 비중)</summary>
        public static EventPoolRow EventRoll(double x)
        {
            double sum = 0;
            foreach (var r in Tables.EventPool) sum += r.weight;
            x *= sum;
            foreach (var r in Tables.EventPool)
            {
                if (x < r.weight) return r;
                x -= r.weight;
            }
            return Tables.EventPool[Tables.EventPool.Count - 1];
        }

        EventPrize EventGive(string tier, string type, int id, double amount, double dup, string name)
        {
            var p = new EventPrize { tier = tier, type = type, code = id, amount = amount, label = L.T(name) };
            switch (type)
            {
                case "Skin":
                    if (S.skins.Contains(id)) GiveDup(p, dup); else S.skins.Add(id);
                    break;
                case "Supply":
                    if (S.supplies.Contains(id)) GiveDup(p, dup); else S.supplies.Add(id);
                    break;
                case "Gems":
                    S.gems += amount;
                    p.label = L.T("다이아") + " " + ShopPopup.GemN(amount);
                    break;
                case "RiftShards":
                    if (RelicOpen) { S.riftShards += (int)amount; p.label = L.T("균열의 파편") + " " + ShopPopup.GemN(amount); }
                    else GiveDup(p, dup);
                    break;
                case "RandBullet":
                    p.code = Tables.Code(id, Tables.RandomType(id));
                    GiveBullet(p);
                    break;
                case "Bullet":
                    GiveBullet(p);
                    break;
                case "FriendCards":
                    GiveFriendPrize(p, (int)amount, dup);
                    break;
                case "GoldKills":
                    double g = Stats.ZombieGold(S.stage) * amount * Stats.GoldMulBase;
                    S.gold += g;
                    p.amount = g;
                    p.label = L.T("골드") + " " + Num.F(g);
                    break;
            }
            return p;
        }

        void GiveDup(EventPrize p, double gems)
        {
            S.gems += gems;
            p.dup = true;
            p.amount = gems;
            p.label = L.T("다이아") + " " + ShopPopup.GemN(gems);
        }

        void GiveBullet(EventPrize p)
        {
            S.PutBullet(p.code);          // 빈 장착 칸 → 인벤토리 → 꽉 차면 기다림 (잃지 않음)
            S.weaponUnlocked = true;
            p.label = Tables.WeaponName(p.code);
        }

        void GiveFriendPrize(EventPrize p, int cards, double dup)
        {
            var pool = FriendOpen ? Tables.FriendsAt(Math.Max(1, S.friendBest)) : null;
            if (pool == null || pool.Count == 0) { GiveDup(p, dup); return; }
            double sum = 0; foreach (var f in pool) sum += f.weight;
            var ids = new List<int>();
            for (int i = 0; i < cards; i++)
            {
                double x = UnityEngine.Random.value * sum;
                var pick = pool[pool.Count - 1];
                foreach (var f in pool) { if (x < f.weight) { pick = f; break; } x -= f.weight; }
                ids.Add(pick.id);
            }
            GiveFriendCards(ids, 0);      // 단계 기록은 안 바꿈
            p.code = ids[0];
            p.label = L.F("카피친구 카드 {0}장", cards);
        }

        void EventAfterGive()
        {
            Squad.I?.Rebuild();           // 빈 장착 칸에 총알이 들어갔을 수 있음
            HUD.I?.Bump(true);
            S.Save();
            Notify();
        }

        // ---------- 누적 보상 ----------
        public bool EventMileClaimed(int pulls) => S.eventMile.Contains(pulls);
        public bool EventMileReady(int pulls) => S.eventPulls >= pulls && !S.eventMile.Contains(pulls);

        /// <summary>그 횟수의 보상을 받음 (300회 = 코스튬 + 보급품 두 줄)</summary>
        public string EventClaimMile(int pulls, List<EventPrize> got)
        {
            got.Clear();
            if (!EventOn) return L.T("이벤트 기간이 아닙니다");
            if (!EventMileReady(pulls)) return S.eventMile.Contains(pulls) ? L.T("이미 받았습니다") : L.T("아직 달성하지 못했습니다");
            GiveMile(pulls, got);
            EventAfterGive();
            return null;
        }

        void GiveMile(int pulls, List<EventPrize> got)
        {
            S.eventMile.Add(pulls);
            foreach (var m in Tables.EventMiles)
                if (m.pulls == pulls) got.Add(EventGive("Jackpot", m.type, m.rewardId, m.amount, m.dupGems, m.name));
        }

        public bool EventDot
        {
            get
            {
                if (!EventOn || S.eventId != Ev.id) return false;
                if (S.eventCoins > 0 || EventAdLeft > 0) return true;
                return EventMissionDot || EventMileDot;
            }
        }
        public bool EventMissionDot { get { if (EventAllDaysDone) return false; for (int i = 0; i < Tables.EventMissions.Count; i++) if (EventMissionReady(i)) return true; return false; } }
        public bool EventMileDot { get { foreach (var m in Tables.EventMiles) if (EventMileReady(m.pulls)) return true; return false; } }

        // ---------- 끝난 뒤 정산 ----------
        string eventNotice;
        public string EventNoticeForTest => eventNotice;

        /// <summary>받지 않은 미션 → 코인 · 달성한 누적 보상 지급 → 남은 코인 1개 = 다이아 30. 한 번만</summary>
        public void EventSettle()
        {
            var e = Ev;
            if (e == null || S.eventId != e.id || S.eventSettled) return;
            if (!EventAllDaysDone)
                for (int i = 0; i < Tables.EventMissions.Count; i++)
                    if (S.eventClaimed[i] == 0 && S.eventProg[i] >= Tables.EventMissions[i].target) { S.eventClaimed[i] = 1; S.eventCoins += Tables.EventMissions[i].coin; }
            var got = new List<EventPrize>();
            foreach (var m in Tables.EventMiles)
                if (EventMileReady(m.pulls)) GiveMile(m.pulls, got);
            int coins = S.eventCoins;
            double gems = coins * (double)e.expireGems;
            S.gems += gems;
            S.eventCoins = 0;
            S.eventSettled = true;
            if (got.Count > 0) Squad.I?.Rebuild();
            S.Save();
            if (coins > 0 || got.Count > 0)
            {
                var names = new List<string>();
                foreach (var p in got) names.Add(p.label);
                eventNotice = L.T("크리스마스 이벤트가 끝났습니다.")
                    + (coins > 0 ? "\n\n" + L.F("남은 코인 {0}개 = 다이아 {1}", coins, ShopPopup.GemN(gems)) : "")
                    + (names.Count > 0 ? "\n\n" + L.T("받지 않은 누적 보상") + "\n<size=30>" + string.Join(" · ", names) + "</size>" : "");
            }
            Notify();
        }

        void EventShowNotice()
        {
            if (eventNotice == null || !HUD.I || HUD.I.PopupOpen || mode != Mode.Stage) return;
            string t = eventNotice;
            eventNotice = null;
            ConfirmPopup.Ask(t, null, "이벤트 정산", "확인");
        }
    }
}

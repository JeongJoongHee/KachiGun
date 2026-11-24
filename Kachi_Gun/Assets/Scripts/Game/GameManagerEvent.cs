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
        public double baseAmount;    // 표의 양 (골드는 amount 가 실제 골드로 바뀜 — 그림 크기(주머니/상자)는 이것으로)
        public bool dup;            // 이미 가졌거나 아직 안 열려서 다이아로 대신 받음
        public bool NewSkin => type == "Skin" && !dup;
    }

    /// <summary>
    /// 11-24 이벤트 1차: 크리스마스 산타 뽑기 (이벤트/이벤트_1차_기획서 + 사용자 의견).
    /// 11-25 00:00 ~ 12-16 00:00 (한국 시간 · 11-24 밤 하루 당김) · 미션 14일차(매일 한 일차씩 열림 · 앞 일차를 다 깨지 않아도 넘어감 · 일차당 5개 = 코인 5) · 코인 1개 = 뽑기 1번 · 누적 30/70/150/250/300 보상 ·
    /// 광고 코인 하루 1개 · 다이아 100 = 코인 1개 · 끝나면 안 쓴 코인 1개 = 다이아 30 (받지 않은 미션 · 누적 보상도 같이 넣어 줌).
    /// 값은 전부 Table/Event.xlsx
    /// </summary>
    public partial class GameManager
    {
        public const string EvLogin = "Login", EvKill = "Kill", EvMine = "Mine", EvBoss = "Boss", EvFriend = "Friend";

        /// <summary>시험용 시계 (0 = 실제 시각)</summary>
        public static long EventClockOverride;
        // 11-24 에디터 미리 보기: 시작 전이라도 Unity 재생에서 이벤트가 보이게 (치트 창에서 끄기 · 일차 바꾸기). 빌드에서는 늘 꺼짐
        const string PreviewKey = "KachiGun.EventPreview", PreviewDayKey = "KachiGun.EventPreviewDay";
        public static bool EventPreviewOn
        {
            get
            {
#if UNITY_EDITOR
                return !Application.isBatchMode && UnityEditor.EditorPrefs.GetBool(PreviewKey, true);
#else
                return false;
#endif
            }
            set
            {
#if UNITY_EDITOR
                UnityEditor.EditorPrefs.SetBool(PreviewKey, value);
#endif
            }
        }
        public static int EventPreviewDay
        {
            get
            {
#if UNITY_EDITOR
                return Mathf.Clamp(UnityEditor.EditorPrefs.GetInt(PreviewDayKey, 1), 1, EventTotalDays);
#else
                return 1;
#endif
            }
            set
            {
#if UNITY_EDITOR
                UnityEditor.EditorPrefs.SetInt(PreviewDayKey, Mathf.Clamp(value, 1, EventTotalDays));
#endif
            }
        }
        public static bool EventPreviewing => Tables.Event != null && SaveData.Now < Tables.Event.startUnix && EventPreviewOn;
        public static int EventTotalDays => Tables.Event == null ? 21 : (int)((Tables.Event.endUnix - Tables.Event.startUnix) / 86400);
        public static long EventNow
        {
            get
            {
                if (EventClockOverride > 0) return EventClockOverride;
                if (EventPreviewing) return Tables.Event.startUnix + (EventPreviewDay - 1) * 86400L + 3600;
                return SaveData.Now;
            }
        }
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
        /// <summary>이벤트 시작 뒤 몇 번째 날 (1~)</summary>
        int EventDayNo => Ev == null ? 1 : (int)Math.Max(0, (EventNow - Ev.startUnix) / 86400) + 1;
        /// <summary>지금까지 열린 미션 일차 — 앞 일차를 다 깨지 않아도 날이 지나면 열림 (사용자 의견)</summary>
        public int EventOpenDays => Ev == null ? 1 : Mathf.Clamp(EventDayNo, 1, Ev.missionDays);

        /// <summary>컬렉션에 이벤트 칸을 보일지: 진행 중이거나 이미 가짐 (사용자 의견 "끝난 뒤엔 이전 모양으로")</summary>
        public bool EventShowInCollection(bool owned) => owned || EventOn;

        /// <summary>켤 때 · 10초마다: 처음 참여 칸 만들기 · 끝났으면 정산 · 오늘 접속 세기</summary>
        public void EventTick()
        {
            var e = Ev;
            if (e == null) return;
            // 11-24 결함 검증: 표에서 이벤트를 꺼도(Enabled 0) 참여한 세이브는 끝 시각이 지나면 정산 — 안 하면 코인 · 안 받은 보상이 다음 이벤트까지 묶임
            if (S.eventId == e.id && !S.eventSettled && EventNow >= e.endUnix) EventSettle();
            if (!e.on || !EventOn) { EventShowNotice(); return; }
            if (S.eventId != e.id) EventBegin();
            RefreshEventAd();
            EventMarkLogin();
            EventShowNotice();
        }

        void EventBegin()
        {
            var e = Ev;
            // 지난 이벤트를 정산하지 못하고 넘어온 세이브: 코인만 다이아로
            if (!string.IsNullOrEmpty(S.eventId) && !S.eventSettled && S.eventCoins > 0) S.gems += S.eventCoins * e.expireGems;
            S.eventId = e.id;
            S.eventCoins = 0; S.eventPulls = 0; S.eventAdUsed = 0; S.eventGemCoins = 0; S.eventLoginDay = 0;
            S.eventAdDay = SaveData.Today;
            S.eventSettled = false;
            S.eventMile.Clear();
            for (int i = 0; i < S.eventProg.Count; i++) S.eventProg[i] = 0;
            for (int d = 0; d < S.eventClaimed.Count; d++) S.eventClaimed[d] = 0;
            S.SaveSoon();
        }

        /// <summary>접속 미션 = 이벤트 기간에 접속한 날 수 (날짜를 되돌려도 다시 안 셈). 빠진 날이 있으면 앞 일차부터 채움</summary>
        void EventMarkLogin()
        {
            int day = EventDayNo;
            if (day <= S.eventLoginDay) return;
            S.eventLoginDay = day;
            int i = Tables.EventMissions.FindIndex(m => m.type == EvLogin);
            if (i >= 0 && S.eventProg[i] < Ev.missionDays) S.eventProg[i]++;
            S.SaveSoon();
            Notify();
        }

        /// <summary>미션 진행 (처치 · 던전 입장 · 소탕에서 부름). 처치는 열린 일차만큼만 쌓이고, 던전은 누적 (안 열렸던 던전을 나중에 깨면 1일차부터)</summary>
        public void EventAdd(string type, int n = 1)
        {
            var e = Ev;
            if (e == null || type == EvLogin || S.eventId != e.id || !EventOn) return;
            for (int i = 0; i < Tables.EventMissions.Count; i++)
            {
                var m = Tables.EventMissions[i];
                if (m.type != type) continue;
                int cap = m.target * (type == EvKill ? EventOpenDays : e.missionDays);
                if (S.eventProg[i] < cap) S.eventProg[i] = Math.Min(cap, S.eventProg[i] + n);
            }
        }

        /// <summary>그 일차 달성에 필요한 누적 (접속 N일 · 처치 2,000 x N · 던전 2 x N — 11-24 밤 "던전은 다 2번")</summary>
        public int EventNeed(int mission, int day) { var m = Tables.EventMissions[mission]; return m.type == EvLogin ? day : m.target * day; }
        /// <summary>화면 목표: 접속 1 · 처치 2,000 · 던전은 누적 목표 (2 · 4 · 6 ... 28)</summary>
        public int EventShowTarget(int mission, int day)
        {
            var m = Tables.EventMissions[mission];
            return m.type == EvLogin ? 1 : m.type == EvKill ? m.target : m.target * day;
        }
        /// <summary>화면 진행도</summary>
        public int EventShowValue(int mission, int day)
        {
            var m = Tables.EventMissions[mission];
            int v = S.eventProg[mission];
            if (m.type == EvLogin) return v >= day ? 1 : 0;
            if (m.type == EvKill) return Mathf.Clamp(v - m.target * (day - 1), 0, m.target);
            return Math.Min(v, m.target * day);
        }
        public bool EventClaimedAt(int day, int mission) => (S.eventClaimed[day - 1] >> mission & 1) == 1;
        public bool EventMissionReady(int day, int mission) =>
            day >= 1 && day <= EventOpenDays && !EventClaimedAt(day, mission) && S.eventProg[mission] >= EventNeed(mission, day);
        public bool EventDayReady(int day) { for (int i = 0; i < Tables.EventMissions.Count; i++) if (EventMissionReady(day, i)) return true; return false; }
        public bool EventDayDone(int day) => S.eventClaimed[day - 1] == (1 << Tables.EventMissions.Count) - 1;
        /// <summary>미션으로 받은 코인 합</summary>
        public int EventMissionCoins
        {
            get
            {
                int sum = 0;
                for (int d = 0; d < S.eventClaimed.Count; d++)
                    for (int i = 0; i < Tables.EventMissions.Count; i++)
                        if ((S.eventClaimed[d] >> i & 1) == 1) sum += Tables.EventMissions[i].coin;
                return sum;
            }
        }

        public string EventClaimMission(int day, int i)
        {
            if (!EventOn) return L.T("이벤트 기간이 아닙니다");
            if (!EventMissionReady(day, i)) return L.T("아직 달성하지 못했습니다");
            S.eventClaimed[day - 1] |= 1 << i;
            S.eventCoins += Tables.EventMissions[i].coin;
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
            var p = new EventPrize { tier = tier, type = type, code = id, amount = amount, baseAmount = amount, label = L.T(name) };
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
            p.amount = p.baseAmount = gems;   // 11-24 결함 검증: 그림 단계도 실제 다이아로 (파편 80 · 카드 50 = 다이아 알 · 산타 1,500 = 주머니)
            p.label = L.T("다이아") + " " + ShopPopup.GemN(gems);
        }

        void GiveBullet(EventPrize p)
        {
            S.PutBullet(p.code);          // 빈 장착 칸 → 인벤토리 → 꽉 차면 기다림 (잃지 않음)
            S.weaponUnlocked = true;
            p.type = "Bullet";            // 그림은 뽑힌 총알 종류 (D 등급 코드 0~5 도)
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
        public bool EventMissionDot { get { int open = EventOpenDays; for (int d = 1; d <= open; d++) if (EventDayReady(d)) return true; return false; } }
        public bool EventMileDot { get { foreach (var m in Tables.EventMiles) if (EventMileReady(m.pulls)) return true; return false; } }

        // ---------- 끝난 뒤 정산 ----------
        string eventNotice;
        public string EventNoticeForTest => eventNotice;

        /// <summary>받지 않은 미션 → 코인 · 달성한 누적 보상 지급 → 남은 코인 1개 = 다이아 30. 한 번만</summary>
        public void EventSettle()
        {
            var e = Ev;
            if (e == null || S.eventId != e.id || S.eventSettled) return;
            for (int d = 1; d <= e.missionDays; d++)
                for (int i = 0; i < Tables.EventMissions.Count; i++)
                    if (!EventClaimedAt(d, i) && S.eventProg[i] >= EventNeed(i, d)) { S.eventClaimed[d - 1] |= 1 << i; S.eventCoins += Tables.EventMissions[i].coin; }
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

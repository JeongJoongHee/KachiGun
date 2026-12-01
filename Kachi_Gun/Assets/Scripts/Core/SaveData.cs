using System;
using System.Collections.Generic;
using UnityEngine;

namespace KachiGun
{
    /// <summary>세이브 (PlayerPrefs 에 JSON 한 줄). 5초마다·앱을 내릴 때 저장.</summary>
    [Serializable]
    public class SaveData
    {
        public const string Key = "KachiGun.Save.v1";
        public const int InvSize = 20, SlotCount = 3;      // 11-05 인벤토리 한 줄 늘림 (5 x 3 → 5 x 4) · 옛 세이브는 Fix() 가 빈칸 채움

        public double gold, gems;
        public int stage;            // 서브 스테이지 번호 0 = 1-1, 4 = 1-5, 5 = 2-1 …
        public int kills;            // 지금 서브 스테이지에서 잡은 수
        public int bestEver;         // 가장 멀리 간 스테이지 (기능 열림 기준)
        public int lvAtk, lvSpd, lvGold;
        public bool bossFarm;        // 보스 실패 → 지금 스테이지 반복 사냥 중 ([보스 도전] 누르면 다시)

        public List<int> inv = new();      // InvSize 칸, -1 = 빈칸, 그 외 총알 코드(Tables.Code)
        public List<int> slots = new();    // 장착 3칸 (0 = 리더)
        public List<int> skins = new();    // 가진 스킨 번호
        public int skin;                   // 입은 스킨
        public List<int> challengeCleared = new();
        public List<int> supplies = new();      // 가진 보급품 번호 (Supply_Collection)
        public List<int> slotLv = new();        // 총알 슬롯 강화 레벨 (장착 칸 3개, Weapon_Enchant)
        public bool weaponUnlocked;

        public string ticketDay = "";
        public int mineTickets, bossTickets, bossLv;

        public double buffAtkEnd, buffGoldEnd, buffAtkCool, buffGoldCool;   // 유닉스 초

        public long statKills, statStages, statMines, statBossKills, statMerges;
        public List<int> missionTier = new();   // Mission_Master 줄 순서

        public bool bgm = true, sfx = true;     // 11-07 진동 스위치 삭제 (진동 코드가 없었음)
        public string lang = "ko";              // 화면 언어 (L.Ko · L.En)
        public int adGemUsed;                   // 오늘 광고로 받은 무료 다이아 횟수 (상점, Global_Config AdGems_Daily)
        public bool tutorialDone;
        public long firstPlay;

        // 결제 (10-30) — 영구 상품은 다시 설치해도 구글에서 되살림 (Iap.Restore)
        public bool noAds;                       // 모든 광고 제거 (remove_all_ads): 광고 버튼 = 광고 없이 바로 보상
        public bool autoUpgrade, autoOn = true;  // 자동강화 패키지 (auto_upgrade) 가짐 · 켜 둠
        public List<string> iapOrders = new();   // 이미 지급한 주문 번호 (같은 결제를 두 번 주지 않게)
        public List<string> coupons = new();     // 11-12 쓴 쿠폰 번호 (대문자 · 같은 쿠폰은 한 번만 — 클라우드로 계정 단위)
        public List<string> iapOnce = new();     // 11-13 산 1회 한정 상품 ID (Shop 표 Reward 칸 Bullet:코드 — starter_ss_missile) · 11-14 "first2x:상품 ID" = 다이아 첫 구매 2배를 받음 (옛 판 앱은 모르는 ID 라 무시 → 세이브 판 그대로)
        public List<int> pendingBullets = new(); // 11-13 산 총알인데 넣을 칸이 없어 기다리는 것 (인벤토리에 빈 칸이 생기면 저절로 들어감)
        // 11-18 1차 업데이트: 카피친구 · 친구 던전 · 무료 총알 광고 (세이브 판 4)
        public List<int> friendLv = new();       // 카피친구 레벨 ([Friend_Id - 1], 0 = 아직 없음)
        public List<int> friendCards = new();    // 레벨을 올리지 않고 모아 둔 카드 ([Friend_Id - 1])
        public int friendBest;                   // 친구 던전에서 깬 가장 높은 단계 (0 = 아직 없음) → 도전할 수 있는 단계 = 1 ~ friendBest + 1
        public int friendSel;                    // 고른 단계 (0 = 다음 단계 friendBest + 1)
        public int friendTickets, friendAdUsed;  // 오늘 남은 무료 입장 · 오늘 광고로 들어간 수
        public int adBulletUsed;                 // 오늘 광고로 받은 무료 총알 횟수 (상점 무료 탭)
        public string friendDay = "";            // 위 셋을 마지막으로 채운 날 (업데이트한 날에도 바로 채워지게 ticketDay 와 따로)
        public long starterSeenAt;               // 11-13 1회 한정 상품 아이콘이 홈 화면에 처음 보인 시각 (유닉스 초, 0 = 아직) — Starter_Home_Hours 뒤엔 상점 탭에만

        // 11-20 2차 업데이트: 도감 · 전술 연구소 · 차원 균열 · 유물 (세이브 판 5) — JsonUtility 는 Dictionary 를 못 써서 나란한 목록
        public List<string> codexIds = new();    // 처치 기록이 있는 좀비 Id
        public List<long> codexKills = new();    // [codexIds 같은 자리] 누적 처치 수
        public List<int> codexClaimed = new();   // [같은 자리] 받은 단계 (0~5)
        public int researchRp;                   // 가진 연구 포인트
        public List<string> researchIds = new(); // 연구 Id
        public List<int> researchLv = new();     // [같은 자리] 연구 레벨
        public string researchResetDay = "";     // 마지막으로 무료 초기화한 날 (yyyyMMdd)
        public int riftBest, riftSel;            // 차원 균열 깬 가장 높은 단계 · 고른 단계(0 = 다음)
        public int riftTickets, riftAdUsed;      // 오늘 남은 무료 입장 · 광고로 들어간 수
        public int shardAdUsed;                  // 오늘 광고로 받은 균열의 파편 횟수 (2차 수정: 무료 유물 소환 → 파편)
        public List<string> researchEq = new();  // 11-20 2차 수정: 연구 장착 칸 5개 (연구 Id, "" = 빈칸) — 장착한 연구만 효과
        public string riftDay = "";              // 위 셋을 마지막으로 채운 날
        public int riftShards, relicPity;        // 균열의 파편 · 전설 확정까지 센 소환 수
        public List<int> relicLv = new();        // 유물 레벨 [Relic_Master 줄 순서] (0 = 없음)
        public List<int> relicPieces = new();    // 모아 둔 조각
        public List<int> relicSlots = new();     // 장착 4칸 (유물 줄 번호, -1 = 빈칸)
        public const int RelicSlotCount = 4, ResearchSlotCount = 5;

        // 11-24 이벤트 1차: 크리스마스 산타 뽑기 (세이브 판 6) — 이벤트 Id 가 바뀌면 처음부터 (GameManagerEvent)
        public string eventId = "";              // 참여 중인 이벤트 Id
        public int eventCoins, eventPulls;       // 가진 코인 · 누적 뽑기
        public int eventLoginDay;                // 마지막으로 접속을 센 이벤트 날 (1~21)
        public List<int> eventProg = new();      // 미션 누적 [Event_Mission 줄 순서]: 접속한 날 수 · 처치 · 던전 입장
        public List<int> eventClaimed = new();   // [일차 - 1] 그 일차에서 받은 미션 (비트: 1 << 미션 줄)
        public List<int> eventMile = new();      // 받은 누적 보상의 뽑기 수 (30 · 70 · 150 · 250 · 300)
        public int eventAdUsed, eventGemCoins;   // 오늘 광고로 받은 코인 · 다이아로 바꾼 코인 합
        public string eventAdDay = "";           // eventAdUsed 를 마지막으로 채운 날 (yyyyMMdd)
        public bool eventSettled;                // 끝난 뒤 정산함 (다시 열리지 않음)

        // 12-01 4차 업데이트 생존의 던전 (세이브 판 7)
        public int survivalCleared;              // 깬 스테이지 수 0~50 (차례로 열림 → 도전할 수 있는 번호 0 ~ survivalCleared)
        public int survivalSel = -1;             // 마지막으로 고른 스테이지 번호 (-1 = 다음 스테이지)
        public List<int> survivalConceptClaimed = new();   // 정복 보상(5/5)을 받은 구역 번호 1~10
        public int survivalTickets, survivalAdUsed;        // 오늘 남은 무료 입장 · 광고로 들어간 수
        public string survivalDay = "";          // 위 둘을 마지막으로 채운 날

        // 방치 보상 (11-04): 저장할 때마다 시각을 남김 → 다시 켜거나 백그라운드에서 돌아오면 비운 시간만큼 골드
        public long lastSeen;                    // 마지막 저장 시각 (유닉스 초, 0 = 아직 없음)
        [NonSerialized] public long loadedLastSeen;   // 켤 때 읽은 값 (켜자마자 저장해도 안 사라지게)

        // 출석 (11-04): 하루 한 번 접속 창 → 1·2·3일차 다이아를 차례로, 다 받으면 1일차부터 다시 (빠진 날이 있어도 이어서) · 11-14 7일 (Attend_Days)
        public string attendDay = "";            // 마지막으로 받은 날 (yyyyMMdd, 기기 시간)
        public int attendCount;                  // 지금까지 받은 횟수 (다음 칸 = attendCount % Attend_Days)
        /// <summary>오늘 이미 받음. 11-07: 받은 날보다 "뒤의 날짜"일 때만 다시 받음 — 전엔 날짜가 다르기만 하면 줘서
        /// 폰 날짜를 내일로 → 받기 → 오늘로 되돌리면 또 받을 수 있었음 (앞당겨 받으면 그 날짜가 될 때까지 못 받음)</summary>
        public bool AttendToday => !IsLaterDay(Today, attendDay);

        // 클라우드 저장 (11-07): 같은 진행인지(saveId) · 어느 쪽이 새것인지(savedAt) 비교
        public string saveId = "";               // 이 진행의 번호 (처음 시작할 때 만듦)
        public long savedAt;                     // 마지막 저장 시각 (유닉스 초)
        /// <summary>11-12 클라우드 비교 기준: 켤 때(또는 클라우드와 마지막으로 맞춘 때) 세이브에 적혀 있던 저장 시각.
        /// savedAt 은 저장할 때마다 "지금"이 되어서, 켜자마자 출석을 받거나 자동 저장이 한 번 돌면 며칠 전 진행도 "더 새것"으로 보였음</summary>
        [NonSerialized] public long loadedSavedAt;
        /// <summary>위 값을 잡은 때 (Time.realtimeSinceStartup) — 그 뒤로 이 기기에서 얼마나 했는지</summary>
        [NonSerialized] public float loadedRealtime;

        // 11-12 세이브 판 번호: 세이브 칸을 더하거나 뜻을 바꾸면 Version 을 +1 (PlayTest 가 칸 목록 지문 FieldSig 로 잊지 않게 잡아 줌).
        //   옛 판 앱은 모르는 칸을 읽을 때 버리므로, 클라우드에서 더 높은 판의 세이브를 만나면 받지도 올리지도 않고 업데이트 안내만 (CloudSync.TooNew)
        public const int Version = 7;            // 7 = 12-01 생존의 던전 · 6 = 11-24 이벤트 1차 · 2 = 11-12 쿠폰 칸(coupons) · 3 = 11-13 1회 한정 상품(iapOnce) · 기다리는 총알(pendingBullets) · 4 = 11-18 카피친구 · 5 = 11-20 도감 · 연구소 · 균열 · 유물
        public const uint FieldSig = 431267714;   // 12-01 판 7 생존의 던전 칸 · (판 6 = 4143614182) 11-24 판 6 이벤트 1차 칸 (11-20 판 5 = 1829998599) · 11-20 판 5 도감 · 연구소 · 균열 · 유물 칸 (2차 수정: 연구 장착 researchEq · 무료 파편 shardAdUsed — 판 5 는 아직 안 나가서 번호 그대로) (11-18 판 4 = 3628762232)   // 11-18 판 4 카피친구 · 친구 던전 · 무료 총알 칸 (11-13 판 3 = 861651913)    // 11-13 iapOnce · pendingBullets · starterSeenAt 칸 (판 3 은 12번이 처음이라 판 번호 그대로 · 11-12 coupons 2593409011)
        public int ver;   // 4 = 11-18 카피친구 · 친구 던전 (friendLv · friendCards · friendBest …)                          // 이 세이브를 마지막으로 쓴 앱의 세이브 판 (0 = 판 번호가 없던 1.0.8 까지)

        // 11-12 방치 보상 창을 띄워 놓고 못 받은 시간(초) — 창이 뜬 채로 앱이 꺼져도 다음에 켤 때 이어서 줌 (받으면 0)
        public double offlinePendingSec;

        // ---------- 불러오기·저장 ----------
        static SaveData cur;
        public static SaveData Cur => cur ??= LoadOrNew();

        // 11-07 예비 세이브: 본 세이브를 못 읽으면 예비 칸(1분마다 같은 내용을 한 벌 더)에서 불러옴 · 못 읽은 글자는 broken 칸에 남김
        public const string BakKey = Key + ".bak", BrokenKey = Key + ".broken";
        /// <summary>이번에 켤 때 본 세이브를 못 읽어 예비 세이브로 불러왔음 (HUD 가 한 번 알림)</summary>
        public static bool LoadedFromBackup;
        static float lastBak = -999f;
        /// <summary>마지막 클라우드 올리기 뒤 저장한 적이 있음 (CloudSync 가 올리고 false 로)</summary>
        public static bool Dirty;

        static SaveData LoadOrNew()
        {
            var json = PlayerPrefs.GetString(Key, "");
            SaveData d = Parse(json);
            if (d == null && !string.IsNullOrEmpty(json))
            {
                PlayerPrefs.SetString(BrokenKey, json);   // 나중에 살펴볼 수 있게 남김
                d = Parse(PlayerPrefs.GetString(BakKey, ""));
                LoadedFromBackup = d != null;
                Debug.LogWarning(d != null ? "세이브 읽기 실패 → 예비 세이브로 불러옴" : "세이브·예비 세이브 둘 다 읽기 실패 → 새로 시작");
            }
            bool fresh = d == null;
            d ??= new SaveData();
            d.Fix();
            if (fresh && Tables.LatestNotes.Length > 0) d.iapOnce.Add("notes:" + Tables.LatestNotes);   // 11-20 새로 시작 = 업데이트 내용은 본 것으로 (빨간 점 없음)
            d.loadedLastSeen = d.lastSeen;
            d.loadedSavedAt = d.savedAt;
            d.loadedRealtime = Time.realtimeSinceStartup;
            return d;
        }

        /// <summary>세이브 글자 → 데이터 + 값 정리 (못 읽으면 null) — 시험·점검용</summary>
        public static SaveData ParseFixed(string json) { var d = Parse(json); d?.Fix(); return d; }

        /// <summary>세이브 글자 → 데이터 (못 읽으면 null)</summary>
        public static SaveData Parse(string json)
        {
            if (string.IsNullOrEmpty(json)) return null;
            try
            {
                var d = JsonUtility.FromJson<SaveData>(json);
                return d != null && d.inv != null && d.slots != null ? d : null;
            }
            catch (Exception e) { Debug.LogWarning("세이브 읽기 실패: " + e.Message); return null; }
        }

        /// <summary>클라우드에서 받은 세이브로 통째로 바꿈 (저장까지) — 부르는 쪽이 씬을 다시 불러 화면을 새로 만듦</summary>
        public static bool ReplaceWith(string json)
        {
            var d = Parse(json);
            if (d == null) return false;
            d.Fix();
            // 방치 보상은 이 기기에서 마지막으로 본 시각 기준으로만 (클라우드 저장 시각으로 또 주지 않게)
            d.lastSeen = Math.Max(d.lastSeen, cur != null ? cur.lastSeen : 0);
            d.loadedLastSeen = 0;
            d.loadedSavedAt = d.savedAt;                       // 클라우드에 적혀 있던 저장 시각 (아래 Save 가 savedAt 을 지금으로 바꾸기 전)
            d.loadedRealtime = Time.realtimeSinceStartup;
            cur = d;
            d.Save();
            Dirty = false;
            return true;
        }

        public string ToJson() => JsonUtility.ToJson(this);

        static double Clean(double v) => double.IsNaN(v) || double.IsInfinity(v) || v < 0 ? 0 : v;

        /// <summary>총알 번호가 쓸 수 있는 값인지 (-1 = 빈칸). 표에 없는 종류·등급이면 화면이 그 줄을 못 읽어 멈춤</summary>
        static bool ValidCode(int c) => c == -1 || (c >= 0 && c % 10 < Tables.Types.Length && Tables.Weapon(c) != null);

        void Fix()
        {
            // 11-12 값 정리: 칸 개수뿐 아니라 값이 말이 되는지도 (클라우드로 다른 기기·다른 판의 세이브가 들어올 수 있음)
            inv ??= new(); slots ??= new(); skins ??= new(); challengeCleared ??= new(); supplies ??= new();
            slotLv ??= new(); missionTier ??= new(); iapOrders ??= new();
            ticketDay ??= ""; attendDay ??= ""; saveId ??= "";
            gold = Clean(gold); gems = Clean(gems); offlinePendingSec = Clean(offlinePendingSec);
            stage = Math.Max(0, stage); kills = Math.Max(0, kills); bestEver = Math.Max(bestEver, stage);
            lvAtk = Math.Max(0, lvAtk); lvSpd = Math.Max(0, lvSpd); lvGold = Math.Max(0, lvGold);
            mineTickets = Math.Max(0, mineTickets); bossTickets = Math.Max(0, bossTickets); bossLv = Math.Max(0, bossLv);
            attendCount = Math.Max(0, attendCount); adGemUsed = Math.Max(0, adGemUsed);

            while (inv.Count < InvSize) inv.Add(-1);
            while (slots.Count < SlotCount) slots.Add(-1);
            if (slots.Count > SlotCount) slots.RemoveRange(SlotCount, slots.Count - SlotCount);
            Tables.Load();
            if (Tables.Weapons.Count > 0)   // 표를 못 읽었을 때 총알을 다 지우지 않게
            {
                for (int i = 0; i < inv.Count; i++) if (!ValidCode(inv[i])) inv[i] = -1;
                for (int i = 0; i < slots.Count; i++) if (!ValidCode(slots[i])) slots[i] = -1;
            }
            var eq = slots.FindAll(x => x >= 0);                // 리더 칸(0)이 비지 않게 앞으로 당김 (GameManager.CompactSlots 와 같음)
            for (int i = 0; i < slots.Count; i++) slots[i] = i < eq.Count ? eq[i] : -1;
            while (slotLv.Count < SlotCount) slotLv.Add(0);
            if (!skins.Contains(0)) skins.Insert(0, 0);
            if (!skins.Contains(skin)) skin = 0;                // 가진 목록에 없는 코스튬을 입고 있으면 기본으로
            bool any = false;
            foreach (var s in slots) if (s >= 0) any = true;
            if (!any) slots[0] = Tables.Code(0, "single");   // 처음 = D 리볼버 하나
            while (missionTier.Count < 8) missionTier.Add(0);
            for (int i = 0; i < missionTier.Count; i++) if (missionTier[i] < 0) missionTier[i] = 0;
            if (firstPlay == 0) firstPlay = Now;
            if (lang != L.Ko && lang != L.En) lang = L.Ko;
            if (string.IsNullOrEmpty(saveId)) saveId = Guid.NewGuid().ToString("N");
            coupons ??= new();
            iapOnce ??= new(); pendingBullets ??= new();
            friendLv ??= new(); friendCards ??= new(); friendDay ??= "";
            int nf = Math.Max(Tables.Friends.Count, friendLv.Count);
            while (friendLv.Count < nf) friendLv.Add(0);
            while (friendCards.Count < nf) friendCards.Add(0);
            for (int i = 0; i < nf; i++) { friendLv[i] = Mathf.Clamp(friendLv[i], 0, Tables.FriendMaxLv); friendCards[i] = Math.Max(0, friendCards[i]); }
            friendBest = Math.Max(0, friendBest); friendSel = Mathf.Clamp(friendSel, 0, friendBest + 1);
            friendTickets = Math.Max(0, friendTickets); friendAdUsed = Math.Max(0, friendAdUsed); adBulletUsed = Math.Max(0, adBulletUsed);
            if (Tables.Weapons.Count > 0) pendingBullets.RemoveAll(c => c < 0 || !ValidCode(c));
            DeliverPending();
            FixUpdate2();
            FixEvent();
            FixSurvival();
        }

        /// <summary>12-01 생존의 던전 칸 정리 (옛 세이브 = 처음부터)</summary>
        void FixSurvival()
        {
            survivalConceptClaimed ??= new(); survivalDay ??= "";
            int n = Math.Max(0, Tables.SurvStages.Count);
            survivalCleared = n > 0 ? Mathf.Clamp(survivalCleared, 0, n) : Math.Max(0, survivalCleared);
            survivalSel = Mathf.Clamp(survivalSel, -1, Math.Max(0, Math.Min(survivalCleared, n - 1)));
            survivalTickets = Math.Max(0, survivalTickets); survivalAdUsed = Math.Max(0, survivalAdUsed);
            for (int i = survivalConceptClaimed.Count - 1; i >= 0; i--)
            {
                int c = survivalConceptClaimed[i];
                if (c < 1 || n > 0 && c * 5 > survivalCleared || survivalConceptClaimed.IndexOf(c) < i) survivalConceptClaimed.RemoveAt(i);   // 아직 5/5 가 아닌 구역 · 두 번 적힌 것
            }
        }

        /// <summary>11-24 이벤트 칸 정리 (옛 세이브 = 빈 값 · 미션 줄 수에 맞춤)</summary>
        void FixEvent()
        {
            eventId ??= ""; eventAdDay ??= ""; eventProg ??= new(); eventClaimed ??= new(); eventMile ??= new();
            eventCoins = Math.Max(0, eventCoins); eventPulls = Math.Max(0, eventPulls); eventAdUsed = Math.Max(0, eventAdUsed); eventGemCoins = Math.Max(0, eventGemCoins);
            int days = Tables.Event != null ? Tables.Event.missionDays : 14, n = Tables.EventMissions.Count;
            eventLoginDay = Math.Max(0, eventLoginDay);
            while (eventProg.Count < n) eventProg.Add(0);
            while (eventClaimed.Count < days) eventClaimed.Add(0);
            if (eventProg.Count > n) eventProg.RemoveRange(n, eventProg.Count - n);
            if (eventClaimed.Count > days) eventClaimed.RemoveRange(days, eventClaimed.Count - days);
            for (int i = 0; i < n; i++) eventProg[i] = Math.Max(0, eventProg[i]);
            for (int d = 0; d < days; d++) eventClaimed[d] &= (1 << n) - 1;
        }

        /// <summary>11-20 2차 업데이트 칸 정리 (옛 세이브 = 빈 목록으로 시작 · 나란한 목록 길이 맞춤 · 값 범위)</summary>
        void FixUpdate2()
        {
            codexIds ??= new(); codexKills ??= new(); codexClaimed ??= new();
            researchIds ??= new(); researchLv ??= new(); researchResetDay ??= ""; riftDay ??= "";
            relicLv ??= new(); relicPieces ??= new(); relicSlots ??= new();
            int nc = codexIds.Count;
            while (codexKills.Count < nc) codexKills.Add(0);
            while (codexClaimed.Count < nc) codexClaimed.Add(0);
            if (codexKills.Count > nc) codexKills.RemoveRange(nc, codexKills.Count - nc);
            if (codexClaimed.Count > nc) codexClaimed.RemoveRange(nc, codexClaimed.Count - nc);
            for (int i = 0; i < nc; i++) { codexKills[i] = Math.Max(0, codexKills[i]); codexClaimed[i] = Mathf.Clamp(codexClaimed[i], 0, 5); }
            int nr = researchIds.Count;
            while (researchLv.Count < nr) researchLv.Add(0);
            if (researchLv.Count > nr) researchLv.RemoveRange(nr, researchLv.Count - nr);
            for (int i = 0; i < nr; i++) { var rr = Tables.ResearchOf(researchIds[i]); researchLv[i] = Mathf.Clamp(researchLv[i], 0, rr != null ? rr.maxLv : 99); }
            researchRp = Math.Max(0, researchRp);
            riftBest = Math.Max(0, riftBest); riftSel = Mathf.Clamp(riftSel, 0, riftBest + 1);
            riftTickets = Math.Max(0, riftTickets); riftAdUsed = Math.Max(0, riftAdUsed); shardAdUsed = Math.Max(0, shardAdUsed);
            researchEq ??= new();
            while (researchEq.Count < ResearchSlotCount) researchEq.Add("");
            if (researchEq.Count > ResearchSlotCount) researchEq.RemoveRange(ResearchSlotCount, researchEq.Count - ResearchSlotCount);
            for (int i = 0; i < researchEq.Count; i++)
                if (researchEq[i] == null || researchEq[i].Length > 0 && (Tables.ResearchOf(researchEq[i]) == null || researchEq.IndexOf(researchEq[i]) < i)) researchEq[i] = "";
            riftShards = Math.Max(0, riftShards); relicPity = Math.Max(0, relicPity);
            int nl = Math.Max(Tables.Relics.Count, relicLv.Count);
            while (relicLv.Count < nl) relicLv.Add(0);
            while (relicPieces.Count < nl) relicPieces.Add(0);
            for (int i = 0; i < nl; i++) { relicLv[i] = Mathf.Clamp(relicLv[i], 0, Tables.RelicMaxLv); relicPieces[i] = Math.Max(0, relicPieces[i]); }
            while (relicSlots.Count < RelicSlotCount) relicSlots.Add(-1);
            if (relicSlots.Count > RelicSlotCount) relicSlots.RemoveRange(RelicSlotCount, relicSlots.Count - RelicSlotCount);
            for (int i = 0; i < relicSlots.Count; i++)
            {
                int k = relicSlots[i];
                if (k < 0 || k >= relicLv.Count || relicLv[k] <= 0 || relicSlots.IndexOf(k) < i) relicSlots[i] = -1;   // 없는 유물 · 같은 유물 두 칸 = 빈칸
            }
        }

        /// <summary>11-13 산 총알 넣기: 빈 장착 칸(분대에 동료 하나 늘어남) → 빈 인벤토리 칸 → 둘 다 없으면 기다림.
        /// 결제는 이미 끝났으니 넣을 곳이 없어도 잃지 않게 pendingBullets 에 둠 (GameManager.Notify · 켤 때 DeliverPending).
        /// 돌려주는 값: 0 = 장착 · 1 = 인벤토리 · 2 = 기다림</summary>
        public int PutBullet(int code)
        {
            int sl = slots.IndexOf(-1);   // 장착 칸은 늘 앞으로 당겨져 있음 (Fix · CompactSlots)
            if (sl >= 0) { slots[sl] = code; return 0; }
            int iv = inv.IndexOf(-1);
            if (iv >= 0) { inv[iv] = code; return 1; }
            pendingBullets.Add(code);
            return 2;
        }

        /// <summary>기다리는 총알을 인벤토리 빈 칸에 넣음 (넣은 게 있으면 true)</summary>
        public bool DeliverPending()
        {
            bool any = false;
            while (pendingBullets != null && pendingBullets.Count > 0)
            {
                int iv = inv.IndexOf(-1);
                if (iv < 0) break;
                inv[iv] = pendingBullets[0];
                pendingBullets.RemoveAt(0);
                any = true;
            }
            return any;
        }

        static float lastFlush = -999f;
        static bool flushSoon;

        /// <summary>11-12 다이아를 쓰거나 받은 직후: 메모리에 바로 저장하고, 저장소 쓰기는 다음 자동 저장(5초 안) 때 —
        /// 뽑기를 연달아 눌러도 저장소를 매번 쓰지 않으면서, 앱이 갑자기 죽어도 잃는 건 몇 초</summary>
        public void SaveSoon() { flushSoon = true; Save(false); }

        /// <summary>flush = 폰 저장소에 바로 씀. 11-08: 5초마다 하는 자동 저장은 flush=false — 저장소 쓰기는 30초마다만
        /// (앱을 나가거나 끌 때 · 보상·구매 같은 저장은 그대로 바로 씀)</summary>
        public void Save(bool flush = true)
        {
            // 11-07: 마지막으로 본 시각은 앞으로만 — 폰 시간을 뒤로 돌렸다 되돌리면 오래 비운 것처럼 계산돼 방치 8시간을 계속 받았음
            lastSeen = Math.Max(lastSeen, Now);
            savedAt = Now;
            ver = Math.Max(ver, Version);
            string json = ToJson();
            PlayerPrefs.SetString(Key, json);
            float t = Time.realtimeSinceStartup;
            if (t - lastBak >= 60f || t < lastBak) { PlayerPrefs.SetString(BakKey, json); lastBak = t; }
            if (flush || t - lastFlush >= (flushSoon ? 2f : 30f) || t < lastFlush) { PlayerPrefs.Save(); lastFlush = t; flushSoon = false; }
            Dirty = true;
        }

        /// <summary>시험용: 다음 Cur 때 PlayerPrefs 에서 다시 읽음 (예비 세이브 시험)</summary>
        public static void ReloadForTest() { cur = null; LoadedFromBackup = false; }

        public static void ResetAll()
        {
            PlayerPrefs.DeleteKey(Key);
            PlayerPrefs.DeleteKey(BakKey);
            PlayerPrefs.DeleteKey(BrokenKey);
            Dots.ResetAll();   // 12-01 본 빨간 점 기록도
            PlayerPrefs.Save();
            cur = null;
            lastBak = -999f;
            LoadedFromBackup = false;
        }

        public static long Now => DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        public static double NowD => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() / 1000.0;

        /// <summary>오늘 날짜 yyyyMMdd (기기 시간, 어느 나라 설정이든 같은 모양)</summary>
        public static string Today
        {
            get
            {
                // 11-08: 날짜가 바뀔 때만 글자를 만듦 (화면이 0.1초마다 물어봄)
                var n = DateTime.Now;
                int k = n.Year * 10000 + n.Month * 100 + n.Day;
                if (k != todayKey) { todayKey = k; todayStr = n.ToString("yyyyMMdd", System.Globalization.CultureInfo.InvariantCulture); }
                return todayStr;
            }
        }
        static int todayKey = -1;
        static string todayStr;
        /// <summary>a 가 b 보다 뒤의 날짜인지 (yyyyMMdd 글자 비교, b 가 비었으면 true)</summary>
        public static bool IsLaterDay(string a, string b) => string.CompareOrdinal(a, b ?? "") > 0;

        /// <summary>하루가 바뀌었으면 던전 티켓·광고 다이아 횟수를 채운다 (기기 시간 기준).
        /// 11-07: 마지막으로 채운 날보다 뒤의 날짜일 때만 — 날짜를 앞뒤로 바꿔 다시 채우는 것을 막음</summary>
        public void RefreshDaily()
        {
            string today = Today;
            if (IsLaterDay(today, friendDay))
            {
                friendDay = today;
                friendAdUsed = 0; adBulletUsed = 0;
                friendTickets = Math.Max(friendTickets, Tables.Ci("FriendDgn_Tickets"));
            }
            if (IsLaterDay(today, riftDay))
            {
                // 11-20 2차 업데이트: 차원 균열 입장 · 광고 유물 소환 (업데이트한 날에도 바로 채워지게 따로)
                riftDay = today;
                riftAdUsed = 0; shardAdUsed = 0;
                riftTickets = Math.Max(riftTickets, Tables.Ci("Rift_Tickets"));
            }
            if (IsLaterDay(today, survivalDay))
            {
                survivalDay = today;   // 12-01 생존의 던전: 하루 무료 Surv_Tickets + 광고 Surv_Ad_Daily
                survivalAdUsed = 0;
                survivalTickets = Math.Max(survivalTickets, Tables.Ci("Surv_Tickets"));
            }
            if (!IsLaterDay(today, ticketDay)) return;
            ticketDay = today;
            adGemUsed = 0;
            mineTickets = Math.Max(mineTickets, Tables.Ci("MineTickets"));
            bossTickets = Math.Max(bossTickets, Tables.Ci("BossRaidTickets"));
        }

        /// <summary>11-07: 폰 시간이 뒤로 고쳐졌을 때 광고 버프의 남은 시간·다시 보기 대기가 표의 최대보다 길면 최대로 줄임
        /// (하루 앞서 있던 시계가 바로잡히면 "86400초 뒤에 다시"가 떴음)</summary>
        public void ClampTimers()
        {
            double now = NowD;
            var a = Tables.Buff("buff_atk"); var g = Tables.Buff("buff_gold");
            if (a.maxStack > 0) buffAtkEnd = Math.Min(buffAtkEnd, now + a.maxStack);
            if (g.maxStack > 0) buffGoldEnd = Math.Min(buffGoldEnd, now + g.maxStack);
            buffAtkCool = Math.Min(buffAtkCool, now + Math.Max(0, a.cooldown));
            buffGoldCool = Math.Min(buffGoldCool, now + Math.Max(0, g.cooldown));
        }

        public int Chapter => stage / 5 + 1;
        public int Sub => stage % 5 + 1;
        public static string StageName(int idx) => $"{idx / 5 + 1}-{idx % 5 + 1}";
    }
}

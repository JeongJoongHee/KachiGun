using System;
using System.Collections.Generic;
using UnityEngine;
#if UNITY_ANDROID && !UNITY_EDITOR
using System.Linq;
using UnityEngine.Purchasing;
using UnityEngine.Purchasing.Security;
#endif

namespace KachiGun
{
    /// <summary>
    /// 인앱 결제 (10-30, 불도깨비 키우기 결제 코드를 가져옴 — Unity In-App Purchasing 5.4.4 · 구글 결제 라이브러리).
    /// 상품 = Shop 표 Price_Type KRW 줄 5개. 상품 ID = Product_Id 칸 그대로 (Play Console 인앱 상품 ID 와 똑같아야 함).
    ///  - 영구(한 번 사면 계속): Reward 칸 NoAllAds (remove_all_ads) · AutoUpgrade (auto_upgrade)
    ///  - 소모(살 때마다 다이아): gem_pack_small · gem_pack_mid · gem_pack_large (Bonus_Gems 칸)
    ///  - 1회 한정 총알(11-13): Reward 칸 Bullet:총알 코드 (starter_ss_missile = Bullet:55 SS 미사일탄 · 990원) — 구글엔 영구 상품,
    ///    빈 장착 칸 → 인벤토리 → 둘 다 차 있으면 빈 칸이 생길 때까지 기다림 (SaveData.PutBullet). 다시 설치해 되살리면 총알을 다시 줌
    ///  - 11-17 다이아 폭탄(소모): gem_bomb_s · gem_bomb_m · gem_bomb_l (Category Gem_Bomb) — 상품마다 한 달 Gem_Bomb_Limit 번, 매월 1일 갱신
    ///
    ///  [구매] → 구글 결제창 → OnPurchasePending → 앱 안에서 구글 서명 확인 (CrossPlatformValidator, 라이선스 키)
    ///  → 지급(Grant) · 세이브 → 구글에 "지급 끝"(ConfirmPurchase).
    ///  - 결제 직후 앱이 꺼지면 다음 실행 때 지난 결제를 가져와 같은 흐름으로 지급 (구글은 "지급 끝"을 못 받은 결제를 3일 뒤 환불)
    ///  - 같은 주문을 두 번 주지 않게 SaveData.iapOrders 에 주문 번호
    ///  - 영구 상품은 앱을 지웠다 다시 깔아도 구글의 구매 기록으로 되살림 (세이브가 폰 안에만 있어서)
    ///
    /// 켜지는 조건: 안드로이드 기기 + 라이선스 키(GooglePlayTangle — 메뉴 카치건 > 결제 라이선스 키 넣기) + 스토어에 상품이 있음.
    /// 10-30 지금은 키를 안 넣음 → 폰에선 결제가 꺼져 있고 원화 상품·자동강화 버튼이 숨음.
    /// 새 개발자 계정(kachigoogoo)으로 앱을 옮긴 뒤 그 계정의 라이선스 키를 넣고 상품을 만들면 켜짐.
    /// 에디터는 가짜 결제(확인 창 → 바로 지급).
    /// </summary>
    public static class Iap
    {
        /// <summary>상품 정보를 받았거나 지급했을 때 — 상점 창·HUD 가 다시 그림</summary>
        public static event Action Changed;

        static SaveData S => SaveData.Cur;

        public static bool IsCash(ShopRow r) => r != null && r.priceType == "KRW" && !string.IsNullOrEmpty(r.id);
        /// <summary>한 번 사면 계속 (광고 제거 · 자동강화) · 1회 한정 총알</summary>
        public static bool Permanent(ShopRow r) => r != null && (r.reward == "NoAllAds" || r.reward == "AutoUpgrade" || BulletOf(r) >= 0 || ResSlotOf(r) > 0);
        public static bool Owned(ShopRow r) => r != null && (r.reward == "NoAllAds" ? S.noAds : r.reward == "AutoUpgrade" ? S.autoUpgrade : (BulletOf(r) >= 0 || ResSlotOf(r) > 0) && S.iapOnce.Contains(r.id));

        // ---------- 11-20 2차 수정: 연구 슬롯(영구 · 2→5번째 차례로) · SSS 랜덤 총알(계정당 Sss_Bullet_Limit 번) ----------
        /// <summary>연구 슬롯 상품이면 몇 번째 칸인지 (Reward "ResSlot:2") · 아니면 0</summary>
        public static int ResSlotOf(ShopRow r) => r != null && r.reward != null && r.reward.StartsWith("ResSlot:") && int.TryParse(r.reward.Substring(8), out int k) ? k : 0;
        /// <summary>다음에 살 수 있는 연구 슬롯 번호 (다 샀으면 0)</summary>
        public static int NextResSlot { get { int k = Tactics.ResearchSlotsOpen + 1; return k <= SaveData.ResearchSlotCount ? k : 0; } }
        /// <summary>랜덤 총알 상품의 등급 (Reward "BulletRand:6") · 아니면 -1</summary>
        public static int RandGradeOf(ShopRow r) => r != null && r.reward != null && r.reward.StartsWith("BulletRand:") && int.TryParse(r.reward.Substring(11), out int g) ? g : -1;
        static string BuyKey(ShopRow r) => "buy:" + r.id;
        /// <summary>랜덤 총알 상품을 더 살 수 있는 횟수</summary>
        public static int RandLeft(ShopRow r) { int n = 0; foreach (var x in S.iapOnce) if (x == BuyKey(r)) n++; return Math.Max(0, Tables.Ci("Sss_Bullet_Limit") - n); }
        /// <summary>1회 한정 총알 상품의 총알 코드 (Reward 칸 "Bullet:55") · 아니면 -1</summary>
        public static int BulletOf(ShopRow r) =>
            r != null && r.reward != null && r.reward.StartsWith("Bullet:") && int.TryParse(r.reward.Substring(7), out int c) && Tables.Weapon(c) != null ? c : -1;
        static ShopRow Row(string id) => Tables.Shop.Find(x => x.id == id && IsCash(x));

        /// <summary>11-14 사용자 "다이아는 최초 구매 시 1번 2배 지급": 다이아 상품(Category Gem_Shop)을 상품마다 처음 살 때 1번만
        /// 다이아 x Global_Config Gem_First_Mul (2). 받은 기록 = SaveData.iapOnce 의 "first2x:상품 ID" (클라우드로 계정 단위 · 다시 설치해도 남음)</summary>
        public static double FirstMul => Math.Max(1, Tables.C("Gem_First_Mul", 2));
        static string FirstKey(ShopRow r) => "first2x:" + r.id;
        /// <summary>다음 구매가 첫 구매 2배인지 (상점 딱지 · 지급)</summary>
        public static bool FirstBonus(ShopRow r) => r != null && r.category == "Gem_Shop" && r.bonusGems > 0 && FirstMul > 1 && !S.iapOnce.Contains(FirstKey(r));
        /// <summary>상품 설명 (상점 줄 · 구매 확인 창 같은 글): 11-14 첫 구매 2배가 남았으면 "첫 구매 2배! 다이아 500 → 1,000", 받은 뒤엔 표의 설명 그대로
        /// · 11-17 다이아 폭탄은 "다이아 8,000 · 평소의 2.1배 · 이번 달 3번 남음"</summary>
        public static string Desc(ShopRow r) => IsBomb(r)
            ? (BombLeft(r) > 0
                ? L.F("다이아 {0} · 평소의 {1}배 · 이번 달 {2}번 남음", ShopPopup.GemN(r.bonusGems), BombMulText(r), BombLeft(r))
                : L.T("이번 달 구매 끝 · 매월 1일에 다시 열려요"))
            : FirstBonus(r)
            ? L.F("첫 구매 {0}배! 다이아 {1} → {2}", FirstMul.ToString("0.#"), ShopPopup.GemN(r.bonusGems), ShopPopup.GemN(r.bonusGems * FirstMul))
            : L.T(r.desc);

        // ---------- 11-17 다이아 폭탄 (Category Gem_Bomb · 다이아_폭탄_추천.html) ----------
        // 사용자 "월 3회 다이아 폭탄" + 의견 "월초 1일에 매번 갱신" → 상품마다 한 달에 Gem_Bomb_Limit(3)번, 매월 1일 0시(한국 시간)에 다시 3번.
        // 산 기록 = SaveData.iapOnce 의 "bomb:202611:gem_bomb_m" (산 횟수만큼 줄 · 세이브 판 번호 그대로 · 지난달 줄은 살 때 지움)
        public static bool IsBomb(ShopRow r) => r != null && r.category == "Gem_Bomb";
        public static int BombLimit => Math.Max(0, (int)Math.Round(Tables.C("Gem_Bomb_Limit", 3)));
        /// <summary>한국 시간 기준 달 "202611" (폰 시계)</summary>
        public static string BombMonth(long unix) => DateTimeOffset.FromUnixTimeSeconds(unix).ToOffset(TimeSpan.FromHours(9)).ToString("yyyyMM");
        static string BombKey(ShopRow r) => "bomb:" + BombMonth(SaveData.Now) + ":" + r.id;
        /// <summary>이번 달 더 살 수 있는 횟수</summary>
        public static int BombLeft(ShopRow r)
        {
            if (!IsBomb(r)) return 0;
            string k = BombKey(r);
            int n = 0;
            foreach (var x in S.iapOnce) if (x == k) n++;
            return Math.Max(0, BombLimit - n);
        }
        /// <summary>1원당 다이아가 평소 제일 좋은 다이아 상품(Gem_Shop · 첫 구매 2배 빼고)의 몇 배인지</summary>
        public static double BombMul(ShopRow r)
        {
            double best = 0;
            foreach (var x in Tables.Shop)
                if (x.category == "Gem_Shop" && x.bonusGems > 0 && IsCash(x)) best = Math.Max(best, x.bonusGems / Math.Max(1, GameManager.Digits(x.priceValue)));
            return best > 0 ? r.bonusGems / Math.Max(1, GameManager.Digits(r.priceValue)) / best : 1;
        }
        public static string BombMulText(ShopRow r) => (Math.Floor(BombMul(r) * 10 + 1e-9) / 10).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture);
        /// <summary>홈 화면 폭탄 아이콘: 팔 수 있고 이번 달 횟수가 남은 폭탄이 하나라도 있는지</summary>
        public static bool AnyBombOnSale()
        {
            if (BombLimit <= 0) return false;
            foreach (var x in Tables.Shop) if (IsBomb(x) && CanSell(x) && BombLeft(x) > 0) return true;
            return false;
        }
        /// <summary>구매 확인 창 글 (에디터 가짜 결제 — 폰은 [구매]를 누르면 바로 구글 결제창)</summary>
        public static string ConfirmText(ShopRow r) => $"<size=46>{L.T(r.name)}</size>\n\n{Desc(r)}\n\n" + L.F("[테스트] 가짜 결제 {0} — 살까요?", PriceText(r));

        /// <summary>상점 버튼 글자: 스토어 가격(받았으면) → 표의 원화</summary>
        public static string PriceText(ShopRow r) => StorePrice(r.id) ?? ShopPopup.KrwText(r.priceValue);

        /// <summary>상품을 받는 처리 (에디터 가짜 결제 · 폰 결제 · 되살리기 공통). 영구 상품을 이미 가졌으면 아무것도 안 함.
        /// restore = 구글 구매 기록으로 되살리는 중 (11-12: 처음 살 때 주는 보너스 다이아는 다시 주지 않음 — 자동강화 500)</summary>
        public static void Grant(ShopRow r, bool quiet = false, bool restore = false)
        {
            if (r == null) return;
            if (Permanent(r) && Owned(r)) return;
            if (r.reward == "NoAllAds") S.noAds = true;
            else if (r.reward == "AutoUpgrade") { S.autoUpgrade = true; S.autoOn = true; }
            int bullet = BulletOf(r), put = -1;
            if (ResSlotOf(r) > 0) S.iapOnce.Add(r.id);   // 11-20 연구 슬롯 (Tactics.ResearchSlotsOpen 이 셈)
            int rg = RandGradeOf(r);
            if (rg >= 0)
            {
                // 11-20 SSS 랜덤 총알: 종류는 뽑기·합성과 같은 비중 · 산 횟수 기록 (계정 단위 한도)
                S.iapOnce.Add(BuyKey(r));
                bullet = Tables.Code(rg, Tables.RandomType(rg));
                S.weaponUnlocked = true;
                put = S.PutBullet(bullet);
                if (put == 0) Squad.I?.Rebuild();
            }
            else
            if (bullet >= 0)
            {
                // 11-13 1회 한정 총알: 되살릴 때(다시 설치)도 총알은 줌 — 산 물건 자체라서 (보너스 다이아와 다름)
                S.iapOnce.Add(r.id);
                S.weaponUnlocked = true;   // 총알 메뉴가 아직 잠겨 있어도 산 총알을 볼 수 있게
                put = S.PutBullet(bullet);
                if (put == 0) Squad.I?.Rebuild();
            }
            double bonus = restore ? 0 : r.bonusGems;
            bool first = bonus > 0 && FirstBonus(r);
            if (first) { bonus *= FirstMul; S.iapOnce.Add(FirstKey(r)); }   // 11-14 첫 구매 2배 (상품마다 1번만)
            if (IsBomb(r) && !restore)
            {
                // 11-17 다이아 폭탄: 이번 달 산 횟수 한 줄 더 · 지난달 줄은 지움 (한도가 넘은 결제가 들어와도 돈을 냈으니 지급은 함)
                string month = "bomb:" + BombMonth(SaveData.Now) + ":";
                S.iapOnce.RemoveAll(x => x.StartsWith("bomb:") && !x.StartsWith(month));
                S.iapOnce.Add(BombKey(r));
            }
            if (bonus > 0) S.gems += bonus;
            S.Save();
            Debug.Log($"[Iap] {(restore ? "되살림" : "지급")} {r.id} ({r.reward}, 다이아 +{bonus}{(first ? " 첫 구매 x" + FirstMul : "")}{(put >= 0 ? $", 총알 {bullet} → {(put == 0 ? "장착" : put == 1 ? "인벤토리" : "기다림")}" : "")})");
            if (!quiet)
            {
                AudioManager.Play(AudioManager.Sfx.Coin);
                if (bonus > 0) HUD.I?.Bump(true);
                string msg = rg >= 0 ? L.F("{0} 획득!", Tables.WeaponName(bullet)) : L.F("{0} 구매 완료!", L.T(r.name));
                string sub = put == 0 ? "빈 칸에 바로 장착했습니다" : put == 1 ? "총알 인벤토리에 넣었습니다" : put == 2 ? "인벤토리가 가득 차 있어 빈 칸이 생기면 들어갑니다" : null;
                if (sub == null && first) msg += "\n<size=30>" + L.F("첫 구매 {0}배! 다이아 +{1}", FirstMul.ToString("0.#"), ShopPopup.GemN(bonus)) + "</size>";   // 11-14
                if (sub != null) msg += "\n<size=30>" + L.T(sub) + "</size>";   // 알림 판(800x100)에 두 줄이 들어가게 둘째 줄은 작게
                HUD.I?.Toast(msg);
            }
            GameManager.I?.Notify();
            Changed?.Invoke();
        }

        /// <summary>상점·HUD 의 [구매]</summary>
        public static void Buy(string id)
        {
            var r = Row(id);
            if (r == null) { HUD.I?.Toast(L.T("결제는 준비 중입니다")); return; }
            if (Permanent(r) && Owned(r)) { HUD.I?.Toast(L.T(BulletOf(r) >= 0 ? "이미 구매한 상품입니다 (1회 한정)" : "이미 가지고 있습니다")); return; }
            if (IsBomb(r) && BombLeft(r) <= 0) { HUD.I?.Toast(L.T("이번 달 구매 끝 · 매월 1일에 다시 열려요")); return; }   // 11-17
            if (RandGradeOf(r) >= 0 && RandLeft(r) <= 0) { HUD.I?.Toast(L.T("구매 한도를 다 채웠습니다")); return; }   // 11-20
            if (ResSlotOf(r) > 0 && ResSlotOf(r) != NextResSlot) { HUD.I?.Toast(L.T("앞 연구 슬롯을 먼저 구매하세요")); return; }
#if UNITY_ANDROID && !UNITY_EDITOR
            switch (Purchase(r))
            {
                case 0: break;   // 결제창 열림
                case 1: HUD.I?.Toast(L.T("스토어에 연결하는 중입니다. 잠시 뒤 다시 눌러 주세요")); break;
                default: HUD.I?.Toast(L.T("결제는 준비 중입니다")); break;
            }
#else
            if (Application.isBatchMode) { Grant(r); return; }   // 자동 시험
            ConfirmPopup.Ask(ConfirmText(r), () => Grant(r), "구매");   // 11-14 첫 구매면 "첫 구매 2배!" 글 (Desc)
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        static StoreController store;
        static CrossPlatformValidator validator;
        static bool connecting, connected;
        static readonly Dictionary<string, Product> products = new();
        const int KeepOrders = 100;

        /// <summary>라이선스 키가 들어 있는지 (없으면 결제를 아예 안 켬 — 영수증 서명을 확인할 수 없으니까)</summary>
        public static bool Configured => GooglePlayTangle.IsPopulated;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot() => Connect();

        static List<ProductDefinition> Definitions()
        {
            Tables.Load();
            return Tables.Shop.Where(IsCash).GroupBy(r => r.id).Select(g => g.First())
                .Select(r => new ProductDefinition(r.id, Permanent(r) ? ProductType.NonConsumable : ProductType.Consumable)).ToList();
        }

        static async void Connect()
        {
            if (connecting || connected) return;
            if (!Configured) { Debug.Log("[Iap] 라이선스 키 없음 → 결제 꺼짐 (카치건 > 결제 라이선스 키 넣기)"); return; }
            if (Definitions().Count == 0) { Debug.Log("[Iap] 원화 상품 없음 → 결제 꺼짐"); return; }
            connecting = true;
            MainThread.Get();
            try
            {
                if (validator == null) validator = new CrossPlatformValidator(GooglePlayTangle.Data(), Application.identifier);
                if (store == null)
                {
                    store = UnityIAPServices.StoreController();
                    store.OnStoreConnected += OnConnected;
                    store.OnStoreDisconnected += d => { connected = false; connecting = false; Debug.LogWarning("[Iap] 스토어 연결 끊김: " + d.message); };
                    store.OnProductsFetched += OnProducts;
                    store.OnProductsFetchFailed += f => Debug.LogWarning($"[Iap] 상품 정보 실패 {f.FailedFetchProducts.Count}개: {f.FailureReason}");
                    store.OnPurchasesFetched += OnPurchasesFetched;
                    store.OnPurchasesFetchFailed += f => Debug.LogWarning("[Iap] 지난 결제 가져오기 실패: " + f.message);
                    store.OnPurchasePending += GrantOrder;
                    store.OnPurchaseConfirmed += OnConfirmed;
                    store.OnPurchaseFailed += OnFailed;
                    store.OnPurchaseDeferred += _ => HUD.I?.Toast(L.T("결제 승인을 기다리는 중입니다"));
                }
                await store.Connect();
            }
            catch (Exception e)
            {
                connecting = false;
                Debug.LogWarning("[Iap] 연결 실패: " + e.Message);
            }
        }

        static void OnConnected()
        {
            connected = true;
            connecting = false;
            Debug.Log("[Iap] 스토어 연결됨");
            store.FetchProducts(Definitions());
        }

        static void OnProducts(List<Product> list)
        {
            foreach (var p in list)
                if (p != null && p.availableToPurchase) products[p.definition.id] = p;
            Debug.Log($"[Iap] 상품 {products.Count}개: " + string.Join(", ", products.Keys));
            Changed?.Invoke();
            store.FetchPurchases();   // 못 준 결제 → OnPurchasePending · 이미 산 영구 상품 → OnPurchasesFetched
        }

        /// <summary>상점에 이 원화 상품을 보일지: 스토어에서 상품 정보를 받았을 때만 (Play Console 에 상품을 만들면 저절로 보임)</summary>
        public static bool CanSell(ShopRow r) => Configured && IsCash(r) && products.ContainsKey(r.id);

        public static string StorePrice(string id)
        {
            if (string.IsNullOrEmpty(id) || !products.TryGetValue(id, out var p)) return null;
            var s = p.metadata?.localizedPriceString;
            return string.IsNullOrEmpty(s) ? null : s;
        }

        /// <returns>0 = 결제창 열림 · 1 = 연결 중 · 2 = 쓸 수 없음</returns>
        static int Purchase(ShopRow r)
        {
            if (!Configured) return 2;
            if (!connected || !products.TryGetValue(r.id, out var product)) { Connect(); return 1; }
            store.PurchaseProduct(product);
            return 0;
        }

        static string ProductIdOf(Order order) => order?.CartOrdered?.Items()?.FirstOrDefault()?.Product?.definition?.id ?? "";

        static bool AlreadyGranted(string tx) => !string.IsNullOrEmpty(tx) && S.iapOrders.Contains(tx);

        static void RememberOrder(string tx)
        {
            if (string.IsNullOrEmpty(tx)) return;
            S.iapOrders.Add(tx);
            while (S.iapOrders.Count > KeepOrders) S.iapOrders.RemoveAt(0);
        }

        static void GrantOrder(PendingOrder order)
        {
            string id = ProductIdOf(order);
            string tx = order.Info?.TransactionID ?? "";
            var row = Row(id);
            if (row == null)
            {
                Debug.LogWarning($"[Iap] 표에 없는 상품 '{id}' — 지급 안 함 (Shop 표 Product_Id 확인)");
                return;   // 표를 고친 다음 실행 때 다시 들어옴
            }
            if (AlreadyGranted(tx)) { store.ConfirmPurchase(order); return; }   // 지급은 끝났는데 "지급 끝"만 못 보낸 경우
            if (!ReceiptValid(order.Info?.Receipt, id)) { HUD.I?.Toast(L.T("결제를 확인하지 못했습니다")); return; }
            RememberOrder(tx);
            Grant(row);   // 안에서 세이브
            store.ConfirmPurchase(order);
        }

        /// <summary>이미 산 영구 상품 되살리기 (다시 설치·세이브 초기화 뒤)</summary>
        static void OnPurchasesFetched(Orders orders)
        {
            if (orders?.ConfirmedOrders == null) return;
            foreach (var o in orders.ConfirmedOrders)
            {
                var row = Row(ProductIdOf(o));
                if (row == null || !Permanent(row) || Owned(row)) continue;
                if (!ReceiptValid(o.Info?.Receipt, row.id)) continue;
                Debug.Log("[Iap] 되살림 " + row.id);
                Grant(row, true, true);
                HUD.I?.Toast(L.F("{0} 구매 기록을 되살렸습니다", L.T(row.name)));
            }
        }

        static bool ReceiptValid(string receipt, string productId)
        {
            try
            {
                foreach (var r in validator.Validate(receipt))
                    if (r.productID == productId) return true;
                Debug.LogWarning($"[Iap] 영수증에 '{productId}' 없음");
                return false;
            }
            catch (IAPSecurityException e) { Debug.LogWarning("[Iap] 영수증 서명 불일치: " + e.Message); return false; }
            catch (Exception e) { Debug.LogWarning("[Iap] 영수증 확인 실패: " + e.Message); return false; }
        }

        static void OnConfirmed(Order order)
        {
            if (order is FailedOrder f) Debug.LogWarning($"[Iap] '지급 끝' 알림 실패 {ProductIdOf(order)}: {f.FailureReason} {f.Details}");
        }

        static void OnFailed(FailedOrder f)
        {
            Debug.Log($"[Iap] 결제 실패 {ProductIdOf(f)}: {f.FailureReason} {f.Details}");
            switch (f.FailureReason)
            {
                case PurchaseFailureReason.UserCancelled: HUD.I?.Toast(L.T("결제를 취소했습니다")); break;
                case PurchaseFailureReason.ExistingPurchasePending: HUD.I?.Toast(L.T("앞의 결제를 처리하는 중입니다")); break;
                default: HUD.I?.Toast(L.T("결제하지 못했습니다")); break;
            }
        }
#else
        // 에디터·다른 플랫폼: 스토어 없음. 에디터는 가짜 결제로 살 수 있게 늘 보임
        public static bool Configured => false;
        /// <summary>시험용: 에디터에서 "결제가 꺼진 휴대폰"처럼 원화 상품을 숨김</summary>
        public static bool SimulateNoStore;
        public static bool CanSell(ShopRow r) => Application.isEditor && !SimulateNoStore && IsCash(r);
        public static string StorePrice(string id) => null;
#endif
    }
}

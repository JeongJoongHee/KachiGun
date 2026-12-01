using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace KachiGun
{
    /// <summary>스킨 (기획서 7.1): 사면 바로 입고, 가진 스킨의 능력치는 입지 않아도 전부 합산</summary>
    public class SkinPopup : Popup
    {
        protected override string[] DotKeys => new[] { "collection" };   // 12-01
        protected override Vector2 Size => new(1010, 1660);
        protected override string Title => CollectionTabs.Title;   // 11-05 아래 탭 이름 스킨 → 코스튬 · 11-18 코스튬·보급품·카피친구 = 컬렉션 (탭)
        CollectionTabs tabs;
        Text total;
        RectTransform skinInner;
        readonly List<(SkinRow row, Image bg, Image pic, Text name, Text price)> cells = new();

        protected override void Build()
        {
            tabs = CollectionTabs.Build(content, 0, this);
            var tb = UIKit.Row(content, "Total", true);
            tb.rectTransform.Place(0.5f, 1, new Vector2(0, -10 - CollectionTabs.Off), new Vector2(890, 110), new Vector2(0.5f, 1));
            total = UIKit.Label(tb.transform, "", 32, Color.white, TextAnchor.MiddleCenter, 2);
            total.rectTransform.Fill(10, 6, 10, 6);

            var scroll = MakeScroll(content, new Vector2(0, -135 - CollectionTabs.Off), new Vector2(900, 1300 - CollectionTabs.Off), out var inner);
            skinInner = inner;
            int cols = 4; float cw = 212, ch = 300;
            int n = Tables.Skins.Count;
            inner.sizeDelta = new Vector2(0, Mathf.CeilToInt(n / (float)cols) * (ch + 12) + 10);
            for (int i = 0; i < n; i++)
            {
                var r = Tables.Skins[i];
                int x = i % cols, y = i / cols;
                var bg = UIKit.Row(inner, "Skin" + r.id);
                bg.rectTransform.Place(0.5f, 1, new Vector2(-(cols - 1) * (cw + 10) / 2 + x * (cw + 10), -10 - y * (ch + 12)), new Vector2(cw, ch), new Vector2(0.5f, 1));
                // 11-04: 전투와 같은 그림(칸 4 = 뼈대 그림) + 총 — 칸 0 만 쓰면 총을 지운 자리가 배에 얼룩으로 보였음
                int art = Art.ArtSkin(r.id);
                var pic = UIKit.Img(bg.transform, Art.Char(art)[4], new Vector2(200, 200), "Pic");
                pic.rectTransform.Place(0.5f, 1, new Vector2(0, 0), new Vector2(200, 200), new Vector2(0.5f, 1));
                pic.raycastTarget = false;
                AddGun(pic.rectTransform, art, 200f);
                if (!Art.HasSkinArt(r.id))
                {
                    var wip = UIKit.Label(bg.transform, L.T("그림 준비 중"), 22, UIKit.Cream, TextAnchor.MiddleCenter, 2);
                    wip.rectTransform.Place(0.5f, 1, new Vector2(0, -24), new Vector2(cw, 30), new Vector2(0.5f, 0.5f));
                }
                var nm = UIKit.Fit(UIKit.Label(bg.transform, L.T(r.name), 26, Color.white, TextAnchor.MiddleCenter, 2), 16);
                nm.rectTransform.Place(0.5f, 0, new Vector2(0, 74), new Vector2(cw, 34), new Vector2(0.5f, 0.5f));
                var pr = UIKit.Label(bg.transform, "", 28, UIKit.Sky, TextAnchor.MiddleCenter, 2);
                pr.rectTransform.Place(0.5f, 0, new Vector2(0, 32), new Vector2(cw, 34), new Vector2(0.5f, 0.5f));
                var b = bg.gameObject.AddComponent<Button>();
                b.transition = Selectable.Transition.None;
                int id = r.id;
                b.onClick.AddListener(() => Tap(id));
                cells.Add((r, bg, pic, nm, pr));
            }
        }

        /// <summary>캐릭터 칸 그림(size x size) 위에 그 스킨의 총을 전투 때 자리(칸 4)에 붙임</summary>
        public static void AddGun(RectTransform pic, int skin, float size)
        {
            float k = size / Art.CharCell;
            Vector2 gp = Art.GunPos(skin)[4];                                  // 발 기준 칸 단위
            Vector2 px = new(gp.x * Art.CharPPU + Art.CharFootX, gp.y * Art.CharPPU + 8f);   // 칸 왼쪽 아래 기준 px
            var g = UIKit.Img(pic, Art.Gun(skin), new Vector2(260 * k, 130 * k), "Gun");
            g.raycastTarget = false;
            g.rectTransform.Place(0, 0, px * k, new Vector2(260 * k, 130 * k), new Vector2(90f / 260f, 1f - 55f / 130f));
        }

        void Tap(int id)
        {
            var r = Tables.Skins.Find(x => x.id == id);
            if (S.skins.Contains(id)) { Msg(GM.BuySkin(id)); Refresh(); return; }
            if (r.IsEvent) { EventPopup.ItemInfo(r.name, "이벤트 한정 코스튬", L.F("공격력 +{0}% · 공격속도 +{1}% · 금전 +{2}%", r.atk, r.spd, r.gold)); return; }   // 11-24
            // 11-12 다이아 부족 → [상점으로] · 11-15 사용자: 부족해도 코스튬 능력치(보유 효과)는 보이게
            string eff = L.F("공격력 +{0}% · 공격속도 +{1}% · 금전 +{2}%", r.atk, r.spd, r.gold);
            if (S.gems < r.price) { ShopPopup.GemShort(r.price, $"<size=46>{L.T(r.name)}</size>", eff); return; }
            ConfirmPopup.AskBox($"<size=46>{L.T(r.name)}</size>\n\n" + L.F("다이아 {0} 으로 살까요?", Comma(r.price)), L.T("보유 효과"), eff,
                () => { Msg(GM.BuySkin(id)); CollectionTabs.Open(0); }, "코스튬 구매");
        }

        public override void Refresh()
        {
            tabs?.Refresh();
            total.text = L.T("보유 효과 합계") +"\n" + L.F("공격력 +{0}% · 공격속도 +{1}% · 금전 획득량 +{2}%", Stats.SkinAtk, Stats.SkinSpd, Stats.SkinGold);
            LayoutCells();
            foreach (var c in cells)
            {
                bool own = S.skins.Contains(c.row.id), on = S.skin == c.row.id;
                bool ev = c.row.IsEvent && !own;   // 11-24 가격 대신 이벤트 획득
                c.price.text = on ? L.T("입는 중") : own ? L.T("보유") : ev ? L.T("이벤트 획득") : L.T("다이아") + " " + Comma(c.row.price);   // 11-07 46800 → 46,800
                c.price.color = on ? UIKit.Gold : own ? UIKit.Green : ev ? EventPopup.Mint : UIKit.Sky;
                c.bg.color = on ? new Color(1f, 0.86f, 0.45f) : own ? Color.white : new Color(0.78f, 0.74f, 0.7f);
                c.pic.color = own ? Color.white : new Color(0.55f, 0.55f, 0.55f);
                var gi = c.pic.transform.Find("Gun");
                if (gi) gi.GetComponent<Image>().color = c.pic.color;
            }
        }

        /// <summary>11-24 이벤트 칸은 기간 중 · 가졌을 때만 — 끝나고 안 가졌으면 예전 모양 그대로 (빈자리 없이)</summary>
        void LayoutCells()
        {
            const int cols = 4; const float cw = 212, ch = 300;
            int k = 0;
            foreach (var c in cells)
            {
                bool show = !c.row.IsEvent || GM.EventShowInCollection(S.skins.Contains(c.row.id));
                if (c.bg.gameObject.activeSelf != show) c.bg.gameObject.SetActive(show);
                if (!show) continue;
                c.bg.rectTransform.anchoredPosition = new Vector2(-(cols - 1) * (cw + 10) / 2 + k % cols * (cw + 10), -10 - k / cols * (ch + 12));
                k++;
            }
            skinInner.sizeDelta = new Vector2(0, Mathf.CeilToInt(k / (float)cols) * (ch + 12) + 10);
        }

        /// <summary>다이아 값 쉼표 표기 46800 → "46,800"</summary>
        public static string Comma(double v) => v.ToString("N0", System.Globalization.CultureInfo.InvariantCulture);

        public static ScrollRect MakeScroll(RectTransform parent, Vector2 pos, Vector2 size, out RectTransform inner)
        {
            var view = UIKit.Rect(parent, "Scroll").Place(0.5f, 1, pos, size, new Vector2(0.5f, 1));
            var img = view.gameObject.AddComponent<Image>();
            img.color = new Color(0, 0, 0, 0.01f);
            view.gameObject.AddComponent<RectMask2D>();
            var sr = view.gameObject.AddComponent<ScrollRect>();
            inner = UIKit.Rect(view, "Inner");
            inner.anchorMin = new Vector2(0, 1); inner.anchorMax = new Vector2(1, 1); inner.pivot = new Vector2(0.5f, 1);
            inner.anchoredPosition = Vector2.zero; inner.sizeDelta = new Vector2(0, size.y);
            sr.content = inner; sr.horizontal = false; sr.vertical = true; sr.movementType = ScrollRect.MovementType.Clamped;
            sr.scrollSensitivity = 40;
            return sr;
        }
    }

    /// <summary>상점 (기획서 11장) = Shop_Products 표. 광고 버프 · 광고 무료 다이아(하루 N번) · 다이아로 사는 골드 상자는 동작, 현금 결제는 [임시] "준비 중"</summary>
    public class ShopPopup : Popup
    {
        protected override string[] DotKeys => new[] { "shop" };   // 12-01
        protected override Vector2 Size => new(1000, 1600);
        protected override string Title => "상점";
        Button adGemBtn, adBulletBtn, adRelicBtn;
        ScrollRect scroll;
        // 11-17 사용자 "상점에 탭을 추가해서 상품을 배치": Shop 표 Tab(순서 번호) · Tab_Name(탭 글자) 칸 — 고른 탭의 줄만 보임
        int tab;                                          // 고른 탭 번호 (0 = 맨 앞 탭)
        readonly List<int> tabs = new();                  // 보이는 줄이 있는 탭 번호 (순서대로)
        readonly Dictionary<int, GameObject> tabDots = new();   // 탭 오른쪽 위 빨간 점 (무료 다이아 광고가 남았을 때)
        public int CurTab => tab;
        public IReadOnlyList<int> Tabs => tabs;
        float gemRowY = -1;   // 다이아를 얻는 첫 줄(다이아 상품 · 없으면 무료 다이아)의 위치 — 다이아 부족에서 열 때 여기로
        public float GemRowY => gemRowY;

        /// <summary>11-12 다이아가 모자랄 때 (코스튬 · 보급품): 필요 · 보유를 보여 주고 [상점으로] → 상점의 다이아 줄</summary>
        /// <param name="head">11-15 위에 먼저 보여 줄 글 (코스튬·보급품 이름과 보유 효과) — 있으면 "상점에서…" 줄은 빼서 창 안에 들어가게</param>
        /// <param name="effect">11-20 보유 효과 (있으면 아래 상자에)</param>
        public static void GemShort(double need, string head = null, string effect = null)
        {
            string need2 = L.F("필요 {0} · 보유 {1}", GemN(need), GemN(SaveData.Cur.gems));
            string text = string.IsNullOrEmpty(head)
                ? L.T("다이아가 부족합니다") + "\n\n" + need2 + "\n\n" + L.T("상점에서 다이아를 얻을 수 있어요.")
                : head + "\n\n<color=#c95544>" + L.T("다이아가 부족합니다") + "</color>\n" + need2;
            if (effect != null) ConfirmPopup.AskBox(text, L.T("보유 효과"), effect, OpenGems, "다이아 부족", "상점으로");
            else ConfirmPopup.Ask(text, OpenGems, "다이아 부족", "상점으로");
        }

        /// <summary>다이아 개수 1,900 (코스튬 목록 가격과 같은 모양)</summary>
        public static string GemN(double v) => System.Math.Floor(v + 1e-6).ToString("N0", System.Globalization.CultureInfo.InvariantCulture);

        /// <summary>상점을 열고 다이아 탭 · 다이아 줄이 맨 위에 보이게 스크롤 (11-17 다이아 폭탄 아이콘 · 다이아 부족 [상점으로])</summary>
        public static void OpenGems()
        {
            var p = HUD.I.Open<ShopPopup>();
            var g = Tables.Shop.Find(x => Iap.IsBomb(x) && Iap.CanSell(x) && Iap.BombLimit > 0) ?? Tables.Shop.Find(x => x.id.StartsWith("gem_pack") && Iap.CanSell(x))
                    ?? Tables.Shop.Find(x => x.id == "free_gems_ad");
            if (g != null) p.ShowTab(g.tab);
            p.ScrollToGems();
        }

        /// <summary>상점을 그 상품이 있는 탭으로 열기</summary>
        public static ShopPopup OpenFor(string id)
        {
            var p = HUD.I.Open<ShopPopup>();
            var r = Tables.Shop.Find(x => x.id == id);
            if (r != null) p.ShowTab(r.tab);
            return p;
        }

        public void ShowTab(int t)
        {
            if (t == tab && tabs.Contains(t)) return;
            tab = t;
            Rebuild();
        }

        public void ScrollToGems()
        {
            if (!scroll || gemRowY < 0) return;
            scroll.StopMovement();
            var inner = scroll.content;
            float maxY = Mathf.Max(0, inner.rect.height - ((RectTransform)scroll.transform).rect.height);
            inner.anchoredPosition = new Vector2(inner.anchoredPosition.x, Mathf.Min(gemRowY, maxY));
        }

        protected override void Build()
        {
            Iap.Changed -= Rebuild; Iap.Changed += Rebuild;
            var all = new List<(string id, string name, string desc, string price, int kind, System.Action act, int tab)>();   // kind 0 = 광고 · 1 = 다이아 · 2 = 결제 · 3 = 결제(보유 중)
            foreach (var r in Tables.Shop)
            {
                var row = r;
                System.Action act;
                string price;
                int kind;
                if (r.id == "buff_atk") { act = () => Msg(GM.Buff(true)); price = L.T("광고"); kind = 0; }
                else if (r.id == "buff_gold") { act = () => Msg(GM.Buff(false)); price = L.T("광고"); kind = 0; }
                else if (r.id == "free_gems_ad") { act = () => { Msg(GM.AdGems()); Refresh(); }; price = L.T("광고"); kind = 0; }
                else if (r.id == "free_bullets_ad") { act = () => { Msg(GM.AdBullets()); Refresh(); }; price = L.T("광고"); kind = 0; }   // 11-18 무료 총알
                else if (r.id == "free_shards_ad") { act = () => { Msg(GM.AdShards(() => Refresh())); Refresh(); }; price = L.T("광고"); kind = 0; }   // 11-20 2차 수정 무료 균열의 파편 (45-1 전엔 잠김 글)
                else if (r.priceType == "Gems")
                {
                    price = L.T("다이아") + " " + Num.F(GameManager.Digits(r.priceValue));
                    kind = 1;
                    act = () => ConfirmPopup.Ask($"<size=46>{L.T(row.name)}</size>\n\n{L.T(row.desc)}\n\n" + L.F("{0} 으로 살까요?", price), () => Msg(GM.BuyShop(row)), "구매");
                }
                else if (r.priceType == "KRW")
                {
                    // 10-30 실제 결제: 스토어 가격(받았으면) · 폰에서 결제가 꺼져 있으면 숨김 · 영구 상품을 가졌으면 "보유 중"
                    if (Iap.ResSlotOf(r) > 0 && Iap.ResSlotOf(r) != Iap.NextResSlot) continue;   // 11-20 연구 슬롯은 다음 칸 하나만
                    if (!Iap.CanSell(r) && !Iap.Owned(r)) continue;
                    if (Iap.IsBomb(r) && Iap.BombLimit <= 0) continue;   // 11-17 Gem_Bomb_Limit 0 = 폭탄 안 팖
                    bool owned = Iap.Permanent(r) && Iap.Owned(r) || Iap.IsBomb(r) && Iap.BombLeft(r) <= 0 || Iap.RandGradeOf(r) >= 0 && Iap.RandLeft(r) <= 0;   // 11-20 SSS 랜덤 총알 3번 다 삼   // 11-17 폭탄은 이번 달 횟수를 다 쓰면 회색
                    price = owned ? L.T(Iap.IsBomb(r) ? "다음 달" : Iap.BulletOf(r) >= 0 || Iap.RandGradeOf(r) >= 0 ? "구매 완료" : "보유 중") : Iap.PriceText(r);   // 11-13 1회 한정 총알은 "구매 완료"
                    kind = owned ? 3 : 2;
                    act = () => { Iap.Buy(row.id); };
                }
                else { price = r.priceType == "Ad" ? L.T("광고") : r.priceValue; kind = r.priceType == "Ad" ? 0 : 2; act = () => Iap.Buy(row.id); }
                string desc = r.priceType == "KRW" ? Iap.Desc(r) : L.T(r.desc);
                if (Iap.RandGradeOf(r) >= 0) desc = L.T(r.desc) + " · " + L.F("{0}번 남음", Iap.RandLeft(r));   // 11-20   // 11-14 첫 구매 2배: "첫 구매 2배! 다이아 500 → 1,000" (구매 확인 창과 같은 글)
                all.Add((r.id, L.T(r.name), desc, price, kind, act, r.tab));
            }
            // 11-17 탭: 보이는 줄이 있는 탭만 (결제가 꺼진 폰 = 무료 탭만) · 고른 탭이 없으면 맨 앞 탭
            tabs.Clear(); tabDots.Clear();
            foreach (var a in all) if (!tabs.Contains(a.tab)) tabs.Add(a.tab);
            tabs.Sort();
            if (!tabs.Contains(tab)) tab = tabs.Count > 0 ? tabs[0] : 0;
            var items = all.FindAll(a => a.tab == tab);
            float tw = tabs.Count > 0 ? Mathf.Min(280, 880f / tabs.Count - 12) : 280;
            for (int k = 0; k < tabs.Count; k++)
            {
                int t = tabs[k];
                bool sel = t == tab;
                var tr = Tables.Shop.Find(x => x.tab == t && !string.IsNullOrEmpty(x.tabName));
                // 나무 버튼 하나로 (ColorBtn 은 주황·갈색·베이지를 다 같은 나무 그림으로 고름 → 색으로는 구별 안 됨)
                // 고른 탭 = 원래 나무색 · 높이 96 / 나머지 = 흐리게(어둡게 덮음) · 높이 82 · 글자 반투명 — 차분한 색 (사용자: 쨍한 색 싫음)
                float th = sel ? 96 : 82;
                var tb = UIKit.ColorBtn(content, new Color(0.55f, 0.36f, 0.22f), new Vector2(tw, th), L.T(tr != null ? tr.tabName : "상품"), sel ? 40 : 36, () => ShowTab(t));
                tb.name = "Tab" + t;
                float x = (k - (tabs.Count - 1) * 0.5f) * (tw + 12);
                ((RectTransform)tb.transform).Place(0.5f, 1, new Vector2(x, sel ? -8 : -22), new Vector2(tw, th), new Vector2(0.5f, 1));
                var tl = UIKit.LabelOf(tb);
                if (!sel) { tb.GetComponent<Image>().color = new Color(0.7f, 0.66f, 0.6f); if (tl) tl.color = new Color(1, 1, 1, 0.8f); }
                if (Tables.Shop.Exists(x => x.tab == t && (x.id == "free_gems_ad" || x.id == "free_bullets_ad" || x.id == "free_shards_ad")))
                {
                    var dot = UIKit.KitImg(tb.transform, "badge", new Vector2(34, 34), "Dot");
                    dot.rectTransform.Place(1, 1, new Vector2(8, 8), new Vector2(34, 34), new Vector2(1, 1));
                    dot.raycastTarget = false;
                    tabDots[t] = dot.gameObject;
                }
            }
            scroll = SkinPopup.MakeScroll(content, new Vector2(0, -118), new Vector2(900, 1322), out var inner);
            gemRowY = -1;
            int gi = items.FindIndex(x => x.id.StartsWith("gem_pack") || x.id.StartsWith("gem_bomb"));   // 11-17 폭탄이 맨 위면 폭탄부터
            if (gi < 0) gi = items.FindIndex(x => x.id == "free_gems_ad");
            if (gi >= 0) gemRowY = gi * 170;
            float top = items.Count > 0 && Iap.IsBomb(Tables.Shop.Find(x => x.id == items[0].id)) ? 40 : 10;   // 11-17 첫 줄 리본("월 3회")이 목록 위 끝에 안 잘리게
            inner.sizeDelta = new Vector2(0, items.Count * 170 + top);
            for (int i = 0; i < items.Count; i++)
            {
                var it = items[i];
                var rb = UIKit.Row(inner, "Item" + i);
                rb.rectTransform.Place(0.5f, 1, new Vector2(0, -top - i * 170), new Vector2(880, 155), new Vector2(0.5f, 1));
                var nm = UIKit.Fit(UIKit.Label(rb.transform, it.name, 38, Color.white, TextAnchor.MiddleLeft, 3), 24);
                nm.rectTransform.Place(0, 0.5f, new Vector2(30, 26), new Vector2(560, 50), new Vector2(0, 0.5f));
                var ds = UIKit.Fit(UIKit.Label(rb.transform, it.desc, 28, UIKit.Cream, TextAnchor.MiddleLeft, 2), 18);
                ds.rectTransform.Place(0, 0.5f, new Vector2(30, -30), new Vector2(560, 40), new Vector2(0, 0.5f));
                bool gem = it.kind == 1;
                // 11-04 밤: 광고 버튼도 다른 버튼과 같은 녹색 (전엔 주황 = 나무판 색이라 줄과 섞여 보였음)
                var b = UIKit.ColorBtn(rb.transform, gem ? new Color(0.3f, 0.55f, 0.95f) : new Color(0.45f, 0.7f, 0.3f), new Vector2(220, 100), it.price, gem ? 32 : 38, it.act);
                ((RectTransform)b.transform).Place(1, 0.5f, new Vector2(-24, 0), new Vector2(220, 100), new Vector2(1, 0.5f));
                if (it.id == "free_gems_ad") adGemBtn = b;
                if (it.id == "free_bullets_ad") adBulletBtn = b;
                if (it.id == "free_shards_ad") adRelicBtn = b;
                var srow = Tables.Shop.Find(x => x.id == it.id);
                if (it.kind == 2 && Iap.FirstBonus(srow)) FirstBadge(rb.transform, b.transform);
                if (Iap.IsBomb(srow)) Badge(rb.transform, b.transform, L.F("월 {0}회", Iap.BombLimit), Iap.BombMulText(srow) + L.T("배"), "Bomb", it.kind == 3);   // 11-17
                if (it.kind == 3) UIKit.SetOn(b, false);
                int rg = Iap.RandGradeOf(srow);
                if (rg >= 0)
                {
                    // 11-24 결함 검증 의견: 랜덤 총알 상품은 종류별 확률 [확률] (이름 · 설명 칸을 줄여 가격 버튼 왼쪽에)
                    nm.rectTransform.sizeDelta = new Vector2(470, 50); ds.rectTransform.sizeDelta = new Vector2(470, 40);
                    var rate = UIKit.ColorBtn(rb.transform, new Color(0.55f, 0.36f, 0.22f), new Vector2(110, 64), L.T("확률"), 28, () => { RandBulletRatePopup.Grade = rg; H.Open<RandBulletRatePopup>(); });
                    rate.name = "RateBtn";
                    ((RectTransform)rate.transform).Place(1, 0.5f, new Vector2(-256, 0), new Vector2(110, 64), new Vector2(1, 0.5f));
                }
            }
        }

        /// <summary>11-14 첫 구매 2배 딱지: 가격 버튼 위 빨간 리본 "첫 구매 2배" + 버튼 오른쪽 위 빨간 별 "x2" (홈 화면 1회 한정 상품 딱지와 같은 그림)</summary>
        static void FirstBadge(Transform row, Transform btn) =>
            Badge(row, btn, L.F("첫 구매 {0}배", Iap.FirstMul.ToString("0.#")), "x" + Iap.FirstMul.ToString("0.#"), "First", false);

        /// <summary>리본(가격 버튼 위) + 별(버튼 오른쪽 위) 딱지 — 이름 = 앞말 + Ribbon/Burst · 11-17 다이아 폭탄 "월 3회" + "2.3배" (다 사면 흐리게)</summary>
        static void Badge(Transform row, Transform btn, string ribbon, string star, string tag, bool dim)
        {
            var tint = dim ? new Color(1, 1, 1, 0.45f) : Color.white;
            var rib = UIKit.KitImg(row, "ribbon_red", new Vector2(196, 56), tag + "Ribbon").rectTransform;
            rib.Place(1, 1, new Vector2(-134, 6), new Vector2(196, 56), new Vector2(0.5f, 0.5f));
            rib.GetComponent<Image>().raycastTarget = false;
            rib.GetComponent<Image>().color = tint;
            var rt = UIKit.Fit(UIKit.Label(rib, ribbon, 26, Color.white, TextAnchor.MiddleCenter, 3), 16);
            rt.rectTransform.Place(0.5f, 0.5f, new Vector2(0, 4), new Vector2(140, 36), new Vector2(0.5f, 0.5f));
            rt.raycastTarget = false;
            float bs = star.Length > 2 ? 88 : 76;   // 11-17 "2.3배" 처럼 긴 글자는 별을 조금 크게
            var burst = UIKit.KitImg(btn, "burst_red", new Vector2(bs, bs), tag + "Burst").rectTransform;
            burst.Place(1, 1, new Vector2(-4, -6), new Vector2(bs, bs), new Vector2(0.5f, 0.5f));
            burst.localRotation = Quaternion.Euler(0, 0, -12);
            burst.GetComponent<Image>().raycastTarget = false;
            burst.GetComponent<Image>().color = tint;
            var bx = UIKit.Fit(UIKit.Label(burst, star, star.Length > 2 ? 24 : 30, Color.white, TextAnchor.MiddleCenter, 3), 14);
            bx.rectTransform.Place(0.5f, 0.5f, new Vector2(0, 2), new Vector2(bs * 0.66f, 40), new Vector2(0.5f, 0.5f));
            bx.raycastTarget = false;
        }

        /// <summary>스토어 상품 정보를 받았거나 결제로 받았을 때 줄을 다시 만듦 (10-30)</summary>
        void Rebuild()
        {
            if (this == null) { Iap.Changed -= Rebuild; return; }
            for (int i = content.childCount - 1; i >= 0; i--) Destroy(content.GetChild(i).gameObject);
            adGemBtn = null; adBulletBtn = null; adRelicBtn = null;
            Build();
            Refresh();
        }

        void OnDestroy() => Iap.Changed -= Rebuild;

        /// <summary>광고 무료 다이아: 남은 횟수 "광고 2/3"</summary>
        public override void Refresh()
        {
            if (tabDots.ContainsKey(tab) && gameObject.activeInHierarchy) Dots.Visit("shop_free");   // 12-01 그 탭을 보고 있으면 끔
            foreach (var kv in tabDots) if (kv.Value) kv.Value.SetActive(Dots.Show("shop_free"));   // 11-17 무료 탭 빨간 점 · 11-18 무료 총알도 · 11-20 유물
            if (adBulletBtn)
            {
                int bl = GM.AdBulletsLeft;
                UIKit.LabelOf(adBulletBtn).text = $"{L.T("광고")} {bl}/{Tables.Ci("AdBullets_Daily")}";
                UIKit.SetOn(adBulletBtn, bl > 0);
            }
            if (adRelicBtn)
            {
                int rl = GM.ShardAdLeft;
                UIKit.LabelOf(adRelicBtn).text = GM.RelicOpen ? $"{L.T("광고")} {rl}/{Tables.Ci("AdShards_Daily")}" : SaveData.StageName(Tables.Unlock("relic")?.stageIdx ?? 0);   // 열리기 전엔 "35-1"
                UIKit.SetOn(adRelicBtn, rl > 0);
            }
            if (!adGemBtn) return;
            int left = GM.AdGemsLeft;
            UIKit.LabelOf(adGemBtn).text = $"{L.T("광고")} {left}/{(int)Tables.C("AdGems_Daily", 3)}";
            UIKit.SetOn(adGemBtn, left > 0);
        }

        /// <summary>표의 원화 가격 9900 → "9,900원" (영어 "KRW 9,900")</summary>
        public static string KrwText(string v) => L.F("{0}원", GameManager.Digits(v).ToString("N0", System.Globalization.CultureInfo.InvariantCulture));
    }

    /// <summary>11-24 결함 검증 의견 "추천대로": 상점 SSS 랜덤 총알 [확률] — 종류별 확률 (뽑을 때와 같은 비중, Tables.TypeRates).
    /// 상점에 랜덤 총알 상품은 SSS 하나라 등급(Grade)은 처음 열 때 정해짐</summary>
    public class RandBulletRatePopup : Popup
    {
        public static int Grade = 6;
        protected override Vector2 Size => new(860, 900);
        protected override string Title => "확률 정보";
        protected override bool PillTitle => true;
        /// <summary>열 때마다 지금 값(친구 던전 단계 등)으로 다시 만듦</summary>
        public override void Open() { for (int i = content.childCount - 1; i >= 0; i--) DestroyImmediate(content.GetChild(i).gameObject); Build(); base.Open(); }

        protected override void Build()
        {
            var head = UIKit.Fit(UIKit.Label(content, L.F("{0} 랜덤 총알 종류", Tables.GradeName(Grade)), 36, UIKit.Ink, TextAnchor.MiddleCenter, 0), 22);
            head.rectTransform.Place(0.5f, 1, new Vector2(0, -6), new Vector2(780, 56), new Vector2(0.5f, 1));
            float y = -76;
            foreach (var kv in Tables.TypeRates(Grade))
            {
                var r = UIKit.Box(content, new Color(1f, 0.97f, 0.9f), "Line");
                r.rectTransform.Place(0.5f, 1, new Vector2(0, y), new Vector2(760, 62), new Vector2(0.5f, 1));
                r.raycastTarget = false;
                var l = UIKit.Fit(UIKit.Label(r.transform, Tables.WeaponName(kv.Key), 30, UIKit.Ink, TextAnchor.MiddleLeft, 0), 18);
                l.rectTransform.Place(0, 0.5f, new Vector2(20, 0), new Vector2(500, 50), new Vector2(0, 0.5f));
                var v = UIKit.Label(r.transform, EventRatePopup.Pct2(kv.Value), 30, new Color(0.5f, 0.33f, 0.8f), TextAnchor.MiddleRight, 0);
                v.rectTransform.Place(1, 0.5f, new Vector2(-20, 0), new Vector2(200, 50), new Vector2(1, 0.5f));
                y -= 68;
            }
            var note = UIKit.Fit(UIKit.Label(content, L.T("등급은 확정, 종류만 위 확률로 정해집니다."), 26, UIKit.Ink, TextAnchor.MiddleCenter, 0), 16);
            note.rectTransform.Place(0.5f, 1, new Vector2(0, y - 8), new Vector2(780, 44), new Vector2(0.5f, 1));
        }
    }

    /// <summary>
    /// 보급품 (Supply_Collection 25종): 챕터를 넘기면 하나씩 열리고, 다이아로 사면 보유 효과(공격·속도·돈·보스 피해)가 계속 더해짐.
    /// </summary>
    public class SupplyPopup : Popup
    {
        protected override string[] DotKeys => new[] { "collection" };   // 12-01
        protected override Vector2 Size => new(1010, 1660);
        protected override string Title => CollectionTabs.Title;   // 11-18 컬렉션 안 [보급품] 탭
        CollectionTabs tabs;
        Text total;
        RectTransform supplyInner;
        readonly List<(SupplyRow row, Image bg, Image icon, Text name, Text info, Button buy)> rows = new();

        /// <summary>보급품 등급 색 (일반 → 태초)</summary>
        public static Color GradeColor(string g) => g switch
        {
            "일반" => new Color(0.75f, 0.75f, 0.75f), "고급" => new Color(0.5f, 0.85f, 0.4f), "희귀" => new Color(0.4f, 0.65f, 1f),
            "영웅" => new Color(0.75f, 0.5f, 0.95f), "전설" => new Color(1f, 0.65f, 0.25f), "신화" => new Color(1f, 0.4f, 0.4f),
            "초월" => new Color(0.35f, 0.95f, 0.9f), "불멸" => new Color(1f, 0.55f, 0.85f), "이벤트" => new Color(0.35f, 0.88f, 0.65f), _ => new Color(1f, 0.85f, 0.3f),
        };

        protected override void Build()
        {
            tabs = CollectionTabs.Build(content, CollectionTabs.SupplyTab, this);
            var tb = UIKit.Row(content, "Total", true);
            tb.rectTransform.Place(0.5f, 1, new Vector2(0, -10 - CollectionTabs.Off), new Vector2(890, 110), new Vector2(0.5f, 1));
            total = UIKit.Label(tb.transform, "", 30, Color.white, TextAnchor.MiddleCenter, 2);
            total.rectTransform.Fill(10, 6, 10, 6);

            MakeList(out var inner);
            supplyInner = inner;
            int n = Tables.Supplies.Count;
            const float rh = 150;
            inner.sizeDelta = new Vector2(0, n * (rh + 10) + 10);
            for (int i = 0; i < n; i++)
            {
                var r = Tables.Supplies[i];
                var bg = UIKit.Row(inner, "Supply" + r.id);
                bg.rectTransform.Place(0.5f, 1, new Vector2(0, -10 - i * (rh + 10)), new Vector2(880, rh), new Vector2(0.5f, 1));
                var art = Icon(r);
                var ic = art ? UIKit.Img(bg.transform, art, new Vector2(110, 110), "Icon") : UIKit.KitImg(bg.transform, "i_chest_w", new Vector2(96, 86), "Icon");
                if (art) ic.preserveAspect = true;
                ic.rectTransform.Place(0, 0.5f, new Vector2(art ? 22 : 30, 0), art ? new Vector2(110, 110) : new Vector2(96, 86), new Vector2(0, 0.5f));
                ic.raycastTarget = false;
                var nm = UIKit.Label(bg.transform, "", 34, Color.white, TextAnchor.MiddleLeft, 3);
                nm.rectTransform.Place(0, 0.5f, new Vector2(146, 28), new Vector2(470, 46), new Vector2(0, 0.5f));
                var inf = UIKit.Label(bg.transform, "", 26, UIKit.Cream, TextAnchor.MiddleLeft, 2);
                inf.rectTransform.Place(0, 0.5f, new Vector2(146, -30), new Vector2(470, 40), new Vector2(0, 0.5f));
                inf.horizontalOverflow = HorizontalWrapMode.Wrap; inf.verticalOverflow = VerticalWrapMode.Truncate;   // 칸 안에 맞춰 글자 줄임
                inf.resizeTextForBestFit = true; inf.resizeTextMinSize = 16; inf.resizeTextMaxSize = 26;
                int id = r.id;
                var b = UIKit.ColorBtn(bg.transform, new Color(0.3f, 0.55f, 0.95f), new Vector2(210, 96), "", 32, () => Tap(id));
                ((RectTransform)b.transform).Place(1, 0.5f, new Vector2(-20, 0), new Vector2(210, 96), new Vector2(1, 0.5f));
                rows.Add((r, bg, ic, nm, inf, b));
            }
        }

        /// <summary>보급품 그림 = Supply 표 Icon 칸 → Art/Supply/그 이름 (tools/supply_icons.py 가 만듦). 비었거나 없으면 null(상자 아이콘)</summary>
        public static Sprite Icon(SupplyRow r) =>
            string.IsNullOrEmpty(r.icon) || Resources.Load<Texture2D>("Art/Supply/" + r.icon) == null ? null : Art.Get("Supply/" + r.icon);

        void MakeList(out RectTransform inner) => SkinPopup.MakeScroll(content, new Vector2(0, -135 - CollectionTabs.Off), new Vector2(900, 1300 - CollectionTabs.Off), out inner);

        void Tap(int id)
        {
            var r = Tables.Supplies.Find(x => x.id == id);
            if (r == null) return;
            if (S.supplies.Contains(id)) { H.Toast(L.T("이미 가진 보급품입니다")); return; }
            if (r.IsEvent) { EventPopup.ItemInfo(r.name, "이벤트 한정 보급품", Effect(r)); return; }   // 11-24
            if (GM.BestChapter < r.unlockChapter) { H.Toast(L.F("챕터 {0} 에서 열립니다", r.unlockChapter)); return; }
            if (S.gems < r.cost) { ShopPopup.GemShort(r.cost, $"<size=46>{L.T(r.name)}</size>", Effect(r)); return; }   // 11-12 다이아 부족 → [상점으로] · 11-15 효과도 보이게 (코스튬과 같게)
            ConfirmPopup.AskBox($"<size=46>{L.T(r.name)}</size>\n<color=#{ColorUtility.ToHtmlStringRGB(GradeColor(r.grade) * 0.75f)}>{L.T(r.grade)}</color>\n\n" + L.F("다이아 {0} 으로 살까요?", r.cost.ToString("0")), L.T("보유 효과"), Effect(r),
                () => { Msg(GM.BuySupply(id)); Refresh(); }, "보급품 구매");
        }

        static string Effect(SupplyRow r) => L.F("공격 +{0}% · 속도 +{1}% · 금전 +{2}% · 보스 +{3}%", r.atk.ToString("0.#"), r.spd.ToString("0.#"), r.gold.ToString("0.#"), r.boss.ToString("0.#"));

        public override void Refresh()
        {
            tabs?.Refresh();
            int shown = LayoutRows();
            total.text = L.F("보유 효과 합계 ({0}/{1})", S.supplies.Count, shown) + "\n" +
                         L.F("공격력 +{0}% · 공격속도 +{1}% · 금전 +{2}% · 보스 +{3}%", Stats.SupplyAtk.ToString("0.#"), Stats.SupplySpd.ToString("0.#"), Stats.SupplyGold.ToString("0.#"), Stats.SupplyBoss.ToString("0.#"));
            foreach (var c in rows)
            {
                bool own = S.supplies.Contains(c.row.id), open = GM.BestChapter >= c.row.unlockChapter;
                var gc = GradeColor(c.row.grade);
                c.name.text = $"{L.T(c.row.name)}  <size=26><color=#{ColorUtility.ToHtmlStringRGB(gc)}>{L.T(c.row.grade)}</color></size>";
                c.info.text = Effect(c.row);
                bool art = c.icon.sprite && c.icon.sprite.name.StartsWith("Supply/");
                c.icon.color = art ? (open ? Color.white : new Color(0.3f, 0.3f, 0.3f, 0.85f)) : open ? gc : new Color(0.45f, 0.42f, 0.4f);   // 그림이면 잠김만 어둡게
                c.name.color = open ? Color.white : new Color(0.85f, 0.82f, 0.78f);
                c.bg.color = own ? new Color(1f, 0.92f, 0.6f) : open ? Color.white : new Color(0.72f, 0.68f, 0.64f);
                bool ev = c.row.IsEvent && !own;   // 11-24 가격 대신 이벤트 획득 (눌러서 안내 · 이벤트로 이동)
                UIKit.LabelOf(c.buy).text = own ? L.T("보유") : ev ? L.T("이벤트 획득") : open ? L.T("다이아") + " " + c.row.cost.ToString("0") : L.F("챕터 {0}", c.row.unlockChapter);
                UIKit.SetOn(c.buy, !own && open);
            }
        }

        /// <summary>11-24 이벤트 줄은 기간 중 · 가졌을 때만 (돌려주는 값 = 보이는 줄 수)</summary>
        int LayoutRows()
        {
            const float rh = 150;
            int k = 0;
            foreach (var c in rows)
            {
                bool show = !c.row.IsEvent || GM.EventShowInCollection(S.supplies.Contains(c.row.id));
                if (c.bg.gameObject.activeSelf != show) c.bg.gameObject.SetActive(show);
                if (!show) continue;
                c.bg.rectTransform.anchoredPosition = new Vector2(0, -10 - k * (rh + 10));
                k++;
            }
            supplyInner.sizeDelta = new Vector2(0, k * (rh + 10) + 10);
            return k;
        }
    }

    /// <summary>미션 (기획서 10.1): 단계별 반복 미션 → 단계마다 골드·다이아 번갈아 한 종류 (10-24, 합은 다이아 30% + 골드 70%). 패스 상품은 넣지 않음(10-20 결정)</summary>
    public class MissionPopup : Popup
    {
        protected override Vector2 Size => new(1000, 1320);
        protected override string Title => "미션";
        protected override string[] DotKeys => new[] { "mission" };
        readonly List<(Text name, Text prog, Image fill, Button claim)> rows = new();

        protected override void Build()
        {
            for (int i = 0; i < Tables.Missions.Count; i++)
            {
                int idx = i;
                var rb = UIKit.Row(content, "Row" + i);
                rb.rectTransform.Place(0.5f, 1, new Vector2(0, -6 - i * 186), new Vector2(890, 170), new Vector2(0.5f, 1));
                var nm = UIKit.Label(rb.transform, "", 36, Color.white, TextAnchor.MiddleLeft, 3);
                nm.rectTransform.Place(0, 0.5f, new Vector2(30, 34), new Vector2(560, 50), new Vector2(0, 0.5f));
                var barBg = UIKit.KitImg(rb.transform, "bar_track", new Vector2(560, 44), "Bar");
                barBg.rectTransform.Place(0, 0.5f, new Vector2(30, -32), new Vector2(560, 44), new Vector2(0, 0.5f));
                var fill = UIKit.KitImg(barBg.transform, "bar_green", new Vector2(10, 10), "Fill");
                fill.rectTransform.anchorMin = Vector2.zero; fill.rectTransform.anchorMax = new Vector2(0.3f, 1);
                fill.rectTransform.offsetMin = new Vector2(0, 0); fill.rectTransform.offsetMax = new Vector2(0, 0);
                var pr = UIKit.Label(barBg.transform, "", 28, Color.white, TextAnchor.MiddleCenter, 2);
                pr.rectTransform.Fill();
                var b = UIKit.ColorBtn(rb.transform, new Color(0.3f, 0.55f, 0.95f), new Vector2(230, 110), "", 32, () => { Msg(GM.ClaimMission(idx)); Refresh(); });
                ((RectTransform)b.transform).Place(1, 0.5f, new Vector2(-24, 0), new Vector2(230, 110), new Vector2(1, 0.5f));
                rows.Add((nm, pr, fill, b));
            }
        }

        public override void Refresh()
        {
            for (int i = 0; i < rows.Count; i++)
            {
                var m = Tables.Missions[i];
                long v = GM.MissionValue(i), t = GM.MissionTarget(i);
                if (GM.MissionDone(i))
                {
                    rows[i].name.text = L.T(m.name);
                    rows[i].prog.text = L.T("모든 단계 완료");
                    rows[i].fill.rectTransform.anchorMax = Vector2.one;
                    rows[i].fill.enabled = true;
                    UIKit.LabelOf(rows[i].claim).text = L.T("완료");
                    UIKit.SetOn(rows[i].claim, false);
                    continue;
                }
                rows[i].name.text = $"{L.T(m.name)} {Num.F(t)}";
                rows[i].prog.text = $"{Num.F(System.Math.Min(v, t))} / {Num.F(t)}";
                float r01 = Mathf.Clamp01(v / (float)t);
                rows[i].fill.rectTransform.anchorMax = new Vector2(Mathf.Max(r01, 0.04f), 1);
                rows[i].fill.enabled = r01 > 0;
                bool ready = v >= t;
                UIKit.LabelOf(rows[i].claim).text = $"{L.T("받기")}\n<size=24>{GM.MissionRewardText(i)}</size>";
                UIKit.SetOn(rows[i].claim, ready);
            }
        }

        public override void Tick() => Refresh();
    }

    /// <summary>설정 (기획서 2.2): 배경음·효과음 · 언어(한국어/English) · 저장 · 클라우드 저장 · 게임 종료 · [테스트] 재화.
    /// 11-07: 진동 줄 삭제(진동 코드가 없었음) · [불러오기 · 구매 복원 · 문의](준비 중) → [클라우드 저장]</summary>
    public class SettingsPopup : Popup
    {
        // 출시 빌드에는 [테스트용] 버튼이 없어 창이 짧음 (10-24 출시용 정리 — 테스트 버튼은 에디터에서만)
#if UNITY_EDITOR
        protected override Vector2 Size => new(1000, 1950);   // 11-12 [쿠폰] 줄 +150 · 11-14 [화면 진동] 줄 +150 · 11-20 [업데이트 내용] +150
#else
        // 11-09 8번: Play 게임즈 App ID 가 없으면(9번 전) [클라우드 저장] 줄을 빼서 한 줄(-150) 짧게
        protected override Vector2 Size => new(1000, CloudAuth.Configured ? 1520 : 1370);   // 11-20 [업데이트 내용] +150   // 11-07 진동 줄 삭제로 -150 · 11-12 [쿠폰] 줄 +150 · 11-14 [화면 진동] 줄 +150
#endif
        protected override string Title => "설정";
        protected override string[] DotKeys => new[] { "gear" };
        Button bgm, sfx, lang, shake;
        GameObject notesDot;
        readonly Image[] icons = new Image[4];   // 배경음·효과음·언어·화면 진동

        protected override void Build()
        {
            bgm = Toggle(L.T("배경음"), 0, () => { S.bgm = !S.bgm; S.Save(); AudioManager.Apply(); Refresh(); });
            sfx = Toggle(L.T("효과음"), 1, () => { S.sfx = !S.sfx; S.Save(); AudioManager.Apply(); Refresh(); });
            // 언어: 누르면 바로 바뀌고 화면을 다시 만듦 (던전 중에는 막음)
            lang = Toggle("언어 · Language", 2, () =>
            {
                if (GM.mode != GameManager.Mode.Stage) { H.Toast(L.T("던전에서는 바꿀 수 없습니다")); return; }
                L.Set(L.IsEn ? L.Ko : L.En);
            });

            // 11-14 요청_05: 미사일 터질 때 화면 흔들림 끄기 (기기 설정)
            shake = Toggle(L.T("화면 진동"), 3, () => { Fx.ShakeOn = !Fx.ShakeOn; Refresh(); });

            Row(L.T("저장"), 4, new Color(0.45f, 0.7f, 0.3f), () => { S.Save(); H.Toast(L.T("저장했습니다 (기기 안)")); });
            // 11-09: 클라우드는 App ID 를 넣은 빌드(9번)부터 — 그 전엔 줄을 빼고 [게임 종료]를 한 칸 올림
            bool cloud = CloudAuth.Configured;
            if (cloud) Row(L.T("클라우드 저장"), 5, new Color(0.3f, 0.55f, 0.95f), () => H.Open<CloudPopup>());
            Row(L.T("쿠폰"), cloud ? 6 : 5, new Color(0.45f, 0.7f, 0.3f), () => H.Open<CouponPopup>());   // 11-12
            var nb = Row(L.T("업데이트 내용"), cloud ? 7 : 6, new Color(0.85f, 0.6f, 0.25f), () => H.Open<NotesPopup>());   // 11-20 본진 시스템.docx
            notesDot = UIKit.KitImg(nb.transform, "badge", new Vector2(40, 40), "Dot").gameObject;
            ((RectTransform)notesDot.transform).Place(1, 1, new Vector2(-14, -10), new Vector2(40, 40), new Vector2(0.5f, 0.5f));
            Row(L.T("게임 종료"), cloud ? 8 : 7, new Color(0.8f, 0.32f, 0.26f), () => H.Open<QuitPopup>());

#if UNITY_EDITOR
            var t = UIKit.Label(content, "[테스트용 — 에디터에서만 보임]", 30, UIKit.Red, TextAnchor.MiddleCenter, 2);
            t.rectTransform.Place(0.5f, 1, new Vector2(0, -1390), new Vector2(880, 40), new Vector2(0.5f, 0.5f));
            Small("다이아 +1000", 0, () => { S.gems += 1000; GM.Notify(); });
            Small("골드 x100", 1, () => { S.gold = System.Math.Max(S.gold, 100) * 100; GM.Notify(); });
            Small("다음 스테이지", 2, () => { if (GM.mode == GameManager.Mode.Stage) GM.AdvanceStage(); });
            Small("처음부터", 3, () => ConfirmPopup.Ask("세이브를 지우고 처음부터 시작할까요?", () =>
            {
                SaveData.ResetAll();
                UnityEngine.SceneManagement.SceneManager.LoadScene(0);
            }));
#endif
        }

        Button Toggle(string name, int i, System.Action a)
        {
            var rb = UIKit.Row(content, name);
            rb.rectTransform.Place(0.5f, 1, new Vector2(0, -10 - i * 150), new Vector2(890, 130), new Vector2(0.5f, 1));
            // 왼쪽 아이콘 (UI 팩: 음악 · 소리 · 하트)
            string ico = i == 0 ? "music" : i == 1 ? "sound" : i == 3 ? "i_bolt" : "i_gear_w";
            var ic = UIKit.KitImg(rb.transform, ico, new Vector2(70, 64), "Icon");
            ic.rectTransform.Place(0, 0.5f, new Vector2(40, 4), new Vector2(70, 64), new Vector2(0, 0.5f));
            icons[i] = ic;
            var nm = UIKit.Label(rb.transform, name, 40, Color.white, TextAnchor.MiddleLeft, 3);
            nm.rectTransform.Place(0, 0.5f, new Vector2(130, 0), new Vector2(400, 60), new Vector2(0, 0.5f));
            var b = UIKit.ColorBtn(rb.transform, UIKit.Green, new Vector2(200, 90), L.T("켜짐"), 36, a);
            ((RectTransform)b.transform).Place(1, 0.5f, new Vector2(-30, 0), new Vector2(200, 90), new Vector2(1, 0.5f));
            return b;
        }

        Button Row(string name, int i, Color c, System.Action a)
        {
            var b = UIKit.ColorBtn(content, c, new Vector2(890, 120), name, 38, a);
            ((RectTransform)b.transform).Place(0.5f, 1, new Vector2(0, -10 - i * 150), new Vector2(890, 120), new Vector2(0.5f, 1));
            return b;
        }

        void Small(string name, int i, System.Action a)
        {
            var b = UIKit.ColorBtn(content, new Color(0.5f, 0.3f, 0.25f), new Vector2(430, 110), name, 34, a);
            ((RectTransform)b.transform).Place(0.5f, 1, new Vector2(i % 2 == 0 ? -225 : 225, -1440 - (i / 2) * 130), new Vector2(430, 110), new Vector2(0.5f, 1));
        }

        public override void Refresh()
        {
            Set(bgm, S.bgm); Set(sfx, S.sfx); Set(shake, Fx.ShakeOn);
            if (notesDot) notesDot.SetActive(GM.NotesUnseen);
            UIKit.LabelOf(lang).text = L.IsEn ? "English" : "한국어";
            UIKit.SetOn(lang, true);
            if (icons[0]) icons[0].sprite = Art.Kit(S.bgm ? "music" : "music_off");
            if (icons[1]) icons[1].sprite = Art.Kit(S.sfx ? "sound" : "sound_off");
            if (icons[3]) icons[3].color = Fx.ShakeOn ? Color.white : new Color(0.55f, 0.5f, 0.45f);
        }

        static void Set(Button b, bool on)
        {
            UIKit.LabelOf(b).text = L.T(on ? "켜짐" : "꺼짐");
            UIKit.SetOn(b, on);
        }
    }

    /// <summary>
    /// 쿠폰 (11-12, 설정 > [쿠폰]): 번호를 넣고 [사용] → GameManager.UseCoupon (Coupon_List 표) · 성공하면 받은 것을 알리고 칸을 비움
    /// </summary>
    public class CouponPopup : Popup
    {
        protected override Vector2 Size => new(900, 780);
        protected override string Title => "쿠폰";
        public InputField input;

        protected override void Build()
        {
            var info = UIKit.Label(content, L.T("쿠폰 번호를 넣고 [사용]을 눌러 주세요.\n같은 쿠폰은 한 번만 쓸 수 있어요."), 34, UIKit.Ink, TextAnchor.MiddleCenter, 0);
            info.rectTransform.Place(0.5f, 1, new Vector2(0, -70), new Vector2(800, 120), new Vector2(0.5f, 0.5f));

            var box = UIKit.KitImg(content, "bubble", new Vector2(720, 120), "Input");
            box.rectTransform.Place(0.5f, 1, new Vector2(0, -250), new Vector2(720, 120), new Vector2(0.5f, 0.5f));
            var txt = UIKit.Label(box.transform, "", 46, UIKit.Ink, TextAnchor.MiddleCenter, 0);
            txt.rectTransform.Fill(24, 6, 24, 6);
            txt.supportRichText = false;
            var ph = UIKit.Label(box.transform, L.T("쿠폰 번호"), 40, new Color(0.33f, 0.19f, 0.1f, 0.35f), TextAnchor.MiddleCenter, 0);
            ph.rectTransform.Fill(24, 6, 24, 6);
            input = box.gameObject.AddComponent<InputField>();
            input.textComponent = txt;
            input.placeholder = ph;
            input.characterLimit = 24;
            input.contentType = InputField.ContentType.Alphanumeric;
            input.targetGraphic = box;

            var use = UIKit.ColorBtn(content, new Color(0.45f, 0.7f, 0.3f), new Vector2(360, 116), L.T("사용"), 42, Use);
            ((RectTransform)use.transform).Place(0.5f, 0, new Vector2(0, 10), new Vector2(360, 116), new Vector2(0.5f, 0));
        }

        public override void Open()
        {
            base.Open();
            if (input) input.text = "";
        }

        public void Use()
        {
            string err = GM.UseCoupon(input.text, out string reward);
            if (err != null) { H.Toast(err); return; }
            input.text = "";
            H.Toast(L.F("쿠폰 보상: {0}", reward));
        }
    }
}

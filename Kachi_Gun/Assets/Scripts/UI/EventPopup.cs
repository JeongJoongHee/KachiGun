using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace KachiGun
{
    /// <summary>
    /// 11-24 이벤트 1차: 크리스마스 이벤트 창 — [뽑기통] (코인 · 캡슐 연출 · 누적 보상 30/70/150/250/300) · [이벤트 미션] (1~14일차).
    /// 보상은 GameManager.EventPull 에서 먼저 세이브에 들어가고, 연출은 보여 주기만 함 (화면을 누르면 바로 결과).
    /// 개봉 빛은 둥근 빛(Art.Glow) — 방사형 줄무늬는 쓰지 않음
    /// </summary>
    public class EventPopup : Popup
    {
        protected override string[] DotKeys => new[] { "event" };   // 12-01
        public static readonly Color Mint = new(0.42f, 0.83f, 0.64f);
        static readonly Color Paper = new(1f, 0.97f, 0.9f), SkyBox = new(0.9f, 0.96f, 1f);
        protected override Vector2 Size => new(1010, 1660);
        protected override string Title => Tables.Event != null ? Tables.Event.title : "이벤트";
        protected override bool PillTitle => true;

        RectTransform gachaView, missionView;
        Button tabGacha, tabMission;
        GameObject tabGachaDot, tabMissionDot;
        Text bannerText, coinText, pullText, pityText;
        Image pityFill;
        Button pull1, pull10, adBtn, gemBtn;
        Image machine, balls, handle;
        const float MachineH = 550f, MachineK = MachineH / 640f, MachineW = 512f * MachineK;
        class MileCell { public int pulls; public Image frame; public GameObject dot, check; public Text label; public Button btn; }
        readonly List<MileCell> miles = new();
        class DayChip { public Image bg; public Text label; public GameObject dot; }
        readonly List<DayChip> days = new();
        class MissionRowUi { public Text name, prog; public Image fill; public Button btn; }
        readonly List<MissionRowUi> missionRows = new();
        Text missionNote, missionFoot;
        int tab, selDay = 1;
        public int SelDay => selDay;
        public int CurTab => tab;

        // ---------- 연출 상태 (시험에서도 봄) ----------
        RectTransform fx;
        Coroutine anim;
        bool skip;
        Image hintImg;   // 뽑기통 뒤 금빛 예고 (연출 중 창을 닫아도 지움)
        readonly List<EventPrize> shown = new();
        public bool Busy => fx != null;
        public bool ResultOpen { get; private set; }
        public IReadOnlyList<EventPrize> LastPrizes => shown;
        public int ResultCells { get; private set; }

        public static EventPopup OpenTab(int t)
        {
            var p = HUD.I.Open<EventPopup>();
            p.ShowTab(t);
            return p;
        }

        /// <summary>컬렉션의 안 가진 이벤트 상품: 보유 효과 + [이벤트로 이동]</summary>
        public static void ItemInfo(string name, string title, string effect)
        {
            if (!GameManager.I.EventOn) { HUD.I.Toast(L.T(title)); return; }
            ConfirmPopup.AskBox($"<size=46>{L.T(name)}</size>\n\n" + L.T("크리스마스 이벤트 뽑기에서 얻을 수 있어요!"), L.T("보유 효과"), effect, () => OpenTab(0), title, "이벤트로 이동");
        }

        public void ShowTab(int t)
        {
            tab = Mathf.Clamp(t, 0, 1);
            if (tab == 1) selDay = DefaultDay();
            gachaView.gameObject.SetActive(tab == 0);
            missionView.gameObject.SetActive(tab == 1);
            TabLook(tabGacha, tab == 0);
            TabLook(tabMission, tab == 1);
            Refresh();
        }

        static void TabLook(Button b, bool sel)
        {
            b.GetComponent<Image>().color = sel ? Color.white : new Color(0.7f, 0.66f, 0.6f);
            UIKit.LabelOf(b).color = sel ? Color.white : new Color(1, 1, 1, 0.8f);
        }

        // =====================================================================
        // 만들기
        // =====================================================================
        protected override void Build()
        {
            var ban = UIKit.Img(content, Art.Get("Event/event_banner"), new Vector2(840, 172), "Banner");
            ban.preserveAspect = true;
            ban.rectTransform.Place(0.5f, 1, new Vector2(0, 8), new Vector2(840, 172), new Vector2(0.5f, 1));
            ban.raycastTarget = false;
            bannerText = UIKit.Fit(UIKit.Label(ban.transform, "", 34, UIKit.Ink, TextAnchor.MiddleCenter, 0), 22);
            bannerText.rectTransform.Place(0.5f, 0.5f, new Vector2(0, 2), new Vector2(530, 60), new Vector2(0.5f, 0.5f));

            tabGacha = MakeTab("뽑기통", -216, () => ShowTab(0), out tabGachaDot);
            tabMission = MakeTab("이벤트 미션", 216, () => ShowTab(1), out tabMissionDot);

            gachaView = UIKit.Rect(content, "GachaView").Fill();
            missionView = UIKit.Rect(content, "MissionView").Fill();
            BuildGacha();
            BuildMissions();
            ShowTab(0);
        }

        Button MakeTab(string name, float x, Action a, out GameObject dot)
        {
            var b = UIKit.ColorBtn(content, new Color(0.55f, 0.36f, 0.22f), new Vector2(420, 84), L.T(name), 38, a);
            ((RectTransform)b.transform).Place(0.5f, 1, new Vector2(x, -176), new Vector2(420, 84), new Vector2(0.5f, 1));
            UIKit.Fit(UIKit.LabelOf(b), 22);
            var d = UIKit.KitImg(b.transform, "badge", new Vector2(34, 34), "Dot");
            d.rectTransform.Place(1, 1, new Vector2(8, 8), new Vector2(34, 34), new Vector2(1, 1));
            d.raycastTarget = false;
            dot = d.gameObject;
            return b;
        }

        static Image PaperBox(RectTransform parent, string name, float y, float w, float h, Color? c = null)
        {
            var b = UIKit.Box(parent, c ?? Paper, name);
            b.rectTransform.Place(0.5f, 1, new Vector2(0, y), new Vector2(w, h), new Vector2(0.5f, 1));
            var ln = UIKit.KitImg(b.transform, "outline", new Vector2(w, h), "Line");
            ln.rectTransform.Fill();
            ln.color = new Color(0.33f, 0.19f, 0.1f);
            ln.raycastTarget = false;
            return b;
        }

        void BuildGacha()
        {
            // 보유 코인 · 확률 정보
            var cb = PaperBox(gachaView, "Coins", -272, 500, 70);
            cb.rectTransform.anchoredPosition = new Vector2(-185, -272);
            var ci = UIKit.Img(cb.transform, Art.Get("Event/event_coin"), new Vector2(56, 56), "Coin");
            ci.rectTransform.Place(0, 0.5f, new Vector2(12, 0), new Vector2(56, 56), new Vector2(0, 0.5f));
            ci.raycastTarget = false;
            var cl = UIKit.Label(cb.transform, L.T("보유 코인"), 30, UIKit.Ink, TextAnchor.MiddleLeft, 0);
            cl.rectTransform.Place(0, 0.5f, new Vector2(82, 0), new Vector2(220, 50), new Vector2(0, 0.5f));
            coinText = UIKit.Label(cb.transform, "0", 40, UIKit.Gold, TextAnchor.MiddleRight, 3);
            coinText.rectTransform.Place(1, 0.5f, new Vector2(-20, 0), new Vector2(180, 56), new Vector2(1, 0.5f));
            var rate = UIKit.ColorBtn(gachaView, new Color(0.55f, 0.36f, 0.22f), new Vector2(330, 70), L.T("확률 정보"), 32, () => H.Open<EventRatePopup>());
            ((RectTransform)rate.transform).Place(0.5f, 1, new Vector2(275, -272), new Vector2(330, 70), new Vector2(0.5f, 1));

            // 뽑기통 (구슬 → 몸통 → 손잡이 순서로 겹침)
            var mb = PaperBox(gachaView, "MachineBox", -352, 880, 590, SkyBox);
            balls = UIKit.Img(mb.transform, Art.Get("Event/gacha_balls"), new Vector2(360 * MachineK, 260 * MachineK), "Balls");
            machine = UIKit.Img(mb.transform, Art.Get("Event/gacha_machine"), new Vector2(MachineW, MachineH), "Machine");
            machine.rectTransform.Place(0.5f, 0.5f, Vector2.zero, new Vector2(MachineW, MachineH), new Vector2(0.5f, 0.5f));
            machine.raycastTarget = false;
            balls.raycastTarget = false;
            balls.rectTransform.Place(0.5f, 0.5f, MachineLocal(76 + 180, 128 + 130), new Vector2(360 * MachineK, 260 * MachineK), new Vector2(0.5f, 0.5f));
            handle = UIKit.Img(mb.transform, Art.Get("Event/gacha_handle"), new Vector2(125 * MachineK, 125 * MachineK), "Handle");
            handle.rectTransform.Place(0.5f, 0.5f, MachineLocal(256, 458), new Vector2(125 * MachineK, 125 * MachineK), new Vector2(0.5f, 0.5f));
            handle.raycastTarget = false;
            JackpotCard(mb.rectTransform, -322, "Skin");
            JackpotCard(mb.rectTransform, 322, "Supply");

            // 누적 뽑기 보상
            var pb = PaperBox(gachaView, "Pity", -952, 880, 274);
            var pt = UIKit.Label(pb.transform, L.T("누적 뽑기 보상"), 30, UIKit.Ink, TextAnchor.MiddleLeft, 0);
            pt.rectTransform.Place(0, 1, new Vector2(26, -12), new Vector2(420, 40), new Vector2(0, 1));
            pityText = UIKit.Label(pb.transform, "", 34, UIKit.Gold, TextAnchor.MiddleRight, 3);
            pityText.rectTransform.Place(1, 1, new Vector2(-26, -10), new Vector2(300, 44), new Vector2(1, 1));
            var track = UIKit.KitImg(pb.transform, "bar_track", new Vector2(820, 26), "Track");
            track.rectTransform.Place(0.5f, 1, new Vector2(0, -60), new Vector2(820, 26), new Vector2(0.5f, 1));
            pityFill = UIKit.KitImg(track.transform, "bar_green", new Vector2(10, 10), "Fill");
            pityFill.rectTransform.anchorMin = Vector2.zero; pityFill.rectTransform.anchorMax = new Vector2(0.1f, 1);
            pityFill.rectTransform.offsetMin = Vector2.zero; pityFill.rectTransform.offsetMax = Vector2.zero;
            var order = new List<int>();
            foreach (var m in Tables.EventMiles) if (!order.Contains(m.pulls)) order.Add(m.pulls);
            float step = 820f / Mathf.Max(1, order.Count);
            for (int i = 0; i < order.Count; i++) miles.Add(MakeMile(pb.rectTransform, order[i], (i - (order.Count - 1) * 0.5f) * step));

            // 뽑기 버튼 · 코인 더 얻기
            pull1 = PullBtn(-218, 1);
            pull10 = PullBtn(218, 10);
            adBtn = UIKit.ColorBtn(gachaView, new Color(0.45f, 0.7f, 0.3f), new Vector2(428, 88), "", 30, () => { Msg(GM.EventAdCoin()); Refresh(); });
            ((RectTransform)adBtn.transform).Place(0.5f, 1, new Vector2(-218, -1360), new Vector2(428, 88), new Vector2(0.5f, 1));
            UIKit.Fit(UIKit.LabelOf(adBtn), 20);
            gemBtn = UIKit.ColorBtn(gachaView, new Color(0.3f, 0.55f, 0.95f), new Vector2(428, 88), "", 30, () => H.Open<EventCoinPopup>());
            ((RectTransform)gemBtn.transform).Place(0.5f, 1, new Vector2(218, -1360), new Vector2(428, 88), new Vector2(0.5f, 1));
            UIKit.Fit(UIKit.LabelOf(gemBtn), 20);
            int exp = Tables.Event != null ? Tables.Event.expireGems : 0;
            var foot = UIKit.Fit(UIKit.Label(gachaView, L.F("이벤트가 끝나면 남은 코인은 1개당 다이아 {0} 으로 바뀝니다", exp), 26, UIKit.Ink, TextAnchor.MiddleCenter, 0), 18);
            foot.rectTransform.Place(0.5f, 1, new Vector2(0, -1456), new Vector2(860, 46), new Vector2(0.5f, 1));
        }

        /// <summary>뽑기통 그림 왼쪽 위 기준 px → 뽑기통 판 가운데 기준 자리</summary>
        static Vector2 MachineLocal(float px, float py) => new((px - 256f) * MachineK, (320f - py) * MachineK);

        void JackpotCard(RectTransform parent, float x, string type)
        {
            var row = Tables.EventPool.Find(r => r.type == type);
            var card = UIKit.Box(parent, Color.white, "Jackpot" + type);
            card.rectTransform.Place(0.5f, 0.5f, new Vector2(x, 90), new Vector2(190, 250), new Vector2(0.5f, 0.5f));
            card.raycastTarget = false;
            var ln = UIKit.KitImg(card.transform, "outline", new Vector2(190, 250), "Line");
            ln.rectTransform.Fill(); ln.color = new Color(0.33f, 0.19f, 0.1f); ln.raycastTarget = false;
            var tag = UIKit.KitImg(card.transform, "ribbon_red", new Vector2(176, 50), "Tag");
            tag.rectTransform.Place(0.5f, 1, new Vector2(0, -4), new Vector2(176, 50), new Vector2(0.5f, 1));
            tag.raycastTarget = false;
            var tt = UIKit.Fit(UIKit.Label(tag.transform, L.T("대박") + " " + Pct(row), 24, Color.white, TextAnchor.MiddleCenter, 2), 16);
            tt.rectTransform.Place(0.5f, 0.5f, new Vector2(0, 4), new Vector2(136, 32), new Vector2(0.5f, 0.5f));
            if (row != null) PrizePic(card.rectTransform, row.type, row.rewardId, new Vector2(0, 8), 138, false, row.amount);
            var nm = UIKit.Fit(UIKit.Label(card.transform, L.T(type == "Skin" ? "산타클로스" : "선물 상자"), 26, UIKit.Ink, TextAnchor.MiddleCenter, 0), 16);
            nm.rectTransform.Place(0.5f, 0, new Vector2(0, 8), new Vector2(176, 36), new Vector2(0.5f, 0));
        }

        MileCell MakeMile(RectTransform parent, int pulls, float x)
        {
            var c = new MileCell { pulls = pulls };
            var rows = Tables.EventMiles.FindAll(m => m.pulls == pulls);
            var f = UIKit.KitImg(parent, "slot_light", new Vector2(116, 116), "Mile" + pulls);
            f.rectTransform.Place(0.5f, 1, new Vector2(x, -96), new Vector2(116, 116), new Vector2(0.5f, 1));
            f.raycastTarget = true;
            c.frame = f;
            c.btn = f.gameObject.AddComponent<Button>();
            c.btn.transition = Selectable.Transition.None;
            c.btn.onClick.AddListener(() => TapMile(pulls));
            if (rows.Count > 1)
            {
                PrizePic(f.rectTransform, rows[0].type, rows[0].rewardId, new Vector2(-24, 12), 74, false, rows[0].amount);
                PrizePic(f.rectTransform, rows[1].type, rows[1].rewardId, new Vector2(24, -14), 66, false, rows[1].amount);
            }
            else if (rows.Count == 1)
            {
                PrizePic(f.rectTransform, rows[0].type, rows[0].rewardId, Vector2.zero, 92, false, rows[0].amount);
                string g = Tables.GradeName(Tables.GradeOf(rows[0].rewardId));
                var gt = UIKit.Label(f.transform, g, 26, Tables.GradeColor(Tables.GradeOf(rows[0].rewardId)), TextAnchor.MiddleLeft, 3);
                gt.rectTransform.Place(0, 1, new Vector2(8, -4), new Vector2(70, 32), new Vector2(0, 1));
                gt.raycastTarget = false;
            }
            var ck = UIKit.KitImg(f.transform, "i_check_w", new Vector2(84, 84), "Check");
            ck.color = new Color(0.5f, 0.88f, 0.38f);
            ck.raycastTarget = false;
            ck.rectTransform.Place(0.5f, 0.5f, Vector2.zero, new Vector2(84, 84), new Vector2(0.5f, 0.5f));
            c.check = ck.gameObject;
            var d = UIKit.KitImg(f.transform, "badge", new Vector2(32, 32), "Dot");
            d.rectTransform.Place(1, 1, new Vector2(8, 8), new Vector2(32, 32), new Vector2(1, 1));
            d.raycastTarget = false;
            c.dot = d.gameObject;
            c.label = UIKit.Label(parent, L.F("{0}회", pulls), 26, UIKit.Ink, TextAnchor.MiddleCenter, 0);
            c.label.rectTransform.Place(0.5f, 1, new Vector2(x, -216), new Vector2(150, 40), new Vector2(0.5f, 1));
            c.label.raycastTarget = false;
            return c;
        }

        Button PullBtn(float x, int n)
        {
            var color = n == 1 ? new Color(0.85f, 0.6f, 0.25f) : new Color(0.45f, 0.7f, 0.3f);
            var b = UIKit.ColorBtn(gachaView, color, new Vector2(428, 124), "", 38, () => Pull(n));
            ((RectTransform)b.transform).Place(0.5f, 1, new Vector2(x, -1230), new Vector2(428, 124), new Vector2(0.5f, 1));
            var l = UIKit.LabelOf(b);
            l.text = L.F("{0}회 뽑기", n);
            l.rectTransform.Fill(10, 46, 10, 6);
            var ic = UIKit.Img(b.transform, Art.Get("Event/event_coin"), new Vector2(40, 40), "Coin");
            ic.rectTransform.Place(0.5f, 0, new Vector2(-48, 28), new Vector2(40, 40), new Vector2(0.5f, 0.5f));
            ic.raycastTarget = false;
            var cost = UIKit.Label(b.transform, "x" + n, 30, Color.white, TextAnchor.MiddleLeft, 2);
            cost.rectTransform.Place(0.5f, 0, new Vector2(-20, 28), new Vector2(120, 36), new Vector2(0, 0.5f));
            cost.raycastTarget = false;
            return b;
        }

        void BuildMissions()
        {
            int total = Tables.Event != null ? Tables.Event.missionDays : 14;
            const int perRow = 7;
            const float cw = 122, chh = 62;
            for (int i = 0; i < total; i++)
            {
                int day = i + 1;
                var im = UIKit.KitImg(missionView, "slot_light", new Vector2(cw - 6, chh), "Day" + day);
                im.rectTransform.Place(0.5f, 1, new Vector2((i % perRow - (perRow - 1) * 0.5f) * cw, -274 - i / perRow * (chh + 6)), new Vector2(cw - 6, chh), new Vector2(0.5f, 1));
                var db = im.gameObject.AddComponent<Button>();
                db.transition = Selectable.Transition.None;
                db.onClick.AddListener(() => TapDay(day));
                var lb = UIKit.Fit(UIKit.Label(im.transform, "", 26, UIKit.Ink, TextAnchor.MiddleCenter, 0), 16);
                lb.rectTransform.Fill(4, 2, 4, 2);
                lb.raycastTarget = false;
                var dd = UIKit.KitImg(im.transform, "badge", new Vector2(26, 26), "Dot");
                dd.rectTransform.Place(1, 1, new Vector2(6, 6), new Vector2(26, 26), new Vector2(1, 1));
                dd.raycastTarget = false;
                days.Add(new DayChip { bg = im, label = lb, dot = dd.gameObject });
            }
            missionNote = UIKit.Fit(UIKit.Label(missionView, "", 26, UIKit.Ink, TextAnchor.MiddleCenter, 0), 18);
            missionNote.rectTransform.Place(0.5f, 1, new Vector2(0, -416), new Vector2(860, 40), new Vector2(0.5f, 1));
            for (int i = 0; i < Tables.EventMissions.Count; i++)
            {
                int idx = i;
                var rb = UIKit.Row(missionView, "EvMission" + i);
                rb.rectTransform.Place(0.5f, 1, new Vector2(0, -462 - i * 190), new Vector2(890, 178), new Vector2(0.5f, 1));
                var coin = UIKit.Img(rb.transform, Art.Get("Event/event_coin"), new Vector2(92, 92), "Coin");
                coin.rectTransform.Place(0, 0.5f, new Vector2(22, 8), new Vector2(92, 92), new Vector2(0, 0.5f));
                coin.raycastTarget = false;
                var co = UIKit.Label(rb.transform, "+" + Tables.EventMissions[i].coin, 28, UIKit.Gold, TextAnchor.MiddleCenter, 3);
                co.rectTransform.Place(0, 0, new Vector2(68, 34), new Vector2(92, 32), new Vector2(0.5f, 0.5f));
                co.raycastTarget = false;
                var nm = UIKit.Fit(UIKit.Label(rb.transform, "", 34, Color.white, TextAnchor.MiddleLeft, 3), 22);
                nm.rectTransform.Place(0, 0.5f, new Vector2(132, 32), new Vector2(490, 48), new Vector2(0, 0.5f));
                var bar = UIKit.KitImg(rb.transform, "bar_track", new Vector2(490, 42), "Bar");
                bar.rectTransform.Place(0, 0.5f, new Vector2(132, -30), new Vector2(490, 42), new Vector2(0, 0.5f));
                var fill = UIKit.KitImg(bar.transform, "bar_green", new Vector2(10, 10), "Fill");
                fill.rectTransform.anchorMin = Vector2.zero; fill.rectTransform.anchorMax = new Vector2(0.3f, 1);
                fill.rectTransform.offsetMin = Vector2.zero; fill.rectTransform.offsetMax = Vector2.zero;
                var pr = UIKit.Label(bar.transform, "", 26, Color.white, TextAnchor.MiddleCenter, 2);
                pr.rectTransform.Fill();
                var b = UIKit.ColorBtn(rb.transform, new Color(0.3f, 0.55f, 0.95f), new Vector2(214, 104), "", 32, () => TapMission(idx));
                ((RectTransform)b.transform).Place(1, 0.5f, new Vector2(-20, 2), new Vector2(214, 104), new Vector2(1, 0.5f));
                UIKit.Fit(UIKit.LabelOf(b), 20);
                missionRows.Add(new MissionRowUi { name = nm, prog = pr, fill = fill, btn = b });
            }
            missionFoot = UIKit.Fit(UIKit.Label(missionView, "", 28, UIKit.Ink, TextAnchor.MiddleCenter, 0), 18);
            missionFoot.rectTransform.Place(0.5f, 1, new Vector2(0, -1424), new Vector2(860, 50), new Vector2(0.5f, 1));
        }

        /// <summary>미션 탭을 열 때 볼 일차: 받을 것이 있는 가장 앞 일차, 없으면 오늘 일차</summary>
        int DefaultDay()
        {
            int open = GM.EventOpenDays;
            for (int d = 1; d <= open; d++) if (GM.EventDayReady(d)) return d;
            return open;
        }

        public void TapDay(int day)
        {
            int open = GM.EventOpenDays;
            if (day > open) { H.Toast(L.F("{0}일차는 {1}일 뒤에 열려요", day, day - open)); return; }
            selDay = day;
            Refresh();
        }

        // =====================================================================
        // 갱신
        // =====================================================================
        public override void Refresh()
        {
            if (!gachaView || Tables.Event == null) return;
            var e = Tables.Event;
            Set(bannerText, L.F("산타 뽑기 대축제 · 남은 기간 D-{0}", GM.EventDaysLeft));
            if (gameObject.activeInHierarchy) Dots.Visit(tab == 0 ? "e_mile" : "e_mission", tab == 0 ? "event" : "e_day" + selDay);   // 12-01 보고 있는 탭 · 일차의 빨간 점은 끔
            if (tabGachaDot) tabGachaDot.SetActive(Dots.Show("e_mile"));
            if (tabMissionDot) tabMissionDot.SetActive(Dots.Show("e_mission"));
            if (tab == 0) RefreshGacha(e); else RefreshMissions(e);
        }

        static void Set(Text t, string s) { if (t.text != s) t.text = s; }

        void RefreshGacha(EventConfig e)
        {
            Set(coinText, S.eventCoins.ToString("N0", System.Globalization.CultureInfo.InvariantCulture));
            Set(pityText, $"{S.eventPulls} / {e.pity}");
            pityFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(S.eventPulls / (float)e.pity), 1);
            pityFill.enabled = S.eventPulls > 0;
            UIKit.SetOn(pull1, S.eventCoins >= 1);
            UIKit.SetOn(pull10, S.eventCoins >= 10);
            int ad = GM.EventAdLeft;
            Set(UIKit.LabelOf(adBtn), L.F("광고 무료 코인 ({0}/{1})", ad, e.adDaily));
            UIKit.SetOn(adBtn, ad > 0);
            int gl = GM.EventGemCoinsLeft;
            Set(UIKit.LabelOf(gemBtn), L.F("다이아 교환 ({0})", e.gemCost));
            UIKit.SetOn(gemBtn, gl > 0);
            foreach (var c in miles)
            {
                bool got = GM.EventMileClaimed(c.pulls), ready = GM.EventMileReady(c.pulls);
                c.check.SetActive(got);
                c.dot.SetActive(ready);
                c.frame.color = got ? new Color(0.72f, 0.72f, 0.7f) : ready ? new Color(1f, 0.9f, 0.55f) : Color.white;
                c.label.color = ready ? new Color(0.75f, 0.45f, 0.05f) : UIKit.Ink;
            }
        }

        void RefreshMissions(EventConfig e)
        {
            int open = GM.EventOpenDays;
            if (selDay > open) selDay = open;
            for (int i = 0; i < days.Count; i++)
            {
                int d = i + 1;
                bool locked = d > open, done = GM.EventDayDone(d), sel = d == selDay;
                days[i].bg.color = sel ? new Color(1f, 0.82f, 0.4f) : locked ? new Color(0.74f, 0.72f, 0.68f) : done ? new Color(0.62f, 0.85f, 0.55f) : Color.white;
                Set(days[i].label, done ? L.F("{0}일 완료", d) : L.F("{0}일", d));
                days[i].dot.SetActive(!locked && Dots.Show("e_day" + d));
            }
            Set(missionNote, open < e.missionDays ? L.T("앞 일차를 다 깨지 않아도 매일 다음 일차가 열려요") : L.T("14일차까지 모두 열렸어요"));
            for (int i = 0; i < missionRows.Count; i++)
            {
                var m = Tables.EventMissions[i];
                var r = missionRows[i];
                bool got = GM.EventClaimedAt(selDay, i), ready = GM.EventMissionReady(selDay, i);
                int v = GM.EventShowValue(i, selDay), tgt = GM.EventShowTarget(i, selDay);
                string n = m.type == GameManager.EvKill ? L.F("좀비 {0}마리 잡기", tgt.ToString("N0", System.Globalization.CultureInfo.InvariantCulture))
                         : m.type == GameManager.EvLogin ? L.T(m.name) : L.F("{0} {1}회", L.T(m.name), tgt);
                Set(r.name, $"{i + 1}. {n}");
                Set(r.prog, $"{v.ToString("N0", System.Globalization.CultureInfo.InvariantCulture)} / {tgt.ToString("N0", System.Globalization.CultureInfo.InvariantCulture)}");
                float k = Mathf.Clamp01(v / (float)tgt);
                r.fill.enabled = k > 0;
                r.fill.rectTransform.anchorMax = new Vector2(Mathf.Max(k, 0.04f), 1);
                Set(UIKit.LabelOf(r.btn), got ? L.T("완료") : ready ? L.T("받기") : m.type == GameManager.EvLogin ? L.T("내일 접속") : L.T("바로가기"));
                UIKit.SetOn(r.btn, !got && (ready || m.type != GameManager.EvLogin));
            }
            int total = e.missionDays * Tables.EventMissions.Count;
            Set(missionFoot, L.F("열린 일차 {0} / {1} · 받은 미션 코인 {2} / {3}", open, e.missionDays, GM.EventMissionCoins, total));
        }

        public override void Tick()
        {
            if (!GM.EventOn) { Close(); return; }
            if (!Busy) Refresh();
        }

        public override void Close()
        {
            if (anim != null) { StopCoroutine(anim); anim = null; }
            ClearFx();
            base.Close();
        }

        void TapMission(int i)
        {
            if (GM.EventClaimedAt(selDay, i)) return;
            if (GM.EventMissionReady(selDay, i)) { Msg(GM.EventClaimMission(selDay, i)); Refresh(); return; }
            switch (Tables.EventMissions[i].type)
            {
                case GameManager.EvLogin:
                    H.Toast(L.T("내일 접속하면 달성돼요"));
                    break;
                case GameManager.EvKill:
                    Close();
                    H.Toast(L.T("전투에서 좀비를 잡아 주세요"));
                    break;
                case GameManager.EvMine:
                    if (!GM.MineOpen) { H.Toast(GM.LockMsg("mine")); return; }
                    Close(); ConfirmPopup.Dungeon(ConfirmPopup.Kind.Mine);
                    break;
                case GameManager.EvBoss:
                    if (!GM.BossRaidOpen) { H.Toast(GM.LockMsg("boss_raid")); return; }
                    Close(); ConfirmPopup.Dungeon(ConfirmPopup.Kind.Boss);
                    break;
                case GameManager.EvFriend:
                    if (!GM.FriendOpen) { H.Toast(GM.LockMsg("friend")); return; }
                    Close(); H.Open<FriendDungeonPopup>();
                    break;
            }
        }

        void TapMile(int pulls)
        {
            if (Busy) return;
            if (GM.EventMileReady(pulls))
            {
                var got = new List<EventPrize>();
                var err = GM.EventClaimMile(pulls, got);
                if (err != null) { Msg(err); return; }
                AudioManager.Play(AudioManager.Sfx.Victory);
                shown.Clear(); shown.AddRange(got);
                MakeFx(true);
                ShowResult(L.F("누적 {0}회 보상!", pulls));
                Refresh();
                return;
            }
            var names = new List<string>();
            foreach (var m in Tables.EventMiles) if (m.pulls == pulls) names.Add(L.T(m.name));
            H.Toast(L.F("{0}회 보상", pulls) + ": " + string.Join(" + ", names));
        }

        // =====================================================================
        // 뽑기 연출: 코인 투입 → 손잡이 · 흔들림 → 캡슐 배출 → 개봉 → 결과
        // =====================================================================
        public void Pull(int n)
        {
            if (Busy) return;
            var got = new List<EventPrize>();
            var err = GM.EventPull(n, got);
            if (err != null) { Msg(err); return; }
            shown.Clear(); shown.AddRange(got);
            Refresh();
            MakeFx(false);
            anim = StartCoroutine(PlayPull(n));
        }

        /// <summary>시험 · 화면 누름: 연출을 건너뛰고 결과로</summary>
        public void SkipAnim() => skip = true;

        void MakeFx(bool dark)
        {
            ClearFx();
            skip = false;
            fx = UIKit.Rect(transform, "EventFx").Fill();
            var bg = fx.gameObject.AddComponent<Image>();
            bg.color = new Color(0, 0, 0, dark ? 0.85f : 0.001f);
            var b = fx.gameObject.AddComponent<Button>();
            b.transition = Selectable.Transition.None;
            b.onClick.AddListener(SkipAnim);
        }

        void ClearFx()
        {
            ResultOpen = false;
            ResultCells = 0;
            if (fx) Destroy(fx.gameObject);
            fx = null;
            if (hintImg) Destroy(hintImg.gameObject);
            hintImg = null;
            if (machine) machine.rectTransform.anchoredPosition = Vector2.zero;
            if (balls) balls.rectTransform.anchoredPosition = MachineLocal(76 + 180, 128 + 130);
            if (handle) handle.rectTransform.localRotation = Quaternion.identity;
        }

        Vector2 ToFx(Vector2 machinePx)
        {
            var w = machine.rectTransform.parent.TransformPoint(MachineLocal(machinePx.x, machinePx.y));
            return fx.InverseTransformPoint(w);
        }

        IEnumerator Step(float dur, Action<float> f)
        {
            for (float t = 0; t < dur && !skip; t += Time.unscaledDeltaTime)
            {
                f(t / dur);
                yield return null;
            }
            if (!skip) f(1);
        }

        static string BestTier(IEnumerable<EventPrize> l)
        {
            string best = "Common";
            foreach (var p in l)
            {
                if (p.tier == "Jackpot") return "Jackpot";
                if (p.tier == "Rare") best = "Rare";
            }
            return best;
        }

        static Color TierColor(string t) => t == "Jackpot" ? new Color(1f, 0.82f, 0.32f) : t == "Rare" ? new Color(0.74f, 0.58f, 1f) : new Color(0.6f, 0.86f, 1f);

        IEnumerator PlayPull(int n)
        {
            string tier = BestTier(shown), low = tier.ToLowerInvariant();
            var dim = fx.GetComponent<Image>();

            // 1) 코인 투입
            AudioManager.Play(AudioManager.Sfx.Coin);
            int cn = n > 1 ? 3 : 1;
            var coins = new RectTransform[cn];
            Vector2 from = fx.InverseTransformPoint((n > 1 ? pull10 : pull1).transform.position), to = ToFx(new Vector2(384, 446));
            for (int i = 0; i < cn; i++)
            {
                var c = UIKit.Img(fx, Art.Get("Event/event_coin"), new Vector2(92, 92), "FlyCoin");
                c.raycastTarget = false;
                coins[i] = c.rectTransform;
                coins[i].Place(0.5f, 0.5f, from, new Vector2(92, 92), new Vector2(0.5f, 0.5f));
            }
            yield return Step(0.35f + (cn - 1) * 0.08f, u =>
            {
                for (int i = 0; i < cn; i++)
                {
                    float k = Mathf.Clamp01((u * (0.35f + (cn - 1) * 0.08f) - i * 0.08f) / 0.35f);
                    coins[i].anchoredPosition = Vector2.Lerp(from, to, k) + Vector2.up * (Mathf.Sin(k * Mathf.PI) * 150f);
                    coins[i].localScale = Vector3.one * Mathf.Lerp(1f, 0.45f, k);
                    coins[i].gameObject.SetActive(k < 1f);
                }
            });
            foreach (var c in coins) if (c) c.gameObject.SetActive(false);

            // 2) 손잡이 · 통 흔들림 (대박이면 뒤에 금빛 예고)
            Image hint = null;
            if (tier == "Jackpot")
            {
                hint = UIKit.Img(machine.transform.parent, Art.Glow, new Vector2(620, 620), "Hint");
                hint.raycastTarget = false; hint.preserveAspect = false;
                hint.color = new Color(1f, 0.82f, 0.3f, 0f);
                hint.rectTransform.Place(0.5f, 0.5f, Vector2.zero, new Vector2(620, 620), new Vector2(0.5f, 0.5f));
                hint.transform.SetSiblingIndex(0);
                hintImg = hint;
            }
            Vector2 ball0 = MachineLocal(76 + 180, 128 + 130);
            int turns = n > 1 ? 2 : 1, clicks = 0;
            yield return Step(0.6f, u =>
            {
                float e = u * u * (3 - 2 * u);
                handle.rectTransform.localRotation = Quaternion.Euler(0, 0, -360f * turns * e);
                float amp = Mathf.Sin(u * Mathf.PI);
                machine.rectTransform.anchoredPosition = new Vector2(Mathf.Sin(u * 24f) * 6f * amp, 0);
                balls.rectTransform.anchoredPosition = ball0 + new Vector2(0, Mathf.Abs(Mathf.Sin(u * 18f)) * 14f * amp);
                if (hint) hint.color = new Color(1f, 0.82f, 0.3f, Mathf.Clamp01((u - 0.5f) * 2f) * 0.9f);
                if (u * 3 > clicks && clicks < 3) { clicks++; AudioManager.Play(AudioManager.Sfx.UiClick); }
            });
            machine.rectTransform.anchoredPosition = Vector2.zero;
            balls.rectTransform.anchoredPosition = ball0;
            handle.rectTransform.localRotation = Quaternion.identity;

            // 3) 캡슐 배출 → 가운데로
            AudioManager.Play(AudioManager.Sfx.Merge);
            var cap = UIKit.Img(fx, Art.Get("Event/capsule_" + low), new Vector2(270, 270), "Capsule");
            cap.raycastTarget = false;
            Vector2 s0 = ToFx(new Vector2(158, 524)), s1 = new(0, 40);
            cap.rectTransform.Place(0.5f, 0.5f, s0, new Vector2(270, 270), new Vector2(0.5f, 0.5f));
            yield return Step(0.45f, u =>
            {
                cap.rectTransform.anchoredPosition = Vector2.Lerp(s0, s1, u) + Vector2.up * (Mathf.Sin(u * Mathf.PI) * 190f);
                cap.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.25f, 1.15f, u);
                cap.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(u * Mathf.PI * 2) * 12f);
                dim.color = new Color(0, 0, 0, Mathf.Lerp(0.001f, 0.72f, u));
            });
            if (hint) Destroy(hint.gameObject);
            hintImg = null;

            // 4) 부르르 → 팡! 위아래로 갈라짐 + 둥근 빛
            yield return Step(0.15f, u =>
            {
                cap.rectTransform.anchoredPosition = s1 + new Vector2(Mathf.Sin(u * 50f) * 7f, 0);
                cap.rectTransform.localScale = new Vector3(1.15f + Mathf.Sin(u * Mathf.PI) * 0.05f, 1.15f - Mathf.Sin(u * Mathf.PI) * 0.05f, 1);
            });
            if (!skip)
            {
                AudioManager.Play(tier == "Common" ? AudioManager.Sfx.Coin : AudioManager.Sfx.Victory);
                cap.enabled = false;
                var glow = UIKit.Img(fx, Art.Glow, new Vector2(620, 620), "OpenGlow");
                glow.raycastTarget = false; glow.preserveAspect = false;
                glow.rectTransform.Place(0.5f, 0.5f, s1, new Vector2(620, 620), new Vector2(0.5f, 0.5f));
                var top = UIKit.Img(fx, Art.Get($"Event/capsule_{low}_top"), new Vector2(310, 310), "Top");
                var bot = UIKit.Img(fx, Art.Get($"Event/capsule_{low}_bot"), new Vector2(310, 310), "Bot");
                top.raycastTarget = false; bot.raycastTarget = false;
                top.rectTransform.Place(0.5f, 0.5f, s1, new Vector2(310, 310), new Vector2(0.5f, 0.5f));
                bot.rectTransform.Place(0.5f, 0.5f, s1, new Vector2(310, 310), new Vector2(0.5f, 0.5f));
                var col = TierColor(tier);
                Image flash = null;
                if (tier != "Common")
                {
                    flash = UIKit.Plain(fx, new Color(1, 1, 1, 0.8f), "Flash");
                    flash.rectTransform.Fill();
                    flash.raycastTarget = false;
                }
                yield return Step(0.5f, u =>
                {
                    float o = 1 - (1 - u) * (1 - u);
                    top.rectTransform.anchoredPosition = s1 + Vector2.up * (110f * o);
                    top.rectTransform.localRotation = Quaternion.Euler(0, 0, 22f * o);
                    top.color = new Color(1, 1, 1, 1 - u);
                    bot.rectTransform.anchoredPosition = s1 + Vector2.down * (75f * o);
                    bot.rectTransform.localRotation = Quaternion.Euler(0, 0, -15f * o);
                    bot.color = new Color(1, 1, 1, 1 - u);
                    glow.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.3f, 1.8f, o);
                    glow.color = new Color(col.r, col.g, col.b, (1 - u) * 0.95f);
                    if (flash) flash.color = new Color(1, 1, 1, Mathf.Clamp01(1 - u / 0.36f) * 0.8f);
                });
            }
            anim = null;
            if (!fx) yield break;
            for (int i = fx.childCount - 1; i >= 0; i--) Destroy(fx.GetChild(i).gameObject);
            dim.color = new Color(0, 0, 0, 0.85f);
            ShowResult(tier == "Jackpot" ? L.T("대박 당첨!") : tier == "Rare" ? L.T("희귀 획득!") : L.T("획득!"));
            Refresh();
        }

        // =====================================================================
        // 결과
        // =====================================================================
        static Color TierRim(string t) => t == "Jackpot" ? new Color(0.96f, 0.72f, 0.16f) : t == "Rare" ? new Color(0.64f, 0.42f, 0.96f) : new Color(0.76f, 0.66f, 0.54f);
        static Color TierFill(string t) => t == "Jackpot" ? new Color(1f, 0.98f, 0.90f) : t == "Rare" ? new Color(0.98f, 0.96f, 1f) : new Color(1f, 0.992f, 0.972f);
        static Color TierFoot(string t) => t == "Jackpot" ? new Color(0.99f, 0.92f, 0.72f) : t == "Rare" ? new Color(0.92f, 0.87f, 0.99f) : new Color(0.95f, 0.91f, 0.84f);
        static Color TierDivider(string t) => t == "Jackpot" ? new Color(0.88f, 0.62f, 0.14f) : t == "Rare" ? new Color(0.65f, 0.45f, 0.92f) : new Color(0.78f, 0.69f, 0.58f);
        static Color TierTagBg(string t) => t == "Jackpot" ? new Color(0.84f, 0.30f, 0.24f) : t == "Rare" ? new Color(0.50f, 0.30f, 0.84f) : new Color(0.56f, 0.45f, 0.35f);

        /// <summary>진한 갈색 외곽선 + 등급 테두리 + 안쪽 판이 있는 깔끔한 보상 카드 뼈대</summary>
        static RectTransform MakeCardFrame(RectTransform parent, string name, string tier, float outerPx, float rimPx)
        {
            var outer = UIKit.Box(parent, UIKit.Brown, name);
            outer.raycastTarget = false;
            Transform host = outer.transform;
            if (tier != "Common")
            {
                var rim = UIKit.Box(host, TierRim(tier), "Rim");
                rim.raycastTarget = false;
                rim.rectTransform.Fill(outerPx, outerPx, outerPx, outerPx);
                host = rim.transform;
                var inner = UIKit.Box(host, TierFill(tier), "Inner");
                inner.raycastTarget = false;
                inner.rectTransform.Fill(rimPx, rimPx, rimPx, rimPx);
                return inner.rectTransform;
            }
            var body = UIKit.Box(host, TierFill(tier), "Inner");
            body.raycastTarget = false;
            body.rectTransform.Fill(outerPx, outerPx, outerPx, outerPx);
            return body.rectTransform;
        }

        void ShowResult(string head)
        {
            ResultOpen = true;
            skip = false;
            fx.GetComponent<Button>().onClick.RemoveAllListeners();
            bool many = shown.Count > 2;
            Vector2 size = many ? new Vector2(1010, 960) : shown.Count == 2 ? new Vector2(930, 860) : new Vector2(780, 860);

            // 굵고 선명한 게임 기본 창 틀(window_plain) + 안쪽 장식 테두리
            var box = UIKit.KitImg(fx, "window_plain", size, "ResultBox");
            box.rectTransform.Place(0.5f, 0.5f, new Vector2(0, 20), size, new Vector2(0.5f, 0.5f));
            var deco = UIKit.KitImg(box.transform, "outline", size - new Vector2(36, 36), "InnerLine");
            deco.rectTransform.Fill(18, 18, 18, 18);
            deco.color = new Color(0.76f, 0.65f, 0.50f, 0.65f);
            deco.raycastTarget = false;

            var ribbon = UIKit.KitImg(box.transform, "ribbon_red", new Vector2(580, 114), "Ribbon");
            ribbon.rectTransform.Place(0.5f, 1, new Vector2(0, 48), new Vector2(580, 114), new Vector2(0.5f, 1));
            ribbon.raycastTarget = false;
            var ht = UIKit.Fit(UIKit.Label(ribbon.transform, head, 44, Color.white, TextAnchor.MiddleCenter, 3.5f), 24);
            ht.rectTransform.Place(0.5f, 0.5f, new Vector2(0, 8), new Vector2(430, 60), new Vector2(0.5f, 0.5f));

            // 보상 칸들을 감싸는 깔끔한 안쪽 트레이 (경계선 + 살짝 진한 양피지 바탕)
            float trayW = size.x - 62f, trayH = many ? 672f : 576f, trayY = many ? -86f : -92f;
            var trayBorder = UIKit.Box(box.transform, new Color(0.52f, 0.38f, 0.25f), "ResultTrayBorder");
            trayBorder.raycastTarget = false;
            trayBorder.rectTransform.Place(0.5f, 1, new Vector2(0, trayY), new Vector2(trayW, trayH), new Vector2(0.5f, 1));
            var tray = UIKit.Box(trayBorder.transform, new Color(0.95f, 0.90f, 0.80f), "ResultTray");
            tray.raycastTarget = false;
            tray.rectTransform.Fill(4, 4, 4, 4);

            if (many) GridResult(tray.rectTransform);
            else if (shown.Count == 2)
            {
                ResultCard(tray.rectTransform, shown[0], new Vector2(-210, 0), 400, 520);
                ResultCard(tray.rectTransform, shown[1], new Vector2(210, 0), 400, 520);
            }
            else ResultCard(tray.rectTransform, shown[0], Vector2.zero, 510, 520);
            ResultCells = shown.Count;

            var skinPrize = shown.Find(p => p.NewSkin);
            float by = many ? 44 : 40;
            var ok = UIKit.ColorBtn(box.transform, new Color(0.85f, 0.6f, 0.25f), new Vector2(320, 112), L.T("확인"), 42, CloseResult);
            ok.name = "ResultOk";
            ((RectTransform)ok.transform).Place(0.5f, 0, new Vector2(skinPrize != null ? -175 : 0, by), new Vector2(320, 112), new Vector2(0.5f, 0));
            if (skinPrize != null)
            {
                int id = skinPrize.code;
                var eq = UIKit.ColorBtn(box.transform, new Color(0.45f, 0.7f, 0.3f), new Vector2(320, 112), L.T("바로 장착"), 42, () => { Msg(GM.BuySkin(id)); CloseResult(); });
                eq.name = "ResultEquip";
                ((RectTransform)eq.transform).Place(0.5f, 0, new Vector2(175, by), new Vector2(320, 112), new Vector2(0.5f, 0));
            }
        }

        public void CloseResult()
        {
            ClearFx();
            Refresh();
        }

        void ResultCard(RectTransform parent, EventPrize p, Vector2 pos, float w, float h)
        {
            var inner = MakeCardFrame(parent, "Card", p.tier, 5f, 6f);
            var cardRt = (RectTransform)(p.tier != "Common" ? inner.parent.parent : inner.parent);
            cardRt.Place(0.5f, 0.5f, pos, new Vector2(w, h), new Vector2(0.5f, 0.5f));

            // 등급 배지 (위쪽 가운데)
            var tagBorder = UIKit.Box(inner, UIKit.Brown, "TierTag");
            tagBorder.raycastTarget = false;
            tagBorder.rectTransform.Place(0.5f, 1, new Vector2(0, -16), new Vector2(142, 44), new Vector2(0.5f, 1));
            var tagFill = UIKit.Box(tagBorder.transform, TierTagBg(p.tier), "Fill");
            tagFill.raycastTarget = false;
            tagFill.rectTransform.Fill(3, 3, 3, 3);
            string tn = L.T(p.tier == "Jackpot" ? "대박" : p.tier == "Rare" ? "희귀" : "일반");
            var tt = UIKit.Fit(UIKit.Label(tagFill.transform, tn, 26, Color.white, TextAnchor.MiddleCenter, 2), 16);
            tt.rectTransform.Fill(6, 2, 6, 2);

            // 하단 이름 띠 + 구분 경계선
            float footH = 144f;
            var foot = UIKit.Box(inner, TierFoot(p.tier), "Footer");
            foot.raycastTarget = false;
            foot.rectTransform.anchorMin = new Vector2(0, 0);
            foot.rectTransform.anchorMax = new Vector2(1, 0);
            foot.rectTransform.pivot = new Vector2(0.5f, 0);
            foot.rectTransform.offsetMin = new Vector2(4, 4);
            foot.rectTransform.offsetMax = new Vector2(-4, footH);
            var div = UIKit.Plain(inner, TierDivider(p.tier), "Divider");
            div.raycastTarget = false;
            div.rectTransform.anchorMin = new Vector2(0, 0);
            div.rectTransform.anchorMax = new Vector2(1, 0);
            div.rectTransform.pivot = new Vector2(0.5f, 0);
            div.rectTransform.offsetMin = new Vector2(10, footH + 1);
            div.rectTransform.offsetMax = new Vector2(-10, footH + 4);

            // 아이콘 영역 (등급 빛 + 보상 그림)
            float ic = w > 440 ? 246f : 210f;
            var glow = UIKit.Img(inner, Art.Glow, new Vector2(ic * 1.3f, ic * 1.3f), "CardGlow");
            glow.preserveAspect = false; glow.raycastTarget = false;
            var col = TierColor(p.tier);
            glow.color = new Color(col.r, col.g, col.b, p.tier == "Common" ? 0.5f : 0.78f);
            glow.rectTransform.Place(0.5f, 0.5f, new Vector2(0, 44), new Vector2(ic * 1.3f, ic * 1.3f), new Vector2(0.5f, 0.5f));
            PrizePic(inner, p.type, p.code, new Vector2(0, 44), ic, p.dup, p.baseAmount);

            // 이름 + 안내 문구
            string sub = p.dup ? L.T("이미 있어서 다이아로 받았어요") : p.type == "Skin" ? L.T("컬렉션 코스튬에 등록되었습니다") : p.type == "Supply" ? L.T("컬렉션 보급품에 등록되었습니다") : "";
            var nm = UIKit.Fit(UIKit.Label(foot.transform, p.label, w > 440 ? 42 : 34, UIKit.Ink, TextAnchor.MiddleCenter, 0), 20);
            nm.rectTransform.Place(0.5f, 0.5f, new Vector2(0, sub.Length > 0 ? 22 : 0), new Vector2(w - 44, 62), new Vector2(0.5f, 0.5f));
            if (sub.Length > 0)
            {
                var st = UIKit.Fit(UIKit.Label(foot.transform, sub, 24, new Color(0.24f, 0.54f, 0.34f), TextAnchor.MiddleCenter, 0), 15);
                st.rectTransform.Place(0.5f, 0.5f, new Vector2(0, -32), new Vector2(w - 40, 42), new Vector2(0.5f, 0.5f));
            }
        }

        void GridResult(RectTransform parent)
        {
            const int perRow = 5;
            const float cw = 174, chh = 308, gapX = 10, gapY = 16;
            for (int i = 0; i < shown.Count; i++)
            {
                var p = shown[i];
                int row = i / perRow, col = i % perRow;
                var inner = MakeCardFrame(parent, "Cell" + i, p.tier, 4f, 5f);
                var cellRt = (RectTransform)(p.tier != "Common" ? inner.parent.parent : inner.parent);
                cellRt.Place(0.5f, 1, new Vector2((col - (perRow - 1) * 0.5f) * (cw + gapX), -16 - row * (chh + gapY)), new Vector2(cw, chh), new Vector2(0.5f, 1));

                // 하단 이름 띠 + 구분 경계선
                float footH = 98f;
                var foot = UIKit.Box(inner, TierFoot(p.tier), "Footer");
                foot.raycastTarget = false;
                foot.rectTransform.anchorMin = new Vector2(0, 0);
                foot.rectTransform.anchorMax = new Vector2(1, 0);
                foot.rectTransform.pivot = new Vector2(0.5f, 0);
                foot.rectTransform.offsetMin = new Vector2(3, 3);
                foot.rectTransform.offsetMax = new Vector2(-3, footH);
                var div = UIKit.Plain(inner, TierDivider(p.tier), "Divider");
                div.raycastTarget = false;
                div.rectTransform.anchorMin = new Vector2(0, 0);
                div.rectTransform.anchorMax = new Vector2(1, 0);
                div.rectTransform.pivot = new Vector2(0.5f, 0);
                div.rectTransform.offsetMin = new Vector2(6, footH + 1);
                div.rectTransform.offsetMax = new Vector2(-6, footH + 4);

                if (p.tier != "Common")
                {
                    var g = UIKit.Img(inner, Art.Glow, new Vector2(148, 148), "CellGlow");
                    g.preserveAspect = false; g.raycastTarget = false;
                    var tc = TierColor(p.tier);
                    g.color = new Color(tc.r, tc.g, tc.b, 0.75f);
                    g.rectTransform.Place(0.5f, 0.5f, new Vector2(0, 50), new Vector2(148, 148), new Vector2(0.5f, 0.5f));
                }
                PrizePic(inner, p.type, p.code, new Vector2(0, 50), 132, p.dup, p.baseAmount);
                var t = UIKit.Label(foot.transform, p.label, 25, UIKit.Ink, TextAnchor.MiddleCenter, 0);
                t.horizontalOverflow = HorizontalWrapMode.Wrap;
                t.resizeTextForBestFit = true; t.resizeTextMinSize = 15; t.resizeTextMaxSize = 25;
                t.rectTransform.Fill(8, 6, 8, 6);
                t.raycastTarget = false;
            }
        }

        // =====================================================================
        // 상품 그림
        // =====================================================================
        /// <summary>11-24 보상 그림 크기 단계: 다이아 100 이상 = 주머니 · 골드(처치 수) 500 이상 = 상자</summary>
        public static bool Big(string type, double amount) => type == "Gems" ? amount >= 100 : type == "GoldKills" && amount >= 500;

        /// <summary>상품 그림을 parent 가운데 기준 pos 에 size 크기로. dup = 다이아로 대신 받은 칸 · amount = 표의 양 (그림 단계).
        /// 11-24 사용자 "보상 아이콘 이미지 퀄업": 골드 주머니/상자 · 다이아 3알/주머니 · 파편 무더기 · 친구 카드 · 탄약 상자(랜덤 총알) ·
        /// 정해진 총알 = 등급 색 메달 위에 총알 그림 (tools/event_rewards_art.py)</summary>
        public static void PrizePic(RectTransform parent, string type, int id, Vector2 pos, float size, bool dup = false, double amount = 0)
        {
            if (dup) type = "Gems";   // amount = 실제로 받은 다이아 (GiveDup 이 baseAmount 에 넣음 — 11-24 결함 검증: 다이아 50 에 큰 주머니가 나오던 것)
            if (type == "Bullet" || type == "FriendCards" && Tables.Friends.Exists(x => x.id == id))
            {
                // 바탕(메달 · 카드 판) + 그 위에 총알 · 친구 얼굴
                bool bul = type == "Bullet";
                var bg = UIKit.Img(parent, Art.Get(bul ? "Event/reward_medal" : "Event/reward_card"), new Vector2(size, size), "Pic");
                bg.preserveAspect = true; bg.raycastTarget = false;
                bg.rectTransform.Place(0.5f, 0.5f, pos, new Vector2(size, size), new Vector2(0.5f, 0.5f));
                if (bul) bg.color = Color.Lerp(Tables.GradeColor(Tables.GradeOf(id)), Color.white, 0.4f);
                var top = UIKit.Img(bg.transform, bul ? WeaponPopup.TypeIcon(Tables.TypeOf(id)) : FriendIcon(id), new Vector2(size * 0.58f, size * 0.58f), "Top");
                top.preserveAspect = true; top.raycastTarget = false;
                top.rectTransform.Place(0.5f, 0.5f, bul ? Vector2.zero : new Vector2(-size * 0.04f, 0), new Vector2(size * 0.58f, size * 0.58f), new Vector2(0.5f, 0.5f));
                if (!bul) top.rectTransform.localRotation = Quaternion.Euler(0, 0, 4);   // 앞 카드 기울기
                return;
            }
            if (type == "RandBullet")
            {
                // 탄약 상자 + 왼쪽 위 등급 글자 (id = 등급)
                var box = UIKit.Img(parent, Art.Get("Event/reward_ammo"), new Vector2(size, size), "Pic");
                box.preserveAspect = true; box.raycastTarget = false;
                box.rectTransform.Place(0.5f, 0.5f, pos, new Vector2(size, size), new Vector2(0.5f, 0.5f));
                var gt = UIKit.Label(box.transform, Tables.GradeName(id), Mathf.RoundToInt(size * 0.3f), Tables.GradeColor(id), TextAnchor.MiddleLeft, 3);
                gt.rectTransform.Place(0, 1, new Vector2(size * 0.02f, -size * 0.02f), new Vector2(size * 0.7f, size * 0.34f), new Vector2(0, 1));
                gt.raycastTarget = false;
                return;
            }
            if (type == "Skin")
            {
                int art = Art.ArtSkin(id);
                var pic = UIKit.Img(parent, Art.Char(art)[4], new Vector2(size, size), "Pic");
                pic.raycastTarget = false;
                pic.rectTransform.Place(0.5f, 0.5f, pos, new Vector2(size, size), new Vector2(0.5f, 0.5f));
                SkinPopup.AddGun(pic.rectTransform, art, size);
                return;
            }
            Sprite s = type switch
            {
                "Supply" => SupplyIcon(id),
                "Gems" => Art.Get(Big(type, amount) ? "Event/reward_gem_l" : "Event/reward_gem_s"),
                "RiftShards" => Art.Get("Event/reward_shard"),
                "GoldKills" => Art.Get(Big(type, amount) ? "Event/reward_gold_l" : "Event/reward_gold_s"),
                "FriendCards" => Art.Get("Event/reward_cards"),
                _ => Art.Get("Event/event_coin"),
            };
            var im = UIKit.Img(parent, s, new Vector2(size, size), "Pic");
            im.preserveAspect = true;
            im.raycastTarget = false;
            im.rectTransform.Place(0.5f, 0.5f, pos, new Vector2(size, size), new Vector2(0.5f, 0.5f));
        }

        static Sprite SupplyIcon(int id)
        {
            var r = Tables.Supplies.Find(x => x.id == id);
            return r != null ? SupplyPopup.Icon(r) : Art.Get("Event/event_coin");
        }

        static Sprite FriendIcon(int id)
        {
            var r = Tables.Friends.Find(x => x.id == id);
            return r != null ? FriendPopup.Icon(r) : Art.Get("Friend/friend_card");
        }

        /// <summary>표의 비중 → "0.5%" (합이 100 이 아니어도 실제 확률로)</summary>
        public static string Pct(EventPoolRow r)
        {
            if (r == null) return "";
            double sum = 0;
            foreach (var x in Tables.EventPool) sum += x.weight;
            return (r.weight / sum * 100).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + "%";
        }
    }

    /// <summary>확률 정보: 상품 전체 확률 + 누적 보상</summary>
    public class EventRatePopup : Popup
    {
        /// <summary>% 글자 (작은 확률도 보이게 소수 둘째 자리까지)</summary>
        public static string Pct2(double p) => p.ToString("0.0#", System.Globalization.CultureInfo.InvariantCulture) + "%";
        /// <summary>열 때마다 지금 값(친구 던전 단계 등)으로 다시 만듦</summary>
        public override void Open() { for (int i = content.childCount - 1; i >= 0; i--) DestroyImmediate(content.GetChild(i).gameObject); Build(); base.Open(); }


        protected override Vector2 Size => new(940, 1560);
        protected override string Title => "확률 정보";
        protected override bool PillTitle => true;

        protected override void Build()
        {
            var scroll = SkinPopup.MakeScroll(content, new Vector2(0, -6), new Vector2(850, 1380), out var inner);
            scroll.movementType = ScrollRect.MovementType.Clamped;
            float y = -6;
            void Head(string s)
            {
                var t = UIKit.Label(inner, s, 34, UIKit.Ink, TextAnchor.MiddleLeft, 0);
                t.rectTransform.Place(0.5f, 1, new Vector2(0, y), new Vector2(810, 52), new Vector2(0.5f, 1));
                y -= 58;
            }
            void Line(string a, string b, Color c)
            {
                var r = UIKit.Box(inner, new Color(1f, 0.97f, 0.9f), "Line");
                r.rectTransform.Place(0.5f, 1, new Vector2(0, y), new Vector2(810, 62), new Vector2(0.5f, 1));
                r.raycastTarget = false;
                var l = UIKit.Fit(UIKit.Label(r.transform, a, 30, UIKit.Ink, TextAnchor.MiddleLeft, 0), 18);
                l.rectTransform.Place(0, 0.5f, new Vector2(20, 0), new Vector2(560, 50), new Vector2(0, 0.5f));
                var v = UIKit.Fit(UIKit.Label(r.transform, b, 30, c, TextAnchor.MiddleRight, 0), 18);
                v.rectTransform.Place(1, 0.5f, new Vector2(-20, 0), new Vector2(220, 50), new Vector2(1, 0.5f));
                y -= 68;
            }
            Head(L.T("캡슐 뽑기 확률"));
            foreach (var r in Tables.EventPool)
            {
                var c = r.tier == "Jackpot" ? new Color(0.8f, 0.3f, 0.2f) : r.tier == "Rare" ? new Color(0.5f, 0.33f, 0.8f) : new Color(0.25f, 0.5f, 0.7f);
                string amt = r.type == "Gems" || r.type == "RiftShards" ? $" {r.amount:0}" : r.type == "FriendCards" ? " " + L.F("{0}장", r.amount.ToString("0")) : "";
                Line(L.T(r.tier == "Jackpot" ? "대박" : r.tier == "Rare" ? "희귀" : "일반") + " · " + L.T(r.name) + amt, EventPopup.Pct(r), c);
            }
            y -= 10;
            Head(L.T("누적 뽑기 보상 (확정)"));
            foreach (var m in Tables.EventMiles) Line(L.T(m.name), L.F("{0}회", m.pulls), new Color(0.3f, 0.55f, 0.3f));
            // 11-24 결함 검증 의견 "추천대로": 랜덤 총알 종류별 · 친구 카드 친구별 확률 (뽑을 때와 같은 비중)
            var grades = new List<int>();
            foreach (var r in Tables.EventPool) if (r.type == "RandBullet" && !grades.Contains(r.rewardId)) grades.Add(r.rewardId);
            foreach (int g in grades)
            {
                y -= 10;
                Head(L.F("{0} 랜덤 총알 종류", Tables.GradeName(g)));
                foreach (var kv in Tables.TypeRates(g)) Line(Tables.WeaponName(kv.Key), Pct2(kv.Value), new Color(0.5f, 0.33f, 0.8f));
            }
            var fr = Tables.EventPool.Find(r => r.type == "FriendCards");
            if (fr != null)
            {
                y -= 10;
                var gm = GameManager.I; var s = SaveData.Cur;
                int lv = Math.Max(1, s.friendBest);
                Head(L.T("카피친구 랜덤 카드") + " · " + L.F("친구 던전 Lv.{0} 기준", lv));
                var pool = gm.FriendOpen ? Tables.FriendsAt(lv) : null;
                if (pool == null || pool.Count == 0) Line(L.T("친구 던전이 열리기 전"), L.T("다이아") + " " + ShopPopup.GemN(fr.dupGems), new Color(0.25f, 0.5f, 0.7f));
                else
                {
                    double sum = 0; foreach (var f in pool) sum += f.weight;
                    foreach (var f in pool) Line(L.T(f.name), Pct2(sum > 0 ? f.weight / sum * 100 : 0), new Color(0.25f, 0.5f, 0.7f));
                }
            }
            y -= 8;
            var note = UIKit.Label(inner, L.T("이미 가진 코스튬 · 보급품, 아직 열리지 않은 콘텐츠의 상품은 다이아로 대신 지급됩니다."), 26, UIKit.Ink, TextAnchor.UpperLeft, 0);
            note.horizontalOverflow = HorizontalWrapMode.Wrap;
            note.rectTransform.Place(0.5f, 1, new Vector2(0, y), new Vector2(810, 80), new Vector2(0.5f, 1));
            y -= 90;
            inner.sizeDelta = new Vector2(0, -y);
        }
    }

    /// <summary>다이아 → 코인 교환</summary>
    public class EventCoinPopup : Popup
    {
        protected override Vector2 Size => new(860, 720);
        protected override string Title => "다이아 교환";
        protected override bool PillTitle => true;
        Text info;
        Button one, ten;

        protected override void Build()
        {
            info = UIKit.Label(content, "", 36, UIKit.Ink, TextAnchor.MiddleCenter, 0);
            info.horizontalOverflow = HorizontalWrapMode.Wrap;
            info.rectTransform.Fill(0, 150, 0, 20);
            one = UIKit.ColorBtn(content, new Color(0.3f, 0.55f, 0.95f), new Vector2(340, 124), "", 34, () => Buy(1));
            ((RectTransform)one.transform).Place(0.5f, 0, new Vector2(-180, 10), new Vector2(340, 124), new Vector2(0.5f, 0));
            ten = UIKit.ColorBtn(content, new Color(0.3f, 0.55f, 0.95f), new Vector2(340, 124), "", 34, () => Buy(10));
            ((RectTransform)ten.transform).Place(0.5f, 0, new Vector2(180, 10), new Vector2(340, 124), new Vector2(0.5f, 0));
        }

        void Buy(int n)
        {
            var e = Tables.Event;
            if (e != null && S.gems < n * (double)e.gemCost) { Close(); ShopPopup.GemShort(n * (double)e.gemCost); return; }
            Msg(GM.EventBuyCoins(n));
            Refresh();
            if (H.Get<EventPopup>()) H.Get<EventPopup>().Refresh();
        }

        public override void Refresh()
        {
            var e = Tables.Event;
            if (e == null || !info) return;
            int left = GM.EventGemCoinsLeft;
            info.text = L.F("코인 1개 = 다이아 {0}", e.gemCost) + "\n\n" + L.F("보유 다이아 {0}", ShopPopup.GemN(S.gems)) + "\n" + L.F("교환 가능 {0}개", left);
            UIKit.LabelOf(one).text = L.T("코인") + " 1\n<size=26>" + L.T("다이아") + " " + ShopPopup.GemN(e.gemCost) + "</size>";
            UIKit.LabelOf(ten).text = L.T("코인") + " 10\n<size=26>" + L.T("다이아") + " " + ShopPopup.GemN(e.gemCost * 10) + "</size>";
            UIKit.SetOn(one, left >= 1);
            UIKit.SetOn(ten, left >= 10);
        }
    }
}

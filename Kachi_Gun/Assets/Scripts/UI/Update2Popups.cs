using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace KachiGun
{
    /// <summary>
    /// 11-20 2차 업데이트 창 (업데이트/2차 업데이트/2차_업데이트_기획서.md 3장 — 아래 버튼 수는 그대로, 창 안 탭으로):
    ///   [총알] = 총알 | 유물 · [컬렉션] = 코스튬 | 카피친구 | 보급품 | 도감(좀비 도감 ↔ 전술 연구소) · [던전] = 친구 던전 | 차원 균열
    /// 탭마다 다른 창(같은 크기)이라 탭을 누르면 같은 자리에서 내용만 바뀌어 보임 (CollectionTabs 와 같은 방식)
    /// </summary>
    public class PopupTabs
    {
        public const float H = 100f;
        public struct Tab { public string name, unlock; public Func<Popup> open; public Func<bool> dot; }

        public static Tab[] Weapon => new[]
        {
            new Tab { name = "총알", unlock = "weapon", open = () => HUD.I.Open<WeaponPopup>() },
            new Tab { name = "시너지", unlock = "synergy", open = () => HUD.I.Open<SynergyListPopup>() },   // 11-20 2차 수정: 총알 조합 정보 탭
            new Tab { name = "유물", unlock = "relic", open = () => HUD.I.Open<RelicPopup>(), dot = () => Dots.Show("relic") },
        };
        public static Tab[] Dungeon => new[]
        {
            new Tab { name = "친구 던전", unlock = "friend", open = () => HUD.I.Open<FriendDungeonPopup>(), dot = () => Dots.Show("d_friend") },
            new Tab { name = "차원 균열", unlock = "rift", open = () => HUD.I.Open<RiftPopup>(), dot = () => Dots.Show("d_rift") },
        };

        readonly Tab[] tabs;
        readonly List<(Button b, Image lk, GameObject dot)> btns = new();
        PopupTabs(Tab[] t) { tabs = t; }

        /// <summary>창 판(panel) 위쪽, 내용(content) 바로 위에 탭 줄 (Popup.TabsOff = H)</summary>
        public static PopupTabs Build(RectTransform panel, Tab[] tabs, int cur, Popup self)
        {
            var t = new PopupTabs(tabs);
            float tw = Mathf.Min(300, 860f / tabs.Length - 12);
            for (int k = 0; k < tabs.Length; k++)
            {
                int i = k;
                bool sel = i == cur;
                float th = sel ? 92 : 78;
                var b = UIKit.ColorBtn(panel, new Color(0.55f, 0.36f, 0.22f), new Vector2(tw, th), L.T(tabs[i].name), sel ? 38 : 34, () => t.Go(i, self));
                b.name = "Tab_" + tabs[i].unlock;
                UIKit.Fit(UIKit.LabelOf(b), 20);
                ((RectTransform)b.transform).Place(0.5f, 1, new Vector2((i - (tabs.Length - 1) * 0.5f) * (tw + 12), sel ? -98 : -112), new Vector2(tw, th), new Vector2(0.5f, 1));
                if (!sel) { b.GetComponent<Image>().color = new Color(0.7f, 0.66f, 0.6f); var tl = UIKit.LabelOf(b); if (tl) tl.color = new Color(1, 1, 1, 0.8f); }
                var lk = UIKit.KitImg(b.transform, "lock", new Vector2(26, 37), "Lock");
                lk.rectTransform.Place(1, 0.5f, new Vector2(-22, 0), new Vector2(26, 37), new Vector2(0.5f, 0.5f));
                lk.raycastTarget = false;
                var dot = UIKit.KitImg(b.transform, "badge", new Vector2(34, 34), "Dot");
                dot.rectTransform.Place(1, 1, new Vector2(8, 8), new Vector2(34, 34), new Vector2(1, 1));
                dot.raycastTarget = false;
                t.btns.Add((b, lk, dot.gameObject));
            }
            t.Refresh();
            return t;
        }

        public void Refresh()
        {
            var gm = GameManager.I;
            for (int i = 0; i < btns.Count; i++)
            {
                bool open = gm.Unlocked(tabs[i].unlock);
                btns[i].lk.gameObject.SetActive(!open);
                btns[i].dot.SetActive(open && tabs[i].dot != null && tabs[i].dot());
            }
        }

        void Go(int i, Popup self)
        {
            var gm = GameManager.I;
            if (!gm.Unlocked(tabs[i].unlock)) { HUD.I.Toast(gm.LockMsg(tabs[i].unlock)); return; }
            if (self) self.Close();
            var p = tabs[i].open();
            if (p) p.panel.localScale = Vector3.one;   // 탭을 바꿀 땐 창이 다시 커지는 효과 없이
        }
    }

    /// <summary>모양 공통 (유물 · 연구 아이콘 · 등급 색)</summary>
    public static class U2
    {
        public static Color GradeColor(string g) => g switch { "Legend" => new Color(1f, 0.78f, 0.25f), "Epic" => new Color(0.76f, 0.52f, 1f), _ => new Color(0.45f, 0.72f, 1f) };
        public static string GradeName(string g) => L.T(g switch { "Legend" => "전설", "Epic" => "영웅", _ => "희귀" });
        public static Sprite Icon(string folder, string name) =>
            !string.IsNullOrEmpty(name) && Resources.Load<Texture2D>("Art/" + folder + "/" + name) != null ? Art.Get(folder + "/" + name) : Art.Get("UI/icon_gem");
        public static Sprite RelicIcon(RelicRow r) => Icon("Relic", r.icon);
        /// <summary>11-20 2차 수정 "유물 테두리 깔끔하게 · 잘 보이게": 등급 색 연한 바탕 + 굵은 등급 색 테두리 두 겹 (안쪽 흰 선)</summary>
        public static Image GradeTile(Transform parent, string grade, float size, string name)
        {
            var t = UIKit.KitImg(parent, "slot_light", new Vector2(size, size), name);
            t.raycastTarget = false;
            var o = UIKit.KitImg(t.transform, "outline", new Vector2(size, size), "Grade"); o.rectTransform.Fill(-4, -4, -4, -4); o.raycastTarget = false;
            var o2 = UIKit.KitImg(t.transform, "outline", new Vector2(size, size), "Grade2"); o2.rectTransform.Fill(3, 3, 3, 3); o2.raycastTarget = false;
            SetGrade(t, grade);
            return t;
        }
        public static void SetGrade(Image tile, string grade)
        {
            var c = GradeColor(grade);
            tile.color = Color.Lerp(Color.white, c, 0.28f);
            var o = tile.transform.Find("Grade")?.GetComponent<Image>(); if (o) o.color = c;
            var o2 = tile.transform.Find("Grade2")?.GetComponent<Image>(); if (o2) o2.color = new Color(1, 1, 1, 0.75f);
        }
        public static Sprite Shard => Icon("Relic", "shard");
        /// <summary>그 레벨의 유물 설명 (값 넣음)</summary>
        public static string RelicDesc(RelicRow r, int lv)
        {
            int l = Math.Max(1, lv);
            return L.F(r.desc, Tables.RelicVal(r, l).ToString("0.#"), Tables.RelicVal2(r, l).ToString("0.#"), Tables.RelicVal3(r, l).ToString("0.#"));
        }
        public static string ResDesc(ResearchRow r, int lv) => L.F(r.desc, Tables.ResearchVal(r, lv).ToString("0.#"), Tables.ResearchVal2(r, lv).ToString("0.#"));
        /// <summary>연구 짧은 글 (Research_Tree Short · 위 합계 상자 · 줄 둘째 줄)</summary>
        public static string ResShort(ResearchRow r, int lv) => L.F(string.IsNullOrEmpty(r.shortDesc) ? r.desc : r.shortDesc, Tables.ResearchVal(r, lv).ToString("0.#"), Tables.ResearchVal2(r, lv).ToString("0.#"));

        /// <summary>11-20 수정_01 "능력치가 보이는 팝업은 항목별로 깔끔하게 · 네모 박스 안에": 옅은 바탕 + 테두리 + 왼쪽 위 작은 제목 + 본문</summary>
        public static Text InfoBox(RectTransform parent, string head, float y, float w, float h, string name, Color? tint = null)
        {
            var b = UIKit.Box(parent, tint ?? new Color(1f, 0.97f, 0.9f), name);
            b.rectTransform.Place(0.5f, 1, new Vector2(0, y), new Vector2(w, h), new Vector2(0.5f, 1));
            var ln = UIKit.KitImg(b.transform, "outline", new Vector2(w, h), "Line"); ln.rectTransform.Fill(); ln.color = new Color(0.78f, 0.6f, 0.4f); ln.raycastTarget = false;
            var ht = UIKit.Label(b.transform, head, 24, new Color(0.62f, 0.4f, 0.2f), TextAnchor.UpperLeft, 0);
            ht.name = "Head";
            ht.rectTransform.Place(0, 1, new Vector2(26, -12), new Vector2(w - 52, 30), new Vector2(0, 1));
            // 11-20 의견 "상자 안 글자는 상하좌우 여백을 주며 잘 정렬": 제목 아래 가는 선 · 본문은 왼쪽 28 · 오른쪽 28 · 위(제목 아래) 14 · 아래 16 여백, 가운데 줄 맞춤
            var sep = UIKit.Plain(b.transform, new Color(0.78f, 0.6f, 0.4f, 0.45f), "Sep");
            sep.rectTransform.Place(0.5f, 1, new Vector2(0, -46), new Vector2(w - 52, 2), new Vector2(0.5f, 0.5f)); sep.raycastTarget = false;
            var t = UIKit.Label(b.transform, "", 30, UIKit.Ink, TextAnchor.MiddleLeft, 0);
            t.name = "Body";
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.resizeTextForBestFit = true; t.resizeTextMinSize = 16; t.resizeTextMaxSize = 30;
            t.lineSpacing = 1.12f;
            t.rectTransform.Fill(28, 16, 28, 60);
            return t;
        }
        public static void SetHead(Text body, string head) { var h = body.transform.parent.Find("Head")?.GetComponent<Text>(); if (h) h.text = head; }
    }

    // =====================================================================
    // 시너지 목록 (총알 창 시너지 띠를 누르면)
    // =====================================================================
    public class SynergyListPopup : Popup
    {
        // 11-20 2차 수정: [총알] 창의 2번째 탭 (같은 크기 · 같은 노란 제목)
        protected override Vector2 Size => new(1010, 1590 + WeaponPopup.TabH + WeaponPopup.SynH);
        protected override string Title => "분대 시너지";
        protected override bool PillTitle => true;
        protected override float TabsOff => WeaponPopup.TabH;
        PopupTabs tabs;
        Text head;
        readonly List<(SynergyRow r, Image bg)> rows = new();
        readonly List<GameObject> glows = new();

        protected override void Build()
        {
            tabs = PopupTabs.Build(panel, PopupTabs.Weapon, 1, this);
            head = UIKit.Fit(UIKit.Label(content, "", 32, UIKit.Ink, TextAnchor.MiddleCenter, 0), 18);
            head.rectTransform.Place(0.5f, 1, new Vector2(0, -6), new Vector2(900, 120), new Vector2(0.5f, 1));
            // 11-20 수정_01 "시너지 SSS 등급 총알부터 적용 가능합니다 문구" — 맨 아래 붉은 상자
            var nb = UIKit.Box(content, new Color(1f, 0.9f, 0.82f), "SssNote");
            nb.rectTransform.Place(0.5f, 0, new Vector2(0, 14), new Vector2(900, 64), new Vector2(0.5f, 0));
            var nl = UIKit.KitImg(nb.transform, "outline", new Vector2(900, 64), "Line"); nl.rectTransform.Fill(); nl.color = new Color(0.85f, 0.4f, 0.3f); nl.raycastTarget = false;
            var nt = UIKit.Fit(UIKit.Label(nb.transform, L.F("시너지는 {0} 등급 총알부터 적용 가능합니다 (장착 3칸 모두)", Tables.GradeName(Tactics.MinGrade)), 30, new Color(0.7f, 0.22f, 0.15f), TextAnchor.MiddleCenter, 0), 18);
            nt.rectTransform.Fill(12, 4, 12, 4);
            var list = new List<SynergyRow>(Tables.Synergies);
            list.Sort((a, b) => b.priority.CompareTo(a.priority));
            for (int i = 0; i < list.Count; i++)
            {
                var r = list[i];
                var bg = UIKit.Row(content, "Syn_" + r.id);
                bg.rectTransform.Place(0.5f, 1, new Vector2(0, -132 - i * 127), new Vector2(900, 119), new Vector2(0.5f, 1));
                var nm = UIKit.Fit(UIKit.Label(bg.transform, $"{L.T(r.name)}  <size=26><color=#f5e2b8>{Cond(r)}</color></size>", 34, Color.white, TextAnchor.MiddleLeft, 3), 18);
                nm.rectTransform.Place(0, 0.5f, new Vector2(28, 22), new Vector2(810, 48), new Vector2(0, 0.5f));
                var ds = UIKit.Fit(UIKit.Label(bg.transform, Tactics.SynText(r, false), 26, UIKit.Cream, TextAnchor.MiddleLeft, 2), 16);
                ds.rectTransform.Place(0, 0.5f, new Vector2(28, -26), new Vector2(810, 40), new Vector2(0, 0.5f));
                var gl = UIKit.KitImg(bg.transform, "outline", new Vector2(900, 119), "ActiveGlow");   // 11-20 수정_01 켜진 시너지 = 금색 테두리
                gl.rectTransform.Fill(-6, -6, -6, -6); gl.color = new Color(1f, 0.78f, 0.2f); gl.raycastTarget = false;
                gl.gameObject.SetActive(false);
                glows.Add(gl.gameObject);
                rows.Add((r, bg));
            }
        }

        /// <summary>조건 글: 단발 x3 · 미사일 + 레이저 + 아무거나 · 단발 + 관통 + 레이저 · 서로 다른 탄종 3개</summary>
        public static string Cond(SynergyRow r)
        {
            string J(IEnumerable<string> l) { var o = new List<string>(); foreach (var x in l) o.Add(Tables.TypeLabel(x)); return string.Join(" + ", o); }
            return r.rule switch
            {
                "Same" => $"{Tables.TypeLabel(r.types.Length > 0 ? r.types[0] : "")} x3",
                "Has" => J(r.types) + " + " + L.T("아무거나"),
                "Set" => J(r.types),
                _ => L.T("서로 다른 탄종 3개"),
            };
        }

        public override void Refresh()
        {
            tabs?.Refresh();
            var act = Tactics.Active;
            var near = act == null ? Tactics.Match(S.slots, true) : null;   // 조합은 맞는데 등급이 모자람
            head.text = !Tactics.SynergyOpen ? GM.LockMsg("synergy")
                      : (act != null ? L.F("지금: {0}", $"<color=#B07A10>{L.T(act.name)}</color>")
                         : near != null ? L.F("지금: {0} — 세 칸 모두 {1} 등급 이상이면 켜짐", $"<color=#9a8a7a>{L.T(near.name)}</color>", Tables.GradeName(Tactics.MinGrade)) : L.T("지금: 없음")) + "\n<size=26>" +
                        L.F("장착 3칸 탄종 조합 · {0} 등급 이상 3칸 · 여러 개가 맞으면 위쪽 하나만", Tables.GradeName(Tactics.MinGrade)) + "</size>";
            for (int i = 0; i < rows.Count; i++)
            {
                bool on = act != null && act.id == rows[i].r.id;
                rows[i].bg.color = on ? new Color(1f, 0.9f, 0.55f) : Color.white;
                glows[i].SetActive(on);
            }
        }
    }

    // =====================================================================
    // 유물 (총알 창 [유물] 탭)
    // =====================================================================
    public class RelicPopup : Popup
    {
        protected override string[] DotKeys => new[] { "weapon", "relic" };   // 12-01
        protected override Vector2 Size => new(1010, 1590 + WeaponPopup.TabH + WeaponPopup.SynH);
        protected override string Title => "유물";
        protected override bool PillTitle => true;
        protected override float TabsOff => WeaponPopup.TabH;
        PopupTabs tabs;
        Text shardText, ownText;
        readonly List<(Image bg, Image icon, Text name, GameObject lk)> slotViews = new();
        class Cell { public RelicRow r; public Image bg, icon, fill; public Text name, lv, pieces; public GameObject dot; }
        readonly List<Cell> cells = new();
        Button adBtn, oneBtn, tenBtn;

        protected override void Build()
        {
            tabs = PopupTabs.Build(panel, PopupTabs.Weapon, 2, this);
            // 파편 · 전설 확정
            var top = UIKit.Row(content, "ShardRow", true);
            top.rectTransform.Place(0.5f, 1, new Vector2(0, -6), new Vector2(920, 84), new Vector2(0.5f, 1));
            var si = UIKit.Img(top.transform, U2.Shard, new Vector2(62, 62), "Shard");
            si.rectTransform.Place(0, 0.5f, new Vector2(24, 2), new Vector2(62, 62), new Vector2(0, 0.5f));
            shardText = UIKit.Fit(UIKit.Label(top.transform, "", 32, Color.white, TextAnchor.MiddleLeft, 2), 18);
            shardText.rectTransform.Place(0, 0.5f, new Vector2(96, 2), new Vector2(800, 60), new Vector2(0, 0.5f));
            // 11-20 2차 수정 "보유 효과는 잘 보이게 — 균열의 파편 아래 상자"
            var ob = UIKit.Box(content, new Color(0.98f, 0.86f, 0.55f), "OwnBox");
            ob.rectTransform.Place(0.5f, 1, new Vector2(0, -98), new Vector2(920, 66), new Vector2(0.5f, 1));
            var obl = UIKit.KitImg(ob.transform, "outline", new Vector2(920, 66), "Line"); obl.rectTransform.Fill(); obl.color = new Color(0.75f, 0.5f, 0.2f); obl.raycastTarget = false;
            ownText = UIKit.Fit(UIKit.Label(ob.transform, "", 32, UIKit.Ink, TextAnchor.MiddleCenter, 0), 18);
            ownText.rectTransform.Fill(14, 4, 14, 4);

            // 장착 칸 4개
            for (int i = 0; i < SaveData.RelicSlotCount; i++)
            {
                int si2 = i;
                var bg = UIKit.KitImg(content, "slot", new Vector2(190, 190), "RelicSlot" + i);
                bg.rectTransform.Place(0.5f, 1, new Vector2((i - 1.5f) * 220, -176), new Vector2(180, 180), new Vector2(0.5f, 1));
                var ic = UIKit.Img(bg.transform, null, new Vector2(150, 150), "Icon");
                ic.rectTransform.Place(0.5f, 0.5f, Vector2.zero, new Vector2(150, 150), new Vector2(0.5f, 0.5f));
                ic.raycastTarget = false;
                var lk = UIKit.KitImg(bg.transform, "lock", new Vector2(44, 63), "Lock");
                lk.rectTransform.Place(0.5f, 0.5f, new Vector2(0, 8), new Vector2(44, 63), new Vector2(0.5f, 0.5f));
                lk.raycastTarget = false;
                var nm = UIKit.Fit(UIKit.Label(content, "", 24, UIKit.Ink, TextAnchor.MiddleCenter, 0), 14);
                nm.rectTransform.Place(0.5f, 1, new Vector2((i - 1.5f) * 220, -376), new Vector2(210, 34), new Vector2(0.5f, 0.5f));
                var b = bg.gameObject.AddComponent<Button>();
                b.transition = Selectable.Transition.None;
                b.onClick.AddListener(() => TapSlot(si2));
                slotViews.Add((bg, ic, nm, lk.gameObject));
            }

            // 유물 12종 (4 x 3)
            const int cols = 4; const float cw = 216, ch = 290, gap = 10;
            for (int i = 0; i < Tables.Relics.Count; i++)
            {
                var r = Tables.Relics[i];
                int x = i % cols, y = i / cols;
                var c = new Cell { r = r };
                c.bg = UIKit.Row(content, "Relic_" + r.id);
                c.bg.rectTransform.Place(0.5f, 1, new Vector2((x - (cols - 1) * 0.5f) * (cw + gap), -400 - y * (ch + gap)), new Vector2(cw, ch), new Vector2(0.5f, 1));
                var fr = U2.GradeTile(c.bg.transform, r.grade, 150, "Frame");
                fr.rectTransform.Place(0.5f, 1, new Vector2(0, -8), new Vector2(150, 150), new Vector2(0.5f, 1));
                c.icon = UIKit.Img(fr.transform, U2.RelicIcon(r), new Vector2(124, 124), "Icon");
                c.icon.rectTransform.Place(0.5f, 0.5f, Vector2.zero, new Vector2(124, 124), new Vector2(0.5f, 0.5f));
                c.icon.raycastTarget = false;
                c.name = UIKit.Fit(UIKit.Label(c.bg.transform, L.T(r.name), 25, Color.white, TextAnchor.MiddleCenter, 2), 14);
                c.name.rectTransform.Place(0.5f, 1, new Vector2(0, -172), new Vector2(cw - 12, 34), new Vector2(0.5f, 0.5f));
                c.lv = UIKit.Fit(UIKit.Label(c.bg.transform, "", 24, UIKit.Cream, TextAnchor.MiddleCenter, 2), 14);
                c.lv.rectTransform.Place(0.5f, 1, new Vector2(0, -204), new Vector2(cw - 12, 30), new Vector2(0.5f, 0.5f));
                var bar = UIKit.Plain(c.bg.transform, new Color(0.25f, 0.16f, 0.1f, 0.85f), "Bar");
                bar.rectTransform.Place(0.5f, 0, new Vector2(0, 18), new Vector2(cw - 30, 40), new Vector2(0.5f, 0));
                c.fill = UIKit.Plain(bar.transform, new Color(0.55f, 0.8f, 0.95f), "Fill");
                c.fill.rectTransform.anchorMin = Vector2.zero; c.fill.rectTransform.anchorMax = new Vector2(0, 1);
                c.fill.rectTransform.pivot = new Vector2(0, 0.5f);
                c.fill.rectTransform.offsetMin = new Vector2(3, 3); c.fill.rectTransform.offsetMax = new Vector2(3, -3);
                c.pieces = UIKit.Fit(UIKit.Label(bar.transform, "", 24, Color.white, TextAnchor.MiddleCenter, 2), 14);
                c.pieces.rectTransform.Fill();
                var dot = UIKit.KitImg(c.bg.transform, "badge", new Vector2(32, 32), "Dot");
                dot.rectTransform.Place(1, 1, new Vector2(6, 6), new Vector2(32, 32), new Vector2(1, 1));
                dot.raycastTarget = false;
                c.dot = dot.gameObject;
                var b = c.bg.gameObject.AddComponent<Button>();
                b.transition = Selectable.Transition.None;
                int k = i;
                b.onClick.AddListener(() => RelicInfoPopup.Show(k));
                cells.Add(c);
            }

            // 소환 버튼
            adBtn = UIKit.KitBtn(content, "btn_green", new Vector2(280, 124), " ", 32, () => Msg(GM.AdShards(() => Refresh())), "RelicAd");
            ((RectTransform)adBtn.transform).Place(0.5f, 0, new Vector2(-300, 12), new Vector2(280, 124), new Vector2(0.5f, 0));
            UIKit.Fit(UIKit.LabelOf(adBtn), 18);
            oneBtn = UIKit.KitBtn(content, "btn_green", new Vector2(280, 124), " ", 32, () => Pull(1), "RelicOne");
            ((RectTransform)oneBtn.transform).Place(0.5f, 0, new Vector2(0, 12), new Vector2(280, 124), new Vector2(0.5f, 0));
            UIKit.Fit(UIKit.LabelOf(oneBtn), 18);
            tenBtn = UIKit.KitBtn(content, "btn_green", new Vector2(280, 124), " ", 32, () => Pull(10), "RelicTen");
            ((RectTransform)tenBtn.transform).Place(0.5f, 0, new Vector2(300, 12), new Vector2(280, 124), new Vector2(0.5f, 0));
            UIKit.Fit(UIKit.LabelOf(tenBtn), 18);
        }

        void Pull(int n)
        {
            var e = GM.SummonRelic(n);
            if (e != null) { Msg(e); return; }
            Refresh();
            RelicPullPopup.Show();
        }

        void TapSlot(int i)
        {
            if (i >= Tactics.RelicSlotsOpen)
            {
                H.Toast(L.F("차원 균열 Lv.{0} 을 깨면 열립니다", Tables.Ci(i == 2 ? "Relic_Slot3_Lv" : "Relic_Slot4_Lv")));
                return;
            }
            int k = S.relicSlots[i];
            if (k < 0) { H.Toast(L.T("아래 유물을 눌러 장착하세요")); return; }
            RelicInfoPopup.Show(k);
        }

        public override void Refresh()
        {
            tabs?.Refresh();
            shardText.text = L.T("균열의 파편") + $" <color=#ffd34d>{S.riftShards:N0}</color>   <size=26>" + L.F("전설 확정까지 {0}회", GM.RelicPityLeft) + "</size>";
            int open = Tactics.RelicSlotsOpen;
            for (int i = 0; i < slotViews.Count; i++)
            {
                var v = slotViews[i];
                int k = i < S.relicSlots.Count ? S.relicSlots[i] : -1;
                bool isOpen = i < open, has = isOpen && k >= 0;
                v.lk.SetActive(!isOpen);
                v.icon.gameObject.SetActive(has);
                if (has) { v.icon.sprite = U2.RelicIcon(Tables.Relics[k]); v.icon.preserveAspect = true; }
                v.bg.color = has ? Color.Lerp(Color.white, U2.GradeColor(Tables.Relics[k].grade), 0.35f) : isOpen ? Color.white : new Color(0.6f, 0.58f, 0.55f);
                v.name.text = has ? $"{L.T(Tables.Relics[k].name)} Lv.{Tactics.RelicLv(k)}" : isOpen ? L.T("빈 칸") : L.F("균열 Lv.{0}", Tables.Ci(i == 2 ? "Relic_Slot3_Lv" : "Relic_Slot4_Lv"));
            }
            ownText.text = L.T("보유 효과") + $"  <color=#B04A10><size=38>{L.F("공격력 +{0}%", Tactics.RelicOwnAtk.ToString("0.#"))}</size></color>  <size=24>({L.T("장착 안 해도 · 유물 레벨마다")} +{Tables.C("Relic_Own_Atk", 2):0.#}%)</size>";
            int max = Tables.RelicMaxLv;
            foreach (var c in cells)
            {
                int lv = Tactics.RelicLv(c.r.index), pc = S.relicPieces[c.r.index];
                bool own = lv > 0, eq = GM.RelicEquipped(c.r.index);
                c.icon.color = own ? Color.white : new Color(0.2f, 0.18f, 0.16f, 0.75f);
                c.bg.color = eq ? new Color(1f, 0.92f, 0.62f) : own ? Color.white : new Color(0.72f, 0.68f, 0.64f);
                c.lv.text = own ? $"{U2.GradeName(c.r.grade)} · Lv.{lv}" + (eq ? " · " + L.T("장착") : "") : U2.GradeName(c.r.grade);
                float k;
                if (!own) { c.pieces.text = L.T("미보유"); k = 0; }
                else if (lv >= max) { c.pieces.text = "MAX"; k = 1; }
                else { int need = Tables.RelicNeed(lv + 1); c.pieces.text = $"{pc}/{need}"; k = Mathf.Clamp01(pc / (float)need); }
                float w = ((RectTransform)c.fill.transform.parent).sizeDelta.x - 6;
                c.fill.rectTransform.sizeDelta = new Vector2(w * k, -6);
                c.fill.gameObject.SetActive(k > 0);
                c.dot.SetActive(Dots.Show("relic_" + c.r.index));   // 12-01 그 유물 정보를 열어 보면 끔
            }
            int ad = GM.ShardAdLeft;
            UIKit.LabelOf(adBtn).text = L.T("광고 파편") + $" +{Tables.Ci("AdShards_Amount")}\n<size=26>{ad}/{Tables.Ci("AdShards_Daily")}</size>";
            UIKit.SetOn(adBtn, ad > 0);
            UIKit.LabelOf(oneBtn).text = L.T("1회 소환") + $"\n<size=26>{L.T("파편")} {Tables.Ci("Relic_Pull_Cost")}</size>";
            UIKit.SetOn(oneBtn, S.riftShards >= Tables.Ci("Relic_Pull_Cost"));
            UIKit.LabelOf(tenBtn).text = L.T("10회 소환") + $"\n<size=26>{L.T("파편")} {Tables.Ci("Relic_Pull10_Cost")}</size>";
            UIKit.SetOn(tenBtn, S.riftShards >= Tables.Ci("Relic_Pull10_Cost"));
        }
    }

    /// <summary>유물 정보 (11-20 수정_01 "능력치는 네모 박스 안에 깔끔하게"): 등급 · 레벨 / [지금 효과] / [다음 레벨 · 조각] / [보유 효과] 상자 · [장착/해제] · [레벨 업]</summary>
    public class RelicInfoPopup : Popup
    {
        protected override Vector2 Size => new(880, 1010);
        protected override string Title => "유물";
        protected override bool PillTitle => true;
        Image icon, frame, tile; Text gradeText, nowBox, nextBox, ownBox; Button equip, up;
        public int k;
        public string BodyText => (gradeText ? gradeText.text : "") + "\n" + (nowBox ? nowBox.text : "") + "\n" + (nextBox ? nextBox.text : "") + "\n" + (ownBox ? ownBox.text : "");

        protected override void Build()
        {
            var fr = U2.GradeTile(content, "Rare", 170, "Frame");
            fr.rectTransform.Place(0.5f, 1, new Vector2(0, -6), new Vector2(170, 170), new Vector2(0.5f, 1));
            tile = fr; frame = fr.transform.Find("Grade").GetComponent<Image>();
            icon = UIKit.Img(fr.transform, null, new Vector2(136, 136), "Icon");
            icon.rectTransform.Place(0.5f, 0.5f, Vector2.zero, new Vector2(136, 136), new Vector2(0.5f, 0.5f));
            gradeText = UIKit.Fit(UIKit.Label(content, "", 34, UIKit.Ink, TextAnchor.MiddleCenter, 0), 18);
            gradeText.rectTransform.Place(0.5f, 1, new Vector2(0, -200), new Vector2(760, 46), new Vector2(0.5f, 0.5f));
            nowBox = U2.InfoBox(content, L.T("지금 효과"), -236, 760, 140, "NowBox", new Color(1f, 0.95f, 0.78f));
            nextBox = U2.InfoBox(content, L.T("다음 레벨"), -390, 760, 170, "NextBox");
            ownBox = U2.InfoBox(content, L.T("보유 효과 (장착 안 해도)"), -574, 760, 110, "OwnBoxInfo");
            equip = UIKit.ColorBtn(content, new Color(0.45f, 0.7f, 0.3f), new Vector2(330, 116), "", 40, OnEquip);
            ((RectTransform)equip.transform).Place(0.5f, 0, new Vector2(-185, 10), new Vector2(330, 116), new Vector2(0.5f, 0));
            up = UIKit.ColorBtn(content, new Color(0.3f, 0.55f, 0.95f), new Vector2(330, 116), "", 40, OnUp);
            ((RectTransform)up.transform).Place(0.5f, 0, new Vector2(185, 10), new Vector2(330, 116), new Vector2(0.5f, 0));
            UIKit.Fit(UIKit.LabelOf(equip), 20); UIKit.Fit(UIKit.LabelOf(up), 20);
        }

        public static void Show(int k) { Dots.Visit("relic_" + k); var p = HUD.I.Open<RelicInfoPopup>(); p.k = k; p.Refresh(); }

        public override void Refresh()
        {
            if (k < 0 || k >= Tables.Relics.Count) return;
            var r = Tables.Relics[k];
            int lv = Tactics.RelicLv(k), max = Tables.RelicMaxLv;
            var gc = U2.GradeColor(r.grade);
            title.text = L.T(r.name);
            icon.sprite = U2.RelicIcon(r); icon.preserveAspect = true;
            icon.color = lv > 0 ? Color.white : new Color(0.2f, 0.18f, 0.16f, 0.75f);
            U2.SetGrade(tile, r.grade);
            bool eq = GM.RelicEquipped(k);
            gradeText.text = $"<color=#{ColorUtility.ToHtmlStringRGB(gc * 0.8f)}>{U2.GradeName(r.grade)}</color> · " + (lv > 0 ? $"Lv.{lv}/{max}" + (eq ? " · " + L.T("장착 중") : "") : L.T("아직 없음"));
            U2.SetHead(nowBox, lv > 0 ? L.T("지금 효과") + $" (Lv.{lv})" : L.T("얻으면") + " (Lv.1)");
            nowBox.text = U2.RelicDesc(r, Mathf.Max(1, lv));
            if (lv <= 0) { U2.SetHead(nextBox, L.T("얻는 법")); nextBox.text = L.T("균열의 파편으로 소환"); }
            else if (lv >= max) { U2.SetHead(nextBox, L.T("다음 레벨")); nextBox.text = "MAX"; }
            else
            {
                U2.SetHead(nextBox, L.T("다음 레벨") + $" (Lv.{lv + 1})");
                nextBox.text = U2.RelicDesc(r, lv + 1) + "\n<color=#8A6A50>" + L.F("조각 {0}/{1}", S.relicPieces[k], Tables.RelicNeed(lv + 1)) + "</color>";
            }
            ownBox.text = L.F("레벨마다 공격력 +{0}%", Tables.C("Relic_Own_Atk", 2).ToString("0.#")) + $"  ·  {L.T("지금")} <color=#B04A10>+{Tactics.RelicOwnAtk:0.#}%</color>";
            UIKit.LabelOf(equip).text = L.T(eq ? "해제" : "장착");
            UIKit.SetOn(equip, lv > 0);
            UIKit.LabelOf(up).text = lv >= max ? "MAX" : L.T("레벨 업");
            UIKit.SetOn(up, GM.RelicReady(r));
        }

        void OnEquip()
        {
            string e = GM.RelicEquipped(k) ? GM.UnequipRelic(k) : GM.EquipRelic(k);
            Msg(e);
            Refresh();
            H.Get<RelicPopup>()?.Refresh();
        }

        void OnUp()
        {
            var e = GM.RelicLevelUp(k);
            Msg(e);
            if (e == null) H.Toast(L.F("{0} Lv.{1}!", L.T(Tables.Relics[k].name), Tactics.RelicLv(k)));
            Refresh();
            H.Get<RelicPopup>()?.Refresh();
        }
    }

    /// <summary>소환 결과 (GM.lastPull): 새 유물 = NEW · 조각 +1 · 최대 레벨 = 파편 돌려받음</summary>
    public class RelicPullPopup : Popup
    {
        protected override Vector2 Size => new(900, 820);
        protected override string Title => "유물 소환";
        protected override bool PillTitle => true;
        RectTransform grid;
        public int Shown => grid ? grid.childCount : 0;

        protected override void Build()
        {
            var ok = UIKit.ColorBtn(content, new Color(0.45f, 0.7f, 0.3f), new Vector2(330, 110), L.T("확인"), 42, Close);
            ((RectTransform)ok.transform).Place(0.5f, 0, new Vector2(0, 10), new Vector2(330, 110), new Vector2(0.5f, 0));
        }

        public static void Show()
        {
            var p = HUD.I.Open<RelicPullPopup>();
            if (p.grid) Destroy(p.grid.gameObject);
            p.grid = UIKit.Rect(p.content, "Grid").Place(0.5f, 1, new Vector2(0, -20), new Vector2(800, 520), new Vector2(0.5f, 1));
            var l = GameManager.I.lastPull;
            int n = l.Count, per = Mathf.Min(5, Mathf.Max(1, n)), rows = (n + per - 1) / Mathf.Max(1, per);
            float s = n == 1 ? 220 : 136;
            for (int i = 0; i < n; i++)
            {
                var g = l[i];
                var r = Tables.Relics[g.k];
                int row = i / per, col = i % per, inRow = Mathf.Min(per, n - row * per);
                var fr = U2.GradeTile(p.grid, r.grade, s, "Got" + i);
                fr.rectTransform.Place(0.5f, 1, new Vector2((col - (inRow - 1) * 0.5f) * (s + 20), -row * (s + 70) - (n == 1 ? 40 : 10)), new Vector2(s, s), new Vector2(0.5f, 1));
                var ic = UIKit.Img(fr.transform, U2.RelicIcon(r), new Vector2(s * 0.84f, s * 0.84f), "Icon");
                ic.rectTransform.Place(0.5f, 0.5f, Vector2.zero, new Vector2(s * 0.84f, s * 0.84f), new Vector2(0.5f, 0.5f));
                string tag = g.kind == 0 ? "NEW!" : g.kind == 1 ? L.T("조각") + " +1" : L.T("파편") + " +" + Tables.Ci("Relic_Max_Refund");
                var t = UIKit.Fit(UIKit.Label(fr.transform, tag, n == 1 ? 34 : 24, g.kind == 0 ? UIKit.Gold : Color.white, TextAnchor.MiddleCenter, 3), 14);
                t.rectTransform.Place(0.5f, 0, new Vector2(0, -24), new Vector2(s + 20, 36), new Vector2(0.5f, 0.5f));
                if (n == 1)
                {
                    var nm = UIKit.Label(p.grid, $"{U2.GradeName(r.grade)} · {L.T(r.name)}", 38, UIKit.Ink, TextAnchor.MiddleCenter, 0);
                    nm.rectTransform.Place(0.5f, 1, new Vector2(0, -360), new Vector2(760, 50), new Vector2(0.5f, 0.5f));
                }
            }
        }
    }

    // =====================================================================
    // 좀비 도감 · 전술 연구소 (컬렉션 [도감] 탭 — 위 토글로 바꿈)
    // =====================================================================
    public class CodexPopup : Popup
    {
        protected override string[] DotKeys => new[] { "collection", "c_codex" };   // 12-01
        protected override Vector2 Size => new(1010, 1660);
        protected override string Title => CollectionTabs.Title;
        public static bool showResearch;
        /// <summary>도감 탭: 마지막에 본 쪽(도감 / 연구소)으로</summary>
        public static Popup OpenLast() => showResearch ? HUD.I.Open<ResearchPopup>() : HUD.I.Open<CodexPopup>();

        CollectionTabs tabs;
        Text info;
        class Cell { public ZombieRow z; public Image bg, pic, glow; public Text name, kills; public Image[] stars; }
        readonly List<Cell> cells = new();
        public int ReadyShown { get { int n = 0; foreach (var c in cells) if (GM.CodexReady(c.z)) n++; return n; } }

        /// <summary>[좀비 도감] [전술 연구소] 토글 + 오른쪽 버튼 하나 (도감 = 모두 받기 · 연구소 = 초기화)</summary>
        public static Text Toggle(RectTransform content, Popup self, bool research, string rightLabel, Action right, out Button rightBtn)
        {
            float y = -10 - CollectionTabs.Off;
            for (int k = 0; k < 2; k++)
            {
                bool sel = (k == 1) == research;
                int kk = k;
                // 11-20 수정_01 "탭은 도감 · 연구소로": 고른 탭 = 갈색 · 크게, 다른 탭 = 회색
                var b = UIKit.ColorBtn(content, sel ? new Color(0.55f, 0.36f, 0.22f) : new Color(0.7f, 0.66f, 0.6f), new Vector2(250, 84), L.T(k == 0 ? "도감" : "연구소"), sel ? 38 : 32, () =>
                {
                    if ((kk == 1) == research) return;
                    showResearch = kk == 1;
                    self.Close();
                    var p = OpenLast(); p.panel.localScale = Vector3.one;
                });
                b.name = k == 0 ? "CodexTglZombie" : "CodexTglResearch";
                UIKit.Fit(UIKit.LabelOf(b), 18);
                ((RectTransform)b.transform).Place(0.5f, 1, new Vector2(-330 + k * 262, y), new Vector2(250, 84), new Vector2(0.5f, 1));
            }
            rightBtn = UIKit.KitBtn(content, "btn_green", new Vector2(250, 84), rightLabel, 30, right, research ? "ResearchReset" : "CodexAll");
            ((RectTransform)rightBtn.transform).Place(0.5f, 1, new Vector2(330, y), new Vector2(250, 84), new Vector2(0.5f, 1));
            UIKit.Fit(UIKit.LabelOf(rightBtn), 16);
            var box = UIKit.Row(content, "InfoBox", true);
            box.rectTransform.Place(0.5f, 1, new Vector2(0, y - 94), new Vector2(910, 76), new Vector2(0.5f, 1));
            var t = UIKit.Fit(UIKit.Label(box.transform, "", 34, Color.white, TextAnchor.MiddleCenter, 2), 18);
            t.rectTransform.Fill(14, 6, 14, 4);
            return t;
        }

        Button allBtn;

        protected override void Build()
        {
            tabs = CollectionTabs.Build(content, CollectionTabs.CodexTab, this);
            info = Toggle(content, this, false, L.T("모두 받기"), ClaimAll, out allBtn);
            float top = -190 - CollectionTabs.Off;
            SkinPopup.MakeScroll(content, new Vector2(0, top), new Vector2(910, 1510 + top), out var inner);
            var list = new List<ZombieRow>(Tables.Zombies);
            list.Sort((a, b) =>
            {
                bool ba = GameManager.IsBossRow(a), bb = GameManager.IsBossRow(b);
                if (ba != bb) return ba ? 1 : -1;
                return ba ? 0 : a.minChapter.CompareTo(b.minChapter);
            });
            const int cols = 4; const float cw = 214, ch = 262, gap = 8;
            inner.sizeDelta = new Vector2(0, Mathf.CeilToInt(list.Count / (float)cols) * (ch + gap) + 10);
            for (int i = 0; i < list.Count; i++)
            {
                var z = list[i];
                int x = i % cols, y = i / cols;
                var c = new Cell { z = z };
                c.bg = UIKit.Row(inner, "Codex_" + z.id);
                c.bg.rectTransform.Place(0.5f, 1, new Vector2((x - (cols - 1) * 0.5f) * (cw + gap), -8 - y * (ch + gap)), new Vector2(cw, ch), new Vector2(0.5f, 1));
                // 11-20 2차 수정 "받을 수 있는 칸은 테두리에 효과": 금색 테두리가 깜빡임
                c.glow = UIKit.KitImg(c.bg.transform, "outline", new Vector2(cw, ch), "ReadyGlow");
                c.glow.rectTransform.Fill(-5, -5, -5, -5); c.glow.color = UIKit.Gold; c.glow.raycastTarget = false;
                c.pic = UIKit.Img(c.bg.transform, Art.Zombie(z.id)[0], new Vector2(150, 150), "Pic");
                c.pic.preserveAspect = true; c.pic.raycastTarget = false;
                c.pic.rectTransform.Place(0.5f, 1, new Vector2(0, -6), new Vector2(150, 150), new Vector2(0.5f, 1));
                c.name = UIKit.Fit(UIKit.Label(c.bg.transform, "", 24, Color.white, TextAnchor.MiddleCenter, 2), 14);
                c.name.rectTransform.Place(0.5f, 1, new Vector2(0, -170), new Vector2(cw - 12, 32), new Vector2(0.5f, 0.5f));
                c.kills = UIKit.Fit(UIKit.Label(c.bg.transform, "", 22, UIKit.Cream, TextAnchor.MiddleCenter, 2), 13);
                c.kills.rectTransform.Place(0.5f, 1, new Vector2(0, -200), new Vector2(cw - 12, 28), new Vector2(0.5f, 0.5f));
                int nt = Mathf.Max(1, Tables.CodexMaxTier(GameManager.IsBossRow(z)));
                c.stars = new Image[nt];
                for (int k = 0; k < nt; k++)
                {
                    var st = UIKit.KitImg(c.bg.transform, "star_s", new Vector2(30, 30), "Star" + k);
                    st.rectTransform.Place(0.5f, 0, new Vector2((k - (nt - 1) * 0.5f) * 34, 24), new Vector2(30, 30), new Vector2(0.5f, 0.5f));
                    st.raycastTarget = false;
                    c.stars[k] = st;
                }
                var b = c.bg.gameObject.AddComponent<Button>();
                b.transition = Selectable.Transition.None;
                string id = z.id;
                b.onClick.AddListener(() => Tap(id));
                cells.Add(c);
            }
        }

        void Update()
        {
            float a = 0.55f + 0.45f * Mathf.Sin(Time.unscaledTime * 6f);
            foreach (var c in cells) if (c.glow.gameObject.activeSelf) c.glow.color = new Color(1f, 0.85f, 0.3f, a);
        }

        void ClaimAll()
        {
            if (GM.ClaimAllCodex(out _, out _) == 0) { Msg(L.T("받을 보상이 없습니다")); return; }
            Refresh();
        }

        void Tap(string id)
        {
            var z = Tables.Zombie(id);
            if (GM.CodexReady(z)) { GM.ClaimCodexOne(id, out _, out _); Refresh(); return; }
            long k = GM.CodexKills(id);
            if (k <= 0) { H.Toast(L.T("아직 만나지 못한 좀비입니다")); return; }
            var t = GM.CodexNext(z);
            H.Toast(t == null ? L.F("{0} · 모든 단계 완료 ({1}마리)", L.T(z.name), k.ToString("N0"))
                              : L.F("{0} · {1}/{2}마리 → 다이아 {3} · RP {4}", L.T(z.name), k.ToString("N0"), t.target.ToString("N0"), t.gems, t.rp));
        }

        public override void Refresh()
        {
            tabs?.Refresh();
            int seen = 0, got = 0, all = 0;
            foreach (var c in cells)
            {
                var z = c.z;
                long k = GM.CodexKills(z.id);
                int cl = GM.CodexClaimed(z.id);
                bool met = k > 0, ready = GM.CodexReady(z);
                if (met) seen++;
                got += cl; all += c.stars.Length;
                c.pic.color = met ? Color.white : new Color(0.08f, 0.06f, 0.05f, 0.85f);   // 못 만난 좀비 = 실루엣
                c.name.text = met ? L.T(z.name) : "???";
                var t = GM.CodexNext(z);
                c.kills.text = !met ? "-" : t == null ? $"{k:N0} · MAX" : $"{k:N0}/{t.target:N0}";
                c.bg.color = ready ? new Color(1f, 0.9f, 0.55f) : met ? Color.white : new Color(0.72f, 0.68f, 0.64f);
                c.glow.gameObject.SetActive(ready);
                for (int i = 0; i < c.stars.Length; i++) c.stars[i].color = i < cl ? Color.white : new Color(0.3f, 0.25f, 0.2f, 0.6f);
            }
            info.text = L.F("발견 {0} · 받은 단계 {1} · 연구 포인트 {2}", $"<color=#ffd34d>{seen}/{cells.Count}</color>", $"<color=#ffd34d>{got}/{all}</color>", $"<color=#9fe8ff><size=40>{S.researchRp}</size></color>");
            UIKit.SetOn(allBtn, GM.AnyCodexReady);
        }
    }

    public class ResearchPopup : Popup
    {
        protected override string[] DotKeys => new[] { "collection", "c_codex" };   // 12-01
        protected override Vector2 Size => new(1010, 1660);
        protected override string Title => CollectionTabs.Title;
        CollectionTabs tabs;
        Text info, sumText;
        public string SummaryShown => sumText ? sumText.text : "";
        Button resetBtn;
        class Row { public ResearchRow r; public Image bg; public Text name, desc; public Button up, eq; }
        readonly List<Row> rows = new();
        readonly List<(Image bg, Image icon, Text label, GameObject lk)> eqViews = new();

        protected override void Build()
        {
            tabs = CollectionTabs.Build(content, CollectionTabs.CodexTab, this);
            info = CodexPopup.Toggle(content, this, true, L.T("연구 초기화"), OnReset, out resetBtn);
            // 11-20 2차 수정: 장착 칸 5개 (처음 1칸 · 나머지 = 상점 패키지 연구 슬롯) — 장착한 연구만 효과
            float sy = -196 - CollectionTabs.Off;
            for (int i = 0; i < SaveData.ResearchSlotCount; i++)
            {
                int k = i;
                var bg = UIKit.KitImg(content, "slot", new Vector2(150, 150), "ResSlot" + i);
                bg.rectTransform.Place(0.5f, 1, new Vector2((i - 2) * 176, sy), new Vector2(150, 150), new Vector2(0.5f, 1));
                var ic = UIKit.Img(bg.transform, null, new Vector2(118, 118), "Icon"); ic.rectTransform.Place(0.5f, 0.5f, Vector2.zero, new Vector2(118, 118), new Vector2(0.5f, 0.5f)); ic.raycastTarget = false;
                var lk = UIKit.KitImg(bg.transform, "lock", new Vector2(40, 57), "Lock"); lk.rectTransform.Place(0.5f, 0.5f, new Vector2(0, 12), new Vector2(40, 57), new Vector2(0.5f, 0.5f)); lk.raycastTarget = false;
                var lb = UIKit.Fit(UIKit.Label(bg.transform, "", 22, Color.white, TextAnchor.LowerCenter, 2), 13); lb.rectTransform.Fill(4, 6, 4, 0);
                var b = bg.gameObject.AddComponent<Button>(); b.transition = Selectable.Transition.None; b.onClick.AddListener(() => TapSlot(k));
                eqViews.Add((bg, ic, lb, lk.gameObject));
            }
            // 11-20 수정_01 "상단에 연구소로 얻은 모든 정보": 장착한 연구 효과 합계 상자
            sumText = U2.InfoBox(content, L.T("연구 효과 (장착한 연구)"), sy - 160, 910, 124, "ResSum", new Color(0.92f, 1f, 0.88f));
            float top = sy - 296;
            SkinPopup.MakeScroll(content, new Vector2(0, top), new Vector2(910, 1510 + top), out var inner);
            const float rh = 128, gap = 10;
            inner.sizeDelta = new Vector2(0, Tables.Research.Count * (rh + gap) + 10);
            for (int i = 0; i < Tables.Research.Count; i++)
            {
                var r = Tables.Research[i];
                var w = new Row { r = r };
                w.bg = UIKit.Row(inner, "Res_" + r.id);
                w.bg.rectTransform.Place(0.5f, 1, new Vector2(0, -8 - i * (rh + gap)), new Vector2(890, rh), new Vector2(0.5f, 1));
                // 아이콘을 누르면 자세한 설명 (11-20 수정_01)
                var ib = UIKit.Img(w.bg.transform, U2.Icon("Research", r.icon), new Vector2(100, 100), "Icon");
                ib.rectTransform.Place(0, 0.5f, new Vector2(16, 2), new Vector2(100, 100), new Vector2(0, 0.5f));
                var ibb = ib.gameObject.AddComponent<Button>(); ibb.transition = Selectable.Transition.None;
                string rid = r.id; ibb.onClick.AddListener(() => ResearchInfoPopup.Show(rid));
                ib.name = "ResInfo_" + r.id;
                var q = UIKit.Label(ib.transform, "?", 26, Color.white, TextAnchor.MiddleCenter, 3);
                q.rectTransform.Place(1, 0, new Vector2(-4, 6), new Vector2(34, 34), new Vector2(0.5f, 0.5f)); q.raycastTarget = false;
                w.name = UIKit.Fit(UIKit.Label(w.bg.transform, "", 36, Color.white, TextAnchor.MiddleLeft, 3), 20);
                w.name.rectTransform.Place(0, 0.5f, new Vector2(130, 26), new Vector2(420, 50), new Vector2(0, 0.5f));
                w.desc = UIKit.Fit(UIKit.Label(w.bg.transform, "", 28, new Color(1f, 0.95f, 0.8f), TextAnchor.MiddleLeft, 3), 16);
                w.desc.rectTransform.Place(0, 0.5f, new Vector2(130, -26), new Vector2(420, 44), new Vector2(0, 0.5f));
                string id = r.id;
                w.up = UIKit.ColorBtn(w.bg.transform, new Color(0.45f, 0.7f, 0.3f), new Vector2(170, 100), "", 30, () => { Msg(GM.ResearchUp(id)); Refresh(); });
                w.up.name = "ResUp_" + r.id;
                UIKit.Fit(UIKit.LabelOf(w.up), 16);
                ((RectTransform)w.up.transform).Place(1, 0.5f, new Vector2(-16, 0), new Vector2(170, 100), new Vector2(1, 0.5f));
                w.eq = UIKit.ColorBtn(w.bg.transform, new Color(0.55f, 0.36f, 0.22f), new Vector2(140, 100), "", 28, () => { Msg(GM.ResearchEquipped(id) ? GM.UnequipResearch(id) : GM.EquipResearch(id)); Refresh(); });
                w.eq.name = "ResEq_" + r.id;
                UIKit.Fit(UIKit.LabelOf(w.eq), 16);
                ((RectTransform)w.eq.transform).Place(1, 0.5f, new Vector2(-196, 0), new Vector2(140, 100), new Vector2(1, 0.5f));
                rows.Add(w);
            }
        }

        void TapSlot(int i)
        {
            int open = Tactics.ResearchSlotsOpen;
            if (i >= open)
            {
                if (i + 1 != Iap.NextResSlot) { H.Toast(L.T("앞 연구 슬롯을 먼저 구매하세요")); return; }
                ShopPopup.OpenFor("research_slot_" + (i + 1));
                return;
            }
            string id = S.researchEq[i];
            if (string.IsNullOrEmpty(id)) { H.Toast(L.T("아래 연구의 [장착]을 눌러 넣으세요")); return; }
            Msg(GM.UnequipResearch(id)); Refresh();
        }

        void OnReset()
        {
            int spent = GM.ResearchSpent;
            if (spent <= 0) { Msg(L.T("되돌릴 연구가 없습니다")); return; }
            string cost = GM.ResearchResetFree ? L.T("오늘 1번 무료") : L.T("다이아") + " " + Tables.Ci("Research_Reset_Gems");
            ConfirmPopup.Ask($"<size=46>{L.T("연구 초기화")}</size>\n\n" + L.F("연구를 모두 되돌리고 연구 포인트 {0} 을(를) 돌려받을까요?", spent) + $"\n\n{cost}",
                () => { Msg(GM.ResearchReset()); Refresh(); }, "연구 초기화");
        }

        int CountEq() { int n = 0, open = Tactics.ResearchSlotsOpen; for (int i = 0; i < open; i++) if (!string.IsNullOrEmpty(S.researchEq[i])) n++; return n; }

        public override void Refresh()
        {
            tabs?.Refresh();
            info.text = L.F("연구 포인트 {0} · 장착 {1}/{2} · 도감 단계를 받으면 모입니다", $"<color=#9fe8ff><size=42>{S.researchRp}</size></color>", CountEq(), Tactics.ResearchSlotsOpen);
            var parts = new List<string>();
            foreach (var r in Tables.Research) { int lv = Tactics.ResLv(r.id); if (lv > 0 && GM.ResearchEquipped(r.id)) parts.Add(U2.ResShort(r, lv)); }
            sumText.text = parts.Count == 0 ? $"<color=#8A6A50>{L.T("장착한 연구가 없습니다 — 아래 [장착]")}</color>" : string.Join("  ·  ", parts);
            int open = Tactics.ResearchSlotsOpen;
            for (int i = 0; i < eqViews.Count; i++)
            {
                var v = eqViews[i];
                bool isOpen = i < open; string id = i < S.researchEq.Count ? S.researchEq[i] : "";
                var rr = isOpen && !string.IsNullOrEmpty(id) ? Tables.ResearchOf(id) : null;
                v.lk.SetActive(!isOpen);
                v.icon.gameObject.SetActive(rr != null);
                if (rr != null) { v.icon.sprite = U2.Icon("Research", rr.icon); v.icon.preserveAspect = true; }
                var sr = Tables.Shop.Find(x => x.id == "research_slot_" + (i + 1));
                v.label.text = rr != null ? $"Lv.{Tactics.ResLv(rr.id)}" : isOpen ? L.T("빈 칸") : sr != null ? ShopPopup.KrwText(sr.priceValue) : "";
                v.bg.color = rr != null ? new Color(1f, 0.95f, 0.75f) : isOpen ? Color.white : new Color(0.62f, 0.6f, 0.58f);
            }
            UIKit.LabelOf(resetBtn).text = L.T("연구 초기화") + $"\n<size=22>{(GM.ResearchResetFree ? L.T("무료") : L.T("다이아") + " " + Tables.Ci("Research_Reset_Gems"))}</size>";
            UIKit.SetOn(resetBtn, GM.ResearchSpent > 0);
            foreach (var w in rows)
            {
                var r = w.r;
                int lv = Tactics.ResLv(r.id);
                w.name.text = $"{L.T(r.name)} <color=#ffd34d>Lv.{lv}/{r.maxLv}</color>";
                w.desc.text = lv <= 0 ? $"<color=#e8d8c0>{U2.ResShort(r, 1)} (Lv.1)</color>" : U2.ResShort(r, lv);
                bool can = GM.ResearchCan(r), on = GM.ResearchEquipped(r.id);
                UIKit.LabelOf(w.eq).text = L.T(on ? "해제" : "장착");
                UIKit.SetOn(w.eq, lv > 0);
                if (lv > 0) { var ei = w.eq.GetComponent<Image>(); ei.sprite = Art.Kit(on ? "plank" : "btn_green"); ei.color = Color.white; }
                UIKit.LabelOf(w.up).text = lv >= r.maxLv ? "MAX" : L.T("연구") + $"\n<size=24>RP {Tables.ResearchCost(r, lv + 1)}</size>";
                UIKit.SetOn(w.up, can);
                w.bg.color = on ? new Color(0.85f, 1f, 0.8f) : can ? new Color(1f, 0.92f, 0.62f) : Color.white;
                if (lv > 0 && !on) w.desc.text = $"<color=#ffc0a0>{L.T("장착해야 효과")}</color> · " + w.desc.text;
            }
        }
    }

    /// <summary>11-20 수정_01 "연구 세부 설명은 아이콘을 누르면": [지금 효과] / [다음 레벨 · 비용] 상자 · [연구] · [장착/해제]</summary>
    public class ResearchInfoPopup : Popup
    {
        protected override Vector2 Size => new(880, 1000);
        protected override string Title => "연구소";
        protected override bool PillTitle => true;
        Image icon; Text state, nowBox, nextBox; Button up, eq;
        string id;
        public string BodyText => (state ? state.text : "") + "\n" + (nowBox ? nowBox.text : "") + "\n" + (nextBox ? nextBox.text : "");

        protected override void Build()
        {
            icon = UIKit.Img(content, null, new Vector2(150, 150), "Icon");
            icon.rectTransform.Place(0.5f, 1, new Vector2(0, -8), new Vector2(150, 150), new Vector2(0.5f, 1));
            state = UIKit.Fit(UIKit.Label(content, "", 34, UIKit.Ink, TextAnchor.MiddleCenter, 0), 18);
            state.rectTransform.Place(0.5f, 1, new Vector2(0, -184), new Vector2(760, 46), new Vector2(0.5f, 0.5f));
            nowBox = U2.InfoBox(content, L.T("지금 효과"), -222, 760, 150, "NowBox", new Color(0.92f, 1f, 0.88f));
            nextBox = U2.InfoBox(content, L.T("다음 레벨"), -386, 760, 180, "NextBox");
            up = UIKit.ColorBtn(content, new Color(0.45f, 0.7f, 0.3f), new Vector2(330, 116), "", 40, () => { H.Msg(GM.ResearchUp(id)); Refresh(); H.Get<ResearchPopup>()?.Refresh(); });
            ((RectTransform)up.transform).Place(0.5f, 0, new Vector2(185, 10), new Vector2(330, 116), new Vector2(0.5f, 0));
            eq = UIKit.ColorBtn(content, new Color(0.55f, 0.36f, 0.22f), new Vector2(330, 116), "", 40, () => { H.Msg(GM.ResearchEquipped(id) ? GM.UnequipResearch(id) : GM.EquipResearch(id)); Refresh(); H.Get<ResearchPopup>()?.Refresh(); });
            ((RectTransform)eq.transform).Place(0.5f, 0, new Vector2(-185, 10), new Vector2(330, 116), new Vector2(0.5f, 0));
            UIKit.Fit(UIKit.LabelOf(up), 18); UIKit.Fit(UIKit.LabelOf(eq), 18);
        }

        public static void Show(string id) { var p = HUD.I.Open<ResearchInfoPopup>(); p.id = id; p.Refresh(); }

        public override void Refresh()
        {
            var r = Tables.ResearchOf(id);
            if (r == null) return;
            int lv = Tactics.ResLv(id);
            bool on = GM.ResearchEquipped(id);
            title.text = L.T(r.name);
            icon.sprite = U2.Icon("Research", r.icon); icon.preserveAspect = true;
            state.text = $"[{L.T(r.branch)}] Lv.{lv}/{r.maxLv} · " + (lv <= 0 ? L.T("아직 연구 안 함") : on ? $"<color=#4a8a2a>{L.T("장착 중")}</color>" : $"<color=#B04A10>{L.T("장착해야 효과")}</color>");
            U2.SetHead(nowBox, lv > 0 ? L.T("지금 효과") + $" (Lv.{lv})" : L.T("Lv.1 효과"));
            nowBox.text = U2.ResDesc(r, Mathf.Max(1, lv));
            if (lv >= r.maxLv) { U2.SetHead(nextBox, L.T("다음 레벨")); nextBox.text = "MAX"; }
            else
            {
                U2.SetHead(nextBox, L.T("다음 레벨") + $" (Lv.{lv + 1})");
                nextBox.text = U2.ResDesc(r, lv + 1) + "\n<color=#8A6A50>" + L.F("비용 RP {0} · 가진 RP {1}", Tables.ResearchCost(r, lv + 1), S.researchRp) + "</color>";
            }
            UIKit.LabelOf(up).text = lv >= r.maxLv ? "MAX" : L.T("연구");
            UIKit.SetOn(up, GM.ResearchCan(r));
            UIKit.LabelOf(eq).text = L.T(on ? "해제" : "장착");
            UIKit.SetOn(eq, lv > 0);
        }
    }

    // =====================================================================
    // 차원 균열 입장 (던전 [차원 균열] 탭)
    // =====================================================================
    public class RiftPopup : Popup
    {
        protected override string[] DotKeys => new[] { "friend", "d_rift" };   // 12-01
        protected override Vector2 Size => new(900, 1240 + PopupTabs.H);
        protected override string Title => "던전";
        protected override float TabsOff => PopupTabs.H;
        PopupTabs tabs;
        Text lvText, affix, info, reward, tickets;
        Button prev, next, go, sweep;
        Image bossImg;
        public int ShownLv { get; private set; }
        public string AffixShown => affix ? affix.text : "";

        protected override void Build()
        {
            tabs = PopupTabs.Build(panel, PopupTabs.Dungeon, 1, this);
            lvText = UIKit.Label(content, "", 58, UIKit.Ink, TextAnchor.MiddleCenter, 0);
            lvText.rectTransform.Place(0.5f, 1, new Vector2(0, -50), new Vector2(440, 80), new Vector2(0.5f, 0.5f));
            prev = UIKit.ColorBtn(content, new Color(0.55f, 0.36f, 0.22f), new Vector2(130, 100), "", 50, () => { GM.RiftSelect(GM.RiftSelLv - 1); Refresh(); });
            prev.name = "RiftPrev";
            ((RectTransform)prev.transform).Place(0.5f, 1, new Vector2(-300, -50), new Vector2(130, 100), new Vector2(0.5f, 0.5f));
            next = UIKit.ColorBtn(content, new Color(0.55f, 0.36f, 0.22f), new Vector2(130, 100), "", 50, () => { GM.RiftSelect(GM.RiftSelLv + 1); Refresh(); });
            next.name = "RiftNext";
            ((RectTransform)next.transform).Place(0.5f, 1, new Vector2(300, -50), new Vector2(130, 100), new Vector2(0.5f, 0.5f));
            foreach (var (b, flip) in new[] { (prev, true), (next, false) })
            {
                var ic = UIKit.KitImg(b.transform, "i_play", new Vector2(50, 50), "Arrow");
                ic.rectTransform.Place(0.5f, 0.5f, new Vector2(0, 4), new Vector2(50, 50), new Vector2(0.5f, 0.5f));
                ic.rectTransform.localScale = new Vector3(flip ? -1 : 1, 1, 1);
                ic.raycastTarget = false;
            }
            // 오늘의 변이
            var ab = UIKit.Row(content, "Affix", true);
            ab.rectTransform.Place(0.5f, 1, new Vector2(0, -110), new Vector2(800, 170), new Vector2(0.5f, 1));
            affix = UIKit.Fit(UIKit.Label(ab.transform, "", 30, Color.white, TextAnchor.MiddleCenter, 2), 16);
            affix.rectTransform.Fill(18, 10, 18, 10);
            // 균열 보스
            bossImg = UIKit.Img(content, Art.Zombie("minotaur")[0], new Vector2(230, 230), "Boss");
            bossImg.preserveAspect = true; bossImg.raycastTarget = false;
            bossImg.rectTransform.Place(0.5f, 1, new Vector2(0, -290), new Vector2(230, 230), new Vector2(0.5f, 1));
            info = UIKit.Label(content, "", 30, UIKit.Ink, TextAnchor.MiddleCenter, 0);
            info.rectTransform.Place(0.5f, 1, new Vector2(0, -585), new Vector2(800, 120), new Vector2(0.5f, 0.5f));
            info.horizontalOverflow = HorizontalWrapMode.Wrap;
            reward = UIKit.Label(content, "", 32, UIKit.Ink, TextAnchor.MiddleCenter, 0);
            reward.rectTransform.Place(0.5f, 1, new Vector2(0, -720), new Vector2(800, 110), new Vector2(0.5f, 0.5f));
            reward.horizontalOverflow = HorizontalWrapMode.Wrap;
            tickets = UIKit.Label(content, "", 34, UIKit.Ink, TextAnchor.MiddleCenter, 0);
            tickets.rectTransform.Place(0.5f, 0, new Vector2(0, 190), new Vector2(800, 96), new Vector2(0.5f, 0.5f));
            go = UIKit.KitBtn(content, "btn_green", new Vector2(420, 120), L.T("입장"), 44, () =>
            {
                var e = GM.StartRift();
                if (e != null) { Msg(e); return; }
                Close();
            }, "RiftGo");
            ((RectTransform)go.transform).Place(0.5f, 0, new Vector2(0, 20), new Vector2(420, 120), new Vector2(0.5f, 0));
            // 11-30 소탕: 가장 높이 깬 단계 · 모든 광고 제거 패키지 (친구 던전과 같은 모양)
            sweep = UIKit.ColorBtn(content, new Color(0.3f, 0.55f, 0.95f), new Vector2(330, 120), L.T("소탕"), 40, () =>
            {
                if (!S.noAds) { H.Toast(GameManager.NeedNoAdsMsg); Close(); ShopPopup.OpenFor(GameManager.NoAdsProductId); return; }
                var e = GM.SweepRift();
                if (e != null) { Msg(e); return; }
                Refresh();
            });
            sweep.name = "RiftSweep";
            UIKit.Fit(UIKit.LabelOf(sweep), 18);
            ((RectTransform)sweep.transform).Place(0.5f, 0, new Vector2(190, 20), new Vector2(330, 120), new Vector2(0.5f, 0));
        }

        public override void Refresh()
        {
            tabs?.Refresh();
            int lv = GM.RiftSelLv, top = GM.RiftTopLv;
            ShownLv = lv;
            lvText.text = $"Lv.{lv}" + (lv < top ? $" <size=30>({L.T("깬 단계")})</size>" : "");
            UIKit.SetOn(prev, lv > 1);
            UIKit.SetOn(next, lv < top);
            var a = GM.TodayAffix;
            affix.text = a == null ? "" : $"<color=#ffd34d>{L.T("오늘의 변이")}: {L.T(a.name)}</color>\n<size=26>{L.F(a.desc, a.v1.ToString("0.##"), a.v2.ToString("0.##"))}</size>\n<size=24><color=#f5e2b8>{L.T("유리한 세팅")}: {L.T(a.good)}</color></size>";
            bool titan = a != null && a.id == "affix_titan";
            bossImg.sprite = Art.Zombie(Tables.RiftBoss(lv))[0];
            int idx = Tables.RiftStage(lv);
            info.text = (titan ? L.F("{0}초 안에 균열 보스 {1}마리를 처치!", Tables.Ci("Rift_Time"), (int)a.v1) : L.F("{0}초 안에 웨이브 3개를 모두 처치!", Tables.Ci("Rift_Time"))) + "\n<size=26>" +
                        (titan ? "" : L.F("잡졸 {0} · 엘리트 {1} · 보스", Tables.Ci("Rift_W1"), Tables.Ci("Rift_W2")) + " · ") + L.F("스테이지 {0} 수준", SaveData.StageName(idx)) + "</size>";   // 거신 = 보스만
            double sh = Math.Round(Tables.RiftShards(lv) * (titan ? a.v2 : 1));
            reward.text = L.F("이기면 균열의 파편 {0}개", sh) + (GM.RiftFirstBonus(lv) ? "\n<size=28><color=#B07A10>" + L.F("첫 돌파 보너스: 다이아 {0} · 파편 {1}", Tables.Ci("Rift_First_Gems"), Tables.Ci("Rift_First_Shards")) + "</color></size>" : "");
            int t = GM.RiftTickets, ad = GM.RiftAdLeft;
            tickets.text = L.T("오늘 입장") + $" {t}/{Tables.Ci("Rift_Tickets")} · " + L.T("광고") + $" {ad}/{Tables.Ci("Rift_Ad_Daily")}" +
                           "\n<size=26>" + L.T("실패해도 사용한 입장은 돌아오지 않습니다") + "</size>";
            UIKit.LabelOf(go).text = t > 0 ? L.T("입장") : ad > 0 ? L.T("광고 보고 입장") : L.T("내일 다시");
            UIKit.SetOn(go, t > 0 || ad > 0);
            bool sw = GM.CanSweepRift;
            sweep.gameObject.SetActive(sw);
            var gr = (RectTransform)go.transform;
            gr.sizeDelta = new Vector2(sw ? 330 : 420, 120); gr.anchoredPosition = new Vector2(sw ? -190 : 0, 20);
            if (sw)
            {
                UIKit.LabelOf(sweep).text = L.T("소탕") + "\n<size=24>" + (S.noAds ? $"Lv.{S.riftBest} · {L.T("파편")} {GM.RiftSweepShards}" : L.T("광고 제거 패키지")) + "</size>";
                UIKit.SetOn(sweep, !S.noAds || t > 0 || ad > 0);
            }
        }
    }
}

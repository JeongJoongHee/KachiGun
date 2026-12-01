using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace KachiGun
{
    /// <summary>12-01 생존의 던전 화면 공통: 아이콘 · 분류 색</summary>
    public static class SurvUI
    {
        public static Sprite Icon(string name) => U2.Icon("Survival", name);
        public static Sprite Gimmick(string id) => Icon("g_" + id);
        public static readonly Color BulletC = new(0.98f, 0.66f, 0.36f), UniC = new(0.5f, 0.74f, 0.98f), BaseC = new(0.55f, 0.82f, 0.45f), CounterC = new(0.78f, 0.6f, 0.98f), T3C = new(1f, 0.82f, 0.3f);
        public static Color Cat(SurvBuffRow b) => b.T3 ? T3C : b.cat == "Bullet" ? BulletC : b.cat == "Uni" ? UniC : b.cat == "Base" ? BaseC : CounterC;
        public static string CatName(SurvBuffRow b) => b.T3 ? L.F("궁극 진화: {0}", Tables.TypeLabel(b.type)) : b.cat == "Bullet" ? L.F("탄종: {0}", Tables.TypeLabel(b.type)) : b.cat == "Uni" ? L.T("전원 공용") : b.cat == "Base" ? L.T("본진 수비") : L.T("기믹 파훼!");
        /// <summary>그 버프가 걸리는 카피바라 ("리더 · 동료 1")</summary>
        public static string Who(SurvBuffRow b)
        {
            if (b.cat != "Bullet") return "";
            string[] names = { "리더", "동료 1", "동료 2" };
            var l = new List<string>();
            for (int i = 0; i < SaveData.Cur.slots.Count && i < 3; i++) if (SaveData.Cur.slots[i] >= 0 && Tables.TypeOf(SaveData.Cur.slots[i]) == b.type) l.Add(L.T(names[i]));
            return string.Join(" · ", l);
        }
    }

    // =====================================================================
    // 로비: 구역 10 x 서브 5
    // =====================================================================
    public class SurvivalPopup : Popup
    {
        protected override Vector2 Size => new(1010, 1660);
        protected override string Title => "생존의 던전";
        protected override bool PillTitle => true;
        protected override string[] DotKeys => new[] { "survival" };

        Text statBody, conName, conSub, conProg, stageHead, gimText, hintText, powerText, rewardText, tickets;
        Image conBoss, conElem, powerFill;
        RawImage thumb;
        Button prev, next, go, ammo, claim;
        readonly Image[] pips = new Image[10];
        class Node { public Button b; public Image bg, mark; public Text label; public GameObject lockIcon; }
        readonly Node[] nodes = new Node[5];
        int concept = 1;
        public int ShownConcept => concept;
        public int ShownStage { get; private set; }
        public string GoText => go ? UIKit.LabelOf(go).text : "";
        public string StatText => statBody ? statBody.text : "";

        protected override void Build()
        {
            statBody = U2.InfoBox(content, "", 0, 900, 176, "SurvStats");
            statBody.alignment = TextAnchor.MiddleCenter;

            // 구역 카드
            var card = UIKit.Row(content, "Concept", true);
            card.rectTransform.Place(0.5f, 1, new Vector2(0, -192), new Vector2(760, 300), new Vector2(0.5f, 1));
            var tr = UIKit.Rect(card.transform, "Thumb"); tr.Fill(16, 22, 16, 16);
            thumb = tr.gameObject.AddComponent<RawImage>(); thumb.raycastTarget = false;
            thumb.uvRect = new Rect(0.08f, 0.40f, 0.84f, 0.23f);
            var shade = UIKit.Plain(tr, new Color(0.12f, 0.07f, 0.04f, 0.28f), "Shade"); shade.rectTransform.Fill(); shade.raycastTarget = false;
            conBoss = UIKit.Img(card.transform, Art.Zombie("ogre")[0], new Vector2(230, 230), "Boss");
            conBoss.preserveAspect = true; conBoss.raycastTarget = false;
            conBoss.rectTransform.Place(1, 0.5f, new Vector2(-30, 4), new Vector2(230, 230), new Vector2(1, 0.5f));
            conElem = UIKit.Img(card.transform, SurvUI.Gimmick("poison"), new Vector2(96, 96), "Element");
            conElem.raycastTarget = false;
            conElem.rectTransform.Place(0, 1, new Vector2(30, -28), new Vector2(96, 96), new Vector2(0, 1));
            conName = UIKit.Fit(UIKit.Label(card.transform, "", 46, Color.white, TextAnchor.MiddleLeft, 4), 24);
            conName.rectTransform.Place(0, 1, new Vector2(140, -50), new Vector2(370, 62), new Vector2(0, 0.5f));
            conSub = UIKit.Fit(UIKit.Label(card.transform, "", 30, UIKit.Gold, TextAnchor.MiddleLeft, 3), 18);
            conSub.rectTransform.Place(0, 1, new Vector2(140, -102), new Vector2(370, 44), new Vector2(0, 0.5f));
            conProg = UIKit.Label(card.transform, "", 34, Color.white, TextAnchor.MiddleLeft, 3);
            conProg.rectTransform.Place(0, 0, new Vector2(40, 54), new Vector2(240, 46), new Vector2(0, 0.5f));
            claim = UIKit.KitBtn(card.transform, "btn_green", new Vector2(270, 84), L.T("정복 보상"), 32, () => { Msg(GM.ClaimSurvConcept(concept)); Refresh(); }, "SurvClaim");
            UIKit.Fit(UIKit.LabelOf(claim), 18);
            ((RectTransform)claim.transform).Place(0, 0, new Vector2(250, 56), new Vector2(270, 84), new Vector2(0, 0.5f));
            prev = Arrow("SurvPrev", -430, true, () => Go(concept - 1));
            next = Arrow("SurvNext", 430, false, () => Go(concept + 1));
            for (int i = 0; i < 10; i++)
            {
                pips[i] = UIKit.KitImg(content, "node", new Vector2(26, 26), "Pip" + i);
                pips[i].raycastTarget = false;
                pips[i].rectTransform.Place(0.5f, 1, new Vector2((i - 4.5f) * 44, -514), new Vector2(26, 26), new Vector2(0.5f, 0.5f));
            }

            // 서브 5칸
            var line = UIKit.KitImg(content, "bar_track", new Vector2(720, 22), "Line");
            line.rectTransform.Place(0.5f, 1, new Vector2(0, -622), new Vector2(720, 22), new Vector2(0.5f, 0.5f));
            for (int i = 0; i < 5; i++)
            {
                int k = i;
                var n = new Node();
                n.b = UIKit.KitBtn(content, "tile", new Vector2(148, 156), null, 0, () => Pick(k), "SurvNode" + i);
                ((RectTransform)n.b.transform).Place(0.5f, 1, new Vector2((i - 2) * 178, -622), new Vector2(148, 156), new Vector2(0.5f, 0.5f));
                n.bg = n.b.GetComponent<Image>();
                n.mark = UIKit.KitImg(n.b.transform, i == 4 ? "i_skull" : "i_sword", new Vector2(66, 66), "Mark");
                n.mark.raycastTarget = false;
                n.mark.rectTransform.Place(0.5f, 0.5f, new Vector2(0, 20), new Vector2(66, 66), new Vector2(0.5f, 0.5f));
                n.label = UIKit.Label(n.b.transform, "", 32, Color.white, TextAnchor.MiddleCenter, 3);
                n.label.rectTransform.Place(0.5f, 0, new Vector2(0, 36), new Vector2(140, 40), new Vector2(0.5f, 0.5f));
                var lk = UIKit.KitImg(n.b.transform, "lock", new Vector2(32, 46), "Lock");
                lk.raycastTarget = false;
                lk.rectTransform.Place(0.5f, 0.5f, new Vector2(0, 22), new Vector2(32, 46), new Vector2(0.5f, 0.5f));
                n.lockIcon = lk.gameObject;
                nodes[i] = n;
            }

            // 브리핑
            var br = UIKit.Box(content, new Color(1f, 0.97f, 0.9f), "Brief");
            br.rectTransform.Place(0.5f, 1, new Vector2(0, -716), new Vector2(900, 470), new Vector2(0.5f, 1));
            var bl = UIKit.KitImg(br.transform, "outline", new Vector2(900, 470), "Line"); bl.rectTransform.Fill(); bl.color = new Color(0.78f, 0.6f, 0.4f); bl.raycastTarget = false;
            stageHead = UIKit.Fit(UIKit.Label(br.transform, "", 42, UIKit.Ink, TextAnchor.MiddleLeft, 0), 22);
            stageHead.rectTransform.Place(0, 1, new Vector2(30, -40), new Vector2(840, 56), new Vector2(0, 0.5f));
            gimText = UIKit.Label(br.transform, "", 30, UIKit.Ink, TextAnchor.UpperLeft, 0);
            gimText.horizontalOverflow = HorizontalWrapMode.Wrap; gimText.resizeTextForBestFit = true; gimText.resizeTextMinSize = 18; gimText.resizeTextMaxSize = 30; gimText.lineSpacing = 1.1f;
            gimText.rectTransform.Place(0, 1, new Vector2(30, -76), new Vector2(840, 150), new Vector2(0, 1));
            hintText = UIKit.Fit(UIKit.Label(br.transform, "", 28, new Color(0.5f, 0.25f, 0.65f), TextAnchor.MiddleLeft, 0), 16);
            hintText.rectTransform.Place(0, 1, new Vector2(30, -250), new Vector2(840, 40), new Vector2(0, 0.5f));
            var pb = UIKit.KitImg(br.transform, "bar_track", new Vector2(840, 54), "PowerTrack");
            pb.rectTransform.Place(0.5f, 1, new Vector2(0, -312), new Vector2(840, 54), new Vector2(0.5f, 0.5f));
            powerFill = UIKit.KitImg(pb.transform, "bar_green", new Vector2(100, 46), "Fill");
            powerFill.rectTransform.anchorMin = new Vector2(0, 0); powerFill.rectTransform.anchorMax = new Vector2(1, 1);
            powerFill.rectTransform.offsetMin = new Vector2(4, 4); powerFill.rectTransform.offsetMax = new Vector2(-4, -4);
            powerText = UIKit.Fit(UIKit.Label(pb.transform, "", 30, Color.white, TextAnchor.MiddleCenter, 3), 16);
            powerText.rectTransform.Fill(12, 0, 12, 4);
            rewardText = UIKit.Label(br.transform, "", 32, new Color(0.55f, 0.36f, 0.05f), TextAnchor.MiddleCenter, 0);
            rewardText.horizontalOverflow = HorizontalWrapMode.Wrap; rewardText.resizeTextForBestFit = true; rewardText.resizeTextMinSize = 18; rewardText.resizeTextMaxSize = 32;
            rewardText.rectTransform.Place(0.5f, 0, new Vector2(0, 62), new Vector2(840, 100), new Vector2(0.5f, 0.5f));

            tickets = UIKit.Label(content, "", 32, UIKit.Ink, TextAnchor.MiddleCenter, 0);
            tickets.rectTransform.Place(0.5f, 0, new Vector2(0, 190), new Vector2(900, 90), new Vector2(0.5f, 0.5f));
            go = UIKit.KitBtn(content, "btn_green", new Vector2(460, 126), L.T("출격"), 48, Deploy, "SurvGo");
            UIKit.Fit(UIKit.LabelOf(go), 22);
            ((RectTransform)go.transform).Place(0.5f, 0, new Vector2(-110, 6), new Vector2(460, 126), new Vector2(0.5f, 0));
            ammo = UIKit.ColorBtn(content, new Color(0.55f, 0.36f, 0.22f), new Vector2(230, 112), L.T("총알 변경"), 32, () => { Close(); H.Open<WeaponPopup>(); });
            ammo.name = "SurvAmmo";
            UIKit.Fit(UIKit.LabelOf(ammo), 18);
            ((RectTransform)ammo.transform).Place(0.5f, 0, new Vector2(260, 12), new Vector2(230, 112), new Vector2(0.5f, 0));
        }

        Button Arrow(string name, float x, bool flip, System.Action a)
        {
            var b = UIKit.ColorBtn(content, new Color(0.55f, 0.36f, 0.22f), new Vector2(74, 150), "", 40, a);
            b.name = name;
            ((RectTransform)b.transform).Place(0.5f, 1, new Vector2(x, -342), new Vector2(74, 150), new Vector2(0.5f, 0.5f));
            var ic = UIKit.KitImg(b.transform, "i_play", new Vector2(42, 42), "Arrow");
            ic.rectTransform.Place(0.5f, 0.5f, new Vector2(0, 4), new Vector2(42, 42), new Vector2(0.5f, 0.5f));
            ic.rectTransform.localScale = new Vector3(flip ? -1 : 1, 1, 1);
            ic.raycastTarget = false;
            return b;
        }

        public override void Open()
        {
            int sel = GM.SurvSel;
            concept = sel / 5 + 1;
            ShownStage = sel;
            base.Open();
        }

        /// <summary>구역 넘기기 (잠긴 구역도 구경은 됨)</summary>
        public void Go(int c)
        {
            c = Mathf.Clamp(c, 1, Tables.SurvConcepts.Count);
            if (c == concept) return;
            concept = c;
            int first = (c - 1) * 5;
            ShownStage = Mathf.Clamp(GM.SurvTop, first, first + 4);
            AudioManager.Play(AudioManager.Sfx.UiClick);
            Refresh();
        }

        /// <summary>서브 칸 고르기 (잠긴 칸도 브리핑은 보임)</summary>
        public void Pick(int sub)
        {
            ShownStage = (concept - 1) * 5 + Mathf.Clamp(sub, 0, 4);
            AudioManager.Play(AudioManager.Sfx.UiClick);
            Refresh();
        }

        // 이름을 Start 로 하면 Unity 가 창이 처음 켜질 때 저절로 불러 바로 입장해 버림 (12-01 시험에서 잡음)
        void Deploy()
        {
            if (ShownStage > GM.SurvTop) { H.Toast(L.T("앞 스테이지를 먼저 깨야 합니다")); return; }
            if (GM.SurvCleared(ShownStage) && GM.SurvCleared(GM.SurvTotal - 1) == false)
            {
                // 이미 깬 스테이지 = 보상 없이 입장을 씀 → 한 번 물어봄
                int id = ShownStage;
                ConfirmPopup.Ask(L.T("이미 깬 스테이지예요.\n영구 능력치는 다시 받지 않고\n입장 횟수는 줄어들어요. 들어갈까요?"), () => Enter(id), "생존의 던전", "입장");
                return;
            }
            Enter(ShownStage);
        }

        void Enter(int id)
        {
            var e = GM.StartSurvival(id);
            if (e != null) { Msg(e); return; }
            if (gameObject.activeSelf) Close();
        }

        public override void Refresh()
        {
            var con = Tables.SurvConcept(concept);
            var st = Tables.SurvStage(ShownStage);
            if (con == null || st == null) return;
            U2.SetHead(statBody, L.T("누적 영구 능력치") + " · " + L.F("정복 {0} / {1}", S.survivalCleared, GM.SurvTotal));
            string St(string k, double v) => GameManager.SurvStatText(k, v);
            statBody.text = $"{St("Atk", Stats.SurvAtk)}  ·  {St("Spd", Stats.SurvSpd)}  ·  {St("Boss", Stats.SurvBoss)}\n{St("Gold", Stats.SurvGold)}  ·  {St("Crit", Stats.SurvCrit)}  ·  {St("Base", Stats.SurvBase)}";

            thumb.texture = Resources.Load<Texture2D>("Art/Map/" + con.map);
            bool open = (concept - 1) * 5 <= GM.SurvTop;
            thumb.color = open ? con.tint : con.tint * new Color(0.5f, 0.5f, 0.5f, 1);
            conBoss.sprite = Art.Zombie(con.bosses.Length > 0 ? con.bosses[0] : "ogre")[0];
            conBoss.color = open ? Color.white : new Color(0.15f, 0.12f, 0.1f, 1);
            conElem.sprite = SurvUI.Gimmick(con.gimmick);
            conName.text = $"{concept}. {L.T(con.name)}";
            conSub.text = L.F("{0} 속성", L.T(con.element)) + " · " + L.T(Tables.SurvGimmick(con.gimmick)?.name ?? "");
            int done = Mathf.Clamp(S.survivalCleared - (concept - 1) * 5, 0, 5);
            conProg.text = L.F("정복 {0}/5", done);
            bool ready = GM.SurvConceptReady(concept), got = S.survivalConceptClaimed.Contains(concept);
            claim.gameObject.SetActive(done >= 5);
            UIKit.SetOn(claim, ready);
            UIKit.LabelOf(claim).text = got ? L.T("정복 완료") : L.T("정복 보상 받기");
            UIKit.SetOn(prev, concept > 1);
            UIKit.SetOn(next, concept < Tables.SurvConcepts.Count);
            for (int i = 0; i < pips.Length; i++)
            {
                bool rd = GM.SurvConceptReady(i + 1);
                pips[i].color = i + 1 == concept ? Color.white : rd ? UIKit.Red : GM.SurvConceptDone(i + 1) ? new Color(0.98f, 0.78f, 0.45f) : new Color(0.5f, 0.4f, 0.32f);
                pips[i].rectTransform.localScale = Vector3.one * (i + 1 == concept ? 1.35f : 1f);
            }
            for (int i = 0; i < 5; i++)
            {
                int id = (concept - 1) * 5 + i;
                bool cl = GM.SurvCleared(id), lockd = id > GM.SurvTop, sel = id == ShownStage;
                nodes[i].bg.sprite = Art.Kit(sel ? "tile_gold" : "tile");
                nodes[i].bg.color = lockd ? new Color(0.6f, 0.58f, 0.55f) : Color.white;
                nodes[i].label.text = $"{concept}-{i + 1}";
                nodes[i].lockIcon.SetActive(lockd);
                nodes[i].mark.gameObject.SetActive(!lockd);
                nodes[i].mark.sprite = Art.Kit(cl ? "i_check_w" : i == 4 ? "i_skull" : "i_sword");
                nodes[i].mark.color = cl ? new Color(0.5f, 0.88f, 0.38f) : Color.white;
            }

            stageHead.text = $"{st.Label} {L.T(st.name)}  <size=28><color=#8a5a30>{L.T(st.subType)}</color></size>";
            var sb = new StringBuilder();
            void Gim(string gid)
            {
                var g = Tables.SurvGimmick(gid);
                if (g == null) return;
                if (sb.Length > 0) sb.Append('\n');
                sb.Append($"<color=#b04a28>[{L.T(g.name)}]</color> {L.T(g.desc)}");
            }
            Gim(con.gimmick);
            if (st.subGimmick.Length > 0) Gim(st.subGimmick);
            if (st.sub == 5) { sb.Append('\n'); sb.Append($"<color=#b04a28>[{L.T("지배자")}]</color> " + L.F("{0}초마다 공성 충격파와 호위 좀비", Tables.Ci("Surv_Slam_Gap"))); }
            gimText.text = sb.ToString();
            var mg = Tables.SurvGimmick(con.gimmick);
            hintText.text = mg != null ? L.F("추천 파훼: {0}", L.T(mg.hint)) : "";
            double rec = Tables.SurvRecPower(st), mine = Stats.CombatPower(), r = rec > 0 ? mine / rec : 1;
            powerFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp((float)r, 0.03f, 1f), 1);
            powerFill.sprite = Art.Kit(r >= 1 ? "bar_green" : r >= 0.6 ? "bar_teal" : "bar_red");
            powerFill.color = r >= 1 ? Color.white : r >= 0.6 ? new Color(1f, 0.85f, 0.4f) : Color.white;
            powerText.text = $"{L.T("내 전투력")} {Num.F4(mine)} / {L.T("권장")} {Num.F4(rec)}  ({(r >= 1 ? L.T("여유") : r >= 0.6 ? L.T("도전") : L.T("위험"))})";
            bool cleared = GM.SurvCleared(ShownStage);
            rewardText.text = cleared ? $"<color=#5a8a30>{L.T("획득 완료")}: {GameManager.SurvStatText(st.stat, st.statVal)}</color>"
                : $"{L.T("클리어 보상")}: {L.T("영구")} {GameManager.SurvStatText(st.stat, st.statVal)}" + (st.firstGems > 0 ? $" · {L.T("다이아")} {st.firstGems}" : "")
                  + (st.sub == 5 ? $"\n<size=26>{L.F("구역 정복 보상: 공격력 +{0}% · 다이아 {1}", con.clearAtk.ToString("0.#"), con.clearGems)}</size>" : "");
            int t = GM.SurvTickets, ad = GM.SurvAdLeft;
            tickets.text = L.T("오늘 입장") + $" {t}/{Tables.Ci("Surv_Tickets")} · " + L.T("광고") + $" {ad}/{Tables.Ci("Surv_Ad_Daily")}" +
                           "\n<size=26>" + L.T("실패해도 사용한 입장은 돌아오지 않습니다") + "</size>";
            bool can = ShownStage <= GM.SurvTop;
            UIKit.LabelOf(go).text = !can ? L.T("잠김") : t > 0 ? L.T("출격") : ad > 0 ? L.T("광고 보고 출격") : L.T("내일 다시");
            UIKit.SetOn(go, can && (t > 0 || ad > 0));
        }
    }

    // =====================================================================
    // 레벨업: 3장 중 하나
    // =====================================================================
    public class SurvivalBuffPopup : Popup
    {
        protected override Vector2 Size => new(1030, 960);
        protected override string Title => "레벨 업!";
        protected override bool PillTitle => true;
        protected override bool CloseOnDim => false;
        class CardUi { public RectTransform rt; public Image bg, frame, icon, tag; public Text tagT, name, lv, desc, who; public Button b; public Image type; }
        readonly CardUi[] cards = new CardUi[3];
        Text info;
        Button reroll, buildBtn;
        float pop;
        static SurvivalRun Run => SurvivalRun.Cur;
        public static bool IsOpen { get { var p = HUD.I ? HUD.I.Get<SurvivalBuffPopup>() : null; return p && p.gameObject.activeSelf; } }
        public string CardText(int i) => cards[i].name.text;
        public Button CardBtn(int i) => cards[i].b;
        public Button RerollBtn => reroll;

        protected override void Build()
        {
            var x = panel.Find("Close"); if (x) x.gameObject.SetActive(false);   // 닫기 없음 (하나는 골라야 함)
            for (int i = 0; i < 3; i++)
            {
                int k = i;
                var c = new CardUi();
                c.b = UIKit.KitBtn(content, "slot_light", new Vector2(304, 540), null, 0, () => Choose(k), "SurvCard" + i);
                c.bg = c.b.GetComponent<Image>();
                c.rt = (RectTransform)c.b.transform;
                c.rt.Place(0.5f, 1, new Vector2((i - 1) * 316, -10), new Vector2(304, 540), new Vector2(0.5f, 1));
                c.frame = UIKit.KitImg(c.rt, "outline", new Vector2(304, 540), "Frame"); c.frame.rectTransform.Fill(-3, -3, -3, -3); c.frame.raycastTarget = false;
                c.tag = UIKit.Box(c.rt, Color.white, "Tag"); c.tag.raycastTarget = false;
                c.tag.rectTransform.Place(0.5f, 1, new Vector2(0, -18), new Vector2(264, 58), new Vector2(0.5f, 1));
                c.tagT = UIKit.Fit(UIKit.Label(c.tag.transform, "", 28, Color.white, TextAnchor.MiddleCenter, 2.5f), 15);
                c.tagT.rectTransform.Fill(8, 2, 8, 4);
                c.icon = UIKit.Img(c.rt, SurvUI.Icon("sword"), new Vector2(168, 168), "Icon"); c.icon.raycastTarget = false; c.icon.preserveAspect = true;
                c.icon.rectTransform.Place(0.5f, 1, new Vector2(0, -184), new Vector2(168, 168), new Vector2(0.5f, 0.5f));
                c.type = UIKit.Img(c.rt, null, new Vector2(74, 60), "Type"); c.type.raycastTarget = false; c.type.preserveAspect = true;
                c.type.rectTransform.Place(1, 1, new Vector2(-18, -232), new Vector2(74, 60), new Vector2(1, 0.5f));
                c.name = UIKit.Fit(UIKit.Label(c.rt, "", 36, UIKit.Ink, TextAnchor.MiddleCenter, 0), 18);
                c.name.rectTransform.Place(0.5f, 1, new Vector2(0, -306), new Vector2(272, 56), new Vector2(0.5f, 0.5f));
                c.lv = UIKit.Label(c.rt, "", 27, new Color(0.62f, 0.4f, 0.2f), TextAnchor.MiddleCenter, 0);
                c.lv.rectTransform.Place(0.5f, 1, new Vector2(0, -352), new Vector2(272, 36), new Vector2(0.5f, 0.5f));
                c.desc = UIKit.Label(c.rt, "", 29, UIKit.Ink, TextAnchor.UpperCenter, 0);
                c.desc.horizontalOverflow = HorizontalWrapMode.Wrap; c.desc.resizeTextForBestFit = true; c.desc.resizeTextMinSize = 18; c.desc.resizeTextMaxSize = 29; c.desc.lineSpacing = 1.12f;
                c.desc.rectTransform.Place(0.5f, 1, new Vector2(0, -384), new Vector2(262, 112), new Vector2(0.5f, 1));
                c.who = UIKit.Fit(UIKit.Label(c.rt, "", 25, new Color(0.35f, 0.5f, 0.2f), TextAnchor.MiddleCenter, 0), 15);
                c.who.rectTransform.Place(0.5f, 0, new Vector2(0, 30), new Vector2(272, 34), new Vector2(0.5f, 0.5f));
                cards[i] = c;
            }
            info = UIKit.Label(content, "", 30, UIKit.Ink, TextAnchor.MiddleCenter, 0);
            info.rectTransform.Place(0.5f, 0, new Vector2(0, 176), new Vector2(920, 50), new Vector2(0.5f, 0.5f));
            UIKit.Fit(info, 18);
            reroll = UIKit.ColorBtn(content, new Color(0.3f, 0.55f, 0.95f), new Vector2(420, 110), L.T("다시 뽑기"), 36, Reroll);
            reroll.name = "SurvReroll";
            UIKit.Fit(UIKit.LabelOf(reroll), 18);
            ((RectTransform)reroll.transform).Place(0.5f, 0, new Vector2(-130, 10), new Vector2(420, 110), new Vector2(0.5f, 0));
            buildBtn = UIKit.ColorBtn(content, new Color(0.55f, 0.36f, 0.22f), new Vector2(240, 110), L.T("내 빌드"), 34, () => H.Open<SurvivalBuildPopup>());
            UIKit.Fit(UIKit.LabelOf(buildBtn), 18);
            ((RectTransform)buildBtn.transform).Place(0.5f, 0, new Vector2(220, 10), new Vector2(240, 110), new Vector2(0.5f, 0));
        }

        public static void Show()
        {
            if (HUD.I == null || Run == null) return;
            Time.timeScale = 0f;   // 사용자 결정: 레벨업 즉시 일시정지
            var p = HUD.I.Open<SurvivalBuffPopup>();
            p.pop = 0.22f;
            AudioManager.Play(AudioManager.Sfx.Upgrade);
        }

        public override void Refresh()
        {
            var run = Run; if (run == null) return;
            title.text = L.F("레벨 업! Lv.{0}", run.OfferLv);
            for (int i = 0; i < 3; i++)
            {
                var c = cards[i];
                bool on = i < run.offer.Count;
                c.rt.gameObject.SetActive(on);
                if (!on) continue;
                var b = run.offer[i];
                int lv = run.Lv(b.id) + 1;
                var col = SurvUI.Cat(b);
                c.tag.color = col; c.frame.color = col;
                c.bg.color = b.T3 ? new Color(1f, 0.93f, 0.68f) : Color.Lerp(Color.white, col, 0.12f);
                c.tagT.text = SurvUI.CatName(b);
                c.icon.sprite = SurvUI.Icon(b.icon);
                c.type.gameObject.SetActive(b.cat == "Bullet");
                if (b.cat == "Bullet") c.type.sprite = WeaponPopup.TypeIcon(b.type);
                c.name.text = L.T(b.name);
                c.lv.text = b.maxLv >= 99 ? L.F("{0}번째", lv) : b.maxLv == 1 ? L.T("한 번만") : lv == 1 ? L.T("새로 얻음") + $" (1/{b.maxLv})" : $"Lv.{lv - 1} > Lv.{lv}" + (lv >= b.maxLv ? " MAX" : "");
                c.desc.text = b.Text(lv);
                c.who.text = b.cat == "Bullet" ? SurvUI.Who(b) : b.cat == "Counter" ? L.T(Tables.SurvGimmick(b.gimmick)?.name ?? "") + " " + L.T("파훼") : "";
            }
            var bw = BaseWall.I;
            info.text = L.F("보유 버프 {0}개", run.order.Count) + (bw ? " · " + L.F("본진 {0}%", Mathf.CeilToInt((float)bw.Ratio * 100)) : "") + " · " + GM.SurvGimmickNames();
            int f = run.rerollFree, ad = run.rerollAd;
            UIKit.LabelOf(reroll).text = f > 0 ? L.F("다시 뽑기 (무료 {0})", f) : ad > 0 ? L.F("광고 보고 다시 뽑기 ({0})", ad) : L.T("다시 뽑기 끝");
            UIKit.SetOn(reroll, f > 0 || ad > 0);
        }

        void Reroll()
        {
            var run = Run; if (run == null) return;
            if (run.rerollFree > 0) { run.rerollFree--; run.RollOffer(); pop = 0.22f; AudioManager.Play(AudioManager.Sfx.UiClick); Refresh(); return; }
            if (run.rerollAd <= 0) return;
            AdService.Show("survival_reroll", () =>
            {
                if (Run != run || !gameObject.activeSelf || run.rerollAd <= 0) return;
                run.rerollAd--; run.RollOffer(); pop = 0.22f; Refresh();
            });
        }

        public void Choose(int i)
        {
            var run = Run;
            if (run == null) { ForceClose(); return; }
            if (i < 0 || i >= run.offer.Count || pop > 0.12f) return;   // 나타나자마자 잘못 누름 막기
            var b = run.offer[i];
            run.Pick(b);
            AudioManager.Play(b.T3 ? AudioManager.Sfx.Victory : AudioManager.Sfx.Merge);
            HUD.I?.Banner(L.T(b.name) + "!", SurvUI.Cat(b));
            if (run.pending > 0)
            {
                run.RollOffer();
                if (run.offer.Count > 0) { pop = 0.22f; Refresh(); return; }
                run.pending = 0;
            }
            Hide();
        }

        void Update()
        {
            if (pop > 0) pop -= Time.unscaledDeltaTime;
            float k = 1f - Mathf.Clamp01(pop / 0.22f);
            for (int i = 0; i < 3; i++) if (cards[i].rt.gameObject.activeSelf && pop > -0.1f) cards[i].rt.localScale = Vector3.one * (0.82f + 0.18f * k);
            if (panel.localScale != Vector3.one) panel.localScale = Vector3.MoveTowards(panel.localScale, Vector3.one, Time.unscaledDeltaTime * 1.2f);
        }

        void Hide()
        {
            base.Close();
            Time.timeScale = 1f;
        }

        /// <summary>판이 끝남 · 나감</summary>
        public static void ForceClose() { var p = HUD.I ? HUD.I.Get<SurvivalBuffPopup>() : null; if (p && p.gameObject.activeSelf) p.Hide(); }

        /// <summary>뒤로 가기로는 안 닫힘 (하나는 골라야 함) · 판이 없으면 닫음</summary>
        public override void Close() { if (Run == null) Hide(); else H.Toast(L.T("버프를 하나 골라 주세요")); }

        void OnDisable() { if (Time.timeScale == 0f && !Application.isEditor) Time.timeScale = 1f; }
    }

    // =====================================================================
    // 내 빌드 · 기믹 설명
    // =====================================================================
    public class SurvivalBuildPopup : Popup
    {
        protected override Vector2 Size => new(980, 1480);
        protected override string Title => "내 빌드";
        protected override bool PillTitle => true;
        RectTransform list;
        Text gim;
        bool paused;
        public string GimText => gim ? gim.text : "";
        public int Rows => list ? list.childCount : 0;

        protected override void Build()
        {
            gim = U2.InfoBox(content, L.T("지금 기믹"), 0, 870, 250, "SurvGim");
            SkinPopup.MakeScroll(content, new Vector2(0, -270), new Vector2(870, 1040), out list);
        }

        public override void Open()
        {
            base.Open();
            // 전투 중에 열면 잠깐 멈춤 (레벨업 창 위에서 열면 이미 멈춰 있음)
            paused = false;
            if (Time.timeScale > 0f && SurvivalRun.Cur != null) { Time.timeScale = 0f; paused = true; }
        }

        public override void Close()
        {
            base.Close();
            if (paused && !SurvivalBuffPopup.IsOpen) Time.timeScale = 1f;
            paused = false;
        }

        public override void Refresh()
        {
            var run = SurvivalRun.Cur;
            for (int i = list.childCount - 1; i >= 0; i--) DestroyImmediate(list.GetChild(i).gameObject);
            if (run == null) { gim.text = ""; return; }
            var sb = new StringBuilder();
            foreach (var id in run.gimmicks)
            {
                var g = Tables.SurvGimmick(id);
                if (g == null) continue;
                if (sb.Length > 0) sb.Append('\n');
                sb.Append($"<color=#b04a28>[{L.T(g.name)}]</color> {L.T(g.desc)}");
            }
            gim.text = sb.ToString();
            var rows = new List<SurvBuffRow>();
            foreach (var b in Tables.SurvBuffs) if (run.Has(b.id)) rows.Add(b);
            rows.Sort((a, b) => Order(a).CompareTo(Order(b)));
            list.sizeDelta = new Vector2(0, Mathf.Max(1, rows.Count) * 132 + 10);
            if (rows.Count == 0)
            {
                var e = UIKit.Label(list, L.T("아직 고른 버프가 없어요"), 34, UIKit.Ink, TextAnchor.MiddleCenter, 0);
                e.rectTransform.Place(0.5f, 1, new Vector2(0, -60), new Vector2(800, 60), new Vector2(0.5f, 0.5f));
            }
            for (int i = 0; i < rows.Count; i++)
            {
                var b = rows[i];
                int lv = run.Lv(b.id);
                var rb = UIKit.Row(list, "Buff_" + b.id);
                rb.rectTransform.Place(0.5f, 1, new Vector2(0, -i * 132 - 4), new Vector2(850, 122), new Vector2(0.5f, 1));
                var fr = UIKit.KitImg(rb.transform, "outline", new Vector2(850, 122), "Frame"); fr.rectTransform.Fill(); fr.color = SurvUI.Cat(b); fr.raycastTarget = false;
                var ic = UIKit.Img(rb.transform, SurvUI.Icon(b.icon), new Vector2(92, 92), "Icon"); ic.raycastTarget = false; ic.preserveAspect = true;
                ic.rectTransform.Place(0, 0.5f, new Vector2(64, 3), new Vector2(92, 92), new Vector2(0.5f, 0.5f));
                var nm = UIKit.Fit(UIKit.Label(rb.transform, $"{L.T(b.name)}  <size=26>{(b.maxLv == 1 ? "" : "Lv." + lv)}</size>", 34, Color.white, TextAnchor.MiddleLeft, 3), 18);
                nm.rectTransform.Place(0, 0.5f, new Vector2(126, 24), new Vector2(690, 46), new Vector2(0, 0.5f));
                var ds = UIKit.Fit(UIKit.Label(rb.transform, b.Text(lv), 27, UIKit.Cream, TextAnchor.MiddleLeft, 2), 15);
                ds.rectTransform.Place(0, 0.5f, new Vector2(126, -24), new Vector2(690, 44), new Vector2(0, 0.5f));
            }
        }
        static int Order(SurvBuffRow b) => b.T3 ? 0 : b.cat == "Counter" ? 1 : b.cat == "Bullet" ? 2 : b.cat == "Uni" ? 3 : 4;
    }

    // =====================================================================
    // 전투 중 위쪽 표시
    // =====================================================================
    public class SurvivalHud : MonoBehaviour
    {
        RectTransform root;
        Text lvT, expT, waveT, baseT;
        Image expFill, baseFill, vignette;
        Button build, quit;
        readonly Image[] chips = new Image[3];
        static GameManager GM => GameManager.I;
        public bool Shown => root && root.gameObject.activeSelf;
        public string WaveText => waveT ? waveT.text : "";
        public string LvText => lvT ? lvT.text : "";
        public string BuildText => build ? UIKit.LabelOf(build).text : "";

        public static SurvivalHud Make(RectTransform parent)
        {
            var h = parent.gameObject.AddComponent<SurvivalHud>();
            h.Build(parent);
            return h;
        }

        void Build(RectTransform parent)
        {
            vignette = UIKit.Plain(parent, new Color(0.9f, 0.1f, 0.05f, 0f), "SurvDanger");
            vignette.rectTransform.Place(0.5f, 0, Vector2.zero, new Vector2(1400, 40), new Vector2(0.5f, 0));
            vignette.raycastTarget = false;
            vignette.gameObject.SetActive(false);
            root = UIKit.Rect(parent, "SurvHud").Place(0.5f, 1f, new Vector2(-68, -98), new Vector2(600, 320), new Vector2(0.5f, 1f));
            var bg = UIKit.KitImg(root, "panel_brown", new Vector2(100, 100), "Bg"); bg.color = new Color(1, 1, 1, 0.9f); bg.rectTransform.Fill(); bg.raycastTarget = false;
            var badge = UIKit.KitImg(root, "tile_gold", new Vector2(120, 92), "LvBadge"); badge.raycastTarget = false;
            badge.preserveAspect = false;
            badge.rectTransform.Place(0, 1, new Vector2(18, -18), new Vector2(120, 92), new Vector2(0, 1));
            lvT = UIKit.Label(badge.transform, "", 32, Color.white, TextAnchor.MiddleCenter, 3);
            lvT.rectTransform.Fill(2, 6, 2, 0);
            expFill = Bar("Exp", -64, "bar_teal", 148, 432, 56, out expT, 30);
            waveT = UIKit.Fit(UIKit.Label(root, "", 34, UIKit.Gold, TextAnchor.MiddleCenter, 3), 18);
            waveT.rectTransform.Place(0.5f, 1, new Vector2(0, -136), new Vector2(560, 46), new Vector2(0.5f, 0.5f));
            baseFill = Bar("Base", -190, "bar_green", 20, 560, 46, out baseT, 28);
            for (int i = 0; i < 3; i++)
            {
                int k = i;
                chips[i] = UIKit.Img(root, SurvUI.Gimmick("poison"), new Vector2(70, 70), "Chip" + i);
                chips[i].rectTransform.Place(0, 0, new Vector2(56 + i * 80, 56), new Vector2(70, 70), new Vector2(0.5f, 0.5f));
                var b = chips[i].gameObject.AddComponent<Button>(); b.transition = Selectable.Transition.None;
                b.onClick.AddListener(() => HUD.I.Open<SurvivalBuildPopup>());
            }
            build = UIKit.ColorBtn(root, new Color(0.55f, 0.36f, 0.22f), new Vector2(170, 76), L.T("빌드"), 30, () => HUD.I.Open<SurvivalBuildPopup>());
            build.name = "SurvBuild";
            UIKit.Fit(UIKit.LabelOf(build), 16);
            ((RectTransform)build.transform).Place(1, 0, new Vector2(-258, 56), new Vector2(160, 76), new Vector2(0.5f, 0.5f));
            quit = UIKit.ColorBtn(root, new Color(0.6f, 0.2f, 0.15f, 0.9f), new Vector2(150, 76), L.T("포기"), 30, () =>
            {
                ConfirmPopup.Ask(L.T("던전을 포기할까요?\n(사용한 티켓은 돌아오지 않습니다)"), () => { if (GM.mode == GameManager.Mode.Survival) GM.ExitDungeon(); });
            });
            quit.name = "SurvQuit";
            ((RectTransform)quit.transform).Place(1, 0, new Vector2(-92, 56), new Vector2(150, 76), new Vector2(0.5f, 0.5f));
            root.gameObject.SetActive(false);
        }

        Image Bar(string name, float y, string kit, float x, float w, float h, out Text t, int fs)
        {
            var tr = UIKit.KitImg(root, "bar_track", new Vector2(w, h), name + "Track"); tr.raycastTarget = false;
            tr.rectTransform.Place(0, 1, new Vector2(x, y), new Vector2(w, h), new Vector2(0, 0.5f));
            var f = UIKit.KitImg(tr.transform, kit, new Vector2(w, h), "Fill"); f.raycastTarget = false;
            f.rectTransform.anchorMin = Vector2.zero; f.rectTransform.anchorMax = Vector2.one;
            f.rectTransform.offsetMin = new Vector2(4, 4); f.rectTransform.offsetMax = new Vector2(-4, -4);
            t = UIKit.Fit(UIKit.Label(tr.transform, "", fs, Color.white, TextAnchor.MiddleCenter, 2.5f), 14);
            t.rectTransform.Fill(8, 0, 8, 4);
            return f;
        }

        static void Fill(Image f, float k) { var a = new Vector2(Mathf.Clamp(k, 0.02f, 1f), 1); if (f.rectTransform.anchorMax != a) f.rectTransform.anchorMax = a; }
        static void Set(Text t, string s) { if (t.text != s) t.text = s; }

        void Update()
        {
            if (GM == null || !root) return;
            var run = SurvivalRun.Cur;
            bool on = GM.mode == GameManager.Mode.Survival && run != null;
            if (root.gameObject.activeSelf != on) root.gameObject.SetActive(on);
            if (!on) { if (vignette.gameObject.activeSelf) vignette.gameObject.SetActive(false); return; }
            Set(lvT, "Lv." + run.lv);
            Fill(expFill, run.Exp01);
            Set(expT, run.lv >= SurvivalRun.MaxLv ? "MAX" : $"EXP {run.exp} / {run.NeedExp}");
            Set(waveT, GM.SurvBossPhase ? L.T("지배자 결전!") : L.F("웨이브 {0}/{1} · 남은 좀비 {2}", run.wave, GM.SurvWaves, GM.SurvLeft));
            var bw = BaseWall.I;
            float r = bw ? (float)bw.Ratio : 1f;
            Fill(baseFill, r);
            baseFill.sprite = Art.Kit(r > 0.4f ? "bar_green" : "bar_red");
            Set(baseT, L.F("본진 {0}%", Mathf.CeilToInt(r * 100)) + (run.shield > 0.5 ? " +" + L.T("보호막") : ""));
            for (int i = 0; i < chips.Length; i++)
            {
                bool c = i < run.gimmicks.Count;
                if (chips[i].gameObject.activeSelf != c) chips[i].gameObject.SetActive(c);
                if (c) chips[i].sprite = SurvUI.Gimmick(run.gimmicks[i]);
            }
            Set(UIKit.LabelOf(build), L.F("빌드 {0}", run.order.Count));
            // 본진이 위험하면 화면 아래 가장자리 붉은 맥동
            bool danger = r < 0.4f;
            if (vignette.gameObject.activeSelf != danger) vignette.gameObject.SetActive(danger);
            if (danger) vignette.color = new Color(0.9f, 0.1f, 0.05f, 0.18f + 0.22f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 4f)));
        }
    }
}

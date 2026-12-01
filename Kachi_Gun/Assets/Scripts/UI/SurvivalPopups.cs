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
    // 로비: 전체 모험 맵 (구역 1~10 · 스테이지 50 연속 맵 + 카피바라 이동)
    // =====================================================================
    public class SurvivalPopup : Popup
    {
        protected override Vector2 Size => new(1010, 1740);
        protected override string Title => "생존의 던전";
        protected override bool PillTitle => true;
        protected override string[] DotKeys => new[] { "survival" };

        const float MapW = 910f, ViewH = 898f;
        const float ZoneH = 560f, PadBot = 68f, PadTop = 94f;
        const int ZoneCount = 10, StageCount = 50;
        const float MapH = PadBot + ZoneCount * ZoneH + PadTop;
        const string SeenNodePref = "Kachi.SurvMapSeen";

        Text statBody, stageHead, gimText, hintText, rewardText, tickets;
        Text briefZoneT;
        Image briefElem;
        Button go, ammo, claim, mapLocateBtn, mapRewardBtn;
        ScrollRect mapScroll;
        RectTransform mapInner;

        // 구역 10개 요소
        class ZoneUi
        {
            public RawImage bg;
            public Image boss, boss2, elem, claimBg, bossCheck;
            public Text prog;
            public Button claimBtn;
            public GameObject claimDot;
        }
        readonly ZoneUi[] zones = new ZoneUi[ZoneCount];

        // 스테이지 50개 노드 + 길 49구간
        class NodeUi
        {
            public RectTransform rt;
            public Button btn;
            public Image bg, mark;
            public Text label;
            public GameObject lockIcon;
        }
        readonly NodeUi[] nodes = new NodeUi[StageCount];
        readonly List<Image>[] roadDots = new List<Image>[StageCount - 1];
        readonly Vector2[] nodePos = new Vector2[StageCount];

        // 강조 고리 · 이동하는 카피바라
        RectTransform frontierFx, selRing, capyRt, capyBodyRt;
        Image frontierGlow, frontierRing, capyImg, capyShadow;
        Sprite[] capyFrames;
        int capySkin = -1;

        int concept = 1;
        int capyNode;
        int walkFrom, walkTo;
        float walkT = 1f, animT, scrollTarget = -1f;
        bool followCapy;
        float capyFacing = 1f;
        readonly Queue<int> walkQueue = new();

        public int ShownConcept => concept;
        public int ShownStage { get; private set; }
        public int CapyNode => capyNode;
        public bool CapyWalking => walkQueue.Count > 0 || walkT < 1f;
        public string GoText => go ? UIKit.LabelOf(go).text : "";
        public string StatText => statBody ? statBody.text : "";

        static Vector2 CalcNodePos(int id)
        {
            int c = id / 5, sub = id % 5;
            float dir = c % 2 == 0 ? 1f : -1f;
            float y0 = PadBot + c * ZoneH;
            float x = sub switch { 0 => -245f, 1 => -20f, 2 => 235f, 3 => 155f, _ => -15f } * dir;
            float y = y0 + sub switch { 0 => 68f, 1 => 166f, 2 => 264f, 3 => 378f, _ => 474f };
            return new Vector2(x, y);
        }

        static Vector2 RoadPoint(Vector2 a, Vector2 b, float t)
        {
            Vector2 mid = (a + b) * 0.5f;
            Vector2 d = b - a;
            Vector2 perp = new Vector2(-d.y, d.x).normalized;
            float bend = Mathf.Clamp(d.magnitude * 0.14f, 12f, 34f) * (a.x <= b.x ? 1f : -1f);
            Vector2 ctrl = mid + perp * bend;
            float u = 1f - t;
            return u * u * a + 2f * u * t * ctrl + t * t * b;
        }

        protected override void Build()
        {
            // 1. 누적 영구 능력치 (상단)
            statBody = U2.InfoBox(content, "", 0, MapW, 134, "SurvStats");
            statBody.alignment = TextAnchor.MiddleCenter;

            // 2. 전체 모험 맵 뷰포트
            var view = UIKit.Rect(content, "SurvMap").Place(0.5f, 1, new Vector2(0, -144), new Vector2(MapW, ViewH), new Vector2(0.5f, 1));
            var vBg = view.gameObject.AddComponent<Image>();
            vBg.color = new Color(0.392f, 0.298f, 0.416f, 1f);
            view.gameObject.AddComponent<RectMask2D>();
            mapScroll = view.gameObject.AddComponent<ScrollRect>();
            mapScroll.horizontal = false;
            mapScroll.vertical = true;
            mapScroll.movementType = ScrollRect.MovementType.Elastic;
            mapScroll.elasticity = 0.08f;
            mapScroll.inertia = true;
            mapScroll.decelerationRate = 0.12f;
            mapScroll.scrollSensitivity = 48f;

            mapInner = UIKit.Rect(view, "MapInner");
            mapInner.anchorMin = new Vector2(0.5f, 0f);
            mapInner.anchorMax = new Vector2(0.5f, 0f);
            mapInner.pivot = new Vector2(0.5f, 0f);
            mapInner.anchoredPosition = Vector2.zero;
            mapInner.sizeDelta = new Vector2(MapW, MapH);
            mapScroll.content = mapInner;

            // 2-A. 바닥 풀밭 · 꼭대기 하늘 + 구역별 연속 바이옴 배경 (1~10)
            var botCap = UIKit.Plain(mapInner, new Color(0.698f, 0.776f, 0.459f), "BotCap");
            botCap.raycastTarget = false;
            botCap.rectTransform.Place(0.5f, 0, Vector2.zero, new Vector2(MapW, PadBot + 4f), new Vector2(0.5f, 0));
            var topCap = UIKit.Plain(mapInner, new Color(0.392f, 0.298f, 0.416f), "TopCap");
            topCap.raycastTarget = false;
            topCap.rectTransform.Place(0.5f, 0, new Vector2(0, PadBot + ZoneCount * ZoneH - 2f), new Vector2(MapW, PadTop + 4f), new Vector2(0.5f, 0));

            for (int c = 0; c < ZoneCount; c++)
            {
                var con = Tables.SurvConcept(c + 1);
                var rt = UIKit.Rect(mapInner, "MapZoneBg_" + (c + 1));
                rt.Place(0.5f, 0, new Vector2(0, PadBot + c * ZoneH - 1f), new Vector2(MapW, ZoneH + 2f), new Vector2(0.5f, 0));
                var raw = rt.gameObject.AddComponent<RawImage>();
                raw.raycastTarget = false;
                var tex = Resources.Load<Texture2D>($"Art/Survival/map_z{c + 1:00}");
                if (tex != null) raw.texture = tex;
                else if (con != null) { raw.texture = Resources.Load<Texture2D>("Art/Map/" + con.map); raw.color = con.tint; }
                zones[c] = new ZoneUi { bg = raw };
            }

            // 2-B. 구불구불한 연결 길 (49구간 · 디딤돌 점선)
            for (int i = 0; i < StageCount; i++) nodePos[i] = CalcNodePos(i);
            var roadLayer = UIKit.Rect(mapInner, "Roads");
            roadLayer.anchorMin = roadLayer.anchorMax = new Vector2(0.5f, 0f);
            roadLayer.pivot = new Vector2(0.5f, 0f);
            roadLayer.sizeDelta = new Vector2(MapW, MapH);
            for (int i = 0; i < StageCount - 1; i++)
            {
                var a = nodePos[i];
                var b = nodePos[i + 1];
                int steps = Mathf.Clamp(Mathf.RoundToInt(Vector2.Distance(a, b) / 36f), 4, 8);
                roadDots[i] = new List<Image>(steps);
                for (int s = 1; s < steps; s++)
                {
                    float t = s / (float)steps;
                    var pt = RoadPoint(a, b, t);
                    var nxt = RoadPoint(a, b, Mathf.Min(1f, t + 0.05f));
                    float ang = Mathf.Atan2(nxt.y - pt.y, nxt.x - pt.x) * Mathf.Rad2Deg;
                    var outDot = UIKit.Box(roadLayer, UIKit.Brown, $"Road_{i}_{s}");
                    outDot.raycastTarget = false;
                    outDot.rectTransform.Place(0.5f, 0, pt, new Vector2(28, 18), new Vector2(0.5f, 0.5f));
                    outDot.rectTransform.localRotation = Quaternion.Euler(0, 0, ang);
                    var inDot = UIKit.Box(outDot.transform, UIKit.Cream, "Fill");
                    inDot.raycastTarget = false;
                    inDot.rectTransform.Fill(3, 3, 3, 3);
                    roadDots[i].Add(inDot);
                }
            }

            // 2-C. 구역 랜드마크 (표지판 · 지배자 초상화 · 정복 보상 상자)
            for (int c = 0; c < ZoneCount; c++)
            {
                int cid = c + 1;
                var con = Tables.SurvConcept(cid);
                if (con == null) continue;
                var zu = zones[c];
                float dir = c % 2 == 0 ? 1f : -1f;
                float y0 = PadBot + c * ZoneH;

                // 구역 표지판 (시작 노드 반대편 넓은 공간)
                var sign = UIKit.KitBtn(mapInner, "wood_dark", new Vector2(364, 102), null, 0, () => Go(cid), "ZoneSign_" + cid);
                ((RectTransform)sign.transform).Place(0.5f, 0, new Vector2(226 * dir, y0 + 82), new Vector2(364, 102), new Vector2(0.5f, 0.5f));
                zu.elem = UIKit.Img(sign.transform, SurvUI.Gimmick(con.gimmick), new Vector2(68, 68), "Elem");
                zu.elem.raycastTarget = false;
                zu.elem.rectTransform.Place(0, 0.5f, new Vector2(18, 2), new Vector2(68, 68), new Vector2(0, 0.5f));
                var zn = UIKit.Fit(UIKit.Label(sign.transform, $"{cid}. {L.T(con.name)}", 32, Color.white, TextAnchor.MiddleLeft, 3), 18);
                zn.rectTransform.Place(0, 0.5f, new Vector2(96, 18), new Vector2(252, 42), new Vector2(0, 0.5f));
                zu.prog = UIKit.Fit(UIKit.Label(sign.transform, "", 24, UIKit.Gold, TextAnchor.MiddleLeft, 2.5f), 15);
                zu.prog.rectTransform.Place(0, 0.5f, new Vector2(96, -20), new Vector2(252, 34), new Vector2(0, 0.5f));

                // 지배자 초상화 (X-5 보스 노드 옆 넓은 공간)
                var bossBtn = UIKit.Rect(mapInner, "ZoneBoss_" + cid).Place(0.5f, 0, new Vector2(-246 * dir, y0 + 448), new Vector2(176, 176), new Vector2(0.5f, 0.5f));
                var bb = bossBtn.gameObject.AddComponent<Button>();
                bb.transition = Selectable.Transition.None;
                bb.onClick.AddListener(() => SelectStage(c * 5 + 4, true, false));
                if (con.bosses.Length > 1)
                {
                    zu.boss2 = UIKit.Img(bossBtn, Art.Zombie(con.bosses[1])[0], new Vector2(142, 142), "Boss2");
                    zu.boss2.preserveAspect = true; zu.boss2.raycastTarget = false;
                    zu.boss2.rectTransform.Place(0.5f, 0.5f, new Vector2(-42 * dir, 14), new Vector2(142, 142), new Vector2(0.5f, 0.5f));
                    zu.boss2.rectTransform.localScale = new Vector3(dir > 0 ? -1 : 1, 1, 1);
                }
                zu.boss = UIKit.Img(bossBtn, Art.Zombie(con.bosses.Length > 0 ? con.bosses[0] : "ogre")[0], new Vector2(172, 172), "BossImg");
                zu.boss.preserveAspect = true;
                zu.boss.rectTransform.Fill();
                zu.boss.rectTransform.localScale = new Vector3(dir > 0 ? -1 : 1, 1, 1);
                zu.bossCheck = UIKit.KitImg(bossBtn, "i_check_w", new Vector2(64, 64), "Done");
                zu.bossCheck.color = new Color(0.45f, 0.92f, 0.36f);
                zu.bossCheck.raycastTarget = false;
                zu.bossCheck.rectTransform.Place(0.5f, 0.5f, Vector2.zero, new Vector2(64, 64), new Vector2(0.5f, 0.5f));

                // 구역 정복 보상 버튼 (지배자 바로 아래)
                zu.claimBtn = UIKit.KitBtn(mapInner, "btn_green", new Vector2(268, 68), "", 24, () => OnZoneChestClick(cid), "ZoneClaim_" + cid);
                ((RectTransform)zu.claimBtn.transform).Place(0.5f, 0, new Vector2(-246 * dir, y0 + 332), new Vector2(268, 68), new Vector2(0.5f, 0.5f));
                zu.claimBg = zu.claimBtn.GetComponent<Image>();
                var chIc = UIKit.KitImg(zu.claimBtn.transform, "i_chest_w", new Vector2(38, 38), "Chest");
                chIc.raycastTarget = false;
                chIc.rectTransform.Place(0, 0.5f, new Vector2(14, 2), new Vector2(38, 38), new Vector2(0, 0.5f));
                var chLb = UIKit.Fit(UIKit.Label(zu.claimBtn.transform, L.T("정복 보상"), 23, Color.white, TextAnchor.MiddleCenter, 2.4f), 14);
                chLb.name = "Label";
                chLb.rectTransform.Fill(52, 4, 16, 2);
                var dot = UIKit.KitImg(zu.claimBtn.transform, "badge", new Vector2(30, 30), "Dot");
                dot.raycastTarget = false;
                dot.rectTransform.Place(1, 1, new Vector2(6, 6), new Vector2(30, 30), new Vector2(1, 1));
                zu.claimDot = dot.gameObject;
            }

            // 2-D. 현재 도전 가능 노드 네온 빛 + 선택 강조 고리
            frontierFx = UIKit.Rect(mapInner, "FrontierFx").Place(0.5f, 0, nodePos[0], new Vector2(160, 160), new Vector2(0.5f, 0.5f));
            frontierGlow = UIKit.Img(frontierFx, Art.Glow, new Vector2(160, 160), "Glow");
            frontierGlow.color = new Color(1f, 0.9f, 0.35f, 0.72f); frontierGlow.raycastTarget = false;
            frontierGlow.rectTransform.Fill();
            frontierRing = UIKit.Img(frontierFx, Art.Ring, new Vector2(122, 122), "Ring");
            frontierRing.color = new Color(1f, 0.94f, 0.5f, 0.95f); frontierRing.raycastTarget = false;
            frontierRing.rectTransform.Place(0.5f, 0.5f, Vector2.zero, new Vector2(122, 122), new Vector2(0.5f, 0.5f));

            selRing = UIKit.Img(mapInner, Art.Ring, new Vector2(142, 142), "SelRing").rectTransform;
            selRing.GetComponent<Image>().color = new Color(1f, 0.98f, 0.8f, 0.98f);
            selRing.GetComponent<Image>().raycastTarget = false;
            selRing.Place(0.5f, 0, nodePos[0], new Vector2(142, 142), new Vector2(0.5f, 0.5f));

            // 2-E. 스테이지 50개 노드
            for (int i = 0; i < StageCount; i++)
            {
                int id = i;
                bool boss = i % 5 == 4;
                Vector2 sz = boss ? new Vector2(114, 114) : new Vector2(96, 98);
                var n = new NodeUi();
                n.btn = UIKit.KitBtn(mapInner, "tile", sz, null, 0, () => SelectStage(id, true, false), "SurvNode_" + i);
                n.rt = (RectTransform)n.btn.transform;
                n.rt.Place(0.5f, 0, nodePos[i], sz, new Vector2(0.5f, 0.5f));
                n.bg = n.btn.GetComponent<Image>();
                n.mark = UIKit.KitImg(n.rt, boss ? "i_skull" : "i_sword", boss ? new Vector2(54, 54) : new Vector2(46, 46), "Mark");
                n.mark.raycastTarget = false;
                n.mark.rectTransform.Place(0.5f, 0.5f, new Vector2(0, 14), boss ? new Vector2(54, 54) : new Vector2(46, 46), new Vector2(0.5f, 0.5f));
                var lk = UIKit.KitImg(n.rt, "lock", new Vector2(28, 40), "Lock");
                lk.raycastTarget = false;
                lk.rectTransform.Place(0.5f, 0.5f, new Vector2(0, 14), new Vector2(28, 40), new Vector2(0.5f, 0.5f));
                n.lockIcon = lk.gameObject;
                n.label = UIKit.Label(n.rt, $"{i / 5 + 1}-{i % 5 + 1}", boss ? 28 : 25, Color.white, TextAnchor.MiddleCenter, 2.6f);
                n.label.rectTransform.Place(0.5f, 0, new Vector2(0, 22), new Vector2(110, 32), new Vector2(0.5f, 0.5f));
                nodes[i] = n;
            }

            // 2-F. 맵 위를 이동하는 카피바라
            capyRt = UIKit.Rect(mapInner, "SurvCapy").Place(0.5f, 0, nodePos[0], new Vector2(132, 132), new Vector2(0.5f, 0.5f));
            capyShadow = UIKit.Img(capyRt, Art.Get("Gen/shadow"), new Vector2(82, 26), "Shadow");
            capyShadow.color = new Color(0f, 0f, 0f, 0.34f); capyShadow.raycastTarget = false;
            capyShadow.rectTransform.Place(0.5f, 0.5f, new Vector2(0, 6), new Vector2(82, 26), new Vector2(0.5f, 0.5f));
            capyImg = UIKit.Img(capyRt, Art.Char(0)[0], new Vector2(128, 128), "Body");
            capyImg.preserveAspect = true; capyImg.raycastTarget = false;
            capyBodyRt = capyImg.rectTransform;
            capyBodyRt.Place(0.5f, 0.5f, new Vector2(0, 6), new Vector2(128, 128), new Vector2(0.5f, 0.08f));

            // 2-G. 맵 위 떠 있는 UI (화면 밖 정복 보상 바로가기 · 카피바라 위치로 돌아가기 · 테두리)
            mapRewardBtn = UIKit.KitBtn(view, "btn_green", new Vector2(226, 62), "", 24, JumpToReadyReward, "MapRewardJump");
            ((RectTransform)mapRewardBtn.transform).Place(1, 1, new Vector2(-14, -14), new Vector2(226, 62), new Vector2(1, 1));
            var rIc = UIKit.KitImg(mapRewardBtn.transform, "i_chest_w", new Vector2(36, 36), "Chest");
            rIc.raycastTarget = false;
            rIc.rectTransform.Place(0, 0.5f, new Vector2(14, 1), new Vector2(36, 36), new Vector2(0, 0.5f));
            var rLb = UIKit.Fit(UIKit.Label(mapRewardBtn.transform, L.T("정복 보상"), 24, Color.white, TextAnchor.MiddleCenter, 2.5f), 15);
            rLb.name = "Label"; rLb.rectTransform.Fill(50, 4, 14, 2);
            var rDot = UIKit.KitImg(mapRewardBtn.transform, "badge", new Vector2(28, 28), "Dot");
            rDot.raycastTarget = false; rDot.rectTransform.Place(1, 1, new Vector2(5, 5), new Vector2(28, 28), new Vector2(1, 1));
            mapRewardBtn.gameObject.SetActive(false);

            mapLocateBtn = UIKit.KitBtn(view, "tile_gold", new Vector2(114, 108), null, 0, () => { ScrollTo(capyNode, false); AudioManager.Play(AudioManager.Sfx.UiClick); }, "MapLocateCapy");
            ((RectTransform)mapLocateBtn.transform).Place(1, 0, new Vector2(-16, 16), new Vector2(114, 108), new Vector2(1, 0));
            var chHead = UIKit.Img(mapLocateBtn.transform, Art.Get("Gen/capy_head"), new Vector2(72, 50), "Head");
            chHead.raycastTarget = false;
            chHead.rectTransform.Place(0.5f, 1, new Vector2(0, -14), new Vector2(72, 50), new Vector2(0.5f, 1));
            var chTxt = UIKit.Fit(UIKit.Label(mapLocateBtn.transform, L.T("내 위치"), 22, Color.white, TextAnchor.MiddleCenter, 2.4f), 13);
            chTxt.rectTransform.Place(0.5f, 0, new Vector2(0, 20), new Vector2(102, 28), new Vector2(0.5f, 0.5f));

            var mapOutline = UIKit.KitImg(view, "outline", new Vector2(MapW, ViewH), "Frame");
            mapOutline.rectTransform.Fill(); mapOutline.color = new Color(0.55f, 0.36f, 0.22f); mapOutline.raycastTarget = false;

            // 3. 선택한 스테이지 브리핑 (하단 정보 상자)
            var br = UIKit.Box(content, new Color(1f, 0.97f, 0.9f), "Brief");
            br.rectTransform.Place(0.5f, 1, new Vector2(0, -1054), new Vector2(MapW, 330), new Vector2(0.5f, 1));
            var bl = UIKit.KitImg(br.transform, "outline", new Vector2(MapW, 330), "Line"); bl.rectTransform.Fill(); bl.color = new Color(0.78f, 0.6f, 0.4f); bl.raycastTarget = false;
            briefElem = UIKit.Img(br.transform, SurvUI.Gimmick("poison"), new Vector2(54, 54), "Elem");
            briefElem.raycastTarget = false;
            briefElem.rectTransform.Place(0, 1, new Vector2(22, -12), new Vector2(54, 54), new Vector2(0, 1));
            stageHead = UIKit.Fit(UIKit.Label(br.transform, "", 38, UIKit.Ink, TextAnchor.MiddleLeft, 0), 20);
            stageHead.rectTransform.Place(0, 1, new Vector2(86, -38), new Vector2(525, 50), new Vector2(0, 0.5f));
            briefZoneT = UIKit.Fit(UIKit.Label(br.transform, "", 24, new Color(0.55f, 0.38f, 0.2f), TextAnchor.MiddleRight, 0), 15);
            briefZoneT.rectTransform.Place(1, 1, new Vector2(-24, -38), new Vector2(260, 42), new Vector2(1, 0.5f));
            claim = UIKit.KitBtn(br.transform, "btn_green", new Vector2(262, 62), L.T("정복 보상 받기"), 24, () => ClaimConcept(concept), "SurvClaim");
            UIKit.Fit(UIKit.LabelOf(claim), 15);
            ((RectTransform)claim.transform).Place(1, 1, new Vector2(-18, -38), new Vector2(262, 62), new Vector2(1, 0.5f));
            gimText = UIKit.Label(br.transform, "", 28, UIKit.Ink, TextAnchor.UpperLeft, 0);
            gimText.horizontalOverflow = HorizontalWrapMode.Wrap; gimText.resizeTextForBestFit = true; gimText.resizeTextMinSize = 17; gimText.resizeTextMaxSize = 28; gimText.lineSpacing = 1.08f;
            gimText.rectTransform.Place(0, 1, new Vector2(26, -72), new Vector2(858, 118), new Vector2(0, 1));
            hintText = UIKit.Fit(UIKit.Label(br.transform, "", 26, new Color(0.5f, 0.25f, 0.65f), TextAnchor.MiddleLeft, 0), 15);
            hintText.rectTransform.Place(0, 1, new Vector2(26, -208), new Vector2(858, 34), new Vector2(0, 0.5f));
            rewardText = UIKit.Label(br.transform, "", 29, new Color(0.55f, 0.36f, 0.05f), TextAnchor.MiddleCenter, 0);
            rewardText.horizontalOverflow = HorizontalWrapMode.Wrap; rewardText.resizeTextForBestFit = true; rewardText.resizeTextMinSize = 17; rewardText.resizeTextMaxSize = 29;
            rewardText.rectTransform.Place(0.5f, 0, new Vector2(0, 50), new Vector2(858, 86), new Vector2(0.5f, 0.5f));

            // 4. 입장 횟수 + 출격 / 총알 변경
            tickets = UIKit.Label(content, "", 30, UIKit.Ink, TextAnchor.MiddleCenter, 0);
            tickets.rectTransform.Place(0.5f, 0, new Vector2(0, 156), new Vector2(900, 74), new Vector2(0.5f, 0.5f));
            go = UIKit.KitBtn(content, "btn_green", new Vector2(460, 114), L.T("출격"), 46, Deploy, "SurvGo");
            UIKit.Fit(UIKit.LabelOf(go), 22);
            ((RectTransform)go.transform).Place(0.5f, 0, new Vector2(-110, 0), new Vector2(460, 114), new Vector2(0.5f, 0));
            ammo = UIKit.ColorBtn(content, new Color(0.55f, 0.36f, 0.22f), new Vector2(230, 104), L.T("총알 변경"), 30, () => { Close(); H.Open<WeaponPopup>(); });
            ammo.name = "SurvAmmo";
            UIKit.Fit(UIKit.LabelOf(ammo), 18);
            ((RectTransform)ammo.transform).Place(0.5f, 0, new Vector2(260, 4), new Vector2(230, 104), new Vector2(0.5f, 0));
        }

        void OnZoneChestClick(int cid)
        {
            if (GM.SurvConceptReady(cid)) { ClaimConcept(cid); return; }
            SelectStage((cid - 1) * 5 + 4, true, false);
        }

        void ClaimConcept(int cid)
        {
            Msg(GM.ClaimSurvConcept(cid));
            Refresh();
        }

        void JumpToReadyReward()
        {
            for (int c = 1; c <= ZoneCount; c++)
            {
                if (!GM.SurvConceptReady(c)) continue;
                SelectStage((c - 1) * 5 + 4, true, true);
                return;
            }
        }

        public override void Open()
        {
            int top = GM.SurvTop;
            int sel = GM.SurvSel;
            ShownStage = sel;
            concept = sel / 5 + 1;

            int skin = Art.ArtSkin(S.skin);
            if (skin != capySkin || capyFrames == null) { capySkin = skin; capyFrames = Art.Char(skin); }

            // 스테이지를 깨고 돌아왔다면 직전 노드에서 새 도전 노드까지 카피바라가 걸어감
            int seen = PlayerPrefs.GetInt(SeenNodePref, -1);
            if (S.survivalCleared == 0 || seen < 0 || seen > top) seen = top;
            walkQueue.Clear();
            walkT = 1f;
            followCapy = false;
            if (seen < top && sel == top)
            {
                int start = Mathf.Max(seen, top - 4);
                SetCapyImmediate(start);
                EnqueueWalk(start, top);
                followCapy = true;
            }
            else SetCapyImmediate(Mathf.Min(sel, top));
            PlayerPrefs.SetInt(SeenNodePref, top);

            base.Open();
            ScrollTo(capyNode, true);
        }

        void SetCapyImmediate(int node)
        {
            capyNode = walkFrom = walkTo = Mathf.Clamp(node, 0, StageCount - 1);
            walkT = 1f;
            capyRt.anchoredPosition = nodePos[capyNode] + new Vector2(0, 10f);
            capyFacing = (capyNode / 5) % 2 == 0 ? 1f : -1f;
            if (capyBodyRt) { capyBodyRt.anchoredPosition = new Vector2(0, 6f); capyBodyRt.localRotation = Quaternion.identity; capyBodyRt.localScale = new Vector3(capyFacing, 1f, 1f); }
        }

        void EnqueueWalk(int from, int to)
        {
            walkQueue.Clear();
            from = Mathf.Clamp(from, 0, GM.SurvTop);
            to = Mathf.Clamp(to, 0, GM.SurvTop);
            if (from == to) return;
            int diff = Mathf.Abs(to - from);
            if (diff <= 5)
            {
                int step = to > from ? 1 : -1;
                for (int k = from + step; step > 0 ? k <= to : k >= to; k += step) walkQueue.Enqueue(k);
            }
            else
            {
                // 먼 구역으로 이동할 때는 3단계로 경쾌하게 이동
                walkQueue.Enqueue(Mathf.RoundToInt(Mathf.Lerp(from, to, 0.35f)));
                walkQueue.Enqueue(Mathf.RoundToInt(Mathf.Lerp(from, to, 0.72f)));
                walkQueue.Enqueue(to);
            }
            if (walkT >= 1f) NextWalkStep();
        }

        void NextWalkStep()
        {
            if (walkQueue.Count == 0) { walkT = 1f; followCapy = false; return; }
            walkFrom = capyNode;
            walkTo = walkQueue.Dequeue();
            capyNode = walkTo;
            walkT = 0f;
            float dx = nodePos[walkTo].x - nodePos[walkFrom].x;
            if (Mathf.Abs(dx) > 4f) capyFacing = dx < 0 ? -1f : 1f;
        }

        float NormYForNode(int id)
        {
            float scrollable = Mathf.Max(1f, MapH - ViewH);
            float y = nodePos[Mathf.Clamp(id, 0, StageCount - 1)].y;
            return Mathf.Clamp01((y - ViewH * 0.44f) / scrollable);
        }

        void ScrollTo(int id, bool instant)
        {
            float norm = NormYForNode(id);
            if (instant) { scrollTarget = -1f; mapScroll.verticalNormalizedPosition = norm; }
            else scrollTarget = norm;
        }

        /// <summary>맵에서 스테이지 고르기 (열린 노드면 카피바라가 걸어가고, 잠긴 노드는 미리보기)</summary>
        public void SelectStage(int id, bool animateCapy = true, bool scrollTo = false)
        {
            id = Mathf.Clamp(id, 0, StageCount - 1);
            ShownStage = id;
            concept = id / 5 + 1;
            if (id <= GM.SurvTop)
            {
                if (animateCapy && gameObject.activeInHierarchy) EnqueueWalk(capyNode, id);
                else { walkQueue.Clear(); SetCapyImmediate(id); }
            }
            if (scrollTo) ScrollTo(id, false);
            AudioManager.Play(AudioManager.Sfx.UiClick);
            Refresh();
        }

        /// <summary>구역 바로가기 (잠긴 구역도 맵을 스크롤해 구경)</summary>
        public void Go(int c)
        {
            c = Mathf.Clamp(c, 1, Tables.SurvConcepts.Count);
            concept = c;
            int first = (c - 1) * 5;
            ShownStage = Mathf.Clamp(GM.SurvTop, first, first + 4);
            if (ShownStage <= GM.SurvTop) EnqueueWalk(capyNode, ShownStage);
            ScrollTo(ShownStage, true);
            AudioManager.Play(AudioManager.Sfx.UiClick);
            Refresh();
        }

        /// <summary>서브 칸 고르기 (현재 구역의 0~4)</summary>
        public void Pick(int sub) => SelectStage((concept - 1) * 5 + Mathf.Clamp(sub, 0, 4), true, true);

        // 이름을 Start 로 하면 Unity 가 창이 처음 켜질 때 저절로 불러 바로 입장해 버림 (12-01 시험에서 잡음)
        void Deploy()
        {
            if (ShownStage > GM.SurvTop) { H.Toast(L.T("앞 스테이지를 먼저 깨야 합니다")); return; }
            if (GM.SurvCleared(ShownStage) && GM.SurvCleared(GM.SurvTotal - 1) == false)
            {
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

        void Update()
        {
            if (panel.localScale != Vector3.one) panel.localScale = Vector3.MoveTowards(panel.localScale, Vector3.one, Time.unscaledDeltaTime * 1.2f);
            float dt = Time.unscaledDeltaTime;
            animT += dt;

            // 1. 카피바라 걷기 / 제자리 숨쉬기 애니메이션
            if (walkT < 1f)
            {
                float stepDur = walkQueue.Count > 1 ? 0.20f : 0.32f;
                walkT = Mathf.Min(1f, walkT + dt / stepDur);
                float ease = walkT * walkT * (3f - 2f * walkT);
                Vector2 p = RoadPoint(nodePos[walkFrom], nodePos[walkTo], ease);
                capyRt.anchoredPosition = p + new Vector2(0, 10f);
                float hop = Mathf.Sin(walkT * Mathf.PI) * 20f;
                capyBodyRt.anchoredPosition = new Vector2(0, 6f + hop);
                capyBodyRt.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(walkT * Mathf.PI * 2f) * 7f);
                capyBodyRt.localScale = new Vector3(capyFacing, 1f, 1f);
                capyShadow.rectTransform.localScale = Vector3.one * (1f - hop * 0.012f);
                if (capyFrames != null && capyFrames.Length >= 4) capyImg.sprite = capyFrames[Mathf.FloorToInt(animT * 10f) % 4];
                if (followCapy)
                {
                    float scrollable = Mathf.Max(1f, MapH - ViewH);
                    mapScroll.verticalNormalizedPosition = Mathf.Lerp(mapScroll.verticalNormalizedPosition, Mathf.Clamp01((p.y - ViewH * 0.44f) / scrollable), dt * 7f);
                }
                if (walkT >= 1f) NextWalkStep();
            }
            else
            {
                float bob = Mathf.Sin(animT * 3.4f);
                capyBodyRt.anchoredPosition = new Vector2(0, 6f + Mathf.Max(0f, bob) * 3f);
                capyBodyRt.localRotation = Quaternion.identity;
                capyBodyRt.localScale = new Vector3(capyFacing * (1f - bob * 0.025f), 1f + bob * 0.035f, 1f);
                capyShadow.rectTransform.localScale = Vector3.one;
                if (capyFrames != null && capyFrames.Length > 0) capyImg.sprite = capyFrames[0];
            }

            // 2. 부드러운 맵 스크롤 이동
            if (scrollTarget >= 0f)
            {
                if (Input.GetMouseButton(0) || Input.touchCount > 0) scrollTarget = -1f;
                else
                {
                    mapScroll.verticalNormalizedPosition = Mathf.Lerp(mapScroll.verticalNormalizedPosition, scrollTarget, dt * 8f);
                    if (Mathf.Abs(mapScroll.verticalNormalizedPosition - scrollTarget) < 0.002f) { mapScroll.verticalNormalizedPosition = scrollTarget; scrollTarget = -1f; }
                }
            }

            // 3. 현재 도전 노드 맥동 + 선택 링 + 받을 정복 보상 통통
            float pulse = 1f + 0.08f * Mathf.Sin(animT * 4.2f);
            frontierFx.localScale = Vector3.one * pulse;
            selRing.localScale = Vector3.one * (1f + 0.04f * Mathf.Sin(animT * 5f));
            for (int c = 0; c < ZoneCount; c++)
            {
                if (GM.SurvConceptReady(c + 1)) zones[c].claimBtn.transform.localScale = Vector3.one * (1f + 0.04f * Mathf.Sin(animT * 5.2f));
                else if (zones[c].claimBtn.transform.localScale != Vector3.one) zones[c].claimBtn.transform.localScale = Vector3.one;
            }

            // 4. "내 위치" · 화면 밖 미수령 정복 보상 바로가기 버튼 표시 여부
            float viewBot = mapScroll.verticalNormalizedPosition * Mathf.Max(1f, MapH - ViewH);
            float capyY = capyRt.anchoredPosition.y;
            bool offScreen = capyY < viewBot + 40f || capyY > viewBot + ViewH - 40f;
            if (mapLocateBtn.gameObject.activeSelf != offScreen) mapLocateBtn.gameObject.SetActive(offScreen);
            bool hiddenReward = false;
            for (int c = 0; c < ZoneCount; c++)
            {
                if (!GM.SurvConceptReady(c + 1)) continue;
                float cy = PadBot + c * ZoneH + 332f;
                if (cy < viewBot + 30f || cy > viewBot + ViewH - 30f) { hiddenReward = true; break; }
            }
            if (mapRewardBtn.gameObject.activeSelf != hiddenReward) mapRewardBtn.gameObject.SetActive(hiddenReward);
        }

        public override void Refresh()
        {
            var con = Tables.SurvConcept(concept);
            var st = Tables.SurvStage(ShownStage);
            if (con == null || st == null) return;

            int top = GM.SurvTop;
            U2.SetHead(statBody, L.T("누적 영구 능력치") + " · " + L.F("정복 {0} / {1}", S.survivalCleared, GM.SurvTotal));
            string St(string k, double v) => GameManager.SurvStatText(k, v);
            statBody.text = $"{St("Atk", Stats.SurvAtk)}  ·  {St("Spd", Stats.SurvSpd)}  ·  {St("Boss", Stats.SurvBoss)}\n{St("Gold", Stats.SurvGold)}  ·  {St("Crit", Stats.SurvCrit)}  ·  {St("Base", Stats.SurvBase)}";

            // 구역 10개 갱신 (배경 밝기 · 보스 · 정복 상자)
            for (int c = 0; c < ZoneCount; c++)
            {
                int cid = c + 1;
                var zu = zones[c];
                bool zOpen = c * 5 <= top;
                int zDone = Mathf.Clamp(S.survivalCleared - c * 5, 0, 5);
                bool zReady = GM.SurvConceptReady(cid), zGot = S.survivalConceptClaimed.Contains(cid);
                zu.bg.color = zOpen ? Color.white : new Color(0.78f, 0.78f, 0.84f, 1f);
                zu.prog.text = L.F("정복 {0}/5", zDone);
                Color bCol = !zOpen ? new Color(0.16f, 0.13f, 0.12f, 0.85f) : zDone >= 5 ? new Color(0.8f, 0.8f, 0.8f, 0.65f) : Color.white;
                zu.boss.color = bCol;
                if (zu.boss2) zu.boss2.color = bCol;
                zu.bossCheck.gameObject.SetActive(zDone >= 5);
                zu.claimBg.sprite = Art.Kit(zReady ? "btn_green" : zGot ? "wood" : "wood_dark");
                zu.claimBg.color = zReady ? Color.white : zGot ? new Color(0.82f, 0.82f, 0.8f) : new Color(0.76f, 0.72f, 0.68f);
                UIKit.LabelOf(zu.claimBtn).text = zReady ? L.T("정복 보상 받기") : zGot ? L.T("정복 완료") : L.T("정복 보상");
                zu.claimDot.SetActive(zReady);
            }

            // 길 49구간 색 (깬 길 = 금빛 · 다음 도전 길 = 밝은 노랑 · 잠긴 길 = 어두운 돌)
            Color clearedRoad = new(1f, 0.91f, 0.56f), nextRoad = new(1f, 0.82f, 0.28f), lockedRoad = new(0.54f, 0.49f, 0.44f);
            for (int i = 0; i < StageCount - 1; i++)
            {
                Color col = i + 1 < S.survivalCleared ? clearedRoad : i < S.survivalCleared ? nextRoad : lockedRoad;
                foreach (var dot in roadDots[i]) dot.color = col;
            }

            // 노드 50개 갱신
            for (int i = 0; i < StageCount; i++)
            {
                var n = nodes[i];
                bool cl = GM.SurvCleared(i), lockd = i > top, sel = i == ShownStage, cur = i == top;
                n.bg.sprite = Art.Kit(sel || cur ? "tile_gold" : "tile");
                n.bg.color = lockd ? new Color(0.58f, 0.55f, 0.52f) : Color.white;
                n.lockIcon.SetActive(lockd);
                n.mark.gameObject.SetActive(!lockd);
                n.mark.sprite = Art.Kit(cl ? "i_check_w" : i % 5 == 4 ? "i_skull" : "i_sword");
                n.mark.color = cl ? new Color(0.45f, 0.9f, 0.36f) : Color.white;
                n.rt.localScale = Vector3.one * (sel ? 1.1f : 1f);
            }

            frontierFx.anchoredPosition = nodePos[top];
            frontierFx.gameObject.SetActive(!GM.SurvCleared(StageCount - 1));
            selRing.anchoredPosition = nodePos[ShownStage];
            selRing.sizeDelta = ShownStage % 5 == 4 ? new Vector2(160, 160) : new Vector2(142, 142);

            // 브리핑 패널
            briefElem.sprite = SurvUI.Gimmick(con.gimmick);
            stageHead.text = $"{st.Label} {L.T(st.name)}  <size=25><color=#8a5a30>{L.T(st.subType)}</color></size>";
            int done = Mathf.Clamp(S.survivalCleared - (concept - 1) * 5, 0, 5);
            bool ready = GM.SurvConceptReady(concept), got = S.survivalConceptClaimed.Contains(concept);
            claim.gameObject.SetActive(done >= 5);
            briefZoneT.gameObject.SetActive(done < 5);
            briefZoneT.text = $"{concept}. {L.T(con.name)} ({done}/5)";
            UIKit.SetOn(claim, ready);
            UIKit.LabelOf(claim).text = got ? L.T("정복 완료") : L.T("정복 보상 받기");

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
            bool cleared = GM.SurvCleared(ShownStage);
            rewardText.text = cleared ? $"<color=#5a8a30>{L.T("획득 완료")}: {GameManager.SurvStatText(st.stat, st.statVal)}</color>"
                : $"{L.T("클리어 보상")}: {L.T("영구")} {GameManager.SurvStatText(st.stat, st.statVal)}" + (st.firstGems > 0 ? $" · {L.T("다이아")} {st.firstGems}" : "")
                  + (st.sub == 5 ? $"\n<size=24>{L.F("구역 정복 보상: 공격력 +{0}% · 다이아 {1}", con.clearAtk.ToString("0.#"), con.clearGems)}</size>" : "");
            int t = GM.SurvTickets, ad = GM.SurvAdLeft;
            tickets.text = L.T("오늘 입장") + $" {t}/{Tables.Ci("Surv_Tickets")} · " + L.T("광고") + $" {ad}/{Tables.Ci("Surv_Ad_Daily")}" +
                           "\n<size=24>" + L.T("실패해도 사용한 입장은 돌아오지 않습니다") + "</size>";
            bool can = ShownStage <= top;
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

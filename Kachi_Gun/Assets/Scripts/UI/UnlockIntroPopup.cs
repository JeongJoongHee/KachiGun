using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace KachiGun
{
    /// <summary>
    /// 11-20 본진_밸런스_적용.html 의견 "새 컨텐츠가 열리면 화면이 멈추고 카피바라 얼굴(왼쪽) + 대화상자(오른쪽)로 귀엽게 설명 · 유저가 닫음"
    ///   HUD.CheckUnlockFx 가 열리는 순간 부름 → 게임 시간 멈춤(Time.timeScale 0) · [알겠어!] 로 닫으면 다시 · 여러 개가 한꺼번에 열리면 차례로
    ///   글 = Unlock_Roadmap Intro_Text 칸 (없으면 안 띄움) · 시험은 AutoSkip 으로 끔(PlayTest 가 따로 켜서 확인)
    /// </summary>
    public class UnlockIntroPopup : Popup
    {
        protected override Vector2 Size => new(1000, 700);
        protected override string Title => "새 기능!";
        protected override bool PillTitle => true;
        protected override bool CloseOnDim => false;
        public static bool AutoSkip;
        static readonly Queue<string> queue = new();
        Image face; Text name2, talk;
        public string Shown { get; private set; }
        public string TalkText => talk ? talk.text : "";

        public static void Show(string id)
        {
            var u = Tables.Unlock(id);
            if (AutoSkip || u == null || string.IsNullOrEmpty(u.introText) || u.introText == "-") return;
            if (HUD.I == null) return;
            var cur = HUD.I.Get<UnlockIntroPopup>();
            if (cur && cur.gameObject.activeSelf) { queue.Enqueue(id); return; }
            var p = HUD.I.Open<UnlockIntroPopup>();
            p.Set(u);
        }

        protected override void Build()
        {
            // 왼쪽: 카피바라 얼굴 (리더 스킨 그림 · 둥근 판 위)
            var plate = UIKit.KitImg(content, "slot_light", new Vector2(300, 300), "FacePlate");
            plate.rectTransform.Place(0, 0.5f, new Vector2(10, 40), new Vector2(300, 300), new Vector2(0, 0.5f));
            face = UIKit.Img(plate.transform, Art.Get("Gen/capy_head"), new Vector2(270, 220), "Face");
            face.preserveAspect = true; face.raycastTarget = false;
            face.rectTransform.Place(0.5f, 0.5f, new Vector2(0, 0), new Vector2(270, 220), new Vector2(0.5f, 0.5f));
            // 오른쪽: 말풍선
            var bub = UIKit.KitImg(content, "bubble", new Vector2(560, 320), "Bubble");
            bub.rectTransform.Place(1, 0.5f, new Vector2(-6, 50), new Vector2(570, 330), new Vector2(1, 0.5f));
            name2 = UIKit.Fit(UIKit.Label(bub.transform, "", 38, new Color(0.62f, 0.36f, 0.12f), TextAnchor.UpperLeft, 0), 20);
            name2.rectTransform.Fill(34, 230, 30, 22);
            talk = UIKit.Label(bub.transform, "", 34, UIKit.Ink, TextAnchor.UpperLeft, 0);
            talk.horizontalOverflow = HorizontalWrapMode.Wrap; talk.resizeTextForBestFit = true; talk.resizeTextMinSize = 20; talk.resizeTextMaxSize = 34;
            talk.lineSpacing = 1.1f;
            talk.rectTransform.Fill(34, 26, 30, 84);
            var ok = UIKit.KitBtn(content, "btn_green", new Vector2(360, 116), L.T("알겠어!"), 44, Close, "IntroOk");
            ((RectTransform)ok.transform).Place(0.5f, 0, new Vector2(0, 8), new Vector2(360, 116), new Vector2(0.5f, 0));
        }

        void Set(UnlockRow u)
        {
            Shown = u.id;
            face.sprite = Art.Get("Gen/capy_head");
            name2.text = L.T(u.name);
            talk.text = L.T(u.introText);
            Time.timeScale = 0f;   // 화면 멈춤
        }

        public override void Close()
        {
            base.Close();
            Time.timeScale = 1f;
            if (queue.Count > 0) Show(queue.Dequeue());
        }

        void OnDisable() { if (Time.timeScale == 0f) Time.timeScale = 1f; }
    }
}

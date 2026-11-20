using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace KachiGun
{
    /// <summary>
    /// 11-20 본진 시스템.docx "업데이트 시 업데이트 내용을 보여 줄 수 있는 확인 버튼 → 별도 팝업으로 게시 노트 내용":
    /// 설정 › [업데이트 내용] (안 본 판이 있으면 설정 톱니에 빨간 점) → 이 창. 글 = Table/Notes.xlsx Patch_Notes (판마다 줄 여러 개, 위가 새 판)
    /// 본 기록 = SaveData.iapOnce 의 "notes:판" (세이브 칸을 늘리지 않음 · 새로 시작한 사람은 처음부터 본 것으로)
    /// </summary>
    public class NotesPopup : Popup
    {
        protected override Vector2 Size => new(960, 1560);
        protected override string Title => "업데이트 내용";
        RectTransform inner;
        Text body;
        public string BodyText => body ? body.text : "";

        protected override void Build()
        {
            SkinPopup.MakeScroll(content, new Vector2(0, -20), new Vector2(880, 1380), out inner);
            body = UIKit.Label(inner, "", 34, UIKit.Ink, TextAnchor.UpperLeft, 0);
            body.horizontalOverflow = HorizontalWrapMode.Wrap;
            body.verticalOverflow = VerticalWrapMode.Overflow;
            body.lineSpacing = 1.1f;
            body.rectTransform.anchorMin = new Vector2(0, 1); body.rectTransform.anchorMax = new Vector2(1, 1);
            body.rectTransform.pivot = new Vector2(0.5f, 1);
            body.rectTransform.offsetMin = new Vector2(24, -100); body.rectTransform.offsetMax = new Vector2(-24, -16);
        }

        public override void Refresh()
        {
            var sb = new StringBuilder();
            string ver = null;
            var list = Tables.PatchNotes;
            if (list.Count == 0) sb.Append(L.T("아직 업데이트 내용이 없습니다"));
            foreach (var n in list)
            {
                if (n.ver != ver)
                {
                    if (ver != null) sb.Append("\n");
                    ver = n.ver;
                    sb.Append($"<size=42><color=#B07A10>{n.ver}</color></size>  <size=28><color=#8A6A50>{n.date}</color></size>\n");
                }
                sb.Append("· ").Append(L.T(n.text)).Append('\n');
            }
            body.text = sb.ToString();
            float h = body.preferredHeight + 40;
            body.rectTransform.offsetMin = new Vector2(24, -16 - h);
            inner.sizeDelta = new Vector2(0, Mathf.Max(1380, h + 40));
            GM.MarkNotesSeen();
        }
    }

    public partial class GameManager
    {
        static string NotesKey => "notes:" + Tables.LatestNotes;
        /// <summary>아직 안 본 업데이트 내용이 있음 (설정 톱니 빨간 점)</summary>
        public bool NotesUnseen => Tables.LatestNotes.Length > 0 && !S.iapOnce.Contains(NotesKey);
        public void MarkNotesSeen()
        {
            if (!NotesUnseen) return;
            S.iapOnce.RemoveAll(x => x.StartsWith("notes:"));   // 지난 판 기록은 지움 (줄이 쌓이지 않게)
            S.iapOnce.Add(NotesKey);
            S.SaveSoon();
            Notify();
        }
    }
}

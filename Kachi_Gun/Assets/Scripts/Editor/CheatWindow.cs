using UnityEditor;
using UnityEngine;

namespace KachiGun.EditorTools
{
    /// <summary>
    /// 시험용 치트 창 (메뉴: 카치건 > 치트 창). 골드·다이아·던전 티켓을 늘리거나 비운다.
    /// 재생 중이면 바로 화면에 반영, 재생 전이면 세이브에 저장돼 다음 재생부터 적용.
    /// 에디터 전용이라 빌드(폰)에는 들어가지 않는다.
    /// </summary>
    public class CheatWindow : EditorWindow
    {
        double goldInput = 1000000, gemInput = 1000;
        int chapterInput = 30;
        bool matchBest;

        [MenuItem("카치건/치트 창")]
        public static void Open()
        {
            var w = GetWindow<CheatWindow>("치트");
            w.minSize = new Vector2(300, 430);
        }

        void OnInspectorUpdate() { if (Application.isPlaying) Repaint(); }

        void OnGUI()
        {
            var s = SaveData.Cur;
            EditorGUILayout.HelpBox(Application.isPlaying ? "재생 중 — 누르면 바로 반영" : "재생 전 — 세이브에 저장돼 다음 재생부터 반영", MessageType.None);

            // ---------- 11-20 챕터 점프 ----------
            GUILayout.Label($"챕터  지금 {s.Chapter} ({SaveData.StageName(s.stage)}) · 가 본 최고 {SaveData.StageName(s.bestEver)}", EditorStyles.boldLabel);
            using (new EditorGUILayout.HorizontalScope())
            {
                chapterInput = Mathf.Max(1, EditorGUILayout.IntField(chapterInput, GUILayout.Width(60)));
                if (GUILayout.Button("이 챕터로")) JumpChapter(chapterInput);
                if (GUILayout.Button("-1")) JumpChapter(s.Chapter - 1);
                if (GUILayout.Button("+1")) JumpChapter(s.Chapter + 1);
                if (GUILayout.Button("+5")) JumpChapter(s.Chapter + 5);
                if (GUILayout.Button("+10")) JumpChapter(s.Chapter + 10);
            }
            matchBest = EditorGUILayout.ToggleLeft("해금도 이 챕터에 맞춤 (뒤로 가면 기능이 다시 잠김)", matchBest);
            GUILayout.Label("   15-1 시너지 · 25-1 도감·연구소 · 45-1 차원 균열·유물", EditorStyles.miniLabel);

            EditorGUILayout.Space(8);

            // ---------- 골드 ----------
            GUILayout.Label($"골드  {Num.F(s.gold)}", EditorStyles.boldLabel);
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("+1k")) AddGold(1e3);
                if (GUILayout.Button("+1m")) AddGold(1e6);
                if (GUILayout.Button("+1b")) AddGold(1e9);
                if (GUILayout.Button("+1t")) AddGold(1e12);
                if (GUILayout.Button("x10")) AddGold(System.Math.Max(s.gold, 1) * 9);
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                goldInput = EditorGUILayout.DoubleField(goldInput);
                if (GUILayout.Button("더하기", GUILayout.Width(60))) AddGold(goldInput);
                if (GUILayout.Button("0으로", GUILayout.Width(55))) AddGold(-s.gold);
            }
            GUILayout.Label($"   입력값 = {Num.F(goldInput)}", EditorStyles.miniLabel);

            EditorGUILayout.Space(8);

            // ---------- 다이아 ----------
            GUILayout.Label($"다이아  {Num.Gem(s.gems)}", EditorStyles.boldLabel);
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("+100")) AddGems(100);
                if (GUILayout.Button("+1,000")) AddGems(1000);
                if (GUILayout.Button("+10,000")) AddGems(10000);
                if (GUILayout.Button("+100,000")) AddGems(100000);
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                gemInput = EditorGUILayout.DoubleField(gemInput);
                if (GUILayout.Button("더하기", GUILayout.Width(60))) AddGems(gemInput);
                if (GUILayout.Button("0으로", GUILayout.Width(55))) AddGems(-s.gems);
            }

            EditorGUILayout.Space(8);

            // ---------- 던전 티켓 ----------
            GUILayout.Label($"던전 티켓  광산 {s.mineTickets} · 보스 {s.bossTickets}", EditorStyles.boldLabel);
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("광산 +1")) { s.mineTickets++; Apply(false); }
                if (GUILayout.Button("광산 +10")) { s.mineTickets += 10; Apply(false); }
                if (GUILayout.Button("보스 +1")) { s.bossTickets++; Apply(false); }
                if (GUILayout.Button("보스 +10")) { s.bossTickets += 10; Apply(false); }
            }

            EditorGUILayout.Space(8);

            // ---------- 12-01 생존의 던전 ----------
            GUILayout.Label($"생존의 던전  깬 스테이지 {s.survivalCleared}/50 · 입장 {s.survivalTickets}", EditorStyles.boldLabel);
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("입장 +10")) { s.survivalTickets += 10; Apply(false); }
                if (GUILayout.Button("깬 것 -1")) { SurvCheat(s.survivalCleared - 1); }
                if (GUILayout.Button("+1")) { SurvCheat(s.survivalCleared + 1); }
                if (GUILayout.Button("+5")) { SurvCheat(s.survivalCleared + 5); }
                if (GUILayout.Button("0으로")) { SurvCheat(0); }
            }
            if (Application.isPlaying && GameManager.I != null && GameManager.I.Surv != null)
                using (new EditorGUILayout.HorizontalScope())
                {
                    if (GUILayout.Button("경험치 (레벨 업)")) GameManager.I.Surv.AddExp(GameManager.I.Surv.NeedExp);
                    if (GUILayout.Button("지금 좀비 모두 처치")) GameManager.I.KillAllForTest();
                }

            EditorGUILayout.Space(8);

            // ---------- 11-24 이벤트 미리 보기 (시작 전에도 에디터에서만 보임) ----------
            GUILayout.Label($"이벤트  코인 {s.eventCoins} · 누적 뽑기 {s.eventPulls}", EditorStyles.boldLabel);
            bool pv = EditorGUILayout.ToggleLeft("시작 전 미리 보기 (에디터 전용)", GameManager.EventPreviewOn);
            if (pv != GameManager.EventPreviewOn) { GameManager.EventPreviewOn = pv; EventApply(); }
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label($"이벤트 {GameManager.EventPreviewDay}일째", GUILayout.Width(90));
                if (GUILayout.Button("-1")) { GameManager.EventPreviewDay--; EventApply(); }
                if (GUILayout.Button("+1")) { GameManager.EventPreviewDay++; EventApply(); }
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("코인 +10")) { s.eventCoins += 10; Apply(false); }
                if (GUILayout.Button("코인 +100")) { s.eventCoins += 100; Apply(false); }
                if (GUILayout.Button("이벤트 창") && Application.isPlaying && GameManager.I != null && GameManager.I.EventOn) EventPopup.OpenTab(0);
            }
        }

        static void SurvCheat(int n)
        {
            var s = SaveData.Cur;
            s.survivalCleared = Mathf.Clamp(n, 0, 50);
            s.survivalSel = -1;
            s.survivalConceptClaimed.RemoveAll(c => c * 5 > s.survivalCleared);
            Apply(false);
        }

        static void EventApply()
        {
            if (Application.isPlaying && GameManager.I != null) { GameManager.I.EventTick(); HUD.I?.Refresh(); }
        }

        void JumpChapter(int ch)
        {
            ch = Mathf.Max(1, ch);
            chapterInput = ch;
            var s = SaveData.Cur;
            if (Application.isPlaying && GameManager.I != null) { GameManager.I.CheatJumpChapter(ch, matchBest); return; }
            int idx = (ch - 1) * 5;
            s.stage = idx; s.kills = 0; s.bossFarm = false;
            s.bestEver = matchBest ? idx : System.Math.Max(s.bestEver, idx);
            s.Save();
        }

        static void AddGold(double v)
        {
            var s = SaveData.Cur;
            s.gold = System.Math.Max(0, s.gold + v);
            Apply(false);
        }

        static void AddGems(double v)
        {
            var s = SaveData.Cur;
            s.gems = System.Math.Max(0, s.gems + v);
            Apply(true);
        }

        /// <summary>저장하고, 재생 중이면 위 HUD 숫자를 바로 갱신(살짝 튀는 연출 포함)</summary>
        static void Apply(bool gem)
        {
            SaveData.Cur.Save();
            if (Application.isPlaying && HUD.I != null)
            {
                HUD.I.Refresh();
                HUD.I.Bump(gem);
            }
        }
    }
}

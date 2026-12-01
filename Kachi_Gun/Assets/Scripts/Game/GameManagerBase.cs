using System;
using UnityEngine;

namespace KachiGun
{
    /// <summary>
    /// 11-20 본진 시스템 (업데이트/2차 업데이트/본진 시스템.docx) — 규칙 (울타리 그림 · 체력 = Game/BaseWall.cs, 좀비가 때리기 = Zombie.AttackTick)
    ///   스테이지: 본진 체력 0 → 그 스테이지 실패 → 마지막으로 깬 스테이지(바로 앞)로 물러나 반복 사냥 (골드만, 처치 수 안 셈)
    ///             [다음 스테이지 도전] 버튼으로 다시 · 보스전 중이면 보스 실패와 같음 (보스는 울타리를 안 때림 — 보스전은 제한 시간 그대로)
    ///   던전(균열 · 도전 등): 본진 체력 0 → 그 판 실패 ("본진 붕괴!")
    ///   1-1 에선 물러날 곳이 없어 그 자리에서 다시 시작
    /// </summary>
    public partial class GameManager
    {
        bool baseBroke;
        public int baseBreakCount;   // 시험용
        string FailTitle => baseBroke ? L.T("본진 붕괴!") : L.T("시간 초과");

        void BaseTick(float dt)
        {
            if (BaseWall.On && BaseWall.I == null && Field.I != null) BaseWall.Ensure();
        }

        /// <summary>본진 체력을 가득 (스테이지가 바뀌거나 던전에 들어가고 나올 때)</summary>
        void RefillBase() { baseBroke = false; if (BaseWall.I) BaseWall.I.Refill(); }

        /// <summary>반복 사냥이 "깬 스테이지로 물러난" 것인지 (= 다음 스테이지 도전) · 아니면 보스 실패 (= 보스 도전)</summary>
        public bool FarmRetryNext => S.bossFarm && S.stage < S.bestEver && !bossPhase;

        /// <summary>BaseWall 이 체력 0 이 되면 부름</summary>
        public void BaseBroken()
        {
            baseBreakCount++;
            if (mode == Mode.Stage)
            {
                if (traveling) { RefillBase(); return; }
                // 좀비는 오른쪽으로 물러남 (보상 없음) · 줄 선 좀비도 안 나옴
                spawnQueue.Clear();
                foreach (var t in Target.All.ToArray()) if (t is Zombie z && z.Alive) { if (z.isBoss) continue; z.Retreat(); }
                if (bossPhase) { BossFail(); RefillBase(); return; }
                int before = S.stage;
                stageHold = false; stageWalkT = 0;
                S.stage = Math.Max(0, before - 1);
                S.kills = 0;
                S.bossFarm = before > 0;     // 1-1 은 물러날 곳이 없어 그대로 다시
                upgradeHint = before > 0;
                if (S.stage / 5 != before / 5) ApplyTint();
                spawnT = 1.2f;
                S.Save();
                AudioManager.Play(AudioManager.Sfx.Fail);
                HUD.I?.Banner(L.T("본진이 무너졌다!") + "\n<size=34>" + (before > 0 ? L.F("Stage {0} 에서 강화 후 다시 도전", SaveData.StageName(S.stage)) : L.T("다시 시작")) + "</size>", new Color(1f, 0.55f, 0.45f));
                RefillBase();
                StageChanged?.Invoke();
                Notify();
                return;
            }
            if (mode == Mode.Mine || dungeonOver) { if (mode != Mode.Survival) RefillBase(); return; }
            baseBroke = true;
            foreach (var t in Target.All.ToArray()) if (t is Zombie z && z.Alive && !z.isBoss) z.Retreat();
            EndDungeon(false);
        }
    }
}

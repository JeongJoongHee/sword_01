using System;
using Sword.Data;

namespace Sword.Game
{
    public enum ChallengeResult
    {
        Cleared,
        Failed,
    }

    /// <summary>도전 한 번이 상태에 남긴 것. 화면은 이것만 보고 연출하면 된다.</summary>
    public readonly struct RunOutcome
    {
        public readonly ChallengeResult Result;
        public readonly int StageNumber;

        /// <summary>반영 후 누적 실패. 검이 파괴됐으면 초기화되어 0이다.</summary>
        public readonly int FailCount;

        /// <summary>검이 파괴됐는가. true 면 <b>초기화가 이미 끝난 상태다.</b></summary>
        public readonly bool SwordBroken;

        /// <summary>
        /// 파괴 직전의 최고 스테이지. <b>랭킹에 올릴 점수다.</b>
        /// 초기화가 먼저 일어나므로 이 값은 여기서만 꺼낼 수 있다.
        /// </summary>
        public readonly int Score;

        /// <summary>파괴 후의 런 횟수. 파괴가 아니면 현재 값 그대로.</summary>
        public readonly int RunCount;

        public RunOutcome(ChallengeResult result, int stageNumber, int failCount,
            bool swordBroken, int score, int runCount)
        {
            Result = result;
            StageNumber = stageNumber;
            FailCount = failCount;
            SwordBroken = swordBroken;
            Score = score;
            RunCount = runCount;
        }
    }

    /// <summary>
    /// 런의 시작과 끝. 도전 결과를 상태에 반영하고, 실패가 쌓이면 검을 부순다.
    ///
    /// <b>검이 부서지면 여기서 바로 초기화까지 한다.</b> 랭킹 등록 화면을 띄운 뒤에
    /// 초기화하도록 미루면 "등록을 취소했더니 초기화가 안 됐다"가 나온다 —
    /// 결정은 <b>취소해도 초기화는 진행</b>이다 (docs/decisions.md).
    /// 랭킹에 올릴 점수는 <see cref="RunOutcome.Score"/> 로 들고 나간다.
    /// </summary>
    public static class Run
    {
        /// <summary>검이 파괴되는 누적 실패 횟수. Base.csv 의 Break_Fail_Cnt.</summary>
        public static int BreakFailCount => GameTables.Base.BreakFailCount;

        /// <summary>파괴까지 남은 실패 횟수.</summary>
        public static int RemainingFails(PlayerState state)
        {
            int left = BreakFailCount - state.failCount;
            return left < 0 ? 0 : left;
        }

        /// <summary>도전 버튼을 누를 수 있는가. 마지막 스테이지까지 깼으면 잠긴다.</summary>
        public static bool CanChallenge(PlayerState state) => !Progress.IsAllCleared(state);

        /// <summary>도전을 연다. 잠겨 있으면 거절한다.</summary>
        public static Battle Challenge(PlayerState state, IRandomSource random)
        {
            if (state == null) throw new ArgumentNullException(nameof(state));
            if (!CanChallenge(state))
                throw new InvalidOperationException(
                    $"마지막 스테이지({GameTables.Stage.LastNumber})까지 깼다. 도전 버튼은 잠긴다");
            return Battle.Start(state, random);
        }

        /// <summary>
        /// 끝난 전투를 상태에 반영한다. 아직 싸우는 중이면 거절한다.
        /// </summary>
        public static RunOutcome Finish(PlayerState state, Battle battle)
        {
            if (state == null) throw new ArgumentNullException(nameof(state));
            if (battle == null) throw new ArgumentNullException(nameof(battle));
            if (battle.State == BattleState.Fighting)
                throw new InvalidOperationException("아직 끝나지 않은 전투는 반영할 수 없다");

            if (battle.State == BattleState.Cleared)
            {
                if (battle.StageNumber > state.bestStage) state.bestStage = battle.StageNumber;
                return new RunOutcome(ChallengeResult.Cleared, battle.StageNumber,
                    state.failCount, false, state.bestStage, state.runCount);
            }

            // 실패 페널티는 카운트 +1 뿐이다. 주문서도 스탯도 잃지 않는다.
            state.failCount++;

            if (state.failCount < BreakFailCount)
                return new RunOutcome(ChallengeResult.Failed, battle.StageNumber,
                    state.failCount, false, state.bestStage, state.runCount);

            int score = state.bestStage;
            state.ResetForNewRun();
            return new RunOutcome(ChallengeResult.Failed, battle.StageNumber,
                state.failCount, true, score, state.runCount);
        }
    }
}

using Sword.Data;

namespace Sword.Game
{
    /// <summary>
    /// "지금 몇 스테이지인가"를 한 곳에서 답한다. 이 계산이 여기저기 흩어지면
    /// 배경 · 획득량 · 도전 대상이 서로 다른 스테이지를 가리키게 된다.
    ///
    /// <b>스테이지 번호 ↔ Index 매핑은 1스테이지 = Index 100000</b> (2026-08-24 결정).
    /// 매핑 자체는 <see cref="StageTable"/> 이 들고 있고 여기서는 번호로만 이야기한다.
    /// </summary>
    public static class Progress
    {
        /// <summary>지금 도전할 스테이지 번호. <c>bestStage = 0</c> 이면 1이다.</summary>
        public static int ChallengeStage(PlayerState state)
        {
            int next = state.bestStage + 1;
            int last = GameTables.Stage.LastNumber;
            return next > last ? last : next;
        }

        /// <summary>마지막 스테이지까지 깼는가. <b>도전 버튼을 잠그는 조건이다.</b></summary>
        public static bool IsAllCleared(PlayerState state) =>
            state.bestStage >= GameTables.Stage.LastNumber;

        /// <summary>
        /// 배경과 주문서 획득량이 따라가는 스테이지 행. 도전 스테이지와 같은 행이다 —
        /// 스테이지를 깨면 그 다음 스테이지의 획득량으로 올라간다(클리어 보상이 없는 이유).
        /// </summary>
        public static StageRow CurrentStage(PlayerState state) =>
            GameTables.Stage.ByNumber(ChallengeStage(state));

        /// <summary>강화 수치에 맞는 검 이미지 리소스명.</summary>
        public static string SwordImage(PlayerState state) =>
            GameTables.SwordImage.ImageFor(state.TotalEnchant);
    }
}

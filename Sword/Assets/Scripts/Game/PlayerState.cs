using System;
using Sword.Data;

namespace Sword.Game
{
    /// <summary>
    /// 저장되는 플레이어 상태 전부. 이것 말고 런 진행에 남는 값은 없다.
    ///
    /// JsonUtility 로 그대로 직렬화할 수 있게 <b>공개 필드</b>로 둔다(E단계 저장).
    /// 그래서 이름이 소문자로 시작한다 — 저장 파일의 키가 되는 이름이라 함부로 바꾸면 안 된다.
    ///
    /// 검이 파괴되면 <see cref="ResetForNewRun"/> 로 초기화한다.
    /// 무엇을 지우고 무엇을 남기는지는 docs/decisions.md 「검 파괴 시 초기화 범위」가 정본이다.
    /// </summary>
    [Serializable]
    public sealed class PlayerState
    {
        /// <summary>랭킹에 올리는 아이디. 한글 1~5글자. 런이 끝나도 유지한다.</summary>
        public string playerId = string.Empty;

        /// <summary>검이 파괴된 횟수. 런이 끝나도 유지한다.</summary>
        public int runCount;

        /// <summary>4스탯의 강화 레벨. 첨자는 <see cref="StatType"/> 값 그대로다.</summary>
        public int[] statLevel = new int[Stat.Count];

        /// <summary>보유 주문서. 검이 파괴되면 같이 사라진다.</summary>
        public long scrolls;

        /// <summary>이번 런에서 가장 멀리 간 스테이지.</summary>
        public int bestStage;

        /// <summary>누적 도전 실패. 10회면 검이 파괴된다(임계값은 D단계에서 정한다).</summary>
        public int failCount;

        public int Level(StatType stat) => statLevel[(int)stat];

        public void SetLevel(StatType stat, int level)
        {
            if (level < 0) throw new ArgumentOutOfRangeException(nameof(level), "강화 레벨은 음수가 될 수 없다");
            statLevel[(int)stat] = level;
        }

        /// <summary>
        /// 강화 수치 = 4스탯 강화 레벨의 합. Sword_Image 구간 조회에 쓰는 값이다.
        /// <b>Enchant 구간 조회에는 쓰지 않는다</b> — 그쪽은 스탯별 레벨이다.
        /// </summary>
        public int TotalEnchant
        {
            get
            {
                int sum = 0;
                for (int i = 0; i < Stat.Count; i++) sum += statLevel[i];
                return sum;
            }
        }

        /// <summary>스탯 실수치. 누적합이라 Base + Σ Enchant_Value 다.</summary>
        public long StatValue(StatType stat) => Formula.StatValue(stat, Level(stat));

        /// <summary>
        /// 검 파괴 후 새 런 시작. 아이디와 <see cref="runCount"/> 만 남기고 전부 지운다.
        /// 랭킹 등록을 취소해도 이 초기화는 그대로 진행된다.
        /// </summary>
        public void ResetForNewRun()
        {
            runCount++;
            Array.Clear(statLevel, 0, statLevel.Length);
            scrolls = 0;
            bestStage = 0;
            failCount = 0;
        }

        /// <summary>저장 파일에서 되살렸을 때 배열 길이가 어긋나 있으면 바로잡는다.</summary>
        public void Normalize()
        {
            if (statLevel == null || statLevel.Length != Stat.Count)
            {
                var fixedLevels = new int[Stat.Count];
                if (statLevel != null)
                {
                    int n = Math.Min(statLevel.Length, Stat.Count);
                    Array.Copy(statLevel, fixedLevels, n);
                }
                statLevel = fixedLevels;
            }
            for (int i = 0; i < Stat.Count; i++)
                if (statLevel[i] < 0) statLevel[i] = 0;
            if (scrolls < 0) scrolls = 0;
            playerId ??= string.Empty;
        }
    }
}

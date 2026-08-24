using System;
using Sword.Data;

namespace Sword.Game
{
    /// <summary>강화 한 번의 결과.</summary>
    public enum EnchantOutcome
    {
        /// <summary>성공. 선택한 스탯 레벨 +1.</summary>
        Success,
        /// <summary>실패했지만 하락 판정에 걸리지 않아 레벨 유지.</summary>
        Keep,
        /// <summary>실패 + 하락. 레벨이 Enchant_Down_Value 만큼 내려갔다.</summary>
        Down,
        /// <summary>주문서가 모자라 시도조차 못 했다. 아무것도 변하지 않는다.</summary>
        NotEnoughScrolls,
        /// <summary>이미 최대 레벨이라 더 강화할 수 없다.</summary>
        MaxLevel,
    }

    /// <summary>강화 한 번의 결과 전부. UI 연출과 로그가 여기서 필요한 걸 다 꺼내 쓴다.</summary>
    public readonly struct EnchantResult
    {
        public readonly EnchantOutcome Outcome;
        public readonly StatType Stat;
        public readonly int LevelBefore;
        public readonly int LevelAfter;
        public readonly long ScrollsSpent;

        /// <summary>실제로 판정이 일어났는가. 주문서 부족·최대 레벨이면 false.</summary>
        public bool Attempted =>
            Outcome == EnchantOutcome.Success ||
            Outcome == EnchantOutcome.Keep ||
            Outcome == EnchantOutcome.Down;

        public EnchantResult(EnchantOutcome outcome, StatType stat,
            int levelBefore, int levelAfter, long scrollsSpent)
        {
            Outcome = outcome;
            Stat = stat;
            LevelBefore = levelBefore;
            LevelAfter = levelAfter;
            ScrollsSpent = scrollsSpent;
        }
    }

    /// <summary>
    /// 강화 판정에 얹히는 보정. 지금은 광고 버프 하나뿐이다.
    ///
    /// 광고는 <b>하락률만 낮춘다.</b> Suc_Rate 는 건드리지 않는다
    /// (docs/decisions.md 「광고 버프 — 성공률이 아니라 하락률을 내린다」).
    /// </summary>
    public readonly struct EnchantModifiers
    {
        /// <summary>하락률에서 뺄 만분율. 결과가 음수면 0으로 자른다.</summary>
        public readonly int DownRateReduction;

        public EnchantModifiers(int downRateReduction) => DownRateReduction = downRateReduction;

        /// <summary>보정 없음.</summary>
        public static EnchantModifiers None => default;

        /// <summary>
        /// 광고 버프의 하락률 감소 폭. 만분율 500 = 5%p.
        /// CSV 에 열이 없어 여기 있다 — 값이 흔들리기 시작하면 Config 테이블로 옮길 것.
        /// </summary>
        public const int AdDownRateReduction = 500;

        /// <summary>리워드 광고 1종 — 하락률 −5%p.</summary>
        public static EnchantModifiers Ad => new EnchantModifiers(AdDownRateReduction);
    }

    /// <summary>
    /// 강화 시스템. 상태를 들고 있지 않고 <see cref="PlayerState"/> 를 직접 고친다.
    ///
    /// 판정 순서는 CLAUDE.md 「강화 판정」이 정본이다.
    /// <code>
    /// 주문서 Need_Cnt 소모 (성공·실패 무관)
    /// 성공률 판정 → 성공이면 레벨 +1
    ///            → 실패면 다시 하락률 판정 → 하락이면 Enchant_Down_Value 만큼 차감 (0 미만 금지)
    ///                                    → 아니면 유지
    /// </code>
    ///
    /// 하락 판정은 <b>실패 안에서 한 번 더</b> 굴린다. 그래서 실제 하락 확률은
    /// (1 − 성공률) × 하락률이지 하락률 그대로가 아니다.
    ///
    /// 판정은 전부 만분율 정수 비교다. 중간에 float 을 거치면
    /// "성공률 100%인데 실패"가 나온다 (<see cref="Formula.Hits"/>).
    /// </summary>
    public static class EnchantService
    {
        /// <summary>지금 레벨에서 다음 레벨로 갈 때의 판정값. 화면에 확률·비용을 띄울 때 쓴다.</summary>
        public static EnchantStep Peek(PlayerState state, StatType stat)
        {
            if (state == null) throw new ArgumentNullException(nameof(state));
            return GameTables.Enchant.Step(stat, state.Level(stat));
        }

        /// <summary>더 강화할 수 있는가. 최대 레벨이면 false.</summary>
        public static bool CanEnchant(PlayerState state, StatType stat) =>
            GameTables.Enchant.CanEnchant(state.Level(stat));

        /// <summary>보정을 반영한 실제 하락률(만분율). 0 미만으로는 안 내려간다.</summary>
        public static int EffectiveDownRate(EnchantStep step, EnchantModifiers modifiers)
        {
            int rate = step.DownRate - modifiers.DownRateReduction;
            return rate < 0 ? 0 : rate;
        }

        /// <summary>주문서가 이번 강화 비용만큼 있는가.</summary>
        public static bool CanAfford(PlayerState state, StatType stat)
        {
            if (!CanEnchant(state, stat)) return false;
            return state.scrolls >= Peek(state, stat).NeedCnt;
        }

        /// <summary>
        /// 강화 한 번. 성공하든 실패하든 주문서는 <c>Need_Cnt</c> 만큼 나간다.
        /// </summary>
        /// <param name="state">여기를 직접 고친다.</param>
        /// <param name="stat">강화할 스탯. 하락도 이 스탯에 걸린다.</param>
        /// <param name="random">난수원. 성공하면 1번, 실패하면 2번 굴린다.</param>
        /// <param name="modifiers">광고 버프 등. 없으면 <see cref="EnchantModifiers.None"/>.</param>
        public static EnchantResult Try(PlayerState state, StatType stat,
            IRandomSource random, EnchantModifiers modifiers = default)
        {
            if (state == null) throw new ArgumentNullException(nameof(state));
            if (random == null) throw new ArgumentNullException(nameof(random));

            int before = state.Level(stat);

            if (!GameTables.Enchant.CanEnchant(before))
                return new EnchantResult(EnchantOutcome.MaxLevel, stat, before, before, 0);

            var step = GameTables.Enchant.Step(stat, before);

            if (state.scrolls < step.NeedCnt)
                return new EnchantResult(EnchantOutcome.NotEnoughScrolls, stat, before, before, 0);

            state.scrolls -= step.NeedCnt;

            if (Formula.Hits(random.Next(Formula.Myriad), step.SucRate))
            {
                state.SetLevel(stat, before + 1);
                return new EnchantResult(EnchantOutcome.Success, stat, before, before + 1, step.NeedCnt);
            }

            // 실패. 여기서 한 번 더 굴려 하락인지 유지인지 가른다.
            int downRate = EffectiveDownRate(step, modifiers);
            if (!Formula.Hits(random.Next(Formula.Myriad), downRate))
                return new EnchantResult(EnchantOutcome.Keep, stat, before, before, step.NeedCnt);

            // Enchant_Down_Value 는 스탯 수치가 아니라 <b>내려가는 레벨 수</b>다
            // (docs/decisions.md 「강화 하락 폭 = 테이블 컬럼」).
            long after = before - step.DownValue;
            int clamped = after < 0 ? 0 : (int)after;
            state.SetLevel(stat, clamped);
            return new EnchantResult(EnchantOutcome.Down, stat, before, clamped, step.NeedCnt);
        }
    }
}

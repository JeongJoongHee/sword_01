using System;
using Sword.Data;

namespace Sword.Game
{
    /// <summary>
    /// 주문서 획득에 얹히는 보정. 리워드 광고 2종 중 "주문서 ×2" 가 이것이다.
    /// </summary>
    public readonly struct ScrollModifiers
    {
        readonly int _multiplier;

        public ScrollModifiers(int multiplier) => _multiplier = multiplier;

        /// <summary>실제로 곱할 배수. default(ScrollModifiers) 가 0배가 되지 않게 1로 올린다.</summary>
        public int Factor => _multiplier < 1 ? 1 : _multiplier;

        public static ScrollModifiers None => default;

        /// <summary>
        /// 광고 버프 배수. CSV 에 열이 없어 여기 있다 —
        /// 흔들리기 시작하면 Base.csv 로 옮길 것.
        /// </summary>
        public const int AdMultiplier = 2;

        /// <summary>리워드 광고 1종 — 주문서 ×2.</summary>
        public static ScrollModifiers Ad => new ScrollModifiers(AdMultiplier);
    }

    /// <summary>
    /// 주문서 획득(B단계). 배경 터치와 방치 틱, 그리고 오프라인 보상.
    ///
    /// 획득량은 <b>지금 도전 중인 스테이지</b>의 <c>Touch_Scroll</c> / <c>Off_Scroll</c> 이다.
    /// 스테이지를 깨면 다음 행으로 올라가면서 획득량이 늘어난다 —
    /// 클리어 즉시 보상이 없는 대신 이렇게 보상한다 (docs/decisions.md 「클리어 보상 없음」).
    ///
    /// 방치 틱은 <b>누적 시간에서 간격을 빼는 while 루프</b>로 처리한다.
    /// 프레임당 1틱으로 묶으면 간격이 프레임보다 짧아졌을 때 획득량이 조용히 줄어든다.
    /// </summary>
    public sealed class ScrollIncome
    {
        /// <summary>한 프레임에 허용할 최대 방치 틱. 멈췄다 돌아온 프레임이 폭주하는 것을 막는다.</summary>
        public const int MaxTicksPerFrame = 64;

        double _idle; // 마지막 틱 이후 흐른 시간

        /// <summary>다음 방치 틱까지 남은 시간(초). 화면에 게이지를 그릴 때 쓴다.</summary>
        public double SecondsToNextTick(PlayerState state)
        {
            double delay = TickDelay(state);
            double left = delay - _idle;
            return left < 0 ? 0 : left;
        }

        /// <summary>방치 누적을 0으로. 스테이지가 바뀌거나 화면을 떠날 때 부른다.</summary>
        public void ResetIdle() => _idle = 0;

        /// <summary>배경을 한 번 터치했다. 획득한 주문서를 돌려준다.</summary>
        public long Touch(PlayerState state, ScrollModifiers modifiers = default)
        {
            if (state == null) throw new ArgumentNullException(nameof(state));
            long gain = Progress.CurrentStage(state).TouchScroll * modifiers.Factor;
            return Grant(state, gain);
        }

        /// <summary>
        /// 방치 시간을 흘려보낸다. 이번 프레임에 획득한 주문서를 돌려준다(없으면 0).
        /// </summary>
        public long Tick(PlayerState state, double deltaTime, ScrollModifiers modifiers = default)
        {
            if (state == null) throw new ArgumentNullException(nameof(state));
            if (deltaTime <= 0) return 0;

            var stage = Progress.CurrentStage(state);
            double delay = TickDelay(state);

            _idle += deltaTime;

            int ticks = 0;
            while (_idle >= delay && ticks < MaxTicksPerFrame)
            {
                _idle -= delay;
                ticks++;
            }
            // 상한에 걸려 밀린 몫은 버린다. 넘기면 다음 프레임도 계속 밀린다.
            if (ticks >= MaxTicksPerFrame) _idle = 0;

            return ticks == 0 ? 0 : Grant(state, stage.OffScroll * (long)ticks * modifiers.Factor);
        }

        /// <summary>
        /// 앱이 꺼져 있던 동안의 보상. 경과 시간은 <c>Base.csv</c> 의 <c>Off_Max_Sec</c> 에서 자른다.
        /// 기기 시간을 되돌려 음수가 들어와도 0으로 본다.
        /// </summary>
        /// <returns>획득한 주문서. 지급까지 마친 값이다.</returns>
        public static long GrantOffline(PlayerState state, double elapsedSeconds,
            ScrollModifiers modifiers = default)
        {
            if (state == null) throw new ArgumentNullException(nameof(state));
            return Grant(state, OfflineGain(state, elapsedSeconds, modifiers));
        }

        /// <summary>지급하지 않고 계산만. "돌아오신 것을 환영합니다" 화면에 먼저 띄울 값이다.</summary>
        public static long OfflineGain(PlayerState state, double elapsedSeconds,
            ScrollModifiers modifiers = default)
        {
            if (state == null) throw new ArgumentNullException(nameof(state));
            if (double.IsNaN(elapsedSeconds) || elapsedSeconds <= 0) return 0;

            double capped = Math.Min(elapsedSeconds, GameTables.Base.OffMaxSeconds);
            var stage = Progress.CurrentStage(state);
            double delay = Delay(stage);

            long ticks = (long)(capped / delay);
            if (ticks <= 0) return 0;
            return stage.OffScroll * ticks * modifiers.Factor;
        }

        static double TickDelay(PlayerState state) => Delay(Progress.CurrentStage(state));

        static double Delay(StageRow stage)
        {
            // 0이면 매 프레임 무한 루프가 된다. 데이터가 잘못된 것이라 조용히 넘기지 않는다.
            if (stage.OffDelay <= 0)
                throw new CsvException(
                    $"Stage.csv Index {stage.Index} 의 Off_Delay 가 {stage.OffDelay} 다. 0보다 커야 한다");
            return stage.OffDelay;
        }

        /// <summary>주문서를 더한다. long 이 넘칠 만큼 쌓여도 음수로 돌지 않게 자른다.</summary>
        static long Grant(PlayerState state, long gain)
        {
            if (gain <= 0) return 0;
            long room = long.MaxValue - state.scrolls;
            if (gain > room) gain = room;
            state.scrolls += gain;
            return gain;
        }
    }
}

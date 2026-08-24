using System;

namespace Sword.Game
{
    /// <summary>
    /// 길게 누르는 동안 일정 간격으로 반복 발동시키는 타이머.
    /// 강화 버튼을 꾹 누르면 연속 강화되는 것이 이것이다.
    ///
    /// MonoBehaviour 가 아니라 순수 로직이다. 버튼 없이 테스트할 수 있어야 해서다.
    ///
    /// <b>프레임당 1회로 묶지 않는다.</b> 누적 시간에서 간격을 빼는 while 루프로 처리해
    /// 프레임이 느려도 발동 횟수가 줄지 않게 한다. 전투의 공격 속도도 같은 방식으로 처리할 것.
    /// </summary>
    public sealed class HoldRepeater
    {
        /// <summary>
        /// 연속 강화 간격(초). 감각 값이라 CSV 가 아니라 여기에 있다 —
        /// 실기기에서 손맛을 본 뒤 조정할 것 (작업분담 A단계).
        /// </summary>
        public const float DefaultInterval = 0.1f;

        /// <summary>누른 직후 연타가 시작되기까지의 뜸. 오발을 막는다.</summary>
        public const float DefaultFirstDelay = 0.35f;

        /// <summary>한 프레임에 허용할 최대 발동 횟수. 멈췄다 돌아온 프레임이 폭주하는 것을 막는다.</summary>
        public const int MaxPerTick = 20;

        readonly float _interval;
        readonly float _firstDelay;

        float _held;        // 누른 뒤 흐른 시간
        float _nextAt;      // 다음 발동 시각
        bool _down;

        public bool IsHeld => _down;

        public HoldRepeater(float interval = DefaultInterval, float firstDelay = DefaultFirstDelay)
        {
            if (interval <= 0f) throw new ArgumentOutOfRangeException(nameof(interval), "간격은 0보다 커야 한다");
            if (firstDelay < 0f) throw new ArgumentOutOfRangeException(nameof(firstDelay));
            _interval = interval;
            _firstDelay = firstDelay;
        }

        /// <summary>누르는 순간. 즉시 1회 발동한다 — 짧게 톡 눌러도 한 번은 먹어야 한다.</summary>
        public int Press()
        {
            _down = true;
            _held = 0f;
            _nextAt = _firstDelay;
            return 1;
        }

        /// <summary>손을 뗐다.</summary>
        public void Release()
        {
            _down = false;
            _held = 0f;
            _nextAt = 0f;
        }

        /// <summary>이번 프레임에 몇 번 발동할지. 누르고 있지 않으면 0.</summary>
        public int Tick(float deltaTime)
        {
            if (!_down || deltaTime <= 0f) return 0;

            _held += deltaTime;

            int fired = 0;
            while (_held >= _nextAt && fired < MaxPerTick)
            {
                fired++;
                _nextAt += _interval;
            }

            // 상한에 걸려 밀린 몫은 버린다. 다음 프레임으로 넘기면 계속 밀려 폭주가 이어진다.
            if (fired >= MaxPerTick && _held > _nextAt) _nextAt = _held + _interval;

            return fired;
        }
    }
}

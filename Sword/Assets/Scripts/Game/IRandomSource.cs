using System;

namespace Sword.Game
{
    /// <summary>
    /// 확률 판정에 쓰는 난수원.
    ///
    /// 인터페이스로 둔 이유는 하나다 — <b>테스트에서 갈아 끼우기 위해서.</b>
    /// 강화 판정은 "0~99강은 확정 성공" 같은 규칙을 테이블이 만들어 내는지 확인해야 하는데,
    /// 진짜 난수로는 확인할 방법이 없다.
    /// </summary>
    public interface IRandomSource
    {
        /// <summary>0 이상 <paramref name="maxExclusive"/> 미만의 정수.</summary>
        int Next(int maxExclusive);
    }

    /// <summary>실제 게임에서 쓰는 난수원. System.Random 이라 시드를 주면 재현도 된다.</summary>
    public sealed class SystemRandomSource : IRandomSource
    {
        readonly Random _random;

        public SystemRandomSource() => _random = new Random();
        public SystemRandomSource(int seed) => _random = new Random(seed);

        public int Next(int maxExclusive) => _random.Next(maxExclusive);
    }
}

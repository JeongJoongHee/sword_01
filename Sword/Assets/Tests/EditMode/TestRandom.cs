using System;
using System.Collections.Generic;
using Sword.Game;

namespace Sword.Tests
{
    /// <summary>항상 같은 값을 내는 난수원. 만분율 판정에서 최선/최악을 강제할 때 쓴다.</summary>
    public sealed class ConstantRandom : IRandomSource
    {
        readonly int _value;
        public int Calls { get; private set; }

        public ConstantRandom(int value) => _value = value;

        /// <summary>어떤 확률이든 통과시키는 굴림(0).</summary>
        public static ConstantRandom AlwaysHits => new ConstantRandom(0);

        /// <summary>만분율 확률이라면 무엇이든 실패시키는 굴림(9999).</summary>
        public static ConstantRandom AlwaysMisses => new ConstantRandom(9999);

        public int Next(int maxExclusive)
        {
            Calls++;
            return _value < maxExclusive ? _value : maxExclusive - 1;
        }
    }

    /// <summary>정해둔 굴림을 순서대로 돌려준다. 다 쓰면 터진다 — 조용히 진행되면 테스트가 거짓말을 한다.</summary>
    public sealed class ScriptedRandom : IRandomSource
    {
        readonly Queue<int> _rolls;

        public ScriptedRandom(params int[] rolls) => _rolls = new Queue<int>(rolls);

        public int Remaining => _rolls.Count;

        public int Next(int maxExclusive)
        {
            if (_rolls.Count == 0)
                throw new InvalidOperationException("정해둔 굴림을 다 썼다 — 예상보다 판정이 많이 일어났다");
            return _rolls.Dequeue();
        }
    }
}

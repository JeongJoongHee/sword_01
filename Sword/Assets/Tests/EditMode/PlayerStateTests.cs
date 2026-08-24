using NUnit.Framework;
using Sword.Data;
using Sword.Game;

namespace Sword.Tests
{
    /// <summary>
    /// 세이브 데이터 모델. 초기화 범위는 docs/decisions.md 「검 파괴 시 초기화 범위」가 정본이고,
    /// 이 테스트가 그 표를 그대로 옮겨 놓은 것이다.
    /// </summary>
    public class PlayerStateTests
    {
        [OneTimeSetUp]
        public void LoadTables() => GameTables.EnsureLoaded();

        static PlayerState Played()
        {
            var state = new PlayerState
            {
                playerId = "대장장이",
                runCount = 3,
                scrolls = 12_345,
                bestStage = 47,
                failCount = 9,
            };
            state.SetLevel(StatType.Attack, 1200);
            state.SetLevel(StatType.CriRate, 300);
            state.SetLevel(StatType.CriDamage, 80);
            state.SetLevel(StatType.AttackSpeed, 640);
            return state;
        }

        [Test]
        public void 검이_파괴되면_스탯_주문서_스테이지_실패가_전부_지워진다()
        {
            var state = Played();
            state.ResetForNewRun();

            Assert.That(state.Level(StatType.Attack), Is.Zero);
            Assert.That(state.Level(StatType.CriRate), Is.Zero);
            Assert.That(state.Level(StatType.CriDamage), Is.Zero);
            Assert.That(state.Level(StatType.AttackSpeed), Is.Zero);
            Assert.That(state.TotalEnchant, Is.Zero, "강화 수치도 같이 0이 된다");
            Assert.That(state.scrolls, Is.Zero, "보유 주문서는 유지되지 않는다");
            Assert.That(state.bestStage, Is.Zero);
            Assert.That(state.failCount, Is.Zero);
        }

        [Test]
        public void 검이_파괴돼도_아이디는_남고_런_횟수는_늘어난다()
        {
            var state = Played();
            state.ResetForNewRun();

            Assert.That(state.playerId, Is.EqualTo("대장장이"));
            Assert.That(state.runCount, Is.EqualTo(4));
        }

        [Test]
        public void 강화_수치는_4스탯_레벨의_합이다()
        {
            var state = Played();
            Assert.That(state.TotalEnchant, Is.EqualTo(1200 + 300 + 80 + 640));
        }

        [Test]
        public void 망가진_저장값은_Normalize_가_바로잡는다()
        {
            var state = new PlayerState
            {
                statLevel = new[] { 5, -3 }, // 길이도 모자라고 음수도 있다
                scrolls = -100,
                playerId = null,
            };

            state.Normalize();

            Assert.That(state.statLevel.Length, Is.EqualTo(Stat.Count));
            Assert.That(state.Level(StatType.Attack), Is.EqualTo(5), "살릴 수 있는 값은 살린다");
            Assert.That(state.Level(StatType.CriRate), Is.Zero);
            Assert.That(state.scrolls, Is.Zero);
            Assert.That(state.playerId, Is.EqualTo(string.Empty));
        }

        [Test]
        public void 음수_레벨은_애초에_들어가지_않는다()
        {
            var state = new PlayerState();
            Assert.Throws<System.ArgumentOutOfRangeException>(() => state.SetLevel(StatType.Attack, -1));
        }

        // ---------- 실측 수치 재현 ----------
        //
        // CLAUDE.md 「실측 수치」 표를 그대로 옮긴 것이다. 성장이 누적합인지 여기서 잠근다.
        // Σ 없이 구간 값을 그대로 쓰면 공격력이 31에서 멈춘다.

        [TestCase(StatType.Attack, 0, 1L)]
        [TestCase(StatType.Attack, 1000, 5501L)]
        [TestCase(StatType.Attack, 3000, 46501L)]
        [TestCase(StatType.CriRate, 0, 10L)]        // 0.1%
        [TestCase(StatType.CriRate, 1000, 1010L)]   // 10.1%
        [TestCase(StatType.CriRate, 3000, 5010L)]   // 50.1%
        [TestCase(StatType.CriDamage, 0, 100L)]     // 1%
        [TestCase(StatType.CriDamage, 1000, 145100L)]
        [TestCase(StatType.CriDamage, 3000, 735100L)]
        [TestCase(StatType.AttackSpeed, 0, 10000L)] // 1.0회/초
        [TestCase(StatType.AttackSpeed, 1000, 65000L)]
        [TestCase(StatType.AttackSpeed, 3000, 475000L)]
        public void 스탯값은_누적합이다(StatType stat, int level, long expected)
        {
            var state = new PlayerState();
            state.SetLevel(stat, level);
            Assert.That(state.StatValue(stat), Is.EqualTo(expected));
        }
    }
}

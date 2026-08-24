using NUnit.Framework;
using Sword.Data;
using Sword.Game;

namespace Sword.Tests
{
    /// <summary>
    /// 강화 시스템(A단계) 검증.
    ///
    /// 완료 판정은 작업분담 문서가 정한 그대로다 —
    /// <b>0~99강 확정 성공 · 100~999강 성공/유지 · 1000강부터 하락</b>이
    /// 코드가 아니라 <b>테이블이</b> 만들어 내는지 본다.
    /// 그래서 여기서 확률 값을 직접 적지 않고 CSV 에서 읽어 비교한다.
    /// </summary>
    public class EnchantTests
    {
        [OneTimeSetUp]
        public void LoadTables() => GameTables.EnsureLoaded();

        static PlayerState Rich(StatType stat, int level)
        {
            var state = new PlayerState { scrolls = long.MaxValue / 4 };
            state.SetLevel(stat, level);
            return state;
        }

        static readonly StatType[] AllStats =
        {
            StatType.Attack, StatType.CriRate, StatType.CriDamage, StatType.AttackSpeed,
        };

        // ---------- 완료 판정 3종 ----------

        [Test]
        public void 최악의_굴림에도_0에서_99강까지는_반드시_성공한다([ValueSource(nameof(AllStats))] StatType stat)
        {
            var state = Rich(stat, 0);
            var random = ConstantRandom.AlwaysMisses;

            for (int lv = 0; lv < 100; lv++)
            {
                var result = EnchantService.Try(state, stat, random);
                Assert.That(result.Outcome, Is.EqualTo(EnchantOutcome.Success),
                    $"{Stat.Korean(stat)} {lv}강은 확정 성공이어야 한다");
            }

            Assert.That(state.Level(stat), Is.EqualTo(100));
        }

        [Test]
        public void 백강부터_구백구십구강까지는_실패해도_레벨이_유지된다([ValueSource(nameof(AllStats))] StatType stat)
        {
            for (int lv = 100; lv < 1000; lv += 37) // 구간마다 몇 개씩 훑는다
            {
                var state = Rich(stat, lv);
                var result = EnchantService.Try(state, stat, ConstantRandom.AlwaysMisses);

                Assert.That(result.Outcome, Is.EqualTo(EnchantOutcome.Keep),
                    $"{Stat.Korean(stat)} {lv}강은 실패해도 유지여야 한다");
                Assert.That(state.Level(stat), Is.EqualTo(lv));
            }
        }

        [Test]
        public void 천강부터는_실패했을_때_하락할_수_있다([ValueSource(nameof(AllStats))] StatType stat)
        {
            const int lv = 1000;
            var step = GameTables.Enchant.Step(stat, lv);
            Assert.That(step.DownRate, Is.GreaterThan(0), "1000강 구간에는 하락률이 있어야 한다");

            var state = Rich(stat, lv);
            // 첫 굴림은 성공 판정 실패(9999), 두 번째 굴림은 하락 판정 성공(0).
            var result = EnchantService.Try(state, stat, new ScriptedRandom(9999, 0));

            Assert.That(result.Outcome, Is.EqualTo(EnchantOutcome.Down));
            Assert.That(state.Level(stat), Is.EqualTo(lv - (int)step.DownValue));
        }

        [Test]
        public void 하락_구간이_시작되는_레벨은_정확히_1000이다([ValueSource(nameof(AllStats))] StatType stat)
        {
            Assert.That(GameTables.Enchant.Step(stat, 999).DownRate, Is.Zero, "999강까지는 하락이 없다");
            Assert.That(GameTables.Enchant.Step(stat, 1000).DownRate, Is.GreaterThan(0), "1000강부터 하락이 있다");
        }

        // ---------- 주문서 ----------

        [Test]
        public void 주문서는_성공이든_실패든_Need_Cnt_만큼_나간다()
        {
            const int lv = 1500;
            var step = GameTables.Enchant.Step(StatType.Attack, lv);

            var onSuccess = Rich(StatType.Attack, lv);
            long before = onSuccess.scrolls;
            EnchantService.Try(onSuccess, StatType.Attack, ConstantRandom.AlwaysHits);
            Assert.That(before - onSuccess.scrolls, Is.EqualTo(step.NeedCnt), "성공했을 때");

            var onFail = Rich(StatType.Attack, lv);
            before = onFail.scrolls;
            EnchantService.Try(onFail, StatType.Attack, ConstantRandom.AlwaysMisses);
            Assert.That(before - onFail.scrolls, Is.EqualTo(step.NeedCnt), "실패했을 때");
        }

        [Test]
        public void 주문서가_한_장_모자라면_아무것도_변하지_않는다()
        {
            const int lv = 500;
            var step = GameTables.Enchant.Step(StatType.Attack, lv);

            var state = new PlayerState { scrolls = step.NeedCnt - 1 };
            state.SetLevel(StatType.Attack, lv);

            var result = EnchantService.Try(state, StatType.Attack, ConstantRandom.AlwaysHits);

            Assert.That(result.Outcome, Is.EqualTo(EnchantOutcome.NotEnoughScrolls));
            Assert.That(result.Attempted, Is.False);
            Assert.That(state.scrolls, Is.EqualTo(step.NeedCnt - 1), "주문서가 줄면 안 된다");
            Assert.That(state.Level(StatType.Attack), Is.EqualTo(lv), "레벨이 변하면 안 된다");
        }

        [Test]
        public void 주문서가_정확히_비용만큼이면_강화된다()
        {
            const int lv = 500;
            var step = GameTables.Enchant.Step(StatType.Attack, lv);

            var state = new PlayerState { scrolls = step.NeedCnt };
            state.SetLevel(StatType.Attack, lv);

            Assert.That(EnchantService.CanAfford(state, StatType.Attack), Is.True);
            var result = EnchantService.Try(state, StatType.Attack, ConstantRandom.AlwaysHits);

            Assert.That(result.Outcome, Is.EqualTo(EnchantOutcome.Success));
            Assert.That(state.scrolls, Is.Zero);
        }

        // ---------- 경계 ----------

        [Test]
        public void 하락은_0_미만으로_내려가지_않는다()
        {
            // 지금 CSV 로는 하락 폭이 레벨보다 큰 구간이 없어서 클램프가 실제로 걸리지는 않는다.
            // 그래도 하락을 계속 강제했을 때 레벨이 음수로 새지 않는다는 불변식은 잠가 둔다 —
            // 밸런싱에서 하락 폭을 키우는 순간 여기가 먼저 터져야 한다.
            const int lv = 1000;
            var step = GameTables.Enchant.Step(StatType.Attack, lv);
            Assert.That(step.DownValue, Is.GreaterThan(0));

            var state = Rich(StatType.Attack, lv);
            for (int i = 0; i < 200; i++)
            {
                if (!EnchantService.CanEnchant(state, StatType.Attack)) break;
                var r = EnchantService.Try(state, StatType.Attack, new ScriptedRandom(9999, 0));
                if (r.Outcome != EnchantOutcome.Down) break;
                Assert.That(state.Level(StatType.Attack), Is.GreaterThanOrEqualTo(0));
            }

            Assert.That(state.Level(StatType.Attack), Is.GreaterThanOrEqualTo(0),
                "하락을 반복해도 레벨이 음수가 되면 안 된다");
        }

        [Test]
        public void 최대_레벨에서는_강화되지_않고_주문서도_안_나간다()
        {
            int max = GameTables.Enchant.MaxLevel;
            var state = Rich(StatType.Attack, max);
            long before = state.scrolls;

            var result = EnchantService.Try(state, StatType.Attack, ConstantRandom.AlwaysHits);

            Assert.That(result.Outcome, Is.EqualTo(EnchantOutcome.MaxLevel));
            Assert.That(state.scrolls, Is.EqualTo(before));
            Assert.That(EnchantService.CanEnchant(state, StatType.Attack), Is.False);
        }

        [Test]
        public void 강화는_선택한_스탯만_건드린다()
        {
            var state = Rich(StatType.CriRate, 0);
            EnchantService.Try(state, StatType.CriRate, ConstantRandom.AlwaysHits);

            Assert.That(state.Level(StatType.CriRate), Is.EqualTo(1));
            Assert.That(state.Level(StatType.Attack), Is.Zero);
            Assert.That(state.Level(StatType.CriDamage), Is.Zero);
            Assert.That(state.Level(StatType.AttackSpeed), Is.Zero);
        }

        // ---------- 광고 버프 ----------

        [Test]
        public void 광고_버프는_하락률만_낮추고_성공률은_그대로다()
        {
            const int lv = 1000;
            var step = GameTables.Enchant.Step(StatType.Attack, lv);

            int plain = EnchantService.EffectiveDownRate(step, EnchantModifiers.None);
            int buffed = EnchantService.EffectiveDownRate(step, EnchantModifiers.Ad);

            Assert.That(plain, Is.EqualTo(step.DownRate));
            Assert.That(buffed, Is.EqualTo(step.DownRate - EnchantModifiers.AdDownRateReduction));

            // 버프를 걸어도 성공 판정 자체는 같은 확률로 굴린다.
            var state = Rich(StatType.Attack, lv);
            var result = EnchantService.Try(state, StatType.Attack,
                new ScriptedRandom(step.SucRate - 1), EnchantModifiers.Ad);
            Assert.That(result.Outcome, Is.EqualTo(EnchantOutcome.Success));
        }

        [Test]
        public void 광고_버프_경계_굴림은_하락에서_유지로_바뀐다()
        {
            const int lv = 1000;
            var step = GameTables.Enchant.Step(StatType.Attack, lv);
            int edge = step.DownRate - EnchantModifiers.AdDownRateReduction; // 버프 후 딱 밖으로 나가는 굴림
            Assert.That(edge, Is.GreaterThanOrEqualTo(0));

            var plain = Rich(StatType.Attack, lv);
            Assert.That(EnchantService.Try(plain, StatType.Attack, new ScriptedRandom(9999, edge)).Outcome,
                Is.EqualTo(EnchantOutcome.Down), "버프가 없으면 하락한다");

            var buffed = Rich(StatType.Attack, lv);
            Assert.That(
                EnchantService.Try(buffed, StatType.Attack, new ScriptedRandom(9999, edge), EnchantModifiers.Ad).Outcome,
                Is.EqualTo(EnchantOutcome.Keep), "버프가 있으면 유지된다");
        }

        [Test]
        public void 하락률이_이미_0이면_버프를_걸어도_음수가_되지_않는다()
        {
            var step = GameTables.Enchant.Step(StatType.Attack, 500); // Down_Rate = 0 구간
            Assert.That(step.DownRate, Is.Zero);
            Assert.That(EnchantService.EffectiveDownRate(step, EnchantModifiers.Ad), Is.Zero);
        }

        // ---------- 판정이 정수 비교인지 ----------

        [Test]
        public void 성공률_경계는_정수_비교다()
        {
            const int lv = 200; // Suc_Rate 9800
            var step = GameTables.Enchant.Step(StatType.Attack, lv);

            var justIn = Rich(StatType.Attack, lv);
            Assert.That(EnchantService.Try(justIn, StatType.Attack, new ScriptedRandom(step.SucRate - 1)).Outcome,
                Is.EqualTo(EnchantOutcome.Success), "굴림 = 성공률−1 이면 성공");

            var justOut = Rich(StatType.Attack, lv);
            Assert.That(EnchantService.Try(justOut, StatType.Attack, new ScriptedRandom(step.SucRate, 9999)).Outcome,
                Is.Not.EqualTo(EnchantOutcome.Success), "굴림 = 성공률 이면 실패");
        }
    }
}

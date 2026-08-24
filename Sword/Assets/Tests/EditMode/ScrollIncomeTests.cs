using NUnit.Framework;
using Sword.Data;
using Sword.Game;

namespace Sword.Tests
{
    /// <summary>
    /// 주문서 획득(B단계). 획득량은 CSV 에서 읽어 비교한다 —
    /// 밸런싱으로 Touch_Scroll 을 갈아엎어도 규칙은 그대로 검증된다.
    /// </summary>
    public class ScrollIncomeTests
    {
        [OneTimeSetUp]
        public void LoadTables() => GameTables.EnsureLoaded();

        static PlayerState At(int bestStage) => new PlayerState { bestStage = bestStage };

        // ---------- 어느 스테이지를 보는가 ----------

        [Test]
        public void 아무것도_못_깼으면_도전_스테이지는_1이다()
        {
            Assert.That(Progress.ChallengeStage(At(0)), Is.EqualTo(1));
            Assert.That(Progress.CurrentStage(At(0)).Index,
                Is.EqualTo(GameTables.Stage.IndexOf(1)));
        }

        [Test]
        public void 스테이지를_깨면_도전_스테이지가_하나_올라간다()
        {
            Assert.That(Progress.ChallengeStage(At(1)), Is.EqualTo(2));
            Assert.That(Progress.ChallengeStage(At(499)), Is.EqualTo(500));
        }

        [Test]
        public void 마지막까지_깨면_도전이_잠기고_스테이지는_더_안_올라간다()
        {
            int last = GameTables.Stage.LastNumber;

            Assert.That(Progress.IsAllCleared(At(last - 1)), Is.False);
            Assert.That(Progress.IsAllCleared(At(last)), Is.True);
            Assert.That(Progress.ChallengeStage(At(last)), Is.EqualTo(last), "마지막에서 멈춘다");
        }

        [Test]
        public void 스테이지_번호와_Index_가_왕복한다()
        {
            var stage = GameTables.Stage;
            Assert.That(stage.IndexOf(1), Is.EqualTo(stage.InOrder[0].Index));
            Assert.That(stage.NumberOf(stage.IndexOf(273)), Is.EqualTo(273));
            Assert.That(stage.ByNumber(500).Index, Is.EqualTo(stage.IndexOf(500)));
            Assert.That(stage.LastNumber, Is.EqualTo(500));
        }

        [Test]
        public void 범위를_벗어난_스테이지_번호는_거절한다()
        {
            Assert.That(GameTables.Stage.IsValidNumber(0), Is.False);
            Assert.That(GameTables.Stage.IsValidNumber(501), Is.False);
            Assert.Throws<CsvException>(() => GameTables.Stage.ByNumber(0));
        }

        // ---------- 배경 터치 ----------

        [Test]
        public void 터치하면_그_스테이지의_Touch_Scroll_만큼_들어온다()
        {
            var state = At(0);
            var income = new ScrollIncome();
            long expected = GameTables.Stage.ByNumber(1).TouchScroll;

            Assert.That(income.Touch(state), Is.EqualTo(expected));
            Assert.That(state.scrolls, Is.EqualTo(expected));

            income.Touch(state);
            Assert.That(state.scrolls, Is.EqualTo(expected * 2), "터치는 누적된다");
        }

        [Test]
        public void 스테이지가_올라가면_터치_획득량도_올라간다()
        {
            var early = At(0);
            var late = At(400);
            var income = new ScrollIncome();

            Assert.That(income.Touch(late), Is.GreaterThan(income.Touch(early)));
        }

        [Test]
        public void 광고_버프는_터치_획득량을_두_배로_만든다()
        {
            var plain = At(0);
            var buffed = At(0);
            var income = new ScrollIncome();

            long a = income.Touch(plain);
            long b = income.Touch(buffed, ScrollModifiers.Ad);

            Assert.That(b, Is.EqualTo(a * ScrollModifiers.AdMultiplier));
        }

        [Test]
        public void 보정을_안_주면_1배다()
        {
            Assert.That(ScrollModifiers.None.Factor, Is.EqualTo(1));
            Assert.That(default(ScrollModifiers).Factor, Is.EqualTo(1), "default 가 0배가 되면 안 된다");
        }

        // ---------- 방치 틱 ----------

        [Test]
        public void 간격이_차기_전에는_방치_보상이_없다()
        {
            var state = At(0);
            var stage = GameTables.Stage.ByNumber(1);
            var income = new ScrollIncome();

            Assert.That(income.Tick(state, stage.OffDelay * 0.9), Is.Zero);
            Assert.That(state.scrolls, Is.Zero);
        }

        [Test]
        public void 간격이_차면_Off_Scroll_만큼_들어온다()
        {
            var state = At(0);
            var stage = GameTables.Stage.ByNumber(1);
            var income = new ScrollIncome();

            income.Tick(state, stage.OffDelay * 0.9);
            long gained = income.Tick(state, stage.OffDelay * 0.2); // 합쳐서 1.1배

            Assert.That(gained, Is.EqualTo(stage.OffScroll));
            Assert.That(state.scrolls, Is.EqualTo(stage.OffScroll));
        }

        [Test]
        public void 프레임이_길어도_방치_틱이_줄지_않는다()
        {
            var stage = GameTables.Stage.ByNumber(1);
            double total = stage.OffDelay * 10;

            var fine = At(0);
            var fineIncome = new ScrollIncome();
            for (int i = 0; i < 100; i++) fineIncome.Tick(fine, total / 100);

            var coarse = At(0);
            var coarseIncome = new ScrollIncome();
            coarseIncome.Tick(coarse, total);

            Assert.That(coarse.scrolls, Is.EqualTo(fine.scrolls));
            Assert.That(fine.scrolls, Is.EqualTo(stage.OffScroll * 10));
        }

        [Test]
        public void 한_프레임에_몰아치는_방치_틱은_상한에서_끊는다()
        {
            var state = At(0);
            var stage = GameTables.Stage.ByNumber(1);
            var income = new ScrollIncome();

            long gained = income.Tick(state, stage.OffDelay * 10000);

            Assert.That(gained, Is.EqualTo(stage.OffScroll * ScrollIncome.MaxTicksPerFrame));
            Assert.That(income.Tick(state, 0.001), Is.Zero, "밀린 몫은 버린다");
        }

        [Test]
        public void 남은_시간이_게이지로_읽힌다()
        {
            var state = At(0);
            var stage = GameTables.Stage.ByNumber(1);
            var income = new ScrollIncome();

            Assert.That(income.SecondsToNextTick(state), Is.EqualTo(stage.OffDelay).Within(1e-9));
            income.Tick(state, stage.OffDelay * 0.25);
            Assert.That(income.SecondsToNextTick(state),
                Is.EqualTo(stage.OffDelay * 0.75).Within(1e-9));
        }

        // ---------- 오프라인 보상 ----------

        [Test]
        public void 오프라인_보상은_경과_시간을_간격으로_나눈_만큼이다()
        {
            var state = At(0);
            var stage = GameTables.Stage.ByNumber(1);

            long gained = ScrollIncome.GrantOffline(state, stage.OffDelay * 7 + 0.4);

            Assert.That(gained, Is.EqualTo(stage.OffScroll * 7), "남은 자투리는 버린다");
            Assert.That(state.scrolls, Is.EqualTo(gained));
        }

        [Test]
        public void 오프라인_보상은_Off_Max_Sec_에서_잘린다()
        {
            var state = At(0);
            var stage = GameTables.Stage.ByNumber(1);
            double cap = GameTables.Base.OffMaxSeconds;

            long atCap = ScrollIncome.OfflineGain(state, cap);
            long wayOver = ScrollIncome.OfflineGain(state, cap * 100);

            Assert.That(wayOver, Is.EqualTo(atCap));
            Assert.That(atCap, Is.EqualTo(stage.OffScroll * (long)(cap / stage.OffDelay)));
        }

        [Test]
        public void 기기_시간을_되돌려도_보상이_안_터진다()
        {
            var state = At(0);
            Assert.That(ScrollIncome.OfflineGain(state, -99999), Is.Zero);
            Assert.That(ScrollIncome.OfflineGain(state, 0), Is.Zero);
            Assert.That(ScrollIncome.OfflineGain(state, double.NaN), Is.Zero);
            Assert.That(state.scrolls, Is.Zero);
        }

        [Test]
        public void 계산만_하는_쪽은_주문서를_안_준다()
        {
            var state = At(0);
            ScrollIncome.OfflineGain(state, 999999);
            Assert.That(state.scrolls, Is.Zero, "OfflineGain 은 계산만 한다");
        }

        [Test]
        public void 주문서가_long_상한을_넘어도_음수로_돌지_않는다()
        {
            var state = At(0);
            state.scrolls = long.MaxValue - 1;
            var income = new ScrollIncome();

            income.Touch(state);
            income.Touch(state);

            Assert.That(state.scrolls, Is.EqualTo(long.MaxValue));
        }

        // ---------- 검 이미지 ----------

        [Test]
        public void 강화_수치가_오르면_검_이미지가_바뀐다()
        {
            var state = new PlayerState();
            string first = Progress.SwordImage(state);

            state.SetLevel(StatType.Attack, 2500);
            string later = Progress.SwordImage(state);

            Assert.That(first, Is.Not.Empty);
            Assert.That(later, Is.Not.EqualTo(first));
        }
    }
}

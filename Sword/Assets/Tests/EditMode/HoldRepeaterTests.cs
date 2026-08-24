using NUnit.Framework;
using Sword.Game;

namespace Sword.Tests
{
    /// <summary>
    /// 길게 누르기 연속 강화. 화면 없이 검증할 수 있게 순수 로직으로 짜 뒀으므로 여기서 다 본다.
    /// </summary>
    public class HoldRepeaterTests
    {
        [Test]
        public void 누르는_순간_한_번은_바로_발동한다()
        {
            var hold = new HoldRepeater();
            Assert.That(hold.Press(), Is.EqualTo(1));
            Assert.That(hold.IsHeld, Is.True);
        }

        [Test]
        public void 첫_뜸_안에는_연타가_시작되지_않는다()
        {
            var hold = new HoldRepeater(interval: 0.1f, firstDelay: 0.35f);
            hold.Press();

            int fired = 0;
            for (int i = 0; i < 3; i++) fired += hold.Tick(0.1f); // 0.3초

            Assert.That(fired, Is.Zero, "0.35초 전에는 반복이 없어야 한다");
        }

        [Test]
        public void 뜸이_지나면_간격마다_한_번씩_발동한다()
        {
            var hold = new HoldRepeater(interval: 0.1f, firstDelay: 0f);
            hold.Press();

            int fired = 0;
            for (int i = 0; i < 95; i++) fired += hold.Tick(0.01f); // 0.95초

            // 0.0 / 0.1 / … / 0.9 초에 한 번씩. 경계에서 부동소수점에 걸리지 않게
            // 간격의 배수가 아닌 지점(0.95초)에서 끊는다.
            Assert.That(fired, Is.EqualTo(10));
        }

        [Test]
        public void 프레임이_길어져도_발동_횟수가_줄지_않는다()
        {
            var fast = new HoldRepeater(interval: 0.1f, firstDelay: 0f);
            var slow = new HoldRepeater(interval: 0.1f, firstDelay: 0f);
            fast.Press();
            slow.Press();

            int fastFired = 0;
            for (int i = 0; i < 95; i++) fastFired += fast.Tick(0.01f); // 100fps, 0.95초

            int slowFired = 0;
            for (int i = 0; i < 5; i++) slowFired += slow.Tick(0.19f);  // 약 5fps, 같은 0.95초

            Assert.That(slowFired, Is.EqualTo(fastFired),
                "프레임당 1회로 묶으면 느린 기기에서 연타가 느려진다");
        }

        [Test]
        public void 한_프레임에_몰아치는_것은_상한에서_끊는다()
        {
            var hold = new HoldRepeater(interval: 0.1f, firstDelay: 0f);
            hold.Press();

            int fired = hold.Tick(60f); // 앱이 멈췄다 돌아온 것 같은 프레임

            Assert.That(fired, Is.EqualTo(HoldRepeater.MaxPerTick));
        }

        [Test]
        public void 상한에_걸려도_다음_프레임이_폭주하지_않는다()
        {
            var hold = new HoldRepeater(interval: 0.1f, firstDelay: 0f);
            hold.Press();
            hold.Tick(60f);

            Assert.That(hold.Tick(1f / 60f), Is.Zero, "밀린 몫은 버리고 간격부터 다시 센다");
        }

        [Test]
        public void 손을_떼면_멈춘다()
        {
            var hold = new HoldRepeater(interval: 0.1f, firstDelay: 0f);
            hold.Press();
            hold.Release();

            Assert.That(hold.IsHeld, Is.False);
            Assert.That(hold.Tick(10f), Is.Zero);
        }

        [Test]
        public void 누르지_않았으면_아무_일도_없다()
        {
            var hold = new HoldRepeater();
            Assert.That(hold.Tick(1f), Is.Zero);
        }

        [Test]
        public void 다시_누르면_뜸부터_새로_센다()
        {
            var hold = new HoldRepeater(interval: 0.1f, firstDelay: 0.35f);
            hold.Press();
            hold.Tick(1f);      // 한참 연타된 상태
            hold.Release();

            Assert.That(hold.Press(), Is.EqualTo(1));
            Assert.That(hold.Tick(0.3f), Is.Zero, "뜸이 초기화돼야 한다");
        }
    }
}

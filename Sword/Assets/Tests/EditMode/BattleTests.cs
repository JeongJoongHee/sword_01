using NUnit.Framework;
using Sword.Data;
using Sword.Game;

namespace Sword.Tests
{
    /// <summary>
    /// 전투 · 검 파괴 · 초기화(D단계).
    ///
    /// 한 마리를 몇 대에 잡는지는 CSV 가 정한다 — 테스트에 적지 않는다.
    /// 그래서 "다음 한 마리가 죽을 때까지"가 필요한 곳은 <see cref="KillOne"/> 로 굴린다.
    /// 밸런싱으로 배율이 바뀌어도 이 테스트들은 그대로 통과해야 한다.
    /// "못 깨는 스테이지"가 필요한 검증은 <see cref="Tough"/> 로 스테이지 행을 지어서 쓴다.
    /// </summary>
    public class BattleTests
    {
        [OneTimeSetUp]
        public void LoadTables() => GameTables.EnsureLoaded();

        /// <summary>
        /// 제한 시간 안에 못 깨는 스테이지. 체력 배율을 크게 줘서 실 체력을 1,000만으로 만든다
        /// (Monster_Hp 100 × 배율 ÷ 10000). 강화를 좀 한 검으로도 30초 안에는 안 뚫린다.
        /// </summary>
        const int ToughHpRate = 1_000_000_000;

        static StageRow Tough(double limit = 30)
        {
            var row = new StageRow
            {
                Index = 999999,
                BgImage = "Bg_1",
                TouchScroll = 1,
                OffScroll = 1,
                OffDelay = 5,
                Limit = limit,
                Normals = new StageSlot[StageRow.NormalSlotCount],
            };
            row.Normals[0] = new StageSlot(5100, ToughHpRate, 0);
            row.Boss = new StageSlot(5105, ToughHpRate, 0);
            return row;
        }

        static PlayerState Fresh() => new PlayerState();

        /// <summary>
        /// 지금 나와 있는 한 마리가 죽을 때까지 1초씩 굴린다. 죽인 수를 돌려준다(0 이면 못 잡았다).
        /// 몇 대가 필요한지는 CSV 의 체력·방어력과 검 스탯이 정하므로 여기에 숫자를 적지 않는다.
        /// </summary>
        static int KillOne(Battle battle, double limit = 3600)
        {
            int before = battle.Killed;
            double spent = 0;
            while (battle.State == BattleState.Fighting && battle.Killed == before && spent < limit)
            {
                battle.Tick(1.0);
                spent += 1.0;
            }
            return battle.Killed - before;
        }

        // ---------- 몬스터 등장 순서 ----------

        [Test]
        public void 몬스터는_한_번에_한_마리씩_슬롯_순서대로_나온다()
        {
            var stage = GameTables.Stage.ByNumber(1);
            var battle = new Battle(Fresh(), 1, ConstantRandom.AlwaysMisses);

            Assert.That(battle.CurrentMonster.Index, Is.EqualTo(stage.Normals[0].MonsterId));

            Assert.That(KillOne(battle), Is.EqualTo(1), "한 번에 한 마리만 죽는다");
            Assert.That(battle.CurrentMonster.Index, Is.EqualTo(stage.Normals[1].MonsterId));
        }

        [Test]
        public void Id_가_0인_슬롯은_없는_것으로_친다()
        {
            var stage = GameTables.Stage.ByNumber(1); // 일반 2마리 + 보스
            int expected = 0;
            foreach (var slot in stage.Normals) if (slot.Exists) expected++;
            if (stage.Boss.Exists) expected++;

            var battle = new Battle(Fresh(), 1, ConstantRandom.AlwaysMisses);
            Assert.That(battle.TotalMonsters, Is.EqualTo(expected));
            Assert.That(battle.TotalMonsters, Is.LessThan(StageRow.NormalSlotCount + 1),
                "1스테이지는 슬롯이 비어 있어야 이 검증이 의미가 있다");
        }

        [Test]
        public void 일반_몬스터를_다_잡은_뒤에_보스가_나온다()
        {
            var battle = new Battle(Fresh(), 1, ConstantRandom.AlwaysMisses);
            int normals = battle.TotalMonsters - 1;

            for (int i = 0; i < normals; i++)
            {
                Assert.That(battle.IsBossPhase, Is.False, $"{i}번째는 아직 일반 몬스터다");
                Assert.That(KillOne(battle), Is.EqualTo(1), $"{i}번째를 못 잡았다");
            }

            Assert.That(battle.IsBossPhase, Is.True);
            Assert.That(battle.CurrentMonster.Type, Is.EqualTo(MonsterType.Boss));
        }

        [Test]
        public void 보스까지_잡으면_클리어다()
        {
            var battle = new Battle(Fresh(), 1, ConstantRandom.AlwaysMisses);
            int total = battle.TotalMonsters;
            for (int i = 0; i < total && battle.State == BattleState.Fighting; i++) KillOne(battle);

            Assert.That(battle.State, Is.EqualTo(BattleState.Cleared));
            Assert.That(battle.Killed, Is.EqualTo(battle.TotalMonsters));
            Assert.That(battle.CurrentMonster, Is.Null);
        }

        [Test]
        public void 한_번의_공격이_여러_마리를_죽이지_않는다()
        {
            // 오버킬이 아무리 커도 남는 피해는 다음 마리로 넘어가지 않는다.
            // 한 마리씩만 노출되므로 어느 프레임에도 Kills 가 2 이상일 수 없다.
            var battle = new Battle(Fresh(), 1, ConstantRandom.AlwaysMisses);

            int frames = 0;
            while (battle.State == BattleState.Fighting && frames++ < 3600)
            {
                var tick = battle.Tick(1.0);
                Assert.That(tick.Kills, Is.LessThanOrEqualTo(1), "남는 피해는 버린다 — 이월 없음");
                Assert.That(tick.Kills, Is.LessThanOrEqualTo(tick.Attacks), "때리지 않고 죽는 일은 없다");
            }

            Assert.That(battle.State, Is.EqualTo(BattleState.Cleared));
            Assert.That(battle.Killed, Is.EqualTo(battle.TotalMonsters));
        }

        // ---------- 제한 시간 ----------

        [Test]
        public void 제한_시간을_넘기면_실패다()
        {
            var battle = new Battle(Fresh(), 7, Tough(limit: 30), ConstantRandom.AlwaysMisses);
            battle.Tick(30);

            Assert.That(battle.State, Is.EqualTo(BattleState.Failed));
            Assert.That(battle.TimeLeft, Is.Zero);
        }

        [Test]
        public void 제한_시간이_지난_뒤의_타격은_인정하지_않는다()
        {
            var short1 = new Battle(Fresh(), 7, Tough(limit: 30), ConstantRandom.AlwaysMisses);
            var long1 = new Battle(Fresh(), 7, Tough(limit: 30), ConstantRandom.AlwaysMisses);

            short1.Tick(30);     // 딱 제한 시간만큼
            long1.Tick(600);     // 한참 넘겨서

            Assert.That(long1.Elapsed, Is.EqualTo(short1.Elapsed),
                "제한 시간을 넘긴 몫으로 더 때리면 안 된다");
        }

        [Test]
        public void 전투가_끝나면_시간이_더_안_흐른다()
        {
            var battle = new Battle(Fresh(), 7, Tough(limit: 30), ConstantRandom.AlwaysMisses);
            battle.Tick(30);
            double at = battle.Elapsed;

            var tick = battle.Tick(100);

            Assert.That(tick.Attacks, Is.Zero);
            Assert.That(battle.Elapsed, Is.EqualTo(at));
        }

        // ---------- 공격 속도 ----------

        [Test]
        public void 공격_횟수가_프레임률에_걸리지_않는다()
        {
            var coarse = new Battle(Fresh(), 7, Tough(limit: 30), ConstantRandom.AlwaysMisses);
            var fine = new Battle(Fresh(), 7, Tough(limit: 30), ConstantRandom.AlwaysMisses);

            int coarseAttacks = coarse.Tick(10).Attacks;

            int fineAttacks = 0;
            for (int i = 0; i < 600; i++) fineAttacks += fine.Tick(10.0 / 600).Attacks;

            Assert.That(coarseAttacks, Is.EqualTo(10), "0강 공속 1.0/s 로 10초면 10대");
            Assert.That(fineAttacks, Is.EqualTo(coarseAttacks));
        }

        [Test]
        public void 공격_속도_상한이_전투에_적용된다()
        {
            var maxed = Fresh();
            maxed.SetLevel(StatType.AttackSpeed, 3000);

            var raw = Formula.StatValue(StatType.AttackSpeed, 3000);
            var stats = CombatStats.From(maxed);

            Assert.That(raw, Is.EqualTo(475000), "원값은 47.5회/초");
            Assert.That(stats.AttackSpeed, Is.EqualTo(GameTables.Base.CapAttackSpeed));
            Assert.That(stats.AttacksPerSecond, Is.EqualTo(5.0).Within(1e-9), "상한 5.0회/초");

            var battle = new Battle(maxed, 7, Tough(limit: 30), ConstantRandom.AlwaysMisses);
            Assert.That(battle.Tick(10).Attacks, Is.EqualTo(50), "10초면 50대");
        }

        [Test]
        public void 치확_상한은_3000강으로도_안_닿는다()
        {
            var maxed = Fresh();
            maxed.SetLevel(StatType.CriRate, 3000);
            var stats = CombatStats.From(maxed);

            Assert.That(stats.CriRate, Is.EqualTo(5010), "50.1% — 상한 80%에 못 미친다");
            Assert.That(Formula.IsCapped(StatType.CriRate, 3000), Is.False,
                "밸런싱 전까지는 치확 상한이 걸리지 않는 것이 정상이다");
        }

        [Test]
        public void 한_프레임에_몰아치는_타격은_상한에서_끊는다()
        {
            var fast = Fresh();
            fast.SetLevel(StatType.AttackSpeed, 3000);
            var battle = new Battle(fast, 7, Tough(limit: 100000), ConstantRandom.AlwaysMisses);

            Assert.That(battle.Tick(100000).Attacks, Is.EqualTo(Battle.MaxAttacksPerTick));
        }

        // ---------- 치명타 ----------

        [Test]
        public void 치명타는_발동했을_때만_배율이_곱해진다()
        {
            var hero = Fresh();
            hero.SetLevel(StatType.CriDamage, 1000); // 1451%

            var never = new Battle(hero, 7, Tough(), ConstantRandom.AlwaysMisses);
            var always = new Battle(hero, 7, Tough(), ConstantRandom.AlwaysHits);

            double plain = never.Tick(1.0).Damage;
            double crit = always.Tick(1.0).Damage;

            double multiplier = 1.0 + Formula.ToRatio(Formula.StatValue(StatType.CriDamage, 1000));
            Assert.That(crit, Is.EqualTo(plain * multiplier).Within(1e-6));
            Assert.That(always.Tick(1.0).Crit, Is.True);
            Assert.That(never.Tick(1.0).Crit, Is.False);
        }

        [Test]
        public void 방어력이_공격력보다_높아도_최소_1은_들어간다()
        {
            var row = Tough();
            row.Normals[0] = new StageSlot(5100, ToughHpRate, Formula.Myriad * 9999);
            var battle = new Battle(Fresh(), 7, row, ConstantRandom.AlwaysMisses);

            Assert.That(battle.Tick(1.0).Damage, Is.EqualTo(1.0).Within(1e-9));
        }

        // ---------- 도전 결과 반영 ----------

        [Test]
        public void 클리어하면_최고_스테이지가_갱신된다()
        {
            var state = Fresh();
            var battle = Run.Challenge(state, ConstantRandom.AlwaysMisses);
            while (battle.State == BattleState.Fighting) battle.Tick(1.0);

            var outcome = Run.Finish(state, battle);

            Assert.That(outcome.Result, Is.EqualTo(ChallengeResult.Cleared));
            Assert.That(state.bestStage, Is.EqualTo(1));
            Assert.That(Progress.ChallengeStage(state), Is.EqualTo(2), "다음 도전은 2스테이지");
        }

        [Test]
        public void 실패해도_주문서와_스탯은_안_잃는다()
        {
            var state = Fresh();
            state.scrolls = 5_000;
            state.SetLevel(StatType.Attack, 40);

            var battle = new Battle(state, 7, Tough(), ConstantRandom.AlwaysMisses);
            battle.Tick(30);
            var outcome = Run.Finish(state, battle);

            Assert.That(outcome.Result, Is.EqualTo(ChallengeResult.Failed));
            Assert.That(outcome.FailCount, Is.EqualTo(1), "페널티는 카운트 +1 뿐");
            Assert.That(state.scrolls, Is.EqualTo(5_000));
            Assert.That(state.Level(StatType.Attack), Is.EqualTo(40));
        }

        [Test]
        public void 아직_안_끝난_전투는_반영할_수_없다()
        {
            var state = Fresh();
            var battle = new Battle(state, 7, Tough(), ConstantRandom.AlwaysMisses);
            Assert.Throws<System.InvalidOperationException>(() => Run.Finish(state, battle));
        }

        [Test]
        public void 마지막_스테이지까지_깨면_도전_버튼이_잠긴다()
        {
            var state = Fresh();
            state.bestStage = GameTables.Stage.LastNumber;

            Assert.That(Run.CanChallenge(state), Is.False);
            Assert.Throws<System.InvalidOperationException>(
                () => Run.Challenge(state, ConstantRandom.AlwaysMisses));
        }

        // ---------- 검 파괴 ----------

        [Test]
        public void 누적_실패가_차면_검이_부서지고_초기화된다()
        {
            var state = Fresh();
            state.playerId = "대장장이";
            state.bestStage = 42;
            state.scrolls = 9_999;
            state.SetLevel(StatType.Attack, 700);

            RunOutcome outcome = default;
            for (int i = 0; i < Run.BreakFailCount; i++)
            {
                var battle = new Battle(state, 43, Tough(), ConstantRandom.AlwaysMisses);
                battle.Tick(30);
                outcome = Run.Finish(state, battle);
            }

            Assert.That(outcome.SwordBroken, Is.True);
            Assert.That(outcome.Score, Is.EqualTo(42), "랭킹에 올릴 점수는 파괴 직전의 최고 스테이지");

            Assert.That(state.bestStage, Is.Zero);
            Assert.That(state.scrolls, Is.Zero);
            Assert.That(state.failCount, Is.Zero);
            Assert.That(state.Level(StatType.Attack), Is.Zero);
            Assert.That(state.playerId, Is.EqualTo("대장장이"), "아이디는 남는다");
            Assert.That(state.runCount, Is.EqualTo(1));
        }

        [Test]
        public void 파괴_직전까지는_초기화되지_않는다()
        {
            var state = Fresh();
            state.scrolls = 100;

            for (int i = 0; i < Run.BreakFailCount - 1; i++)
            {
                var battle = new Battle(state, 1, Tough(), ConstantRandom.AlwaysMisses);
                battle.Tick(30);
                var outcome = Run.Finish(state, battle);
                Assert.That(outcome.SwordBroken, Is.False, $"{i + 1}번째 실패");
                Assert.That(Run.RemainingFails(state), Is.EqualTo(Run.BreakFailCount - i - 1));
            }

            Assert.That(state.scrolls, Is.EqualTo(100));
            Assert.That(Run.RemainingFails(state), Is.EqualTo(1));
        }

        // ---------- 한 런 통짜 ----------

        [Test]
        public void 한_런이_처음부터_검_파괴까지_끊기지_않고_돈다()
        {
            var state = Fresh();
            state.playerId = "대장장이";
            var rng = new SystemRandomSource(seed: 20260824);
            var income = new ScrollIncome();

            // 1) 주문서를 모아 강화한다
            for (int i = 0; i < 300; i++) income.Touch(state);
            int enchanted = 0;
            while (EnchantService.CanAfford(state, StatType.Attack))
            {
                EnchantService.Try(state, StatType.Attack, rng);
                enchanted++;
            }
            Assert.That(enchanted, Is.GreaterThan(0), "모은 주문서로 강화가 돌아야 한다");

            // 2) 깰 수 있는 만큼 스테이지를 민다
            int cleared = 0;
            while (Run.CanChallenge(state) && cleared < 30)
            {
                var battle = Run.Challenge(state, rng);
                while (battle.State == BattleState.Fighting) battle.Tick(1.0 / 60);
                if (Run.Finish(state, battle).Result != ChallengeResult.Cleared) break;
                cleared++;
            }
            Assert.That(cleared, Is.EqualTo(30), "지금 CSV 로는 계속 깨지는 것이 정상이다");
            Assert.That(state.bestStage, Is.EqualTo(30));

            // 3) 못 깨는 벽에 부딪혀 검이 부서질 때까지
            RunOutcome last = default;
            int attempts = 0;
            while (!last.SwordBroken && attempts < 100)
            {
                var battle = new Battle(state, state.bestStage + 1, Tough(), rng);
                while (battle.State == BattleState.Fighting) battle.Tick(1.0 / 60);
                last = Run.Finish(state, battle);
                attempts++;
            }

            Assert.That(last.SwordBroken, Is.True);
            Assert.That(attempts, Is.EqualTo(Run.BreakFailCount));
            Assert.That(last.Score, Is.EqualTo(30));

            // 4) 새 런이 깨끗하게 시작된다
            Assert.That(state.runCount, Is.EqualTo(1));
            Assert.That(state.playerId, Is.EqualTo("대장장이"));
            Assert.That(state.TotalEnchant, Is.Zero);
            Assert.That(state.scrolls, Is.Zero);
            Assert.That(Progress.ChallengeStage(state), Is.EqualTo(1));
            Assert.That(Run.CanChallenge(state), Is.True);
        }
    }
}

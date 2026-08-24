using System.IO;
using NUnit.Framework;
using Sword.Data;
using Sword.Game;
using UnityEngine;

namespace Sword.Tests
{
    /// <summary>
    /// 저장 · 오프라인 보상(E단계).
    ///
    /// 완료 판정은 둘이다 — <b>앱을 죽였다 켜도 상태가 그대로</b>,
    /// <b>시간을 돌려도 보상이 안 터진다.</b>
    /// </summary>
    public class SaveSystemTests
    {
        [OneTimeSetUp]
        public void LoadTables() => GameTables.EnsureLoaded();

        static PlayerState Played()
        {
            var state = new PlayerState
            {
                playerId = "대장장이",
                runCount = 2,
                scrolls = 987_654_321,
                bestStage = 137,
                failCount = 6,
            };
            state.SetLevel(StatType.Attack, 1234);
            state.SetLevel(StatType.CriRate, 56);
            state.SetLevel(StatType.CriDamage, 789);
            state.SetLevel(StatType.AttackSpeed, 10);
            return state;
        }

        // ---------- 왕복 ----------

        [Test]
        public void 저장했다_읽으면_상태가_그대로다()
        {
            var store = new MemorySaveStore();
            var clock = new FakeClock();
            var origin = Played();

            new SaveSystem(store, clock).Save(origin);
            var result = new SaveSystem(store, clock).Load();

            Assert.That(result.Status, Is.EqualTo(LoadStatus.Loaded));
            var back = result.State;

            Assert.That(back.playerId, Is.EqualTo(origin.playerId));
            Assert.That(back.runCount, Is.EqualTo(origin.runCount));
            Assert.That(back.scrolls, Is.EqualTo(origin.scrolls));
            Assert.That(back.bestStage, Is.EqualTo(origin.bestStage));
            Assert.That(back.failCount, Is.EqualTo(origin.failCount));
            Assert.That(back.statLevel, Is.EqualTo(origin.statLevel));
            Assert.That(back.TotalEnchant, Is.EqualTo(origin.TotalEnchant));
        }

        [Test]
        public void 진짜_파일로도_왕복한다()
        {
            string dir = Path.Combine(Application.temporaryCachePath, "sword-save-test");
            var store = new FileSaveStore(dir, "roundtrip.sav");
            store.Delete();

            try
            {
                var system = new SaveSystem(store, new FakeClock());
                system.Save(Played());

                Assert.That(File.Exists(store.Path), Is.True);
                Assert.That(new SaveSystem(store, new FakeClock()).Load().State.bestStage,
                    Is.EqualTo(137));
            }
            finally { store.Delete(); }
        }

        [Test]
        public void 세이브가_없으면_새로_시작한다()
        {
            var result = new SaveSystem(new MemorySaveStore(), new FakeClock()).Load();

            Assert.That(result.Status, Is.EqualTo(LoadStatus.Fresh));
            Assert.That(result.State.bestStage, Is.Zero);
            Assert.That(result.OfflineSeconds, Is.Zero);
        }

        // ---------- 암호화와 변조 ----------

        [Test]
        public void 저장_파일에_주문서_숫자가_눈에_보이지_않는다()
        {
            var store = new MemorySaveStore();
            new SaveSystem(store, new FakeClock()).Save(Played());

            string raw = store.Read();
            Assert.That(raw, Does.StartWith(SaveCodec.Prefix));
            Assert.That(raw, Does.Not.Contain("987654321"));
            Assert.That(raw, Does.Not.Contain("scrolls"));
            Assert.That(raw, Does.Not.Contain("대장장이"));
        }

        [Test]
        public void 손댄_세이브는_거절하고_새로_시작한다()
        {
            var store = new MemorySaveStore();
            var clock = new FakeClock();
            new SaveSystem(store, clock).Save(Played());

            // 본문 한 글자만 바꾼다
            string raw = store.Read();
            char[] chars = raw.ToCharArray();
            int at = raw.Length - 6;
            chars[at] = chars[at] == 'A' ? 'B' : 'A';
            store.Corrupt(new string(chars));

            var result = new SaveSystem(store, clock).Load();

            Assert.That(result.Status, Is.EqualTo(LoadStatus.Corrupt));
            Assert.That(result.State.scrolls, Is.Zero);
        }

        [Test]
        public void 아무_문자열이나_넣어도_앱이_안_죽는다()
        {
            foreach (string junk in new[] { "", "그냥 글자", "SW1.", "SW1.!!!!", "{\"scrolls\":999}" })
            {
                var store = new MemorySaveStore();
                store.Corrupt(junk);
                var result = new SaveSystem(store, new FakeClock()).Load();
                Assert.That(result.State, Is.Not.Null, $"입력: \"{junk}\"");
            }
        }

        [Test]
        public void 코덱은_왕복하고_다른_내용은_다른_결과를_낸다()
        {
            const string plain = "{\"scrolls\":42}";
            string a = SaveCodec.Encode(plain);
            string b = SaveCodec.Encode(plain);

            Assert.That(a, Is.Not.EqualTo(b), "IV 가 매번 달라야 같은 세이브도 다르게 보인다");
            Assert.That(SaveCodec.TryDecode(a, out string back), Is.True);
            Assert.That(back, Is.EqualTo(plain));
        }

        [Test]
        public void 미래에서_온_세이브는_안_읽는다()
        {
            var store = new MemorySaveStore();
            string json = JsonUtility.ToJson(new SaveData
            {
                version = SaveSystem.CurrentVersion + 1,
                savedAtUnix = 1_700_000_000,
                player = Played(),
            });
            store.Corrupt(SaveCodec.Encode(json));

            Assert.That(new SaveSystem(store, new FakeClock()).Load().Status,
                Is.EqualTo(LoadStatus.Corrupt));
        }

        // ---------- 오프라인 경과 시간 ----------

        [Test]
        public void 꺼져_있던_시간이_경과_시간으로_돌아온다()
        {
            var store = new MemorySaveStore();
            var clock = new FakeClock(1_700_000_000);

            new SaveSystem(store, clock).Save(Played());
            clock.Advance(3600); // 1시간

            Assert.That(new SaveSystem(store, clock).Load().OfflineSeconds, Is.EqualTo(3600));
        }

        [Test]
        public void 기기_시간을_되돌리면_경과_시간이_0이다()
        {
            var store = new MemorySaveStore();
            var clock = new FakeClock(1_700_000_000);

            new SaveSystem(store, clock).Save(Played());
            clock.Advance(-99_999); // 시계를 뒤로

            Assert.That(new SaveSystem(store, clock).Load().OfflineSeconds, Is.Zero);
        }

        [Test]
        public void 오래_꺼둬도_보상은_상한까지만_들어온다()
        {
            var store = new MemorySaveStore();
            var clock = new FakeClock(1_700_000_000);
            var state = new PlayerState();

            new SaveSystem(store, clock).Save(state);
            clock.Advance(60L * 60 * 24 * 30); // 30일

            var loaded = new SaveSystem(store, clock).Load();
            long gained = ScrollIncome.GrantOffline(loaded.State, loaded.OfflineSeconds);

            var stage = GameTables.Stage.ByNumber(1);
            long cap = stage.OffScroll * (long)(GameTables.Base.OffMaxSeconds / stage.OffDelay);

            Assert.That(gained, Is.EqualTo(cap));
            Assert.That(loaded.State.scrolls, Is.EqualTo(cap));
        }

        // ---------- 앱을 죽였다 켜는 흐름 ----------

        [Test]
        public void 앱을_죽였다_켜도_이어서_돌아간다()
        {
            var store = new MemorySaveStore();
            var clock = new FakeClock(1_700_000_000);
            var rng = new SystemRandomSource(seed: 42);

            // 1회차 — 조금 놀고 일시정지에서 저장
            var first = new SaveSystem(store, clock);
            var state = first.Load().State;
            var income = new ScrollIncome();
            for (int i = 0; i < 500; i++) income.Touch(state);
            while (EnchantService.CanAfford(state, StatType.Attack))
                EnchantService.Try(state, StatType.Attack, rng);

            var battle = Run.Challenge(state, rng);
            while (battle.State == BattleState.Fighting) battle.Tick(1.0 / 60);
            Run.Finish(state, battle);

            int levelBefore = state.Level(StatType.Attack);
            long scrollsBefore = state.scrolls;
            int stageBefore = state.bestStage;
            first.Save(state); // OnApplicationPause(true)

            // 2회차 — 앱을 죽였다 30분 뒤에 켠다
            clock.Advance(1800);
            var second = new SaveSystem(store, clock);
            var result = second.Load();

            Assert.That(result.Status, Is.EqualTo(LoadStatus.Loaded));
            Assert.That(result.State.Level(StatType.Attack), Is.EqualTo(levelBefore));
            Assert.That(result.State.bestStage, Is.EqualTo(stageBefore));

            long offline = ScrollIncome.GrantOffline(result.State, result.OfflineSeconds);
            Assert.That(offline, Is.GreaterThan(0), "30분치 방치 보상이 들어와야 한다");
            Assert.That(result.State.scrolls, Is.EqualTo(scrollsBefore + offline));

            // 이어서 계속 굴러간다
            Assert.That(Run.CanChallenge(result.State), Is.True);
            var next = Run.Challenge(result.State, rng);
            while (next.State == BattleState.Fighting) next.Tick(1.0 / 60);
            Assert.That(next.State, Is.EqualTo(BattleState.Cleared));
        }

        [Test]
        public void 세이브를_지우면_처음으로_돌아간다()
        {
            var store = new MemorySaveStore();
            var system = new SaveSystem(store, new FakeClock());

            system.Save(Played());
            system.Delete();

            Assert.That(system.Load().Status, Is.EqualTo(LoadStatus.Fresh));
        }
    }
}

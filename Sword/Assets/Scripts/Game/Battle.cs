using System;
using System.Collections.Generic;
using Sword.Data;

namespace Sword.Game
{
    public enum BattleState
    {
        /// <summary>싸우는 중.</summary>
        Fighting,
        /// <summary>보스까지 잡았다.</summary>
        Cleared,
        /// <summary>제한 시간을 넘겼다.</summary>
        Failed,
    }

    /// <summary>한 프레임에 무슨 일이 있었는지. 연출이 여기만 보면 된다.</summary>
    public readonly struct BattleTick
    {
        public readonly int Attacks;        // 이번 프레임의 타격 횟수
        public readonly double Damage;      // 합계 피해
        public readonly bool Crit;          // 한 번이라도 치명타가 났는가
        public readonly int Kills;          // 이번 프레임에 죽은 몬스터 수
        public readonly BattleState State;

        public BattleTick(int attacks, double damage, bool crit, int kills, BattleState state)
        {
            Attacks = attacks;
            Damage = damage;
            Crit = crit;
            Kills = kills;
            State = state;
        }
    }

    /// <summary>
    /// 스테이지 도전 한 번(D단계).
    ///
    /// 규칙 (docs/decisions.md 「몬스터 등장 규칙」)
    ///  - <c>Monster_01_Id</c> … <c>05_Id</c> 를 <b>한 번에 한 마리씩</b> 순차 등장. Id 가 0이면 없음
    ///  - 일반 몬스터를 전부 잡은 뒤 <b>보스 1마리</b>
    ///  - 1마리씩 나오므로 오버킬 이월은 없다. 남은 피해는 버린다
    ///  - 제한 시간은 <c>Stage.csv</c> 의 <c>Limit</c>
    ///
    /// <b>공격은 프레임당 1회로 묶지 않는다.</b> 누적 시간에서 간격을 빼는 while 루프라
    /// 공격 속도가 프레임률에 걸리지 않는다. 연출은 <see cref="BattleTick.Attacks"/> 와
    /// 분리해 프레임당 1회만 재생할 것.
    /// </summary>
    public sealed class Battle
    {
        /// <summary>한 프레임에 허용할 최대 타격. 멈췄다 돌아온 프레임이 스테이지를 통째로 밀어버리는 것을 막는다.</summary>
        public const int MaxAttacksPerTick = 128;

        readonly PlayerState _player;
        readonly IRandomSource _random;
        readonly List<StageSlot> _queue = new List<StageSlot>();

        int _slot;              // _queue 안에서 지금 싸우는 칸
        double _accum;          // 다음 공격까지 쌓인 시간
        double _hp;             // 현재 몬스터 남은 체력

        public int StageNumber { get; }
        public StageRow Stage { get; }
        public BattleState State { get; private set; }

        /// <summary>전투 시작 후 흐른 시간(초).</summary>
        public double Elapsed { get; private set; }

        /// <summary>남은 제한 시간(초). 0 아래로는 안 내려간다.</summary>
        public double TimeLeft
        {
            get
            {
                double left = Stage.Limit - Elapsed;
                return left < 0 ? 0 : left;
            }
        }

        /// <summary>지금 상대하는 몬스터. 전투가 끝났으면 null.</summary>
        public MonsterRow CurrentMonster { get; private set; }

        public double CurrentHp => _hp;
        public double CurrentMaxHp { get; private set; }
        public double CurrentDef { get; private set; }

        /// <summary>지금 나온 것이 보스인가.</summary>
        public bool IsBossPhase => CurrentMonster != null && _slot == _queue.Count - 1 && HasBoss;

        /// <summary>이 스테이지에 보스 슬롯이 있는가.</summary>
        public bool HasBoss { get; }

        /// <summary>잡은 몬스터 수.</summary>
        public int Killed { get; private set; }

        /// <summary>이 스테이지에 나오는 총 몬스터 수(보스 포함).</summary>
        public int TotalMonsters => _queue.Count;

        /// <summary>
        /// 지금 나와 있는 몬스터의 스테이지 슬롯. 체력·방어 <b>배율</b>이 여기 들어 있다.
        ///
        /// <see cref="CurrentMaxHp"/> 는 배율을 이미 곱한 결과라 「기준값 × 배율」을 되짚을 수 없다.
        /// 전투 로그가 그 계산 근거를 찍으려고 연 것이고, 밸런싱 시뮬레이션도 같은 것이 필요하다.
        /// 들고 있던 값을 그대로 내줄 뿐 전투에는 아무 영향이 없다.
        /// </summary>
        public StageSlot CurrentSlot => _slot < _queue.Count ? _queue[_slot] : default;

        /// <summary>지금 도전할 스테이지로 전투를 연다.</summary>
        public static Battle Start(PlayerState player, IRandomSource random) =>
            new Battle(player, Progress.ChallengeStage(player), random);

        public Battle(PlayerState player, int stageNumber, IRandomSource random)
            : this(player, stageNumber, GameTables.Stage.ByNumber(stageNumber), random) { }

        /// <summary>스테이지 행을 직접 넘기는 생성자. 테스트와 밸런싱 시뮬레이션이 쓴다.</summary>
        public Battle(PlayerState player, int stageNumber, StageRow stage, IRandomSource random)
        {
            _player = player ?? throw new ArgumentNullException(nameof(player));
            _random = random ?? throw new ArgumentNullException(nameof(random));
            Stage = stage ?? throw new ArgumentNullException(nameof(stage));
            StageNumber = stageNumber;

            foreach (var slot in stage.Normals)
                if (slot.Exists) _queue.Add(slot);

            HasBoss = stage.Boss.Exists;
            if (HasBoss) _queue.Add(stage.Boss);

            if (_queue.Count == 0)
                throw new CsvException(
                    $"Stage.csv Index {stage.Index} 에 몬스터가 한 마리도 없다");

            State = BattleState.Fighting;
            _slot = 0;
            Spawn();
        }

        /// <summary>시간을 흘려보낸다. 전투가 끝났으면 아무 일도 하지 않는다.</summary>
        public BattleTick Tick(double deltaTime)
        {
            if (State != BattleState.Fighting || deltaTime <= 0)
                return new BattleTick(0, 0, false, 0, State);

            // 제한 시간을 넘긴 프레임은 넘긴 만큼만 싸운다. 시간이 지난 뒤의 타격은 인정하지 않는다.
            double room = Stage.Limit - Elapsed;
            bool timeUp = deltaTime >= room;
            double step = timeUp ? room : deltaTime;

            var stats = CombatStats.From(_player);
            double interval = stats.AttackInterval;

            _accum += step;
            Elapsed += step;

            int attacks = 0;
            int kills = 0;
            double damage = 0;
            bool crit = false;

            while (_accum >= interval && attacks < MaxAttacksPerTick && State == BattleState.Fighting)
            {
                _accum -= interval;
                attacks++;

                double hit = Formula.BaseDamage(stats.Attack, CurrentDef);
                if (Formula.Hits(_random.Next(Formula.Myriad), stats.CriRate))
                {
                    hit *= 1.0 + Formula.ToRatio(stats.CriDamage);
                    crit = true;
                }

                damage += hit;
                _hp -= hit;

                if (_hp > 0) continue;

                // 1마리씩 나오므로 남는 피해는 버린다 (오버킬 이월 없음).
                kills++;
                Killed++;
                _slot++;
                if (_slot >= _queue.Count)
                {
                    State = BattleState.Cleared;
                    CurrentMonster = null;
                    break;
                }
                Spawn();
            }

            if (attacks >= MaxAttacksPerTick) _accum = 0; // 밀린 몫은 버린다

            if (State == BattleState.Fighting && timeUp)
            {
                Elapsed = Stage.Limit;
                State = BattleState.Failed;
            }

            return new BattleTick(attacks, damage, crit, kills, State);
        }

        void Spawn()
        {
            var slot = _queue[_slot];
            CurrentMonster = GameTables.Monster.Get(slot.MonsterId);
            CurrentMaxHp = Formula.MonsterHp(CurrentMonster, slot);
            CurrentDef = Formula.MonsterDef(CurrentMonster, slot);
            _hp = CurrentMaxHp;

            // 체력 배율이 0에 가까우면 첫 타에 죽는다. 지금 CSV 가 그렇다(밸런싱 대상).
            if (_hp <= 0) _hp = 0.0001;
        }

        /// <summary>
        /// 이 스테이지의 몬스터 총 체력. 기댓값 클리어 시간을 볼 때 쓴다.
        /// </summary>
        public double TotalHp()
        {
            double sum = 0;
            foreach (var slot in _queue)
                sum += Formula.MonsterHp(GameTables.Monster.Get(slot.MonsterId), slot);
            return sum;
        }
    }
}

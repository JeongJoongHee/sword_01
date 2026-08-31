using System.Diagnostics;
using Sword.Data;
using Sword.Game;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace Sword.Ui
{
    /// <summary>
    /// 전투를 에디터 콘솔에 받아 적는다. <b>밸런싱용이고 에디터에서만 돈다.</b>
    ///
    /// 모든 메서드가 <see cref="ConditionalAttribute"/>(UNITY_EDITOR) 라서
    /// 빌드에서는 <b>호출 자체가 사라진다</b> — 문자열을 만드는 비용조차 안 든다.
    ///
    /// 켜고 끄는 것은 <c>검 키우기</c> 메뉴다(<c>BattleLogMenu</c>).
    /// <list type="bullet">
    /// <item><see cref="Enabled"/> — 전체 on/off. 기본 켜짐</item>
    /// <item><see cref="Verbose"/> — 타격 한 대마다 한 줄. 기본 꺼짐.
    ///       공속 상한이 5회/초라 한 스테이지에 최대 150줄이 나온다</item>
    /// </list>
    ///
    /// <b>전투 로직에는 손대지 않는다.</b> 여기 오는 값은 전부 <c>Battle</c> 이 이미
    /// 밖으로 내주던 것이다 — 「결과는 값으로 돌려준다」는 규약을 그대로 따른다.
    /// </summary>
    public static class BattleLog
    {
        const string Tag = "[전투]";

        public static bool Enabled = true;
        public static bool Verbose;

        // 몬스터 한 마리가 사는 동안 쌓는 것. 요약 한 줄을 찍으려고 들고 있다.
        static int _hits;
        static int _crits;
        static double _dealt;
        static double _spawnedAt;
        static int _stageHits;
        static int _warnedRate;   // 같은 배율 경고를 스테이지마다 한 번만 찍으려고 기억한다

        [Conditional("UNITY_EDITOR")]
        public static void StageStart(Battle battle, PlayerState player)
        {
            if (!Enabled) return;

            var stats = CombatStats.From(player);
            double totalHp = battle.TotalHp();
            double dps = stats.ExpectedDps(battle.CurrentDef);
            double need = dps > 0 ? totalHp / dps : double.PositiveInfinity;
            bool ok = need <= battle.Stage.Limit;

            _stageHits = 0;
            _warnedRate = 0;

            Debug.Log(
                $"{Tag} ━━━ {battle.StageNumber} 스테이지 도전 ━━━━━━━━━━━━━━━━━\n" +
                $"{Tag} 검   공격력 {N(stats.Attack)} · 치확 {Pct(stats.CriRate)} · " +
                $"치피 {Pct(stats.CriDamage)} · 공속 {stats.AttacksPerSecond:0.00}회/초\n" +
                $"{Tag} 예상  기대 DPS {N(dps)} · 총 체력 {N(totalHp)} · " +
                $"{Time(need)} 소요 / 제한 {battle.Stage.Limit:0.0}초  " +
                (ok ? "✔ 깰 수 있다" : "✘ 시간 안에 못 깬다") + "\n" +
                $"{Tag} 몬스터 {battle.TotalMonsters}마리" +
                (battle.HasBoss ? " (일반 " + (battle.TotalMonsters - 1) + " + 보스 1)" : ""));
        }

        /// <summary>몬스터가 나왔다. 실 체력·방어력과 그 계산 근거를 같이 찍는다.</summary>
        [Conditional("UNITY_EDITOR")]
        public static void Appear(Battle battle)
        {
            if (!Enabled) return;

            var monster = battle.CurrentMonster;
            if (monster == null) return;

            var slot = battle.CurrentSlot;
            bool boss = battle.IsBossPhase;
            int nth = battle.Killed + 1;

            _hits = _crits = 0;
            _dealt = 0;
            _spawnedAt = battle.Elapsed;

            Debug.Log(
                $"{Tag} 등장 {(boss ? "★보스" : Circled(nth))} {monster.Name} ({monster.Index})\n" +
                $"{Tag}      HP {N(battle.CurrentMaxHp)} = {monster.Hp} × {slot.HpRate} ÷ 10000" +
                $"     방어 {N(battle.CurrentDef)} = {monster.Def} × {slot.DefRate} ÷ 10000" +
                Warn(slot));
        }

        /// <summary>
        /// 한 프레임의 타격. <see cref="Verbose"/> 가 꺼져 있으면 세기만 하고 안 찍는다.
        /// 한 프레임에 여러 대일 수 있어서 <paramref name="attacks"/> 를 같이 받는다.
        /// </summary>
        [Conditional("UNITY_EDITOR")]
        public static void Hit(int attacks, double damage, bool crit, double hpBefore, double hpAfter)
        {
            if (!Enabled) return;

            _hits += attacks;
            _stageHits += attacks;
            _dealt += damage;
            if (crit) _crits++;

            if (!Verbose) return;

            string many = attacks > 1 ? $"{attacks}대 " : "";
            string mark = crit ? " ⚡" : "";
            Debug.Log($"{Tag}   타격 {many}−{N(damage)}{mark}  " +
                      $"HP {N(hpBefore)} → {N(hpAfter < 0 ? 0 : hpAfter)}");
        }

        /// <summary>몬스터 한 마리가 죽었다. 기본 모드에서는 이 줄이 타격 요약을 겸한다.</summary>
        /// <param name="kills">
        /// 이번 프레임에 죽은 수. 공속이 높으면 한 프레임에 여러 마리가 죽을 수 있다 —
        /// 그때는 마리별로 나눠 찍을 수 없으므로 묶어서 알린다.
        /// </param>
        [Conditional("UNITY_EDITOR")]
        public static void Killed(Battle battle, string name, int kills = 1)
        {
            if (!Enabled) return;

            double took = battle.Elapsed - _spawnedAt;
            string crit = _crits > 0 ? $" · ⚡{_crits}" : "";
            string each = _hits > 0 ? $" (한 대 {N(_dealt / _hits)})" : "";
            string many = kills > 1 ? $" 외 {kills - 1}마리 (한 프레임에 {kills}마리)" : "";

            Debug.Log($"{Tag}   처치  {name}{many} · {_hits}대 · 총 피해 {N(_dealt)}{each}{crit} · {Time(took)}");
        }

        [Conditional("UNITY_EDITOR")]
        public static void Finish(Battle battle, RunOutcome outcome)
        {
            if (!Enabled) return;

            string verdict = outcome.Result == ChallengeResult.Cleared
                ? "클리어"
                : $"실패 · 누적 {outcome.FailCount} / {Run.BreakFailCount}";

            Debug.Log($"{Tag} ━━━ {outcome.StageNumber} 스테이지 {verdict} · " +
                      $"{Time(battle.Elapsed)} / 제한 {battle.Stage.Limit:0.0}초 · " +
                      $"타격 {_stageHits}회 ━━━" +
                      (outcome.SwordBroken ? "\n" + Tag + " 검이 부서졌다 · 점수 " + outcome.Score : ""));
        }

        // ── 표시 ──

        /// <summary>
        /// 배율이 등배(10000)가 아니면 짚어 준다. 지금 밸런싱 1순위가 이것이다.
        /// <b>스테이지마다 한 번만</b> 찍는다 — 한 스테이지의 몬스터가 대개 같은 배율이라
        /// 마리마다 찍으면 같은 줄이 세 번 반복된다.
        /// </summary>
        static string Warn(StageSlot slot)
        {
            if (slot.HpRate == Formula.Myriad) return "";
            if (slot.HpRate == _warnedRate) return "";
            _warnedRate = slot.HpRate;
            return $"\n{Tag}      ⚠ 체력 배율 {slot.HpRate} 은 등배(10000)가 아니다 — " +
                   $"기준값의 {slot.HpRate / 100.0:0.##}% 로 줄어든다";
        }

        /// <summary>큰 수는 축약하고 작은 수는 소수점까지 보여 준다. 밸런싱은 0.0001도 봐야 한다.</summary>
        static string N(double v)
        {
            if (v >= 1000) return NumberFormat.Abbrev(v);
            if (v == 0) return "0";
            if (v >= 1) return v.ToString("0.##");
            return v.ToString("0.####");
        }

        static string Pct(long myriad) => NumberFormat.Percent(myriad);
        static string Time(double s) =>
            double.IsInfinity(s) ? "∞" : s.ToString("0.00") + "초";

        static string Circled(int n) =>
            n >= 1 && n <= 9 ? ((char)('①' + n - 1)).ToString() : n + ".";
    }
}

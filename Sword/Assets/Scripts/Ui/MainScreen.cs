using System;
using System.Collections.Generic;
using Sword.Data;
using Sword.Game;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Sword.Ui
{
    /// <summary>
    /// 메인 화면(C단계). 배치는 <c>검키우기_웹판.html</c> 시안 그대로다 —
    /// 상단은 배경이 비치는 유리 칩, 하단 패널은 화면의 5분의 1, 검이 한가운데.
    ///
    /// <b>여기는 규칙을 만들지 않는다.</b> 강화 판정·주문서 획득·전투·검 파괴는 전부
    /// <c>Sword.Game</c> 이 이미 하고 EditMode 테스트 106개가 잠가 뒀다.
    /// 이 클래스가 하는 일은 세 가지뿐이다 —
    /// 입력을 서비스에 넘기고, 돌아온 결과값을 그리고, 연출을 얹는다.
    ///
    /// 참조는 <c>MainSceneBuilder</c> 가 채운다. 씬을 손으로 고치지 않고 스크립트로 짓는 이유는
    /// <c>.unity</c> 가 git 병합이 안 되기 때문이다 (CLAUDE.md 「에디터 없이 Unity 돌리기」).
    /// </summary>
    public sealed class MainScreen : MonoBehaviour
    {
        /// <summary>스탯 한 줄에 붙는 것들. 4줄이 같은 모양이다.</summary>
        [Serializable]
        public sealed class StatRow
        {
            public Image icon;
            public TMP_Text nameText;
            public TMP_Text levelText;
            public TMP_Text valueText;
            public HoldButton button;
            public Image buttonFrame;
            public TMP_Text costText;
        }

        // ── 무대 ──
        public RectTransform stageRoot;      // 흔들림을 먹는 곳
        public Image background;
        public PointerRelay backgroundTap;
        public Image swordGlow;
        public Image swordImage;
        public RectTransform swordPivot;
        public Image monsterImage;
        public RectTransform monsterPivot;
        public RectTransform effectLayer;
        public RectTransform slash;
        public Image critRing;

        // ── 상단 ──
        public TMP_Text scrollText;
        public TMP_Text bestText;
        public TMP_Text failText;
        public TMP_Text stageTagText;
        public TMP_Text swordNameText;
        public Button adDownButton;
        public Button adX2Button;
        public TMP_Text adDownValue;
        public TMP_Text adX2Value;

        // ── 전투 ──
        public GameObject combatGroup;
        public TMP_Text monsterNameText;
        public TMP_Text monsterCountText;
        public TMP_Text timerText;
        public TMP_Text hpText;
        public Image hpFill;

        // ── 하단 ──
        public StatRow[] statRows = new StatRow[Stat.Count];
        public Button challengeButton;
        public Image challengeFrame;
        public TMP_Text challengeLabel;

        // ── 팝업 · 토스트 ──
        public GameObject dialog;
        public TMP_Text dialogBody;
        public TMP_Text dialogScore;
        public Button dialogCancel;
        public Button dialogRegister;
        public GameObject toast;
        public TMP_Text toastText;

        // ── 연출 템플릿 (비활성 원본을 복제해 쓴다) ──
        public RectTransform rippleTemplate;
        public RectTransform damageTemplate;

        // ── 색 ── 웹판과 같은 값이다
        public Color frameGold = new Color(0.851f, 0.643f, 0.255f);
        public Color frameEmber = new Color(0.886f, 0.384f, 0.165f);
        public Color frameGhost = new Color(0.27f, 0.22f, 0.20f);

        // ── 안쪽 상태 ──
        SaveSystem _save;
        PlayerState _state;
        ScrollIncome _income;
        IRandomSource _random;
        Battle _battle;
        readonly HoldRepeater[] _holds = new HoldRepeater[Stat.Count];

        float _buffDown, _buffScroll;
        string _loadedBg, _loadedSword, _loadedMonster;
        float _dyingLeft;                 // 죽음 연출이 도는 동안 전투를 멈춰 세운다
        bool _endAfterDying;
        float _toastLeft, _shakeLeft, _swingLeft;
        readonly List<Fading> _fading = new List<Fading>();

        /// <summary>광고 버프 지속 시간(초). 기획서 §6 — «각 3분(기본값, 조정 가능)».</summary>
        public const float BuffSeconds = 180f;

        /// <summary>죽음 연출 길이. 웹판과 같은 0.34초.</summary>
        public const float DeathSeconds = 0.34f;

        struct Fading
        {
            public RectTransform Rect;
            public CanvasGroup Group;
            public float Left, Total;
            public Vector2 From, To;
            public float ScaleFrom, ScaleTo;
        }

        // ────────────────────────────────────────────────── 수명

        void Awake()
        {
            GameTables.EnsureLoaded();

            _save = new SaveSystem();
            var load = _save.Load();
            _state = load.State;
            _random = new SystemRandomSource();
            _income = new ScrollIncome();
            for (int i = 0; i < _holds.Length; i++) _holds[i] = new HoldRepeater();

            long offline = ScrollIncome.GrantOffline(_state, load.OfflineSeconds);

            WireEvents();
            BuildStatRows();
            RenderAll();

            if (load.Status != LoadStatus.Fresh && offline > 0)
                Toast($"돌아오신 것을 환영합니다 — 주문서 {NumberFormat.Abbrev(offline)}장");
        }

        void WireEvents()
        {
            if (backgroundTap != null) backgroundTap.Pressed += OnBackgroundTap;

            for (int i = 0; i < statRows.Length; i++)
            {
                int stat = i;                        // 클로저가 마지막 값만 잡지 않게 복사한다
                var row = statRows[i];
                if (row?.button == null) continue;
                row.button.Down += () => OnEnchantDown(stat);
                row.button.Up += () => OnEnchantUp(stat);
            }

            challengeButton?.onClick.AddListener(OnChallenge);
            adDownButton?.onClick.AddListener(() => WatchAd(down: true));
            adX2Button?.onClick.AddListener(() => WatchAd(down: false));
            dialogCancel?.onClick.AddListener(CloseDialog);
            dialogRegister?.onClick.AddListener(CloseDialog);
        }

        void BuildStatRows()
        {
            for (int i = 0; i < statRows.Length; i++)
            {
                var stat = (StatType)i;
                var row = statRows[i];
                if (row == null) continue;
                if (row.icon != null) row.icon.sprite = SpriteBank.Ui(UiSprites.ForStat(stat));
                if (row.nameText != null) row.nameText.text = Stat.Korean(stat);
            }
        }

        /// <summary>
        /// 안드로이드는 <c>OnApplicationQuit</c> 없이 죽는 일이 흔하다.
        /// 실질적인 메인 세이브 지점은 여기다 (기획서 §7.2).
        /// </summary>
        void OnApplicationPause(bool paused)
        {
            if (paused) _save?.Save(_state);
        }

        void OnApplicationQuit() => _save?.Save(_state);

        /// <summary>
        /// 지금까지의 플레이를 통째로 지우고 첫 실행 상태로 되돌린다. <b>개발용 치트다.</b>
        /// 에디터 메뉴 <c>검 키우기 / 플레이 초기화</c> 가 부른다.
        ///
        /// 세이브 파일만 지워서는 안 된다 — 돌고 있는 화면이 <see cref="PlayerState"/> 를
        /// 메모리에 들고 있어서, 파일을 지워도 화면은 그대로고 다음 저장에 옛 값이 다시 쓰인다.
        /// 그래서 파일과 메모리를 <b>같이</b> 되돌린다.
        ///
        /// 검 파괴 때의 초기화(<see cref="Run.Finish"/>)와는 다르다 —
        /// 그쪽은 아이디와 <c>runCount</c> 를 남기지만 여기는 전부 지운다.
        /// </summary>
        public void RestartFromScratch()
        {
            _save?.Delete();
            _state = new PlayerState();

            _battle = null;
            _dyingLeft = 0;
            _endAfterDying = false;
            _buffDown = _buffScroll = 0;
            _income?.ResetIdle();
            foreach (var hold in _holds) hold?.Release();

            // 돌고 있던 연출을 걷어낸다. 남겨 두면 초기화한 화면 위에 옛 숫자가 떠 있다.
            foreach (var fading in _fading)
                if (fading.Rect != null) Destroy(fading.Rect.gameObject);
            _fading.Clear();
            _toastLeft = _shakeLeft = _swingLeft = 0;
            if (stageRoot != null) stageRoot.anchoredPosition = Vector2.zero;

            if (combatGroup != null) combatGroup.SetActive(false);
            if (monsterImage != null) { monsterImage.enabled = false; monsterImage.color = Color.white; }
            if (monsterPivot != null) monsterPivot.localScale = Vector3.one;
            if (swordImage != null) swordImage.enabled = true;
            if (swordGlow != null) swordGlow.enabled = true;
            if (dialog != null) dialog.SetActive(false);
            if (toast != null) toast.SetActive(false);

            RenderAll();
            Toast("플레이를 초기화했다");
        }

        // ────────────────────────────────────────────────── 루프

        void Update()
        {
            float dt = Time.deltaTime;

            TickHold(dt);
            TickIdle(dt);
            TickBuffs(dt);
            TickBattle(dt);
            TickEffects(dt);
        }

        void TickHold(float dt)
        {
            for (int i = 0; i < _holds.Length; i++)
            {
                if (statRows[i]?.button == null || !statRows[i].button.IsDown) continue;
                int times = _holds[i].Tick(dt);
                for (int n = 0; n < times; n++)
                {
                    if (!TryEnchant((StatType)i, quiet: true)) break;
                }
                if (times > 0) RenderStats();
            }
        }

        void TickIdle(float dt)
        {
            if (_battle != null) return;
            long got = _income.Tick(_state, dt, ScrollModifiers());
            if (got > 0) RenderScrollBound();
        }

        void TickBuffs(float dt)
        {
            bool changed = false;
            if (_buffDown > 0) { _buffDown = Mathf.Max(0, _buffDown - dt); changed = true; }
            if (_buffScroll > 0) { _buffScroll = Mathf.Max(0, _buffScroll - dt); changed = true; }
            if (changed) RenderBuffs();
        }

        void TickBattle(float dt)
        {
            if (_battle == null) return;

            // 죽음 연출 중에는 전투를 세워 둔다. 안 세우면 연출이 끝나기 전에 다음 몬스터로 넘어간다.
            if (_dyingLeft > 0)
            {
                _dyingLeft -= dt;
                if (_dyingLeft > 0) return;

                if (_endAfterDying) { _endAfterDying = false; EndBattle(); }
                else { DrawMonster(); RenderCombat(); }
                return;
            }

            int slotBefore = _battle.Killed;

            // 로그가 「맞기 전 체력」과 「죽은 놈의 이름」을 찍으려면 때리기 전에 집어 둬야 한다.
            double hpBefore = _battle.CurrentHp;
            string dying = _battle.CurrentMonster?.Name;

            var tick = _battle.Tick(dt);

            if (tick.Attacks > 0)
                BattleLog.Hit(tick.Attacks, tick.Damage, tick.Crit,
                              hpBefore, tick.Kills > 0 ? 0 : _battle.CurrentHp);
            if (tick.Kills > 0) BattleLog.Killed(_battle, dying, tick.Kills);

            if (tick.Attacks > 0 && tick.Kills == 0)
            {
                // 연출은 실제 타격 횟수와 분리한다 — 한 프레임에 여러 대여도 한 번만 (CLAUDE.md)
                PopDamage(tick.Damage, tick.Crit);
                if (tick.Crit) CritBurst();
                else HitShake();
            }

            if (tick.Kills > 0)
            {
                PlayDeath();
                _dyingLeft = DeathSeconds;
                _endAfterDying = _battle.State != BattleState.Fighting;
                return;
            }

            if (_battle.State != BattleState.Fighting) { EndBattle(); return; }
            if (_battle.Killed != slotBefore) DrawMonster();
            RenderCombat();
        }

        // ────────────────────────────────────────────────── 입력

        void OnBackgroundTap(Vector2 screenPoint)
        {
            if (_battle != null) return;

            long got = _income.Touch(_state, ScrollModifiers());
            RenderScrollBound();

            var at = ToLocal(screenPoint);
            Ripple(at);
            FloatText("+" + NumberFormat.Abbrev(got), at, Color.white, 26f);
            _swingLeft = 0.26f;
        }

        void OnEnchantDown(int stat)
        {
            _holds[stat].Press();
            TryEnchant((StatType)stat, quiet: false);
        }

        void OnEnchantUp(int stat) => _holds[stat].Release();

        /// <summary>강화 한 번. 계속 굴려도 되는지를 돌려준다(주문서가 마르면 false).</summary>
        bool TryEnchant(StatType stat, bool quiet)
        {
            if (_battle != null) return false;

            var result = EnchantService.Try(_state, stat, _random, EnchantModifiers());

            switch (result.Outcome)
            {
                case EnchantOutcome.NotEnoughScrolls:
                    if (!quiet) Toast("주문서가 모자란다");
                    return false;
                case EnchantOutcome.MaxLevel:
                    if (!quiet) Toast("이미 최대 강화다");
                    return false;
            }

            if (!quiet) RenderStats();
            RenderScrollBound();
            RenderSword();
            return true;
        }

        void OnChallenge()
        {
            if (_battle != null) return;
            if (!Run.CanChallenge(_state)) { Toast("마지막 스테이지까지 깼다"); return; }

            _battle = Run.Challenge(_state, _random);
            BattleLog.StageStart(_battle, _state);
            _income.ResetIdle();
            _dyingLeft = 0;
            _endAfterDying = false;

            combatGroup?.SetActive(true);
            if (swordImage != null) swordImage.enabled = false;
            if (swordGlow != null) swordGlow.enabled = false;

            DrawMonster();
            RenderAll();
        }

        void EndBattle()
        {
            var outcome = Run.Finish(_state, _battle);
            BattleLog.Finish(_battle, outcome);   // _battle 을 비우기 전에 찍는다
            _battle = null;
            _dyingLeft = 0;

            combatGroup?.SetActive(false);
            if (monsterImage != null) monsterImage.enabled = false;
            if (swordImage != null) swordImage.enabled = true;
            if (swordGlow != null) swordGlow.enabled = true;
            if (monsterPivot != null) monsterPivot.localScale = Vector3.one;

            _save.Save(_state);

            if (outcome.SwordBroken) ShowBroken(outcome.Score);
            else Toast(outcome.Result == ChallengeResult.Cleared
                ? $"{outcome.StageNumber}스테이지 클리어"
                : $"{outcome.StageNumber}스테이지 실패 — 누적 {outcome.FailCount} / {Run.BreakFailCount}");

            RenderAll();
        }

        void WatchAd(bool down)
        {
            // G단계에서 Unity Ads 로 갈아 끼운다. 지금은 «시청했다» 를 그대로 준다.
            if (down) { _buffDown = BuffSeconds; Toast("광고 시청 — 하락률 −5%p, 3분"); }
            else { _buffScroll = BuffSeconds; Toast("광고 시청 — 주문서 ×2, 3분"); }
            RenderBuffs();
        }

        EnchantModifiers EnchantModifiers() =>
            _buffDown > 0 ? Game.EnchantModifiers.Ad : Game.EnchantModifiers.None;

        ScrollModifiers ScrollModifiers() =>
            _buffScroll > 0 ? Game.ScrollModifiers.Ad : Game.ScrollModifiers.None;

        // ────────────────────────────────────────────────── 그리기

        void RenderAll()
        {
            RenderScrollBound();
            RenderStats();
            RenderSword();
            RenderStage();
            RenderBuffs();
            if (_battle != null) RenderCombat();
        }

        /// <summary>
        /// 주문서에 걸린 것만 다시 그린다. 배경 터치와 방치 획득이 이걸 부른다.
        ///
        /// ⚠ 웹판에서 <b>이걸 빠뜨려</b> «광고를 눌러야 강화가 된다»는 결함이 났다
        /// (docs/decisions.md §8). 주문서가 늘면 강화 버튼의 잠금이 그 자리에서 풀려야 한다.
        /// 통째로 다시 그리지 않는 이유는 길게 누르기 때 매 프레임 도는 자리라서다.
        /// </summary>
        void RenderScrollBound()
        {
            if (scrollText != null) scrollText.text = NumberFormat.Abbrev(_state.scrolls);

            for (int i = 0; i < statRows.Length; i++)
            {
                var row = statRows[i];
                if (row?.button == null) continue;

                int level = _state.statLevel[i];
                bool max = !GameTables.Enchant.CanEnchant(level);
                long need = max ? 0 : GameTables.Enchant.Step((StatType)i, level).NeedCnt;
                bool usable = _battle == null && !max && _state.scrolls >= need;

                SetInteractable(row, usable);
                if (row.costText != null)
                    row.costText.text = max ? "MAX" : NumberFormat.Abbrev(need);
            }
        }

        void SetInteractable(StatRow row, bool on)
        {
            if (row.button != null) row.button.enabled = on;
            if (row.buttonFrame != null) row.buttonFrame.color = on ? frameGold : frameGhost;
        }

        void RenderStats()
        {
            for (int i = 0; i < statRows.Length; i++)
            {
                var row = statRows[i];
                if (row == null) continue;
                var stat = (StatType)i;
                int level = _state.statLevel[i];

                if (row.levelText != null) row.levelText.text = "+" + level;
                if (row.valueText != null)
                {
                    row.valueText.text = StatText(stat, level);
                    row.valueText.color = Formula.IsCapped(stat, level)
                        ? frameEmber : new Color(0.929f, 0.894f, 0.839f);
                }
            }
            RenderScrollBound();
        }

        static string StatText(StatType stat, int level)
        {
            long value = Formula.EffectiveStatValue(stat, level);
            return stat switch
            {
                StatType.Attack => NumberFormat.Abbrev(value),
                StatType.AttackSpeed => NumberFormat.PerSecond(value),
                _ => NumberFormat.Percent(value),
            };
        }

        void RenderSword()
        {
            string image = Progress.SwordImage(_state);
            if (image != _loadedSword)
            {
                if (swordImage != null) swordImage.sprite = SpriteBank.Sword(image);
                _loadedSword = image;
            }
            if (swordNameText != null)
                swordNameText.text = $"{image.Replace('_', ' ')}  ·  합계 {_state.TotalEnchant}";
        }

        void RenderStage()
        {
            var row = _battle?.Stage ?? Progress.CurrentStage(_state);
            int number = _battle?.StageNumber ?? Progress.ChallengeStage(_state);

            if (row.BgImage != _loadedBg)
            {
                // 배경 50장을 전부 물고 있으면 안 된다 — 갈아탈 때 이전 것을 내린다.
                if (_loadedBg != null) SpriteBank.ReleaseBackground(_loadedBg);
                if (background != null) background.sprite = SpriteBank.Background(row.BgImage);
                _loadedBg = row.BgImage;
            }

            if (stageTagText != null) stageTagText.text = number + " 스테이지";
            if (bestText != null) bestText.text = _state.bestStage.ToString();

            if (failText != null)
            {
                failText.text = $"{_state.failCount} / {Run.BreakFailCount}";
                failText.color = Run.RemainingFails(_state) <= 2
                    ? new Color(1f, 0.54f, 0.45f) : new Color(0.929f, 0.894f, 0.839f);
            }

            bool locked = _battle != null || Progress.IsAllCleared(_state);
            if (challengeButton != null) challengeButton.interactable = !locked;
            if (challengeFrame != null) challengeFrame.color = locked ? frameGhost : frameEmber;
            if (challengeLabel != null)
                challengeLabel.text = _battle != null ? "전투 중"
                    : Progress.IsAllCleared(_state) ? "모두 클리어"
                    : number + " 스테이지 도전";
        }

        void RenderBuffs()
        {
            if (adDownValue != null)
                adDownValue.text = _buffDown > 0 ? Mathf.CeilToInt(_buffDown) + "초" : "−5%p";
            if (adX2Value != null)
                adX2Value.text = _buffScroll > 0 ? Mathf.CeilToInt(_buffScroll) + "초" : "×2";
        }

        void RenderCombat()
        {
            if (_battle == null) return;

            if (timerText != null)
            {
                timerText.text = NumberFormat.Seconds(_battle.TimeLeft);
                timerText.color = _battle.TimeLeft < 5
                    ? new Color(0.784f, 0.271f, 0.184f) : new Color(0.486f, 0.545f, 0.588f);
            }

            if (hpFill != null)
                hpFill.fillAmount = _battle.CurrentMaxHp > 0
                    ? Mathf.Clamp01((float)(_battle.CurrentHp / _battle.CurrentMaxHp)) : 0f;
            if (hpText != null)
                hpText.text = NumberFormat.Abbrev(Math.Ceiling(Math.Max(0, _battle.CurrentHp)));
            if (monsterCountText != null)
                monsterCountText.text = $"{Math.Min(_battle.Killed + 1, _battle.TotalMonsters)} / {_battle.TotalMonsters}";
        }

        void DrawMonster()
        {
            var monster = _battle?.CurrentMonster;
            if (monster == null) return;

            if (monster.Image != _loadedMonster)
            {
                if (monsterImage != null) monsterImage.sprite = SpriteBank.Monster(monster.Image);
                _loadedMonster = monster.Image;
            }
            if (monsterImage != null) monsterImage.enabled = true;
            if (monsterNameText != null) monsterNameText.text = monster.Name;

            BattleLog.Appear(_battle);

            // 보스는 크게 — 그림에는 보스 표시가 없다. Monster_Type 만이 알려 준다.
            if (monsterPivot != null)
            {
                monsterPivot.localScale = Vector3.one * (_battle.IsBossPhase ? 1.3f : 1f);
                monsterPivot.localRotation = Quaternion.identity;
                monsterPivot.anchoredPosition = Vector2.zero;
            }
            if (monsterImage != null) monsterImage.color = Color.white;
        }

        // ────────────────────────────────────────────────── 팝업 · 토스트

        void ShowBroken(int score)
        {
            if (dialog == null) return;
            if (dialogBody != null)
                dialogBody.text = $"누적 실패가 {Run.BreakFailCount}회에 닿았다.\n이번 런의 기록을 랭킹에 올린다.";
            if (dialogScore != null) dialogScore.text = score.ToString();
            dialog.SetActive(true);
        }

        // 등록을 취소해도 초기화는 이미 Run.Finish 안에서 끝났다 (CLAUDE.md 「런 종료」).
        void CloseDialog() => dialog?.SetActive(false);

        void Toast(string message)
        {
            if (toast == null) return;
            if (toastText != null) toastText.text = message;
            toast.SetActive(true);
            _toastLeft = 1.6f;
        }

        // ────────────────────────────────────────────────── 연출

        void TickEffects(float dt)
        {
            if (_toastLeft > 0)
            {
                _toastLeft -= dt;
                if (_toastLeft <= 0) toast?.SetActive(false);
            }

            if (_shakeLeft > 0 && stageRoot != null)
            {
                _shakeLeft -= dt;
                stageRoot.anchoredPosition = _shakeLeft > 0
                    ? new Vector2(Mathf.Sin(_shakeLeft * 90f) * 9f, Mathf.Cos(_shakeLeft * 70f) * 6f)
                    : Vector2.zero;
            }

            if (_swingLeft > 0 && swordPivot != null)
            {
                _swingLeft -= dt;
                float t = Mathf.Clamp01(_swingLeft / 0.26f);
                swordPivot.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * Mathf.PI) * 13f);
                float s = 1f + Mathf.Sin(t * Mathf.PI) * 0.07f;
                swordPivot.localScale = new Vector3(s, s, 1f);
            }

            // 검은 가만히 있을 때도 아주 느리게 뜬다. 화면이 죽어 보이지 않게 하는 값싼 수단이다.
            if (_swingLeft <= 0 && swordPivot != null && _battle == null)
            {
                swordPivot.localRotation = Quaternion.identity;
                swordPivot.localScale = Vector3.one;
                swordPivot.anchoredPosition = new Vector2(0, Mathf.Sin(Time.time * 1.7f) * 9f);
            }

            if (_dyingLeft > 0 && monsterPivot != null)
            {
                float t = 1f - Mathf.Clamp01(_dyingLeft / DeathSeconds);
                if (monsterImage != null)
                {
                    var c = monsterImage.color;
                    c.a = 1f - t;
                    monsterImage.color = c;
                }
                monsterPivot.localScale = Vector3.one * (1f + t * 0.14f);
                monsterPivot.anchoredPosition = new Vector2(0, t * 26f);
            }

            TickFading(dt);
        }

        void TickFading(float dt)
        {
            for (int i = _fading.Count - 1; i >= 0; i--)
            {
                var f = _fading[i];
                f.Left -= dt;
                if (f.Left <= 0)
                {
                    if (f.Rect != null) Destroy(f.Rect.gameObject);
                    _fading.RemoveAt(i);
                    continue;
                }

                float t = 1f - f.Left / f.Total;
                if (f.Rect != null)
                {
                    f.Rect.anchoredPosition = Vector2.Lerp(f.From, f.To, t);
                    float s = Mathf.Lerp(f.ScaleFrom, f.ScaleTo, t);
                    f.Rect.localScale = new Vector3(s, s, 1f);
                }
                if (f.Group != null) f.Group.alpha = 1f - t * t;

                _fading[i] = f;
            }
        }

        void Ripple(Vector2 at)
        {
            if (rippleTemplate == null || effectLayer == null) return;
            var copy = Instantiate(rippleTemplate, effectLayer);
            copy.gameObject.SetActive(true);
            copy.anchoredPosition = at;
            Fade(copy, 0.45f, at, at, 0.3f, 2.6f);
        }

        /// <param name="at">무대(EffectLayer) 안의 좌표. 화면 좌표가 아니다.</param>
        void FloatText(string text, Vector2 at, Color color, float size)
        {
            if (damageTemplate == null || effectLayer == null) return;
            var copy = Instantiate(damageTemplate, effectLayer);
            copy.gameObject.SetActive(true);

            var label = copy.GetComponentInChildren<TMP_Text>();
            if (label != null) { label.text = text; label.color = color; label.fontSize = size; }

            copy.anchoredPosition = at;
            Fade(copy, 0.62f, at, at + new Vector2(0, 130f), 0.75f, 1f);
        }

        void PopDamage(double damage, bool crit)
        {
            // 몬스터가 서 있는 자리 언저리에 흩어 놓는다. 한자리에 겹치면 숫자가 안 읽힌다.
            var at = new Vector2(UnityEngine.Random.Range(-140f, 140f),
                                 125f + UnityEngine.Random.Range(-40f, 120f));

            FloatText(NumberFormat.Abbrev(damage) + (crit ? "  CRIT" : ""), at,
                crit ? new Color(1f, 0.70f, 0.48f) : Color.white,
                crit ? 46f : 30f);
        }

        void HitShake()
        {
            if (monsterPivot == null) return;
            monsterPivot.anchoredPosition = new Vector2(UnityEngine.Random.Range(-11f, 11f), 0);
            monsterPivot.localRotation = Quaternion.Euler(0, 0, UnityEngine.Random.Range(-3f, 3f));
        }

        void CritBurst()
        {
            HitShake();
            _shakeLeft = 0.17f;
            if (critRing == null || effectLayer == null) return;
            var copy = Instantiate(critRing.rectTransform, effectLayer);
            copy.gameObject.SetActive(true);
            var at = new Vector2(0, 125f);
            copy.anchoredPosition = at;
            Fade(copy, 0.34f, at, at, 0.35f, 1.8f);
        }

        /// <summary>몬스터가 죽을 때 화면을 가로지르는 검흔.</summary>
        void PlayDeath()
        {
            if (slash == null || effectLayer == null) return;
            var copy = Instantiate(slash, effectLayer);
            copy.gameObject.SetActive(true);
            copy.anchoredPosition = new Vector2(220f, 160f);
            copy.localRotation = Quaternion.Euler(0, 0, -34f);
            Fade(copy, 0.3f, copy.anchoredPosition, new Vector2(-220f, -80f), 0.5f, 1.15f);
        }

        void Fade(RectTransform rect, float seconds, Vector2 from, Vector2 to,
                  float scaleFrom, float scaleTo)
        {
            // ⚠ `GetComponent<T>() ?? AddComponent<T>()` 로 쓰면 안 된다.
            //    Unity 의 없는 컴포넌트는 C# null 이 아니라 «가짜 null» 이라 ?? 를 그냥 통과하고,
            //    그 뒤 알파를 건드릴 때 MissingComponentException 이 난다.
            var group = rect.GetComponent<CanvasGroup>();
            if (group == null) group = rect.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.alpha = 1f;
            _fading.Add(new Fading
            {
                Rect = rect, Group = group, Left = seconds, Total = seconds,
                From = from, To = to, ScaleFrom = scaleFrom, ScaleTo = scaleTo,
            });
        }

        Vector2 ToLocal(Vector2 screenPoint)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                effectLayer, screenPoint, null, out var local);
            return local;
        }
    }
}

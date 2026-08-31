using System.Collections;
using NUnit.Framework;
using Sword.Data;
using Sword.Game;
using Sword.Ui;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Sword.Tests
{
    /// <summary>
    /// 메인 씬이 <b>실제로 도는지</b> 본다. EditMode 테스트 106개는 규칙을 잠갔지만
    /// «씬을 열면 예외 없이 뜨고, 눌렀을 때 뭔가 일어나는가»는 켜 봐야만 알 수 있다.
    ///
    /// 화면이 어떻게 <i>보이는지</i>는 여전히 사람 눈이 필요하다. 여기서 잡는 것은
    /// 그 앞 단계 — 참조가 끊겼거나, 입력이 안 닿거나, Awake 에서 죽는 것들이다.
    ///
    /// 테스트는 <b>진짜 세이브 파일을 쓴다.</b> 그래서 시작할 때 지우고 들어간다 —
    /// 안 지우면 사용자가 놀던 상태에 따라 결과가 달라진다.
    /// </summary>
    public class MainSceneTests
    {
        const string ScenePath = "Assets/Scenes/Main.unity";
        MainScreen _main;

        [UnitySetUp]
        public IEnumerator OpenScene()
        {
            new SaveSystem().Delete();

            yield return SceneManager.LoadSceneAsync(ScenePath, LoadSceneMode.Single);
            yield return null;   // Awake · Start 가 지나가게 한 프레임 흘린다

            _main = Object.FindFirstObjectByType<MainScreen>();
            Assert.That(_main, Is.Not.Null, "씬에 MainScreen 이 없다");
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            new SaveSystem().Delete();
            yield return null;
        }

        [UnityTest]
        public IEnumerator 씬이_예외_없이_뜬다()
        {
            yield return null;

            Assert.That(GameTables.IsLoaded, Is.True, "테이블이 안 읽혔다");
            Assert.That(_main.background.sprite, Is.Not.Null, "배경 그림이 안 붙었다");
            Assert.That(_main.swordImage.sprite, Is.Not.Null, "검 그림이 안 붙었다");
            Assert.That(Object.FindFirstObjectByType<EventSystem>(), Is.Not.Null,
                "EventSystem 이 없으면 터치가 안 먹는다");
        }

        [UnityTest]
        public IEnumerator 배경을_터치하면_주문서가_늘고_강화_잠금이_풀린다()
        {
            var button = _main.statRows[0].button;
            Assert.That(button.enabled, Is.False, "주문서 0장에서는 강화가 잠겨 있어야 한다");

            Tap(_main.backgroundTap);
            yield return null;

            Assert.That(_main.scrollText.text, Is.Not.EqualTo("0"), "주문서가 안 늘었다");

            // ⚠ 웹판에서 여기를 빠뜨려 «광고를 눌러야 강화가 된다»는 결함이 났다.
            //    광고 버튼을 건드리지 않고도 잠금이 풀려야 한다 (docs/decisions.md §8).
            Assert.That(button.enabled, Is.True,
                "주문서가 늘었는데 강화 버튼이 아직 잠겨 있다");
        }

        [UnityTest]
        public IEnumerator 강화_버튼을_누르면_레벨이_오른다()
        {
            // 1강에 필요한 주문서만큼 배경을 두드린다. 몇 번인지는 CSV 가 정한다.
            long need = GameTables.Enchant.Step(StatType.Attack, 0).NeedCnt;
            long perTap = Progress.CurrentStage(FreshState()).TouchScroll;
            int taps = (int)((need + perTap - 1) / perTap) + 1;

            for (int i = 0; i < taps; i++) Tap(_main.backgroundTap);
            yield return null;

            var row = _main.statRows[0];
            Assert.That(row.button.enabled, Is.True, "주문서를 모았는데 강화가 잠겨 있다");

            Press(row.button);
            yield return null;
            Release(row.button);
            yield return null;

            // 0~99강은 확정 성공이라 반드시 +1 이다 (지금 CSV 기준).
            Assert.That(row.levelText.text, Is.EqualTo("+1"),
                "강화 성공이 화면에 안 반영됐다");
        }

        [UnityTest]
        public IEnumerator 도전을_누르면_전투가_시작된다()
        {
            Assert.That(_main.combatGroup.activeSelf, Is.False, "시작부터 전투 중이면 안 된다");

            _main.challengeButton.onClick.Invoke();
            yield return null;

            Assert.That(_main.combatGroup.activeSelf, Is.True, "전투 UI 가 안 켜졌다");
            Assert.That(_main.monsterImage.enabled, Is.True, "몬스터가 안 나왔다");
            Assert.That(_main.monsterNameText.text, Is.Not.Empty, "몬스터 이름이 비어 있다");
            Assert.That(_main.challengeLabel.text, Is.EqualTo("전투 중"));

            // ⚠ 프레임 수로 기다리면 안 된다. 배치(-nographics)는 한 프레임이 1ms 도 안 걸려서
            //    30프레임을 굴려도 게임 시간은 0.03초밖에 안 간다. 게임 시간으로 센다.
            string first = _main.timerText.text;
            yield return GameSeconds(1.0f);
            Assert.That(_main.timerText.text, Is.Not.EqualTo(first), "제한 시간이 안 흐른다");
        }

        [UnityTest]
        public IEnumerator 전투가_끝나면_결과가_화면에_반영된다()
        {
            Assert.That(_main.bestText.text, Is.EqualTo("0"));

            _main.challengeButton.onClick.Invoke();
            yield return null;

            // 전투가 저절로 끝날 때까지. 제한 시간이 30초라 넉넉히 잡는다.
            yield return WaitUntil(() => !_main.combatGroup.activeSelf, 60f);

            Assert.That(_main.combatGroup.activeSelf, Is.False, "전투가 안 끝났다");
            Assert.That(_main.challengeLabel.text, Is.Not.EqualTo("전투 중"),
                "도전 버튼이 전투 중인 채로 굳었다");

            // 1스테이지는 지금 CSV 로는 0강으로도 깬다. 깼으면 최고 스테이지가 오르고,
            // 못 깼으면 누적 실패가 오른다 — 둘 중 하나는 반드시 화면에 반영돼야 한다.
            bool cleared = _main.bestText.text == "1";
            bool failed = _main.failText.text.StartsWith("1 /");
            Assert.That(cleared || failed, Is.True,
                $"결과가 화면에 안 반영됐다 (최고 «{_main.bestText.text}» · 실패 «{_main.failText.text}»)");
        }

        /// <summary>
        /// 개발용 치트 <c>검 키우기 / 플레이 초기화</c> 가 부르는 것과 같은 길이다.
        /// 파일만 지우고 메모리를 안 되돌리면 화면은 그대로고 다음 저장에 옛 값이 되살아난다 —
        /// 그것이 안 나는지를 본다.
        /// </summary>
        [UnityTest]
        public IEnumerator 플레이_초기화가_화면과_세이브를_같이_되돌린다()
        {
            // 주문서를 모아 한 번 강화해서 «되돌릴 것»을 만든다
            long need = GameTables.Enchant.Step(StatType.Attack, 0).NeedCnt;
            long perTap = Progress.CurrentStage(FreshState()).TouchScroll;
            for (int i = 0; i < (int)((need + perTap - 1) / perTap) + 1; i++) Tap(_main.backgroundTap);
            yield return null;

            Press(_main.statRows[0].button);
            yield return null;
            Release(_main.statRows[0].button);
            yield return null;

            Assert.That(_main.statRows[0].levelText.text, Is.EqualTo("+1"), "준비가 안 됐다");

            _main.RestartFromScratch();
            yield return null;

            Assert.That(_main.statRows[0].levelText.text, Is.EqualTo("+0"), "강화 레벨이 안 돌아갔다");
            Assert.That(_main.scrollText.text, Is.EqualTo("0"), "주문서가 안 돌아갔다");
            Assert.That(_main.bestText.text, Is.EqualTo("0"), "최고 스테이지가 안 돌아갔다");
            Assert.That(_main.failText.text, Does.StartWith("0 /"), "누적 실패가 안 돌아갔다");
            Assert.That(_main.combatGroup.activeSelf, Is.False);
            Assert.That(_main.dialog.activeSelf, Is.False);

            // 다시 읽어도 첫 실행이어야 한다 — 파일까지 지워졌다는 뜻이다
            Assert.That(new SaveSystem().Load().Status, Is.EqualTo(LoadStatus.Fresh),
                "세이브 파일이 안 지워졌다");
        }

        /// <summary>
        /// 검 파괴 → 팝업 → 초기화의 전체 흐름은 EditMode 의 <c>RunTests</c> 가 잠가 뒀다.
        /// 여기서는 <b>팝업을 띄웠을 때 화면이 제대로 서는지</b>만 본다 —
        /// 지금 테이블로 실제 파괴까지 가려면 90스테이지쯤 깨야 해서 켜 놓고 기다릴 수 없다.
        /// </summary>
        [UnityTest]
        public IEnumerator 파괴_팝업이_뜨고_닫힌다()
        {
            Assert.That(_main.dialog.activeSelf, Is.False, "시작부터 팝업이 떠 있으면 안 된다");

            _main.dialog.SetActive(true);
            yield return null;
            Assert.That(_main.dialogScore, Is.Not.Null);
            Assert.That(_main.dialogCancel.gameObject.activeInHierarchy, Is.True,
                "취소 버튼이 화면에 없다");

            _main.dialogCancel.onClick.Invoke();
            yield return null;
            Assert.That(_main.dialog.activeSelf, Is.False, "팝업이 안 닫힌다");
        }

        // ── 도우미 ──

        /// <summary>게임 시간으로 기다린다. 프레임 수로 세면 배치에서 거의 안 흐른다.</summary>
        static IEnumerator GameSeconds(float seconds)
        {
            float spent = 0;
            while (spent < seconds)
            {
                yield return null;
                spent += Time.deltaTime;
            }
        }

        /// <summary>조건이 될 때까지. 게임 시간 <paramref name="timeout"/> 초를 넘기면 포기한다.</summary>
        static IEnumerator WaitUntil(System.Func<bool> done, float timeout)
        {
            float spent = 0;
            while (!done() && spent < timeout)
            {
                yield return null;
                spent += Time.deltaTime;
            }
        }

        static PlayerState FreshState() => new PlayerState();

        static void Tap(PointerRelay relay) =>
            relay.OnPointerDown(new PointerEventData(EventSystem.current)
            {
                position = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f)
            });

        static void Press(HoldButton button) =>
            button.OnPointerDown(new PointerEventData(EventSystem.current));

        static void Release(HoldButton button) =>
            button.OnPointerUp(new PointerEventData(EventSystem.current));
    }
}

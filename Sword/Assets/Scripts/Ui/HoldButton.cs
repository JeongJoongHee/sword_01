using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Sword.Ui
{
    /// <summary>
    /// 길게 누르기를 지원하는 버튼. 누른 순간 한 번, 그 뒤 <see cref="Game.HoldRepeater"/> 가
    /// 정한 간격으로 이어서 발동한다.
    ///
    /// 반복 타이밍은 <b>여기서 재지 않는다</b> — 프레임률에 흔들리지 않게 만든
    /// <c>HoldRepeater</c> 가 이미 있고 테스트도 그것에 걸려 있다.
    /// 이 컴포넌트는 눌림/뗌만 알린다.
    /// </summary>
    public sealed class HoldButton : MonoBehaviour,
        IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public event Action Down;
        public event Action Up;

        /// <summary>지금 눌려 있는가. 버튼이 비활성으로 바뀌면 강제로 뗀 것으로 친다.</summary>
        public bool IsDown { get; private set; }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (IsDown) return;
            IsDown = true;
            Down?.Invoke();
        }

        public void OnPointerUp(PointerEventData eventData) => Release();

        // 손가락이 버튼 밖으로 미끄러지면 멈춘다. 안 그러면 뗀 것을 못 받아 계속 굴러간다.
        public void OnPointerExit(PointerEventData eventData) => Release();

        void OnDisable() => Release();

        void Release()
        {
            if (!IsDown) return;
            IsDown = false;
            Up?.Invoke();
        }
    }
}

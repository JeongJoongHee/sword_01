using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Sword.Ui
{
    /// <summary>
    /// 배경 터치를 받아 넘긴다. 누른 <b>지점</b>이 필요해서(파문·획득 숫자가 거기 뜬다)
    /// Button 대신 이걸 쓴다 — Button 은 좌표를 안 알려 준다.
    ///
    /// 누르는 순간에 처리한다. 손을 뗄 때까지 기다리면 연타가 씹힌 것처럼 느껴진다.
    /// </summary>
    public sealed class PointerRelay : MonoBehaviour, IPointerDownHandler
    {
        /// <summary>인자는 화면 좌표(px).</summary>
        public event Action<Vector2> Pressed;

        public void OnPointerDown(PointerEventData eventData) => Pressed?.Invoke(eventData.position);
    }
}

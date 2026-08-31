using UnityEngine;

namespace Sword.Ui
{
    /// <summary>
    /// 노치·둥근 모서리를 피해 자식들을 안쪽으로 밀어 넣는다 (기술 사양 §8).
    ///
    /// 붙인 <c>RectTransform</c> 의 anchor 를 <see cref="Screen.safeArea"/> 비율로 맞춘다.
    /// 화면 회전은 안 쓰지만(세로 고정) 해상도는 기기마다 다르므로 매번 다시 잰다.
    ///
    /// <b>배경은 이 아래 두지 않는다.</b> 배경까지 밀려 들어가면 노치 옆에 검은 띠가 생긴다 —
    /// 배경은 화면 전체를 덮고, 글자와 버튼만 여기 안쪽에 둔다.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class SafeAreaFitter : MonoBehaviour
    {
        RectTransform _rect;
        Rect _applied;
        Vector2Int _screen;

        void Awake() => _rect = GetComponent<RectTransform>();

        void OnEnable() => Apply();

        void Update()
        {
            // 해상도가 그대로면 아무것도 안 한다. 매 프레임 anchor 를 건드리면 레이아웃이 계속 다시 돈다.
            if (Screen.safeArea == _applied &&
                _screen.x == Screen.width && _screen.y == Screen.height) return;
            Apply();
        }

        void Apply()
        {
            if (_rect == null) _rect = GetComponent<RectTransform>();
            if (Screen.width <= 0 || Screen.height <= 0) return;

            var safe = Screen.safeArea;
            _applied = safe;
            _screen = new Vector2Int(Screen.width, Screen.height);

            var min = safe.position;
            var max = safe.position + safe.size;
            min.x /= Screen.width;  min.y /= Screen.height;
            max.x /= Screen.width;  max.y /= Screen.height;

            _rect.anchorMin = min;
            _rect.anchorMax = max;
            _rect.offsetMin = Vector2.zero;
            _rect.offsetMax = Vector2.zero;
        }
    }
}

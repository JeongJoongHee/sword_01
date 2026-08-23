using System.Collections.Generic;
using UnityEngine;

namespace Sword.Data
{
    /// <summary>
    /// 이름으로 스프라이트를 꺼내 오는 곳. 경로는 <see cref="ResourcePaths"/> 가 정한다.
    ///
    /// 배경이 50장이라 전부 물고 있으면 안 된다. 스테이지가 바뀔 때
    /// <see cref="Release"/> 로 이전 배경을 내리는 것을 전제로 만들었다.
    ///
    /// <b>없는 리소스는 예외를 던지지 않는다.</b> 개발 중에는 아직 안 만든 그림이 정상이므로
    /// null 을 돌려주고 경고만 한 번 남긴다. 테이블 값이 틀린 것과 그림이 아직 없는 것은 다른 문제고,
    /// 이름이 어긋났는지는 에디터 메뉴 "검 키우기 / 리소스 점검" 이 잡는다.
    /// </summary>
    public static class SpriteBank
    {
        static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();
        static readonly HashSet<string> Warned = new HashSet<string>();

        public static Sprite Background(string bgImg) => Load(ResourcePaths.Background(bgImg));
        public static Sprite Monster(string image)    => Load(ResourcePaths.Monster(image));
        public static Sprite Sword(string image)      => Load(ResourcePaths.Sword(image));
        public static Sprite Ui(string name)          => Load(ResourcePaths.Ui(name));

        public static Sprite Load(string resourcePath)
        {
            if (Cache.TryGetValue(resourcePath, out var cached)) return cached;

            var sprite = Resources.Load<Sprite>(resourcePath);
            if (sprite == null && Warned.Add(resourcePath))
                Debug.LogWarning($"[리소스] Resources/{resourcePath} 가 없다");

            Cache[resourcePath] = sprite; // 없는 것도 캐시해서 매 프레임 다시 찾지 않게 한다
            return sprite;
        }

        /// <summary>한 장을 메모리에서 내린다. 스테이지가 바뀔 때 이전 배경에 쓴다.</summary>
        public static void Release(string resourcePath)
        {
            if (!Cache.TryGetValue(resourcePath, out var sprite)) return;
            Cache.Remove(resourcePath);
            if (sprite != null) Resources.UnloadAsset(sprite.texture);
        }

        public static void ReleaseBackground(string bgImg) => Release(ResourcePaths.Background(bgImg));

        /// <summary>전부 내린다. 런이 끝나거나 씬을 갈아탈 때.</summary>
        public static void Clear()
        {
            Cache.Clear();
            Warned.Clear();
            Resources.UnloadUnusedAssets();
        }
    }
}

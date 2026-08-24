using System;
using Sword.Data;
using UnityEngine;

namespace Sword.Game
{
    /// <summary>디스크에 실제로 들어가는 모양. 여기 필드 이름이 세이브 파일의 키다.</summary>
    [Serializable]
    public sealed class SaveData
    {
        public int version;
        public long savedAtUnix;
        public PlayerState player;
    }

    /// <summary>세이브를 왜 새로 만들었는지.</summary>
    public enum LoadStatus
    {
        /// <summary>정상적으로 읽었다.</summary>
        Loaded,
        /// <summary>세이브가 없다. 첫 실행이다.</summary>
        Fresh,
        /// <summary>세이브가 깨졌거나 손댔다. 새로 시작한다.</summary>
        Corrupt,
    }

    public readonly struct LoadResult
    {
        public readonly LoadStatus Status;
        public readonly PlayerState State;

        /// <summary>앱이 꺼져 있던 시간(초). 오프라인 보상 계산에 넣는다.</summary>
        public readonly double OfflineSeconds;

        public LoadResult(LoadStatus status, PlayerState state, double offlineSeconds)
        {
            Status = status;
            State = state;
            OfflineSeconds = offlineSeconds;
        }
    }

    /// <summary>
    /// 로컬 저장(E단계).
    ///
    /// <b>주 세이브 지점은 <c>OnApplicationPause(true)</c> 다.</b> 안드로이드는 홈 버튼을 누른 뒤
    /// <c>OnApplicationQuit</c> 없이 죽는 일이 흔하다. 거기서 저장하지 않으면 통째로 날아간다.
    ///
    /// 저장 시각을 같이 적어 두고, 다음에 켤 때의 차이를 오프라인 경과 시간으로 쓴다.
    /// <b>기기 시간을 되돌려도 보상이 터지지 않는다</b> — 음수 경과는 0으로 본다.
    /// </summary>
    public sealed class SaveSystem
    {
        /// <summary>세이브 형식 판. 구조를 바꾸면 올리고 이사 코드를 붙인다.</summary>
        public const int CurrentVersion = 1;

        readonly ISaveStore _store;
        readonly IClock _clock;

        public SaveSystem(ISaveStore store = null, IClock clock = null)
        {
            _store = store ?? new FileSaveStore();
            _clock = clock ?? new SystemClock();
        }

        /// <summary>마지막으로 저장한 시각(유닉스 초). 저장한 적이 없으면 0.</summary>
        public long LastSavedAtUnix { get; private set; }

        public void Save(PlayerState state)
        {
            if (state == null) throw new ArgumentNullException(nameof(state));

            long now = _clock.NowUnix;
            var data = new SaveData
            {
                version = CurrentVersion,
                savedAtUnix = now,
                player = state,
            };

            _store.Write(SaveCodec.Encode(JsonUtility.ToJson(data)));
            LastSavedAtUnix = now;
        }

        /// <summary>
        /// 읽는다. 없거나 깨졌으면 <b>예외 대신 새 상태</b>를 돌려준다.
        /// 왜 새로 시작하는지는 <see cref="LoadResult.Status"/> 로 알 수 있다.
        /// </summary>
        public LoadResult Load()
        {
            if (!_store.Exists) return FreshResult(LoadStatus.Fresh);

            string raw;
            try { raw = _store.Read(); }
            catch (Exception e)
            {
                Debug.LogWarning($"[세이브] 읽지 못했다 — {e.Message}");
                return FreshResult(LoadStatus.Corrupt);
            }

            if (!SaveCodec.TryDecode(raw, out string json))
            {
                Debug.LogWarning("[세이브] 복호화에 실패했다. 손댔거나 깨진 파일이다");
                return FreshResult(LoadStatus.Corrupt);
            }

            SaveData data;
            try { data = JsonUtility.FromJson<SaveData>(json); }
            catch (Exception e)
            {
                Debug.LogWarning($"[세이브] 형식이 맞지 않는다 — {e.Message}");
                return FreshResult(LoadStatus.Corrupt);
            }

            if (data?.player == null) return FreshResult(LoadStatus.Corrupt);
            if (data.version > CurrentVersion)
            {
                Debug.LogWarning($"[세이브] 판 {data.version} 은 이 빌드보다 새것이다. 새로 시작한다");
                return FreshResult(LoadStatus.Corrupt);
            }

            data.player.Normalize();
            LastSavedAtUnix = data.savedAtUnix;

            return new LoadResult(LoadStatus.Loaded, data.player, Elapsed(data.savedAtUnix));
        }

        /// <summary>세이브를 지운다. 개발 중 초기화용.</summary>
        public void Delete()
        {
            _store.Delete();
            LastSavedAtUnix = 0;
        }

        /// <summary>
        /// 저장 시각과 지금의 차이(초). 되돌린 시계와 미래에서 온 세이브를 둘 다 0으로 만든다.
        /// 상한(<c>Off_Max_Sec</c>)은 여기서 안 자른다 — 보상을 계산하는 쪽에서 자른다.
        /// </summary>
        double Elapsed(long savedAt)
        {
            if (savedAt <= 0) return 0;
            long diff = _clock.NowUnix - savedAt;
            return diff <= 0 ? 0 : diff;
        }

        static LoadResult FreshResult(LoadStatus status) =>
            new LoadResult(status, new PlayerState(), 0);
    }
}

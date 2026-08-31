using System.IO;
using Sword.Game;
using Sword.Ui;
using UnityEditor;
using UnityEngine;

namespace Sword.EditorTools
{
    /// <summary>
    /// 개발용 치트 — 지금까지의 플레이를 통째로 지운다.
    ///
    /// 밸런스를 만지면 저장된 레벨이 새 곡선과 안 맞아 «이상하게 세다/약하다»가 나온다.
    /// 그때마다 탐색기로 세이브 파일을 찾아 지우는 대신 메뉴 한 번으로 끝내려고 있다.
    ///
    /// <b>플레이 중에 눌러도 된다.</b> 파일만 지우면 돌고 있는 화면이 메모리에 든
    /// 옛 상태를 그대로 들고 있다가 다음 저장에 되살리므로, 그때는 화면까지 같이 되돌린다.
    /// </summary>
    public static class PlayReset
    {
        /// <summary>
        /// 지우는 메뉴라 다른 것들과 붙여 두지 않는다. 1100 이면 기본값(1000)과
        /// 11 이상 벌어져 메뉴에 구분선이 생긴다.
        /// </summary>
        const int MenuPriority = 1100;

        static string SavePath =>
            Path.Combine(Application.persistentDataPath, FileSaveStore.DefaultFileName);

        [MenuItem("검 키우기/플레이 초기화", false, MenuPriority)]
        public static void Reset()
        {
            bool playing = Application.isPlaying;
            bool hadFile = File.Exists(SavePath);

            if (!Confirm(playing, hadFile)) return;

            // 플레이 중이면 화면이 상태를 들고 있다. 화면에게 시켜야 파일과 메모리가 같이 돌아간다.
            var screen = playing ? Object.FindFirstObjectByType<MainScreen>() : null;
            if (screen != null)
            {
                screen.RestartFromScratch();
                Debug.Log($"[초기화] 플레이 중인 화면과 세이브를 함께 되돌렸다\n{SavePath}");
                return;
            }

            new SaveSystem().Delete();

            if (playing)
                Debug.LogWarning("[초기화] 세이브는 지웠지만 씬에서 MainScreen 을 못 찾았다 — " +
                                 "돌고 있는 화면은 그대로다. 정지했다가 다시 ▶ 를 눌러야 반영된다");
            else
                Debug.Log(hadFile
                    ? $"[초기화] 세이브를 지웠다. 다음 ▶ 부터 첫 실행이다\n{SavePath}"
                    : $"[초기화] 지울 세이브가 없었다. 이미 첫 실행 상태다\n{SavePath}");
        }

        /// <summary>
        /// 되돌릴 수 없으니 한 번 묻는다. 배치 실행(<c>-batchmode</c>)에서는 대화상자가
        /// 뜰 곳이 없어 그대로 진행한다 — 안 그러면 배치가 멈춰 선다.
        /// </summary>
        static bool Confirm(bool playing, bool hadFile)
        {
            if (Application.isBatchMode) return true;

            string body = hadFile || playing
                ? "강화 레벨 · 주문서 · 최고 스테이지 · 누적 실패를 전부 지우고 첫 실행 상태로 되돌린다.\n" +
                  "되돌릴 수 없다.\n\n" + SavePath
                : "지울 세이브가 없다. 이미 첫 실행 상태다.\n\n" + SavePath;

            if (playing) body = "▶ 실행 중이다. 화면도 같이 초기화된다.\n\n" + body;

            return EditorUtility.DisplayDialog("플레이 초기화", body, "초기화", "취소");
        }

        /// <summary>세이브가 없으면 메뉴를 회색으로 — 단, 플레이 중에는 언제나 누를 수 있게 둔다.</summary>
        [MenuItem("검 키우기/플레이 초기화", true, MenuPriority)]
        public static bool CanReset() => Application.isPlaying || File.Exists(SavePath);
    }
}

using Sword.Ui;
using UnityEditor;
using UnityEngine;

namespace Sword.EditorTools
{
    /// <summary>
    /// 전투 로그를 켜고 끄는 메뉴. 값은 <see cref="EditorPrefs"/> 에 남아 에디터를 껐다 켜도 유지된다.
    ///
    /// 플레이에 들어가면 도메인이 다시 로드되어 <see cref="BattleLog"/> 의 정적 값이 초기화되므로,
    /// <see cref="InitializeOnLoadMethodAttribute"/> 로 매번 다시 밀어 넣는다.
    /// </summary>
    [InitializeOnLoad]
    public static class BattleLogMenu
    {
        const string EnabledMenu = "검 키우기/전투 로그 켜기";
        const string VerboseMenu = "검 키우기/전투 로그 · 타격까지";

        const string EnabledKey = "Sword.BattleLog.Enabled";
        const string VerboseKey = "Sword.BattleLog.Verbose";

        // 지우는 메뉴(플레이 초기화, 1100)보다 앞, 점검 도구들 뒤에 놓는다.
        const int Priority = 1050;

        static BattleLogMenu() => Apply();

        /// <summary>도메인이 다시 로드될 때마다(= 플레이 진입 때마다) 저장된 값을 되돌려 놓는다.</summary>
        [InitializeOnLoadMethod]
        static void Apply()
        {
            BattleLog.Enabled = EditorPrefs.GetBool(EnabledKey, true);
            BattleLog.Verbose = EditorPrefs.GetBool(VerboseKey, false);
            EditorApplication.delayCall += Refresh;
        }

        static void Refresh()
        {
            Menu.SetChecked(EnabledMenu, BattleLog.Enabled);
            Menu.SetChecked(VerboseMenu, BattleLog.Verbose);
        }

        [MenuItem(EnabledMenu, false, Priority)]
        static void ToggleEnabled()
        {
            bool on = !EditorPrefs.GetBool(EnabledKey, true);
            EditorPrefs.SetBool(EnabledKey, on);
            BattleLog.Enabled = on;
            Refresh();
            Debug.Log($"[전투 로그] {(on ? "켰다" : "껐다")}");
        }

        [MenuItem(VerboseMenu, false, Priority + 1)]
        static void ToggleVerbose()
        {
            bool on = !EditorPrefs.GetBool(VerboseKey, false);
            EditorPrefs.SetBool(VerboseKey, on);
            BattleLog.Verbose = on;
            Refresh();
            Debug.Log($"[전투 로그] 타격까지 {(on ? "찍는다" : "안 찍는다")} — " +
                      (on ? "공속 상한이 5회/초라 한 스테이지에 최대 150줄이 나온다" : "몬스터당 요약만"));
        }

        /// <summary>전체를 껐으면 「타격까지」는 눌러도 소용없으니 회색으로 둔다.</summary>
        [MenuItem(VerboseMenu, true, Priority + 1)]
        static bool CanToggleVerbose() => EditorPrefs.GetBool(EnabledKey, true);
    }
}

using System.Collections.Generic;
using System.Reflection;
using Sword.Ui;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Sword.EditorTools
{
    /// <summary>
    /// 메인 씬의 <b>참조가 다 붙었는지</b> 확인한다.
    ///
    /// 빌더가 필드 하나를 안 채우면 컴파일도 통과하고 씬도 열리지만, 돌려 보면
    /// 그 부분만 조용히 안 움직인다 — 화면을 볼 수 없는 배치 작업에서 제일 잡기 어려운 종류다.
    /// 그래서 리플렉션으로 <see cref="MainScreen"/> 의 공개 필드를 전부 훑는다.
    /// </summary>
    public static class SceneCheck
    {
        [MenuItem("검 키우기/메인 씬 점검")]
        public static void Check()
        {
            var scene = EditorSceneManager.OpenScene(MainSceneBuilder.ScenePath, OpenSceneMode.Single);

            MainScreen main = null;
            foreach (var root in scene.GetRootGameObjects())
            {
                main = root.GetComponentInChildren<MainScreen>(includeInactive: true);
                if (main != null) break;
            }

            if (main == null)
            {
                Debug.LogError("[씬 점검] MainScreen 이 씬에 없다");
                return;
            }

            var missing = new List<string>();
            int checkedCount = 0;

            foreach (var field in typeof(MainScreen).GetFields(BindingFlags.Public | BindingFlags.Instance))
            {
                // 색·상수는 참조가 아니다
                if (!typeof(Object).IsAssignableFrom(field.FieldType) &&
                    field.FieldType != typeof(MainScreen.StatRow[])) continue;

                object value = field.GetValue(main);

                if (field.FieldType == typeof(MainScreen.StatRow[]))
                {
                    var rows = value as MainScreen.StatRow[];
                    if (rows == null || rows.Length != Data.Stat.Count)
                    {
                        missing.Add($"{field.Name} (스탯 줄이 {rows?.Length ?? 0}개, 4개여야 한다)");
                        continue;
                    }
                    for (int i = 0; i < rows.Length; i++)
                        CheckRow(rows[i], i, missing, ref checkedCount);
                    continue;
                }

                checkedCount++;
                if (value == null || value.Equals(null)) missing.Add(field.Name);
            }

            var report = new System.Text.StringBuilder();
            report.AppendLine("[씬 점검] " + MainSceneBuilder.ScenePath);
            report.AppendLine($"  참조 {checkedCount}개 확인");

            if (missing.Count == 0) report.AppendLine("  빠진 참조 없음");
            else
            {
                report.AppendLine($"  [오류] 안 붙은 참조 {missing.Count}개:");
                foreach (var m in missing) report.AppendLine("    - " + m);
            }

            // 씬에 카메라와 EventSystem 이 있어야 입력이 산다
            if (Object.FindFirstObjectByType<Camera>() == null)
                report.AppendLine("  [오류] 카메라가 없다");
            if (Object.FindFirstObjectByType<UnityEngine.EventSystems.EventSystem>() == null)
                report.AppendLine("  [오류] EventSystem 이 없다 — 터치가 안 먹는다");

            bool ok = missing.Count == 0;
            if (ok) Debug.Log(report.ToString());
            else Debug.LogError(report.ToString());
        }

        static void CheckRow(MainScreen.StatRow row, int index, List<string> missing, ref int count)
        {
            if (row == null) { missing.Add($"statRows[{index}] 자체가 없다"); return; }

            foreach (var f in typeof(MainScreen.StatRow).GetFields(BindingFlags.Public | BindingFlags.Instance))
            {
                count++;
                object v = f.GetValue(row);
                if (v == null || v.Equals(null)) missing.Add($"statRows[{index}].{f.Name}");
            }
        }
    }
}

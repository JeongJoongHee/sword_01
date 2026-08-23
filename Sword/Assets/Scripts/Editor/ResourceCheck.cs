using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Sword.Data;
using UnityEditor;
using UnityEngine;

namespace Sword.EditorTools
{
    /// <summary>
    /// 리소스 파일 이름이 CSV 값과 맞는지 본다.
    ///
    /// 이름 규칙이 테이블마다 달라서(<c>Bg_1</c> 은 0을 안 채우고 <c>Sword_01</c> 은 채운다)
    /// 눈으로는 놓치기 쉽다. 어긋나면 런타임에 조용히 그림만 안 뜨므로 여기서 먼저 잡는다.
    ///
    /// UI · 사운드는 아직 어느 테이블에도 이름이 정의돼 있지 않다. 그래서 <b>요구하지 않고</b>
    /// 폴더에 무엇이 들어 있는지만 알려 준다. 이름 규칙이 정해지면 그때 검사에 넣는다.
    /// </summary>
    public static class ResourceCheck
    {
        [MenuItem("검 키우기/리소스 점검")]
        public static void Check() => Run(strict: false);

        /// <summary>배치에서 쓰는 판. 빠진 게 있으면 예외를 던져 종료 코드가 0이 아니게 한다.</summary>
        public static void CheckStrict() => Run(strict: true);

        static void Run(bool strict)
        {
            try
            {
                GameTables.Load(LoadTableFromDisk);
            }
            catch (Exception e)
            {
                Debug.LogError($"[리소스] 테이블을 못 읽었다 — {e.Message}");
                if (strict) throw;
                return;
            }

            var report = new StringBuilder();
            report.AppendLine("[리소스] 점검 결과");

            int missing = 0;

            missing += Group(report, "배경", ResourcePaths.BgFolder,
                GameTables.Stage.InOrder.Select(s => s.BgImage).Distinct().ToList());

            missing += Group(report, "몬스터", ResourcePaths.MonsterFolder,
                GameTables.Monster.All.Select(m => m.Image).ToList());

            missing += Group(report, "검", ResourcePaths.SwordFolder,
                GameTables.SwordImage.All.Select(s => s.Image).ToList());

            // 이름 규칙이 없는 폴더는 세기만 한다
            report.AppendLine($"  UI      — 폴더에 {Existing(ResourcePaths.UiFolder).Count}개 " +
                              "(이름 규칙 미정이라 검사하지 않음)");
            report.AppendLine($"  사운드  — 폴더에 {Existing(ResourcePaths.AudioFolder).Count}개 " +
                              "(이름 규칙 미정이라 검사하지 않음)");

            report.AppendLine(missing == 0
                ? "  빠진 것 없음"
                : $"  빠진 것 {missing}개");

            if (missing > 0) Debug.LogWarning(report.ToString());
            else Debug.Log(report.ToString());

            if (strict && missing > 0)
                throw new Exception($"리소스 {missing}개가 없다");
        }

        /// <returns>빠진 개수</returns>
        static int Group(StringBuilder report, string label, string folder, List<string> expected)
        {
            var present = Existing(folder);
            var missing = expected.Where(n => !present.Contains(n)).ToList();
            var extra = present.Where(n => !expected.Contains(n)).ToList();

            report.AppendLine($"  {label,-6} — {expected.Count - missing.Count} / {expected.Count}");

            if (missing.Count > 0)
                report.AppendLine($"    없음: {Join(missing)}");

            if (extra.Count > 0)
                report.AppendLine($"    CSV 에 없는 파일: {Join(extra)}");

            // 0 채우기만 다른 경우를 짚어 준다. 이 프로젝트에서 가장 나기 쉬운 실수다
            foreach (var want in missing)
            {
                var hit = extra.FirstOrDefault(e => Normalize(e) == Normalize(want));
                if (hit != null)
                    report.AppendLine($"    [오타 후보] \"{hit}\" → \"{want}\" 로 바꿔야 한다");
            }

            return missing.Count;
        }

        /// <summary>폴더에 실제로 있는 스프라이트 이름들.</summary>
        static HashSet<string> Existing(string folder)
        {
            string dir = ResourcePaths.AssetsRoot + folder.TrimEnd('/');
            if (!Directory.Exists(dir)) return new HashSet<string>(StringComparer.Ordinal);

            return new HashSet<string>(
                AssetDatabase.FindAssets("t:Sprite", new[] { dir })
                    .Select(AssetDatabase.GUIDToAssetPath)
                    .Select(Path.GetFileNameWithoutExtension),
                StringComparer.Ordinal);
        }

        /// <summary>Bg_01 과 Bg_1 을 같은 것으로 본다.</summary>
        static string Normalize(string name)
        {
            var sb = new StringBuilder(name.Length);
            for (int i = 0; i < name.Length; i++)
            {
                if (name[i] != '0') { sb.Append(name[i]); continue; }
                // 숫자 앞머리의 0만 지운다
                bool leading = i == 0 || !char.IsDigit(name[i - 1]);
                bool digitAfter = i + 1 < name.Length && char.IsDigit(name[i + 1]);
                if (!(leading && digitAfter)) sb.Append(name[i]);
            }
            return sb.ToString();
        }

        static string Join(List<string> names) =>
            names.Count <= 8
                ? string.Join(", ", names)
                : string.Join(", ", names.Take(8)) + $" … 외 {names.Count - 8}개";

        static string LoadTableFromDisk(string name)
        {
            string path = Path.Combine(ResourcePaths.AssetsRoot + "Tables", name + ".csv");
            if (!File.Exists(path))
                throw new CsvException($"{path} 를 찾을 수 없다");
            return File.ReadAllText(path, Encoding.UTF8);
        }
    }
}

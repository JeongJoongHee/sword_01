using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Sword.Data;
using UnityEditor;
using UnityEngine;

namespace Sword.EditorTools
{
    /// <summary>
    /// 테이블 CSV 들여오기·검증. 플레이하지 않고 메뉴에서 바로 돌린다.
    /// </summary>
    public static class TableTools
    {
        const string BackupDirName = "사용한 문서 백업";
        const string RepoCsvPrefix = "@";
        const string ResourceDir = "Assets/Resources/Tables";

        /// <summary>
        /// Assets/Resources/Tables 의 CSV 를 저장소 루트의 「사용한 문서 백업」으로 내보낸다.
        ///
        /// 2026-08-31 에 정본을 뒤집었다 — 예전에는 루트의 @*.csv 가 정본이고 이 메뉴가
        /// 그것을 Resources 로 복사했다. 지금은 Resources 가 정본이라 그 방향이면
        /// 손으로 고친 값을 통째로 날린다. 그래서 방향을 뒤집고 이름도 바꿨다.
        /// </summary>
        [MenuItem("검 키우기/테이블 백업으로 내보내기")]
        public static void ExportBackup()
        {
            string repoRoot = Path.GetFullPath(Path.Combine(Application.dataPath, "..", ".."));
            string srcDir = Path.Combine(Application.dataPath, "Resources", "Tables");
            string dstDir = Path.Combine(repoRoot, BackupDirName);
            Directory.CreateDirectory(dstDir);

            var copied = new List<string>();
            foreach (var name in GameTables.FileNames)
            {
                string src = Path.Combine(srcDir, name + ".csv");
                if (!File.Exists(src))
                {
                    Debug.LogError($"[테이블] 정본이 없다: {src}");
                    return;
                }
                File.Copy(src, Path.Combine(dstDir, RepoCsvPrefix + name + ".csv"), overwrite: true);
                copied.Add(name);
            }

            Debug.Log($"[테이블] {copied.Count}개를 「{BackupDirName}」에 내보냈다: {string.Join(", ", copied)}");
            Validate();
        }

        [MenuItem("검 키우기/테이블 검증")]
        public static void Validate()
        {
            try
            {
                GameTables.Load(LoadFromDisk);
            }
            catch (Exception e)
            {
                Debug.LogError($"[테이블] 읽기 실패 — {e.Message}");
                return;
            }

            var report = new StringBuilder();
            int errors = 0;
            int warnings = 0;

            report.AppendLine("[테이블] 검증 결과");
            report.AppendLine($"  Base 1행 · Enchant 최대 레벨 {GameTables.Enchant.MaxLevel} · " +
                              $"Monster {GameTables.Monster.Count}종 · Stage {GameTables.Stage.Count}행 · " +
                              $"Sword_Image {GameTables.SwordImage.All.Count}구간");

            // 1. Stage 가 가리키는 몬스터가 실제로 있는지
            var missing = new SortedSet<int>();
            foreach (var stage in GameTables.Stage.InOrder)
            {
                foreach (var slot in stage.Normals)
                    if (slot.Exists && !GameTables.Monster.TryGet(slot.MonsterId, out _))
                        missing.Add(slot.MonsterId);
                if (stage.Boss.Exists && !GameTables.Monster.TryGet(stage.Boss.MonsterId, out _))
                    missing.Add(stage.Boss.MonsterId);
            }
            if (missing.Count > 0)
            {
                report.AppendLine($"  [오류] Stage 가 없는 몬스터를 가리킨다: {string.Join(", ", missing)}");
                errors++;
            }

            // 2. 보스가 없는 스테이지
            int noBoss = 0;
            foreach (var stage in GameTables.Stage.InOrder)
                if (!stage.Boss.Exists) noBoss++;
            if (noBoss > 0)
            {
                report.AppendLine($"  [오류] 보스가 없는 스테이지 {noBoss}개");
                errors++;
            }

            // 3. Trim 확인 — 문자열 필드에 앞뒤 공백이 남았는지
            foreach (var m in GameTables.Monster.All)
            {
                if (m.Name != m.Name.Trim() || m.Image != m.Image.Trim())
                {
                    report.AppendLine($"  [오류] Monster {m.Index} 문자열에 공백이 남았다");
                    errors++;
                }
            }

            // 4. 성장 누적합 — CLAUDE.md 에 적힌 실측 수치와 맞는지.
            //    밸런싱으로 CSV 수치를 바꾸면 여기는 당연히 어긋난다. 그때는 경고를 보고 기준값을 갱신할 것.
            warnings += CheckGrowth(report, StatType.Attack, 1, 5501, 46501);
            warnings += CheckGrowth(report, StatType.CriRate, 10, 1010, 5010);
            warnings += CheckGrowth(report, StatType.CriDamage, 100, 145100, 735100);
            warnings += CheckGrowth(report, StatType.AttackSpeed, 10000, 65000, 475000);

            // 5. 만분율 배율이 등배(10000)가 아닌 스테이지 — 지금은 전부 1이라 실 체력이 0.01이 된다
            int oddRate = 0;
            foreach (var stage in GameTables.Stage.InOrder)
                if (stage.Boss.HpRate != Formula.Myriad) oddRate++;
            if (oddRate > 0)
            {
                report.AppendLine($"  [주의] 보스 체력 배율이 등배(10000)가 아닌 스테이지 {oddRate}개 " +
                                  "— 만분율 기준으로는 10000이 등배다. 밸런싱 대상");
                warnings++;
            }

            report.AppendLine($"  오류 {errors} · 주의 {warnings}");

            if (errors > 0) Debug.LogError(report.ToString());
            else if (warnings > 0) Debug.LogWarning(report.ToString());
            else Debug.Log(report.ToString());
        }

        static int CheckGrowth(StringBuilder report, StatType stat, long at0, long at1000, long at3000)
        {
            int max = GameTables.Enchant.MaxLevel;
            long v0 = Formula.StatValue(stat, 0);
            long v1000 = Formula.StatValue(stat, Math.Min(1000, max));
            long vMax = Formula.StatValue(stat, max);

            report.AppendLine($"  {Stat.Korean(stat)} — 0강 {v0} · 1000강 {v1000} · {max}강 {vMax}");

            if (v0 == at0 && v1000 == at1000 && vMax == at3000) return 0;

            report.AppendLine($"    [주의] CLAUDE.md 기준값({at0} / {at1000} / {at3000})과 다르다. " +
                              "밸런싱으로 CSV 를 고쳤다면 기준값을 갱신할 것");
            return 1;
        }

        static string LoadFromDisk(string name)
        {
            string path = Path.Combine(ResourceDir, name + ".csv");
            if (!File.Exists(path))
                throw new CsvException($"{path} 를 찾을 수 없다");
            return File.ReadAllText(path, Encoding.UTF8);
        }
    }
}

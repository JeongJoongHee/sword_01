param([string]$Sp = "$env:TEMP\sword-tests", [switch]$SkipRun)
New-Item -ItemType Directory -Force -Path $Sp | Out-Null
$log = "$Sp\tests.log"; $res = "$Sp\results.xml"
if (-not $SkipRun) {
  Remove-Item $log,$res -ErrorAction SilentlyContinue
  $p = Start-Process "C:\Program Files\Unity Hub\6000.0.81f1\Editor\Unity.exe" -PassThru -Wait -ArgumentList @(
    "-batchmode","-nographics","-runTests","-projectPath","D:\00.Sword_01\Sword",
    "-testPlatform","EditMode","-testResults",$res,"-logFile",$log)
  $errs = @(Select-String -Path $log -Pattern "error CS" | Select-Object -First 20 -ExpandProperty Line)
  if ($errs.Count) { "=== 컴파일 오류 $($errs.Count)건 ==="; $errs; exit 1 }
  if (-not (Test-Path $res)) { "결과 파일 없음 (exit=$($p.ExitCode))"; exit 1 }
}
$doc = New-Object System.Xml.XmlDocument
$doc.Load($res)
$r = $doc.DocumentElement
"total=$($r.GetAttribute('total'))  passed=$($r.GetAttribute('passed'))  failed=$($r.GetAttribute('failed'))  result=$($r.GetAttribute('result'))"
foreach ($tc in $doc.SelectNodes("//test-case[@result='Failed']")) {
  ""; "### " + $tc.GetAttribute('name')
  $f = $tc.SelectSingleNode("failure/message")
  if ($f) { ($f.InnerText -split "`r?`n" | Where-Object { $_ -ne "" } | Select-Object -First 5) -join "`n" }
}

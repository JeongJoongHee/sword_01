# 검 키우기 - 프로젝트 상태 점검
#
# 에디터를 열지 않고 테이블과 리소스 상태를 본다.
# 며칠 만에 돌아왔을 때, 또는 리소스 파일명이 맞는지 확인할 때 쓴다.
#
#   PowerShell 에서:  .\점검.ps1

[Console]::OutputEncoding = [System.Text.Encoding]::UTF8

$unity   = 'C:\Program Files\Unity Hub\6000.0.81f1\Editor\Unity.exe'
$project = Join-Path $PSScriptRoot 'Sword'
$log     = Join-Path $env:TEMP 'sword01-status.log'

# --- 에디터가 열려 있으면 배치가 안 돈다 (프로젝트 잠금은 하나뿐) ---
$running = Get-Process Unity -ErrorAction SilentlyContinue
if ($running) {
    Write-Host ''
    Write-Host '  Unity 에디터가 열려 있다.' -ForegroundColor Yellow
    Write-Host '  프로젝트 잠금은 하나뿐이라 배치가 돌지 않는다. 에디터를 닫고 다시 실행할 것.'
    Write-Host ''
    Write-Host '  (에디터가 열려 있다면 메뉴 "검 키우기 / 전체 점검" 으로 같은 결과를 볼 수 있다)'
    Write-Host ''
    exit 1
}

if (-not (Test-Path $unity)) {
    Write-Host ''
    Write-Host "  Unity 를 찾을 수 없다: $unity" -ForegroundColor Red
    Write-Host '  버전이 바뀌었다면 이 스크립트 위쪽의 $unity 경로를 고칠 것.'
    Write-Host ''
    exit 1
}

Write-Host ''
Write-Host '  점검 중... 1분쯤 걸린다.' -ForegroundColor DarkGray

$unityArgs = @(
    '-batchmode', '-quit', '-nographics',
    '-projectPath', $project,
    '-executeMethod', 'Sword.EditorTools.ProjectStatus.Report',
    '-logFile', $log
)
& $unity @unityArgs
$exit = $LASTEXITCODE

if (-not (Test-Path $log)) {
    Write-Host '  로그가 생기지 않았다. Unity 실행 자체가 실패했다.' -ForegroundColor Red
    exit 1
}

$lines = Get-Content $log -Encoding UTF8

# --- 컴파일 에러가 있으면 그것부터 ---
$compileErrors = $lines | Select-String -Pattern 'error CS' -SimpleMatch
if ($compileErrors) {
    Write-Host ''
    Write-Host '  컴파일 에러' -ForegroundColor Red
    $compileErrors | Select-Object -First 15 | ForEach-Object { Write-Host "    $_" }
    Write-Host ''
    exit 1
}

# --- 보고 블록만 뽑는다. Debug.Log 뒤에 붙는 스택 트레이스는 버린다 ---
function Show-Block {
    param([string[]]$Lines, [string]$Marker)

    $printing = $false
    foreach ($line in $Lines) {
        if (-not $printing) {
            # -like 는 대괄호를 와일드카드 문자 클래스로 읽는다. Contains 를 써야 한다
            if ($line.Contains($Marker)) { $printing = $true } else { continue }
        }
        # 보고 뒤에 붙는 스택 트레이스에서 끊는다
        if ($line -match '^(UnityEngine|Sword\.EditorTools)[\.:]') { break }

        $color = 'Gray'
        if ($line -match '\[오류\]|\[오타 후보\]|없음:') { $color = 'Yellow' }
        if ($line -match '빠진 것 없음|오류 0')          { $color = 'Green'  }
        Write-Host "  $line" -ForegroundColor $color
    }
}

Write-Host ''
Show-Block -Lines $lines -Marker '[테이블] 검증 결과'
Write-Host ''
Show-Block -Lines $lines -Marker '[리소스] 점검 결과'
Write-Host ''

if ($null -ne $exit -and $exit -ne 0) {
    Write-Host "  Unity 종료 코드 $exit" -ForegroundColor Yellow
    Write-Host ''
}

Write-Host '  다음에 할 일은 CLAUDE.md 「이어서 시작하기」 에 있다.' -ForegroundColor DarkGray
Write-Host ''

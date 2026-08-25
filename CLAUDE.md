# 검 키우기 (Sword_01)

방치형 검 강화 + 랭킹 경쟁 모바일 게임. **Unity / Android / 세로 전용 / 1인 개발.**

배경을 터치하거나 방치해서 얻은 강화 주문서로 검을 강화하고, 도전 스테이지를 최대한
멀리 밀어붙이다가, 누적 실패 10회로 검이 파괴되면 그 기록을 랭킹에 등록하고 새 런을
시작한다. 수익 모델은 리워드 광고 2종만(인앱결제 없음).

## 이어서 시작하기

> **마지막 작업 2026-08-25 · 이 프로젝트는 며칠씩 끊어서 진행한다. 세션을 새로 열면 여기부터 읽을 것.**

### 다음 세션에 할 일

**바로 C단계(메인 UI)다.** 로직도 리소스도 다 있고 화면만 없다.
시작할 때 **시험대의 화면 구성을 그대로 Unity UI로 옮긴다** — 2026-08-25에 정했다.
임시 리소스는 필요 없다. 진짜 그림이 전부 들어와 있다.

**아직 남은 사용자 몫 두 가지** (C단계를 막지는 않는다)

1. **웹 시험대로 구현분 확인** — https://claude.ai/code/artifact/7de97214-238a-4219-bc3d-8f96410e9564
   A~E 로직을 실제 CSV 그대로 웹에 옮긴 것. 만져 보고 이상한 점을 말해 주기로 했다
2. **기획서 검토** — 산발된 문서 통합과 테이블 규칙 대조

> **몬스터 이름 30종은 내가 그림을 보고 붙였다** (2026-08-25). 마음에 안 들면 말할 것 —
> `@Monster.csv` 의 `Monster_Name` 열만 고치면 되고 코드는 안 건드린다.

> **C단계부터는 왕복이 생긴다.** 나는 APK를 뽑을 수 있어도 화면이 어떻게 보이는지는 모른다.
> 확인 요청은 **"봐 주세요"가 아니라 항목으로** 넘길 것 — 무엇을 눌러서 무엇이 보이면 통과인지.

**사용자 몫 전체 목록** → https://claude.ai/code/artifact/6e399c10-5d2a-4f66-afea-e403922574fa
막는 순서대로 정리돼 있고 리소스 넣을 경로와 이름 규칙도 거기 있다.

### 지금까지 한 일

| | 무엇 | 상태 |
|---|---|---|
| 1 | 기획 문서 3종 + CSV 5종 대조 → 수정 32건 확정 → 다섯 곳 반영 | 체크리스트 37/37 |
| 2 | Unity 프로젝트 생성 · 세로 고정 · Android 전환 | 끝 |
| 3 | **테이블 로더** — 「테이블 로더」 | 배치 검증 통과 |
| 4 | **리소스 받을 판** — 폴더 · 자동 임포트 · 이름 점검기. 「리소스」 | 끝 |
| 5 | **A~E단계 게임 로직** — 「게임 로직」 | 테스트 **106개 통과** |
| 6 | **리소스 전량 투입** — 배경 50 · 몬스터 30 · 검 10 | 그림 90장 전부 |
| 7 | **UI 규약 확정** — 만능 프레임 1장 · 이름 규칙 · 9-slice 경계 자동화 | 「리소스」 · `decisions.md` §7 |

A 강화 · B 주문서 획득 · D 전투/검 파괴/초기화 · E 저장/오프라인 보상.
C(UI)만 건너뛰었다 — 화면은 사람 눈이 있어야 해서 뒤로 미뤘다.

**2026-08-24에 확정한 것 3건** (자세한 이유는 `docs/decisions.md` §5)

- 스테이지 번호 1 = Stage Index 100000
- 상한·전역 상수는 `Base.csv` 열로 — `Cap_Cri_Rate` `Cap_Attack_Speed` `Break_Fail_Cnt` `Off_Max_Sec`
- 테이블 명세서의 낡은 설명 2건 수정 (`Down_Rate` / `Enchant_Down_Value`)

**2026-08-25에 확정한 것** (`docs/decisions.md` §6)

- **몬스터를 11종 → 30종으로.** 100스테이지 구간마다 6종(일반 5 + 보스 1).
  들어온 그림 이름(`Mon_100_01`)에 CSV를 맞췄다. Stage.csv 500행의 몬스터 Id도 구간별로 갈았다
- **패널·버튼은 9-slice 한 장(`Frame_b14`)으로.** 시험대 화면에 그림으로 된 UI가 없어서다
- **UI 이름 규칙 확정** — `UiSprites.cs` 가 정본. 점검기가 이제 UI도 검사한다
- **9-slice 경계는 파일 이름에** — `_b14` 를 임포트가 읽어 넣는다

### 남은 단계

| 단계 | 막는 것 |
|---|---|
| **C 메인 UI** | 없음. 바로 갈 수 있다 |
| **F 랭킹** | **사용자** — Unity Cloud 프로젝트 ID · 리더보드 ID. 계정 복구 수단도 미결정 |
| **G 광고** | **사용자** — Unity Ads 게임 ID · 배치 ID 2개 |
| **H 밸런싱** | C~E가 화면에 붙은 뒤 |
| **I 출시** | 키스토어 · Play Console — 전부 사용자 |

### 매번 걸리는 것

- **에디터가 닫혀 있어야 한다.** 배치 실행도 `ProjectSettings/*.asset` 수정도 전부 실패한다.
  사용자가 "에디터 닫았다"고 하면 바로 배치를 돌릴 수 있다
- **리소스 제작은 사용자 몫이다.** 이름 바꾸기·크기 맞추기 같은 기계적인 일도 포함해서
  직접 하기로 했다. 대신 해 주겠다고 나서지 말 것 (2026-08-24 확인)
- 커밋은 요청 시. 현재 `main`에 있고 **origin에는 안 올렸다**

### 밸런스는 나중, 구조는 지금

현재 CSV의 수치는 **전부 가데이터다.** 스테이지 난이도가 500행 내내 같고, 치확 상한에
도달할 수 없고, 오프라인 12시간 보상이 게임 하나를 끝내버리는 것 — 전부 알고 있으며
**게임이 돌아간 뒤에 고치기로 확정했다.**

**그러므로 밸런스를 이유로 구현을 멈추지 말 것.** 대신 **수치를 코드에 박으면 안 된다.**
제한 시간 30초, 방치 5초, 하락 폭 1 같은 값은 전부 CSV에서 읽어야 나중에 교체가 된다.

---

## 문서

| 파일 | 내용 |
|---|---|
| `docs/decisions.md` | **결정 기록.** 확정된 규칙은 여기가 정본 |
| `Sword/` | Unity 프로젝트 (Universal 2D · Unity 6000.0.81f1) |
| `@검 키우기_기획명세.pdf` | 기획명세 v1.0. 편집 원본은 `검 키우기_클로드_내용 추가.docx` |
| `@검키우기_기획서.pdf` | 화면 구성·플로우 (6p). 편집 원본은 `검키우기_기획서.pptx` |
| `@Table_Specification.pdf` | 테이블 컬럼 명세. 편집 원본은 `Table_Specification.xlsx` |
| `@Base / @Enchant / @Monster / @Stage / @Sword_Image .csv` | 실제 데이터 5종 |
| `검키우기_문서수정목록.html` | 수정 작업 목록 32건. **체크리스트 37/37 완료** |
| `검키우기_작업분담.html` | **진행 방식과 역할 분담.** A~I 단계, 매 세션 절차, 위험 목록 |
| `검키우기_리소스목록.html` | 리소스 119개 체크리스트. 수량·크기·제작 순서 |
| `검키우기_몬스터도감.html` | 몬스터 30종 그림+이름. 위 아티팩트와 같은 내용 |
| `검키우기_패널버튼.html` | 9-slice 설명과 UI 규약. 위 아티팩트와 같은 내용 |
| `검키우기_제작현황.html` | 전체 현황 한 장. 그림 썸네일이 박혀 있어 1.5MB |
| `점검.ps1` | 에디터 없이 테이블·리소스 상태 확인 |
| `run-tests.ps1` | 에디터 없이 EditMode 테스트 실행. 통과/실패 수와 실패한 테스트 이름만 찍는다 |
| `부족한 부분 수정.docx` | 32건에 대한 사용자 답변 원본 |

### 웹 문서

| 무엇 | 링크 |
|---|---|
| **검 키우기 시험대** — A~E 로직을 실제 CSV 그대로 옮긴 플레이 가능한 데모. 굴림값이 찍히는 판정 로그 포함 | https://claude.ai/code/artifact/7de97214-238a-4219-bc3d-8f96410e9564 |
| **내 손이 필요한 일** — 사용자 몫 체크리스트. 외부 계정 발급 절차와 리소스 넣을 경로 | https://claude.ai/code/artifact/6e399c10-5d2a-4f66-afea-e403922574fa |
| **몬스터 도감** — 30종 스프라이트 + 새로 붙인 이름. 이름 검토용 | https://claude.ai/code/artifact/6513584c-1a81-4125-9340-8496a2f666fe |
| **제작 현황** — 그림 95장·로직·테스트·테이블·커밋을 한 장에. 저장소에서 그대로 뽑았다 | https://claude.ai/code/artifact/df2cdf12-b381-4b53-a87a-c4dac57a13fe |
| **패널과 버튼 만들기** — 9-slice 원리와 UI 규약. 늘려 보는 견본 포함 | https://claude.ai/code/artifact/125906c2-d31d-40ac-8d78-0df2450d8e75 |
| 2차 검토 리포트 (2026-08-17) | https://claude.ai/code/artifact/dcdc22eb-e747-428e-8ca1-37c60dc32bc1 |


> 1차 검토 문서(`검키우기_설계점검.html`)는 삭제됨. 그 문서의 "0~999강 성공률 100%",
> "성공률+하락률이 항상 100%"는 사실과 다르므로 다시 참조하게 되더라도 신뢰하지 말 것.

### 정본은 CSV다

기획명세 §4의 옛 스키마(`hpGrowthRate` / `monsterCount` / `failType` 등)는 **폐기 확정**.
컬럼 정의는 `Table_Specification.xlsx`, 값은 CSV가 정본이다.

---

## 데이터 테이블 규약

- 모든 확률·배율은 **만분율**. `10000 = 100%`, `10 = 0.1%`
- 판정은 **정수 비교**로: `Random.Range(0, 10000) < Suc_Rate`
  → 중간에 float를 거치면 오차가 누적돼 "성공률 100%인데 실패"가 나온다.
  float 변환은 화면에 표시할 때만
- Index 체계 — Enchant 10만대(스탯별 +10만), Stage `100000~100499`
- **Monster Index = 5000 + 구간 + 슬롯.** 100스테이지 구간마다 6종(일반 5 + 보스 1) —
  `5100~5105`(1~100스테이지) … `5500~5505`(401~500). `_06`이 그 구간의 보스다
- **스테이지 번호 1 = Stage Index 100000.** `bestStage = 0`이면 도전 스테이지는 1이다
- **상한·전역 상수는 `Base.csv`에 있다** — `Cap_Cri_Rate` 8000 · `Cap_Attack_Speed` 50000 ·
  `Break_Fail_Cnt` 10 · `Off_Max_Sec` 43200. 코드에 박지 않는다
- 수치 타입은 **double / long**. int(약 21억)로는 부족하다
- **Enchant 구간은 스탯별 레벨로 조회한다.** 4스탯 합계가 아니다

### 파서 주의사항

- CSV 5개 **전부 UTF-8 BOM**이 붙어 있다
- 헤더는 5개 파일 모두 `Index`로 통일되어 있고 `Table_Specification.xlsx`와도 일치한다
- 전 필드 **Trim 필수** (과거에 `Werewolf ` 같은 후행 공백이 있었다)

### 테이블 요약

| 테이블 | 행수 | 핵심 컬럼 |
|---|---|---|
| Base | 1 | 4스탯 기본값 + `Cap_Cri_Rate` `Cap_Attack_Speed` `Break_Fail_Cnt` `Off_Max_Sec` |
| Enchant | 120 | `Stat`(4종) × `Start_Lv`~`End_Lv`(0~2999, 100단위) / `Enchant_Value` `Enchant_Down_Value` `Suc_Rate` `Down_Rate` `Need_Cnt` |
| Monster | 30 | `Monster_Type`(1=일반, 2=중간보스 예약, 3=보스) `Monster_Hp` `Monster_Def` |
| Stage | 500 | `Bg_img`(문자열 `Bg_N`) `Touch_Scroll` `Off_Scroll` `Off_Delay` / 일반몹 슬롯 5 + 보스 1 / `Limit` |
| Sword_Image | 10 | 강화 수치(4스탯 합) 구간별 검 이미지 |

---

## 에디터 없이 Unity 돌리기

**2026-08-23 실측 확인.** 에디터를 띄우지 않고 컴파일·에디터 스크립트 실행·로그 회수가 된다.

```
"C:\Program Files\Unity Hub\6000.0.81f1\Editor\Unity.exe" \
  -batchmode -quit -nographics \
  -projectPath "D:\00.Sword_01\Sword" \
  -executeMethod Sword.EditorTools.TableTools.Validate \
  -logFile <로그 경로>
```

- 에셋 갱신 4.8초 + 스크립트 컴파일 1.5초. 왕복 1분 안쪽이라 반복해도 부담이 없다
- 로그에서 `error CS` 를 grep 하면 컴파일 결과를 바로 알 수 있다
- Android SDK · NDK · OpenJDK 전부 설치돼 있어 **디버그 APK 빌드도 가능**
- **프로젝트 잠금은 하나뿐이다.** 에디터가 열려 있으면 배치 실행이 실패한다.
  작업을 넘기기 전에 에디터를 닫을 것
- **씬·프리팹은 손으로 만들지 않고 `[MenuItem]` 빌더 스크립트로 생성한다.**
  `.unity` 는 git 병합이 안 되지만 빌더 스크립트는 병합도 diff 도 된다

### EditMode 테스트도 배치로 돈다

```
"C:\Program Files\Unity Hub\6000.0.81f1\Editor\Unity.exe" \
  -batchmode -nographics -runTests \
  -projectPath "D:\00.Sword_01\Sword" \
  -testPlatform EditMode \
  -testResults <결과 xml 경로> -logFile <로그 경로>
```

- **`-runTests` 에는 `-quit` 를 붙이지 않는다.** 테스트가 끝나기 전에 에디터가 죽는다
- 결과는 NUnit XML. `<test-run>` 의 `total` / `passed` / `failed` 만 보면 된다
- 로그 콘솔은 한글이 깨져 보이지만 **파일 자체는 UTF-8로 멀쩡하다.** 숫자만 읽으면 된다

### 어셈블리 구성

테스트 어셈블리는 Unity의 기본 어셈블리(`Assembly-CSharp`)를 참조할 수 없다.
그래서 게임 코드를 asmdef로 갈라 뒀다.

| asmdef | 범위 |
|---|---|
| `Assets/Scripts/Sword.Runtime.asmdef` | `Data/` `Game/` — 게임 코드 전부 |
| `Assets/Scripts/Editor/Sword.Editor.asmdef` | 에디터 메뉴·임포트 규칙. Editor 전용 |
| `Assets/Tests/EditMode/Sword.Tests.EditMode.asmdef` | 테스트. Editor 전용 |

**`Scripts/` 아래에 새 폴더를 만들면 자동으로 `Sword.Runtime` 에 들어간다.**
에디터 전용 코드는 반드시 `Scripts/Editor/` 아래에 둘 것 — asmdef 안에서는
"Editor 라는 이름의 폴더" 규칙이 통하지 않는다.

## 테이블 로더

`Sword/Assets/Scripts/Data/` — CSV 5종을 읽어 메모리에 올리는 층. **이미 검증까지 끝났다.**

| 파일 | 역할 |
|---|---|
| `Csv.cs` | 최소 CSV 파서. BOM 제거 · CRLF/LF · 전 필드 Trim · 따옴표 필드 |
| `StatType.cs` | 4스탯 enum + CSV 문자열 ↔ enum 변환 |
| `BaseTable.cs` `EnchantTable.cs` `MonsterTable.cs` `StageTable.cs` `SwordImageTable.cs` | 테이블별 자료구조 |
| `GameTables.cs` | 5종을 들고 있는 정적 진입점. UnityEngine 비의존 |
| `GameTables.Unity.cs` | `Resources.Load` 로 읽는 쪽. `GameTables.EnsureLoaded()` |
| `Formula.cs` | 확정된 계산식(성장 누적합 · 몬스터 실 스탯 · 기본 피해 · 만분율 판정) |

- **CSV 정본은 저장소 루트의 `@*.csv`.** `Sword/Assets/Resources/Tables/`의 것은 사본이다.
  원본을 고치면 에디터 메뉴 **`검 키우기 / 테이블 다시 들여오기`** 로 갱신할 것
- **`검 키우기 / 테이블 검증`** — 참조 무결성·보스 누락·Trim·성장 누적합을 한 번에 확인
- Enchant는 로드 시점에 **스탯별 레벨 배열로 펼쳐지고 누적합이 미리 계산된다.**
  `Formula.StatValue(stat, lv)`는 O(1). 구간 검색도 Σ 루프도 런타임에 없다
- 값이 이상하면 조용히 0을 돌려주지 않고 **파일·줄번호·열 이름을 붙여 예외를 던진다**
- **스테이지 번호 ↔ Index 매핑은 `StageTable`이 안다.** `ByNumber(1)` = Index 100000.
  100000을 코드에 박지 않고 CSV 첫 Index에서 읽으며, Index가 1씩 이어지는지 로드할 때 검사한다
- **`Base.csv`는 이제 전역 값 테이블이다** — 0강 스탯 4종에 더해 `Cap_Cri_Rate`
  `Cap_Attack_Speed` `Break_Fail_Cnt` `Off_Max_Sec` 가 들어 있다.
  상한 적용은 `Formula.EffectiveStatValue` / `Formula.IsCapped`

## 게임 로직 (A~E단계)

`Sword/Assets/Scripts/Game/` — **완료. EditMode 테스트 106개 통과 (2026-08-24).**
UnityEngine에 기대는 것은 저장(`JsonUtility` · 파일)뿐이고 나머지는 전부 순수 로직이다.

| 파일 | 단계 | 역할 |
|---|---|---|
| `PlayerState.cs` | A | 저장되는 상태 전부. `ResetForNewRun()`이 검 파괴 시 초기화 |
| `EnchantService.cs` | A | 강화 판정 한 번. `Try(state, stat, random, modifiers)` |
| `IRandomSource.cs` | A | 난수원 인터페이스 + `SystemRandomSource` |
| `HoldRepeater.cs` | A | 길게 누르기 연속 강화 타이머 |
| `Progress.cs` | B | "지금 몇 스테이지인가"의 유일한 답 |
| `ScrollIncome.cs` | B | 배경 터치 · 방치 틱 · 오프라인 보상 계산 |
| `CombatStats.cs` | D | 상한이 적용된 전투 스탯 |
| `Battle.cs` | D | 스테이지 도전 한 번 |
| `Run.cs` | D | 도전 결과 반영 · 검 파괴 · 초기화 |
| `SaveCodec.cs` | E | AES 암호화 + 변조 감지 |
| `SaveStore.cs` | E | 저장 위치와 시계. 테스트가 갈아 끼운다 |
| `SaveSystem.cs` | E | 저장 · 읽기 · 오프라인 경과 시간 |

### 화면이 붙일 자리

전역 싱글턴을 안 만들었다. **화면이 `PlayerState` 하나를 들고 각 서비스에 넘긴다.**

```csharp
var save   = new SaveSystem();              // 기본값 = 실제 파일 + 실제 시계
var load   = save.Load();
var state  = load.State;
ScrollIncome.GrantOffline(state, load.OfflineSeconds);   // 돌아오신 것을 환영합니다

var rng    = new SystemRandomSource();
var income = new ScrollIncome();            // 방치 틱 누적을 들고 있다

income.Touch(state);                        // 배경 터치
income.Tick(state, Time.deltaTime);         // 매 프레임
EnchantService.Try(state, stat, rng);       // 강화 버튼

var battle = Run.Challenge(state, rng);     // 도전 버튼
battle.Tick(Time.deltaTime);                // 전투 중 매 프레임
var outcome = Run.Finish(state, battle);    // 끝나면

save.Save(state);                           // OnApplicationPause(true)
```

### 알아 둘 것

- **결과는 항상 값으로 돌아온다.** `EnchantResult` · `BattleTick` · `RunOutcome` ·
  `LoadResult`. 연출은 이것만 보면 되고 내부를 들여다볼 필요가 없다
- **하락 판정은 실패 안에서 한 번 더 굴린다.** 실제 하락 확률은 (1 − 성공률) × 하락률이지
  `Down_Rate` 그대로가 아니다. 난수는 성공 시 1번, 실패 시 2번 소비된다
- **`Run.Finish`는 검이 부서지면 그 자리에서 초기화까지 한다.** 랭킹 등록 화면을 띄운 뒤로
  미루면 "취소했더니 초기화가 안 됐다"가 나온다. 올릴 점수는 `RunOutcome.Score`로 들고 나간다
- **누적 시간에서 간격을 빼는 while 루프**를 세 곳이 같은 방식으로 쓴다 —
  `HoldRepeater` · `ScrollIncome.Tick` · `Battle.Tick`. 전부 프레임당 상한이 있고,
  상한에 걸리면 밀린 몫을 **버린다**(다음 프레임으로 넘기면 폭주가 이어진다)
- 광고 버프는 `EnchantModifiers.Ad`(하락률 −500) 와 `ScrollModifiers.Ad`(주문서 ×2).
  이 둘만 아직 CSV에 열이 없는 상수다 — 흔들리기 시작하면 Base.csv로 옮길 것
- 세이브 암호화는 **난독화지 보안이 아니다.** 열쇠가 앱에 같이 들어간다.
  목적은 파일을 열어 숫자를 고치는 것을 막고 깨진 세이브를 알아채는 것
- **깨진 세이브는 예외를 안 던지고 새 상태를 돌려준다.** 왜 그랬는지는 `LoadResult.Status`에 있다

### 테스트가 잠가 둔 것

`Sword/Assets/Tests/EditMode/`. **확률·수치를 테스트에 적지 않고 CSV에서 읽어 비교한다** —
밸런싱으로 수치를 바꿔도 규칙이 유지되는지 그대로 검증된다.

| 파일 | 잠근 것 |
|---|---|
| `EnchantTests` | 0~99강 확정 성공 · 100~999강 유지 · 1000강부터 하락(4스탯 전부) · 주문서 소모 · 최대 레벨 · 광고 버프 경계 · 정수 비교 |
| `PlayerStateTests` | 초기화 범위 표 · 강화 수치 합 · 망가진 저장값 복구 · **실측 수치 12종 재현** |
| `HoldRepeaterTests` | 첫 뜸 · 간격 · 프레임률 독립 · 상한과 폭주 방지 |
| `ScrollIncomeTests` | 스테이지↔Index 왕복 · 도전 스테이지 계산 · 터치/방치 획득 · 광고 ×2 · 오프라인 상한 · long 넘침 |
| `BattleTests` | 순차 등장 · 빈 슬롯 · 보스 순서 · **오버킬 이월 없음** · 제한 시간 · 공속 상한 5.0/s · 치명타 발동 시에만 · 검 파괴와 초기화 · **한 런 통짜 시뮬레이션** |
| `SaveSystemTests` | 저장 왕복(메모리·실파일) · 평문 노출 없음 · 변조 거절 · 미래 판 거절 · **시계를 되돌려도 보상 없음** · 앱을 죽였다 켜는 흐름 |

**돌리는 법** — 저장소 루트의 `run-tests.ps1`. 에디터가 닫혀 있어야 한다.
컴파일 오류가 있으면 오류만, 없으면 통과/실패 수와 실패한 테스트 이름을 찍는다.

## 확정된 계산식

### 성장 — 누적합이다

```
스탯값 = Base 테이블의 Stat_() + Σ(lv = 0 … L−1) Enchant_Value(lv)
```

4개 스탯 모두 동일. Σ 없이 문자 그대로 구현하면 공격력 최대치가 31이 된다.

### 몬스터 실 스탯 — 만분율 배율

```
최종 Hp  = Monster 테이블 Monster_Hp  × Stage 테이블 Monster_NN_Hp  ÷ 10000
최종 Def = Monster 테이블 Monster_Def × Stage 테이블 Monster_NN_Def ÷ 10000
```

Boss도 동일. **Stage.csv의 배율이 현재 전부 `1`이라 최종 체력이 0.01이 된다** —
만분율 기준으로는 `10000`이 등배다. 밸런싱 때 반드시 손볼 것.

### 피해

```
기본피해 = max(1, 공격력 − 몬스터 방어력)
치명타 발생(확률 = Cri_Rate) 시에만 × (1 + Cri_Damage)

기댓값 DPS = max(1, ATK − DEF) × (1 + CRI × CRD) × SPD
클리어 조건 = 몬스터 총 체력 / DPS ≤ Limit
```

치명타는 **발동 시에만** 배율이 곱해진다. 상시 적용이면 치확 스탯이 무의미해진다.

### 강화 판정

```
성공 → 선택한 스탯 레벨 +1
실패 → Down_Rate 판정 → 하락이면 선택 중인 스탯 레벨을 Enchant_Down_Value만큼 차감 (0 미만 금지)
                     → 아니면 유지
주문서는 Need_Cnt만큼 소모 (성공·실패 무관)
```

현재 테이블 기준으로 0~99강은 확정 성공, 100~999강은 성공·유지, 1000강부터 성공·하락이다.
단 이건 **테이블이 만들어내는 결과**이지 코드에 박을 규칙이 아니다.

### 광고 버프

```
Down_Rate = max(0, Down_Rate − 500)     // 만분율 −500 = −5%p
```

`Suc_Rate`는 건드리지 않는다.

### 전투 진행

- 몬스터는 **한 번에 1마리씩** 노출. `Monster_01_Id` → `05_Id` 순차, Id가 `0`이면 없음 처리
- 일반 몬스터 전멸 후 **보스 1마리**
- 1마리씩 나오므로 **오버킬 이월은 발생하지 않는다**
- 500스테이지를 넘으면 **도전 버튼을 잠근다**

### 런 종료

| 초기화 | 유지 |
|---|---|
| 4스탯 레벨 · 강화 수치 · 최고 스테이지 · **보유 주문서** · 누적 실패 | 아이디 · `runCount` |

랭킹 등록을 **취소해도 초기화는 진행**된다. 도전 실패 페널티는 **카운트 +1뿐**,
스테이지 클리어 보상은 **없다**(보상은 주문서 획득량 증가로만).

### 랭킹

score 하나만 올리고 **동점은 같은 순위**로 둔다. 아이디 중복은 **허용**
(Cloud Save로는 전역 중복 검사가 원리적으로 불가능 → 중복 검사 UI·플로우 전부 삭제).

---

## 실측 수치 (2026-08-23 · 실제 로더가 실제 CSV에서 재현 확인)

| 스탯 | 0강 | 1,000강 | 3,000강 |
|---|---|---|---|
| 공격력 | 1 | 5,501 | 46,501 |
| 치명타 확률 | 0.1% | 10.1% | **50.1%** (상한 80%에 도달 못 함) |
| 치명타 피해 | 1% | 1,451% | 7,351% |
| 공격속도 | 1.0/s | 6.5/s | 47.5/s (**845강**에서 상한 5.0/s) |

- 3000강 DPS — 공속 상한 미적용 8,360만/s, 상한 적용 880만/s
- 4스탯 만강 기대 비용 **317,740장** (`T(L) = (Need_Cnt + 하락률 × T(L−1)) / 성공률`)
- 오프라인 12시간 보상 = 8,640틱 × 50 = **432,000장** → 한 번에 만강 비용을 넘는다
- `Enchant_Down_Value`는 120행 전부 `Enchant_Value`와 같은 값

**전부 가데이터다.** 위 이상 징후는 구현 후 밸런싱에서 해결하기로 확정됨.

---

## 미결정 — 작업 전 반드시 확인

- 계정 복구 수단 (기기 변경 시) — 기획명세 §9에 미정으로 남아 있음. F단계를 막는다
- 광고 버프 −500 / ×2 와 연속 강화 간격 0.1초를 CSV로 옮길지.
  지금은 코드 상수다. **값이 흔들리기 시작하면 Base.csv로 옮길 것**
- 사운드 파일 이름 규칙 (UI 는 2026-08-25에 정해졌다)

---

## 남은 화면 작업에서 잡을 것 (C단계)

로직 쪽 주의사항은 이미 코드에 반영됐다. 여기 남은 것은 **화면을 붙일 때** 걸리는 것들이다.

- 1080×1920 세로 고정, Canvas Scaler Match 0.5, Safe Area 전 화면 적용
- 배경 터치 영역과 강화 버튼의 입력 충돌(길게 누르기 중 배경 터치 판정)을 초기에 정리
- 숫자 축약 표기 K / M / B / T → aa, ab, ac …
- **연출은 실제 타격 횟수와 분리한다.** `BattleTick.Attacks`가 한 프레임에 여러 대일 수 있으므로
  이펙트·사운드는 프레임당 1회만 재생할 것
- `OnApplicationPause(true)` 에서 `SaveSystem.Save(state)` 를 부르는 것을 잊지 말 것.
  안드로이드는 `OnApplicationQuit` 없이 죽는 일이 흔하다

---

## 리소스

**필요 목록 119개는 `검키우기_리소스목록.html`에 있다.** 수량·크기·제작 순서·Unity 임포트 설정까지.
(2026-08-25에 107 → 119. 몬스터가 11 → 30으로 늘고 UI 9-slice가 8 → 1로 줄었다.
그림 90장은 다 들어왔고 **C단계에 남은 건 아이콘 3개**(`Scroll` `Timer` `Fail`)와 폰트다.)

### 폴더

```
Sword/Assets/Resources/
  Tables/            CSV 5종 (사본. 정본은 저장소 루트의 @*.csv)
  Sprites/Bg/        Bg_1 … Bg_50          1280×2160
  Sprites/Monster/   Mon_100_01 … Mon_500_06   512² (보스도 512²)
  Sprites/Sword/     Sword_01 … Sword_10   512×1024
  Sprites/UI/        Frame_b14 · Attack · Scroll …   UiSprites.cs 가 정본
  Audio/             이름 규칙 미정
```

**파일명은 CSV 값 그대로.** 배경은 `Bg_1`처럼 0을 안 채우고 검·몬스터는 `Sword_01`
`Mon_100_01`처럼 채운다. 어긋나면 런타임에 조용히 그림만 안 뜬다.

### 들어온 것 (2026-08-25 · 리소스 점검 통과)

| 폴더 | 개수 | 비고 |
|---|---|---|
| `Sprites/Bg/` | **50 / 50** | `Bg_1` … `Bg_50` |
| `Sprites/Monster/` | **30 / 30** | `Mon_100_01` … `Mon_500_06`. 전부 512² |
| `Sprites/Sword/` | **10 / 10** | `Sword_01` … `Sword_10` |
| `Sprites/UI/` | **5 / 8** | 스탯 아이콘 4 + 만능 프레임 `Frame_b14`. `Scroll` `Timer` `Fail` 이 남았다 |
| `Audio/` | 0 | 아직 없다. 이름 규칙도 미정 |

저장소 루트 `검 리소스/`는 **작업 원본**이다. Unity 안의 것이 정본이니 여기를 보고 판단하지 말 것.

> 몬스터 그림에는 크기로 보스를 구분하는 표시가 없다(전부 512²).
> **`_06` 이 그 구간의 보스**라는 것은 Monster.csv 의 `Monster_Type` 3 으로만 알 수 있다.

### UI 이름 규칙 (2026-08-25 확정)

UI 는 CSV 에 없어서 **`Scripts/Data/UiSprites.cs` 가 이름의 정본**이다.

- 스탯 아이콘 `Attack` `Cri_Rate` `Cri_Damage` `Attack_Speed` —
  **`Enchant.csv` 의 `Stat` 열 값과 글자 그대로 같다**
- 나머지는 PascalCase 한 낱말: `Scroll` `Timer` `Fail` `Rank` `Close` `Check` `Logo` `Ad_Down` `Ad_X2`
- 9-slice 는 경계값을 뒤에: `Frame_b14`

**패널·버튼은 `Frame_b14` 한 장뿐이다.** 흰색이라 `Image.color` 로 색을 입혀 버튼·도전·
스탯 줄·팝업을 전부 만든다. 속이 위→아래 그라데이션이고 테두리만 흰색이라 색 하나로
「밝은 속 + 더 밝은 테두리」가 나온다. 자세한 이유는 `docs/decisions.md` §7.

`UiSprites.Required` 는 점검기가 빠진 것으로 세고, `Later`(F·G단계) 는 알려만 준다.

### 넣으면 알아서 되는 것

- **임포트 설정은 자동이다** (`AssetImportRules.cs`). 폴더에 따라 최대 크기 · ASTC 포맷 ·
  알파 · 메시 타입이 잡힌다. 손으로 조정한 파일은 다시 임포트해도 덮어쓰지 않는다
- **9-slice 경계도 자동이다.** 파일 이름 끝의 `_b14` 를 읽어 넣는다 (`Toast_b8-20-8-6` 이면 왼-위-오-아래).
  이 값만은 손으로 조정한 것보다 우선한다 — 바꾸려면 파일 이름을 바꾼다.
  **다만 `Image Type` 을 `Sliced` 로 두는 것은 화면에 놓을 때 손으로 해야 한다**
- **오디오도 자동** — 모노 · Vorbis · Decompress on Load
- 경로 규칙은 `ResourcePaths.cs` **한 곳**에만 있다. 런타임 로더와 점검기가 둘 다 여기를 본다
- 런타임에서 꺼낼 때는 `SpriteBank.Background("Bg_1")`. 없으면 예외가 아니라 null + 경고 한 번

### 에디터 메뉴

| 메뉴 | 하는 일 |
|---|---|
| `검 키우기/테이블 다시 들여오기` | 루트 `@*.csv` → `Resources/Tables/` 복사 후 검증 |
| `검 키우기/테이블 검증` | 참조 무결성 · 보스 누락 · Trim · 성장 누적합 |
| `검 키우기/리소스 점검` | CSV 이름 ↔ 실제 파일 대조. **0 채우기 오타를 짚어 준다** |
| `검 키우기/임시 리소스 생성 (없는 것만)` | 단색 임시 그림 71개. 있는 파일은 안 건드린다 |
| `검 키우기/임시 리소스 지우기` | 위에서 만든 것만 지운다 |
| `검 키우기/전체 점검` | 테이블 검증 + 리소스 점검을 한 번에 |

**에디터를 열지 않고 보려면 저장소 루트의 `점검.ps1` 을 실행한다.**
테이블 상태와 빠진 리소스 목록을 한 번에 찍어 준다. 1분쯤 걸린다.
에디터가 열려 있으면 그렇다고 알려 주고 멈춘다.

> **임시 리소스를 깔면 점검기의 "없음" 목록이 가려진다.** 진짜 그림을 만드는 동안에는
> 깔지 않는 편이 남은 일이 보인다. 게임을 굴려 봐야 할 때만 깔 것.

---

## 작업 규칙

- 이 파일은 **매 세션 자동으로 읽힌다.** 짧게 유지하고, 길어지는 규약은 `docs/`로 빼고 여기서 가리킬 것
- 결정이 나면 **미결정 섹션에서 지우고 위쪽 규약·계산식으로 옮긴다.** 이유는 `docs/decisions.md`에 남긴다
- 문서 수정은 **다섯 곳을 함께 본다** — 기획명세 `.docx` / 기획서 `.pptx` / 테이블 명세서 `.xlsx` /
  해당 `.csv` / 이 파일. **한 곳만 고치면 문서가 다시 어긋난다. 이게 이 프로젝트의 원래 문제였다**
- 기획 문서와 CSV가 어긋나면 **임의로 판단하지 말고 물어볼 것**
- 커밋은 요청 시 수행. 밸런스 수치 변경은 반드시 별도 커밋으로 분리

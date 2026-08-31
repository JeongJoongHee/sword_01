# 검 키우기 (Sword_01)

방치형 검 강화 + 랭킹 경쟁 모바일 게임. **Unity / Android / 세로 전용 / 1인 개발.**

배경을 터치하거나 방치해서 얻은 강화 주문서로 검을 강화하고, 도전 스테이지를 최대한
멀리 밀어붙이다가, 누적 실패 n회(`Base.csv` 의 `Break_Fail_Cnt` · 현재 **5**)로 검이 파괴되면
그 기록을 랭킹에 등록하고 새 런을
시작한다. 수익 모델은 리워드 광고 2종만(인앱결제 없음).

## 이어서 시작하기

> **마지막 작업 2026-08-31 · 이 프로젝트는 며칠씩 끊어서 진행한다. 세션을 새로 열면 여기부터 읽을 것.**

### 돌아오면 이것부터

> **지금 국면 — 사용자가 혼자 밸런스를 만지고 있다.**
> 고칠 것이 생기면 사용자가 부른다. **먼저 나서서 수치를 바꾸지 말 것.**
> 「무엇이 이상한가」를 듣고 그것만 고친다.

**C단계 화면은 섰고 돌아간다.** `Sword/Assets/Scenes/Main.unity` 를 열고 ▶.
배경 터치 → 주문서 → 강화 → 도전 → 전투 → 검 파괴까지 굴러간다.
화면이 어떻게 보이는지는 `화면 확인/` 의 PNG 4장에 있다(없으면 아래 「화면 찍기」로 다시 찍는다).

**사용자가 밸런스 요청을 들고 오면 — 이 순서로**

1. **어느 테이블·어느 열인지** 먼저 확정한다. 지렛대 표는 `검키우기_밸런스작업.html` 에 있다
2. 고칠 곳은 **`Sword/Assets/Resources/Tables/*.csv` 한 곳뿐이다.** 코드에 수치를 박지 않는다
3. 고친 뒤 **`점검.ps1`**(테이블 검증) → **`run-tests.ps1`**(106개) →
   **`python tools/build_web.py`**(웹판 재생성) 순으로 확인한다
4. **밸런스 수치 변경은 반드시 별도 커밋으로 분리한다.** 코드 변경과 섞지 않는다

**아직 답을 못 받은 것 2건** (물어볼 것)

- **검흔 방향** — 요청서에 «우측 상단에서 좌측 상단». 글자대로면 수평선이라 검흔으로 안 보여서
  **우상 → 좌하 대각선**으로 넣어 뒀다. 이게 맞는지
- **통합 기획서 v2.1의 «10회» 세 곳** — `Break_Fail_Cnt` 가 5이니 «n회(Base.csv 참조)»로
  고쳐야 한다. §2.2 표 · §3.4 · §4.5 의 `n / 10`. 언제 할지

**내 몫으로 남은 것** (사용자가 부르면)

- **배경 블러** — 웹판처럼 배경을 뒤로 물리려면 URP 렌더러 기능이 필요하다. 지금은 어둡게만 했다
- **Dissolve 셰이더** — 소멸이 «투명해지며 커진다» 로만 되어 있다
- **사운드** — 이름 규칙 미정이라 아직 손 못 댐
- **밸런스 시뮬레이터** — 「몇 강이면 몇 스테이지를 깨는가」를 표로 뽑는 도구.
  제안만 해 뒀고 만들지는 않았다. 밸런싱이 길어지면 이게 제일 크게 아낀다

> **화면은 사람 눈이 있어야 한다.** 나는 APK를 뽑을 수 있어도 어떻게 보이는지는 모른다.
> 확인 요청은 **"봐 주세요"가 아니라 항목으로** 넘길 것 — 무엇을 눌러서 무엇이 보이면 통과인지.

> **몬스터 이름 30종은 내가 그림을 보고 붙였다.** 마음에 안 들면 말할 것 —
> `Monster.csv` 의 `Monster_Name` 열만 고치면 되고 코드는 안 건드린다.

### 매번 쓰는 명령

에디터가 **닫혀 있어야** 한다. 프로젝트 잠금은 하나뿐이다.

```
점검.ps1                     테이블 검증 + 리소스 점검
run-tests.ps1                EditMode 106개
python tools/build_web.py    웹판을 새 수치로 다시 만든다
```

**PlayMode 테스트 7건** (씬이 실제로 도는지)

```
Unity.exe -batchmode -nographics -runTests
  -projectPath <저장소>/Sword
  -testPlatform PlayMode -testResults <xml> -logFile <log>
```

**화면 찍기** — `화면 확인/` 에 PNG 4장. `-nographics` 를 빼야 한다

```
... -runTests -testPlatform PlayMode -testFilter Sword.Tests.SceneShot ...
```

### 마지막 확인 상태 (2026-08-31 세션 끝)

- 작업 트리 **깨끗함.** `main` 에 커밋 **16개**, **origin 에는 아직 안 올렸다**
- EditMode **106/106** · PlayMode **7/7**(+찍기 1건은 `-nographics` 에서 건너뜀)
- 메인 씬 점검 **참조 66개 · 빠진 것 없음**
- 테이블 검증 **오류 0 · 주의 1**(보스 체력 배율 — 밸런싱 1순위 대상)
- 리소스 점검 **빠진 것 없음** — 배경 50 · 몬스터 30 · 검 10 · UI 8/8
- 웹판 재생성 확인 (`python tools/build_web.py` → 4.6MB · 주의 0)
- 세이브는 **없는 상태**다(치트 검증하며 지웠다). ▶ 를 누르면 첫 실행으로 시작한다

**남은 일 전체 목록** → https://claude.ai/code/artifact/23e2f52a-642f-47f1-b3d1-25c56d885b18
31건을 당신 몫·내 몫으로 갈라 두고, 무엇이 무엇을 막는지와 **항목별 절차**까지 적어 뒀다.
**여기가 최신이다.**
(옛 «내 손이 필요한 일» 아티팩트는 리소스가 다 들어오기 전 기준이라 낡았다)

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
| 8 | **웹판** — 진짜 리소스·CSV로 굴러가는 게임. **C단계 시안** | `검키우기_웹판.html` |
| 9 | **리소스 완결** — 검 투명 처리 · 아이콘 3 · 한글 폰트 2 (사용자) | 점검 **빠진 것 없음** |
| 10 | **웹판 생성 스크립트화 + 수정 요청 9건 반영** | `tools/build_web.py` |
| 11 | **C단계 메인 화면** — 씬 빌더 · 한글 TMP · 연출 · PlayMode 테스트 | **돌아간다** |
| 9 | **문서 3종** — 제작 현황 · 남은 일 31건(항목별 절차) · 몬스터 도감 | 「문서」 |

A 강화 · B 주문서 획득 · D 전투/검 파괴/초기화 · E 저장/오프라인 보상.
C(UI)만 건너뛰었다 — 화면은 사람 눈이 있어야 해서 뒤로 미뤘다.

**2026-08-24에 확정한 것 3건** (자세한 이유는 `docs/decisions.md` §5)

- 스테이지 번호 1 = Stage Index 100000
- 상한·전역 상수는 `Base.csv` 열로 — `Cap_Cri_Rate` `Cap_Attack_Speed` `Break_Fail_Cnt` `Off_Max_Sec`
- 테이블 명세서의 낡은 설명 2건 수정 (`Down_Rate` / `Enchant_Down_Value`)

**2026-08-25에 확정한 것** (`docs/decisions.md` §6 · §7)

- **몬스터를 11종 → 30종으로.** 100스테이지 구간마다 6종(일반 5 + 보스 1).
  들어온 그림 이름(`Mon_100_01`)에 CSV를 맞췄다. Stage.csv 500행의 몬스터 Id도 구간별로 갈았다
- **패널·버튼은 9-slice 한 장(`Frame_b14`)으로.** 시험대 화면에 그림으로 된 UI가 없어서다
- **UI 이름 규칙 확정** — `UiSprites.cs` 가 정본. 점검기가 이제 UI도 검사한다
- **9-slice 경계는 파일 이름에** — `_b14` 를 임포트가 읽어 넣는다

**2026-08-25에 찾은 것 1건** — ⚠ **검 10장이 전부 불투명하다.** 투명 격자가 실제 픽셀로
구워져 있다. 결정이 아니라 고쳐야 할 버그다. 자세한 것은 「리소스」의 경고 상자.

### 남은 단계

| 단계 | 막는 것 |
|---|---|
| **C 메인 UI** | **화면은 섰다.** 사용자가 돌려 보고 손볼 곳을 알려 주면 다듬는다 |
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
| `@검 키우기_통합 기획서_v2.1.pdf` | **기획 정본 (21p · 2026-08-31).** 편집 원본은 `검 키우기_통합 기획서_v2.1.pptx`. 부록 A에 문서 간 불일치 7건 정리 |
| `@웹판 수정 요청.pdf` | 웹판 피드백 9건. 편집 원본은 `웹판 수정 요청.docx`. **전부 반영됨** |
| `사용한 문서 백업/` | 기획명세 v1.0 · 기획서 v0.2 · 옛 CSV 5종. **낡았다 — 보고 판단하지 말 것** |
| `@Table_Specification.pdf` | 테이블 컬럼 명세. 편집 원본은 `Table_Specification.xlsx` |
| `@Base / @Enchant / @Monster / @Stage / @Sword_Image .csv` | 실제 데이터 5종 |
| `검키우기_문서수정목록.html` | 수정 작업 목록 32건. **체크리스트 37/37 완료** |
| `검키우기_남은일.html` | **남은 31건을 당신/내 몫으로 가른 체크리스트 + 항목별 절차.** 여기가 최신 |
| `검키우기_밸런스작업.html` | **CSV 수치를 고쳐 게임에 반영하는 절차 + 함정 7가지 + 지렛대 표** |
| `검키우기_작업분담.html` | 진행 방식과 역할 분담(2026-08-17). 절차는 유효하나 **할 일 목록은 낡았다** |
| `검키우기_리소스목록.html` | 리소스 119개 체크리스트. 수량·크기·제작 순서 |
| `검키우기_몬스터도감.html` | 몬스터 30종 그림+이름. 위 아티팩트와 같은 내용 |
| `검키우기_패널버튼.html` | 9-slice 설명과 UI 규약. 위 아티팩트와 같은 내용 |
| `검키우기_제작현황.html` | 전체 현황 한 장. 그림 썸네일이 박혀 있어 1.5MB |
| `검키우기_웹판.html` | 굴러가는 게임. 리소스가 박혀 있어 3.6MB |
| `tools/build_web.py` | **웹판 생성기.** 정본 CSV·스프라이트 → `검키우기_웹판.html` |
| `tools/web_template.html` | 웹판의 화면·연출 원본. **웹판을 고칠 때는 여기를 고친다** |
| `점검.ps1` | 에디터 없이 테이블·리소스 상태 확인 |
| `run-tests.ps1` | 에디터 없이 EditMode 테스트 실행. 통과/실패 수와 실패한 테스트 이름만 찍는다 |
| `부족한 부분 수정.docx` | 32건에 대한 사용자 답변 원본 |

### 웹 문서

| 무엇 | 링크 |
|---|---|
| ~~검 키우기 시험대~~ — SVG 임시 그림 · 몬스터 11종 기준이라 **낡았다.** 위 웹판으로 대체 | https://claude.ai/code/artifact/7de97214-238a-4219-bc3d-8f96410e9564 |
| **내 손이 필요한 일** — 사용자 몫 체크리스트. 외부 계정 발급 절차와 리소스 넣을 경로 | https://claude.ai/code/artifact/6e399c10-5d2a-4f66-afea-e403922574fa |
| **몬스터 도감** — 30종 스프라이트 + 새로 붙인 이름. 이름 검토용 | https://claude.ai/code/artifact/6513584c-1a81-4125-9340-8496a2f666fe |
| **남은 일과 누가 하는가** — 31건 체크리스트. 항목마다 «어떻게 하나» 절차가 접혀 있다 | https://claude.ai/code/artifact/23e2f52a-642f-47f1-b3d1-25c56d885b18 |
| **검 키우기 웹판** — 수정 요청 9건까지 반영된 **C단계 화면 시안.** 2026-08-31 갱신 | https://claude.ai/code/artifact/b0e966d0-7457-46f7-a1a1-6d1550959680 |
| **밸런스 작업** — 테이블을 고쳐 반영하는 절차 · 조용히 틀어지는 함정 7가지 · 열별 지렛대 | https://claude.ai/code/artifact/9600e41e-b3a0-4404-bc82-d972a886f07d |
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

- **CSV 정본은 `Sword/Assets/Resources/Tables/*.csv` 다** (2026-08-31 확정).
  저장소 루트 「사용한 문서 백업」의 `@*.csv` 는 지난 판의 사본이니 **보고 판단하지 말 것**
- 모든 확률·배율은 **만분율**. `10000 = 100%`, `10 = 0.1%`
- 판정은 **정수 비교**로: `Random.Range(0, 10000) < Suc_Rate`
  → 중간에 float를 거치면 오차가 누적돼 "성공률 100%인데 실패"가 나온다.
  float 변환은 화면에 표시할 때만
- Index 체계 — Enchant 10만대(스탯별 +10만), Stage `100000~100499`
- **Monster Index = 5000 + 구간 + 슬롯.** 100스테이지 구간마다 6종(일반 5 + 보스 1) —
  `5100~5105`(1~100스테이지) … `5500~5505`(401~500). `_06`이 그 구간의 보스다
- **스테이지 번호 1 = Stage Index 100000.** `bestStage = 0`이면 도전 스테이지는 1이다
- **상한·전역 상수는 `Base.csv`에 있다** — `Cap_Cri_Rate` 8000 · `Cap_Attack_Speed` 50000 ·
  `Break_Fail_Cnt` **5** · `Off_Max_Sec` 43200. 코드에 박지 않는다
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
| `Assets/Tests/EditMode/Sword.Tests.EditMode.asmdef` | 규칙 테스트 106개. Editor 전용 |
| `Assets/Tests/PlayMode/Sword.Tests.PlayMode.asmdef` | 씬이 도는지 보는 테스트. **`includePlatforms` 를 비워야 PlayMode 로 잡힌다** |

`Sword.Runtime` 과 `Sword.Editor` 는 `Unity.TextMeshPro` 를 참조한다(화면 글자).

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

- **CSV 정본은 `Sword/Assets/Resources/Tables/`.** 여기를 고치면 게임·테스트·웹판이 다 따라온다.
  백업을 뜨려면 에디터 메뉴 **`검 키우기 / 테이블 백업으로 내보내기`**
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

**PlayMode 테스트는 `-testPlatform PlayMode` 로 따로 돌린다** (씬이 실제로 도는지 6건).
`Tests/PlayMode/` · 자세한 것은 「메인 화면 (C단계)」.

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
- **검흔 방향** — 요청서는 «우측 상단에서 좌측 상단». 글자대로면 수평선이라 검흔으로 안 보여서
  **우상 → 좌하 대각선**으로 넣어 뒀다. 확인 필요
- **통합 기획서 v2.1의 «10회» 세 곳** — `Break_Fail_Cnt` 가 5로 바뀌었으니
  «n회(Base.csv 참조)»로 고쳐야 한다. §2.2 표 · §3.4 · §4.5 의 `n / 10`

---

## 메인 화면 (C단계)

**`Sword/Assets/Scenes/Main.unity` 를 열고 ▶ 를 누르면 게임이 돈다.**
빌드 설정의 첫 번째 씬이라 APK 를 뽑아도 이게 뜬다.

### 씬은 손으로 만들지 않는다

```
검 키우기 / 메인 씬 만들기      ← MainSceneBuilder 가 통째로 새로 짓는다
검 키우기 / 메인 씬 점검        ← 참조 66개가 다 붙었는지
```

**씬에서 손으로 고친 것은 다음 실행에 날아간다.** 고칠 것이 있으면
`Assets/Scripts/Editor/MainSceneBuilder.cs` 를 고치고 메뉴를 다시 돌린다.
`.unity` 는 git 병합이 안 되지만 빌더는 병합도 diff 도 된다.

배치 상수는 빌더 맨 위에 모여 있다. **웹판에서 잰 값 × 3**(358px → 1080px)이므로
웹판을 고치면 여기도 같이 고친다.

### 파일

| 파일 | 역할 |
|---|---|
| `Scripts/Ui/MainScreen.cs` | 화면 전체를 굴리는 곳. **규칙은 안 만든다** — 입력을 서비스에 넘기고 결과를 그린다 |
| `Scripts/Ui/NumberFormat.cs` | K/M/B/T → aa, ab … 축약. 화면에 나가는 숫자는 전부 여기를 거친다 |
| `Scripts/Ui/SafeAreaFitter.cs` | 노치 대응. **배경은 이 아래 두지 않는다**(노치 옆 검은 띠) |
| `Scripts/Ui/PointerRelay.cs` | 배경 터치. 누른 «지점»이 필요해서 Button 을 안 쓴다 |
| `Scripts/Ui/HoldButton.cs` | 길게 누르기. 타이밍은 `HoldRepeater` 가 잰다 |
| `Scripts/Editor/MainSceneBuilder.cs` | 씬 빌더 |
| `Scripts/Editor/FontBuilder.cs` | TMP 리소스 + 한글 Dynamic SDF |
| `Scripts/Editor/GeneratedArt.cs` | 광원 · 파문 링 · 검흔 · 비네트를 코드로 만든다 |
| `Scripts/Editor/SceneCheck.cs` | 씬 참조 점검 |
| `Tests/PlayMode/MainSceneTests.cs` | 씬이 **실제로 도는지** 7건 |
| `Scripts/Editor/PlayReset.cs` | 치트 — 세이브와 돌고 있는 화면을 같이 되돌린다 |
| `Tests/PlayMode/SceneShot.cs` | 화면 4장을 PNG 로 찍는다 |

### 화면을 눈으로 확인하기

```
Unity.exe -batchmode -runTests -projectPath ... -testPlatform PlayMode           -testFilter Sword.Tests.SceneShot -testResults <xml> -logFile <log>
```

`화면 확인/` 에 메인 · 주문서 · 전투 · 파괴팝업 4장이 1080×1920 으로 떨어진다.
**`-nographics` 를 빼야 한다** — 붙이면 조용히 건너뛴다.
이 그림으로 상단 칩 겹침 · 광고 글자 줄바꿈 · 9-slice 경계 과대를 잡았다.

### 배치로 Unity UI 를 다룰 때의 함정

**전부 컴파일은 통과하고 조용히 안 되는 종류다.** 자세한 것은 `docs/decisions.md` §9.

- **MonoBehaviour 는 클래스마다 파일 하나.** 아니면 `AddComponent<T>()` 가 **null** 을 돌려준다
- **`GetComponent<T>() ?? AddComponent<T>()` 는 안 된다.** Unity 의 «가짜 null» 이 `??` 를 지나간다
- **누를 그래픽은 `raycastTarget = true`.** 아니면 버튼이 안 눌리고 오류도 없다
- **씬 빌드 시점의 `rect.width` 는 0.** 폭을 손으로 나누지 말고 `HorizontalLayoutGroup` 에 맡긴다
- **`AssetDatabase.ImportPackage` 는 비동기.** `-quit` 와 같이 쓰면 아무것도 안 들어온다
- **`WaitForEndOfFrame` 은 배치에서 영영 안 돌아온다**
- **PlayMode 테스트는 프레임 수로 기다리지 말 것.** 배치는 한 프레임이 1ms 도 안 된다 —
  `Time.deltaTime` 을 모아 게임 시간으로 센다
- **9-slice 경계는 크기에 맞춰 나눠 쓴다.** 큰 판 0.35(40px) · 작은 버튼 1.0(14px).
  60px 버튼에 40px 경계를 주면 안쪽이 사라진다

### 플레이 초기화 (개발용 치트)

메뉴 **`검 키우기 / 플레이 초기화`**. 밸런스를 만지면 저장된 레벨이 새 곡선과 안 맞으므로
자주 쓰게 된다. 세이브가 없으면 메뉴가 회색으로 비활성이다.

**▶ 중에 눌러도 된다.** 파일만 지우면 돌고 있는 화면이 메모리에 든 옛 상태를 그대로 들고
있다가 다음 저장에 되살리므로, 플레이 중이면 `MainScreen.RestartFromScratch()` 로
화면까지 같이 되돌린다.

검 파괴 때의 초기화와는 다르다 — 그쪽은 아이디와 `runCount` 를 남기지만 이건 전부 지운다.

### 남은 것

- **배경 블러** — URP 렌더러 기능이 필요하다. 지금은 곱연산 색으로 어둡게만 했다
- **Dissolve 셰이더** — 소멸이 «투명해지며 커진다» 로만 되어 있다
- 숫자 축약은 됐고, `OnApplicationPause(true)` 저장도 붙었다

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
  Font/              한글 TTF 2 + Dynamic SDF 2
  Audio/             이름 규칙 미정

Sword/Assets/Art/Generated/   광원 · 파문 링 · 검흔 · 비네트 (GeneratedArt.cs 가 만든다)
Sword/Assets/Scenes/Main.unity   메인 씬 (MainSceneBuilder.cs 가 만든다)
```

**파일명은 CSV 값 그대로.** 배경은 `Bg_1`처럼 0을 안 채우고 검·몬스터는 `Sword_01`
`Mon_100_01`처럼 채운다. 어긋나면 런타임에 조용히 그림만 안 뜬다.

### 들어온 것 (2026-08-25 · 리소스 점검 통과)

| 폴더 | 개수 | 비고 |
|---|---|---|
| `Sprites/Bg/` | **50 / 50** | `Bg_1` … `Bg_50` |
| `Sprites/Monster/` | **30 / 30** | `Mon_100_01` … `Mon_500_06`. 전부 512² |
| `Sprites/Sword/` | **10 / 10** | `Sword_01` … `Sword_10`. 투명 처리 완료 (2026-08-31) |
| `Sprites/UI/` | **8 / 8** | 스탯 아이콘 4 + `Frame_b14` + `Scroll` `Timer` `Fail` |
| `Font/` | 2 + SDF 2 | `MonaS12TextKR{,-Bold}.ttf` 와 Dynamic SDF 에셋. **한글 나온다** |
| `Audio/` | 0 | 아직 없다. 이름 규칙도 미정 |

**C단계에 필요한 리소스는 전부 들어왔다.** 남은 `Ad_Down` `Ad_X2` `Rank` `Close` `Check` `Logo`
6종은 F(랭킹)·G(광고)·인트로용이라 지금은 «나중에»로만 알린다.

저장소 루트 `검 리소스/`는 **작업 원본**이다. Unity 안의 것이 정본이니 여기를 보고 판단하지 말 것.

> 몬스터 그림에는 크기로 보스를 구분하는 표시가 없다(전부 512²).
> **`_06` 이 그 구간의 보스**라는 것은 Monster.csv 의 `Monster_Type` 3 으로만 알 수 있다.

### 검 10장 투명 처리 — 해결됨 (2026-08-31)

2026-08-25에 «투명 격자가 실제 픽셀로 구워져 있다»고 잡았던 것을 사용자가 원본에서
다시 내보냈다. **10장 전부 네 귀퉁이 알파 0**, 완전 투명 비율 41~89%.

`tools/build_web.py` 가 생성할 때마다 검 네 귀퉁이의 알파를 확인한다 —
격자가 다시 구워져 들어오면 «귀퉁이가 불투명하다»로 잡힌다.
웹판에 있던 표시용 flood fill 우회는 걷어냈다.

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
| `검 키우기/테이블 백업으로 내보내기` | `Resources/Tables/`(정본) → 「사용한 문서 백업」 복사 후 검증 |
| `검 키우기/테이블 검증` | 참조 무결성 · 보스 누락 · Trim · 성장 누적합 |
| `검 키우기/리소스 점검` | CSV 이름 ↔ 실제 파일 대조. **0 채우기 오타를 짚어 준다** |
| `검 키우기/임시 리소스 생성 (없는 것만)` | 단색 임시 그림 71개. 있는 파일은 안 건드린다 |
| `검 키우기/임시 리소스 지우기` | 위에서 만든 것만 지운다 |
| `검 키우기/전체 점검` | 테이블 검증 + 리소스 점검을 한 번에 |
| `검 키우기/폰트 · 1단계 TMP 리소스 들여오기` | TMP Essential Resources. **셰이더가 여기 들어 있다** |
| `검 키우기/폰트 · 2단계 SDF 만들기` | 한글 TTF 2종 → Dynamic SDF. **1단계와 다른 실행에서 돌릴 것** |
| `검 키우기/연출용 그림 만들기 (없는 것만)` | 광원 · 파문 링 · 검흔 · 비네트를 코드로 |
| `검 키우기/메인 씬 만들기` | `Assets/Scenes/Main.unity` 를 **통째로 새로** 짓는다 |
| `검 키우기/메인 씬 점검` | 씬의 참조 66개가 다 붙었는지 |
| `검 키우기/플레이 초기화` | **개발용 치트.** 세이브를 지우고 첫 실행 상태로. ▶ 중에 눌러도 된다 |

**에디터를 열지 않고 보려면 저장소 루트의 `점검.ps1` 을 실행한다.**
테이블 상태와 빠진 리소스 목록을 한 번에 찍어 준다. 1분쯤 걸린다.
에디터가 열려 있으면 그렇다고 알려 주고 멈춘다.

> **임시 리소스를 깔면 점검기의 "없음" 목록이 가려진다.** 진짜 그림을 만드는 동안에는
> 깔지 않는 편이 남은 일이 보인다. 게임을 굴려 봐야 할 때만 깔 것.

---

## 웹판 — C단계 시안

`검키우기_웹판.html` 은 **손으로 고치지 않는다. 만들어서 쓴다.**

```
python tools/build_web.py
```

`tools/web_template.html`(화면·연출) + 정본 CSV + 정본 스프라이트 → `검키우기_웹판.html`.
템플릿의 `/*__DATA__*/` `/*__ART__*/` 두 줄만 갈아 끼운다. **CSV 를 고쳤으면 다시 돌릴 것** —
안 돌리면 웹판만 옛 수치로 돈다.

생성할 때 참조 무결성 · Index 연속 · 슬롯별 배율 일치 · **검 귀퉁이 알파**를 검사하고 주의를 찍는다.
Pillow 가 필요하다 (`python -m pip install pillow`).

### 2026-08-31 반영한 9건 (`웹판 수정 요청.docx`)

| | 요청 | 어떻게 했나 |
|---|---|---|
| 결함 | 광고를 눌러야 강화가 됨 | `refreshScrollBound()` — 주문서가 늘 때 강화 버튼 잠금만 푼다 |
| 1 | 광고 화면이 큼 | 광고 버튼을 한 줄로 눕히고 높이 32 → 21px |
| 2 | 주문서·최고·실패 패널을 투명하게 | 상단 줄을 무대 위로 띄우고 유리판(알파 .34 + blur)으로. 배경이 끝까지 보인다 |
| 3 | 하단 패널 1/2로 | 스탯 줄을 한 줄로 눕혀 **221 → 139px (정확히 절반)**. 무대가 431 → 513px |
| 4 | 검 강조 | 배경 blur 1.6px · 채도 .66 · 밝기 .62 + 검 뒤 광원 + 금빛 테두리광 + 느린 부유 |
| 5 | 터치 효과 | 터치 지점에 파문 링 |
| 6 | 피격 시 몬스터 흔들림 | 번쩍임에 좌우 흔들림·회전을 더함 |
| 7 | 몬스터 사망 시 검흔 | 회전한 그라데이션 한 줄이 화면을 가로지름 ⚠ **방향 확인 필요** |
| 8 | 몬스터 사망 시 Dissolve | SVG `feTurbulence` 노이즈를 알파 임계로. Unity 는 같은 원리의 셰이더 한 장 |
| 9 | 크리티컬 연출 | 충격파 링 + 화면 흔들림 + 큰 주황 피해 숫자(`CRIT`) |

**전투 계산은 손대지 않았다.** 달라진 것은 죽음 연출 0.34초 동안 전투를 멈춰 세우는 것뿐이다.

---

## 작업 규칙

- 이 파일은 **매 세션 자동으로 읽힌다.** 짧게 유지하고, 길어지는 규약은 `docs/`로 빼고 여기서 가리킬 것
- 결정이 나면 **미결정 섹션에서 지우고 위쪽 규약·계산식으로 옮긴다.** 이유는 `docs/decisions.md`에 남긴다
- 문서 수정은 **다섯 곳을 함께 본다** — 기획명세 `.docx` / 기획서 `.pptx` / 테이블 명세서 `.xlsx` /
  해당 `.csv` / 이 파일. **한 곳만 고치면 문서가 다시 어긋난다. 이게 이 프로젝트의 원래 문제였다**
- 기획 문서와 CSV가 어긋나면 **임의로 판단하지 말고 물어볼 것**
- 커밋은 요청 시 수행. 밸런스 수치 변경은 반드시 별도 커밋으로 분리

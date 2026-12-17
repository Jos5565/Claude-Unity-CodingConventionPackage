---
name: code-conv
description: Unity 프로젝트 공용 코드 컨벤션과 설계 규칙. 기능(화면) 코드를 XXXManager / XXXUI / XXXData / XXXService 구조("Manager가 받아서 UI에 전달, UI는 그리기만")로 새로 만들거나 기존 코드를 정리할 때 사용. "OO 화면 소스 정리", "샘플 데이터 분리", "새 팝업/위젯/화면 만들어줘", "이슈 기반 UI 개발", "코드 컨벤션 맞춰줘" 같은 요청에 사용.
argument-hint: (요청 내용, 예: 로그인 화면 적용 / 새 상세 팝업 개발 / 프로젝트 설정 만들기)
---

# code-conv: 공용 코드 컨벤션과 설계 규칙

## 이번 요청

$ARGUMENTS

- 위 요청의 범위(화면, 단계)만 작업한다. 범위가 비어 있거나 모호하면 작업 전에 대상 화면과 단계를 확인한다.
- 요청이 이 문서의 규칙과 충돌하면 진행 전에 충돌 내용을 알리고 확인받는다.
- **세션은 화면(작업 단위) 하나마다 새로 시작한다.** 대화가 길면 호출마다 그 전체를 다시 읽어 토큰이 크게 늘어난다.
  - 이 호출 전에 다른 작업 대화가 길게 쌓여 있으면, 작업 전에 "새 세션(또는 `/clear`)에서 다시 호출하면 토큰을 줄일 수 있다"고 한 줄 알린다. 사용자가 그대로 진행하라면 진행한다.
  - 화면 하나를 마치면 다음 화면은 새 세션에서 하라고 안내한다.

## 0. 시작 전 (프로젝트 설정 확인)

이 문서는 어느 프로젝트에서나 같은 규칙이다. 프로젝트마다 다른 내용은 **프로젝트 CLAUDE.md의 `code-conv 프로젝트 설정` 섹션**에 둔다. 이 문서의 클래스, 필드, 화면 이름(`RobotManager`, `IXxxContextService` 등)은 예시이므로 프로젝트의 이름으로 바꿔 읽고, 예시 이름대로 새로 만들지 않는다.

1. CLAUDE.md에서 `code-conv 프로젝트 설정`을 찾는다. 있으면 그 값을 따르고, 이 문서와 다르면 프로젝트 설정이 우선한다.
2. 없으면 작업 전에 프로젝트를 조사해 아래 항목으로 초안을 만들고, 사용자 확인 후 CLAUDE.md에 추가한다.
   - 작업 씬, Manager 루트 오브젝트
   - 폴더: Manager / UI / Service / Controller / Network(DataSource) / Data / Defs(enum) / 샘플 JSON / DI 바인더
   - DI: 씬마다 기본 바인더 (Sample / Api 중 지금 쓰는 것), 프로젝트 바인더(`Resources/ProjectBinder`) 사용 여부
   - 팝업 여는 방법 (기본은 패키지의 `PopupService`, 프로젝트 전용 팝업 관리자가 있으면 그 클래스), 닫기 규칙 (X가 한 겹만 닫는지 모두 닫는지), 공통 부모 클래스가 있으면 그 이름
   - 서버 통신 클래스와 응답 래퍼 (기본은 패키지의 `APIService`, `APIResponse`), 취소 토큰 지원 여부. `APIService`면 `Resources/APIConfig` 에셋 위치
   - 공통 Service 목록 (현재 선택 상태, 기준 정보 조회 등)과 등록한 바인더
   - 공용 유틸, 입력, 태그 규칙 (값 없음 표시와 값 포맷 유틸, 입력 시스템, 상태 Tag 등)
   - 수정 금지 폴더 (서드파티, 다른 팀 소유)
   - 기준 예시 (이미 이 구조로 만든 화면)
   - 기획서와 디자인 위치 (Notion, Figma, 문서 파일 등, 없으면 없음). 화면이 여러 개면 화면 표(화면 ID와 이름, 디자인 노드, 들어오는 곳, 나가는 곳)와 작업 순서, 아직 없는 화면으로 가는 이동을 모아 두는 파일
   - 이번 정리에서 제외할 것 (다른 씬이 쓰는 타입 등)
3. **Base 코드**: `com.jos.unityconv` 패키지가 제공한다. 프로젝트에 복사하거나 새로 만들지 않는다.
   - 설치 확인: `Packages/manifest.json`의 `com.jos.unityconv`, 없으면 `Packages/com.jos.unityconv/package.json`(Embedded) 또는 `Packages/packages-lock.json`. 모두 없으면 작업 전에 설치를 안내한다. 예전 이름 `com.jos.code-conv`가 있으면 교체를 안내한다.
   - 버전 확인: 이 스킬은 패키지 **v2.15.0** 기준이다. 프로젝트 패키지 버전(`package.json`의 version, git 주소의 `#vX.Y.Z`)이 더 낮으면 사용자에게 알리고, 아래 Base API 요약 대신 그 패키지의 `Skill~/code-conv/SKILL.md`(Embedded 폴더 또는 `Library/PackageCache/com.jos.unityconv*/`)를 기준으로 삼는다.
   - Bases: `using UnityConv.Bases;` (`ManagerBase`, `UIBase`, `UIBase<TData>`, `PopupService`)
   - Network: `using UnityConv.Network;` (`APIService`, `APIStore`, `APIResponse<T>`, 샘플 JSON 읽기 `ISampleDataService` / `SampleDataService`). `APIService`는 static이고 처음 쓸 때 `Resources/APIConfig`(APIStore 에셋)를 읽는다. 서버(Dev / Release 등)는 APIStore의 Servers 목록과 Selected Server로 고르고, 코드에서 서버 주소를 분기하지 않는다. 씬에 오브젝트를 두지 않는다 (예전 `NetworkManager`가 씬에 있으면 APIStore를 `Resources/APIConfig`로 옮기고 지우도록 안내).
   - DI: `using UnityConv.DI;` (`[Inject]`, `ProjectInstaller`, `SceneInstaller`, `SceneBinder`)
   - UI: `using UnityConv.UI;` (`ButtonToggle`, `RoundImage`, ToggleGroup 확장)
   - 팝업은 `UIBase.Show()` 기본값으로 `PopupService.Push(this)`가 연다. 닫기는 `PopupService.Close(this)`, 뒤로 가기는 `PopupService.Back()`. `PopupService`는 static 전역이라 씬에 오브젝트를 두지 않는다.
   - **팝업 스택 정책**: 새 팝업을 Push하면 이전 팝업은 닫힘이 아니라 **가려짐**이다.
     - 가려진 팝업은 기본으로 꺼진다. 디자인이 아래 팝업과 Modal Dim 겹을 보여 주면 그 UI에서 `protected override bool CanShowWhenCovered => true;`로 화면에 남긴다 (가려짐 동안 위 팝업의 ModalDim이 입력을 막음).
     - 가려진 팝업은 진행 중 요청과 화면 상태(스크롤, 필터, 선택)를 유지한다. 다시 위로 오면 재조회, 리셋 없이 그대로 보인다 (`OnClosed` / `OnOpened`는 호출됨).
     - Close / Back / CloseAll로 스택에서 빠질 때만 닫힘이다 (요청 취소, 다음 Initialize 때 리셋).
     - 가려진 팝업에 Initialize하면 앞으로 꺼내지 않고 데이터만 적용한다. 돌아올 때 새 데이터가 필요하면 Manager가 명시적으로 다시 조회한다.
     - **닫기 버튼**: X가 닫는 범위는 프로젝트 설정 > 기획서 순으로 따른다. 둘 다 없으면 X는 그 팝업 한 겹만 닫는다 (`PopupService.Close(this)`).
       - X가 모든 겹을 닫는 프로젝트면 X는 화면 Manager의 전체 닫기를 부르고, 다른 팝업 위에 열렸을 때만 복귀 버튼(「~로」, `PopupService.Close(this)`)을 보여 한 겹 돌아간다. 아래 팝업이 있는지는 `PopupService.GetPrevious(this)`로 안다. 이미 만든 팝업을 새 화면이 팝업 위에 여는데 복귀 버튼이 없으면 새 화면 작업에서 같이 만들고 보고에 적는다.
   - 프로젝트에 이미 같은 이름의 base 클래스(전역 네임스페이스)가 있으면 섞어 쓰지 않는다. 화면 단위로 패키지 클래스로 옮길지 사용자에게 확인한다.
   - 패키지 코드(`Packages/com.jos.unityconv`, `Library/PackageCache`)는 수정하지 않는다. 기능이 부족하면 사용자에게 알린다.
   - **패키지 소스는 읽지 않는다.** 사용법은 2절의 "Base API 요약"으로 충분하다. 요약에 없는 동작이 꼭 필요할 때만 해당 메서드 부분만 읽는다.
4. Unity MCP를 쓰면 프로젝트 CLAUDE.md의 인스턴스 고정 규칙을 먼저 따른다.
5. 작업 전에 `git status --short`를 기록한다. 결과 보고 때 사용자의 기존 변경과 이번 변경을 구분한다.

## 1. 설계 개요

MVP의 Passive View에 가까운 구조. View는 그리기만, Manager가 데이터를 받아 View에 넣는다.

```
Network                       Manager 계층                         UI 계층
IXxxDataSource                화면 Manager (초기화, 단계 전환, 전체 닫기)
 ├ SampleSource ─[Inject]──▶  └ 데이터 Manager ──Initialize(this, data)──▶ XXXUI (SetData로 그림)
 └ ApiSource   (SceneBinder)    ◀──────── 요청 (조건 변경, 다른 팝업 열기, 닫힘 알림) ─┘
          ▲
XXXService (IXxxService + 클래스, ProjectBinder 또는 Scene Binder에 등록, Manager / Controller / Service가 [Inject])
```

허용 관계 (그 밖은 금지):
- UI → 자기 Manager: 사용자 요청 (조건 변경, 다른 팝업 열기, 닫힘 알림은 UIBase가 처리).
- Manager → 연결 UI: `[SerializeField]`로 참조하고 `Initialize(this, data)`로 데이터 전달.
- Manager → DataSource / Service: 조회, 공용 기능. DataSource, Service는 Manager, UI를 모른다.
- Manager → Controller: 화면 상태에 따른 제어를 public 메서드로 호출. Controller는 Manager, UI를 모르고, 알릴 일(클릭 등)은 이벤트로 연다.
- UI는 DataSource, 업무 Service를 직접 부르지 않는다. 예외: UI 인프라 Service(`PopupService.Close(this)` / `Back()`)는 UI가 직접 쓴다.
- 데이터 Manager → 다른 데이터 Manager: 그 Manager 소관 팝업을 열 때만, 그 Manager를 `[Inject]`로 받아 public `OpenXxx`를 부른다. 그 Manager의 UI, 데이터, 상태는 만지지 않는다.

## 2. 역할 규칙

### XXXData (서버 데이터)
- 서버 응답과 같은 형태, snake_case 필드, 데이터 하나당 클래스 하나. 프로젝트 설정의 Data 폴더에 둔다.
- 이름: 목록 `XxxListData` (안에 `XxxData` 목록 + 부가 정보), 항목 `XxxData`. 목록 항목과 상세가 다르면 `XxxDetailData`, 집계는 `XxxSummaryData`.
- 응답 `data`가 배열이면 `XxxData[]`로 받고 ListData는 만들지 않는다 (`APIResponse<XxxData[]>`는 JsonUtility로 읽힌다).
  - 래퍼 없이 맨 바깥이 배열인 응답은 JsonUtility가 읽지 못한다. ApiSource에서 `{"items":` + 응답 + `}`로 감싸 내부 래퍼 클래스로 파싱한 뒤 배열을 반환한다.
  - 샘플 JSON은 서버와 같은 형식으로 만든다.
- 계산, 판단은 Data 안의 `GetXxx()` 메서드 (예: `GetDoneRate()`, `GetStatusTag()`). 이름에 무엇을 얻는지 쓴다 (`GetData` 금지). 기존 get 접근자 속성은 유지해도 된다.
- Color, 인스펙터 문구 등 UI 요소는 넣지 않는다. enum은 Defs에 둔다.

### XXXUI (View)
- `UIBase<TData>` 상속. 받은 Data로 그리기만 한다. DataSource, 업무 Service를 호출하지 않는다 (PopupService는 예외, 1절).
- `Initialize(manager, data)`
  - 닫혀 있으면: 열기(`Show()`) → 화면 상태 리셋(`ResetView`, 스크롤, 필터 등) → SetData
  - 열려 있으면: SetData만 (상태 유지)
  - "처음"은 앱 최초가 아니라 **닫혀 있는 상태** 기준. 열림 상태는 UIBase가 직접 보관.
  - 위젯(항상 표시 카드)은 `protected override bool IsPopup => false;` (리셋 없이 SetData만).
- **UI는 자신을 Initialize한 Manager만 안다** (`private XxxManager Manager => Owner as XxxManager;`). 조건 변경(탭, 월, 하위 선택)이나 다른 팝업 열기는 그 Manager에 요청한다. 선택한 조건은 UI가 들고 요청할 때 넘긴다.
- Awake/Start에서 데이터 관련 초기화 금지. 표시 문구, 포맷(퍼센트, string.Format)은 UI 인스펙터 string으로.
- 자식은 OnEnable/OnDisable을 직접 만들지 않고 `OnOpened()` / `OnClosed()` 오버라이드에서 리스너 구독, 해제 (닫힘 시 Manager 알림은 UIBase가 처리).
- `PopupService` 스택 없이 켜는 팝업(알림 아래 모달 등)은 `Show()`만 오버라이드한다 (같은 프레임에 켤 것).
- 열 때 데이터 외 조건(기간, 위치, 진입 경로 등)이 필요하면 `SetRange` / `SetCategory` 같은 설정 메서드를 두고 Manager가 **Initialize 전에** 호출한다.
- 카드 탭처럼 UI가 고른 조건으로 Manager가 다시 조회해야 하면 UI가 `SelectedRange` 같은 읽기 속성을 노출한다.
- 팝업 안 조건 변경 결과는 Data(서버 응답 형태)를 SetData로 받고, 조건 표시는 UI가 들고 있는 선택 조건으로 갱신한다. 화면용 Data를 따로 만들지 않는다.
- SetData에서 만드는 반복 항목(행, 막대)은 재사용한다. 매번 `Destroy` 후 `Instantiate`하지 않는다 (`Destroy`는 프레임 끝에 실행돼 열린 UI를 다시 Initialize하면 이전 항목이 겹침). 목록을 두고 모자라면 만들고 남으면 비활성화한다. 행, 막대 같은 작은 View는 `UIBase`가 아닌 MonoBehaviour로 두고 XXXUI가 그린다.
- 여러 View에 같은 표시 코드(상태 태그 색과 문구, 필터 칩 선택 모양, 막대 높이)가 생기면 공용 작은 View 컴포넌트(`StateTagView` 등) 하나로 만들어 프리팹에서 쓴다. 이미 프리팹이 여럿이면 바꾸기 전에 사용자에게 확인한다.

### XXXManager
- `ManagerBase` 상속. **MonoSingleton 사용 금지.**
- **기존 MonoSingleton Manager(`XxxManager.Instance`)는 DI로 정리한다.** 절차는 스킬 폴더의 `legacy-cleanup.md` 1절.
- **화면 Manager**: 하위 데이터 Manager를 `Awake`에서 순서대로 `Initialize()` (Awake 초기화는 화면 Manager만, 자식에서 찾거나 `[SerializeField]`). 화면 단계 전환(패널), 주기 갱신, 팝업 전체 닫기, 아직 만들지 않은 화면으로 가는 이동만 맡는다. 데이터 Manager 사이의 팝업 이동을 전달하지 않는다 (전달용 `OpenXxx`를 만들지 않음). DataSource는 만들지 않는다.
- **데이터 Manager**: 화면 Manager의 자식 GameObject 컴포넌트, 이름도 `XxxManager` (Controller로 부르지 않음). 해당 데이터의 조회와 UI 전달. 연결 UI는 `[SerializeField]`로 들고 `BindViews`로 자신을 알린다 (Inspector에서 확인). DataSource는 `[Inject] private IXxxDataSource dataSource;`로 받는다.
- **최초 조회**: 데이터 Manager는 화면 Manager가 부르는 `Initialize()`에서 `BindViews` 다음에, 처음부터 보이는 위젯의 조회를 직접 시작한다. `HandleUIOpened`에 최초 조회를 맡기지 않는다 (UI의 OnEnable이 Manager 초기화보다 먼저 실행되면 호출되지 않음).
- **조건 값은 출처에 따라 받는다.** 화면 공통 선택 상태(현재 구역, 기간 선택, 로그인 사용자)는 그 Service를 `[Inject]`로 받아 Manager가 직접 읽는다. 화면 Manager의 `OpenXxx` 인자로 넘기지 않는다. 인자로는 진입한 곳마다 달라지는 값(누른 행의 ID 등)만 넘긴다. 지금 선택 상태(고른 항목 등)로만 여는 팝업은 인자 없이 `OpenXxx()`로 두고 대상 Manager가 Service에서 읽는다.
- 화면 Manager 없이 Manager 하나뿐인 간단한 화면은 그 Manager가 두 역할을 한다 (Awake에서 `BindViews`, Start에서 최초 조회. DI 샘플이 이 경우).
- **다른 Manager 소관 팝업은 그 Manager를 `[Inject]`로 받아 직접 연다.** 화면 Manager를 거쳐 전달하지 않는다 (전달 메서드만 늘고, 여러 화면을 같이 만들 때 공용 파일을 같이 고치게 됨).
  - 대상 Manager와 화면 Manager는 SceneInstaller의 `m_SceneObjects`에 등록한다. 서로 여는 경우(A ↔ B)도 필드 주입이라 순서 문제가 없다.
  - 부르는 것은 대상의 public `OpenXxx` / `RequestXxx`뿐이다. 그 Manager의 UI를 Initialize하거나 데이터를 넘기지 않는다 (조회는 대상 Manager가 한다).
  - 단계 전환(전체 보기 / 상세 보기 같은 패널 바꾸기), 전체 닫기, 미구현 화면 이동은 화면 Manager를 `[Inject]`로 받아 부른다. 단계 전환 메서드가 팝업을 닫으므로 부르는 쪽에서 다시 닫지 않는다.
- 화면 하나에 데이터 Manager가 많으면 공통 부모(`Screen`, 공통 갱신 메서드)를 둔다.
- **Manager 기능이 커지면 나눈다.** Manager에는 데이터 조회와 UI 전달만 남긴다.
  - 새 데이터의 조회와 UI 전달 → 데이터 Manager
  - 오브젝트 동작, 연출, 카메라, 3D 상호작용(씬 오브젝트 필요) → Controller (그 Manager의 자식, 아래 XXXController)
  - 씬 오브젝트 없이 2개 이상 Manager가 쓰는 기능, 상태 → Service (DI 등록)
- **DI**: `[Inject]`는 Manager, Controller, Service(바인더가 만드는 클래스)만 쓴다. UI는 쓰지 않는다 (쓰면 SceneInstaller가 주입하지 않고 에러, 필요한 값은 Manager가 Initialize로 넘김). 주입 대상은 DataSource, Service, 설정 에셋, 팝업을 열 다른 Manager와 화면 Manager(`m_SceneObjects` 등록), 기존 싱글톤 Manager(위). 자기 UI와 자식 Controller는 `[SerializeField]`.
- 데이터가 다 와야 UI를 Initialize (여러 개면 `Task.WhenAll`).
- Manager가 Initialize하지 않고 열린 UI(공용 상세 버튼 등)는 UIBase가 `HandleUIOpened`로 알려주고, 필요한 Manager만 오버라이드해 조회.
- Manager가 Initialize하지 않는 그 밖의 진입점(3D 클릭 등)은 Controller가 이벤트로 알리고, 그 Controller를 가진 Manager가 구독한다 (XXXController).
- Action/이벤트로 UI에 뿌리지 않는다. 직접 Initialize.
- Unity 오브젝트 필드에 `?.` 쓰지 않는다 (Inspector 미연결 fake null 통과). `!= null`로 확인.

### ManagerBase / UIBase (공통 부모, 요청과 취소)
- ManagerBase: (UI, 채널)별 요청 토큰 관리. 같은 (UI, 채널)의 새 요청이 오면 이전 요청 취소, UI가 닫히면 그 UI의 모든 채널 취소, Manager가 꺼지면 전체 취소. 가려진 팝업은 취소하지 않는다 (0절).
- 전제: 닫힘 취소는 UI에 Owner가 연결돼 있어야 동작한다. Request 전에 `BindViews`(또는 이전 Initialize)로 연결한다.
- 이 전제 안에서 늦게 온 응답, 조건이 바뀐 뒤의 응답, 닫힌 뒤의 응답은 토큰으로 버린다 (UI별 조건 비교 코드를 만들지 않는다).
- 토큰이 알 수 없는 경우는 Manager가 `CancelRequests(ui)`를 직접 부른다.
  - 아직 열리지 않은 팝업을 조회하는 중에 사용자가 진입을 취소했을 때 (다른 화면으로 이동 등).
  - 조건 변경으로 같은 UI의 다른 채널 결과까지 무효가 될 때.
- 한 UI가 독립된 요청을 여러 개 하면 채널로 구분 (예: 목록 / 하위 창).

**Base API 요약** (`UnityConv.Bases`, `UnityConv.DI`, 이 요약대로 쓰고 소스는 읽지 않는다)
- `ManagerBase : MonoBehaviour`
  - `protected void Request<T>(UIBase ui, Func<CancellationToken, Task<T>> fetch, Action<T> apply, string channel = null) where T : class`: 같은 (ui, channel)의 이전 요청 취소 → fetch → 취소됐거나 null이면 버림, 아니면 apply. fetch, apply 예외는 로그만 남김.
  - `protected void BindViews(params UIBase[] views)`: UI에 이 Manager를 연결 (null이면 경고).
  - `public virtual void HandleUIOpened(UIBase ui)`: Manager가 Initialize하지 않았는데 연결된 UI가 열렸을 때 호출됨.
  - `public void CancelRequests(UIBase ui)`: 그 UI의 모든 채널 취소. UI가 닫힐 때 UIBase가 호출하고, 위 두 경우에는 Manager가 직접 호출.
  - `OnDisable`, `OnDestroy`는 virtual이고 전체 요청을 취소한다. 오버라이드하면 `base.OnDisable()` / `base.OnDestroy()`를 호출한다.
- `UIBase : MonoBehaviour`
  - `protected ManagerBase Owner`, `public bool IsShown`, `public bool IsCovered` (위 팝업에 가려짐)
  - `protected virtual bool IsPopup => true` (위젯은 false), `protected virtual bool CanShowWhenCovered => false` (가려져도 화면에 남김), `protected virtual void Show()` (기본 `PopupService.Push(this)`), `protected virtual void ResetView()`
  - `protected virtual void OnOpened()` / `OnClosed()`: OnEnable / OnDisable 대신 쓴다 (UIBase가 OnEnable/OnDisable을 private으로 씀, 자식이 만들면 안 됨).
- `UIBase<TData> : UIBase` (TData는 class)
  - `public void Initialize(ManagerBase owner, TData data)`: 닫혀 있으면 Show + (닫힌 뒤 처음이면) ResetView, 가려져 있으면 꺼내지 않음, 그다음 SetData.
  - `public abstract void SetData(TData data)`
- `PopupService` (static): `Push(Component)` (이전 팝업은 가려짐), `Close(Component)`, `Back()`, `CloseAll()`, `IsCovered(GameObject)`, `Get<T>()` (비활성 포함 씬 검색), `GetPrevious(Component)`, `LogEnabled`
- DI (`UnityConv.DI`)
  - `[Inject]` 필드: 씬 오브젝트(Manager, Controller)는 SceneInstaller가 다른 스크립트의 Awake 전에 채움 (비활성 오브젝트, 부모 클래스 private 필드 포함). 바인더가 만드는 클래스(Service, DataSource)는 만들 때 채움. 등록이 없으면 `[DI] ... 등록돼 있지 않습니다` 경고.
  - `ProjectInstaller` (static, 씬 오브젝트 없음): 첫 씬 로드 전에 `Resources/ProjectBinder`(SceneBinder 에셋)를 읽어 앱 전체 컨테이너를 만든다. 씬이 바뀌어도 유지, 앱이 끝나면 정리. 에셋이 없으면 빈 컨테이너.
  - `SceneInstaller` (씬마다 하나): `m_Binder`(SceneBinder), `m_SceneObjects`(그대로 등록할 씬 컴포넌트). 컨테이너는 그 씬에서만, 씬이 내려가면 정리. 씬에 없는 타입은 ProjectInstaller에서 찾는다 (씬 등록이 우선).
  - `SceneBinder` (ScriptableObject, 메뉴 Create > UnityConv > DI > Scene Binder): `m_Classes`(new로 만들 클래스의 MonoScript), `m_Assets`(ScriptableObject). 인터페이스로도 등록됨.
    - `m_Classes`는 public 기본 생성자가 있는 일반 클래스만 (MonoBehaviour, ScriptableObject, abstract 불가).
    - 클래스 이름 문자열로만 만들어 코드 스트리핑에 지워질 수 있다. 등록하는 클래스에는 `[UnityEngine.Scripting.Preserve]`를 붙인다.
  - 실행 중 생성: `SceneInstaller.InstantiateAndInject(prefab, parent)` (Awake 전 주입), 이미 만든 오브젝트는 `SceneInstaller.Inject(gameObject)`.

```csharp
// 화면 Manager (Awake에서 하위 데이터 Manager 초기화, 단계 전환과 전체 닫기만, 팝업 이동은 전달하지 않음)
public class RobotScreenManager : ManagerBase
{
    [SerializeField] private RobotManager robotManager;
    [SerializeField] private WorkManager workManager;

    private void Awake()
    {
        robotManager.Initialize();
        workManager.Initialize();
    }

    public void CloseAllPopups() { PopupService.CloseAll(); }
}

// 데이터 Manager (Initialize에서 연결 + 최초 조회, 조회 → 취소/빈 결과면 버림 → 적용)
public class RobotManager : ManagerBase
{
    [SerializeField] private RobotSummaryUI robotSummaryUI;          // 처음부터 보이는 위젯
    [SerializeField] private RobotDetailPopupUI robotDetailPopupUI;
    [Inject] private IRobotDataSource dataSource;                    // Awake 전에 주입됨
    [Inject] private WorkManager workManager;                        // 작업 현황 팝업 소관 Manager (m_SceneObjects 등록)

    public void Initialize()
    {
        BindViews(robotSummaryUI, robotDetailPopupUI);
        Request(robotSummaryUI, token => dataSource.GetRobotSummaryAsync(token), summary => robotSummaryUI.Initialize(this, summary));
    }

    public void OpenRobotDetail(string robotName)
    {
        if (string.IsNullOrEmpty(robotName)) return;
        Request(robotDetailPopupUI, token => dataSource.GetRobotDetailAsync(robotName, token), detail => robotDetailPopupUI.Initialize(this, detail));
    }

    public void OpenWorkStatus(string robotName) { workManager.OpenWorkStatus(robotName); }
}

// UI (자기 Manager만 앎)
public class RobotDetailPopupUI : UIBase<RobotDetailData>
{
    [SerializeField] private ButtonToggle workStatusButton;
    private string robotName;
    private RobotManager Manager => Owner as RobotManager;

    protected override void OnOpened() { workStatusButton.onClick.AddListener(OnClickWorkStatusButton); }
    protected override void OnClosed() { workStatusButton.onClick.RemoveListener(OnClickWorkStatusButton); }
    protected override void ResetView() { SetInfoOpen(false); }
    public override void SetData(RobotDetailData detail) { robotName = detail.robot_name; ... }

    private void OnClickWorkStatusButton()
    {
        // Manager는 MonoBehaviour라 ?. 대신 != null (Unity fake null)
        if (Manager != null) Manager.OpenWorkStatus(robotName);
    }
}
```

### XXXService
- **2개 이상의 Manager가 참조해야 하는 기능이면 Service로 정의한다.** 앱 전체 기능, 상태(로그인 사용자, 현재 구역 등)도 Service.
- 한 Manager만 쓰면 그 Manager에 두고, 두 번째 Manager가 필요로 할 때 분리한다. 단, 아래 신호가 보이면 처음부터 Service로 만든다.
  - 화면 공통 선택 상태 (현재 구역, 기간 선택, 고른 항목): 여러 화면이 읽고, 바뀌면 다시 조회한다.
  - 같은 ID(구역, 설비, 사용자)를 여러 `OpenXxx`가 인자로 받아 Manager 사이에 전달하고 있다.
  - 같은 private 메서드(조회 보조, 변환)가 DataSource나 Manager 2곳 이상에 복사돼 있다.
- **여러 화면을 한꺼번에 만들 때**(화면별로 나눠 작업하거나 에이전트 여러 개가 동시에 만들 때)는 각 작업이 자기 화면만 보므로 두 번째 사용처를 알 수 없다. 나누기 전에 공통 Service, 공용 유틸, 공용 Data를 정해 먼저 만들고 바인더에 등록한다. 화면 작업은 새 Service를 만들지 않고, 필요하면 결과 보고에 후보로 적는다 (`design-import.md` 0절).
- `IXxxService` 인터페이스 + 일반 클래스(public 기본 생성자, MonoBehaviour 아님)로 만들고 DI에 등록한다. 쓰는 쪽(Manager, Controller, 다른 Service)이 `[Inject] private IXxxService xxxService;`로 받는다. static class로 만들지 않는다.
  - 씬을 넘어 유지되는 기능, 상태(로그인 사용자, 현재 구역 등): `Resources/ProjectBinder`에 등록 (아래 Installer 생성 규칙).
  - 그 씬에서만 쓰는 기능: 그 씬의 Scene Binder에 등록.
  - 판단 기준은 "다른 씬에서도 그 상태를 읽는가". 애매하면 사용자에게 확인한다.
  - 의존 방향: 씬 Service는 프로젝트 Service를 `[Inject]`로 받을 수 있다. 프로젝트 Service는 씬 Service를 받지 않는다 (씬이 바뀌면 사라짐).
  - 정리할 게 있으면 `IDisposable`을 구현한다 (컨테이너가 정리할 때 Dispose).
- 예외: 패키지 인프라 `APIService`, `PopupService`는 이름은 Service지만 static이다. 그대로 쓴다.
- **기존 static Service 전환**은 스킬 폴더의 `legacy-cleanup.md` 2절.
- 프로젝트 설정의 Service 폴더에 둔다.

### Installer 생성 규칙
- **SceneInstaller**: `[Inject]`를 쓰는 오브젝트가 있는 씬마다 하나. 프로젝트 Service만 쓰는 씬도 SceneInstaller가 있어야 주입된다.
  - 없으면 자동으로 만든다: 오브젝트 이름 `SceneInstaller`, 루트 맨 아래(2절 씬 구조), 그 씬의 기본 바인더(`<씬> Sample Binder` / `<씬> Api Binder`) 연결. 씬에서 등록할 것이 없으면 바인더는 비워 둔다.
  - 이미 있으면 새로 만들지 않고 기존 바인더에 등록만 추가한다. 한 씬에 둘 이상 두지 않는다.
- **ProjectInstaller**: 코드로 자동 실행되므로 씬에 만들지 않는다. 프로젝트 Service가 처음 생길 때 `Assets/Resources/ProjectBinder.asset`(SceneBinder 에셋)을 하나 만들고 `m_Classes`에 등록한다. 이름과 위치를 바꾸지 않는다 (`Resources.Load("ProjectBinder")`).
  - 프로젝트에 하나만 둔다. 이미 있으면 등록만 추가한다.
  - Sample / Api 전환이 필요한 DataSource는 ProjectBinder가 아니라 씬 바인더에 둔다.
- 바인더 생성은 Unity MCP로 하고 (SerializedObject로 `m_Classes` 설정 후 저장), MCP가 없으면 메뉴 Create > UnityConv > DI > Scene Binder로 만들도록 안내한다.
- Manager, UI를 모른다. 값 반환이나 이벤트 발행만. 분리해도 Manager의 public 메서드는 유지해 UI 영향 없음.

### DataSource (Network 계층)
- `IXxxDataSource` + `XxxSampleSource` (샘플 JSON, 서버와 같은 응답 래퍼 형식) + `XxxApiSource` (서버 통신 클래스).
- Sample 구현은 `<씬> Sample Binder`, Api 구현은 `<씬> Api Binder`의 Classes에 등록한다. 둘 다 같은 인터페이스라 SceneInstaller의 바인더만 바꾸면 전환된다 (코드의 `useSample` 분기, `new XxxSampleSource()` 금지).
- Manager만 사용. 실패 / 취소 시 null. 조건은 명시적 인자로 받고 `CancellationToken`을 마지막 인자로 받는다. Api 쪽에서 실제로 쓰는 조건(구역 등)은 Sample 쪽이 무시하더라도 인터페이스에서 빼지 않는다.
- SampleSource는 지연, 파일 읽기, 응답 풀기를 직접 쓰지 않고 패키지 `ISampleDataService`를 `[Inject]`로 받는다. 같은 Sample Binder에 `SampleDataService`를 등록한다 (Api Binder에는 넣지 않음).
  - `LoadAsync<T>(path, token)`: 지연 → `Resources/{path}.json`의 `data` (없거나 실패, 취소면 null)
  - `Load<T>(path)`: 지연 없이 읽기 (한 요청에서 여러 파일을 읽을 때), `DelayAsync(token)`: 지연만 (취소면 false)
  - 샘플은 요청 조건을 반영한다. 샘플에 없는 조건(다른 ID 등)이나 한 건짜리 샘플은 그 행을 빌려 쓰되, 응답의 ID와 이름은 요청한 값으로 맞춘다 (조건을 무시하면 어느 항목으로 들어가도 같은 이름이 나옴). 샘플 파일끼리 같은 ID에 다른 이름을 쓰지 않고, 같은 대상의 상태와 건수도 맞춘다 (목록에서 18건인 로봇은 상세에서도 18건).
  - 이름 같은 기준 정보 조회는 SampleSource마다 private으로 만들지 않고 Sample Binder 전용 Service 하나(`ISampleMasterService` 등, 공통 목록 샘플을 읽음)에 두고 `[Inject]`로 받는다. Api Binder에는 넣지 않는다 (서버가 이름을 줌).
- 취소는 시그니처만으로 끝나지 않는다. 받은 토큰을 HTTP 요청과 재시도 대기까지 넘겨 실제 요청을 중단하고, 취소되면 null을 반환하고 실패 로그를 남기지 않는다. 패키지 `APIService`의 GET / POST / 파일 API는 모두 마지막 인자로 토큰을 받는다.
- 프로젝트 서버 통신 클래스에 취소 지원이 없으면 선택 인자 `CancellationToken cancellationToken = default`를 추가하고 위처럼 끝까지 넘긴다 (기존 호출 유지).
- 수정 금지 폴더라 토큰을 넘길 수 없으면 사용자에게 확인한 뒤 그대로 호출한다. 응답은 ManagerBase가 버리지만 네트워크 요청은 끝까지 진행되므로 결과 보고에 적는다.

### XXXController
Manager가 하던 일 중 **데이터 조회와 UI 전달이 아닌 기능**(오브젝트 동작, 연출, 카메라, 3D 상호작용)을 떼어낸 컴포넌트. 데이터를 다루면 Manager, 다루지 않으면 Controller.
- 이름은 기능 + Controller (`LookAtController`), 기능 하나에 하나, 자신을 제어하는 Manager의 자식 오브젝트.
- Manager, UI를 모른다. Manager → Controller public 메서드 한 방향, 알릴 일(클릭 등)은 `public event Action<T>`.
- Controller를 새로 만들거나 3D 상호작용을 옮길 때는 스킬 폴더의 `controller.md`를 읽는다 (대상 참조, 프리팹 Controller, Raycast 클릭, 여러 Manager가 제어할 때).

### 씬 구조
- 루트 순서는 아래로 고정한다. 3D 콘텐츠 그룹(이름은 컨텍스트 기반)은 `Manager`와 `SceneInstaller` 사이에 둔다.
```
Directional Light
MainCamera                 (Unity 기본 이름 Main Camera를 바꿈, 태그 MainCamera 유지)
Canvas
EventSystem
Manager                    (정리용 그룹, 컴포넌트 없음)
├ RobotScreenManager       (화면 Manager)
│ ├ RobotManager           (데이터 Manager)
│ └ LookAtController       (이 Manager가 제어하는 Controller)
└ ...
Environment                (3D 콘텐츠 그룹, 예시)
SceneInstaller             (항상 맨 아래)
```
- **Canvas는 씬에 하나, 이름은 `Canvas`**. 새 UI는 이 Canvas 아래에 만든다. 메뉴로 UI를 만들다 Canvas가 새로 생기면 UI를 기존 Canvas로 옮기고 새 Canvas는 지운다.
  - 사용자가 Canvas를 따로 요청하면 요청한 이름으로, 이름 지정이 없으면 요청 내용에 맞게 짓는다 (`PopupCanvas`).
  - 3D 오브젝트 위 라벨처럼 World Space가 필요한 UI는 요청이 없어도 Canvas를 따로 만들고, 같은 방식으로 이름을 짓는다 (`RobotLabelCanvas`).
  - 기존 씬에 Canvas가 여러 개면 범위 밖 Canvas는 합치지 않고 결과 보고에 적는다 (정렬 순서, 스케일이 바뀜).
- 기존 씬은 정리 범위 안의 오브젝트만 이 구조로 옮기고, 옮긴 내용을 결과 보고에 적는다.

### UI 컴포넌트 (패키지 제공)
- 버튼과 토글은 `ButtonToggle`을 쓴다. 모드(Button / Toggle)는 인스펙터 툴바로 정한다.
  - Button 모드: `onClick`. Toggle 모드: `onValueChanged(bool)`, `isOn`, `group`(ToggleGroup).
  - On/Off 모습은 `Off/On Color`, `Off/On Sprite`로 정한다. On Sprite가 비어 있으면 색만 바뀐다. 바꾸는 대상은 Target Graphic이다.
  - 값을 이벤트 없이 바꿀 때는 `SetIsOnWithoutNotify`. 그룹에서 켜진 토글 조회는 `group.ActiveButtonToggles()`, `group.AnyButtonTogglesOn()`.
  - XXXUI는 `OnOpened`에서 `onClick` / `onValueChanged`에 리스너를 등록하고 `OnClosed`에서 해제한다.
- 둥근 모서리 이미지는 `RoundImage`를 쓴다 (Sprite는 Image 모드, Texture(RenderTexture 등)는 `sourceType = RawImage` + `texture`). 새로 만들 때는 메뉴 GameObject > UI (Canvas) > Button Toggle / Round Image.
- **Figma 화면 가져오기**: UnityConv 창의 Figma 가져오기(토큰) 또는 토큰 없이 Claude가 직접 가져오기. 사용자가 Figma 링크로 새 UI를 요청하면 가져왔는지 먼저 확인하고, 절차와 가져온 뒤 구조 변환 규칙은 스킬 폴더의 `design-import.md`를 따른다.

## 3. 코드 컨벤션 (공통)
- **필드 이름**: private / protected / internal(`[SerializeField]`, `[Inject]` 포함)은 camelCase, public은 PascalCase. 접두사(`_`, `m_`, `text_`) 없음. `[SerializeField] private` + `[Header]`로 묶는다.
  - 용도 + 타입 순: `closeButton`, `closeButtonText`(CloseButton 안의 Text), `contentRect`, `robotInfoUI`, `robotManager`. TMP와 Text는 `Text`, RectTransform은 `Rect`.
  - GameObject는 오브젝트 이름 그대로, 묶음은 `Group`, 큰 화면 단위는 `Panel`로 끝낸다 (`emptyGroup`, `detailPanel`).
  - List와 배열은 `xxxList` (`closeButtonList`). Data 목록은 `robotDataList`(`List<RobotData>`), 목록 Data 클래스는 `robotListData`(`RobotListData`)로 구분한다.
  - bool은 `is` / `has` / `can` (`isOpen`). 매개변수, 지역 변수는 필드와 같은 이름을 쓰지 않는다.
  - 예외: Data 필드는 서버 응답과 같은 snake_case.
- 메서드, 속성, 이벤트, 상수(static readonly 포함)는 접근 수준과 관계없이 PascalCase.
- 메서드 호출은 위치 인자만 쓴다 (named argument 금지).
- 주석은 핵심만 한 줄. 항목 구분에 `·`를 쓰지 않고 `,` 또는 `/`를 쓴다.
- 이벤트 구독, 해제는 OnEnable / OnDisable (UIBase 자식은 OnOpened / OnClosed).
- 표시 문구는 인스펙터 string. 값 없음 표시, 입력 시스템, 상태 Tag는 프로젝트 설정의 공용 유틸을 쓴다.
- **static은 최소로 쓴다.** 상태, 설정, 바꿔 끼울 구현, 외부 접근(서버, 파일, 씬)이 있으면 static이 아니라 Service + DI다. static으로 두는 것은 상수와 상태 없는 계산 함수뿐이다 (패키지 `APIService`, `PopupService`는 예외).
- **공용 유틸**: UI와 Data는 `[Inject]`를 받지 못하므로, 둘이 같이 쓰는 상태 없는 계산(값 없음 판단, 날짜 파싱, 표시 변환)은 프로젝트 공용 static 클래스로 둔다.
  - 값 없음 상수와 판단(`NoValue`, `GetHasValue`)은 공용 유틸 하나에 둔다. Data마다 다시 선언하지 않는다.
  - "값이 있으면 포맷, 없으면 빈 문구" 같은 표시 변환도 공용 유틸 메서드로 쓴다 (포맷 문자열과 빈 문구는 UI 인스펙터 값을 넘김).
  - 본문이 같은 메서드가 2곳 이상이면 옮긴다. Data의 서버 상태 코드 → enum 변환, 같은 지표 계산(비율, 합계), 날짜 형식과 파싱은 Data마다 쓰지 않고 공용 유틸에 둔다 (Data 메서드는 유틸을 부르는 한 줄로). UI의 같은 표시 코드는 공용 View 컴포넌트(2절 XXXUI).
- C# 관례대로 약어도 파스칼 (`KpiManager`).
- 편집 전 파일을 다시 읽고, 요청 범위 밖은 고치지 않는다. 단, 이름 변경에 따른 호출부 수정은 범위 밖이어도 한다 (5절).

## 4. 절차

### 기존 코드 정리
1. **조사**: 임시 데이터(`CreateSample*`, `useSample`, 하드코딩), 직접 조회, 조건 비교 코드, 싱글톤 `.Instance`, static 상태 사용을 찾는다. UI를 위젯 / 팝업, 조건 변경이 있는 UI로 분류한다. 다른 Manager에 비슷한 코드가 있는지, 다른 씬이 참조하는 타입인지(`.meta` guid로 씬, 프리팹 검색 + 타입명 grep) 확인한다.
2. **Data**: 이름 규칙대로 Data 폴더로 옮기고, 공통 계산을 `GetXxx()`로.
3. **DataSource**: 인터페이스, Sample, Api, 샘플 JSON, API 경로 등록. 기존 `new XxxSampleSource()`, `useSample` 분기는 지우고 바인더로 옮긴다.
   - 바인더가 없으면 **자동으로 만든다**: 프로젝트 설정의 바인더 폴더에 `<씬> Sample Binder.asset`, `<씬> Api Binder.asset`을 만들고 `m_Classes`에 구현 MonoScript를 넣는다 (2절 Installer 생성 규칙).
4. **Base**: 패키지 클래스를 쓴다 (0절). `using UnityConv.Bases;` / `using UnityConv.Network;` / `using UnityConv.DI;` 추가.
5. **UI**: UIBase 상속, Initialize 규칙, 요청은 Manager로, 조회, 조건 비교 코드 제거.
6. **Manager**: 화면 Manager + 데이터 Manager, `[Inject]`로 DataSource, Request로 조회와 Initialize. `.Instance`는 `legacy-cleanup.md` 1절대로 `[Inject]`로 바꾼다. 여러 Manager가 같은 조건 값이나 같은 보조 코드를 쓰면 2절 Service 신호대로 Service로 뺀다.
7. **씬 연결**: Manager GameObject 추가, 참조 연결. SceneInstaller, ProjectBinder는 2절 Installer 생성 규칙대로 만들거나 등록만 추가한다. 오브젝트 위치는 2절 씬 구조를 따른다. 다른 Manager가 `[Inject]`로 받는 Manager(팝업 대상, 화면 Manager)와 기존 싱글톤 Manager는 `m_SceneObjects`에 넣는다. 씬 저장이 큰 재직렬화를 만들면 5절 YAML 편집 규칙대로 그 목록만 고친다.
8. **검증**: 컴파일 에러 0, `[DI]` 경고 0, 플레이 모드에서 모든 UI 열기, 조건 변경, 빠른 연타, 응답 전 닫기, 화면 전환. 플레이 후 씬 dirty 아님, `git status`로 범위 밖 변경 없음.
   - 확인은 콘솔 로그와 텍스트 상태(오브젝트 활성 여부, 컴포넌트 값, `IsShown`)로 한다. **스크린샷은 사용자가 요청할 때만** 찍는다 (이미지 한 장이 코드 파일 수십 개만큼 토큰을 씀). 단, 새 UI를 만들었으면 잘림, 겹침 확인용으로 한 장 찍는다.
   - UI를 새로 만들었거나 레이아웃을 바꿨으면 스킬 폴더의 `ui-verify.md` 절차(구조 점검 → 화면 점검 → 토글 누르며 점검 → 실제 클릭으로 버튼 동작 → Figma와 나란히 보기)로 점검, 보정한다. 도구는 패키지 `UIAudit`.
   - **조건 바꿔 열기**: ID나 조건을 받는 팝업은 서로 다른 값 두 개로 열어 제목, 이름, 내용이 바뀌는지 본다 (샘플이 조건을 무시하는지 확인).
   - **DI, 중복 점검** (결과 보고 전, 이번에 만든 코드 기준): 아래가 나오면 2절 Service 규칙이나 3절 공용 유틸로 옮기거나, 옮기지 않은 이유를 보고에 적는다.
     - 본문이 같은 메서드가 여러 파일에 있다: 스킬 폴더의 `python3 find-duplicates.py <스크립트 폴더>` (이름만 같은 메서드는 내용이 달라 보지 않음). 옮길 곳은 Data → 공용 유틸, UI → 공용 View 컴포넌트, Manager / DataSource → Service. 이미 유틸이나 다른 Manager를 부르는 한 줄짜리 본문은 통과.
     - 같은 ID나 선택 값을 인자로 받는 `OpenXxx`가 여러 개다 (공통 상태 Service 후보).
     - 화면 Manager에 다른 Manager를 그대로 부르기만 하는 `OpenXxx`가 있다 (`[Inject]`로 직접 부르기).
     - Data마다 같은 상수나 static 판단 메서드가 있다 (공용 유틸 후보).
     - 지금 선택 상태(고른 항목 등)를 인자로 넘기는 `OpenXxx`가 있다 (대상 Manager가 Service에서 읽기).
     - 주석에 `·`가 있다 (`grep -rn "//.*·"`).
     - `[Inject]`로 받는 타입이 바인더(씬 / ProjectBinder)에 등록돼 있다 (`[DI]` 경고 0으로 확인).
   - 바인더나 DI 구현을 새로 만들었거나 바꿨으면 대상 플랫폼 Player 빌드를 한 번 실행해 Sample / Api 바인딩을 확인한다 (스트리핑). 못 하면 보고에 적는다.
   - MCP가 없어 씬 연결이나 플레이 검증을 못 하면 코드까지만 완료로 보고하고, 남은 연결 작업을 목록으로 적는다.
   - 씬, 프리팹 YAML은 통째로 읽지 않고 guid, 오브젝트 이름으로 grep해 필요한 블록만 본다.
9. **결과 보고**: 변경한 파일 / 실행한 검증과 결과 / 실행하지 못한 검증과 이유 / 남은 수동 작업(인스펙터 연결 등)을 나눠 적는다. 시작 때 기록한 `git status`와 비교해 이번 변경만 적는다.
10. 화면 단위로 단계 적용, 커밋은 사용자 요청 시.

### 신규 기능(새 팝업, 위젯, 화면) 개발
처음부터 이 구조로 만든다.
0. **기획 확인**: `<Unity 프로젝트>/UserSettings/UnityConvContext.json`(UnityConv 창 설정 요약, 읽기 전용)을 먼저 읽는다. Notion 기획서 기준이면 `design-import.md` 1절대로 `UserSettings/UnityConvClaudeWork.json`을 쓴다.
   - 기획서와 Figma로 화면을 새로 만들면 스킬 폴더의 `design-import.md` 절차(기획서 화면 절만 읽기 → 팝업 노드 확인 → 토큰 없이 가져오기 → 구조 변환 → 검증)를 따른다.
1. **소속 정하기**: 기존 데이터 Manager 소관이면 거기에 추가, 새 데이터 단위면 데이터 Manager를 새로 만들어 화면 Manager 자식에 둔다. 다른 Manager가 이 팝업을 열면 `m_SceneObjects`에 등록하고, 여는 쪽이 `[Inject]`로 받는다.
2. **Data**: 서버 응답 형식대로 `XxxData` / `XxxListData`, 계산은 `GetXxx()`.
3. **DataSource**: 인터페이스에 `GetXxxAsync(조건, CancellationToken)` 추가, Sample(샘플 JSON, `ISampleDataService` 주입), Api 구현. 새 구현은 Sample / Api 바인더에 등록 (없으면 위 3단계처럼 생성).
4. **UI**: `UIBase<XxxData>` 상속, `SetData`, `OnOpened` / `OnClosed`, `ResetView`. 화면 이동, 조건 변경은 자기 Manager 메서드.
5. **Manager**: `[Inject] private IXxxDataSource dataSource;`, 공통 선택 상태는 그 Service를 `[Inject]`로 받아 읽음, `OpenXxx` / `RequestXxx`에서 `Request(ui, fetch, apply)`, 연결 UI는 `[SerializeField]` + `BindViews`.
6. **오브젝트, 프리팹 이름**: 스크립트 이름, 연결된 필드 이름의 PascalCase와 같게 (5절).
7. **씬 연결, 검증**: 위 7, 8과 같음. UI 점검, 보정은 `ui-verify.md`.

## 5. 이름 변경 주의
- 클래스, 파일 이름은 `.meta`를 같이 옮겨 guid 유지 (씬, 프리팹 연결 유지).
  - MonoBehaviour 클래스 이름을 바꾸면 guid가 유지돼도 프리팹의 `m_EditorClassIdentifier`에 옛 이름이 남을 수 있다. 옛 이름으로 grep해 남아 있으면 SerializedObject로 새 이름을 넣고 저장한다.
- 기존 코드를 정리할 때 필드 이름은 3절 규칙으로 바꾼다. 새 코드에는 아래 어트리뷰트를 쓰지 않는다.
  - **1차 정리**: 직렬화되는 필드(`[SerializeField]`, public 필드) 이름을 바꾸면 `[FormerlySerializedAs("old")]`를 붙인다 (범위 밖 씬, 프리팹의 연결 유지). public 멤버는 다른 파일의 호출부도 같이 바꾼다.
  - public 메서드 이름을 바꾸면 씬, 프리팹의 UnityEvent 연결(`m_MethodName: 옛이름`)도 grep해 같이 고친다 (이름 문자열로 연결돼 있어 컴파일 에러가 나지 않음).
  - **2차 정리**(`FormerlySerializedAs` 지우기)는 사용자가 요청할 때만, 스킬 폴더의 `legacy-cleanup.md` 3절.
- **오브젝트 이름은 연결된 필드 이름의 PascalCase**로 한다 (`closeButtonText` → `CloseButtonText`, XXXUI / XXXManager가 붙은 오브젝트는 스크립트 이름). 필드가 없는 오브젝트도 같은 방식(`HeaderGroup`). 같은 스크립트가 여럿이면 `RobotFloatLabelUI_AGV-01`처럼 뒤에 구분자.
  - 기존 오브젝트 이름을 바꾸기 전에 Animator 클립 경로, `Find("...")` 문자열, 다른 씬의 이름 오버라이드를 검색한다. 걸리면 같이 고치거나 이름을 유지하고 보고한다.
- 프리팹 루트 이름은 파일 이름을 따르므로 `AssetDatabase.RenameAsset`으로 프리팹 파일 이름을 바꾼다 (guid 유지). 상위 프리팹, 씬의 중첩 인스턴스 이름 오버라이드(`propertyPath: m_Name`)도 같이 고친다. 작업 씬이 아닌 다른 씬의 오버라이드는 건드리지 않는다.
- 씬, 프리팹 편집은 Unity MCP(에디터 API)로 하고 저장한다. YAML 직접 편집은 예외적으로만 허용하며 조건은 `legacy-cleanup.md` 4절.

## 6. 보류 (구현하지 말고 필요 시 사용자와 논의)
- 로딩, 에러 공통 처리 (서버 통신 실패 정보 → 프로젝트 Service)
- 다른 씬이 쓰는 enum 이동 (사용자가 원할 때만)
- 저장, 삭제 같은 변경 작업의 공통 처리 (중복 실행 방지, 요청 중 닫힘, 성공 후 재조회). 지금 `Request`는 조회 전용이다.
- 실패, 빈 결과의 화면 처리 기준 (실패 시 기존 결과 유지 여부, 실패 안내, 재시도)

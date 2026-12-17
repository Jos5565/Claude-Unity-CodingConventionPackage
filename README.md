# UnityConv (`com.jos.unityconv`)

Unity 프로젝트에서 **Manager / UI / Data / Service** 구조로 화면 코드를 만들기 위한 패키지입니다.
설치 한 번으로 아래 네 가지가 같이 들어옵니다.

| 구성 | 내용 |
|---|---|
| **Base 코드** | `ManagerBase`, `UIBase<TData>`, `PopupService` (`UnityConv.Bases`) |
| **Network 코드** | `APIService`, `APIStore`, `APIResponse<T>`, 샘플 JSON 읽기 `SampleDataService` (`UnityConv.Network`) |
| **UI 컴포넌트** | `ButtonToggle`(버튼 + 토글), `RoundImage`(둥근 모서리 이미지) (`UnityConv.UI`) |
| **Claude Code 스킬** | `/code-conv`: 화면 하나를 이 구조로 새로 만들거나 정리. `/code-conv-all`: 기획서의 여러 화면을 순서대로 개발 |

설치하면 [Unity-MCP](https://github.com/CoplayDev/unity-mcp)를 같이 설치할지도 묻습니다. Claude Code가 Unity 에디터를 직접 다룰 때 필요합니다.

> **v1(`com.jos.code-conv`)이나 `com.jos.uguitemplate`를 쓰고 있다면** 아래 [v1에서 옮기기](#v1에서-옮기기)를 먼저 보세요.

---

## 설치

파일을 직접 내려받을 필요는 없습니다. Unity Package Manager가 아래 git 주소로 GitHub에서 패키지를 받아 옵니다.

```
https://github.com/Jos5565/Claude-Unity-CodingConventionPackage.git?path=/UnityCodingConvention/Packages/com.jos.unityconv#v2.15.0
```

### 준비
- **git 설치**: Unity가 git 명령으로 패키지를 받습니다. 터미널에서 `git --version`이 실행되는지 확인하세요. git을 새로 설치했다면 Unity Hub와 에디터를 다시 시작해야 합니다.
- **Unity 6 (6000.0) 이상**: UI 컴포넌트가 `com.unity.ugui` 2.0.0을 씁니다. 이 의존성은 자동으로 설치됩니다.
- **macOS, Windows 모두 지원**합니다. Windows는 [Git for Windows](https://git-scm.com/download/win)를 설치하세요.

### 1. 패키지 추가 (둘 중 하나)

**방법 A. Package Manager 화면에서 (가장 쉬움)**
1. Unity에서 **Window > Package Manager**를 엽니다.
2. 왼쪽 위 **+ > Install package from git URL...** 을 고릅니다.
3. 위 주소를 붙여 넣고 **Install**을 누릅니다.

**방법 B. `Packages/manifest.json`에 직접 추가 (팀 프로젝트에 권장)**
`dependencies`에 한 줄을 추가합니다.

```json
{
  "dependencies": {
    "com.jos.unityconv": "https://github.com/Jos5565/Claude-Unity-CodingConventionPackage.git?path=/UnityCodingConvention/Packages/com.jos.unityconv#v2.15.0",
    ...
  }
}
```

방법 A로 설치해도 `manifest.json`에 같은 줄이 들어갑니다. 이 파일을 프로젝트 git에 커밋하면, 다른 팀원은 **pull만 받고 Unity를 열면 자동으로 설치**됩니다.

### 2. Unity 열기
처음 열면 자동으로 두 가지가 진행됩니다.

1. **스킬 설치**
   - 패키지 안의 스킬이 **개인 스킬 폴더**에 복사됩니다. 이 PC에서 여는 모든 Claude Code 세션에서 보입니다.

     | OS | 설치 위치 |
     |---|---|
     | macOS | `~/.claude/skills/` 아래 `code-conv/`, `code-conv-all/` |
     | Windows | `%USERPROFILE%\.claude\skills\` 아래 `code-conv\`, `code-conv-all\` (예: `C:\Users\<이름>\.claude\skills\code-conv\`) |

   - `CLAUDE_CONFIG_DIR` 환경 변수를 쓰고 있으면 그 폴더의 `skills/`에 설치됩니다. Unity Hub를 실행할 때 이 변수가 잡혀 있어야 합니다(시스템 환경 변수로 설정).
   - Console에 `[UnityConv] /code-conv 스킬 설치`처럼 스킬마다 로그가 찍힙니다. 설치된 폴더는 **Tools > UnityConv > UnityConv** 창의 Claude 스킬 **폴더**로 열 수 있습니다.
2. **Unity-MCP 설치 확인**
   - 설치돼 있지 않으면 대화상자가 뜹니다. **설치**, **다시 묻지 않음**, **나중에** 중 하나를 고릅니다.
   - 나중에 설치하려면 **Tools > UnityConv > UnityConv** 창의 Unity-MCP **설치**를 씁니다.

### 3. Claude Code에서 사용
Claude Code를 엽니다. 개인 스킬이라 **어느 폴더에서 열어도** `/code-conv`와 `/code-conv-all`이 보입니다. 이미 열려 있던 세션에도 바로 반영됩니다.

> 작업할 Unity 프로젝트 폴더(또는 그 위 git 루트)에서 여는 것을 권장합니다. 스킬이 그 프로젝트의 `CLAUDE.md`(`code-conv 프로젝트 설정`)를 읽기 때문입니다.

```
/code-conv 프로젝트 설정 만들기
/code-conv 로그인 화면 정리
/code-conv 새 상세 팝업 개발
/code-conv-all 주문 탭 남은 화면
```

- `/code-conv`: 화면 하나를 만들거나 기존 코드를 정리합니다.
- `/code-conv-all`: 기획서의 여러 화면을 순서대로 만듭니다. 화면마다 새 서브에이전트가 `/code-conv` 규칙으로 개발하고, 처음에 작업 범위를 확정하면 화면마다 묻지 않고 끝까지 진행합니다 (결정이 꼭 필요할 때만 멈춤). 중간에 끊기면 `/code-conv-all 이어서`로 계속합니다.

처음에는 `/code-conv 프로젝트 설정 만들기`를 실행합니다. 프로젝트를 조사해서 `CLAUDE.md`에 넣을 설정 초안(씬, 폴더, 수정 금지 폴더 등)을 보여 주고, 확인을 받은 뒤 추가합니다.

---

## v1에서 옮기기

v2에서 패키지 이름이 `com.jos.code-conv`에서 `com.jos.unityconv`로 바뀌었습니다. 예전에 따로 배포하던 UI 라이브러리(`com.jos.uguitemplate`)도 이 패키지에 들어왔습니다.

1. `manifest.json`에서 예전 줄을 **지웁니다**.
   - `"com.jos.code-conv": ...`
   - `"com.jos.uguitemplate": ...` (쓰고 있었다면)
2. 위 [설치](#설치)의 새 줄을 추가합니다.
3. `com.jos.uguitemplate`를 쓰던 코드는 `using UGUICUSTOM;`을 `using UnityConv.UI;`로 바꿉니다.
   - 두 패키지를 같이 설치하면 같은 이름의 클래스가 두 개가 되어 컴파일 에러가 납니다. 반드시 예전 패키지를 먼저 지우세요.
   - `ButtonToggle`은 v2에서 이벤트 이름이 `OnClick` → `onClick`, `IsOn` → `onValueChanged`로 바뀌었습니다. 씬과 프리팹에 저장된 연결은 그대로 유지됩니다. 코드에서 직접 부르던 곳만 바꾸면 됩니다.
4. 스킬은 새 패키지가 개인 스킬 폴더에 다시 설치합니다. v2.0 이하가 프로젝트에 설치했던 `.claude/skills/code-conv/`는 자동으로 지워집니다. 따로 할 일은 없습니다.

---

## 업데이트

주소 끝의 `#v2.15.0`은 버전 태그입니다. 태그로 고정해야 팀원 모두가 같은 버전을 받습니다.

Package Manager의 **Update** 버튼은 git 패키지에서 같은 태그를 다시 받기만 해서 새 버전으로 올라가지 않습니다. 대신 패키지의 업데이트 메뉴를 씁니다 (v2.3.0부터).

1. **Tools > UnityConv > UnityConv** 창의 **업데이트 확인**을 누릅니다. Unity를 열 때도 하루에 한 번 자동으로 확인합니다.
2. 새 버전이 있으면 `v2.15.0 → v2.16.0` 대화상자가 나옵니다. **업데이트**를 누르면 그 태그로 다시 설치하고, `manifest.json`도 Unity가 바꿉니다.
   - **이 버전 건너뛰기**를 고르면 그 버전은 자동 확인에서 다시 묻지 않습니다. 메뉴로는 언제든 확인할 수 있습니다.
3. 스킬도 새 버전으로 다시 설치됩니다.

새 버전은 저장소의 `vX.Y.Z` 태그를 `git ls-remote`로 읽어서 찾습니다. 패키지를 받을 때와 같은 git 로그인 정보를 쓰므로 Private 저장소에서도 동작합니다.

v2.2.0 이하에서는 메뉴가 없으니 `manifest.json`의 주소 끝을 `#v2.15.0`으로 한 번 직접 바꿉니다. [Tags](https://github.com/Jos5565/Claude-Unity-CodingConventionPackage/tags)에서 버전 목록을 볼 수 있습니다.

> 태그 없이 `#main`을 쓰면 받을 때마다 최신 코드가 들어옵니다. 팀원마다 버전이 달라질 수 있어 권장하지 않습니다.

## 문제 해결

| 증상 | 확인할 것 |
|---|---|
| `No 'git' executable was found` | git이 설치돼 있는지 확인하고, 설치한 뒤 Unity Hub와 에디터를 다시 시작합니다 |
| `Unable to find package` / 404 | 주소의 `?path=`와 `#태그`가 정확한지 확인합니다 |
| 업데이트 확인 실패 (`git ls-remote`) | 터미널에서 `git ls-remote --tags <저장소 주소>`가 되는지 확인합니다. Private 저장소면 git 로그인이 필요합니다 |
| `/code-conv`가 안 보임 | 1) Console에 `[UnityConv] /code-conv 스킬 설치` 로그가 있는지, UnityConv 창의 Claude 스킬 **폴더**로 폴더가 열리는지 확인합니다. 2) 개인 스킬 폴더(`skills`)가 세션 중에 처음 생겼다면 세션 안에서 `/reload-skills`를 실행하거나 새로 엽니다. 3) 그래도 안 되면 UnityConv 창의 스킬 **다시 설치**를 누릅니다 |
| `더 높은 버전 ... 이미 설치돼 있어 건너뜁니다` 로그 | 다른 프로젝트가 더 높은 버전의 스킬을 설치한 상태입니다. 개인 폴더는 PC에 하나라 낮은 버전으로 덮어쓰지 않습니다. 이 프로젝트 버전으로 바꾸려면 UnityConv 창의 **다시 설치**를 씁니다 |
| Windows에서 스킬 설치 실패 | Console의 `[UnityConv] 스킬 설치 실패` 메시지를 확인합니다. 백신이나 OneDrive가 `%USERPROFILE%\.claude` 폴더를 잠그고 있지 않은지 확인합니다 |
| `UnityConv` 네임스페이스를 못 찾음 | 코드가 자체 `.asmdef` 안에 있다면 References에 `UnityConv`(Bases, Network), `UnityConv.DI`, `UnityConv.UI` 중 필요한 것을 추가합니다 |
| 같은 이름의 클래스가 두 개라는 에러 (`ButtonToggle` 등) | `com.jos.uguitemplate`가 아직 설치돼 있습니다. 지우세요 |
| 샘플 플레이 중 `InvalidOperationException ... UnityEngine.Input class` | 아래 [샘플](#샘플)의 입력 설정 안내를 보세요 |

---

## 스킬 파일 관리

- 개인 스킬 폴더의 `code-conv/`, `code-conv-all/`은 **패키지가 만드는 폴더**입니다. 직접 수정하지 마세요.
  - 패키지 버전이나 내용이 바뀌면 통째로 다시 설치됩니다. 더 높은 버전이 이미 있으면 덮어쓰지 않습니다.
  - 프로젝트마다 다른 내용은 프로젝트 `CLAUDE.md`의 `code-conv 프로젝트 설정` 섹션에 둡니다.
- 프로젝트 git에는 아무것도 생기지 않습니다. 팀원은 각자 Unity를 열 때 자기 PC에 설치됩니다.
- 다시 설치와 폴더 열기는 **Tools > UnityConv > UnityConv** 창의 Claude 스킬 줄에서 합니다. 두 스킬을 한 번에 설치합니다.
- 같은 이름으로 직접 만든 스킬 폴더가 있으면 지우지 않고 `.claude/<스킬 이름>.backup-날짜/`로 옮깁니다. 이전 이름인 `df-clean-code` 폴더가 남아 있으면 Console에 삭제 안내가 나옵니다.

---

## 코드 사용 예

```csharp
using UnityConv.Bases;

// 데이터 Manager: 조회 → (취소, 빈 결과면 버림) → UI 초기화
public class RobotManager : ManagerBase
{
    [SerializeField] private RobotDetailPopupUI robotDetailPopupUI;
    private IRobotDataSource dataSource;

    public void Initialize(ScreenManager screen, IRobotDataSource source)
    {
        dataSource = source;
        BindViews(robotDetailPopupUI);
    }

    public void OpenRobotDetail(string robotName)
    {
        Request(robotDetailPopupUI, token => dataSource.GetRobotDetailAsync(robotName, token), detail => robotDetailPopupUI.Initialize(this, detail));
    }
}

// UI: 받은 데이터로 그리기만, 요청은 자기 Manager에
public class RobotDetailPopupUI : UIBase<RobotDetailData>
{
    private RobotManager Manager => Owner as RobotManager;

    protected override void ResetView() { /* 스크롤, 접힘 초기화 */ }
    public override void SetData(RobotDetailData detail) { /* 그리기 */ }
    public void OnClickClose() => PopupService.Close(this);
}
```

- `ManagerBase.Request`
  - 같은 UI에 새 요청이 오거나, UI가 닫히거나, Manager가 꺼지면 이전 요청을 자동으로 취소합니다.
  - 늦게 온 응답은 버립니다.
- `UIBase.Initialize`
  - 닫혀 있으면 `PopupService.Push`로 열고 `ResetView`를 부른 뒤 `SetData`를 합니다.
  - 이미 열려 있으면 `SetData`만 합니다.
- `PopupService`
  - 씬 오브젝트가 필요 없는 static 전역 팝업 스택입니다. `Push`, `Close`, `Back`, `CloseAll`, `Get<T>()`를 제공합니다.
  - 새 팝업을 `Push`하면 이전 팝업은 닫히지 않고 **가려집니다**. 진행 중 요청과 스크롤, 필터 같은 화면 상태가 유지되고, 뒤로 돌아오면 다시 조회하거나 리셋하지 않습니다.
  - `Close`, `Back`, `CloseAll`로 스택에서 빠질 때만 닫힘으로 처리합니다 (요청 취소, 다음에 열 때 리셋). 가려졌는지는 `UIBase.IsCovered`로 알 수 있습니다.

### Network
- `APIStore` 에셋(서버 주소, API 이름과 경로 목록)을 `Resources` 폴더에 **`APIConfig`** 이름으로 둡니다 (예: `Assets/Resources/APIConfig.asset`). `APIService`가 처음 쓸 때 읽으므로 씬에 오브젝트가 필요 없습니다.
  - 서버 주소는 **Servers** 목록에 여러 개(예: `Dev`, `Release`) 등록하고 **Selected Server**로 기본 서버를 고릅니다. API 경로 목록은 모든 서버가 같이 씁니다.
  - 실행 중에는 `APIService.Store.SelectServer("Release")`로 바꿀 수 있습니다 (에셋 값은 바뀌지 않음).
  - v2.4.0 이하의 `ServerUrl` 하나짜리 에셋은 열면 `Default` 서버로 자동으로 옮겨집니다.
  - 다른 에셋을 쓰려면 `APIService.Store`에 직접 지정합니다.
  - v2.5.0부터 `NetworkManager`는 쓰지 않습니다. 기존 씬에 있으면 APIStore를 `Resources/APIConfig`로 옮기고 오브젝트를 지우세요 (그대로 두면 경고만 나오고 동작은 합니다. 다음 버전에서 삭제).
- 그다음 `APIService.GetAsync<T>("apiName", keys, token)`처럼 API 이름으로 호출합니다.
  - GET, POST, 파일 API는 모두 마지막 인자로 `CancellationToken`을 받습니다. 취소되면 요청을 중단하고 실패 로그 없이 null을 돌려줍니다.
- 응답 형식은 `{ success, code, message, data }`(`APIResponse<T>`)를 기준으로 합니다.
- 서버가 보낸 쿠키(Set-Cookie)는 보관했다가 이후 요청에 붙입니다.
- v2.2.0부터 액세스 토큰(`APIService.AccessToken`, Authorization 헤더, 토큰 재발급)은 지원하지 않습니다. 필요하면 프로젝트에서 직접 헤더를 붙이세요.
- 파일 응답의 확장자를 판별하려면 `APIService.ExtensionDetector`에 판별 함수를 등록합니다. 판별 함수의 예시는 샘플에 있습니다.

**샘플 데이터 읽기** (v2.15.0): 서버 대신 `Resources`의 샘플 JSON(서버와 같은 `APIResponse` 형식)을 돌려주는 SampleSource가 지연, 파일 읽기, 응답 풀기를 직접 쓰지 않도록 `ISampleDataService`를 제공합니다.
- 씬의 Sample Binder **Classes**에 `SampleDataService`를 등록하고 (Api Binder에는 넣지 않음), SampleSource에서 `[Inject] private ISampleDataService sampleDataService;`로 받습니다.
- `LoadAsync<T>(path, token)`: 지연(기본 300ms, `DelayMs`) 뒤 `Resources/{path}.json`의 `data`. 파일이 없거나 `success`가 아니거나 취소되면 null.
- `Load<T>(path)`: 지연 없이 읽기, `DelayAsync(token)`: 지연만 (취소되면 false).

```csharp
[Preserve]
public class RobotSampleSource : IRobotDataSource
{
    private const string SamplePath = "SampleData/Robot";
    [Inject] private ISampleDataService sampleDataService;

    public Task<RobotData> GetRobotAsync(string robotName, CancellationToken token)
    {
        return sampleDataService.LoadAsync<RobotData>(SamplePath, token);
    }
}
```

### DI (씬 단위 의존성 주입)
`using UnityConv.DI;` 씬에 필요한 인스턴스(DataSource, Service, 설정 에셋)를 **Manager, Controller, Service**의 `[Inject]` 필드에 넣습니다. Service는 static 클래스가 아니라 `IXxxService` + 일반 클래스로 만들어 바인더에 등록합니다 (씬 안에서만 쓰면 씬 바인더, 씬을 넘어 유지되면 아래 ProjectBinder). 바인더가 만드는 클래스끼리도 `[Inject]`로 서로 받습니다 (예: SampleSource가 `ISampleDataService`).

1. **Create > UnityConv > DI > Scene Binder**로 바인더 에셋을 만듭니다.
   - **Classes**: `new`로 만들 클래스 (예: `RobotSampleSource`). 기본 생성자가 있는 일반 클래스만 넣습니다.
   - **Assets**: 그대로 등록할 ScriptableObject (예: `APIStore`).
   - 샘플용(`Sample Binder`)과 서버용(`Api Binder`)을 따로 만들면, 바인더만 바꿔 끼워 샘플 데이터와 서버를 오갈 수 있습니다.
2. 씬에 빈 오브젝트를 만들고 **Scene Installer** 컴포넌트를 붙인 뒤 바인더를 연결합니다. 씬마다 하나만 둡니다.
   - **Scene Objects**: 그대로 등록할 이 씬의 컴포넌트.
3. Manager에서 `[Inject] private IRobotDataSource dataSource;`처럼 받습니다. 인터페이스로 받으면 바인더에 등록한 구현이 들어옵니다.

```csharp
public class RobotManager : ManagerBase
{
    [SerializeField] private RobotInfoUI robotInfoUI;
    [Inject] private IRobotDataSource dataSource;   // Sample Binder면 RobotSampleSource

    public void OpenRobotInfo(string robotName)
    {
        if (dataSource == null || string.IsNullOrEmpty(robotName)) return;
        Request(robotInfoUI, token => dataSource.GetRobotAsync(robotName, token), robot => robotInfoUI.Initialize(this, robot));
    }
}
```

- `SceneInstaller`는 다른 스크립트의 Awake보다 먼저 실행돼, **Awake에서부터** 주입된 값을 쓸 수 있습니다. 비활성 오브젝트와 부모 클래스의 private 필드도 채웁니다.
- **씬을 넘어 유지되는 Service**(로그인 사용자, 현재 라인 등)는 `Assets/Resources/ProjectBinder.asset`(Scene Binder 에셋, 이름 고정)에 등록합니다. `ProjectInstaller`가 첫 씬 로드 전에 읽어 앱 전체 컨테이너를 만들고, 각 씬의 SceneInstaller는 자기 씬에 없는 타입을 여기서 찾습니다. 씬 오브젝트나 DontDestroyOnLoad는 필요 없습니다.
  - 주입은 SceneInstaller가 하므로, 프로젝트 Service만 쓰는 씬에도 SceneInstaller를 둡니다.
- 컨테이너는 그 씬에서만 씁니다. 씬이 내려가면 같이 정리되고(바인더가 만든 인스턴스는 `IDisposable`이면 Dispose), `DontDestroyOnLoad` 하지 않습니다. Additive 씬도 각자의 SceneInstaller를 씁니다.
- 실행 중에 만드는 프리팹은 `SceneInstaller.InstantiateAndInject(prefab, parent)`로 만들면 Awake 전에 주입됩니다. 이미 만든 오브젝트는 `SceneInstaller.Inject(gameObject)`.
- **UI(`UIBase`)에는 `[Inject]`를 쓰지 않습니다.** 쓰면 주입하지 않고 에러 로그를 남깁니다. UI에 필요한 값은 Manager가 받아 `Initialize`로 넘깁니다.
- 등록이 없는 필드는 경고 로그, 같은 인터페이스를 두 구현이 등록하면 먼저 등록한 것을 쓰고 경고합니다. 등록 로그를 보려면 `SceneContainer.LogEnabled = true`.

### UI 컴포넌트
메뉴 **GameObject > UI (Canvas) > Button Toggle / Round Image**로 만듭니다. Canvas가 없으면 같이 만듭니다.

**ButtonToggle**: 하나의 컴포넌트로 버튼과 토글을 모두 씁니다. 인스펙터 위쪽 툴바에서 모드를 고릅니다.

| 모드 | 이벤트 | 설명 |
|---|---|---|
| Button | `onClick` | 일반 버튼 |
| Toggle | `onValueChanged(bool)` | `isOn`, `group`(ToggleGroup)을 씁니다. 같은 그룹에서는 하나만 켜집니다. 그룹의 `Allow Switch Off`를 끄면 마지막 하나는 꺼지지 않습니다 |

```csharp
using UnityConv.UI;

weekTabButtonToggle.onValueChanged.AddListener(isOn => { if (isOn && Manager != null) Manager.RequestTab(TabType.Week); });
weekTabButtonToggle.SetIsOnWithoutNotify(true);              // 이벤트 없이 값만 변경 (그래픽은 갱신)
ButtonToggle selected = tabToggleGroup.GetFirstActiveButtonToggle();
```

- On/Off 모습은 `Off/On Color`와 `Off/On Sprite`로 정합니다. `On Sprite`가 비어 있으면 색만 바뀝니다.
- 컴포넌트를 추가할 때 현재 모습이 Off 상태로 저장됩니다.
- Toggle에서 Button으로 바꾸면 Off 모습으로 돌아가고, 그룹 처리에서 빠집니다.

**RoundImage**: 모서리 반경을 지정할 수 있는 Image입니다. 내부에서 [Unity UI Rounded Corners](https://github.com/kirevdokimov/Unity-UI-Rounded-Corners)(MIT, `Third Party Notices.md` 참고) 셰이더를 씁니다.
- 인스펙터 맨 위의 **Image / RawImage** 버튼으로 그릴 대상을 고릅니다.
  - **Image**: Sprite를 그립니다 (UGUI `Image`와 같은 기능, Image Type, Sprite Outline 포함).
  - **RawImage**: `Texture`의 `UV Rect` 영역을 그립니다 (UGUI `RawImage`와 같은 기능). RenderTexture, 웹캠, 다운로드한 이미지에 씁니다. Image Type, Sprite Outline은 쓰지 않습니다.
  - 코드에서는 `sourceType`, `texture`, `uvRect`로 바꿉니다. 기존 RoundImage는 Image로 유지됩니다.
- 셰이더를 `Shader.Find`로 불러옵니다. 빌드에서 둥근 모서리가 안 보이면 **Project Settings > Graphics > Always Included Shaders**에 `UI/RoundedCorners/RoundedCorners`를 추가하세요.

**UI 점검** (v2.14.0): 만든 UI의 깨짐을 찾습니다. 메뉴 **Tools > UnityConv > UI 점검 (구조) / UI 점검 (지금 화면)**, Claude는 `UnityConv.UI.EditorTools.UIAudit`를 Unity MCP로 부릅니다 (절차는 스킬 폴더의 `ui-verify.md`).
- `CheckStructure(folder)`: 레이아웃 그룹 아래 ContentSizeFitter(선택 시 칩 겹침의 원인), 폰트에 없는 `…`, 텍스트가 대상인 버튼 색 전환
- `CheckScreen(rootPath)`: 플레이 모드에서 텍스트 넘침, 폰트에 없는 글자, 아이콘과 겹침, 레이아웃 안 겹침, 크기 0
- `SweepToggles(rootPath)`: 토글을 하나씩 눌러 보며 그때만 생기는 깨짐
- `Click(path)`: EventSystem으로 실제 클릭, 다른 오브젝트가 클릭을 가로채면 알려 줌

### 샘플
**Package Manager > UnityConv > Samples**에서 필요한 샘플만 **Import**합니다.

| 샘플 | 파일 | 내용 |
|---|---|---|
| Network Sample | `APIConfig.asset` | 샘플 서버 목록(Dev / Release)과 API 목록. 쓰려면 `Resources` 폴더로 옮깁니다 |
| | `FileExtensionDecoder.cs` | 파일 확장자 판별 예시. 임포트하면 `APIService.ExtensionDetector`에 자동 등록됩니다 |
| UGUI Sample | `Sample Scene.unity` | 같은 그룹의 ButtonToggle 4개. 이벤트가 `ButtonToggleSampleLog`에 연결돼 있어 콘솔로 확인할 수 있습니다 |
| | `Round Image Demo.unity`, `Round Image.prefab`, `Button Toggle.prefab` | RoundImage, ButtonToggle 예시 |
| DI Sample | `DI Sample.unity` | SceneInstaller가 `RobotManager`에 `IRobotDataSource`를 주입. 플레이하면 샘플 데이터가 화면에 표시됩니다 |
| | `Sample Binder.asset`, `Api Binder.asset` | SceneInstaller의 바인더를 `Api Binder`로 바꾸면 서버 조회(`RobotApiSource`)로 바뀝니다. APIStore에 `robotDetail` 경로가 필요합니다 |

- 샘플 씬의 라이트는 URP 컴포넌트를 씁니다. URP가 아닌 프로젝트에서는 Missing Script 경고가 뜰 수 있습니다.
- UGUI Sample의 EventSystem은 **Input System**(`InputSystemUIInputModule`)을 씁니다.
  - Input System 패키지가 없거나 예전 Input만 쓰는 프로젝트에서는, 씬의 EventSystem에서 입력 모듈을 `StandaloneInputModule`로 바꾸세요.
  - 반대로 Input System만 쓰는 프로젝트에서 `StandaloneInputModule`을 쓰면 플레이 중 `InvalidOperationException`이 납니다.

---

## 주의

- **asmdef**: 패키지 어셈블리는 `UnityConv`(Bases, Network)와 `UnityConv.UI`(UI 컴포넌트)입니다. 기본 프로젝트 코드(Assembly-CSharp)는 자동으로 참조합니다. 프로젝트 코드가 자체 `.asmdef`를 쓰면 그 asmdef의 References에 직접 추가하세요.
- **이름 충돌**: 프로젝트에 이미 전역 네임스페이스의 `ManagerBase`, `UIBase`가 있어도 컴파일 에러는 나지 않습니다. 다만 섞어 쓰면 헷갈리니 화면 단위로 패키지 클래스로 옮기는 것을 권장합니다.
- **Unity-MCP 버전**: 설치 도구는 `#main` 브랜치(최신 릴리즈)로 설치합니다. 이미 설치된 프로젝트는 바꾸지 않으므로, 예전 고정 버전(`#v9.7.3` 등)이면 `manifest.json`의 주소 끝을 `#main`으로 바꿉니다. Unity는 git 패키지를 `packages-lock.json`에 기록한 커밋으로 유지하므로, 최신으로 올리려면 Package Manager에서 Unity-MCP를 **Update**하거나 `packages-lock.json`의 해당 항목을 지웁니다.
- **지원 버전**: Unity 6 (6000.0) 이상. 개발과 테스트는 Unity 6000.3에서 했습니다.

---

## 이 저장소 구조 (패키지 개발용)

```
Claude-Unity-CodingConventionPackage/
 ├ README.md
 └ UnityCodingConvention/                     개발, 테스트용 Unity 프로젝트
     └ Packages/com.jos.unityconv/            ← 배포되는 패키지
         ├ package.json
         ├ Third Party Notices.md
         ├ Runtime/   UnityConv.asmdef         Bases/, Network/
         │            DI/ (UnityConv.DI.asmdef) SceneInstaller, SceneBinder, [Inject]
         │            UI/ (UnityConv.UI.asmdef) ButtonToggle, RoundImage
         │            ThirdParty/UiRoundedCorners/
         ├ Editor/    UnityConv.Editor.asmdef  SkillInstaller.cs, PackageUpdater.cs
         │            UI/ (UnityConv.UI.Editor.asmdef) 인스펙터, 메뉴, Figma 가져오기, UI 점검(Audit/)
         │            ThirdParty/UiRoundedCorners/
         ├ Skill~/code-conv/SKILL.md          스킬 원본 (Unity가 임포트하지 않는 폴더)
         │          design-import.md, ui-verify.md  Figma 화면 만들기(여러 화면 절차 포함), UI 점검 절차
         │          legacy-cleanup.md, controller.md  기존 코드 정리, Controller 상세
         │          find-duplicates.py               본문이 같은 메서드 찾기 (4절 8단계 중복 점검)
         │ Skill~/code-conv-all/SKILL.md      여러 화면 순서대로 개발하는 스킬 원본
         └ Samples~/NetworkSample/, UGUISample/, DISample/  샘플 (Package Manager에서 Import)
```

### 릴리스 방법
1. `package.json`의 `version`을 올립니다.
2. Unity로 열어 새 파일의 `.meta`가 생겼는지 확인합니다. git URL로 설치된 패키지는 `.meta`가 없는 파일을 무시합니다.
   - 다른 프로젝트에서 가져온 파일은 `.meta`를 같이 복사하지 마세요. GUID가 원래 프로젝트와 겹치면, 설치한 쪽에서 `GUID ... conflicts with` 오류가 나고 그 파일이 무시됩니다.
3. 커밋하고 `vX.Y.Z` 태그를 붙여 푸시합니다. 업데이트 메뉴는 이 형식의 태그만 새 버전으로 인식합니다 (`package.json`의 version과 같게).

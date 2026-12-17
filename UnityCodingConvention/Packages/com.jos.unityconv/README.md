# UnityConv (`com.jos.unityconv`)

Manager / UI / Data / Service 구조의 공용 base 코드, Network, UI 컴포넌트와 Claude Code 스킬(`/code-conv`, `/code-conv-all`)을 함께 배포하는 패키지입니다.

- `UnityConv.Bases`: `ManagerBase`, `UIBase<TData>`, `PopupService`
- `UnityConv.Network`: `APIService`(static, `Resources/APIConfig`를 읽음), `APIStore`, `APIResponse<T>`
- `UnityConv.DI`: `SceneInstaller`, `SceneBinder`, `[Inject]` (씬 단위, Manager에 DataSource 주입)
- `UnityConv.UI`: `ButtonToggle`, `RoundImage`
- **Tools > UnityConv > UnityConv**: 패키지 기능을 한 창에서 씁니다. 업데이트 확인, Claude Code 스킬 상태와 다시 설치, Unity-MCP 설치와 로컬 서버 시작 / 세션 연결(Connect), 작업할 Notion 기획서 링크 입력과 Claude 작업 페이지 표시, Figma 가져오기. 창의 설정은 `UserSettings/UnityConvContext.json`에 요약돼 Claude가 스킬에서 읽습니다 (토큰 값은 제외).
- **Figma 가져오기** (UnityConv 창): 프로젝트 Figma 파일의 프레임 링크(또는 노드 ID)를 넣으면 현재 씬의 Canvas에 uGUI(RectTransform, Image / RoundImage, TextMeshPro)로 만듭니다. 벡터와 아이콘은 PNG Sprite로 저장합니다. Figma 개인 액세스 토큰(File content: Read)이 필요하고, 토큰은 이 PC의 EditorPrefs에만 저장됩니다. 파일 링크, 폰트 매핑 등 설정은 `ProjectSettings/UnityConvFigmaSettings.asset`에 저장돼 팀과 공유됩니다. 토큰 없이 Claude Code가 Figma 연결(Figma MCP)과 Unity MCP로 같은 규칙으로 가져올 수도 있습니다 (`/code-conv`, 스킬 폴더의 `design-import.md`).
- Unity를 열면 스킬이 개인 스킬 폴더(macOS `~/.claude/skills/`, Windows `%USERPROFILE%\.claude\skills\`)에 자동으로 설치됩니다. Claude Code를 어느 폴더에서 열어도 `/code-conv`(화면 하나 개발, 정리)와 `/code-conv-all`(기획서의 여러 화면 순서대로 개발)이 보입니다. Unity-MCP 설치 여부도 묻습니다.
- 업데이트는 **UnityConv 창의 업데이트 확인** (Package Manager의 Update 버튼은 git 패키지에서 새 버전을 받지 않음).

설치와 사용법: https://github.com/Jos5565/Claude-Unity-CodingConventionPackage
서드파티 라이선스: `Third Party Notices.md`

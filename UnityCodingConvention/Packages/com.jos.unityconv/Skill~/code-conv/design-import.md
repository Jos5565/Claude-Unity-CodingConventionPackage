# 기획서(Notion) → Figma → Unity 화면 만들기

code-conv 4절 "신규 기능 개발"에서 Notion 기획서와 Figma 디자인으로 새 화면(팝업, 위젯)을 만들 때의 절차. 토큰 없이 Claude의 Notion / Figma 연결과 Unity MCP로 진행한다. 기획서가 Notion이 아니거나(문서 파일, 이슈) 디자인이 Figma가 아니면(이미지) 1~3절은 읽는 방법만 바꾸고 4절부터 그대로 따른다. 색, 글꼴, 문구, 화면 ID 형식은 프로젝트 기획서와 디자인 값을 쓰고, 이 문서의 값은 예시로만 본다.

## 0. 여러 화면을 한꺼번에 만들 때

화면 하나면 1절부터 한다. 화면 여러 개를 나눠 만들면(세션을 나누거나 에이전트 여러 개가 동시에 작업) 각 작업이 자기 화면만 보므로 공통 코드가 화면마다 복사된다. 아래 순서로 공통 기반을 먼저 만든 뒤 나눈다.

1. **목록과 이동 관계**: 대상 화면 목록, 화면끼리 여는 관계(어느 버튼이 무엇을 여는지), 화면마다 받는 조건(고른 항목, 기간)을 표로 만든다.
2. **공통 기반 정하기** (표에서 둘 이상 화면이 쓰는 것)
   - 공통 선택 상태 → Service (`IXxxContextService`, 다른 씬에서도 쓰면 ProjectBinder). 각 Manager는 `[Inject]`로 받아 읽고, `OpenXxx` 인자로 넘기지 않는다.
   - 기준 정보(여러 화면이 쓰는 목록의 ID와 이름) → 샘플 JSON 하나를 기준으로 정하고 다른 샘플은 같은 ID와 이름을 쓴다. 서버가 이름을 주지 않는 화면이 있으면 조회 Service.
   - 샘플 읽기 → 패키지 `SampleDataService`를 Sample Binder에 등록.
   - 값 없음, 날짜, 상태 코드 변환, 같은 지표 계산 → 프로젝트 공용 static 유틸 (SKILL.md 3절 공용 유틸).
   - 여러 화면에 반복되는 작은 표시(상태 태그, 필터 칩, 막대) → 공용 View 컴포넌트와 프리팹을 먼저 만든다. 화면마다 만들면 나중에 합칠 때 프리팹을 모두 다시 연결해야 한다.
   - 기준 정보 샘플 조회(ID로 이름 찾기) → Sample Binder 전용 Service (SKILL.md 2절 DataSource).
   - 화면 사이 이동 → 여는 쪽 데이터 Manager가 대상 Manager를 `[Inject]`로 받아 `OpenXxx`를 직접 부른다 (SKILL.md 2절). 화면 Manager에 화면별 전달 메서드를 만들지 않으므로 화면 작업이 공용 파일을 고치지 않는다. 화면 Manager에는 초기화, 단계 전환, 전체 닫기, 아직 없는 화면으로 가는 이동(`Pending` partial)만 둔다.
   - 대상 Manager 등록 → 각 화면 작업은 SceneInstaller `m_SceneObjects`에 넣을 Manager를 보고에 적고, 합칠 때 한 번에 등록한다 (같은 씬을 동시에 저장하지 않게).
3. **공통 기반을 먼저 만들고** 컴파일, 바인더 등록까지 끝낸 뒤 프로젝트 CLAUDE.md `code-conv 프로젝트 설정`에 적는다 (나눈 작업이 읽을 수 있게).
4. **화면별 작업**: 각 작업에 공통 기반 목록을 넘기고 "새 Service, 공용 유틸을 만들지 말고 필요하면 보고에 후보로 적는다"를 지시한다. 각 작업은 1~5절을 따른다.
5. **합친 뒤 점검**: SKILL.md 4절 8단계의 DI, 중복 점검과 `ui-verify.md`를 전체 화면에 한 번 더 돌린다. 작업들이 보고한 Service 후보를 모아 정리한다.

## 1. 기획서 읽기 (Notion)

- `UserSettings/UnityConvContext.json`의 `notion.url`(사용자가 UnityConv 창에 넣은 링크)이나 요청의 링크로 `notion-fetch`. 연결이 안 되면 사용자에게 `/mcp`로 claude.ai Notion 로그인을 안내한다. 링크의 워크스페이스(예: `app.notion.com/p/<워크스페이스>/...`)와 연결된 워크스페이스가 다르면 페이지를 찾지 못하므로 다시 로그인할 때 워크스페이스를 고르게 한다.
- 기획서가 길면(수십만 자) 결과가 파일로 저장된다. `jq -r '.text'`로 꺼낸 뒤 화면 ID나 화면 이름으로 grep해 **그 화면 절만** 읽는다. 전체를 읽지 않는다.
- 읽은 뒤 `UserSettings/UnityConvClaudeWork.json`을 실제 페이지 이름과 `"source": "claude"`로 쓴다 (아래 기획 확인 파일).
- 화면 절에서 정리할 것: 요소 번호별 이름, DB명(가정 포함), 표시 규칙(값 없음, 소수, 강조), 닫기 / 이동 동작, 미정 사항.
- 기획서에 Figma 노드 ID(`123:456`)가 적혀 있으면 그것이 디자인 기준이다. Figma 레이어 이름은 틀릴 수 있으니(복사한 프레임의 옛 이름) 이름보다 노드 ID를 믿고 스크린샷으로 확인한다. 노드 ID가 없으면 `get_metadata`로 화면 이름이 맞는 프레임을 찾아 스크린샷으로 확인하고, 고른 노드를 보고에 적는다.
- **기획서와 Figma가 다르면** 값과 동작(표시 규칙, 값 없음, 문구 조건, 이동)은 기획서를, 모양(색, 크기, 배치)은 Figma를 따른다. 둘 다 없는 상태(디자인이 없는 상태 색 등)나 서버 코드 값은 임시로 정하고, 다른 점과 고른 쪽을 보고의 "결정 필요"에 적는다.

### 기획 확인 파일 (UserSettings)

UnityConv 창의 설정(Figma 파일 링크, 토큰 저장 여부, 스프라이트 폴더, 폰트 매핑, Notion 기획서, Unity-MCP 방식)은 `<Unity 프로젝트>/UserSettings/UnityConvContext.json` 하나에 요약돼 있으니 먼저 읽는다 (창이 자동으로 쓰는 읽기 전용 파일, 고치지 않는다). Notion 기획서를 기준으로 작업하면 분석을 시작할 때 `<Unity 프로젝트>/UserSettings/UnityConvClaudeWork.json`에 `{"title": "<Notion 페이지 이름>", "url": "<페이지 링크>", "updatedAt": "<ISO 8601 시간>", "source": "claude"}`을 쓴다 (UnityConv 창의 Notion 섹션에 표시, 사람마다 다른 값이라 git에 올리지 않음). 사용자가 UnityConv 창에서 링크를 넣으면 같은 파일에 `"source": "user"`(이름은 링크에서 추정)로 기록되므로, 링크 없이 "기획서 기준으로" 작업을 요청받으면 이 파일의 `url`을 읽는다. 페이지를 읽은 뒤 실제 이름과 `"source": "claude"`로 덮어쓴다. 다른 페이지로 넘어가면 갱신하고, 작업을 마쳐도 지우지 않는다.

## 2. 디자인 확인 (Figma MCP)

1. `create_session`(fileKey) 후 `get_metadata`(프레임 노드)로 구조만 본다. 화면 프레임은 보통 배경, Dim(반투명 막), 팝업으로 나뉜다. 가져올 대상은 **팝업 노드**다.
2. `get_screenshot`(팝업 노드) 한 장으로 기획서 화면과 같은지 확인한다.
3. **변형 프레임**(오류, 빈 상태, 정보 펼침)은 기본 팝업만 통째로 가져오고, 변형은 달라지는 부분 노드만 따로 가져와 같은 팝업 안에 넣는다. 같은 자리를 바꿔 쓰는 부분은 `ListGroup` / `InfoGroup`처럼 묶어 SetActive로 바꾼다. 색과 문구만 다른 변형은 가져오지 않고 UI 인스펙터 값으로 둔다.

## 3. 씬에 가져오기 (토큰 없음)

작업 폴더: `<Unity 프로젝트>/Temp/UnityConvFigma/<노드 ID의 : → ->` (Unity를 닫으면 지워짐).

이미 만든 화면과 치수, 색, 아이콘이 거의 같으면 새로 가져오지 않고 그 프리팹을 복사해 다른 부분만 바꾼다 (맞춰 둔 색과 구조를 그대로 씀).

1. **직렬화**: 스킬 폴더의 `figma-serializer.js`를 읽어 `ROOT_ID`만 바꿔 `use_figma`로 실행한다 (읽기 전용, skillNames는 figma-use 규칙대로).
   - 응답 제한이 64KB라 압축 형식(`uc1`)이다. 반복 형제(같은 이름, 크기, 칠, 구조가 3개 이상)는 첫 번째만 남는다 (`x` = 원래 개수). 값마다 크기가 다른 막대, 이름이 다른 행(`Row / 1`, `Row / 2`)은 합쳐지지 않는다.
   - `parts`가 1이면 `data`를 받는다. 2 이상이면 `PART`를 0부터 바꿔 받은 `text`를 이어 붙인다.
2. **저장**: `python3 -I <스킬 폴더>/save-figma-result.py <노드 ID> <작업 폴더>`. 세션 기록에서 결과를 찾아 `node.json`으로 저장한다 (결과를 다시 타이핑하지 않음). 못 찾으면 `data`를 직접 `node.json`으로 저장한다.
3. **필요 이미지 확인**: Unity MCP `execute_code`로 `return UnityConv.UI.EditorTools.FigmaClaudeImport.Prepare("<작업 폴더>");` → 렌더가 필요한 노드와 저장 경로(`[필요]`)가 나온다.
4. **이미지 받기**
   - 일반 노드 ID(`123:456`): `download_assets`(nodeId) → `export` 주소를 curl로 그 경로에 저장.
   - 인스턴스 하위 ID(`I123:4;5:6`, download_assets가 받지 않음): `figma-export.js`의 `IDS`에 넣어 `use_figma` → 각 `png`를 `base64 -d`로 `renders/<file>`에 저장. 아이콘, 선처럼 작은 것만 (합계 40KB).
   - 이미지 칠(`fills`)은 `download_assets`의 `rawImages`(imageHash)를 `fills/<imageRef>.png`로.
   - 다시 `Prepare`로 모두 `[있음]`인지 확인한다.
5. **생성**: `return UnityConv.UI.EditorTools.FigmaClaudeImport.Import("<작업 폴더>", "Canvas");` → 노드 수, 새 Sprite 수, 경고(그림자 등)가 나온다. 다시 가져올 때는 이전 결과 오브젝트를 지우고 실행한다.
6. **확인 스크린샷 한 장**: Screen Space - Overlay Canvas는 카메라 캡처에 안 나온다. Canvas를 잠깐 `ScreenSpaceCamera`(worldCamera = Camera.main)로 바꿔 `manage_camera screenshot`(camera 지정) 후 되돌린다. 플레이 모드면 그대로 찍힌다.

## 4. code-conv 구조로 바꾸기

가져온 오브젝트는 Figma 레이어 이름 그대로다 (`/`는 `-`로 바뀜). 아래 순서로 바꾼다. 한 번의 `execute_code`로 하면 실수가 적다.

- **팝업 루트**: Canvas 아래 전체 화면(stretch) `XxxPopupUI` 오브젝트를 만들고 `UIBase` 스크립트를 붙인다. 자식은 `ModalDim`(Image, 색과 불투명도는 디자인의 Dim 값, stretch, 클릭 막음) → `PopupPanel`(가져온 팝업 프레임, 위치 유지) 순. 루트는 비활성으로 둔다 (Initialize가 연다).
- **이름**: 연결하는 오브젝트는 필드 이름의 PascalCase (`TitleText`, `CloseButton`, `MonthBarGroup`, `TargetLineRect`). 연결하지 않는 컨테이너는 그대로 둬도 된다.
- **버튼**: 버튼 역할 프레임에 `ButtonToggle`을 붙이고 `targetGraphic`을 그 배경으로.
- **반투명 색** (Linear 색 공간 프로젝트): 어두운 바탕 위 반투명 색은 Figma보다 밝게 나온다. 바탕이 불투명하고 고정이면 sRGB로 섞은 결과를 불투명 색으로 넣는다. `ButtonToggle`이면 Off / On Color도 같이 바꾼다. 뒤 화면이 비쳐야 하는 것(Dim, 반투명 패널)은 바꾸지 않고 차이를 보고에 적는다.
- **테두리**
  - 변마다 두께가 다른 둥근 테두리(왼쪽만 굵은 카드 등)는 선 이미지 4개가 아니라 테두리 색 판 위에 안쪽 판을 겹쳐 만든다.
  - 투명 테두리(불투명도 0)는 두께를 0으로 한다. 남기면 바탕이 그 두께만큼 작아진다.
- **반복 요소(막대, 표 행)**: 하나를 남겨 설정한 뒤 `PrefabUtility.SaveAsPrefabAsset`으로 프리팹을 만들고 씬의 반복본은 지운다. 컨테이너에는 LayoutGroup을 붙인다.
  - 가로 막대 묶음: `HorizontalLayoutGroup`(childControl / ForceExpand 모두 false, spacing = (폭 − 개수 × 막대 폭) / (개수 − 1)).
  - 표: 행 컨테이너 `VerticalLayoutGroup`(childControlWidth, ForceExpandWidth true, 높이는 false), 행 `HorizontalLayoutGroup`(모두 false, 칸 폭 유지).
  - 표의 머리글과 행 칸 폭이 Figma에서 다르면 머리글 폭에 맞춘다. 행이 늘 수 있으면 컨테이너를 ScrollRect(`Viewport`에 RectMask2D, 행 묶음에 ContentSizeFitter) 안에 둔다.
  - 내용에 따라 폭이 바뀌는 묶음(필터 칩, 태그, 텍스트 버튼 줄): 부모 `HorizontalLayoutGroup`의 `childControlWidth`를 켜고, 자식에는 ContentSizeFitter를 두지 않는다 (부모가 다시 재지 않아 선택 시 겹침, `ui-verify.md` 보정 규칙).
  - 겹쳐 놓는 요소(목표선 등)는 `LayoutElement.ignoreLayout = true`.
  - 열 개수가 데이터로 정해지는 표(연도, 월)는 행 안의 칸을 첫 칸 복제로 맞춘다 (행 View가 칸 템플릿을 들고 있음). 굵은 합계 행처럼 모양이 다른 행은 프리팹을 따로 둔다.
- **막대 높이**: 막대와 값 텍스트를 아래 기준 앵커(anchor / pivot y = 0)로 바꿔 높이만 바꾸면 값이 따라 올라가게 한다. 높이 = 값 × (디자인 막대 높이 / 디자인 값) (예: 디자인에서 값 80의 막대가 120이면 1.5).
- **작은 반복 View**(막대, 행)는 `UIBase`가 아닌 MonoBehaviour로 만들고 팝업 UI가 `SetBar` / `SetRow`로 그린다 (Manager를 모름).
- **생성한 항목은 재사용한다**: SetData마다 `Destroy` 후 `Instantiate`하지 않는다. `Destroy`는 프레임 끝에 실행돼, 열린 팝업을 다시 Initialize하면 이전 행이 남아 겹친다. 종류별 목록을 두고 모자라면 만들고 남으면 비활성화한다.
- **값 없음**: JsonUtility는 숫자 null을 못 읽는다. 서버 규약이 없으면 프로젝트 공용 유틸의 값 없음 상수(`NoValue = -1`)와 `GetHasValue()`를 쓰고 (Data마다 선언하지 않음, 유틸이 없으면 SKILL.md 3절대로 하나 만듦), UI가 인스펙터 문구(`emptyText = "—"`)로 표시한다. 서버 규약이 정해지면 그것을 따른다.
- **문구**: 기획서의 String_key 예시 문구는 UI 인스펙터 string 기본값으로 둔다 (`titleFormat = "작업 현황 ({0})"`).

## 5. 연결, 검증

- Manager, SceneInstaller, Sample / Api 바인더는 2절 규칙대로 만든다. 카드(진입점)가 아직 없으면 Manager의 `OpenXxx(id)`를 플레이 모드에서 `execute_code`로 불러 확인한다.
- 플레이 모드 확인 항목: 열기(`IsShown`, 생성 개수), 닫기 버튼, 연타(같은 요청 두 번), 응답 전 취소(`CancelRequests`), 열린 상태에서 다시 열기(행 개수 유지), 콘솔 에러 / `[DI]` 경고 0, 종료 후 씬 dirty 아님.
- 응답이 오기 전에 화면 공통 선택(구역, 탭)을 바꿔 본다. 이전 조건의 팝업이 늦게 열리면 안 된다 (Manager가 그 이벤트에서 `CancelRequests`).
- 텍스트 넘침, 겹침, 누를 때 깨짐, 버튼 동작은 `ui-verify.md`로 점검하고 보정한다 (결과 보고 전에).
- Unity가 백그라운드면 플레이 모드 프레임이 거의 진행되지 않는다. 샘플 지연(Task.Delay) 뒤 결과는 다음 호출에서 다시 확인한다.

## execute_code 주의

- 기본 컴파일러가 CodeDom(C# 6)이다. 로컬 함수 대신 `System.Func` / `System.Action` 람다, `Object`는 `UnityEngine.Object`로 쓴다 (`object`와 모호).
- 패키지의 internal 타입은 보이지 않는다. 가져오기는 public인 `FigmaClaudeImport`만 쓴다.

## 부록: UnityConv 창의 Figma 가져오기 (토큰)

메뉴 Tools > UnityConv > UnityConv 창의 Figma 가져오기. 프로젝트 Figma 파일 링크는 `ProjectSettings/UnityConvFigmaSettings.asset`(팀 공유), 개인 토큰은 EditorPrefs. 프레임 링크나 노드 ID(`10803-117670`)로 선택한 Canvas 하위 오브젝트 아래(없으면 씬의 `Canvas`)에 만든다.
  - 프레임 → RectTransform(제약 → 앵커), 칠, 모서리, 테두리 → `Image` / `RoundImage`, 텍스트 → TMP(폰트 매핑), 벡터, 아이콘 → PNG Sprite(설정의 Sprite 폴더, 해시로 재사용). 그림자, 블러, 회전은 가져오지 않는다.
  - 가져온 오브젝트는 Figma 레이어 이름 그대로다. XXXUI에 연결할 때 5절 규칙으로 이름을 바꾸고, 버튼 역할 프레임은 `ButtonToggle`로 바꾼다. 반복 행(표, 막대)은 하나만 남겨 프리팹으로 만들고 SetData에서 생성한다.
  - 사용자가 Figma 링크로 새 UI를 요청하면 이 도구로 가져왔는지 먼저 확인한다. 가져오지 않았으면 **토큰 없이 Claude가 직접 가져온다**: Figma MCP로 노드를 직렬화(`figma-serializer.js`)해 폴더에 두고 Unity MCP로 `FigmaClaudeImport.Prepare` / `Import`를 부른다. 절차와 가져온 뒤 code-conv 구조로 바꾸는 규칙(팝업 루트와 ModalDim, 반복 요소 프리팹과 LayoutGroup, 막대 앵커)은 스킬 폴더의 `design-import.md`를 따른다.

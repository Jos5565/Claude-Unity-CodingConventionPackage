# 기획서(Notion) → Figma → Unity 화면 만들기

code-conv 4절 "신규 기능 개발"에서 Notion 기획서와 Figma 디자인으로 새 화면(팝업, 위젯)을 만들 때의 절차. 토큰 없이 Claude의 Notion / Figma 연결과 Unity MCP로 진행한다.

## 1. 기획서 읽기 (Notion)

- `UserSettings/UnityConvContext.json`의 `notion.url`(사용자가 UnityConv 창에 넣은 링크)이나 요청의 링크로 `notion-fetch`. 연결이 안 되면 사용자에게 `/mcp`로 claude.ai Notion 로그인을 안내한다. 링크의 워크스페이스(예: `app.notion.com/p/<워크스페이스>/...`)와 연결된 워크스페이스가 다르면 페이지를 찾지 못하므로 다시 로그인할 때 워크스페이스를 고르게 한다.
- 기획서는 수십만 자라 결과가 파일로 저장된다. `jq -r '.text'`로 꺼낸 뒤 화면 ID(예: `ORDER-DETAIL`)로 grep해 **그 화면 절만** 읽는다. 전체를 읽지 않는다.
- 읽은 뒤 `UserSettings/UnityConvClaudeWork.json`을 실제 페이지 이름과 `"source": "claude"`로 쓴다 (4절 0단계).
- 화면 절에서 정리할 것: 요소 번호별 이름, DB명(가정 포함), 표시 규칙(값 없음, 소수, 강조), 닫기 / 이동 동작, 미정 사항.
- 기획서의 `LIVE 123:456` 같은 노드 ID가 디자인 기준이다. Figma 레이어 이름은 틀릴 수 있으니(다른 화면 이름이 붙은 경우가 있음) 이름보다 기획서의 노드 ID를 믿고 스크린샷으로 확인한다.

## 2. 디자인 확인 (Figma MCP)

1. `create_session`(fileKey) 후 `get_metadata`(프레임 노드)로 구조만 본다. 화면 프레임은 보통 배경(`Screen Base`), `Modal Dim`, 팝업 인스턴스로 나뉜다. 가져올 대상은 **팝업 노드**다.
2. `get_screenshot`(팝업 노드) 한 장으로 기획서 화면과 같은지 확인한다.

## 3. 씬에 가져오기 (토큰 없음)

작업 폴더: `<Unity 프로젝트>/Temp/UnityConvFigma/<노드 ID의 : → ->` (Unity를 닫으면 지워짐).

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

- **팝업 루트**: Canvas 아래 전체 화면(stretch) `XxxPopupUI` 오브젝트를 만들고 `UIBase` 스크립트를 붙인다. 자식은 `ModalDim`(Image #050814, 불투명도 64%, stretch, 클릭 막음) → `PopupPanel`(가져온 팝업 프레임, 위치 유지) 순. 루트는 비활성으로 둔다 (Initialize가 연다).
- **이름**: 연결하는 오브젝트는 필드 이름의 PascalCase (`TitleText`, `CloseButton`, `MonthBarGroup`, `TargetLineRect`). 연결하지 않는 컨테이너는 그대로 둬도 된다.
- **버튼**: 버튼 역할 프레임에 `ButtonToggle`을 붙이고 `targetGraphic`을 그 배경으로.
- **반복 요소(막대, 표 행)**: 하나를 남겨 설정한 뒤 `PrefabUtility.SaveAsPrefabAsset`으로 프리팹을 만들고 씬의 반복본은 지운다. 컨테이너에는 LayoutGroup을 붙인다.
  - 가로 막대 묶음: `HorizontalLayoutGroup`(childControl / ForceExpand 모두 false, spacing = (폭 − 개수 × 막대 폭) / (개수 − 1)).
  - 표: 행 컨테이너 `VerticalLayoutGroup`(childControlWidth, ForceExpandWidth true, 높이는 false), 행 `HorizontalLayoutGroup`(모두 false, 칸 폭 유지).
  - 내용에 따라 폭이 바뀌는 묶음(필터 칩, 태그, 텍스트 버튼 줄): 부모 `HorizontalLayoutGroup`의 `childControlWidth`를 켜고, 자식에는 ContentSizeFitter를 두지 않는다 (부모가 다시 재지 않아 선택 시 겹침, `ui-verify.md` 보정 규칙).
  - 겹쳐 놓는 요소(목표선 등)는 `LayoutElement.ignoreLayout = true`.
  - 열 개수가 데이터로 정해지는 표(연도, 월)는 행 안의 칸을 첫 칸 복제로 맞춘다 (행 View가 칸 템플릿을 들고 있음). 굵은 합계 행처럼 모양이 다른 행은 프리팹을 따로 둔다.
- **막대 높이**: 막대와 값 텍스트를 아래 기준 앵커(anchor / pivot y = 0)로 바꿔 높이만 바꾸면 값이 따라 올라가게 한다. 높이 = 값 × (디자인 막대 높이 / 디자인 값) (예: 134.3 / 85 = 1.58).
- **작은 반복 View**(막대, 행)는 `UIBase`가 아닌 MonoBehaviour로 만들고 팝업 UI가 `SetBar` / `SetRow`로 그린다 (Manager를 모름).
- **생성한 항목은 재사용한다**: SetData마다 `Destroy` 후 `Instantiate`하지 않는다. `Destroy`는 프레임 끝에 실행돼, 열린 팝업을 다시 Initialize하면 이전 행이 남아 겹친다. 종류별 목록을 두고 모자라면 만들고 남으면 비활성화한다.
- **값 없음**: JsonUtility는 숫자 null을 못 읽는다. 서버 규약이 없으면 Data에 `NoValue = -1`과 `GetHasValue()`를 두고, UI가 인스펙터 문구(`emptyText = "—"`)로 표시한다. 서버 규약이 정해지면 그것을 따른다.
- **문구**: 기획서의 String_key 예시 문구는 UI 인스펙터 string 기본값으로 둔다 (`titleFormat = "유효가동율 · {0}"`).

## 5. 연결, 검증

- Manager, SceneInstaller, Sample / Api 바인더는 2절 규칙대로 만든다. 카드(진입점)가 아직 없으면 Manager의 `OpenXxx(id)`를 플레이 모드에서 `execute_code`로 불러 확인한다.
- 플레이 모드 확인 항목: 열기(`IsShown`, 생성 개수), 닫기 버튼, 연타(같은 요청 두 번), 응답 전 취소(`CancelRequests`), 열린 상태에서 다시 열기(행 개수 유지), 콘솔 에러 / `[DI]` 경고 0, 종료 후 씬 dirty 아님.
- 텍스트 넘침, 겹침, 누를 때 깨짐, 버튼 동작은 `ui-verify.md`로 점검하고 보정한다 (결과 보고 전에).
- Unity가 백그라운드면 플레이 모드 프레임이 거의 진행되지 않는다. 샘플 지연(Task.Delay) 뒤 결과는 다음 호출에서 다시 확인한다.

## execute_code 주의

- 기본 컴파일러가 CodeDom(C# 6)이다. 로컬 함수 대신 `System.Func` / `System.Action` 람다, `Object`는 `UnityEngine.Object`로 쓴다 (`object`와 모호).
- 패키지의 internal 타입은 보이지 않는다. 가져오기는 public인 `FigmaClaudeImport`만 쓴다.

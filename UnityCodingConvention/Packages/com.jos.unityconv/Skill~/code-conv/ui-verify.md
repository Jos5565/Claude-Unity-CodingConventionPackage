# 만든 UI 점검과 보정

Figma에서 가져와 code-conv 구조로 바꾼 화면은 데이터가 들어가거나 버튼을 누를 때 깨지기 쉽다 (텍스트가 칸을 넘침, 칩이 넓어지며 옆과 겹침, 클릭이 다른 오브젝트에 막힘). 화면을 만든 뒤, 결과 보고 전에 이 순서로 점검하고 보정한다. 콘솔 로그와 활성 상태만으로는 이런 깨짐이 보이지 않는다.

도구는 패키지 `UnityConv.UI.EditorTools.UIAudit` (메뉴 Tools > UnityConv > UI 점검). `execute_code`로 부르고 결과 문자열(`문제 N건` + 한 줄에 하나)을 읽는다. 경로는 하이어라키 경로 (`Canvas/PopupGroup/XxxPopupUI`).

## 1. 구조 점검 (편집 모드, 원인 찾기)

```csharp
return UnityConv.UI.EditorTools.UIAudit.CheckStructure("Assets/<프로젝트 폴더>");
```

데이터 없이 원인이 되는 구조를 찾는다. 0건이 될 때까지 아래 보정 규칙으로 고친다.
- 레이아웃 그룹 아래 ContentSizeFitter (내용이 바뀌어도 부모가 크기를 다시 재지 않아 겹침)
- Ellipsis인데 폰트에 `…` 없음
- 버튼 색 전환 대상이 텍스트 (코드에서 바꾼 글자 색을 덮음)

## 2. 화면 점검 (플레이 모드, 데이터가 채워진 뒤)

```csharp
Application.runInBackground = true;   // 백그라운드에서도 프레임 진행
return UnityConv.UI.EditorTools.UIAudit.CheckScreen(null);   // 모든 Canvas, 또는 화면 루트 경로
```

- 화면의 모든 상태를 연다: 위젯은 시작 상태, 팝업은 그 데이터 Manager의 `OpenXxx`로 모두 연다 (가려져도 화면에 남는 팝업이면 한 번에 열어 한 번에 점검). 빈 상태(데이터 없음, 값 없음)도 샘플로 연다.
- 샘플 응답은 비동기라 여는 호출과 점검 호출을 나누고 사이에 기다린다.
- `manage_editor play` 직후 첫 `execute_code`는 플레이 전환 중이라 실패할 수 있다. 실패하면 여는 호출부터 다시 한다.
- 점검 전에 그 UI의 `IsShown`이 true인지 본다. 열리지 않은 팝업도 `CheckScreen`은 결과를 내는데, 배치가 계산되지 않아 없는 겹침이 나오고 글자도 프리팹의 예시 문구다.
- 찾는 것: 가로 / 세로 넘침, 폰트에 없는 글자, 글자가 부모 밖으로 나감, 작은 아이콘과 글자 겹침, 레이아웃 그룹 안 형제 겹침, 크기 0이 된 그래픽.
- 자동 크기(`enableAutoSizing`) 텍스트는 줄이기 전 크기로 재서 실제로는 맞아도 「가로 넘침」으로 나올 수 있다. `isTextTruncated`와 실제 `fontSize`, 캡처로 확인하고, 잘리지 않았으면 이유를 보고에 적는다.

## 3. 누를 때 깨짐 (플레이 모드)

```csharp
return UnityConv.UI.EditorTools.UIAudit.SweepToggles("Canvas/PopupGroup/XxxPopupUI");
```

- 토글(필터 칩, 탭, 기간 토글, 접기)을 하나씩 바꿔 보고 새로 생긴 문제만 보고한 뒤 원래대로 돌린다. 칩 선택 시 체크 아이콘이 붙어 넓어지는 겹침이 여기서 잡힌다.
- 토글이 데이터를 다시 요청하면 결과는 다음 프레임에 오므로, 그 토글은 직접 바꾸고 기다린 뒤 2절 `CheckScreen`을 다시 부른다.

## 4. 버튼 동작 (플레이 모드)

`onClick.Invoke()`는 클릭이 막히는 문제를 못 찾는다. 실제 클릭으로 확인한다.

```csharp
return UnityConv.UI.EditorTools.UIAudit.Click("Canvas/MainPanel/.../DetailButton");   // "클릭: ..." 또는 "가로챔: ..."
```

1. 기획서 화면 절과 Figma 프로토타입 연결(`get_interaction_context`)에서 **버튼 → 기대 결과** 표를 만든다 (열리는 팝업, 바뀌는 단계, 토글 모양, 닫힘 범위).
2. 표의 버튼마다 `Click` → 기다림 → 결과 확인 (어떤 UI가 `IsShown`인지, 패널 활성, 토글 `isOn`, 선택 표시 색).
   - 방금 켠 UI는 같은 호출에서 누르면 뒤 오브젝트가 가로챈 것으로 나온다. 여는 호출, 누르는 호출, 확인하는 호출을 나눈다. 샘플 지연이 있으면 누른 뒤 1초쯤 기다렸다가 확인한다.
   - 같은 이름의 행이 여럿이면 `Click`은 첫 행만 누른다. 플레이 중에 행 이름을 다르게 바꾼 뒤 원하는 행을 누른다.
   - `ScrollRect.onValueChanged`는 LateUpdate에서 온다. 스크롤 결과는 다음 호출에서 확인한다.
3. "가로챔"이면 가로챈 오브젝트의 `raycastTarget`을 끄거나(장식 이미지, 텍스트) 순서를 바꾼다.
4. 표와 결과를 결과 보고에 넣는다. 기획서와 Figma가 다르면 어느 쪽을 따랐는지 적는다.

## 5. 눈으로 확인 (화면마다 한 장)

자동 점검은 정렬, 색, 글자 크기 차이를 못 본다. 화면(팝업)마다 Unity 캡처(`manage_camera screenshot`, `Temp/Screens`)와 같은 노드의 Figma `get_screenshot`을 나란히 보고 다른 곳을 목록으로 적는다. 선택된 토글이 있는 상태로 한 장 찍는다.

- 1px 테두리처럼 얇은 선은 축소된 캡처에서 색이 달라 보인다. 다르다고 판단하기 전에 그 부분을 잘라 확대하거나 컴포넌트 색 값을 읽는다.
- 1px 선이 번져 보이면 패널 가장자리가 0.5px에 걸린 것이다 (가운데 기준 배치에서 높이가 홀수). 위쪽과 왼쪽 끝이 정수 픽셀에 오게 크기나 위치를 맞춘다.
- 플레이 후 씬이 dirty면 바로 저장하지 않고, 저장 전 파일을 복사해 두고 저장한 뒤 비교한다. `RoundImage`가 만든 머티리얼 블록(`!u!21`)은 저장할 때마다 순서와 ID가 바뀔 수 있으니 빼고 본다.

## 보정 규칙 (원인 → 고치는 법)

- **레이아웃 그룹 안 크기**: 내용에 따라 크기가 바뀌는 자식(칩, 태그, 텍스트 버튼)은 부모 LayoutGroup의 `childControlWidth`(세로 그룹이면 Height)를 켜고 `childForceExpand`는 끈다. 자식의 ContentSizeFitter는 지운다. 자식 안도 LayoutGroup(패딩, 간격) + 내용이 크기를 정한다. 고정 크기 형제(아이콘)는 `LayoutElement` preferred 크기를 준다. ContentSizeFitter는 레이아웃 그룹 밖 루트(묶음 전체)에만 둔다.
- **켜고 끄는 자식**(선택 체크 아이콘): 위 구조면 SetActive만으로 다음 프레임에 다시 배치된다. 아이콘에는 `LayoutElement`(폭, 높이)를 준다.
- **LayoutGroup과 `LayoutElement`가 같은 오브젝트에 있는데 높이가 정한 값보다 작게 나옴**: 그 LayoutGroup의 `childControlHeight`를 켠다 (꺼져 있으면 자식 높이까지만 커짐).
- **Figma HUG 텍스트**: Figma 폭 그대로 들어와 Unity 글꼴 폭이 조금만 달라도 넘친다. 고정 문구는 pivot x를 정렬 쪽(왼쪽 정렬이면 0)으로 바꾸고 왼쪽 끝을 유지한 채 폭을 `GetPreferredValues` + 2로 맞춘다. 값이 바뀌는 텍스트는 레이아웃 그룹 자식으로 두고 그룹이 크기를 정하게 한다.
- **고정 폭 칸의 값**: `NoWrap` + `Truncate` (폰트에 `…`가 없으면 Ellipsis 금지, 1절 `CheckStructure`가 찾음). 잘림이 정보 손실이면 칸 폭이나 표시 규칙(줄인 이름)을 기획에 확인한다.
- **한글 줄바꿈**: TMP는 한글을 글자 단위로 끊는다. 두 줄 라벨은 데이터에 줄바꿈을 받거나 칸 폭을 늘린다. 자동 줄바꿈에 맡기지 않는다.
- **버튼 색 전환**: 텍스트 버튼은 `transition = None`으로 두거나, 투명 Image를 가진 부모를 버튼으로 만들고 그 Image를 `targetGraphic`으로 둔다. 텍스트를 대상으로 두면 코드에서 바꾼 선택 색을 덮는다.
- **높이가 바뀌는 카드(접기)**: 가져오기 기본 앵커가 왼쪽 아래라 높이를 줄이면 자식이 아래로 붙는다. 자식을 왼쪽 위 앵커로 바꾼다 (위치는 `GetWorldCorners`로 유지).
- **막대, 알약**: `RoundImage` 모서리(`m_Round`)는 높이의 절반, 테두리 자식도 같은 값. Figma의 알약 값(9999)이 그대로 들어오면 배경이 보이지 않을 수 있다.
- **겹쳐 놓는 요소**(목표선, 테두리): `LayoutElement.ignoreLayout = true`.

새로 찾은 깨짐 유형은 원인과 고치는 법을 한 줄로 결과 보고의 "스킬에 넣을 것"에 적는다. 설치된 스킬 파일은 패키지가 덮어쓰므로 직접 고치지 않는다 (패키지 저장소에서는 사용자 승인 후 원본 `Skill~`을 고침).

# 기존 코드 정리 (자주 쓰지 않는 절차)

code-conv SKILL.md에서 옮겨 온 내용. 기존 프로젝트를 정리할 때만 읽는다. 새 화면 개발에는 필요 없다.

## 1. MonoSingleton Manager → DI

기존 `XxxManager.Instance`는 DI로 정리한다.

- 같은 씬에만 있으면: 그 Manager를 `SceneInstaller`의 `m_SceneObjects`에 등록하고, 쓰는 Manager는 `Instance` 대신 `[Inject] private XxxManager xxxManager;`로 받는다. `Instance`를 쓰는 곳이 없어지면 싱글톤 상속, `Instance`, `DontDestroyOnLoad`를 지운다.
- 이번 범위 밖 코드가 `Instance`를 쓰면 싱글톤은 남기고 범위 안만 `[Inject]`로 바꾼다. 남은 사용처는 결과 보고에 적는다.
- UI가 `Instance`를 쓰면 자기 Manager를 거치게 바꾼다 (UI는 `[Inject]` 안 씀).
- 여러 씬에서 쓰는 싱글톤(`DontDestroyOnLoad`)은 MonoBehaviour가 필요 없으면 Service로 바꿔 ProjectBinder에 등록할지 사용자에게 확인하고, 아니면 그대로 두고 보고한다.

## 2. static Service → DI

정리하지 않은 코드와 섞여 있는 동안에도 동작하게 단계적으로 바꾼다.

1. 프로젝트의 static Service 목록을 만들고 프로젝트용 / 씬용으로 나눠 사용자에게 확인한다 (인프라 `APIService`, `PopupService` 제외).
2. `IXxxService`와 구현 클래스를 만들어 해당 바인더에 등록한다.
3. 프로젝트용은 기존 static 클래스를 바로 지우지 않는다. 내부를 `ProjectInstaller.Container.Resolve<IXxxService>()`에 넘기는 얇은 껍데기로 바꾸고 `[Obsolete("IXxxService를 [Inject]로 받으세요")]`를 붙인다 (상태는 구현 클래스 하나에만 둠, Container가 null이면 경고 후 기본값).
4. 화면을 정리할 때마다 그 화면의 호출부를 `[Inject]`로 바꾼다.
5. 껍데기를 부르는 곳이 없어지면 static 클래스를 지운다 (사용자 요청 시, 3절과 같음).

씬용은 씬마다 인스턴스가 달라 껍데기로 감쌀 수 없다. 호출부를 한 번에 `[Inject]`로 바꾸고, 범위 밖 호출부가 있으면 사용자에게 먼저 확인한다.

## 3. 2차 정리 (`FormerlySerializedAs` 지우기)

사용자가 요청할 때만 한다.

1. 그 스크립트를 쓰는 씬, 프리팹, 에셋을 `.meta` guid로 모두 찾는다.
2. 다시 저장한다 (`AssetDatabase.ForceReserializeAssets`).
3. 옛 필드 이름이 YAML에 남아 있지 않은지 grep으로 확인한 뒤 `FormerlySerializedAs`를 지운다. 하나라도 남아 있으면 지우지 않고 보고한다.

## 4. 씬, 프리팹 YAML 직접 편집

기본은 Unity MCP(에디터 API)로 편집하고 저장한다. YAML 직접 편집은 Unity 저장이 파일을 크게 재직렬화할 때만, 아래를 모두 지킬 때 허용한다.

- Unity에서 그 씬이 열려 있지 않거나, 열려 있으면 미저장 변경이 없다.
- 새 fileID는 파일 안의 기존 ID와 겹치지 않는다.
- GameObject의 컴포넌트 목록, Transform의 부모(`m_Father`)와 자식(`m_Children`), 참조 fileID가 서로 맞는다.
- 프리팹 인스턴스(`PrefabInstance`) 안은 직접 편집하지 않는다.
- 편집 후 씬을 다시 열어 Missing Script, 끊긴 참조가 없는지 확인한다.

# XXXController 상세

code-conv SKILL.md 2절 XXXController의 상세 규칙. Controller를 새로 만들거나 기존 Manager의 오브젝트 동작, 연출, 3D 상호작용을 옮길 때 읽는다.

Manager가 하던 일 중 **데이터 조회와 UI 전달이 아닌 기능**(오브젝트 동작, 연출, 카메라, 3D 상호작용 등)을 떼어낸 컴포넌트. 처음부터 독립적인 기능(LookAt, 회전, 하이라이트)도 Controller로 만든다.
- 데이터를 다루면 Manager, 다루지 않으면 Controller. 그래서 데이터 Manager는 Controller로 부르지 않는다.
- 이름은 기능 + Controller (`LookAtController`), 프로젝트 설정의 Controller 폴더.
- 기능 하나에 Controller 하나. 한 단위의 여러 기능을 한 클래스에 모으지 않는다.
- 동작 대상은 필드로 받는다 (`lookAtTransformList`). 자기 `transform`을 대상으로 쓰지 않는다.
- Controller 오브젝트는 자신을 제어하는 Manager의 자식으로 둔다 (아래 씬 구조). 어느 Manager도 제어하지 않으면 `Manager` 그룹 바로 아래.
- 대상이 프리팹이면 (실행 중 생성하거나 두 곳 이상에서 씀) 그 프리팹 루트가 자기 Controller를 갖는다. 바깥 Controller는 프리팹 안을 직접 참조하지 않고 그 Controller의 public 메서드를 호출한다.
- Unity 이벤트도 Controller에서 처리한다: 클릭은 `Physics.Raycast`로 맞은 Collider를 목록에서 찾고, 보임 여부는 `Renderer.isVisible`, Animator는 참조해서 제어. 충돌, Animator 이벤트처럼 대상 오브젝트에 스크립트가 꼭 있어야 할 때만 대상에 전달용 컴포넌트를 두고 결과 보고에 적는다.
- Manager, UI를 모른다. 화면 상태에 따라 제어할 때는 Manager → Controller public 메서드 한 방향. 클릭처럼 Manager에 알려야 하면 Controller가 `public event Action<T>`를 열고 Manager가 OnEnable / OnDisable에서 구독, 해제한다. 여러 Manager가 제어하면 `SceneInstaller`의 `m_SceneObjects`에 등록하고 `[Inject]`로 받는다. Controller가 Service를 써야 하면 `[Inject]`로 받는다.
- 프로젝트 스크립트에만 적용한다 (Collider, Animator, TMP 등은 원래 위치).
- 기존 코드 정리 시 Controller로 옮기는 것은 정리 범위 안에서만, 옮긴 목록은 결과 보고에 적는다.

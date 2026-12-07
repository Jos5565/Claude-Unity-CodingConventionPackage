using UnityEngine;

namespace UnityConv.DI
{
    /// <summary>
    /// 앱 전체 컨테이너, 첫 씬 로드 전에 Resources/ProjectBinder(SceneBinder 에셋)를 읽어 한 번 만듦
    /// 씬을 넘어 유지되는 Service를 등록하고, 각 씬의 SceneInstaller가 부모로 사용 (씬 오브젝트, DontDestroyOnLoad 없음)
    /// </summary>
    public static class ProjectInstaller
    {
        public const string BinderResourceName = "ProjectBinder";

        /// <summary>
        /// 프로젝트 컨테이너 (ProjectBinder가 없으면 빈 컨테이너)
        /// </summary>
        public static SceneContainer Container { get; private set; }

        // * Enter Play Mode에서 도메인 리로드를 꺼도 이전 플레이의 인스턴스가 남지 않게 정리
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetState()
        {
            Dispose();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Initialize()
        {
            Container = new SceneContainer();
            SceneBinder binder = Resources.Load<SceneBinder>(BinderResourceName);
            if (binder != null)
            {
                binder.Bind(Container);
            }
            Application.quitting += Dispose;
        }

        private static void Dispose()
        {
            Application.quitting -= Dispose;
            if (Container == null)
            {
                return;
            }
            Container.Dispose();
            Container = null;
        }
    }
}

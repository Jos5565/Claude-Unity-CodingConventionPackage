using System.Threading;
using System.Threading.Tasks;

namespace UnityConv.Network
{
    /// <summary>
    /// 샘플 JSON(Resources, 서버와 같은 APIResponse 형식) 읽기. SampleSource가 [Inject]로 받는다 (Sample Binder에 SampleDataService 등록)
    /// </summary>
    public interface ISampleDataService
    {
        /// <summary>
        /// 응답 지연(서버 흉내), 취소되면 false
        /// </summary>
        Task<bool> DelayAsync(CancellationToken cancellationToken);

        /// <summary>
        /// Resources/{path}.json의 data, 파일이 없거나 success가 아니면 null (지연 없음)
        /// </summary>
        T Load<T>(string path) where T : class;

        /// <summary>
        /// 지연 뒤 Load, 취소되면 null
        /// </summary>
        Task<T> LoadAsync<T>(string path, CancellationToken cancellationToken) where T : class;
    }
}

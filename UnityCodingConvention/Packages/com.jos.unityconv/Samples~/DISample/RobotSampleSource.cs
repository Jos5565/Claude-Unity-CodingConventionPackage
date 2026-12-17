using System.Threading;
using System.Threading.Tasks;
using UnityConv.DI;
using UnityConv.Network;
using UnityEngine;
using UnityEngine.Scripting;

namespace UnityConv.Samples.DI
{
    /// <summary>
    /// 서버와 같은 응답 형식의 샘플 JSON으로 응답 (Sample Binder에 SampleDataService와 함께 등록)
    /// 샘플 파일을 Resources에 두면 sampleDataService.LoadAsync&lt;RobotData&gt;("SampleData/Robot", token) 한 줄로 끝난다
    /// </summary>
    [Preserve]
    public class RobotSampleSource : IRobotDataSource
    {
        private const string SampleJson = "{\"success\":true,\"code\":\"200\",\"message\":\"\",\"data\":{\"robot_name\":\"{0}\",\"status\":\"RUN\",\"battery_rate\":0.82}}";

        [Inject] private ISampleDataService sampleDataService;

        public async Task<RobotData> GetRobotAsync(string robotName, CancellationToken cancellationToken)
        {
            // 서버 지연 흉내, 취소되면 null
            if (!await sampleDataService.DelayAsync(cancellationToken))
            {
                return null;
            }
            APIResponse<RobotData> response = JsonUtility.FromJson<APIResponse<RobotData>>(SampleJson.Replace("{0}", robotName));
            return response != null && response.success ? response.data : null;
        }
    }
}

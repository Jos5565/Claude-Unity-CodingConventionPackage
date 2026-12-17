using System;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Scripting;

namespace UnityConv.Network
{
    /// <summary>
    /// ISampleDataService 기본 구현, 씬의 Sample Binder Classes에 등록한다 (Api Binder에는 넣지 않음)
    /// </summary>
    [Preserve]
    public class SampleDataService : ISampleDataService
    {
        private const int DefaultDelayMs = 300;

        /// <summary>
        /// 응답 지연(ms), 0이면 지연 없음
        /// </summary>
        public int DelayMs { get; set; } = DefaultDelayMs;

        public async Task<bool> DelayAsync(CancellationToken cancellationToken)
        {
            if (cancellationToken.IsCancellationRequested)
            {
                return false;
            }
            if (DelayMs <= 0)
            {
                return true;
            }
            try
            {
                await Task.Delay(DelayMs, cancellationToken);
                return true;
            }
            catch (OperationCanceledException)
            {
                return false;
            }
        }

        public T Load<T>(string path) where T : class
        {
            TextAsset sample = Resources.Load<TextAsset>(path);
            if (sample == null)
            {
                Debug.LogWarning($"[SampleDataService] Resources/{path}.json이 없습니다.");
                return null;
            }
            APIResponse<T> response = JsonUtility.FromJson<APIResponse<T>>(sample.text);
            return response != null && response.success ? response.data : null;
        }

        public async Task<T> LoadAsync<T>(string path, CancellationToken cancellationToken) where T : class
        {
            if (!await DelayAsync(cancellationToken))
            {
                return null;
            }
            return Load<T>(path);
        }
    }
}

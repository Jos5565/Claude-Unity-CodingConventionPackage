using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;
using UnityEngine.Networking;

namespace UnityConv.UI.EditorTools
{
    /// <summary>
    /// Figma REST API (노드 조회, 노드 PNG 렌더, 이미지 칠 주소). 토큰은 api.figma.com 요청에만 붙임
    /// </summary>
    internal sealed class FigmaClient
    {
        private const string ApiBase = "https://api.figma.com/v1/";
        private const int RenderBatchSize = 50;

        private readonly string token;

        public FigmaClient(string token)
        {
            this.token = token;
        }

        public async Task<FigmaNode> GetNodeAsync(string fileKey, string nodeId)
        {
            string url = $"{ApiBase}files/{fileKey}/nodes?ids={Uri.EscapeDataString(nodeId)}";
            Dictionary<string, object> json = await GetJsonAsync(url);
            Dictionary<string, object> entry = json.GetDict("nodes").GetDict(nodeId);
            Dictionary<string, object> document = entry.GetDict("document");
            if (document == null)
            {
                throw new FigmaException($"노드 {nodeId}를 찾을 수 없습니다. 링크가 이 파일의 프레임인지 확인하세요.");
            }
            return FigmaNode.Create(document, null);
        }

        /// <summary>
        /// 노드 ID → PNG 다운로드 주소 (렌더할 수 없는 노드는 빠짐)
        /// </summary>
        public async Task<Dictionary<string, string>> GetRenderUrlsAsync(string fileKey, IList<string> nodeIdList, float scale)
        {
            Dictionary<string, string> result = new Dictionary<string, string>();
            for (int start = 0; start < nodeIdList.Count; start += RenderBatchSize)
            {
                int count = Math.Min(RenderBatchSize, nodeIdList.Count - start);
                List<string> batch = new List<string>();
                for (int i = 0; i < count; i++)
                {
                    batch.Add(Uri.EscapeDataString(nodeIdList[start + i]));
                }

                string url = $"{ApiBase}images/{fileKey}?ids={string.Join(",", batch)}&format=png&scale={scale.ToString(CultureInfo.InvariantCulture)}";
                Dictionary<string, object> json = await GetJsonAsync(url);
                AddUrls(json.GetDict("images"), result);
            }
            return result;
        }

        /// <summary>
        /// 이미지 칠(imageRef) → 원본 이미지 주소
        /// </summary>
        public async Task<Dictionary<string, string>> GetImageFillUrlsAsync(string fileKey)
        {
            Dictionary<string, object> json = await GetJsonAsync($"{ApiBase}files/{fileKey}/images");
            Dictionary<string, string> result = new Dictionary<string, string>();
            AddUrls(json.GetDict("meta").GetDict("images"), result);
            return result;
        }

        /// <summary>
        /// 렌더 결과(S3 주소) 다운로드, 토큰을 보내지 않음
        /// </summary>
        public static async Task<byte[]> DownloadAsync(string url)
        {
            using (UnityWebRequest request = UnityWebRequest.Get(url))
            {
                await SendAsync(request);
                if (request.result != UnityWebRequest.Result.Success)
                {
                    throw new FigmaException($"이미지 다운로드 실패: {request.error}");
                }
                return request.downloadHandler.data;
            }
        }

        private async Task<Dictionary<string, object>> GetJsonAsync(string url)
        {
            using (UnityWebRequest request = UnityWebRequest.Get(url))
            {
                request.SetRequestHeader("X-Figma-Token", token);
                await SendAsync(request);

                if (request.result == UnityWebRequest.Result.ConnectionError)
                {
                    throw new FigmaException($"Figma에 연결하지 못했습니다: {request.error}");
                }

                string body = request.downloadHandler.text;
                switch (request.responseCode)
                {
                    case 200:
                        break;
                    case 400:
                        throw new FigmaException($"잘못된 요청입니다. 링크를 확인하세요. ({ReadError(body)})");
                    case 403:
                        throw new FigmaException($"토큰이 잘못됐거나 이 파일을 볼 권한이 없습니다. ({ReadError(body)})");
                    case 404:
                        throw new FigmaException("파일을 찾을 수 없습니다. 링크의 파일 키를 확인하세요.");
                    case 429:
                        throw new FigmaException("Figma API 호출 한도를 넘었습니다. 잠시 후 다시 시도하세요.");
                    default:
                        throw new FigmaException($"Figma 응답 오류 {request.responseCode}: {ReadError(body)}");
                }

                if (!(FigmaJson.Parse(body) is Dictionary<string, object> json))
                {
                    throw new FigmaException("Figma 응답을 읽지 못했습니다.");
                }
                string err = json.GetString("err");
                if (!string.IsNullOrEmpty(err))
                {
                    throw new FigmaException($"Figma 오류: {err}");
                }
                return json;
            }
        }

        private static void AddUrls(Dictionary<string, object> map, Dictionary<string, string> result)
        {
            if (map == null)
            {
                return;
            }
            foreach (KeyValuePair<string, object> pair in map)
            {
                if (pair.Value is string url && !string.IsNullOrEmpty(url))
                {
                    result[pair.Key] = url;
                }
            }
        }

        private static string ReadError(string body)
        {
            try
            {
                if (FigmaJson.Parse(body) is Dictionary<string, object> json)
                {
                    return json.GetString("err") ?? json.GetString("message") ?? body;
                }
            }
            catch (FormatException)
            {
            }
            return body;
        }

        private static Task SendAsync(UnityWebRequest request)
        {
            TaskCompletionSource<bool> completion = new TaskCompletionSource<bool>();
            request.SendWebRequest().completed += _ => completion.TrySetResult(true);
            return completion.Task;
        }
    }

    internal sealed class FigmaException : Exception
    {
        public FigmaException(string message) : base(message)
        {
        }
    }
}

using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;

namespace UnityConv.UI.EditorTools
{
    /// <summary>
    /// 가져오기 원본 (노드 트리, 렌더 PNG, 이미지 칠). REST(토큰) 또는 Claude가 준비한 폴더
    /// </summary>
    internal interface IFigmaSource
    {
        Task<FigmaNode> GetNodeAsync(string fileKey, string nodeId);

        /// <summary>
        /// 노드 ID → 이미지 위치 (주소 또는 파일 경로), 없는 노드는 빠짐
        /// </summary>
        Task<Dictionary<string, string>> GetRenderLocationsAsync(string fileKey, IList<string> nodeIdList, float scale);

        /// <summary>
        /// 이미지 칠(imageRef) → 이미지 위치
        /// </summary>
        Task<Dictionary<string, string>> GetImageFillLocationsAsync(string fileKey);

        Task<byte[]> LoadAsync(string location);
    }

    /// <summary>
    /// Figma REST API (개인 토큰)
    /// </summary>
    internal sealed class FigmaRestSource : IFigmaSource
    {
        private readonly FigmaClient client;

        public FigmaRestSource(FigmaClient client)
        {
            this.client = client;
        }

        public Task<FigmaNode> GetNodeAsync(string fileKey, string nodeId) => client.GetNodeAsync(fileKey, nodeId);
        public Task<Dictionary<string, string>> GetRenderLocationsAsync(string fileKey, IList<string> nodeIdList, float scale) => client.GetRenderUrlsAsync(fileKey, nodeIdList, scale);
        public Task<Dictionary<string, string>> GetImageFillLocationsAsync(string fileKey) => client.GetImageFillUrlsAsync(fileKey);
        public Task<byte[]> LoadAsync(string location) => FigmaClient.DownloadAsync(location);
    }

    /// <summary>
    /// Claude가 Figma MCP로 준비한 폴더 (토큰 불필요)
    /// node.json: 압축 형식 uc1(스킬의 figma-serializer.js), REST nodes 응답, {"document": 노드} 또는 노드 자체
    /// renders/노드ID.png (':' → '-', ';' → '_'), fills/imageRef.png
    /// </summary>
    internal sealed class FigmaFolderSource : IFigmaSource
    {
        public const string NodeFileName = "node.json";
        public const string RenderFolderName = "renders";
        public const string FillFolderName = "fills";

        private readonly string folder;

        public FigmaFolderSource(string folder)
        {
            this.folder = folder;
        }

        public static string ToFileName(string nodeId)
        {
            return nodeId.Replace(':', '-').Replace(';', '_');
        }

        public Task<FigmaNode> GetNodeAsync(string fileKey, string nodeId)
        {
            string path = Path.Combine(folder, NodeFileName);
            if (!File.Exists(path))
            {
                throw new FigmaException($"{path}가 없습니다.");
            }

            Dictionary<string, object> json = FigmaJson.Parse(File.ReadAllText(path)) as Dictionary<string, object>;
            Dictionary<string, object> document = FindDocument(json, nodeId);
            if (document == null)
            {
                throw new FigmaException($"{path}에서 노드를 찾지 못했습니다.");
            }
            return Task.FromResult(FigmaNode.Create(document, null));
        }

        public Task<Dictionary<string, string>> GetRenderLocationsAsync(string fileKey, IList<string> nodeIdList, float scale)
        {
            Dictionary<string, string> result = new Dictionary<string, string>();
            foreach (string nodeId in nodeIdList)
            {
                string path = Path.Combine(folder, RenderFolderName, ToFileName(nodeId) + ".png");
                if (File.Exists(path))
                {
                    result[nodeId] = path;
                }
            }
            return Task.FromResult(result);
        }

        public Task<Dictionary<string, string>> GetImageFillLocationsAsync(string fileKey)
        {
            Dictionary<string, string> result = new Dictionary<string, string>();
            string fillFolder = Path.Combine(folder, FillFolderName);
            if (Directory.Exists(fillFolder))
            {
                foreach (string path in Directory.GetFiles(fillFolder))
                {
                    result[Path.GetFileNameWithoutExtension(path)] = path;
                }
            }
            return Task.FromResult(result);
        }

        public Task<byte[]> LoadAsync(string location)
        {
            return Task.FromResult(File.ReadAllBytes(location));
        }

        private static Dictionary<string, object> FindDocument(Dictionary<string, object> json, string nodeId)
        {
            if (json == null)
            {
                return null;
            }
            if (FigmaCompact.IsCompact(json))
            {
                return FigmaCompact.Expand(json);
            }

            // REST nodes 응답
            Dictionary<string, object> nodes = json.GetDict("nodes");
            if (nodes != null)
            {
                Dictionary<string, object> entry = !string.IsNullOrEmpty(nodeId) ? nodes.GetDict(nodeId) : null;
                if (entry == null)
                {
                    foreach (object value in nodes.Values)
                    {
                        entry = value as Dictionary<string, object>;
                        break;
                    }
                }
                return entry.GetDict("document");
            }
            return json.GetDict("document") ?? (json.ContainsKey("type") ? json : null);
        }
    }
}

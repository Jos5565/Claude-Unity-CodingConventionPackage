using System;
using System.Text.RegularExpressions;

namespace UnityConv.UI.EditorTools
{
    /// <summary>
    /// Figma 링크(파일 키, 노드 ID) 해석. 노드 ID만 넣으면 프로젝트 파일 키를 씀
    /// </summary>
    internal readonly struct FigmaLink
    {
        private static readonly Regex FileRegex = new Regex(@"figma\.com/(?:design|file|proto)/([0-9A-Za-z]+)(?:/branch/([0-9A-Za-z]+))?");
        private static readonly Regex NodeQueryRegex = new Regex(@"[?&]node-id=([^&#]+)");
        private static readonly Regex NodeIdRegex = new Regex(@"^\d+[:-]\d+$");

        public readonly string FileKey;
        public readonly string NodeId;

        public FigmaLink(string fileKey, string nodeId)
        {
            FileKey = fileKey;
            NodeId = nodeId;
        }

        public bool HasNode => !string.IsNullOrEmpty(NodeId);

        /// <summary>
        /// URL에서 파일 키만 (프로젝트 파일 링크용)
        /// </summary>
        public static string ParseFileKey(string url)
        {
            if (string.IsNullOrWhiteSpace(url))
            {
                return null;
            }
            Match match = FileRegex.Match(url);
            if (!match.Success)
            {
                return null;
            }
            // 브랜치 링크는 브랜치 키가 파일 키
            return match.Groups[2].Success ? match.Groups[2].Value : match.Groups[1].Value;
        }

        public static bool TryParse(string text, string projectFileKey, out FigmaLink link, out string error)
        {
            link = default;
            error = null;
            string input = text != null ? text.Trim() : string.Empty;
            if (input.Length == 0)
            {
                error = "Figma 링크나 노드 ID를 입력하세요.";
                return false;
            }

            if (NodeIdRegex.IsMatch(input))
            {
                if (string.IsNullOrEmpty(projectFileKey))
                {
                    error = "노드 ID만 쓰려면 프로젝트 Figma 파일 링크를 먼저 지정하세요.";
                    return false;
                }
                link = new FigmaLink(projectFileKey, input.Replace('-', ':'));
                return true;
            }

            string fileKey = ParseFileKey(input);
            if (fileKey == null)
            {
                error = "Figma 디자인 링크(figma.com/design/...)가 아닙니다.";
                return false;
            }

            Match nodeMatch = NodeQueryRegex.Match(input);
            if (!nodeMatch.Success)
            {
                error = "링크에 node-id가 없습니다. Figma에서 프레임을 선택하고 Copy link로 복사하세요.";
                return false;
            }

            link = new FigmaLink(fileKey, Uri.UnescapeDataString(nodeMatch.Groups[1].Value).Replace('-', ':'));
            return true;
        }
    }
}

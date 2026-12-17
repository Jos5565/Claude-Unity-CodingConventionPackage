using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityConv.UI.EditorTools;
using UnityEditor;
using UnityEngine;
using PackageInfo = UnityEditor.PackageManager.PackageInfo;

namespace UnityConv.Editor
{
    /// <summary>
    /// UnityConv 창의 설정을 Claude가 한 번에 읽도록 UserSettings/UnityConvContext.json에 요약 (읽기 전용 스냅샷)
    /// 원본: Figma 설정 = ProjectSettings/UnityConvFigmaSettings.asset (팀 공유), Notion = UserSettings/UnityConvClaudeWork.json
    /// 토큰 값은 쓰지 않고 저장 여부만 기록
    /// </summary>
    [InitializeOnLoad]
    internal static class UnityConvContext
    {
        [Serializable]
        private class ContextJson
        {
            public string note = "UnityConv 창이 자동으로 쓰는 요약. 직접 고치지 말고 UnityConv 창에서 설정 (Notion은 UnityConvClaudeWork.json)";
            public string updatedAt;
            public string packageVersion;
            public FigmaJson figma = new FigmaJson();
            public NotionJson notion = new NotionJson();
            public McpJson mcp = new McpJson();
        }

        [Serializable]
        private class FigmaJson
        {
            public string settingsPath;
            public string fileUrl;
            public string fileKey;
            public bool hasToken;
            public string spriteFolder;
            public float renderScale;
            public Vector2 referenceResolution;
            public string defaultFont;
            public List<FontJson> fontList = new List<FontJson>();
        }

        [Serializable]
        private class FontJson
        {
            public string figmaName;
            public string assetPath;
        }

        [Serializable]
        private class NotionJson
        {
            public string workPath;
            public string title;
            public string url;
            public string source;
        }

        [Serializable]
        private class McpJson
        {
            public string version;
            public string mode;
        }

        public const string RelativePath = "UserSettings/UnityConvContext.json";

        private static bool isQueued;

        static UnityConvContext()
        {
            FigmaSettings.Saved += Queue;
            Queue();
        }

        public static string FilePath => Path.Combine(Directory.GetParent(Application.dataPath).FullName, RelativePath);

        /// <summary>
        /// 같은 틱에 여러 번 바뀌어도 한 번만 씀
        /// </summary>
        public static void Queue()
        {
            if (isQueued)
            {
                return;
            }
            isQueued = true;
            EditorApplication.delayCall += Write;
        }

        private static void Write()
        {
            isQueued = false;
            try
            {
                string json = JsonUtility.ToJson(Build(), true);
                string path = FilePath;
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllText(path, json);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[UnityConv] {RelativePath}를 쓰지 못했습니다: {e.Message}");
            }
        }

        private static ContextJson Build()
        {
            ContextJson context = new ContextJson
            {
                updatedAt = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture),
                packageVersion = PackageInfo.FindForAssembly(typeof(UnityConvContext).Assembly)?.version
            };

            FigmaSettings settings = FigmaSettings.instance;
            context.figma.settingsPath = FigmaSettings.SettingsPath;
            context.figma.fileUrl = settings.FileUrl;
            context.figma.fileKey = settings.FileKey;
            context.figma.hasToken = FigmaSettings.HasToken;
            context.figma.spriteFolder = settings.SpriteFolder;
            context.figma.renderScale = settings.RenderScale;
            context.figma.referenceResolution = settings.ReferenceResolution;
            context.figma.defaultFont = settings.DefaultFontPath;
            foreach (KeyValuePair<string, string> font in settings.GetFontPathList())
            {
                context.figma.fontList.Add(new FontJson { figmaName = font.Key, assetPath = font.Value });
            }

            ClaudeWorkStatus work = new ClaudeWorkStatus();
            work.Refresh();
            context.notion.workPath = ClaudeWorkStatus.RelativePath;
            context.notion.title = work.Title;
            context.notion.url = work.Url;
            context.notion.source = work.Source;

            context.mcp.version = SkillInstaller.GetMcpVersion();
            context.mcp.mode = McpConnection.Current?.ModeLabel;
            return context;
        }
    }
}

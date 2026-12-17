using System;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using UnityEngine;

namespace UnityConv.Editor
{
    /// <summary>
    /// Claude가 지금 작업 중인 Notion 페이지 (UserSettings/UnityConvClaudeWork.json)
    /// 창에서 링크를 넣으면 source "user"로 기록 → Claude가 페이지를 읽고 실제 이름과 source "claude"로 덮어씀
    /// UserSettings는 사람마다 다른 값이라 Unity 기본 .gitignore에서 제외됨
    /// </summary>
    internal sealed class ClaudeWorkStatus
    {
        [Serializable]
        private class WorkJson
        {
            public string title;
            public string url;
            public string updatedAt;
            public string source;
        }

        public const string RelativePath = "UserSettings/UnityConvClaudeWork.json";
        public const string SourceUser = "user";
        public const string SourceClaude = "claude";

        private static readonly Regex NotionHostRegex = new Regex(@"^https?://([a-z0-9-]+\.)*(notion\.so|notion\.site|notion\.com)/", RegexOptions.IgnoreCase);
        private static readonly Regex PageIdRegex = new Regex(@"-?[0-9a-f]{32}$", RegexOptions.IgnoreCase);

        private DateTime lastWriteTime;

        public string Title { get; private set; }
        public string Url { get; private set; }
        public DateTime? UpdatedAt { get; private set; }
        public string Source { get; private set; }
        public bool HasPage => !string.IsNullOrEmpty(Title);

        /// <summary>
        /// 창에서 넣은 링크라 Claude가 아직 페이지를 읽지 않음 (이름은 링크에서 추정)
        /// </summary>
        public bool IsWaitingForClaude => HasPage && Source == SourceUser;

        private static string FilePath => Path.Combine(Directory.GetParent(Application.dataPath).FullName, RelativePath);

        /// <summary>
        /// 파일이 바뀌었을 때만 다시 읽음, 바뀌었으면 true
        /// </summary>
        public bool Refresh()
        {
            string path = FilePath;
            if (!File.Exists(path))
            {
                if (!HasPage && lastWriteTime == default)
                {
                    return false;
                }
                Clear();
                return true;
            }

            DateTime writeTime = File.GetLastWriteTimeUtc(path);
            if (writeTime == lastWriteTime)
            {
                return false;
            }
            lastWriteTime = writeTime;

            try
            {
                WorkJson json = JsonUtility.FromJson<WorkJson>(File.ReadAllText(path));
                Title = json?.title?.Trim();
                Url = json?.url?.Trim();
                Source = json?.source?.Trim();
                UpdatedAt = DateTime.TryParse(json?.updatedAt, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out DateTime updatedAt)
                    ? updatedAt.ToLocalTime()
                    : writeTime.ToLocalTime();
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[UnityConv] {RelativePath}를 읽지 못했습니다: {e.Message}");
                Title = null;
                Url = null;
                Source = null;
                UpdatedAt = null;
            }
            return true;
        }

        public string DescribeUpdatedAt()
        {
            if (UpdatedAt == null)
            {
                return string.Empty;
            }
            TimeSpan elapsed = DateTime.Now - UpdatedAt.Value;
            if (elapsed.TotalMinutes < 1) return "방금 전";
            if (elapsed.TotalHours < 1) return $"{(int)elapsed.TotalMinutes}분 전";
            if (elapsed.TotalDays < 1) return $"{(int)elapsed.TotalHours}시간 전";
            return UpdatedAt.Value.ToString("yyyy-MM-dd HH:mm");
        }

        public static bool IsNotionUrl(string url)
        {
            return !string.IsNullOrWhiteSpace(url) && NotionHostRegex.IsMatch(url.Trim());
        }

        /// <summary>
        /// 창에서 넣은 Notion 링크를 기록 (이름은 링크 경로에서 추정, Claude가 읽으면 실제 이름으로 바뀜)
        /// </summary>
        public void SetUserUrl(string url)
        {
            url = url.Trim();
            WorkJson json = new WorkJson
            {
                title = GuessTitle(url),
                url = url,
                updatedAt = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture),
                source = SourceUser
            };
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
            File.WriteAllText(FilePath, JsonUtility.ToJson(json, true));
            lastWriteTime = default;
            Refresh();
        }

        public void ClearFile()
        {
            if (File.Exists(FilePath))
            {
                File.Delete(FilePath);
            }
            Refresh();
        }

        /// <summary>
        /// notion.so/workspace/Page-Title-0123...(32자), app.notion.com/p/workspace/Page-Title-0123... → "Page Title"
        /// </summary>
        private static string GuessTitle(string url)
        {
            string path = url.Split('?', '#')[0].TrimEnd('/');
            string slug = Uri.UnescapeDataString(path.Substring(path.LastIndexOf('/') + 1));
            string title = PageIdRegex.Replace(slug, string.Empty).Replace('-', ' ').Trim();
            return string.IsNullOrEmpty(title) ? "Notion 페이지" : title;
        }

        private void Clear()
        {
            lastWriteTime = default;
            Title = null;
            Url = null;
            Source = null;
            UpdatedAt = null;
        }
    }
}

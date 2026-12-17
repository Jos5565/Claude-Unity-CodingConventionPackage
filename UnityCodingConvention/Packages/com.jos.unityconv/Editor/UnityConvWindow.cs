using UnityConv.UI.EditorTools;
using UnityEditor;
using UnityEditor.PackageManager;
using UnityEngine;
using PackageInfo = UnityEditor.PackageManager.PackageInfo;

namespace UnityConv.Editor
{
    /// <summary>
    /// Tools > UnityConv > UnityConv: 패키지 환경(업데이트, 스킬, Unity-MCP), Claude 작업 중 Notion 페이지, Figma 가져오기를 한 창에서
    /// </summary>
    internal sealed class UnityConvWindow : EditorWindow
    {
        private const float RowLabelWidth = 110f;
        private const float ButtonWidth = 96f;
        private const string FigmaOpenKey = "UnityConv.Window.FigmaOpen";
        private const double TimeLabelRefreshSeconds = 30d;
        private const double McpRefreshSeconds = 2d;
        private const string NotionFieldName = "UnityConv.NotionUrl";
        private const string ClaudeRequestFormat = "/code-conv Notion 기획서 기준으로 작업을 시작해줘: {0}";

        private static readonly Color NotionAccent = new Color32(140, 110, 230, 255);
        private static readonly Color FigmaAccent = new Color32(242, 78, 30, 255);

        private FigmaImportPanel figmaPanel;
        private ClaudeWorkStatus claudeWork;
        private Vector2 scrollPosition;
        private PackageInfo package;
        private string skillVersion;
        private bool isSkillCurrent;
        private string mcpVersion;
        private bool isFigmaOpen;
        private double lastTimeLabelRefresh;
        private GUIStyle richHeaderStyle;
        private IMcpConnection subscribedMcp;
        private double lastMcpRefresh;
        private string notionUrlInput = string.Empty;
        private string notionError;

        [MenuItem("Tools/UnityConv/UnityConv", false, 0)]
        private static void Open()
        {
            UnityConvWindow window = GetWindow<UnityConvWindow>();
            window.titleContent = new GUIContent("UnityConv");
            window.minSize = new Vector2(460f, 420f);
            window.Show();
        }

        private void OnEnable()
        {
            figmaPanel = new FigmaImportPanel(Repaint);
            claudeWork = new ClaudeWorkStatus();
            claudeWork.Refresh();
            isFigmaOpen = EditorPrefs.GetBool(FigmaOpenKey, true);

            Selection.selectionChanged += Repaint;
            SkillInstaller.McpInstallChanged += RefreshStatus;
            Events.registeredPackages += OnPackagesChanged;
            RefreshStatus();
        }

        private void OnDisable()
        {
            Selection.selectionChanged -= Repaint;
            SkillInstaller.McpInstallChanged -= RefreshStatus;
            Events.registeredPackages -= OnPackagesChanged;
            UnsubscribeMcp();
        }

        private void OnFocus()
        {
            // 스킬 해시 계산은 무거워 포커스를 얻을 때만 갱신
            RefreshStatus();
        }

        private void OnInspectorUpdate()
        {
            // Claude가 작업 파일을 바꾸면 바로 반영, "n분 전" 표시는 30초마다
            bool isChanged = claudeWork.Refresh();
            if (isChanged)
            {
                UnityConvContext.Queue();
            }
            double now = EditorApplication.timeSinceStartup;

            // 서버 응답 확인(TCP)은 2초마다, 바뀌면 Changed로 다시 그림
            if (subscribedMcp != null && now - lastMcpRefresh > McpRefreshSeconds)
            {
                lastMcpRefresh = now;
                subscribedMcp.RefreshStatus();
            }
            if (isChanged || now - lastTimeLabelRefresh > TimeLabelRefreshSeconds)
            {
                lastTimeLabelRefresh = now;
                Repaint();
            }
        }

        private void OnGUI()
        {
            DrawHeader();
            scrollPosition = EditorGUILayout.BeginScrollView(scrollPosition);
            DrawEnvironment();
            DrawNotion();
            DrawFigma();
            DrawSettingFiles();
            GUILayout.Space(8f);
            EditorGUILayout.EndScrollView();
        }

        #region Sections

        private void DrawHeader()
        {
            using (new EditorGUILayout.VerticalScope(UnityConvStyles.Header))
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    GUILayout.Label("UnityConv", UnityConvStyles.Title);
                    GUILayout.FlexibleSpace();
                    if (package != null)
                    {
                        GUILayout.Label($"v{package.version}", UnityConvStyles.VersionPill);
                    }
                }
                GUILayout.Label("Manager / UI / Data / Service 공용 코드, Claude Code 스킬, Figma 가져오기", UnityConvStyles.Subtitle);
            }
        }

        private void DrawEnvironment()
        {
            Rect cardRect = EditorGUILayout.BeginVertical(UnityConvStyles.Card);
            GUILayout.Label("환경", UnityConvStyles.SectionTitle);
            GUILayout.Space(4f);

            DrawPackageRow();
            UnityConvStyles.DrawLine();
            DrawSkillRow();
            UnityConvStyles.DrawLine();
            DrawMcpRow();

            EditorGUILayout.EndVertical();
            UnityConvStyles.DrawAccentBar(cardRect, UnityConvStyles.Accent);
        }

        private void DrawPackageRow()
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label("패키지", UnityConvStyles.RowLabel, GUILayout.Width(RowLabelWidth));
                if (package == null)
                {
                    UnityConvStyles.DrawDot(UnityConvStyles.Warn);
                    GUILayout.Label("패키지 정보를 찾지 못했습니다", UnityConvStyles.RowValue);
                    return;
                }

                bool isGit = package.source == PackageSource.Git;
                UnityConvStyles.DrawDot(UnityConvStyles.Ok);
                GUILayout.Label($"v{package.version} · {DescribeSource(package.source)}", UnityConvStyles.RowValue);
                GUILayout.FlexibleSpace();
                using (new EditorGUI.DisabledScope(!isGit || PackageUpdater.IsBusy))
                {
                    string tooltip = isGit ? "git 태그로 새 버전 확인" : "git 주소로 설치한 패키지만 업데이트를 확인할 수 있습니다";
                    if (GUILayout.Button(new GUIContent(PackageUpdater.IsBusy ? "확인 중..." : "업데이트 확인", tooltip), GUILayout.Width(ButtonWidth)))
                    {
                        PackageUpdater.CheckManual();
                    }
                }
            }
        }

        private void DrawSkillRow()
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label(new GUIContent("Claude 스킬", SkillInstaller.SkillsFolder), UnityConvStyles.RowLabel, GUILayout.Width(RowLabelWidth));
                if (skillVersion == null)
                {
                    UnityConvStyles.DrawDot(UnityConvStyles.Off);
                    GUILayout.Label("설치 안 됨", UnityConvStyles.RowValue);
                }
                else
                {
                    UnityConvStyles.DrawDot(isSkillCurrent ? UnityConvStyles.Ok : UnityConvStyles.Warn);
                    GUILayout.Label(isSkillCurrent ? $"v{skillVersion} 최신" : $"v{skillVersion} · 패키지와 다름", UnityConvStyles.RowValue);
                }
                GUILayout.FlexibleSpace();

                if (GUILayout.Button(skillVersion == null ? "설치" : "다시 설치", GUILayout.Width(ButtonWidth)))
                {
                    SkillInstaller.ReinstallSkills();
                    RefreshStatus();
                }
                using (new EditorGUI.DisabledScope(skillVersion == null))
                {
                    if (GUILayout.Button(new GUIContent("폴더", SkillInstaller.SkillsFolder), GUILayout.Width(52f)))
                    {
                        SkillInstaller.OpenSkillFolder();
                    }
                }
            }

            foreach (SkillInfo skill in SkillInstaller.Skills)
            {
                DrawSkillDescription(skill);
            }
        }

        private static void DrawSkillDescription(SkillInfo skill)
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label(skill.Command, UnityConvStyles.Muted, GUILayout.Width(RowLabelWidth));
                GUILayout.Label(skill.Description, UnityConvStyles.Muted);
            }
        }

        private void DrawMcpRow()
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label(new GUIContent("Unity-MCP", "Claude Code가 Unity 에디터를 다루는 데 사용 (com.coplaydev.unity-mcp)"), UnityConvStyles.RowLabel, GUILayout.Width(RowLabelWidth));
                if (SkillInstaller.IsMcpInstalling)
                {
                    UnityConvStyles.DrawDot(UnityConvStyles.Warn);
                    GUILayout.Label("설치 중...", UnityConvStyles.RowValue);
                }
                else
                {
                    UnityConvStyles.DrawDot(mcpVersion != null ? UnityConvStyles.Ok : UnityConvStyles.Off);
                    GUILayout.Label(mcpVersion != null ? $"v{mcpVersion} 설치됨" : "설치 안 됨", UnityConvStyles.RowValue);
                }
                GUILayout.FlexibleSpace();

                if (mcpVersion == null)
                {
                    using (new EditorGUI.DisabledScope(SkillInstaller.IsMcpInstalling))
                    {
                        if (GUILayout.Button("설치", GUILayout.Width(ButtonWidth)))
                        {
                            SkillInstaller.InstallMcpManual();
                        }
                    }
                }
                else if (McpConnection.Current != null && GUILayout.Button(new GUIContent("MCP 창", "MCP for Unity 설정 창 (전송 방식, 클라이언트 설정)"), GUILayout.Width(ButtonWidth)))
                {
                    McpConnection.Current.OpenMcpWindow();
                }
            }

            if (mcpVersion != null)
            {
                DrawMcpConnection();
            }
        }

        /// <summary>
        /// 로컬 서버(HTTP Local일 때)와 세션 상태, 시작/연결 버튼
        /// </summary>
        private void DrawMcpConnection()
        {
            IMcpConnection connection = McpConnection.Current;
            if (connection == null)
            {
                GUILayout.Label("연결 제어를 불러오는 중입니다 (컴파일이 끝나면 표시).", UnityConvStyles.Muted);
                return;
            }
            SubscribeMcp(connection);

            GUILayout.Space(4f);
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Space(RowLabelWidth + 4f);
                GUILayout.Label(connection.ModeLabel, UnityConvStyles.Muted);
            }

            if (connection.UsesLocalServer)
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    GUILayout.Space(RowLabelWidth);
                    UnityConvStyles.DrawDot(connection.IsServerRunning ? UnityConvStyles.Ok : UnityConvStyles.Off);
                    GUILayout.Label(connection.IsServerRunning ? "로컬 서버 실행 중" : "로컬 서버 꺼짐", UnityConvStyles.RowValue);
                    GUILayout.FlexibleSpace();
                    using (new EditorGUI.DisabledScope(connection.IsBusy))
                    {
                        string label = connection.IsServerRunning ? "서버 중지" : "서버 시작";
                        string tooltip = connection.IsServerRunning ? "세션을 끊고 로컬 서버를 중지" : "로컬 서버를 띄우고 준비되면 세션까지 연결";
                        if (GUILayout.Button(new GUIContent(label, tooltip), GUILayout.Width(ButtonWidth)))
                        {
                            if (!connection.IsServerRunning)
                            {
                                connection.StartServer();
                            }
                            else if (EditorUtility.DisplayDialog("Unity-MCP 서버 중지",
                                "로컬 서버는 이 PC의 다른 Unity 에디터와 Claude Code가 같이 씁니다.\n중지하면 모두 연결이 끊깁니다. 중지할까요?", "중지", "취소"))
                            {
                                connection.StopServer();
                            }
                        }
                    }
                }
            }

            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Space(RowLabelWidth);
                if (connection.IsBusy)
                {
                    UnityConvStyles.DrawDot(UnityConvStyles.Warn);
                    GUILayout.Label(connection.BusyLabel, UnityConvStyles.RowValue);
                }
                else
                {
                    UnityConvStyles.DrawDot(connection.IsConnected ? UnityConvStyles.Ok : UnityConvStyles.Off);
                    GUILayout.Label(connection.IsConnected ? "세션 연결됨" : "세션 연결 안 됨", UnityConvStyles.RowValue);
                }
                GUILayout.FlexibleSpace();

                bool canConnect = connection.IsConnected || !connection.UsesLocalServer || connection.IsServerRunning;
                using (new EditorGUI.DisabledScope(connection.IsBusy || !canConnect))
                {
                    string tooltip = canConnect ? string.Empty : "먼저 로컬 서버를 시작하세요";
                    if (GUILayout.Button(new GUIContent(connection.IsConnected ? "연결 해제" : "Connect", tooltip), GUILayout.Width(ButtonWidth)))
                    {
                        if (connection.IsConnected) connection.Disconnect();
                        else connection.Connect();
                    }
                }
            }

            if (!string.IsNullOrEmpty(connection.LastError))
            {
                EditorGUILayout.HelpBox(connection.LastError, MessageType.Warning);
            }
        }

        private void SubscribeMcp(IMcpConnection connection)
        {
            if (subscribedMcp == connection)
            {
                return;
            }
            UnsubscribeMcp();
            subscribedMcp = connection;
            subscribedMcp.Changed += Repaint;
            subscribedMcp.RefreshStatus();
        }

        private void UnsubscribeMcp()
        {
            if (subscribedMcp != null)
            {
                subscribedMcp.Changed -= Repaint;
                subscribedMcp = null;
            }
        }

        /// <summary>
        /// 작업할 Notion 기획서 링크 입력, Claude가 작업 중인 페이지 이름 표시 (내용 분석은 Claude가 함)
        /// </summary>
        private void DrawNotion()
        {
            Rect cardRect = EditorGUILayout.BeginVertical(UnityConvStyles.Card);
            GUILayout.Label("Notion 기획서", UnityConvStyles.SectionTitle);
            GUILayout.Space(4f);

            if (claudeWork.HasPage)
            {
                DrawNotionPage();
                GUILayout.Space(6f);
            }
            DrawNotionInput();

            EditorGUILayout.EndVertical();
            UnityConvStyles.DrawAccentBar(cardRect, NotionAccent);
        }

        private void DrawNotionPage()
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                UnityConvStyles.DrawDot(claudeWork.IsWaitingForClaude ? UnityConvStyles.Warn : NotionAccent);
                GUILayout.Label(claudeWork.Title, UnityConvStyles.PageTitle);
                GUILayout.FlexibleSpace();
                using (new EditorGUI.DisabledScope(string.IsNullOrEmpty(claudeWork.Url)))
                {
                    if (GUILayout.Button(new GUIContent("열기", claudeWork.Url), GUILayout.Width(52f)))
                    {
                        Application.OpenURL(claudeWork.Url);
                    }
                }
                if (GUILayout.Button(new GUIContent("지우기", "작업 중인 기획서 표시를 지움 (Notion 페이지는 그대로)"), GUILayout.Width(52f)))
                {
                    EditorApplication.delayCall += ClearNotionPage;
                }
            }

            if (!claudeWork.IsWaitingForClaude)
            {
                GUILayout.Label($"Claude 작업 중 · {claudeWork.DescribeUpdatedAt()} 업데이트", UnityConvStyles.Muted);
                return;
            }

            // 링크만 넣은 상태: Claude Code에 붙여넣을 요청 문구 제공
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label("Claude 분석 전 · 이름은 링크에서 추정", UnityConvStyles.Muted);
                GUILayout.FlexibleSpace();
                if (GUILayout.Button(new GUIContent("요청 문구 복사", "Claude Code에 붙여넣으면 이 기획서로 작업을 시작"), GUILayout.Width(ButtonWidth)))
                {
                    EditorGUIUtility.systemCopyBuffer = string.Format(ClaudeRequestFormat, claudeWork.Url);
                    ShowNotification(new GUIContent("요청 문구를 복사했습니다"));
                }
            }
        }

        private void DrawNotionInput()
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                GUI.SetNextControlName(NotionFieldName);
                notionUrlInput = EditorGUILayout.TextField(notionUrlInput);
                Rect fieldRect = GUILayoutUtility.GetLastRect();
                if (string.IsNullOrEmpty(notionUrlInput) && GUI.GetNameOfFocusedControl() != NotionFieldName)
                {
                    GUI.Label(new Rect(fieldRect.x + 4f, fieldRect.y, fieldRect.width - 4f, fieldRect.height),
                        claudeWork.HasPage ? "다른 기획서 링크로 바꾸기" : "Notion 기획서 링크 (공유 링크 붙여넣기)", UnityConvStyles.Muted);
                }

                bool isSubmit = Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.Return
                    && GUI.GetNameOfFocusedControl() == NotionFieldName;
                using (new EditorGUI.DisabledScope(string.IsNullOrWhiteSpace(notionUrlInput)))
                {
                    if (GUILayout.Button("설정", GUILayout.Width(52f)) || isSubmit)
                    {
                        // 이번 이벤트 중에 레이아웃(도움말 줄)이 바뀌지 않도록 다음 틱에 반영
                        EditorApplication.delayCall += ApplyNotionUrl;
                        if (isSubmit)
                        {
                            Event.current.Use();
                        }
                    }
                }
            }

            if (!string.IsNullOrEmpty(notionError))
            {
                EditorGUILayout.HelpBox(notionError, MessageType.Warning);
            }
            else if (!claudeWork.HasPage)
            {
                GUILayout.Label("링크를 넣고 요청 문구를 Claude Code에 붙여넣으면 Claude가 기획서를 읽고 작업합니다. Claude가 직접 기획서를 열어도 여기에 표시됩니다.", UnityConvStyles.Muted);
            }
        }

        private void ClearNotionPage()
        {
            claudeWork.ClearFile();
            UnityConvContext.Queue();
            notionError = null;
            Repaint();
        }

        private void ApplyNotionUrl()
        {
            Repaint();
            if (!ClaudeWorkStatus.IsNotionUrl(notionUrlInput))
            {
                notionError = "Notion 페이지 링크가 아닙니다 (notion.so, notion.site, app.notion.com 주소).";
                return;
            }

            try
            {
                claudeWork.SetUserUrl(notionUrlInput);
                UnityConvContext.Queue();
                notionUrlInput = string.Empty;
                notionError = null;
                GUI.FocusControl(null);
            }
            catch (System.Exception e)
            {
                notionError = $"{ClaudeWorkStatus.RelativePath}에 쓰지 못했습니다: {e.Message}";
            }
        }

        private void DrawFigma()
        {
            Rect cardRect = EditorGUILayout.BeginVertical(UnityConvStyles.Card);

            // 제목 줄 전체를 눌러 여닫음
            Rect headerRect = GUILayoutUtility.GetRect(new GUIContent("Figma 가져오기"), UnityConvStyles.SectionHeader, GUILayout.ExpandWidth(true));
            string arrow = isFigmaOpen ? "▾" : "▸";
            string summary = isFigmaOpen ? string.Empty : $"   {DescribeFigmaSummary()}";
            GUI.Label(headerRect, $"{arrow}  Figma 가져오기<color=#888888><size=10>{summary}</size></color>", RichHeader());
            EditorGUIUtility.AddCursorRect(headerRect, MouseCursor.Link);
            if (Event.current.type == EventType.MouseDown && headerRect.Contains(Event.current.mousePosition))
            {
                isFigmaOpen = !isFigmaOpen;
                EditorPrefs.SetBool(FigmaOpenKey, isFigmaOpen);
                Event.current.Use();
            }

            if (isFigmaOpen)
            {
                GUILayout.Space(6f);
                figmaPanel.Draw();
            }

            EditorGUILayout.EndVertical();
            UnityConvStyles.DrawAccentBar(cardRect, FigmaAccent);
        }

        /// <summary>
        /// 설정이 저장되는 파일 (Claude는 요약 JSON 하나만 읽으면 됨)
        /// </summary>
        private void DrawSettingFiles()
        {
            GUILayout.Space(4f);
            using (new EditorGUILayout.VerticalScope(UnityConvStyles.Card))
            {
                GUILayout.Label("설정 파일", UnityConvStyles.SectionTitle);
                GUILayout.Space(2f);
                DrawSettingFileRow("Claude용 요약", UnityConvContext.RelativePath, "창의 설정을 모은 JSON (자동 갱신, 토큰 값은 제외)");
                DrawSettingFileRow("Figma 설정", FigmaSettings.SettingsPath, "팀 공유 (git), 파일 링크, 스프라이트 폴더, 폰트 매핑");
                DrawSettingFileRow("Notion 기획서", ClaudeWorkStatus.RelativePath, "개인 값, Claude와 창이 같이 씀");
                GUILayout.Label("Figma 토큰은 이 PC의 EditorPrefs에만 저장되고 파일에는 남지 않습니다.", UnityConvStyles.Muted);
            }
        }

        private static void DrawSettingFileRow(string label, string relativePath, string tooltip)
        {
            string fullPath = System.IO.Path.Combine(System.IO.Directory.GetParent(Application.dataPath).FullName, relativePath);
            bool exists = System.IO.File.Exists(fullPath);
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label(new GUIContent(label, tooltip), UnityConvStyles.RowLabel, GUILayout.Width(RowLabelWidth));
                GUILayout.Label(new GUIContent(relativePath, tooltip), UnityConvStyles.RowValue);
                GUILayout.FlexibleSpace();
                using (new EditorGUI.DisabledScope(!exists))
                {
                    if (GUILayout.Button(new GUIContent("보기", exists ? fullPath : "아직 파일이 없습니다"), GUILayout.Width(52f)))
                    {
                        EditorUtility.RevealInFinder(fullPath);
                    }
                }
            }
        }

        #endregion

        private GUIStyle RichHeader()
        {
            if (richHeaderStyle == null)
            {
                richHeaderStyle = new GUIStyle(UnityConvStyles.SectionHeader) { richText = true };
            }
            return richHeaderStyle;
        }

        private string DescribeFigmaSummary()
        {
            if (figmaPanel.IsImporting)
            {
                return "가져오는 중...";
            }
            string fileKey = FigmaSettings.instance.FileKey;
            return fileKey != null ? "프로젝트 파일 연결됨" : "프로젝트 파일 없음";
        }

        private static string DescribeSource(PackageSource source)
        {
            switch (source)
            {
                case PackageSource.Git: return "git 설치";
                case PackageSource.Embedded: return "Embedded";
                case PackageSource.Local: return "Local";
                default: return source.ToString();
            }
        }

        private void OnPackagesChanged(PackageRegistrationEventArgs args)
        {
            RefreshStatus();
        }

        /// <summary>
        /// 스킬은 한 번에 설치하므로 상태도 하나로 본다 (하나라도 없으면 설치 안 됨, 하나라도 다르면 패키지와 다름)
        /// </summary>
        private void RefreshSkillStatus()
        {
            skillVersion = null;
            isSkillCurrent = true;
            foreach (SkillInfo skill in SkillInstaller.Skills)
            {
                string version = SkillInstaller.GetInstalledSkillVersion(skill, out bool isCurrent);
                if (version == null)
                {
                    skillVersion = null;
                    isSkillCurrent = false;
                    return;
                }
                if (skillVersion == null || !isCurrent)
                {
                    skillVersion = version;
                }
                isSkillCurrent &= isCurrent;
            }
        }

        private void RefreshStatus()
        {
            package = PackageInfo.FindForAssembly(typeof(UnityConvWindow).Assembly);
            RefreshSkillStatus();
            mcpVersion = SkillInstaller.GetMcpVersion();
            UnityConvContext.Queue();
            Repaint();
        }
    }
}

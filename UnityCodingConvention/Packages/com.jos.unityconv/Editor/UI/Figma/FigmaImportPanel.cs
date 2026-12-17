using System;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace UnityConv.UI.EditorTools
{
    /// <summary>
    /// UnityConv 창의 Figma 섹션: 프로젝트 Figma 파일의 프레임을 현재 씬의 Canvas로 가져옴
    /// </summary>
    internal sealed class FigmaImportPanel
    {
        private const string NodeLinkKey = "UnityConv.FigmaNodeLink";
        private const string TokenHelpUrl = "https://help.figma.com/hc/en-us/articles/8085703771159-Manage-personal-access-tokens";

        private readonly Action repaint;
        private string nodeLink;
        private string tokenInput;
        private bool isImporting;
        private bool isSettingsOpen;
        private SerializedObject settingsObject;
        private FigmaImporter.Result lastResult;
        private string lastError;

        public FigmaImportPanel(Action repaint)
        {
            this.repaint = repaint;
            nodeLink = EditorPrefs.GetString(NodeLinkKey, string.Empty);
            tokenInput = FigmaSettings.Token;
        }

        public bool IsImporting => isImporting;

        /// <summary>
        /// 노드 링크 칸을 채움 (Claude가 MCP로 미리 넣어 둘 때 등)
        /// </summary>
        public void SetNodeLink(string link)
        {
            nodeLink = link ?? string.Empty;
            EditorPrefs.SetString(NodeLinkKey, nodeLink);
        }

        public void Draw()
        {
            FigmaSettings settings = FigmaSettings.instance;
            using (new EditorGUI.DisabledScope(isImporting))
            {
                DrawProjectFile(settings);
                EditorGUILayout.Space(8f);
                DrawToken();
                EditorGUILayout.Space(8f);
                DrawImport(settings);
                EditorGUILayout.Space(8f);
                DrawSettings(settings);
            }
            DrawResult(settings);
        }

        #region Sections

        private void DrawProjectFile(FigmaSettings settings)
        {
            EditorGUILayout.LabelField("프로젝트 Figma 파일", EditorStyles.miniBoldLabel);
            EditorGUI.BeginChangeCheck();
            string fileUrl = EditorGUILayout.TextField("파일 링크", settings.FileUrl);
            if (EditorGUI.EndChangeCheck())
            {
                settings.FileUrl = fileUrl.Trim();
                settings.SaveSettings();
            }

            string fileKey = settings.FileKey;
            using (new EditorGUILayout.HorizontalScope())
            {
                if (string.IsNullOrEmpty(settings.FileUrl))
                {
                    EditorGUILayout.HelpBox("팀이 함께 쓰는 Figma 파일 링크를 넣으세요. ProjectSettings에 저장돼 git으로 공유됩니다.", MessageType.Info);
                }
                else if (fileKey == null)
                {
                    EditorGUILayout.HelpBox("Figma 디자인 링크(figma.com/design/...)가 아닙니다.", MessageType.Warning);
                }
                else
                {
                    EditorGUILayout.LabelField($"파일 키: {fileKey}", EditorStyles.miniLabel);
                    if (GUILayout.Button("Figma에서 열기", GUILayout.Width(110f)))
                    {
                        Application.OpenURL(settings.FileUrl);
                    }
                }
            }
        }

        private void DrawToken()
        {
            EditorGUILayout.LabelField("개인 액세스 토큰", EditorStyles.miniBoldLabel);
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUI.BeginChangeCheck();
                tokenInput = EditorGUILayout.PasswordField("토큰", tokenInput);
                if (EditorGUI.EndChangeCheck())
                {
                    FigmaSettings.Token = tokenInput.Trim();
                }

                // macOS에서 PasswordField에 붙여넣기가 안 되는 경우가 있어 클립보드에서 직접 읽음
                if (GUILayout.Button("클립보드에서 붙여넣기", GUILayout.Width(130f)))
                {
                    tokenInput = EditorGUIUtility.systemCopyBuffer.Trim();
                    FigmaSettings.Token = tokenInput;
                    GUI.FocusControl(null);
                }
            }
            EditorGUILayout.LabelField(string.IsNullOrEmpty(FigmaSettings.Token) ? "저장된 토큰 없음" : $"저장됨 ({FigmaSettings.Token.Length}자)", EditorStyles.miniLabel);

            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.LabelField("이 PC의 EditorPrefs에만 저장 (git에 올라가지 않음), 권한은 File content: Read", EditorStyles.miniLabel);
                if (GUILayout.Button("토큰 만드는 법", GUILayout.Width(110f)))
                {
                    Application.OpenURL(TokenHelpUrl);
                }
            }
        }

        private void DrawImport(FigmaSettings settings)
        {
            EditorGUILayout.LabelField("씬으로 가져오기", EditorStyles.miniBoldLabel);
            EditorGUI.BeginChangeCheck();
            nodeLink = EditorGUILayout.TextField(new GUIContent("프레임 링크", "Figma에서 프레임 선택 → Copy link, 또는 노드 ID (예: 10803-117670)"), nodeLink);
            if (EditorGUI.EndChangeCheck())
            {
                EditorPrefs.SetString(NodeLinkKey, nodeLink);
            }

            bool isValid = FigmaLink.TryParse(nodeLink, settings.FileKey, out FigmaLink link, out string parseError);
            if (!string.IsNullOrWhiteSpace(nodeLink) && !isValid)
            {
                EditorGUILayout.HelpBox(parseError, MessageType.Warning);
            }
            else if (isValid && settings.FileKey != null && link.FileKey != settings.FileKey)
            {
                EditorGUILayout.HelpBox("프로젝트 Figma 파일과 다른 파일의 링크입니다.", MessageType.Warning);
            }
            else if (isValid && settings.FileKey == null)
            {
                if (GUILayout.Button("이 링크의 파일을 프로젝트 Figma 파일로 지정"))
                {
                    settings.FileUrl = nodeLink.Trim();
                    settings.SaveSettings();
                }
            }

            EditorGUILayout.LabelField("위치", FigmaImporter.DescribeTarget(), EditorStyles.miniLabel);

            bool hasToken = !string.IsNullOrEmpty(FigmaSettings.Token);
            if (!hasToken)
            {
                EditorGUILayout.HelpBox("개인 액세스 토큰을 넣어야 가져올 수 있습니다.", MessageType.Info);
            }

            using (new EditorGUI.DisabledScope(!isValid || !hasToken))
            {
                if (GUILayout.Button(isImporting ? "가져오는 중..." : "씬으로 가져오기", GUILayout.Height(28f)))
                {
                    Import(link);
                }
            }
        }

        private void DrawSettings(FigmaSettings settings)
        {
            isSettingsOpen = EditorGUILayout.Foldout(isSettingsOpen, "가져오기 설정 (프로젝트 공용)", true);
            if (!isSettingsOpen)
            {
                return;
            }

            if (settingsObject == null || settingsObject.targetObject != settings)
            {
                settingsObject = new SerializedObject(settings);
            }
            settingsObject.Update();

            EditorGUI.indentLevel++;
            EditorGUILayout.PropertyField(settingsObject.FindProperty("spriteFolder"), new GUIContent("Sprite 폴더", "벡터, 아이콘을 렌더한 PNG 저장 위치 (같은 이미지는 재사용)"));
            EditorGUILayout.PropertyField(settingsObject.FindProperty("renderScale"), new GUIContent("렌더 배율"));
            EditorGUILayout.PropertyField(settingsObject.FindProperty("referenceResolution"), new GUIContent("기준 해상도", "Canvas를 새로 만들 때 CanvasScaler 값, 이 크기의 프레임은 Canvas를 꽉 채움"));
            EditorGUILayout.PropertyField(settingsObject.FindProperty("defaultFont"), new GUIContent("기본 폰트", "매핑이 없는 폰트에 쓸 TMP 폰트"));
            EditorGUILayout.PropertyField(settingsObject.FindProperty("fontMappingList"), new GUIContent("폰트 매핑", "Figma 폰트 이름 + 스타일 (예: Pretendard Bold) → TMP 폰트"));
            EditorGUI.indentLevel--;

            if (settingsObject.ApplyModifiedProperties())
            {
                settings.SaveSettings();
            }

            if (settings.GetFallbackFont() == null)
            {
                EditorGUILayout.HelpBox("TMP 기본 폰트가 없습니다. 기본 폰트를 지정하거나 TMP Essential Resources를 가져오세요.", MessageType.Warning);
                if (GUILayout.Button("TMP Essential Resources 가져오기"))
                {
                    TMP_PackageResourceImporter.ImportResources(true, false, false);
                }
            }
        }

        private void DrawResult(FigmaSettings settings)
        {
            if (!string.IsNullOrEmpty(lastError))
            {
                EditorGUILayout.Space(8f);
                EditorGUILayout.HelpBox(lastError, MessageType.Error);
            }
            if (lastResult == null)
            {
                return;
            }

            EditorGUILayout.Space(8f);
            EditorGUILayout.LabelField("마지막 가져오기", EditorStyles.miniBoldLabel);
            EditorGUILayout.HelpBox($"오브젝트 {lastResult.NodeCount}개, 새 이미지 {lastResult.NewSpriteCount}개", MessageType.None);
            foreach (string warning in lastResult.WarningList)
            {
                EditorGUILayout.HelpBox(warning, MessageType.Warning);
            }

            if (lastResult.MissingFontSet.Count > 0 && GUILayout.Button("누락된 폰트 이름을 폰트 매핑에 추가"))
            {
                settings.AddFontNames(lastResult.MissingFontSet);
                isSettingsOpen = true;
                settingsObject = null;
            }

            if (lastResult.Root != null && GUILayout.Button("가져온 오브젝트 선택"))
            {
                Selection.activeGameObject = lastResult.Root;
                EditorGUIUtility.PingObject(lastResult.Root);
            }
        }

        #endregion

        private async void Import(FigmaLink link)
        {
            FigmaSettings settings = FigmaSettings.instance;
            if (settings.FileKey != null && link.FileKey != settings.FileKey
                && !EditorUtility.DisplayDialog("Figma 가져오기", "프로젝트 Figma 파일과 다른 파일입니다. 그래도 가져올까요?", "가져오기", "취소"))
            {
                return;
            }

            isImporting = true;
            lastError = null;
            lastResult = null;
            repaint();

            try
            {
                RectTransform parent = FigmaImporter.ResolveParent(settings.ReferenceResolution);
                FigmaImporter importer = new FigmaImporter(new FigmaRestSource(new FigmaClient(FigmaSettings.Token)), settings);
                lastResult = await importer.ImportAsync(link, parent);

                Selection.activeGameObject = lastResult.Root;
                EditorGUIUtility.PingObject(lastResult.Root);
                Debug.Log($"[UnityConv] Figma {link.NodeId} 가져오기 완료: {lastResult.Root.name} (오브젝트 {lastResult.NodeCount}개, 새 이미지 {lastResult.NewSpriteCount}개)");
                foreach (string warning in lastResult.WarningList)
                {
                    Debug.LogWarning($"[UnityConv] {warning}");
                }
            }
            catch (FigmaException e)
            {
                lastError = e.Message;
            }
            catch (Exception e)
            {
                lastError = $"가져오기 실패: {e.Message}";
                Debug.LogException(e);
            }
            finally
            {
                isImporting = false;
                repaint();
            }
        }
    }
}

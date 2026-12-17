using System;
using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace UnityConv.UI.EditorTools
{
    /// <summary>
    /// 프로젝트 공용 Figma 설정 (ProjectSettings에 저장, git으로 팀과 공유). 토큰은 개인 값이라 EditorPrefs에 따로 둠
    /// </summary>
    [FilePath("ProjectSettings/UnityConvFigmaSettings.asset", FilePathAttribute.Location.ProjectFolder)]
    internal sealed class FigmaSettings : ScriptableSingleton<FigmaSettings>
    {
        [Serializable]
        public class FontMapping
        {
            [Tooltip("Figma 폰트 이름 + 스타일 (예: Pretendard Bold)")]
            public string FontName;
            public TMP_FontAsset FontAsset;
        }

        private const string TokenKey = "UnityConv.FigmaToken";

        [SerializeField] private string fileUrl = string.Empty;
        [SerializeField] private string spriteFolder = "Assets/Figma/Sprites";
        [SerializeField, Range(1f, 4f)] private float renderScale = 2f;
        [SerializeField] private Vector2 referenceResolution = new Vector2(1920f, 1080f);
        [SerializeField] private TMP_FontAsset defaultFont;
        [SerializeField] private List<FontMapping> fontMappingList = new List<FontMapping>();

        /// <summary>
        /// 설정 저장 뒤 (UnityConv 창이 Claude용 설정 요약 JSON을 다시 씀)
        /// </summary>
        public static event Action Saved;

        public static bool HasToken => !string.IsNullOrEmpty(EditorPrefs.GetString(TokenKey, string.Empty));

        public static string Token
        {
            get => EditorPrefs.GetString(TokenKey, string.Empty);
            set
            {
                EditorPrefs.SetString(TokenKey, value ?? string.Empty);
                Saved?.Invoke();
            }
        }

        public string FileUrl
        {
            get => fileUrl;
            set => fileUrl = value ?? string.Empty;
        }

        public string FileKey => FigmaLink.ParseFileKey(fileUrl);
        public string SpriteFolder => string.IsNullOrWhiteSpace(spriteFolder) ? "Assets/Figma/Sprites" : spriteFolder.TrimEnd('/');
        public float RenderScale => Mathf.Clamp(renderScale, 1f, 4f);
        public Vector2 ReferenceResolution => referenceResolution;
        public string DefaultFontPath => defaultFont != null ? AssetDatabase.GetAssetPath(defaultFont) : null;
        public static string SettingsPath => GetFilePath();

        private void OnEnable()
        {
            // ScriptableSingleton은 기본이 NotEditable이라 SerializedObject로 편집하려면 해제
            hideFlags &= ~HideFlags.NotEditable;
        }

        public void SaveSettings()
        {
            Save(true);
            Saved?.Invoke();
        }

        /// <summary>
        /// "Pretendard Bold" 같은 이름으로 매핑된 폰트, 없으면 null
        /// </summary>
        public TMP_FontAsset FindFont(string fontName)
        {
            foreach (FontMapping mapping in fontMappingList)
            {
                if (mapping != null && mapping.FontAsset != null && string.Equals(mapping.FontName?.Trim(), fontName, StringComparison.OrdinalIgnoreCase))
                {
                    return mapping.FontAsset;
                }
            }
            return null;
        }

        /// <summary>
        /// 매핑이 없을 때 쓰는 폰트 (설정 기본 폰트 → TMP 기본 폰트)
        /// </summary>
        public TMP_FontAsset GetFallbackFont()
        {
            if (defaultFont != null)
            {
                return defaultFont;
            }
            // TMP Essential Resources가 없으면 TMP_Settings가 null 예외를 냄
            try
            {
                return TMP_Settings.defaultFontAsset;
            }
            catch (NullReferenceException)
            {
                return null;
            }
        }

        /// <summary>
        /// (Figma 폰트 이름, 폰트 에셋 경로) 목록, 에셋이 없으면 경로는 null
        /// </summary>
        public List<KeyValuePair<string, string>> GetFontPathList()
        {
            List<KeyValuePair<string, string>> pathList = new List<KeyValuePair<string, string>>();
            foreach (FontMapping mapping in fontMappingList)
            {
                if (mapping != null)
                {
                    pathList.Add(new KeyValuePair<string, string>(mapping.FontName, mapping.FontAsset != null ? AssetDatabase.GetAssetPath(mapping.FontAsset) : null));
                }
            }
            return pathList;
        }

        public void AddFontNames(IEnumerable<string> fontNameList)
        {
            foreach (string fontName in fontNameList)
            {
                if (!fontMappingList.Exists(mapping => mapping != null && string.Equals(mapping.FontName, fontName, StringComparison.OrdinalIgnoreCase)))
                {
                    fontMappingList.Add(new FontMapping { FontName = fontName });
                }
            }
            SaveSettings();
        }
    }
}

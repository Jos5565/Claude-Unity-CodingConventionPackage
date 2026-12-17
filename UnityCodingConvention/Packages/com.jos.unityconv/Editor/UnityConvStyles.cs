using UnityEditor;
using UnityEngine;

namespace UnityConv.Editor
{
    /// <summary>
    /// UnityConv 창 스타일 (Pro / Personal 스킨별 색), 도메인 리로드 뒤 텍스처가 사라지면 다시 만듦
    /// </summary>
    internal static class UnityConvStyles
    {
        public static readonly Color Accent = new Color32(0, 135, 200, 255);
        public static readonly Color Ok = new Color32(46, 175, 98, 255);
        public static readonly Color Warn = new Color32(230, 160, 40, 255);
        public static readonly Color Off = new Color32(140, 140, 140, 255);

        private static Texture2D cardTexture;
        private static Texture2D headerTexture;
        private static GUIStyle card;
        private static GUIStyle header;
        private static GUIStyle title;
        private static GUIStyle subtitle;
        private static GUIStyle versionPill;
        private static GUIStyle sectionTitle;
        private static GUIStyle sectionHeader;
        private static GUIStyle rowLabel;
        private static GUIStyle rowValue;
        private static GUIStyle dot;
        private static GUIStyle muted;
        private static GUIStyle pageTitle;

        public static Color CardColor => EditorGUIUtility.isProSkin ? new Color32(48, 48, 52, 255) : new Color32(232, 232, 236, 255);
        public static Color HeaderColor => EditorGUIUtility.isProSkin ? new Color32(30, 18, 70, 255) : new Color32(40, 6, 107, 255);
        public static Color MutedColor => EditorGUIUtility.isProSkin ? new Color32(150, 150, 155, 255) : new Color32(105, 105, 110, 255);
        public static Color LineColor => EditorGUIUtility.isProSkin ? new Color32(70, 70, 76, 255) : new Color32(205, 205, 210, 255);

        public static GUIStyle Card => Ensure(ref card, () => new GUIStyle
        {
            normal = { background = GetTexture(ref cardTexture, CardColor) },
            padding = new RectOffset(14, 12, 10, 12),
            margin = new RectOffset(8, 8, 4, 6)
        });

        public static GUIStyle Header => Ensure(ref header, () => new GUIStyle
        {
            normal = { background = GetTexture(ref headerTexture, HeaderColor) },
            padding = new RectOffset(16, 16, 12, 12),
            margin = new RectOffset(0, 0, 0, 6)
        });

        public static GUIStyle Title => Ensure(ref title, () => new GUIStyle(EditorStyles.boldLabel)
        {
            fontSize = 18,
            normal = { textColor = Color.white }
        });

        public static GUIStyle Subtitle => Ensure(ref subtitle, () => new GUIStyle(EditorStyles.miniLabel)
        {
            wordWrap = true,
            normal = { textColor = new Color(1f, 1f, 1f, 0.7f) }
        });

        public static GUIStyle VersionPill => Ensure(ref versionPill, () => new GUIStyle(EditorStyles.miniBoldLabel)
        {
            alignment = TextAnchor.MiddleCenter,
            padding = new RectOffset(8, 8, 2, 2),
            normal = { textColor = new Color32(138, 201, 230, 255) }
        });

        public static GUIStyle SectionTitle => Ensure(ref sectionTitle, () => new GUIStyle(EditorStyles.boldLabel)
        {
            fontSize = 13
        });

        public static GUIStyle SectionHeader => Ensure(ref sectionHeader, () => new GUIStyle(EditorStyles.boldLabel)
        {
            fontSize = 13,
            padding = new RectOffset(0, 0, 2, 2)
        });

        public static GUIStyle RowLabel => Ensure(ref rowLabel, () => new GUIStyle(EditorStyles.label)
        {
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleLeft
        });

        public static GUIStyle RowValue => Ensure(ref rowValue, () => new GUIStyle(EditorStyles.label)
        {
            alignment = TextAnchor.MiddleLeft,
            clipping = TextClipping.Clip
        });

        public static GUIStyle Dot => Ensure(ref dot, () => new GUIStyle(EditorStyles.label)
        {
            fontSize = 12,
            alignment = TextAnchor.MiddleCenter
        });

        public static GUIStyle Muted => Ensure(ref muted, () => new GUIStyle(EditorStyles.miniLabel)
        {
            wordWrap = true,
            normal = { textColor = MutedColor }
        });

        public static GUIStyle PageTitle => Ensure(ref pageTitle, () => new GUIStyle(EditorStyles.boldLabel)
        {
            fontSize = 14,
            wordWrap = true
        });

        /// <summary>
        /// 카드 왼쪽 강조선 (BeginVertical(Card) 영역에 그림)
        /// </summary>
        public static void DrawAccentBar(Rect cardRect, Color color)
        {
            EditorGUI.DrawRect(new Rect(cardRect.x, cardRect.y, 3f, cardRect.height), color);
        }

        public static void DrawLine()
        {
            Rect rect = GUILayoutUtility.GetRect(1f, 1f, GUILayout.ExpandWidth(true));
            rect.y += 4f;
            EditorGUI.DrawRect(rect, LineColor);
            GUILayout.Space(8f);
        }

        /// <summary>
        /// 상태 점 (색으로 정상 / 주의 / 꺼짐)
        /// </summary>
        public static void DrawDot(Color color)
        {
            Color previous = GUI.contentColor;
            GUI.contentColor = color;
            GUILayout.Label("●", Dot, GUILayout.Width(16f), GUILayout.Height(20f));
            GUI.contentColor = previous;
        }

        private static GUIStyle Ensure(ref GUIStyle style, System.Func<GUIStyle> create)
        {
            // 스킨이 바뀌거나 리로드로 배경 텍스처가 사라지면 다시 만듦
            if (style == null || (style.normal.background == null && (style == card || style == header)))
            {
                style = create();
            }
            return style;
        }

        private static Texture2D GetTexture(ref Texture2D texture, Color color)
        {
            if (texture == null)
            {
                texture = new Texture2D(1, 1) { hideFlags = HideFlags.HideAndDontSave };
            }
            texture.SetPixel(0, 0, color);
            texture.Apply();
            return texture;
        }
    }
}

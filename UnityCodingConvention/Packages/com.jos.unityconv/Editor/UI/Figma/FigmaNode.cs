using System.Collections.Generic;
using UnityEngine;

namespace UnityConv.UI.EditorTools
{
    /// <summary>
    /// Figma 노드 JSON에서 가져오기에 쓰는 값만 읽은 트리 (좌표는 Figma 캔버스 기준, y 아래 방향)
    /// </summary>
    internal sealed class FigmaNode
    {
        private static readonly HashSet<string> VectorTypeSet = new HashSet<string>
        {
            "VECTOR", "LINE", "STAR", "POLYGON", "REGULAR_POLYGON", "BOOLEAN_OPERATION"
        };

        private static readonly HashSet<string> EffectTypeSet = new HashSet<string>
        {
            "DROP_SHADOW", "INNER_SHADOW", "LAYER_BLUR", "BACKGROUND_BLUR"
        };

        public string Id;
        public string Name;
        public string Type;
        public bool Visible;
        public float Opacity;
        public float Rotation;
        public Rect Bounds;
        public Rect RenderBounds;
        public List<FigmaPaint> FillList = new List<FigmaPaint>();
        public List<FigmaPaint> StrokeList = new List<FigmaPaint>();
        public float StrokeWeight;
        public Vector4 SideStrokeWeights; // top, right, bottom, left
        public bool HasSideStrokes;
        public float CornerRadius;
        public bool ClipsContent;
        public bool HasEffect;
        public string ConstraintHorizontal;
        public string ConstraintVertical;
        public string LayoutMode;
        public string LayoutSizingHorizontal;
        public string LayoutSizingVertical;
        public string LayoutPositioning;
        public string Characters;
        public Dictionary<string, object> Style;
        public List<object> CharacterStyleOverrides;
        public Dictionary<string, object> StyleOverrideTable;
        public FigmaNode Parent;
        public List<FigmaNode> ChildList = new List<FigmaNode>();

        public bool IsText => Type == "TEXT";
        public bool IsVector => VectorTypeSet.Contains(Type);
        public bool HasChildren => ChildList.Count > 0;

        public static FigmaNode Create(Dictionary<string, object> json, FigmaNode parent)
        {
            FigmaNode node = new FigmaNode
            {
                Id = json.GetString("id"),
                Name = json.GetString("name", "Node"),
                Type = json.GetString("type", "FRAME"),
                Visible = json.GetBool("visible", true),
                Opacity = json.GetFloat("opacity", 1f),
                Rotation = json.GetFloat("rotation"),
                StrokeWeight = json.GetFloat("strokeWeight"),
                ClipsContent = json.GetBool("clipsContent"),
                LayoutMode = json.GetString("layoutMode", "NONE"),
                LayoutSizingHorizontal = json.GetString("layoutSizingHorizontal", "FIXED"),
                LayoutSizingVertical = json.GetString("layoutSizingVertical", "FIXED"),
                LayoutPositioning = json.GetString("layoutPositioning", "AUTO"),
                Characters = json.GetString("characters"),
                Style = json.GetDict("style"),
                CharacterStyleOverrides = json.GetList("characterStyleOverrides"),
                StyleOverrideTable = json.GetDict("styleOverrideTable"),
                Parent = parent
            };

            node.Bounds = ReadRect(json.GetDict("absoluteBoundingBox"));
            Dictionary<string, object> renderBounds = json.GetDict("absoluteRenderBounds");
            node.RenderBounds = renderBounds != null ? ReadRect(renderBounds) : node.Bounds;

            ReadPaints(json.GetList("fills"), node.FillList);
            ReadPaints(json.GetList("strokes"), node.StrokeList);

            Dictionary<string, object> sides = json.GetDict("individualStrokeWeights");
            if (sides != null)
            {
                node.SideStrokeWeights = new Vector4(sides.GetFloat("top"), sides.GetFloat("right"), sides.GetFloat("bottom"), sides.GetFloat("left"));
                Vector4 w = node.SideStrokeWeights;
                node.HasSideStrokes = !(Mathf.Approximately(w.x, w.y) && Mathf.Approximately(w.x, w.z) && Mathf.Approximately(w.x, w.w));
                node.StrokeWeight = Mathf.Max(Mathf.Max(w.x, w.y), Mathf.Max(w.z, w.w));
            }

            node.CornerRadius = json.GetFloat("cornerRadius");
            List<object> radii = json.GetList("rectangleCornerRadii");
            if (radii != null)
            {
                // RoundImage는 반지름 하나라 가장 큰 값 사용 (위쪽만 둥근 막대 등은 근사)
                foreach (object radius in radii)
                {
                    if (radius is double value)
                    {
                        node.CornerRadius = Mathf.Max(node.CornerRadius, (float)value);
                    }
                }
            }

            Dictionary<string, object> constraints = json.GetDict("constraints");
            node.ConstraintHorizontal = constraints.GetString("horizontal", "LEFT");
            node.ConstraintVertical = constraints.GetString("vertical", "TOP");

            List<object> effects = json.GetList("effects");
            if (effects != null)
            {
                foreach (object item in effects)
                {
                    if (item is Dictionary<string, object> effect && effect.GetBool("visible", true) && EffectTypeSet.Contains(effect.GetString("type")))
                    {
                        node.HasEffect = true;
                    }
                }
            }

            List<object> children = json.GetList("children");
            if (children != null)
            {
                foreach (object child in children)
                {
                    if (child is Dictionary<string, object> childJson)
                    {
                        node.ChildList.Add(Create(childJson, node));
                    }
                }
            }
            return node;
        }

        /// <summary>
        /// 맨 위(목록의 마지막) 보이는 칠 중 type이 맞는 것
        /// </summary>
        public static FigmaPaint GetTopPaint(List<FigmaPaint> paintList, string type)
        {
            for (int i = paintList.Count - 1; i >= 0; i--)
            {
                if (paintList[i].Visible && paintList[i].Type == type)
                {
                    return paintList[i];
                }
            }
            return null;
        }

        public static bool HasGradient(List<FigmaPaint> paintList)
        {
            foreach (FigmaPaint paint in paintList)
            {
                if (paint.Visible && paint.IsGradient)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// 텍스트에서 가장 많은 글자가 쓰는 스타일 (TMP 한 컴포넌트는 스타일 하나라 혼합 스타일은 대표값으로)
        /// </summary>
        public Dictionary<string, object> GetDominantStyle(out List<FigmaPaint> fillList)
        {
            fillList = FillList;
            Dictionary<string, object> baseStyle = Style ?? new Dictionary<string, object>();
            if (CharacterStyleOverrides == null || CharacterStyleOverrides.Count == 0 || StyleOverrideTable == null)
            {
                return baseStyle;
            }

            int length = Characters != null ? Characters.Length : 0;
            Dictionary<string, int> countMap = new Dictionary<string, int>();
            for (int i = 0; i < length; i++)
            {
                string styleId = i < CharacterStyleOverrides.Count && CharacterStyleOverrides[i] is double id ? ((int)id).ToString() : "0";
                countMap.TryGetValue(styleId, out int count);
                countMap[styleId] = count + 1;
            }

            string dominantId = "0";
            int maxCount = -1;
            foreach (KeyValuePair<string, int> pair in countMap)
            {
                if (pair.Value > maxCount)
                {
                    dominantId = pair.Key;
                    maxCount = pair.Value;
                }
            }

            Dictionary<string, object> overrideStyle = StyleOverrideTable.GetDict(dominantId);
            if (dominantId == "0" || overrideStyle == null)
            {
                return baseStyle;
            }

            Dictionary<string, object> merged = new Dictionary<string, object>(baseStyle);
            foreach (KeyValuePair<string, object> pair in overrideStyle)
            {
                merged[pair.Key] = pair.Value;
            }

            List<object> overrideFills = overrideStyle.GetList("fills");
            if (overrideFills != null)
            {
                fillList = new List<FigmaPaint>();
                ReadPaints(overrideFills, fillList);
            }
            return merged;
        }

        /// <summary>
        /// 자식이 모두 벡터 도형인 그룹 (아이콘 등), 텍스트가 없으면 한 장의 이미지로 받음
        /// </summary>
        public bool IsVectorGroup()
        {
            if (!HasChildren)
            {
                return false;
            }
            foreach (FigmaNode child in ChildList)
            {
                if (child.IsText)
                {
                    return false;
                }
                if (child.HasChildren ? !child.IsVectorGroup() : !child.IsVector && child.Type != "ELLIPSE")
                {
                    return false;
                }
            }
            return true;
        }

        private static Rect ReadRect(Dictionary<string, object> json)
        {
            if (json == null)
            {
                return Rect.zero;
            }
            return new Rect(json.GetFloat("x"), json.GetFloat("y"), json.GetFloat("width"), json.GetFloat("height"));
        }

        private static void ReadPaints(List<object> json, List<FigmaPaint> paintList)
        {
            if (json == null)
            {
                return;
            }
            foreach (object item in json)
            {
                if (item is Dictionary<string, object> paint)
                {
                    paintList.Add(FigmaPaint.Create(paint));
                }
            }
        }
    }

    internal sealed class FigmaPaint
    {
        public string Type;
        public bool Visible;
        public Color Color;
        public string ImageRef;

        public bool IsGradient => Type != null && Type.StartsWith("GRADIENT");

        public static FigmaPaint Create(Dictionary<string, object> json)
        {
            FigmaPaint paint = new FigmaPaint
            {
                Type = json.GetString("type"),
                Visible = json.GetBool("visible", true),
                ImageRef = json.GetString("imageRef")
            };

            float opacity = json.GetFloat("opacity", 1f);
            Dictionary<string, object> color = json.GetDict("color");
            if (color == null)
            {
                // 그라디언트는 첫 색으로 근사
                List<object> stops = json.GetList("gradientStops");
                if (stops != null && stops.Count > 0 && stops[0] is Dictionary<string, object> stop)
                {
                    color = stop.GetDict("color");
                }
            }
            paint.Color = color != null
                ? new Color(color.GetFloat("r"), color.GetFloat("g"), color.GetFloat("b"), color.GetFloat("a", 1f) * opacity)
                : new Color(1f, 1f, 1f, opacity);
            return paint;
        }
    }
}

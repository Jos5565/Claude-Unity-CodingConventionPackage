using System.Collections.Generic;

namespace UnityConv.UI.EditorTools
{
    /// <summary>
    /// Claude가 Figma MCP(use_figma)로 만든 압축 노드 JSON("format": "uc1")을 REST 노드 형식으로 펼침
    /// 응답 크기 제한(64KB) 때문에 키를 줄이고 스타일, 칠은 표로 묶음. 직렬화 스크립트는 스킬 폴더의 figma-serializer.js
    /// </summary>
    internal static class FigmaCompact
    {
        public const string FormatName = "uc1";

        public static bool IsCompact(Dictionary<string, object> json)
        {
            return json != null && json.GetString("format") == FormatName;
        }

        public static Dictionary<string, object> Expand(Dictionary<string, object> json)
        {
            List<object> styleList = json.GetList("styles") ?? new List<object>();
            List<object> paintList = json.GetList("paints") ?? new List<object>();
            return ExpandNode(json.GetDict("root"), styleList, paintList);
        }

        private static Dictionary<string, object> ExpandNode(Dictionary<string, object> node, List<object> styleList, List<object> paintList)
        {
            Dictionary<string, object> result = new Dictionary<string, object>
            {
                ["id"] = node.GetString("i"),
                ["name"] = node.GetString("n", "Node"),
                ["type"] = node.GetString("t", "FRAME")
            };

            if (node.ContainsKey("v")) result["visible"] = false;
            Copy(node, "o", result, "opacity");
            Copy(node, "r", result, "rotation");
            Copy(node, "c", result, "characters");
            Copy(node, "lm", result, "layoutMode");
            Copy(node, "sh", result, "layoutSizingHorizontal");
            Copy(node, "sv", result, "layoutSizingVertical");
            if (node.ContainsKey("lp")) result["layoutPositioning"] = "ABSOLUTE";
            if (node.ContainsKey("cl")) result["clipsContent"] = true;

            result["absoluteBoundingBox"] = ToRect(node.GetList("b"));
            if (node.GetList("rb") != null) result["absoluteRenderBounds"] = ToRect(node.GetList("rb"));

            List<object> constraints = node.GetList("k");
            if (constraints != null && constraints.Count == 2)
            {
                result["constraints"] = new Dictionary<string, object> { ["horizontal"] = constraints[0], ["vertical"] = constraints[1] };
            }

            result["fills"] = GetPaints(node, "f", paintList);
            result["strokes"] = GetPaints(node, "st", paintList);
            if (node.TryGetValue("sw", out object strokeWeight))
            {
                if (strokeWeight is List<object> sides && sides.Count == 4)
                {
                    result["individualStrokeWeights"] = new Dictionary<string, object> { ["top"] = sides[0], ["right"] = sides[1], ["bottom"] = sides[2], ["left"] = sides[3] };
                }
                else
                {
                    result["strokeWeight"] = strokeWeight;
                }
            }

            if (node.TryGetValue("cr", out object radius))
            {
                if (radius is List<object>) result["rectangleCornerRadii"] = radius;
                else result["cornerRadius"] = radius;
            }

            List<object> effects = node.GetList("e");
            if (effects != null)
            {
                List<object> effectList = new List<object>();
                foreach (object effect in effects)
                {
                    effectList.Add(new Dictionary<string, object> { ["type"] = effect, ["visible"] = true });
                }
                result["effects"] = effectList;
            }

            if (node.TryGetValue("s", out object styleIndex) && styleIndex is double styleValue && (int)styleValue < styleList.Count)
            {
                result["style"] = styleList[(int)styleValue];
            }

            List<object> childList = new List<object>();
            List<object> children = node.GetList("ch");
            if (children != null)
            {
                foreach (object child in children)
                {
                    if (child is Dictionary<string, object> childNode)
                    {
                        childList.Add(ExpandNode(childNode, styleList, paintList));
                    }
                }
            }
            result["children"] = childList;
            return result;
        }

        private static void Copy(Dictionary<string, object> source, string sourceKey, Dictionary<string, object> target, string targetKey)
        {
            if (source.TryGetValue(sourceKey, out object value))
            {
                target[targetKey] = value;
            }
        }

        private static List<object> GetPaints(Dictionary<string, object> node, string key, List<object> paintList)
        {
            if (node.TryGetValue(key, out object index) && index is double value && (int)value < paintList.Count && paintList[(int)value] is List<object> paints)
            {
                return paints;
            }
            return new List<object>();
        }

        private static Dictionary<string, object> ToRect(List<object> values)
        {
            if (values == null || values.Count != 4)
            {
                return null;
            }
            return new Dictionary<string, object> { ["x"] = values[0], ["y"] = values[1], ["width"] = values[2], ["height"] = values[3] };
        }
    }
}

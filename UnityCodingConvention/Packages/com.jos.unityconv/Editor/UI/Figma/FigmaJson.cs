using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace UnityConv.UI.EditorTools
{
    /// <summary>
    /// Figma REST 응답용 최소 JSON 파서 (object → Dictionary, array → List, number → double)
    /// JsonUtility는 중첩 깊이 10 제한과 타입별로 다른 노드 필드 때문에 쓰지 않음
    /// </summary>
    internal static class FigmaJson
    {
        public static object Parse(string json)
        {
            Parser parser = new Parser(json);
            object value = parser.ParseValue();
            parser.SkipWhitespace();
            if (!parser.IsEnd)
            {
                throw new FormatException($"JSON 끝에 남은 문자가 있습니다 (위치 {parser.Position})");
            }
            return value;
        }

        #region Accessors

        public static Dictionary<string, object> GetDict(this Dictionary<string, object> dict, string key)
        {
            return dict != null && dict.TryGetValue(key, out object value) ? value as Dictionary<string, object> : null;
        }

        public static List<object> GetList(this Dictionary<string, object> dict, string key)
        {
            return dict != null && dict.TryGetValue(key, out object value) ? value as List<object> : null;
        }

        public static string GetString(this Dictionary<string, object> dict, string key, string defaultValue = null)
        {
            return dict != null && dict.TryGetValue(key, out object value) && value is string text ? text : defaultValue;
        }

        public static float GetFloat(this Dictionary<string, object> dict, string key, float defaultValue = 0f)
        {
            return dict != null && dict.TryGetValue(key, out object value) && value is double number ? (float)number : defaultValue;
        }

        public static bool GetBool(this Dictionary<string, object> dict, string key, bool defaultValue = false)
        {
            return dict != null && dict.TryGetValue(key, out object value) && value is bool flag ? flag : defaultValue;
        }

        #endregion

        private sealed class Parser
        {
            private readonly string text;
            private int position;

            public Parser(string json)
            {
                text = json ?? string.Empty;
            }

            public int Position => position;
            public bool IsEnd => position >= text.Length;

            public object ParseValue()
            {
                SkipWhitespace();
                if (IsEnd)
                {
                    throw new FormatException("JSON이 예상보다 일찍 끝났습니다");
                }

                char c = text[position];
                switch (c)
                {
                    case '{': return ParseObject();
                    case '[': return ParseArray();
                    case '"': return ParseString();
                    case 't': Expect("true"); return true;
                    case 'f': Expect("false"); return false;
                    case 'n': Expect("null"); return null;
                    default: return ParseNumber();
                }
            }

            public void SkipWhitespace()
            {
                while (position < text.Length && char.IsWhiteSpace(text[position]))
                {
                    position++;
                }
            }

            private Dictionary<string, object> ParseObject()
            {
                Dictionary<string, object> dict = new Dictionary<string, object>();
                position++; // {
                SkipWhitespace();
                if (Peek() == '}')
                {
                    position++;
                    return dict;
                }

                while (true)
                {
                    SkipWhitespace();
                    string key = ParseString();
                    SkipWhitespace();
                    Consume(':');
                    dict[key] = ParseValue();
                    SkipWhitespace();
                    char c = Next();
                    if (c == '}')
                    {
                        return dict;
                    }
                    if (c != ',')
                    {
                        throw new FormatException($"',' 또는 '}}'가 필요합니다 (위치 {position})");
                    }
                }
            }

            private List<object> ParseArray()
            {
                List<object> list = new List<object>();
                position++; // [
                SkipWhitespace();
                if (Peek() == ']')
                {
                    position++;
                    return list;
                }

                while (true)
                {
                    list.Add(ParseValue());
                    SkipWhitespace();
                    char c = Next();
                    if (c == ']')
                    {
                        return list;
                    }
                    if (c != ',')
                    {
                        throw new FormatException($"',' 또는 ']'가 필요합니다 (위치 {position})");
                    }
                }
            }

            private string ParseString()
            {
                Consume('"');
                StringBuilder builder = new StringBuilder();
                while (true)
                {
                    char c = Next();
                    if (c == '"')
                    {
                        return builder.ToString();
                    }
                    if (c != '\\')
                    {
                        builder.Append(c);
                        continue;
                    }

                    char escape = Next();
                    switch (escape)
                    {
                        case '"': builder.Append('"'); break;
                        case '\\': builder.Append('\\'); break;
                        case '/': builder.Append('/'); break;
                        case 'b': builder.Append('\b'); break;
                        case 'f': builder.Append('\f'); break;
                        case 'n': builder.Append('\n'); break;
                        case 'r': builder.Append('\r'); break;
                        case 't': builder.Append('\t'); break;
                        case 'u':
                            if (position + 4 > text.Length)
                            {
                                throw new FormatException("잘못된 유니코드 이스케이프");
                            }
                            builder.Append((char)int.Parse(text.Substring(position, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture));
                            position += 4;
                            break;
                        default:
                            throw new FormatException($"알 수 없는 이스케이프 \\{escape} (위치 {position})");
                    }
                }
            }

            private double ParseNumber()
            {
                int start = position;
                while (position < text.Length && "+-0123456789.eE".IndexOf(text[position]) >= 0)
                {
                    position++;
                }
                if (start == position)
                {
                    throw new FormatException($"알 수 없는 값 '{text[position]}' (위치 {position})");
                }
                return double.Parse(text.Substring(start, position - start), NumberStyles.Float, CultureInfo.InvariantCulture);
            }

            private void Expect(string word)
            {
                if (string.CompareOrdinal(text, position, word, 0, word.Length) != 0)
                {
                    throw new FormatException($"'{word}'가 필요합니다 (위치 {position})");
                }
                position += word.Length;
            }

            private void Consume(char expected)
            {
                if (Next() != expected)
                {
                    throw new FormatException($"'{expected}'가 필요합니다 (위치 {position - 1})");
                }
            }

            private char Peek()
            {
                return IsEnd ? '\0' : text[position];
            }

            private char Next()
            {
                if (IsEnd)
                {
                    throw new FormatException("JSON이 예상보다 일찍 끝났습니다");
                }
                return text[position++];
            }
        }
    }
}

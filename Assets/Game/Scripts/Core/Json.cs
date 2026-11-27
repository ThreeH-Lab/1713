using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Game.Core
{
    public sealed class JsonException : Exception
    {
        public JsonException(string message) : base(message) { }
    }

    /// <summary>
    /// Small JSON reader. Objects become Dictionary&lt;string, object&gt;, arrays List&lt;object&gt;,
    /// numbers double, plus string, bool and null. Used instead of JsonUtility because the
    /// data files use top-level arrays, keyed objects and keys such as "if" and "do".
    /// </summary>
    public static class Json
    {
        public static object Parse(string text)
        {
            if (text == null) throw new JsonException("JSON 내용이 비어 있다.");
            var reader = new Reader(text);
            reader.SkipWhitespace();
            object value = reader.ReadValue();
            reader.SkipWhitespace();
            if (!reader.AtEnd) throw reader.Error("값이 끝난 뒤에 글자가 더 있다");
            return value;
        }

        sealed class Reader
        {
            readonly string s;
            int i;

            public Reader(string text)
            {
                s = text;
                i = text.Length > 0 && text[0] == '﻿' ? 1 : 0;
            }

            public bool AtEnd => i >= s.Length;

            public JsonException Error(string message)
            {
                int line = 1;
                for (int k = 0; k < i && k < s.Length; k++)
                    if (s[k] == '\n') line++;
                return new JsonException($"{message} ({line}번째 줄)");
            }

            public void SkipWhitespace()
            {
                while (i < s.Length && (s[i] == ' ' || s[i] == '\t' || s[i] == '\n' || s[i] == '\r')) i++;
            }

            public object ReadValue()
            {
                if (AtEnd) throw Error("값이 있어야 할 자리에서 파일이 끝났다");
                char c = s[i];
                if (c == '{') return ReadObject();
                if (c == '[') return ReadArray();
                if (c == '"') return ReadString();
                if (c == '-' || (c >= '0' && c <= '9')) return ReadNumber();
                if (Match("true")) return true;
                if (Match("false")) return false;
                if (Match("null")) return null;
                throw Error($"알 수 없는 글자 '{c}'");
            }

            bool Match(string word)
            {
                if (string.CompareOrdinal(s, i, word, 0, word.Length) != 0) return false;
                i += word.Length;
                return true;
            }

            Dictionary<string, object> ReadObject()
            {
                var result = new Dictionary<string, object>();
                i++;
                SkipWhitespace();
                if (!AtEnd && s[i] == '}') { i++; return result; }
                while (true)
                {
                    SkipWhitespace();
                    if (AtEnd || s[i] != '"') throw Error("키는 큰따옴표로 시작해야 한다");
                    string key = ReadString();
                    SkipWhitespace();
                    if (AtEnd || s[i] != ':') throw Error($"키 \"{key}\" 뒤에 ':'이 없다");
                    i++;
                    SkipWhitespace();
                    if (result.ContainsKey(key)) throw Error($"키 \"{key}\"가 두 번 나온다");
                    result[key] = ReadValue();
                    SkipWhitespace();
                    if (AtEnd) throw Error("'}'가 없다");
                    if (s[i] == ',') { i++; continue; }
                    if (s[i] == '}') { i++; return result; }
                    throw Error("',' 또는 '}'가 있어야 한다");
                }
            }

            List<object> ReadArray()
            {
                var result = new List<object>();
                i++;
                SkipWhitespace();
                if (!AtEnd && s[i] == ']') { i++; return result; }
                while (true)
                {
                    SkipWhitespace();
                    result.Add(ReadValue());
                    SkipWhitespace();
                    if (AtEnd) throw Error("']'가 없다");
                    if (s[i] == ',') { i++; continue; }
                    if (s[i] == ']') { i++; return result; }
                    throw Error("',' 또는 ']'가 있어야 한다");
                }
            }

            string ReadString()
            {
                var sb = new StringBuilder();
                i++;
                while (true)
                {
                    if (AtEnd) throw Error("문자열이 닫히지 않았다");
                    char c = s[i++];
                    if (c == '"') return sb.ToString();
                    if (c != '\\') { sb.Append(c); continue; }
                    if (AtEnd) throw Error("문자열이 닫히지 않았다");
                    char e = s[i++];
                    switch (e)
                    {
                        case '"': sb.Append('"'); break;
                        case '\\': sb.Append('\\'); break;
                        case '/': sb.Append('/'); break;
                        case 'b': sb.Append('\b'); break;
                        case 'f': sb.Append('\f'); break;
                        case 'n': sb.Append('\n'); break;
                        case 'r': sb.Append('\r'); break;
                        case 't': sb.Append('\t'); break;
                        case 'u':
                            if (i + 4 > s.Length ||
                                !ushort.TryParse(s.Substring(i, 4), NumberStyles.HexNumber,
                                    CultureInfo.InvariantCulture, out ushort code))
                                throw Error("\\u 뒤에는 16진수 네 자리가 와야 한다");
                            sb.Append((char)code);
                            i += 4;
                            break;
                        default: throw Error($"알 수 없는 이스케이프 '\\{e}'");
                    }
                }
            }

            double ReadNumber()
            {
                int start = i;
                while (i < s.Length && "+-0123456789.eE".IndexOf(s[i]) >= 0) i++;
                if (!double.TryParse(s.Substring(start, i - start), NumberStyles.Float,
                        CultureInfo.InvariantCulture, out double value))
                    throw Error("숫자를 읽을 수 없다");
                return value;
            }
        }
    }
}

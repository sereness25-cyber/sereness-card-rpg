// 小さな JSON 読みこみ（Unity の JsonUtility は辞書を読めないので自前）
// 読んだ結果は Dictionary<string, object> / List<object> / double / string / bool / null
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Sereness
{
    public static class Json
    {
        public static object Parse(string s)
        {
            int i = 0;
            var v = Value(s, ref i);
            return v;
        }

        static void Ws(string s, ref int i)
        {
            while (i < s.Length && char.IsWhiteSpace(s[i])) i++;
        }

        static object Value(string s, ref int i)
        {
            Ws(s, ref i);
            if (i >= s.Length) return null;
            char c = s[i];
            if (c == '{') return Obj(s, ref i);
            if (c == '[') return Arr(s, ref i);
            if (c == '"') return Str(s, ref i);
            if (c == 't' && string.CompareOrdinal(s, i, "true", 0, 4) == 0) { i += 4; return true; }
            if (c == 'f' && string.CompareOrdinal(s, i, "false", 0, 5) == 0) { i += 5; return false; }
            if (c == 'n' && string.CompareOrdinal(s, i, "null", 0, 4) == 0) { i += 4; return null; }
            return Num(s, ref i);
        }

        static Dictionary<string, object> Obj(string s, ref int i)
        {
            var d = new Dictionary<string, object>();
            i++; Ws(s, ref i);
            if (i < s.Length && s[i] == '}') { i++; return d; }
            while (i < s.Length)
            {
                Ws(s, ref i);
                string k = Str(s, ref i);
                Ws(s, ref i);
                i++; // :
                d[k] = Value(s, ref i);
                Ws(s, ref i);
                if (i < s.Length && s[i] == ',') { i++; continue; }
                i++; // }
                break;
            }
            return d;
        }

        static List<object> Arr(string s, ref int i)
        {
            var l = new List<object>();
            i++; Ws(s, ref i);
            if (i < s.Length && s[i] == ']') { i++; return l; }
            while (i < s.Length)
            {
                l.Add(Value(s, ref i));
                Ws(s, ref i);
                if (i < s.Length && s[i] == ',') { i++; continue; }
                i++; // ]
                break;
            }
            return l;
        }

        static string Str(string s, ref int i)
        {
            var sb = new StringBuilder();
            i++; // "
            while (i < s.Length)
            {
                char c = s[i++];
                if (c == '"') break;
                if (c != '\\') { sb.Append(c); continue; }
                char e = s[i++];
                switch (e)
                {
                    case 'n': sb.Append('\n'); break;
                    case 't': sb.Append('\t'); break;
                    case 'r': sb.Append('\r'); break;
                    case 'b': sb.Append('\b'); break;
                    case 'f': sb.Append('\f'); break;
                    case 'u': sb.Append((char)Convert.ToInt32(s.Substring(i, 4), 16)); i += 4; break;
                    default: sb.Append(e); break;
                }
            }
            return sb.ToString();
        }

        static object Num(string s, ref int i)
        {
            int st = i;
            while (i < s.Length && "+-0123456789.eE".IndexOf(s[i]) >= 0) i++;
            double.TryParse(s.Substring(st, i - st), NumberStyles.Float, CultureInfo.InvariantCulture, out double v);
            return v;
        }
    }

    /// <summary>JSON に書き出す（セーブ用）。辞書・リスト・文字・数・true/false・null</summary>
    public static class JsonW
    {
        public static string Write(object v) { var sb = new StringBuilder(); W(sb, v); return sb.ToString(); }
        static void W(StringBuilder sb, object v)
        {
            switch (v)
            {
                case null: sb.Append("null"); break;
                case string s:
                    sb.Append('"');
                    foreach (var c in s)
                    {
                        if (c == '"') sb.Append("\\\""); else if (c == '\\') sb.Append("\\\\"); else if (c == '\n') sb.Append("\\n");
                        else if (c < ' ') sb.Append("\\u").Append(((int)c).ToString("x4")); else sb.Append(c);
                    }
                    sb.Append('"'); break;
                case bool b: sb.Append(b ? "true" : "false"); break;
                case int n: sb.Append(n.ToString(CultureInfo.InvariantCulture)); break;
                case double d: sb.Append(d.ToString("R", CultureInfo.InvariantCulture)); break;
                case System.Collections.IDictionary dic:
                    {
                        sb.Append('{'); bool first = true;
                        foreach (System.Collections.DictionaryEntry kv in dic) { if (!first) sb.Append(','); first = false; W(sb, kv.Key.ToString()); sb.Append(':'); W(sb, kv.Value); }
                        sb.Append('}'); break;
                    }
                case System.Collections.IEnumerable list:
                    {
                        sb.Append('['); bool first = true;
                        foreach (var x in list) { if (!first) sb.Append(','); first = false; W(sb, x); }
                        sb.Append(']'); break;
                    }
                default: sb.Append(Convert.ToString(v, CultureInfo.InvariantCulture)); break;
            }
        }
    }

    /// <summary>JSON の値を楽に取り出すための道具</summary>
    public static class J
    {
        public static Dictionary<string, object> O(object v) => v as Dictionary<string, object>;
        public static List<object> L(object v) => v as List<object> ?? new List<object>();
        public static object G(object v, string k) => O(v) != null && O(v).TryGetValue(k, out var r) ? r : null;
        public static string S(object v, string k, string def = "") => G(v, k) is string s ? s : def;
        public static double D(object v, string k, double def = 0) => G(v, k) is double d ? d : G(v, k) is bool b ? (b ? 1 : 0) : def;
        public static int I(object v, string k, int def = 0) => (int)Math.Round(D(v, k, def));
        public static bool B(object v, string k) => G(v, k) is bool b ? b : G(v, k) is double d && d != 0;
        public static string Str(object v) => v is string s ? s : v is double d ? d.ToString(CultureInfo.InvariantCulture) : v?.ToString() ?? "";
    }
}

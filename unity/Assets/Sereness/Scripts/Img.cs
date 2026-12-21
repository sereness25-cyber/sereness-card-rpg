// 画像と音を Resources/Sereness から読む
// ブラウザ版の場所（例 "ex/rb/stella_bust_smile.webp?v=4"）をそのまま渡せる。
using System.Collections.Generic;
using UnityEngine;

namespace Sereness
{
    public static class Img
    {
        static readonly Dictionary<string, Texture2D> Tex = new Dictionary<string, Texture2D>();
        static readonly Dictionary<string, AudioClip> Snd = new Dictionary<string, AudioClip>();

        /// <summary>ブラウザ版の場所 → Resources の名前（拡張子と ?v=… を取る）</summary>
        public static string Key(string webPath)
        {
            if (string.IsNullOrEmpty(webPath)) return null;
            int q = webPath.IndexOf('?');
            if (q >= 0) webPath = webPath.Substring(0, q);
            int dot = webPath.LastIndexOf('.');
            if (dot > webPath.LastIndexOf('/')) webPath = webPath.Substring(0, dot);
            return "Sereness/" + webPath;
        }

        public static Texture2D Get(string webPath)
        {
            var k = Key(webPath);
            if (k == null) return null;
            if (Tex.TryGetValue(k, out var t)) return t;
            t = Resources.Load<Texture2D>(k);
            // 大きい版が入っていない絵は、戦闘用の軽い版（ex/rb/）を使う
            if (t == null && k.StartsWith("Sereness/ex/") && !k.StartsWith("Sereness/ex/rb/"))
                t = Resources.Load<Texture2D>("Sereness/ex/rb/" + k.Substring("Sereness/ex/".Length));
            if (t == null) Debug.LogWarning("画像が見つかりません: " + webPath);
            Tex[k] = t;
            return t;
        }

        /// <summary>カードの絵（S001 など）</summary>
        public static Texture2D Card(string cid) => string.IsNullOrEmpty(cid) ? null : Get("art/" + cid);

        public static AudioClip Bgm(string name)
        {
            if (Snd.TryGetValue(name, out var c)) return c;
            c = Resources.Load<AudioClip>("Sereness/bgm/" + name);
            Snd[name] = c;
            return c;
        }
    }
}

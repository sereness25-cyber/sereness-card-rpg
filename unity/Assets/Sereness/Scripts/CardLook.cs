// カードの見た目の部品（ブラウザ版の .cd と同じ：銀・金・虹の枠、六角形の COST/HP/ATK、名前の札）
// 形と色のグラデーションは小さな画像をその場で作って、伸ばして描く
using System.Collections.Generic;
using UnityEngine;

namespace Sereness
{
    public static class CardLook
    {
        static readonly Dictionary<string, Texture2D> cache = new Dictionary<string, Texture2D>();
        static Font num;
        static GUIStyle numSt;

        static Color Hex(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }

        /// <summary>上から下へのグラデーション。slant&gt;0 なら左右を六角形に切る（ブラウザ版の clip-path と同じ割合）</summary>
        public static Texture2D Shape(string top, string bot, float slant)
        {
            var key = top + bot + slant;
            if (cache.TryGetValue(key, out var t) && t != null) return t;
            const int W = 128, H = 48, SS = 3;
            t = new Texture2D(W, H, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            Color a = Hex(top), b = Hex(bot);
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    int inside = 0;
                    for (int sy = 0; sy < SS; sy++)
                        for (int sx = 0; sx < SS; sx++)
                        {
                            float u = (x + (sx + 0.5f) / SS) / W, v = (y + (sy + 0.5f) / SS) / H;
                            float edge = slant * Mathf.Abs(2 * v - 1);
                            if (slant <= 0 || (u >= edge && u <= 1 - edge)) inside++;
                        }
                    var c = Color.Lerp(b, a, (float)y / (H - 1));   // テクスチャは下が y=0
                    c.a = (float)inside / (SS * SS);
                    t.SetPixel(x, y, c);
                }
            t.Apply();
            return cache[key] = t;
        }

        /// <summary>枠の色（ブラウザ版：ふつうは銀、SSR は金、UR は虹）。斜めのグラデーション</summary>
        public static Texture2D Frame(string rarity)
        {
            var key = "frame" + rarity;
            if (cache.TryGetValue(key, out var t) && t != null) return t;
            string[] st = rarity == "UR" ? new[] { "#ff9bd2", "#ffe79b", "#9bffd8", "#9bc8ff", "#d39bff", "#ff9bd2" }
                        : rarity == "SSR" ? new[] { "#fff4c4", "#c48d2a", "#ffe28f", "#93621a", "#f7d57c" }
                        : new[] { "#f0f0f6", "#8b8ba0", "#dedeea", "#66667c", "#d4d4e0" };
            float[] pos = rarity == "UR" ? new[] { 0f, 0.2f, 0.4f, 0.6f, 0.8f, 1f } : new[] { 0f, 0.28f, 0.52f, 0.78f, 1f };
            const int N = 64;
            t = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float k = Mathf.Clamp01((x / (float)N * 0.55f + (1 - y / (float)N) * 0.45f));   // 左上→右下
                    int i = 0; while (i < pos.Length - 2 && k > pos[i + 1]) i++;
                    t.SetPixel(x, y, Color.Lerp(Hex(st[i]), Hex(st[i + 1]), Mathf.InverseLerp(pos[i], pos[i + 1], k)));
                }
            t.Apply();
            return cache[key] = t;
        }

        public static void Draw(Rect r, Texture t, float radius = 0, Color? col = null)
            => GUI.DrawTexture(r, t, ScaleMode.StretchToFill, true, 0, col ?? GUI.color, 0, radius);

        /// <summary>数字（Cinzel・斜体・黒い影）。ブラウザ版の .hx b と同じ</summary>
        public static void Num(Rect r, string s, float size, Color col, bool italic = true)
        {
            if (num == null) num = Resources.Load<Font>("Sereness/font/Cinzel-Black");
            if (numSt == null) { numSt = new GUIStyle(GUI.skin.label) { font = num ?? Ui.Font, alignment = TextAnchor.MiddleCenter, wordWrap = false, clipping = TextClipping.Overflow }; }
            numSt.fontSize = Mathf.Max(6, Mathf.RoundToInt(size));
            var old = GUI.matrix;
            if (italic)
            {
                var pv = new Vector3(r.center.x, r.center.y, 0);
                var sh = Matrix4x4.identity; sh.m01 = -0.2f;   // 上を右へ傾ける
                GUI.matrix = old * Matrix4x4.Translate(pv) * sh * Matrix4x4.Translate(-pv);
            }
            numSt.normal.textColor = new Color(0, 0, 0, col.a);
            GUI.Label(new Rect(r.x, r.y + Mathf.Max(1, size * 0.06f), r.width, r.height), s, numSt);
            numSt.normal.textColor = col;
            GUI.Label(r, s, numSt);
            GUI.matrix = old;
        }

        /// <summary>COST/HP/ATK の六角形1つ</summary>
        public static void Stat(Rect r, string label, string value, string top, string bot, Color numCol, float q)
        {
            Draw(r, Shape(top, bot, 0.15f));
            float ls = Mathf.Max(6, 5.5f * q), ns = Mathf.Max(9, 14f * q);
            float total = ls + ns * 0.95f, y0 = r.y + (r.height - total) / 2;
            Num(new Rect(r.x, y0 - 1, r.width, ls + 2), label, ls, Color.white);
            Num(new Rect(r.x, y0 + ls - 1, r.width, ns + 2), value, ns, numCol);
        }

        public static readonly Color Yellow = new Color(1f, 0.914f, 0.29f), Up = new Color(0.56f, 1f, 0.79f), Down = new Color(1f, 0.7f, 0.76f);
    }
}

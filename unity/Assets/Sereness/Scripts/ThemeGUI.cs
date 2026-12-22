// 対戦画面のデザイン（テーマ）。ブラウザ版の THEMES / THEME_DEF と同じ9種類
using UnityEngine;

namespace Sereness
{
    public class ThemeDef
    {
        public string k, name, sub, bg, top, mot;
        public Color mat, line, btn;
    }

    public static class Theme
    {
        static Color C(float r, float g, float b, float a = 1) => new Color(r / 255f, g / 255f, b / 255f, a);
        static Color H(string h) { int v = System.Convert.ToInt32(h.Substring(1), 16); return new Color((v >> 16 & 255) / 255f, (v >> 8 & 255) / 255f, (v & 255) / 255f); }
        public static readonly ThemeDef[] All =
        {
            new ThemeDef { k = "fantasy", name = "デフォルト", sub = "幻想", bg = "th/bg_fantasy", top = "th/top_fantasy", mot = "th/lotus", mat = C(32, 18, 46, .6f), line = H("#e9c983"), btn = C(190, 50, 76) },
            new ThemeDef { k = "cafe", name = "カフェ", sub = "ナイトラウンジ", bg = "th/th_cafe", top = "th/top_cafe", mot = "th/mot_cup", mat = C(74, 40, 52, .86f), line = H("#f2c28e"), btn = H("#b45d86") },
            new ThemeDef { k = "gothic", name = "ゴシックローズ", sub = "", bg = "th/th_gothic", top = "th/top_gothic", mot = "th/mot_crown", mat = C(70, 10, 20, .88f), line = H("#e9c983"), btn = H("#9a1a2a") },
            new ThemeDef { k = "royal", name = "ファンタジー", sub = "王都", bg = "th/th_royal", top = null, mot = "th/mot_crown", mat = C(30, 60, 110, .84f), line = H("#f3dfae"), btn = C(60, 90, 160) },
            new ThemeDef { k = "night", name = "幻想夜", sub = "", bg = "th/th_night", top = "th/top_fantasy", mot = "th/lotus", mat = C(34, 26, 90, .86f), line = H("#b9a8ff"), btn = C(90, 70, 190) },
            new ThemeDef { k = "wafu", name = "和モダン", sub = "桜", bg = "th/th_wafu", top = null, mot = "th/lotus", mat = C(90, 18, 28, .88f), line = H("#ffb3c9"), btn = C(170, 50, 80) },
            new ThemeDef { k = "crystal", name = "クリスタル", sub = "クールブルー", bg = "th/th_crystal", top = null, mot = "th/lotus", mat = C(18, 40, 90, .86f), line = H("#8fe2ff"), btn = H("#3a98d8") },
            new ThemeDef { k = "aqua", name = "アクア", sub = "", bg = "th/th_aqua", top = null, mot = "th/lotus", mat = C(8, 70, 96, .84f), line = H("#8ff5ff"), btn = H("#28a1b9") },
            new ThemeDef { k = "steam", name = "スチーム", sub = "", bg = "th/th_steam", top = "th/top_cafe", mot = "th/mot_cup", mat = C(74, 40, 52, .86f), line = H("#f2c28e"), btn = H("#a87232") },
        };
        public static ThemeDef Cur
        {
            get { var k = PlayerPrefs.GetString("sereness.opt.theme", "fantasy"); foreach (var t in All) if (t.k == k) return t; return All[0]; }
        }
        public static void Set(string k) { PlayerPrefs.SetString("sereness.opt.theme", k); PlayerPrefs.Save(); }

        /// <summary>対戦画面の背景（景色）。デフォルト以外はぼかした景色を暗く敷く</summary>
        public static void DrawBg(Rect r, ThemeDef t = null)
        {
            t = t ?? Cur;
            var o = GUI.color;
            GUI.color = t.k == "fantasy" ? new Color(0.8f, 0.78f, 0.85f) : new Color(0.6f, 0.6f, 0.65f);
            Ui.Cover(r, Img.Get(t.bg));
            GUI.color = o;
            Ui.Fill(r, new Color(0.03f, 0.01f, 0.07f, t.k == "fantasy" ? 0.35f : 0.25f));
        }
        /// <summary>上の飾り（あるテーマだけ）</summary>
        public static void DrawTop(Rect area, ThemeDef t = null)
        {
            t = t ?? Cur; if (t.top == null) return;
            var tex = Img.Get(t.top); if (tex == null) return;
            float h = area.width * tex.height / tex.width;
            var o = GUI.color; GUI.color = new Color(1, 1, 1, 0.85f);
            GUI.DrawTexture(new Rect(area.x, area.y, area.width, h), tex, ScaleMode.StretchToFill);
            GUI.color = o;
        }
        /// <summary>空いた枠（マーク入り）</summary>
        public static void EmptySlot(Rect r, ThemeDef t = null)
        {
            t = t ?? Cur;
            Ui.Box(r, new Color(t.mat.r * 0.8f, t.mat.g * 0.8f, t.mat.b * 0.8f, 0.55f), new Color(t.line.r, t.line.g, t.line.b, 0.3f), 1);
            var m = Img.Get(t.mot); if (m == null) return;
            float s = Mathf.Min(r.width, r.height) * 0.5f;
            var o = GUI.color; GUI.color = new Color(1, 1, 1, 0.28f);
            Ui.Fit(new Rect(r.center.x - s / 2, r.center.y - s / 2, s, s), m);
            GUI.color = o;
        }
    }

    public partial class App
    {
        string thPick;
        void ThemeStart(string back) { thPick = Theme.Cur.k; thBack = back; Go("theme"); }
        string thBack = "options";

        void ThemeGUI()
        {
            float W = Ui.W, H = Ui.H;
            Ui.Fill(new Rect(0, 0, W, H), new Color(0.08f, 0.05f, 0.14f));
            TopBar("デザイン変更", thBack);
            Ui.Text(new Rect(260, 12, W - 270, 30), "対戦画面の見た目（テーマ）を変更できます", 12, new Color(1, 1, 1, 0.75f), TextAnchor.MiddleLeft, false);
            ThemeDef pick = null; foreach (var t in Theme.All) if (t.k == thPick) pick = t; pick = pick ?? Theme.Cur;
            // 左：一覧（3×3）
            float gw = Mathf.Min(420, W * 0.42f), cw = (gw - 16) / 3, chh = (H - 70 - 16) / 3;
            for (int i = 0; i < Theme.All.Length; i++)
            {
                var t = Theme.All[i]; var r = new Rect(12 + (i % 3) * (cw + 8), 56 + (i / 3) * (chh + 8), cw, chh);
                bool on = t.k == pick.k, cur = t.k == Theme.Cur.k;
                Ui.Box(r, new Color(0.12f, 0.08f, 0.2f), on ? new Color(1f, 0.85f, 0.4f) : new Color(1, 1, 1, 0.2f), on ? 3 : 1);
                var ir = new Rect(r.x + 4, r.y + 4, r.width - 8, r.height - 40);
                Ui.Cover(ir, Img.Get(t.k == "fantasy" ? "th/th_fantasy" : t.bg));
                if (on) Ui.Text(new Rect(ir.xMax - 30, ir.y + 2, 28, 28), "✓", 20, new Color(1f, 0.9f, 0.5f), TextAnchor.MiddleCenter);
                Ui.Text(new Rect(r.x, r.yMax - 36, r.width, 18), t.name, 13, Color.white, TextAnchor.MiddleCenter, false);
                Ui.Text(new Rect(r.x, r.yMax - 19, r.width, 16), cur ? "使用中" : t.sub != "" ? $"（{t.sub}）" : "", 10, cur ? Ui.Gold2 : new Color(1, 1, 1, 0.6f), TextAnchor.MiddleCenter, false);
                if (GUI.Button(r, GUIContent.none, GUIStyle.none)) thPick = t.k;
            }
            // 右：見本
            var pv = new Rect(gw + 28, 56, W - gw - 40, H - 140);
            Ui.Box(pv, Color.black, Ui.Gold, 1);
            var inner = new Rect(pv.x + 2, pv.y + 2, pv.width - 4, pv.height - 4);
            GUI.BeginGroup(inner);
            var loc = new Rect(0, 0, inner.width, inner.height);
            Theme.DrawBg(loc, pick); Theme.DrawTop(new Rect(loc.width * 0.15f, 0, loc.width * 0.7f, 0), pick);
            float sw = (loc.width - 60) / 5, sh = sw * 1.2f;
            for (int row = 0; row < 2; row++)
                for (int i = 0; i < 5; i++)
                {
                    var r = new Rect(10 + i * (sw + 10), loc.height * 0.2f + row * (sh + 14), sw, sh);
                    if (row == 1 && i < 2) { Ui.Box(r, new Color(0.18f, 0.12f, 0.28f), Ui.Gold, 1.5f); Ui.Text(r, "カード", 11, Color.white, TextAnchor.MiddleCenter, false); }
                    else Theme.EmptySlot(r, pick);
                }
            Ui.Fill(new Rect(10, loc.height * 0.2f + sh + 6, loc.width - 20, 2), new Color(pick.line.r, pick.line.g, pick.line.b, 0.6f));
            Ui.Box(new Rect(loc.width - 150, loc.height - 50, 140, 40), pick.btn, Ui.Gold, 1.5f);
            Ui.Text(new Rect(loc.width - 150, loc.height - 50, 140, 40), "ターン終了", 14, Color.white, TextAnchor.MiddleCenter);
            GUI.EndGroup();
            bool same = pick.k == Theme.Cur.k;
            if (Ui.Button(new Rect(pv.x, pv.yMax + 12, pv.width, 58), same ? "いま使っているデザインです" : "✓ このデザインに変更", 17, new Color(0.62f, 0.32f, 0.85f), !same)) Theme.Set(pick.k);
        }
    }
}

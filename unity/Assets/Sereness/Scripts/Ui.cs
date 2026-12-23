// 画面を描く道具（Unity の IMGUI を使う。シーンに何も置かなくても動く）
// 画面は横画面。横 960×縦 540 以上の座標で描く（どの画面サイズでも同じ見た目に拡大・縮小。横長の端末では横が広くなる）。
using UnityEngine;

namespace Sereness
{
    public static class Ui
    {
        public const float BaseW = 960f, BaseH = 540f;
        public static float Scale = 1f;
        public static float W = BaseW;
        public static float H = BaseH;
        public static Font Font;
        static GUIStyle _lbl;
        static Texture2D _white;

        public static readonly Color Gold = new Color(0.89f, 0.73f, 0.41f);
        public static readonly Color Gold2 = new Color(0.97f, 0.87f, 0.62f);
        public static readonly Color Panel = new Color(0.15f, 0.08f, 0.23f, 0.9f);
        public static readonly Color Plum = new Color(0.49f, 0.25f, 0.80f);

        public static Texture2D White
        {
            get
            {
                if (_white == null) { _white = new Texture2D(1, 1); _white.SetPixel(0, 0, Color.white); _white.Apply(); }
                return _white;
            }
        }

        /// <summary>毎フレームのはじめに呼ぶ（拡大率と文字の準備）</summary>
        public static void Begin()
        {
            if (Font == null) Font = Resources.Load<Font>("Sereness/font/ZenKakuGothicNew-Bold");
            // スマホのノッチ・角の丸み（セーフエリア）をよけて描く。よけた部分は暗い色でぬる
            var sa = Screen.safeArea;
            if (sa.width < 10 || sa.height < 10) sa = new Rect(0, 0, Screen.width, Screen.height);
            float top = Screen.height - (sa.y + sa.height);
            GUI.matrix = Matrix4x4.identity;
            var e = Event.current;
            if (e.type == EventType.Repaint && (sa.width < Screen.width || sa.height < Screen.height)) Fill(new Rect(0, 0, Screen.width, Screen.height), new Color(0.04f, 0.03f, 0.08f));
            Scale = Mathf.Min(sa.width / BaseW, sa.height / BaseH);
            W = sa.width / Scale;
            H = sa.height / Scale;
            // 指でなぞったか（なぞったあとに指を離しても、ボタンは押されない）
            if (e.type == EventType.MouseDown) { downPos = e.mousePosition; Dragged = false; }
            else if (e.type == EventType.MouseDrag && (e.mousePosition - downPos).magnitude > 12 * Mathf.Max(1, Scale)) Dragged = true;
            GUI.matrix = Matrix4x4.TRS(new Vector3(sa.x, top, 0), Quaternion.identity, new Vector3(Scale, Scale, 1));
        }

        static Vector2 downPos;
        /// <summary>いまの指（マウス）の操作が「なぞる」だったか</summary>
        public static bool Dragged;
        /// <summary>スマホかどうか（ボタンの当たり判定を少し広げる・カーソルの光をつけない）</summary>
        public static bool Touch => Application.isMobilePlatform;

        /// <summary>見えないボタン（カードなど）。なぞったあとは押されない</summary>
        public static bool Hit(Rect r) => GUI.Button(r, GUIContent.none, GUIStyle.none) && !Dragged;

        /// <summary>スクロールの枠。マウスホイールに加えて、指（マウス）でなぞってもスクロールする</summary>
        public static Vector2 Scroll(Rect r, Vector2 pos, Rect content)
        {
            var e = Event.current;
            if (e.type == EventType.MouseDrag && Dragged && r.Contains(e.mousePosition))
            {
                pos -= e.delta;
                pos.x = Mathf.Clamp(pos.x, 0, Mathf.Max(0, content.width - r.width));
                pos.y = Mathf.Clamp(pos.y, 0, Mathf.Max(0, content.height - r.height));
                e.Use();
            }
            return GUI.BeginScrollView(r, pos, content);
        }

        public static GUIStyle Lbl
        {
            get
            {
                if (_lbl == null) { _lbl = new GUIStyle(GUI.skin.label) { font = Font, wordWrap = true, richText = true }; _lbl.normal.textColor = Color.white; }
                return _lbl;
            }
        }

        public static void Text(Rect r, string s, int size = 14, Color? col = null, TextAnchor a = TextAnchor.UpperLeft, bool wrap = true)
        {
            var st = Lbl; st.fontSize = size; st.alignment = a; st.wordWrap = wrap;
            var c = col ?? Color.white;
            // 影
            st.normal.textColor = new Color(0, 0, 0, 0.7f * c.a);
            GUI.Label(new Rect(r.x + 1, r.y + 1.5f, r.width, r.height), s, st);
            st.normal.textColor = c;
            GUI.Label(r, s, st);
        }

        public static void Fill(Rect r, Color c)
        {
            var o = GUI.color; GUI.color = c; GUI.DrawTexture(r, White); GUI.color = o;
        }

        /// <summary>角丸っぽいパネル（枠つき）</summary>
        public static void Box(Rect r, Color bg, Color line, float w = 1.5f)
        {
            Fill(r, line);
            Fill(new Rect(r.x + w, r.y + w, r.width - w * 2, r.height - w * 2), bg);
        }

        /// <summary>true のあいだ、ボタンは押せない（ポップアップの下の画面など）</summary>
        public static bool Block;

        public static bool Button(Rect r, string s, int size = 15, Color? bg = null, bool enabled = true)
        {
            if (Block) enabled = false;
            var on = enabled && r.Contains(Event.current.mousePosition) && (!Touch || Input.touchCount > 0);
            var b = bg ?? Plum;
            if (!enabled) b = new Color(0.3f, 0.3f, 0.35f, 0.8f);
            Box(r, on ? Color.Lerp(b, Color.white, 0.15f) : b, Gold, 1.5f);
            Text(r, s, size, enabled ? Color.white : new Color(1, 1, 1, 0.5f), TextAnchor.MiddleCenter);
            // スマホでは小さいボタンの当たり判定を、見た目より少し広げる（高さ40・幅48まで）
            var hr = r;
            if (Touch) { float gx = Mathf.Clamp((48 - r.width) / 2, 0, 8), gy = Mathf.Clamp((40 - r.height) / 2, 0, 6); hr = new Rect(r.x - gx, r.y - gy, r.width + gx * 2, r.height + gy * 2); }
            bool hit = enabled && GUI.Button(hr, GUIContent.none, GUIStyle.none) && !Dragged;
            if (hit) Sfx.Play("click");
            return hit;
        }

        /// <summary>枠いっぱいに、はみ出す部分を切って描く</summary>
        public static void Cover(Rect r, Texture2D t, float alignY = 0.5f)
        {
            if (t == null) return;
            float sa = r.width / r.height, ta = (float)t.width / t.height;
            Rect uv;
            if (ta > sa) { float w = sa / ta; uv = new Rect((1 - w) / 2, 0, w, 1); }
            else { float h = ta / sa; uv = new Rect(0, (1 - h) * (1 - alignY), 1, h); }
            GUI.DrawTextureWithTexCoords(r, t, uv);
        }

        /// <summary>枠の中に全部入るように描く（下か真ん中にそろえる）</summary>
        public static Rect Fit(Rect r, Texture2D t, bool bottom = true)
        {
            if (t == null) return r;
            float s = Mathf.Min(r.width / t.width, r.height / t.height);
            float w = t.width * s, h = t.height * s;
            var d = new Rect(r.x + (r.width - w) / 2, bottom ? r.yMax - h : r.y + (r.height - h) / 2, w, h);
            GUI.DrawTexture(d, t);
            return d;
        }

        /// <summary>上をそろえて、横幅いっぱいに描く（バストアップ向け）</summary>
        public static void TopCrop(Rect r, Texture2D t) => Cover(r, t, 1f);
    }
}

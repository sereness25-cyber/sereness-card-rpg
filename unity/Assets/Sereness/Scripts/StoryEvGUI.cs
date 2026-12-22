// ストーリーの会話イベント（背景・左右の立ち絵・セリフの窓。押して次へ、スキップ）と、ギャラリー（キャラクター・実績）
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Sereness
{
    public partial class App
    {
        List<TnLine> evL; int evI; Action evAfter; string evTitle, evCid, evOpp, evKind; string evBack;

        /// <summary>会話を始める。台本が空、またはオプションで会話を切っている時（エンディング以外）はすぐ after</summary>
        void EvStart(string kind, string cid, string opp, int round, string diff, Action after, bool gallery = false)
        {
            var lines = TnStory.Script(kind, cid, opp, round, diff);
            if (lines.Count == 0 || (!gallery && !Options.StoryTalk && kind != "end")) { if (!gallery) TnStory.MarkSeen(cid, kind); after?.Invoke(); return; }
            evL = lines; evI = 0; evAfter = after; evKind = kind; evCid = cid; evOpp = opp; evTitle = TnStory.Title(kind, round);
            evBack = gallery ? "gallery" : null; Go("stev");
        }
        void EvEnd()
        {
            var a = evAfter; evL = null; evAfter = null;
            if (evBack == null) TnStory.MarkSeen(evCid, evKind); else Go(evBack);
            a?.Invoke();
        }

        /// <summary>そのキャラの全身の絵（表情 ex。ない表情は近いものに置きかえ）。全身の絵がないキャラは null</summary>
        static Texture2D FullImg(string cid, string ex)
        {
            var X = J.G(Db.Get("character_images"), cid); var full = J.O(J.G(X, "full"));
            if (full == null) return null;
            ex = ex ?? J.S(X, "def", "smile");
            var al = J.O(J.G(X, "alias"));
            string k = full.ContainsKey(ex) ? ex : al != null && al.TryGetValue(ex, out var a) && full.ContainsKey(J.Str(a)) ? J.Str(a) : J.S(X, "def", "smile");
            return full.TryGetValue(k, out var p) ? Img.Get(J.Str(p)) : null;
        }

        void StoryEvGUI()
        {
            if (evL == null || evI >= evL.Count) { EvEnd(); return; }
            float W = Ui.W, H = Ui.H; var l = evL[evI];
            Ui.Fill(new Rect(0, 0, W, H), new Color(0.06f, 0.04f, 0.1f));
            { var o = GUI.color; GUI.color = new Color(0.75f, 0.72f, 0.8f); Ui.Cover(new Rect(0, 0, W, H), Img.Get("st/arena")); GUI.color = o; }
            Ui.Text(new Rect(16, 10, 400, 30), evTitle, 18, Ui.Gold2, TextAnchor.MiddleLeft);
            // いま出ている表情：これまでで最後に指定された表情
            string ex = null, oex = null;
            for (int j = 0; j <= evI; j++) { if (evL[j].who == "me" && evL[j].ex != null) ex = evL[j].ex; if (evL[j].who == "op" && evL[j].ex != null) oex = evL[j].ex; }
            if (ex == null) ex = evL.FirstOrDefault(x => x.who == "me" && x.ex != null)?.ex;
            string right = l.ic ?? evOpp;
            float ph = H * 0.86f, pw = ph * 0.62f;
            DrawSide(new Rect(W * 0.04f, H - ph, pw, ph), evCid, ex, l.who == "me" || l.who == "nar");
            if (right != null && !l.solo) DrawSide(new Rect(W * 0.96f - pw, H - ph, pw, ph), right, l.ic != null ? l.ex : oex, l.who == "op");
            // セリフの窓
            var box = new Rect(W * 0.08f, H - 150, W * 0.84f, 136);
            Ui.Box(box, new Color(0.05f, 0.03f, 0.1f, 0.9f), l.who == "nar" && l.name == "" ? new Color(1, 1, 1, 0.3f) : Ui.Gold, 2);
            if (l.name != "") { var nb = new Rect(box.x + 14, box.y - 18, Mathf.Max(120, l.name.Length * 20 + 30), 32); Ui.Box(nb, new Color(0.35f, 0.15f, 0.4f), Ui.Gold, 1.5f); Ui.Text(nb, l.name, 15, Color.white, TextAnchor.MiddleCenter, false); }
            Ui.Text(new Rect(box.x + 22, box.y + 20, box.width - 44, box.height - 44), l.text, 17, l.who == "nar" && l.name == "" ? new Color(0.85f, 0.85f, 0.95f) : Color.white);
            Ui.Text(new Rect(box.x, box.yMax - 24, box.width - 16, 20), $"{evI + 1} / {evL.Count}　押して次へ", 10, new Color(1, 1, 1, 0.6f), TextAnchor.MiddleRight, false);
            if (Ui.Button(new Rect(W - 130, 10, 120, 32), evBack != null ? "閉じる" : "スキップ ▶▶", 12, new Color(0.25f, 0.18f, 0.35f))) { EvEnd(); return; }
            if (GUI.Button(new Rect(0, 48, W, H - 48), GUIContent.none, GUIStyle.none)) { evI++; if (evI >= evL.Count) EvEnd(); }
        }

        void DrawSide(Rect r, string cid, string ex, bool talk)
        {
            var o = GUI.color; GUI.color = talk ? Color.white : new Color(0.55f, 0.55f, 0.6f);
            var full = FullImg(cid, ex);
            if (full != null) Ui.Fit(r, full);
            else { float s = r.width; var pr = new Rect(r.x, r.y + r.height * 0.2f, s, s * 1.2f); Ui.Box(pr, new Color(0.1f, 0.07f, 0.18f), Ui.Gold, 1); Portrait(new Rect(pr.x + 3, pr.y + 3, pr.width - 6, pr.height - 6), cid, ex); }
            GUI.color = o;
        }

        // ---- ギャラリー ----
        string galSel = "eri"; bool galAchv; string galBack = "story_sel"; Vector2 galScroll;
        void GalleryStart(string back) { galBack = back; Go("gallery"); }

        void GalleryGUI()
        {
            float W = Ui.W, H = Ui.H;
            Ui.Fill(new Rect(0, 0, W, H), new Color(0.08f, 0.05f, 0.14f));
            TopBar("ギャラリー", galBack);
            var ids = TnList.Select(t => J.Str(J.L(t)[0])).ToList();
            int unl = TnUnlock.UnlockedCount, ends = TnStory.EndCount, wins = ids.Sum(c => TnStory.DiffKeys.Count(d => TnUnlock.Won(c, d)));
            int all = ids.Count, rate = (unl + ends + wins) * 100 / Mathf.Max(1, all * 6);
            Ui.Text(new Rect(260, 10, W - 270, 18), $"収集率 <b>{rate}%</b>　解放 {unl}/{all}・エンディング {ends}/{all}・優勝記録 {wins}/{all * 4}・累計優勝 {TnUnlock.Total}回", 12, Ui.Gold2, TextAnchor.MiddleLeft, false);
            Ui.Fill(new Rect(260, 32, W - 270, 6), new Color(1, 1, 1, 0.15f)); Ui.Fill(new Rect(260, 32, (W - 270) * rate / 100f, 6), Ui.Gold2);
            if (Ui.Button(new Rect(12, 52, 120, 30), "キャラクター", 12, galAchv ? new Color(0.2f, 0.15f, 0.3f) : new Color(0.55f, 0.3f, 0.7f))) galAchv = false;
            if (Ui.Button(new Rect(136, 52, 120, 30), "実績", 12, galAchv ? new Color(0.55f, 0.3f, 0.7f) : new Color(0.2f, 0.15f, 0.3f))) galAchv = true;
            if (galAchv)
            {
                var A = TnStory.Achv; float cw = (W - 34) / 2, ch = 54;
                for (int i = 0; i < A.Count; i++)
                {
                    var a = A[i]; bool got = TnStory.AchvGot(a.id);
                    var r = new Rect(12 + (i % 2) * (cw + 10), 92 + (i / 2) * (ch + 8), cw, ch);
                    Ui.Box(r, got ? new Color(0.35f, 0.25f, 0.08f) : new Color(0.12f, 0.1f, 0.18f), got ? Ui.Gold2 : new Color(1, 1, 1, 0.15f), 1);
                    Ui.Text(new Rect(r.x + 12, r.y + 4, r.width - 24, 24), (got ? "★ " : "☆ ") + a.name, 14, got ? Ui.Gold2 : Color.white, TextAnchor.MiddleLeft, false);
                    Ui.Text(new Rect(r.x + 12, r.y + 28, r.width - 24, 20), $"{a.desc}・報酬 ◆{a.gem}", 11, new Color(1, 1, 1, 0.75f), TextAnchor.MiddleLeft, false);
                }
                return;
            }
            // 左：キャラの一覧
            var area = new Rect(12, 92, 360, H - 100);
            int cols = 6; float gap = 4, cs = (area.width - 18 - (cols - 1) * gap) / cols;
            galScroll = GUI.BeginScrollView(area, galScroll, new Rect(0, 0, area.width - 18, Mathf.Ceil(ids.Count / (float)cols) * (cs + gap)));
            for (int i = 0; i < ids.Count; i++)
            {
                var id = ids[i]; bool u = TnUnlock.Has(id);
                var r = new Rect((i % cols) * (cs + gap), (i / cols) * (cs + gap), cs, cs);
                Ui.Box(r, new Color(0.1f, 0.08f, 0.22f), id == galSel ? new Color(1f, 0.85f, 0.4f) : new Color(1, 1, 1, 0.2f), id == galSel ? 2.5f : 1);
                var ir = new Rect(r.x + 2, r.y + 2, r.width - 4, r.height - 4);
                if (u) Ui.Cover(ir, TnIcon(id)); else { Ui.Fill(ir, new Color(0.06f, 0.05f, 0.1f)); Ui.Text(r, "？", 20, new Color(1, 1, 1, 0.4f), TextAnchor.MiddleCenter, false); }
                int k = TnStory.DiffKeys.Count(d => TnUnlock.Won(id, d));
                if (k > 0) Ui.Text(new Rect(r.x, r.yMax - 16, r.width - 3, 15), "★" + k, 10, Ui.Gold2, TextAnchor.MiddleRight);
                if (GUI.Button(r, GUIContent.none, GUIStyle.none)) galSel = id;
            }
            GUI.EndScrollView();
            // 右：くわしく
            var dp = new Rect(area.xMax + 10, 92, W - area.xMax - 22, H - 100);
            Ui.Box(dp, Ui.Panel, Ui.Gold, 1);
            string s = galSel; bool has = TnUnlock.Has(s);
            var pr = new Rect(dp.x + 8, dp.y + 8, 150, 190);
            if (has) Portrait(pr, s); else { Ui.Fill(pr, new Color(0.06f, 0.05f, 0.1f)); Ui.Text(pr, "？", 40, new Color(1, 1, 1, 0.4f), TextAnchor.MiddleCenter, false); }
            float x = pr.xMax + 12, w = dp.xMax - x - 10, y = dp.y + 8;
            Ui.Text(new Rect(x, y, w, 28), has ? TnName(s) : "？？？", 20, Ui.Gold2, TextAnchor.MiddleLeft, false); y += 28;
            if (!has) { Ui.Text(new Rect(x, y, w, 60), "解放の条件：" + TnUnlock.Text(s, TnName), 13, Color.white); return; }
            Ui.Text(new Rect(x, y, w, 18), TnStory.AiName(s) + $"　ライバル：{TnName(TnStory.Rival(s))}・決勝の相手：{TnName(TnStory.Final(s))}", 11, new Color(1, 1, 1, 0.8f), TextAnchor.MiddleLeft, false); y += 20;
            var pf = J.G(Db.Get("profiles"), s);
            string quote = pf != null ? J.S(pf, "quote") : TnQuote(s);
            Ui.Text(new Rect(x, y, w, 36), $"「{quote}」", 12, new Color(1f, 0.9f, 0.7f)); y += 38;
            Ui.Text(new Rect(x, y, w, 50), TnDesc(s), 11, Color.white); y += 50;
            // 優勝の記録
            Ui.Text(new Rect(x, y, w, 18), "<b>優勝の記録</b>　（難易度・優勝・初回・無敗）", 11, Ui.Gold2, TextAnchor.MiddleLeft, false); y += 18;
            foreach (var d in TnStory.DiffKeys)
            {
                int n = TnStory.Wins(s, d);
                Ui.Text(new Rect(x + 8, y, w, 17), $"{TnStory.DiffName(d),-10}　{(n > 0 ? n + "回" : "－")}　{TnStory.FirstDate(s, d) ?? "－"}　{(TnStory.FlawWin(s, d) ? "★" : "－")}", 11, n > 0 ? Ui.Gold2 : Color.white, TextAnchor.MiddleLeft, false); y += 17;
            }
            // プロフィール
            float py = Mathf.Max(y + 6, pr.yMax + 8);
            if (pf != null)
            {
                var rows = J.L(J.G(pf, "rows")).Select(o => J.L(o)).Select(a => $"<b>{J.Str(a[0])}</b>　{J.Str(a[1])}").ToList(); rows.Add($"<b>CV</b>　{J.S(pf, "cv")}");
                float hw = (dp.width - 24) / 2; int half = (rows.Count + 1) / 2;
                for (int i = 0; i < rows.Count; i++)
                    Ui.Text(new Rect(dp.x + 10 + (i / half) * (hw + 4), py + (i % half) * 17, hw, 17), rows[i], 10, Color.white, TextAnchor.MiddleLeft, false);
            }
            // 会話を見る
            float by = dp.yMax - 44, bx = dp.x + 10;
            if (TnStory.EndSeen(s)) { if (Ui.Button(new Rect(bx, by, 170, 36), "エンディングを見る", 12, new Color(0.7f, 0.45f, 0.1f))) { EvStart("end", s, null, 4, "normal", null, true); return; } bx += 178; }
            else { Ui.Text(new Rect(bx, by, 260, 36), "エンディング：このキャラで優勝すると解放", 10, new Color(1, 1, 1, 0.6f), TextAnchor.MiddleLeft, false); bx += 266; }
            if (TnStory.Seen(s, "semi") && Ui.Button(new Rect(bx, by, 150, 36), "ライバルイベント", 12, new Color(0.45f, 0.25f, 0.6f))) { EvStart("semi", s, TnStory.Rival(s), 3, "normal", null, true); return; }
            if (TnStory.Seen(s, "semi")) bx += 158;
            if (TnStory.Seen(s, "final") && Ui.Button(new Rect(bx, by, 150, 36), "決勝イベント", 12, new Color(0.45f, 0.25f, 0.6f))) { EvStart("final", s, TnStory.Final(s), 4, "normal", null, true); return; }
        }
    }

    /// <summary>オプション（PlayerPrefs）</summary>
    public static class Options
    {
        static bool B(string k, bool def = true) => PlayerPrefs.GetInt("sereness.opt." + k, def ? 1 : 0) == 1;
        static void SB(string k, bool v) { PlayerPrefs.SetInt("sereness.opt." + k, v ? 1 : 0); PlayerPrefs.Save(); }
        /// <summary>ストーリーの会話イベントを見る</summary>
        public static bool StoryTalk { get => B("talk"); set => SB("talk", value); }
        public static bool Bgm { get => B("bgm"); set => SB("bgm", value); }
        /// <summary>効果音</summary>
        public static bool Sound { get => B("sound"); set => SB("sound", value); }
        /// <summary>効果発動・ドローの演出</summary>
        public static bool Anim { get => B("anim"); set => SB("anim", value); }
        /// <summary>対戦中のキャラのセリフ</summary>
        public static bool Lines { get => B("lines"); set => SB("lines", value); }
        /// <summary>音量 0 小 / 1 ふつう / 2 大</summary>
        public static int VolK { get => PlayerPrefs.GetInt("sereness.opt.vol", 1); set { PlayerPrefs.SetInt("sereness.opt.vol", value); PlayerPrefs.Save(); } }
        public static float Vol => new[] { 0.25f, 0.5f, 0.75f }[Mathf.Clamp(VolK, 0, 2)];
        /// <summary>対戦の最初の速さ（1〜3）</summary>
        public static int Speed { get => Mathf.Clamp(PlayerPrefs.GetInt("sereness.opt.speed", 1), 1, 3); set { PlayerPrefs.SetInt("sereness.opt.speed", value); PlayerPrefs.Save(); } }
    }
}

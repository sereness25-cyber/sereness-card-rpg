// ストーリーモード「セレネスカード大会」
// 32名のトーナメントを5勝で優勝。準決勝はアナ、決勝はセレネ。負けたら1回戦からやり直し。
using System.Collections.Generic;
using System.Linq;
using Sereness.Tcg;
using UnityEngine;

namespace Sereness
{
    public class StoryState
    {
        public string cid = "eri";
        public int round, attempt = 1, diff = 1;   // diff：0 EASY 〜 3 VERY HARD（フリーマッチと同じ）
        public List<string> opp = new List<string>();
        public bool cleared, lastLose;
        public List<string> got = new List<string>();
    }

    public partial class App
    {
        StoryState st;
        string stSel = "eri";
        float stVsT;
        static readonly string[] Rounds = { "1回戦", "2回戦", "3回戦（準々決勝）", "4回戦（準決勝）", "決勝" };
        static readonly string[] EriLines =
        {
            "少し緊張するな…　どんな人と会えるか楽しみだな！", "ふぅ……まずは一勝。次はどんな人だろう…",
            "次はこのカードを使ってみようかな…", "次は準決勝だ！　対戦相手はアナ…", "ふぅ……決勝まで来たんだ。ちょっとだけ、このまま座ってたいな。",
            "私、優勝したんだ……！　みんな、最高の対戦をありがとう！",
        };

        // 大会のキャラ（ブラウザ版の TN_RAW）：[id, 名前, アイコン, AIタイプ, 紹介, 口ぐせ, 解放条件]
        static List<object> TnList => J.L(Db.Get("tournament_chars"));
        static object Tn(string id) => TnList.FirstOrDefault(t => J.Str(J.L(t)[0]) == id);
        static string TnName(string id) => Tn(id) is object t ? J.Str(J.L(t)[1]) : id;
        static string TnAi(string id) => Tn(id) is object t ? J.Str(J.L(t)[3]) : "balance";
        static string TnDesc(string id) => Tn(id) is object t ? J.Str(J.L(t)[4]) : "";
        static string TnQuote(string id) => Tn(id) is object t ? J.Str(J.L(t)[5]) : "";

        /// <summary>そのキャラのバストアップ（絵があるキャラだけ）。face で表情</summary>
        static Texture2D TnImg(string id, string face = null)
        {
            if (Db.Chars.TryGetValue(id, out var c)) return Img.Get(c.BustImg(face));
            var X = J.G(Db.Get("character_images"), id);
            if (X == null) return null;
            var bust = J.O(J.G(X, "bust"));
            var f = face != null && bust != null && bust.ContainsKey(face) ? face : J.S(X, "def", "smile");
            return bust != null && bust.TryGetValue(f, out var p) ? Img.Get(J.Str(p)) : null;
        }

        /// <summary>大会のアイコン（{s,k} は大会アイコン表、{av} はプレイヤーアイコン）</summary>
        static Texture2D TnIcon(string id)
        {
            var t = Tn(id); if (t == null) return null;
            var ic = J.L(t)[2];
            if (J.G(ic, "av") != null) return Img.Get("st/av" + J.I(ic, "av"));
            return Img.Get($"st/s{J.I(ic, "s")}_{J.I(ic, "k")}");
        }

        void Portrait(Rect r, string id, string face = null)
        {
            var t = TnImg(id, face);
            if (t != null) { Ui.TopCrop(r, t); return; }
            // 立ち絵のないキャラ：大会のアイコン
            var ic = TnIcon(id);
            if (ic != null) { Ui.Fill(r, new Color(0.15f, 0.1f, 0.25f)); Ui.Fit(r, ic); return; }
            int h = id.GetHashCode();
            Ui.Fill(r, Color.HSVToRGB(Mathf.Abs(h % 360) / 360f, 0.45f, 0.45f));
            var nm = TnName(id);
            Ui.Text(r, nm.Length > 0 ? nm.Substring(0, 1) : "?", Mathf.RoundToInt(r.height * 0.45f), Color.white, TextAnchor.MiddleCenter, false);
        }

        void StoryStart() { if (st == null) Go("story_sel"); else Go("story"); }

        List<string> PickOpponents(string cid)
        {
            string semi = TnStory.Rival(cid), fin = TnStory.Final(cid);
            var pool = TnList.Select(t => J.Str(J.L(t)[0])).Where(x => x != cid && x != semi && x != fin).OrderBy(_ => Random.value).Take(3).ToList();
            pool.Add(semi); pool.Add(fin);
            return pool;
        }

        int stDiff = 1;
        void NewStory(string cid, int attempt = 1)
        {
            st = new StoryState { cid = cid, attempt = attempt, diff = st != null && st.cid == cid && attempt > 1 ? st.diff : stDiff, opp = PickOpponents(cid) };
        }

        // ---- キャラ選択（左：選んだキャラ、右：キャラの一覧） ----
        void StorySelGUI()
        {
            TopBar("ストーリーモード", "title");
            var L = TnList;
            if (Ui.Button(new Rect(Ui.W - 340, 12, 110, 30), "ギャラリー", 12, new Color(0.45f, 0.25f, 0.6f))) GalleryStart("story_sel");
            Ui.Text(new Rect(Ui.W - 220, 12, 210, 30), $"解放 {TnUnlock.UnlockedCount}/{L.Count}　優勝 {TnUnlock.Total}回", 12, Ui.Gold2, TextAnchor.MiddleRight, false);
            var info = new Rect(8, 52, 300, Ui.H - 60);
            Ui.Box(info, Ui.Panel, Ui.Gold);
            bool has = TnUnlock.Has(stSel);
            var pr0 = new Rect(info.x + 4, info.y + 4, info.width - 8, info.height * 0.44f);
            if (has) Portrait(pr0, stSel); else { Ui.Fill(pr0, new Color(0.08f, 0.06f, 0.12f)); Ui.Text(pr0, "？", 48, new Color(1, 1, 1, 0.5f), TextAnchor.MiddleCenter, false); }
            float iy = pr0.yMax + 6;
            Ui.Text(new Rect(info.x + 10, iy, info.width - 20, 26), has ? TnName(stSel) : "？？？", 18, Ui.Gold2, TextAnchor.UpperLeft, false);
            if (has)
            {
                Ui.Text(new Rect(info.x + 10, iy + 26, info.width - 20, 20), "デッキ：" + Decks.ThemeName(Decks.ThemeOf(TnAi(stSel))), 11, Color.white, TextAnchor.UpperLeft, false);
                Ui.Text(new Rect(info.x + 10, iy + 46, info.width - 20, info.yMax - iy - 150), TnDesc(stSel), 11, new Color(1, 1, 1, 0.85f));
                var marks = string.Join(" ", FcDiffs.Select(d => (TnUnlock.Won(stSel, d.k) ? "★" : "☆") + d.name));
                Ui.Text(new Rect(info.x + 10, info.yMax - 116, info.width - 20, 18), "優勝：" + marks, 9, new Color(1f, 0.9f, 0.6f), TextAnchor.MiddleLeft, false);
            }
            else Ui.Text(new Rect(info.x + 10, iy + 30, info.width - 20, 80), "まだ使えないキャラクターです。\n\n解放の条件：" + TnUnlock.Text(stSel, TnName), 12, Color.white);
            // むずかしさ
            float dw = (info.width - 20 - 9) / 4;
            for (int i = 0; i < FcDiffs.Length; i++)
            {
                Color c = i == 0 ? new Color(0.2f, 0.55f, 0.35f) : i == 1 ? new Color(0.2f, 0.4f, 0.75f) : i == 2 ? new Color(0.75f, 0.45f, 0.1f) : new Color(0.7f, 0.12f, 0.2f);
                if (i != stDiff) c = new Color(c.r * 0.45f, c.g * 0.45f, c.b * 0.45f);
                if (Ui.Button(new Rect(info.x + 10 + i * (dw + 3), info.yMax - 94, dw, 30), FcDiffs[i].name, i == 3 ? 9 : 11, c)) stDiff = i;
            }
            if (Ui.Button(new Rect(info.x + 10, info.yMax - 58, info.width - 20, 50), has ? "このキャラで参加する" : "まだ使えません（未解放）", 16, new Color(0.75f, 0.2f, 0.3f), has))
            { NewStory(stSel); PlayBgm("select"); EvStart("intro", st.cid, null, 0, FcDiffs[st.diff].k, () => Go("story")); }
            var area = new Rect(info.xMax + 10, 52, Ui.W - info.xMax - 18, Ui.H - 60);
            int cols = 8; float gap = 6, cw = (area.width - 18 - (cols - 1) * gap) / cols;
            scroll = GUI.BeginScrollView(area, scroll, new Rect(0, 0, area.width - 18, Mathf.Ceil(L.Count / (float)cols) * (cw + gap)));
            for (int i = 0; i < L.Count; i++)
            {
                var id = J.Str(J.L(L[i])[0]);
                var r = new Rect((i % cols) * (cw + gap), (i / cols) * (cw + gap), cw, cw);
                Ui.Box(r, new Color(0.1f, 0.08f, 0.22f), id == stSel ? new Color(1f, 0.85f, 0.4f) : new Color(Ui.Gold.r, Ui.Gold.g, Ui.Gold.b, 0.5f), id == stSel ? 2.5f : 1);
                if (TnUnlock.Has(id)) Portrait(new Rect(r.x + 2, r.y + 2, r.width - 4, r.height - 4), id);
                else { Ui.Fill(new Rect(r.x + 2, r.y + 2, r.width - 4, r.height - 4), new Color(0.08f, 0.06f, 0.12f)); Ui.Text(r, "？", Mathf.RoundToInt(cw * 0.3f), new Color(1, 1, 1, 0.45f), TextAnchor.MiddleCenter, false); }
                if (GUI.Button(r, GUIContent.none, GUIStyle.none)) stSel = id;
            }
            GUI.EndScrollView();
        }

        // ---- 大会の画面（左：自分のキャラ、右：5戦の流れ・セリフ・ボタン） ----
        void StoryGUI()
        {
            if (st == null) { Go("story_sel"); return; }
            { var o0 = GUI.color; GUI.color = new Color(0.4f, 0.36f, 0.5f); Ui.Cover(new Rect(0, 0, Ui.W, Ui.H), Img.Get("st/arena")); GUI.color = o0; }
            TopBar("セレネスカード大会", "title");
            Ui.Text(new Rect(Ui.W - 160, 12, 150, 30), FcDiffs[st.diff].name, 14, Ui.Gold2, TextAnchor.MiddleRight, false);
            var face = st.cleared ? "laugh" : st.lastLose ? "sad" : st.round == 0 ? "surprise" : "smile";
            Portrait(new Rect(8, 52, 250, Ui.H - 60), st.cid, face);
            float x0 = 270, rw = Ui.W - x0 - 8, y = 52;
            // 5戦の流れ
            float fw = (rw - 4 * 8) / 5f, fh = Mathf.Min(fw * 1.3f, Ui.H * 0.4f);
            for (int i = 0; i < 5; i++)
            {
                var r = new Rect(x0 + i * (fw + 8), y, fw, fh);
                bool done = i < st.round || st.cleared, now = i == st.round && !st.cleared;
                Ui.Box(r, done ? new Color(0.15f, 0.35f, 0.22f) : now ? new Color(0.45f, 0.2f, 0.4f) : new Color(0.12f, 0.1f, 0.2f), now ? new Color(1f, 0.85f, 0.4f) : Ui.Gold, now ? 2.5f : 1);
                Ui.Text(new Rect(r.x, r.y + 2, r.width, 16), i < 4 ? $"{i + 1}回戦" : "決勝", 11, Ui.Gold2, TextAnchor.MiddleCenter, false);
                var pr = new Rect(r.x + 4, r.y + 20, r.width - 8, r.height - 42);
                if (i <= st.round || i >= 3) Portrait(pr, st.opp[i]); else { Ui.Fill(pr, new Color(0.2f, 0.2f, 0.3f)); Ui.Text(pr, "？", 22, Color.white, TextAnchor.MiddleCenter, false); }
                Ui.Text(new Rect(r.x, pr.yMax + 2, r.width, 18), done ? "勝ち" : i <= st.round || i >= 3 ? TnName(st.opp[i]) : "？？？", 10, done ? new Color(0.6f, 1f, 0.7f) : Color.white, TextAnchor.MiddleCenter, false);
            }
            y += fh + 10;
            // セリフ
            string line = st.cid == "eri" ? (st.lastLose ? "負けちゃった……。でも、もう一回、1回戦からがんばる！" : EriLines[Mathf.Min(5, st.cleared ? 5 : st.round)]) : (st.lastLose ? "くやしい……。もう一度、挑戦します。" : TnQuote(st.cid));
            var bub = new Rect(x0, y, rw, 78);
            Ui.Box(bub, new Color(0.97f, 0.93f, 0.85f), Ui.Gold, 1.5f);
            Ui.Text(new Rect(bub.x + 10, bub.y + 4, bub.width - 20, 20), TnName(st.cid), 12, new Color(0.4f, 0.2f, 0.5f), TextAnchor.UpperLeft, false);
            Ui.Text(new Rect(bub.x + 10, bub.y + 24, bub.width - 20, bub.height - 28), line, 13, new Color(0.15f, 0.1f, 0.1f));
            y += 84;
            var act = DeckStore.Active >= 0 ? DeckStore.Decks[DeckStore.Active] : null;
            string dk = act != null && act.Problems().Count == 0 ? $"「{act.name}」（デッキ編集の★）" : $"{Decks.ThemeName(Decks.ThemeOf(TnAi(st.cid)))}（自動で組みます）";
            Ui.Text(new Rect(x0, y, rw, 20), $"挑戦 {st.attempt}回目　デッキ：{dk}", 11, new Color(1, 1, 1, 0.85f), TextAnchor.UpperLeft, false); y += 20;
            if (st.got.Count > 0) Ui.Text(new Rect(x0, y, rw, 20), "もらった報酬：" + string.Join("、", st.got.Skip(Mathf.Max(0, st.got.Count - 3))), 11, Ui.Gold2, TextAnchor.UpperLeft, false);
            float by = Ui.H - 58, bw = (rw - 10) / 2;
            if (!st.cleared)
            {
                var o = st.opp[st.round];
                Ui.Text(new Rect(x0, by - 28, rw, 24), $"次の相手：{TnName(o)}（{Decks.ThemeName(Decks.ThemeOf(TnAi(o)))}）{(st.round == 3 ? "・ライバル" : st.round == 4 ? "・最終対戦相手" : "")}", 13, Color.white, TextAnchor.MiddleLeft, false);
                if (Ui.Button(new Rect(x0 + bw + 10, by, bw, 50), $"{Rounds[st.round]}を戦う", 17, new Color(0.75f, 0.2f, 0.3f))) { int rd = st.round; EvStart(rd == 3 ? "semi" : rd == 4 ? "final" : "match", st.cid, st.opp[rd], rd, FcDiffs[st.diff].k, () => { stVsT = 2.2f; Go("story_vs"); }); }
            }
            else if (Ui.Button(new Rect(x0 + bw + 10, by, bw, 50), "優勝の記録を見る", 17, new Color(0.8f, 0.55f, 0.1f))) Go("story_champ");
            if (Ui.Button(new Rect(x0, by, bw, 50), "新しい大会へ（キャラを選びなおす）", 12, new Color(0.3f, 0.3f, 0.45f))) { st = null; Go("story_sel"); }
        }

        // ---- VS 画面（左右から2人が入ってくる） ----
        void StoryVsGUI()
        {
            stVsT -= Time.deltaTime;
            Ui.Fill(new Rect(0, 0, Ui.W, Ui.H), new Color(0.1f, 0.05f, 0.2f));
            Ui.Cover(new Rect(0, 0, Ui.W, Ui.H), Img.Get("st/vsbg"));
            var o = st.opp[st.round];
            float t = Mathf.Clamp01((2.2f - stVsT) / 0.5f);
            float ph = Ui.H * 0.72f, pw = ph * 0.65f;
            Portrait(new Rect(-pw + (Ui.W * 0.12f + pw) * t, Ui.H * 0.16f, pw, ph), st.cid, "serious");
            Portrait(new Rect(Ui.W - (Ui.W * 0.12f + pw) * t, Ui.H * 0.16f, pw, ph), o, "serious");
            Ui.Text(new Rect(0, 14, Ui.W, 26), "セレネスカード大会", 16, Ui.Gold2, TextAnchor.MiddleCenter);
            Ui.Text(new Rect(0, 42, Ui.W, 36), Rounds[st.round], 24, Color.white, TextAnchor.MiddleCenter);
            Ui.Text(new Rect(0, Ui.H * 0.4f, Ui.W, 90), "VS", 72, new Color(1f, 0.85f, 0.35f, t), TextAnchor.MiddleCenter);
            Ui.Text(new Rect(Ui.W * 0.12f, Ui.H * 0.16f + ph + 4, pw, 28), TnName(st.cid), 18, Color.white, TextAnchor.MiddleCenter);
            Ui.Text(new Rect(Ui.W - Ui.W * 0.12f - pw, Ui.H * 0.16f + ph + 4, pw, 28), TnName(o), 18, Color.white, TextAnchor.MiddleCenter);
            if (stVsT <= 0 || GUI.Button(new Rect(0, 0, Ui.W, Ui.H), GUIContent.none, GUIStyle.none)) StoryFight();
        }

        void StoryFight()
        {
            var o = st.opp[st.round];
            // ★のデッキ（遊べるもの）があればそれを使う。なければキャラに合わせて自動で組む
            var act = DeckStore.Active >= 0 ? DeckStore.Decks[DeckStore.Active] : null;
            var my = act != null && act.Problems().Count == 0 ? act.List() : Decks.Build(Decks.ThemeOf(TnAi(st.cid)));
            Game.MyEvo = act != null && act.Problems().Count == 0 ? act.EvoList() : null;
            var D = FcDiffs[Mathf.Clamp(st.diff, 0, 3)];
            var op = Decks.Build(Decks.ThemeOf(TnAi(o)), System.Math.Max(D.rare, st.diff == 0 ? 0 : st.round >= 3 ? 1.0 : st.round * 0.3));
            Cpu.SkipPlay = D.skipPlay; Cpu.SkipAtk = D.skipAtk;
            StartTcg($"セレネスカード大会 {Rounds[st.round]}", TnName(st.cid), my, TnName(o), op, w =>
            {
                bool won = w == 0;   // 引き分けは負けと同じ（1回戦からやり直し）
                st.got.Add($"経験値 +{Profile.BattleExp("story", w)}");
                Cpu.SkipPlay = Cpu.SkipAtk = 0;
                if (won)
                {
                    foreach (var nu in TnUnlock.Defeated(o)) st.got.Add($"新キャラクター「{TnName(nu)}」解放");
                    int c = TnStory.RoundCoin(st.round, FcDiffs[st.diff].k); Party.Coins += c; st.got.Add($"{Rounds[st.round]}：{c}コイン");
                    st.lastLose = false; st.round++;
                    if (st.round >= 5)
                    {
                        st.cleared = true; st.round = 4;
                        var dk = act != null && act.Problems().Count == 0 ? TnStory.DeckKind(act.List()) : "";
                        st.got.AddRange(TnStory.Champion(st.cid, FcDiffs[st.diff].k, st.attempt, dk).Select(x => "優勝：" + x));
                        PlayBgm("title"); EvStart("end", st.cid, null, 4, FcDiffs[st.diff].k, () => Go("story_champ")); return;
                    }
                }
                else { var a = st.attempt + 1; NewStory(st.cid, a); st.lastLose = true; }
                PlayBgm("select"); Go("story");
            }, -1, st.diff > 0);
            TcgStory(st.cid, o, st.round, st.attempt);
        }

        // ---- 優勝 ----
        void StoryChampGUI()
        {
            Ui.Fill(new Rect(0, 0, Ui.W, Ui.H), new Color(0.12f, 0.08f, 0.22f));
            for (int i = 0; i < 40; i++)   // 紙ふぶき
            {
                float x = (i * 37 % 100) / 100f * Ui.W, yv = (Time.time * (40 + i % 5 * 15) + i * 53) % Ui.H;
                Ui.Fill(new Rect(x, yv, 6, 10), Color.HSVToRGB(i * 0.13f % 1, 0.5f, 1));
            }
            float pw = Ui.H * 0.62f;
            Portrait(new Rect(Ui.W * 0.08f, 30, pw, Ui.H - 60), st.cid, "laugh");
            Ui.Fit(new Rect(Ui.W * 0.08f + pw - 40, Ui.H - 190, 90, 160), Img.Get("st/trophy"));
            float x0 = Ui.W * 0.08f + pw + 60, w = Ui.W - x0 - 30;
            Ui.Text(new Rect(x0, 40, w, 60), "CHAMPION", 48, Ui.Gold2, TextAnchor.MiddleLeft);
            Ui.Text(new Rect(x0, 110, w, 30), $"優勝 {TnName(st.cid)}", 24, Color.white, TextAnchor.MiddleLeft);
            Ui.Text(new Rect(x0, 150, w, 70), st.cid == "eri" ? EriLines[5] : TnQuote(st.cid), 14, Color.white);
            Ui.Text(new Rect(x0, 226, w, 170), "報酬：" + string.Join("、", st.got), 11, Ui.Gold2);
            if (Ui.Button(new Rect(x0, Ui.H - 120, Mathf.Min(w, 360), 46), "トーナメント表へ", 15)) Go("story");
            if (Ui.Button(new Rect(x0, Ui.H - 66, Mathf.Min(w, 360), 46), "新しい大会へ", 15, new Color(0.3f, 0.3f, 0.45f))) { st = null; Go("story_sel"); }
        }
    }
}

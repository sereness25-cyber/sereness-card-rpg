// ストーリー（セレネスカード大会）の会話・優勝の記録・実績（ブラウザ版の tnScript / tnChampion / TN_ACHV と同じ）
using System;
using System.Collections.Generic;
using System.Linq;
using Sereness.Tcg;
using UnityEngine;

namespace Sereness
{
    public class TnLine { public string who, name, text, ex, ic; public bool solo; }   // who：me / op / nar。ic：右に出す人（op 以外の時）

    public static class TnStory
    {
        static object Data => Db.Get("story_text");
        static List<object> Chars => J.L(Db.Get("tournament_chars"));
        static object TnRow(string id) => Chars.FirstOrDefault(t => J.Str(J.L(t)[0]) == id);
        public static string Name(string id) => TnRow(id) is object t ? J.Str(J.L(t)[1]) : id;
        public static string Ai(string id) => TnRow(id) is object t ? J.Str(J.L(t)[3]) : "balance";
        public static string Quote(string id) => TnRow(id) is object t ? J.Str(J.L(t)[5]) : "";
        static string RF(string id, int i, string def) { var l = J.L(J.G(J.G(Data, "rival"), id)); return l.Count > i ? J.Str(l[i]) : def; }
        public static string Rival(string id) => RF(id, 0, "ana");
        public static string Final(string id) => RF(id, 1, "serene");
        static int Int(object v) => v is double d ? (int)Math.Round(d) : 0;
        public static string AiName(string id) => J.S(J.G(J.G(Data, "ai"), Ai(id)), "name", "");
        /// <summary>そのキャラの汎用セリフ（対戦中など）を持っているか</summary>
        public static bool HasLines(string cid) => cid != null && J.G(J.G(Data, "lines"), cid) != null;
        /// <summary>汎用セリフ（key_相手 があればそれを優先）。ない時は null</summary>
        public static string Line(string cid, string key, string other, out string ex, out string usedKey)
        {
            usedKey = key;
            if (other != null && Cx(cid, key + "_" + other, out ex) is string s1 && s1 != "") { usedKey = key + "_" + other; return s1; }
            var s = Cx(cid, key, out ex); return s == "" ? null : s;
        }
        public static string ToneLine(string id, string k) => Tone(id, k);
        static string Tone(string id, string k) => J.S(J.G(J.G(Data, "tone"), Ai(id)) ?? J.G(J.G(Data, "tone"), "balance"), k, "");
        static string Cx(string cid, string key, out string ex)
        {
            ex = null; var L = J.L(J.G(J.G(J.G(Data, "lines"), cid), key)); if (L.Count < 2) return "";
            ex = J.Str(L[0]); return J.Str(L[1]);
        }
        public static readonly string[] DiffKeys = { "easy", "normal", "hard", "vhard" };
        public static string DiffName(string k) => J.S(J.G(J.G(Data, "diff"), k), "name", k);
        static double Mult(string k) => J.D(J.G(J.G(Data, "diff"), k), "mult", 1);
        public static int RoundCoin(int round, string diff) => (int)Math.Round(Int(J.L(J.G(Data, "round_coin"))[round]) * Mult(diff));
        static readonly string[] RoundName = { "1回戦", "2回戦", "3回戦", "準決勝", "決勝" };

        /// <summary>会話の台本。kind：intro / match / semi / final / end。opp：相手（match/semi/final）</summary>
        public static List<TnLine> Script(string kind, string cid, string opp, int round, string diff, bool noInter = false)
        {
            string me = Name(cid), on = opp != null ? Name(opp) : "", D = DiffName(diff);
            TnLine P(string t, string ex = null, bool solo = false) => new TnLine { who = "me", name = me, text = t, ex = ex, solo = solo };
            TnLine O(string t, string ex = null) => new TnLine { who = "op", name = on, text = t, ex = ex };
            string L(string k, out string ex) => Cx(cid, k, out ex);
            var R = new List<TnLine>();
            if (cid == "ana" && kind != "intro") return R;   // アナの会話は台本が届くまで出さない（ブラウザ版と同じ）
            if (kind == "intro" && cid == "ana") { R.Add(P(Quote("ana"), "smile")); return R; }
            if ((kind == "match" || kind == "semi" || kind == "final") && cid == "eri" && !noInter && round >= 1)
            {
                var all = J.L(J.G(Data, "eri_inter")); var inter = all.Count >= round ? J.L(all[round - 1]) : null;
                if (inter != null && inter.Count > 0)
                {
                    foreach (var o in inter)
                    {
                        var a = J.L(o); string w = J.Str(a[0]), ex = J.Str(a[1]), t = J.Str(a[2]);
                        R.Add(w == "n" ? new TnLine { who = "nar", name = "", text = t, solo = true } : w == "a" ? new TnLine { who = "nar", name = "場内放送", text = t, solo = true } : P(t, ex, true));
                    }
                    R.AddRange(Script(kind, cid, opp, round, diff, true)); return R;
                }
            }
            if (kind == "intro")
            {
                if (cid == "eri") { R.Add(P("少し緊張するな…", "smile")); R.Add(P("どんな人と会えるか楽しみだな！", "smile")); }
                else { R.Add(P(Quote(cid))); R.Add(P($"32人のトーナメント、{D}の大会…。目指すは優勝だけ！")); }
                return R;
            }
            if (kind == "semi" && cid == "eri" && opp == "ana") { R.Add(P(L("s_face_ana", out var e0), "smile")); return R; }
            if (kind == "semi")
            {
                R.Add(O($"{me}…やっぱり来たね。ここで決着をつけよう！", "point")); R.Add(P($"{on}…！ ライバルのあなたにだけは、負けられない！", "huff")); R.Add(O("いくよ！ 準決勝、全力勝負！", "serious"));
                return R;
            }
            if (kind == "final")
            {
                var q = Quote(opp);
                R.Add(O($"よくここまで来ましたね、{me}。", "smile")); R.Add(P($"{on}…！ この一戦で、全部決まる…！", "think"));
                R.Add(O(q != "" ? q : "あなたの全力、見せてもらいます。", "kime")); R.Add(P("最後まで、自分のカードを信じる！", "angry"));
                return R;
            }
            if (kind == "match" && cid == "eri" && opp == "p01")
            { R.Add(P("レイン！？", "gasp")); R.Add(P("レインも参加してたんだ！", "smile")); R.Add(O(Tone(opp, "start"), "smug")); R.Add(P("久々に会えて嬉しいけど、負けられない。", "serious")); return R; }
            if (kind == "match")
            {
                R.Add(O(Tone(opp, "start")));
                if (cid == "eri") R.Add(P(L("hello", out var e1), "dream"));
                else R.Add(P(round == 0 ? "1回戦、いくよ！" : round == 1 ? "2回戦も、勢いに乗っていこう！" : "ベスト8…！ ここも勝ちきる！"));
                return R;
            }
            if (kind == "end")
            {
                string rv = Rival(cid), fn = Final(cid);
                R.Add(P(cid == "eri" ? L("win_serene", out var e2) : $"優勝…！ {me}、セレネスカード大会を制しました！", cid == "eri" ? "smile" : "cry"));
                R.Add(new TnLine { who = "op", name = Name(fn), text = $"見事でした、{me}。あなたの戦い、忘れません。", ic = fn, ex = "praise" });
                R.Add(new TnLine { who = "op", name = Name(rv), text = $"次は負けないからね、{me}！ もっと強くなって、また戦おう！", ic = rv });
                R.Add(P(Quote(cid), "surprise")); R.Add(P($"{D}の大会、優勝！ これからも、カードと一緒に歩いていく。", "smile2"));
                if (cid == "eri")
                {
                    R.Add(P(L("s_trophy", out var e3), "smile2"));
                    R.Add(new TnLine { who = "op", name = "アナ", text = "エリ、おかえりなさい。紅茶、ちょうど淹れたところですよ。", ic = "ana" });
                    R.Add(P(L("s_shop_ana", out var e4), "surprise"));
                }
            }
            return R;
        }
        public static string Title(string kind, int round) => kind == "intro" ? "大会開始" : kind == "end" ? "ENDING" : kind == "semi" ? "ライバル対決" : kind == "final" ? "決勝戦" : RoundName[Mathf.Clamp(round, 0, 4)];

        // ---- 見た会話・エンディング・優勝の記録（PlayerPrefs） ----
        static HashSet<string> Set(string k) => new HashSet<string>(PlayerPrefs.GetString("sereness." + k, "").Split(',').Where(x => x.Length > 0));
        static bool Add(string k, string v) { var s = Set(k); if (!s.Add(v)) return false; PlayerPrefs.SetString("sereness." + k, string.Join(",", s)); PlayerPrefs.Save(); return true; }
        public static bool Seen(string cid, string kind) => Set("tnSeen").Contains(cid + ":" + kind);
        public static void MarkSeen(string cid, string kind) { Add("tnSeen", cid + ":" + kind); if (kind == "end") Add("tnEnd", cid); }
        public static bool EndSeen(string cid) => Set("tnEnd").Contains(cid);
        public static int EndCount => Set("tnEnd").Count;
        public static bool FlawWin(string cid, string diff) => Set("tnFlawK").Contains(cid + ":" + diff);
        public static string FirstDate(string cid, string diff) { var s = PlayerPrefs.GetString($"sereness.tnFirst.{cid}:{diff}", ""); return s == "" ? null : s; }
        public static int Wins(string cid, string diff) { int n = 0; foreach (var kv in PlayerPrefs.GetString("sereness.tnWins", "").Split(',')) { var a = kv.Split('='); if (a.Length == 2 && a[0] == cid + ":" + diff) int.TryParse(a[1], out n); } return n; }

        /// <summary>優勝したときの報酬・称号・記録・実績。deckKind：cafe/fairy/clock/""</summary>
        public static List<string> Champion(string cid, string diff, int attempt, string deckKind)
        {
            var key = cid + ":" + diff;
            if (FirstDate(cid, diff) == null) { PlayerPrefs.SetString($"sereness.tnFirst.{key}", DateTime.Now.ToString("yyyy/MM/dd")); PlayerPrefs.Save(); }
            if (attempt == 1) Add("tnFlawK", key);
            var list = new List<(string k, int v, string s)> { ("coin", J.I(J.G(J.G(Data, "diff"), diff), "coin"), null) };
            if (Add("tnFirstDiff", diff)) { list.Add(("gem", J.I(J.G(J.G(Data, "diff"), diff), "gem"), null)); if (diff == "vhard") list.Add(("premium", 1, null)); }
            if (Add("tnCharFirst", cid)) list.Add(("gem", 100, null));
            Profile.Grant(list, "大会で優勝");
            var outp = list.Select(Profile.RewardText).ToList();
            var titles = new List<string> { "セレネスカードカップ優勝者", $"{Name(cid)}で優勝" }; if (diff == "vhard") titles.Add("VERY HARD覇者");
            foreach (var t in titles) { Profile.AddTitle(t); outp.Add($"称号「{t}」"); }
            if (Profile.GrantIcon(16)) outp.Add("キャラクターアイコン No.17");
            if (deckKind != "") Add("tnKind", deckKind);
            foreach (var nu in TnUnlock.Champion(cid, diff, attempt)) outp.Add($"新キャラクター「{Name(nu)}」解放");
            outp.AddRange(CheckAchv());
            return outp;
        }

        public static string DeckKind(IEnumerable<string> ids)
        {
            var L = ids.Select(CardDef.Of).Where(c => c != null).ToList();
            int N(Func<CardDef, bool> f) => L.Count(f);
            return N(x => x.name.Contains("カフェ")) >= 15 ? "cafe" : N(x => x.name.Contains("童話") || x.name.Contains("鬼")) >= 15 ? "fairy" : N(x => x.name.Contains("時計塔")) >= 15 ? "clock" : "";
        }

        // ---- 実績 ----
        public static List<(string id, string name, string desc, int gem)> Achv =>
            J.L(J.G(Data, "achv")).Select(o => { var a = J.L(o); return (J.Str(a[0]), J.Str(a[1]), J.Str(a[2]), Int(a[3])); }).ToList();
        static IEnumerable<string> AllIds => Chars.Select(t => J.Str(J.L(t)[0]));
        static bool WonAny(string diff) => AllIds.Any(c => TnUnlock.Won(c, diff));
        static bool WonChar(string c) => DiffKeys.Any(d => TnUnlock.Won(c, d));
        static bool Test(string id)
        {
            switch (id)
            {
                case "first": return TnUnlock.Total >= 1;
                case "easy": case "normal": case "hard": case "vhard": return WonAny(id);
                case "flaw": return Set("tnFlawK").Count > 0;
                case "cafe": case "fairy": case "clock": return Set("tnKind").Contains(id);
                case "unl32": return AllIds.All(TnUnlock.Has);
                case "all32": return AllIds.All(WonChar);
                case "all32vh": return AllIds.All(c => TnUnlock.Won(c, "vhard"));
            }
            return false;
        }
        public static bool AchvGot(string id) => Set("tnAchv").Contains(id);
        public static List<string> CheckAchv()
        {
            var got = new List<string>();
            foreach (var a in Achv) if (!AchvGot(a.id) && Test(a.id)) { Add("tnAchv", a.id); Profile.AddGems(a.gem, $"実績「{a.name}」"); got.Add($"実績「{a.name}」 ジェム {a.gem}"); }
            return got;
        }
    }
}

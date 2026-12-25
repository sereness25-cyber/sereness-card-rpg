// ログインボーナス（7日で1周）と毎日ミッション（毎日0時に3つ入れかわる）。ブラウザ版の dlLogin / dlInit / msAdd / missionsHTML と同じ決まり
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Sereness
{
    public static class Daily
    {
        public static readonly List<(string k, int v, string s)>[] LoginRew =
        {
            new List<(string, int, string)> { ("coin", 500, null) }, new List<(string, int, string)> { ("gem", 50, null) }, new List<(string, int, string)> { ("coin", 1000, null) },
            new List<(string, int, string)> { ("ticket", 1, null) }, new List<(string, int, string)> { ("gem", 100, null) }, new List<(string, int, string)> { ("coin", 2000, null) },
            new List<(string, int, string)> { ("gem", 300, null), ("ticket", 2, null) },
        };
        // 並びはブラウザ版と同じ（同じ日なら同じミッションになる）
        public static readonly (string k, string t, int n, (string k, int v, string s) r)[] Pool =
        {
            ("tcg", "カードバトルで3回対戦する", 3, ("coin", 300, null)), ("tcgwin", "カードバトルで1回勝つ", 1, ("coin", 300, null)),
            ("tower", "カードタワーに1回挑戦する", 1, ("gem", 30, null)), ("pack", "カードパックを1個開ける", 1, ("coin", 200, null)),
            ("rpg", "RPGで戦闘に3回勝つ", 3, ("coin", 300, null)), ("pon", "カードでポン！で1回対戦する", 1, ("coin", 200, null)),
            ("ponbuy", "カード自販機で1回カードを買う", 1, ("gem", 20, null)),
        };
        public static readonly (string k, int v, string s) All = ("gem", 50, null);   // 3つ全部クリアのボーナス

        const string Key = "sereness.daily";
        public static string Last; public static int Streak, Total; static string day; public static List<string> List = new List<string>();
        public static Dictionary<string, int> Prog = new Dictionary<string, int>(); public static List<string> Got = new List<string>(); public static bool AllGot;
        static bool loaded;

        public static string DayKey(DateTime d) => d.ToString("yyyy-MM-dd");
        static void Load()
        {
            if (loaded) return; loaded = true;
            var a = PlayerPrefs.GetString(Key, "").Split('|');
            if (a.Length < 8) return;
            Last = a[0] == "" ? null : a[0]; int.TryParse(a[1], out Streak); int.TryParse(a[2], out Total); day = a[3];
            List = a[4].Split(',').Where(x => x.Length > 0).ToList();
            foreach (var kv in a[5].Split(',').Where(x => x.Contains("="))) { var q = kv.Split('='); int.TryParse(q[1], out var v); Prog[q[0]] = v; }
            Got = a[6].Split(',').Where(x => x.Length > 0).ToList(); AllGot = a[7] == "1";
        }
        static void Save()
        {
            PlayerPrefs.SetString(Key, $"{Last}|{Streak}|{Total}|{day}|{string.Join(",", List)}|{string.Join(",", Prog.Select(kv => kv.Key + "=" + kv.Value))}|{string.Join(",", Got)}|{(AllGot ? 1 : 0)}");
            PlayerPrefs.Save();
        }
        /// <summary>日付が変わっていたらミッションを入れかえる</summary>
        public static void Init()
        {
            Load(); var today = DayKey(DateTime.Now);
            if (day == today && List.Count == 3) return;
            uint h = 0; foreach (var ch in today) h = unchecked(h * 31 + ch);
            var pick = new List<string>();
            while (pick.Count < 3) { h = (uint)(((double)h * 1103515245.0 + 12345.0) % 4294967296.0); /* ブラウザ版（JavaScript の数の計算）と同じ結果にする */ var k = Pool[(h >> 8) % (uint)Pool.Length].k; if (!pick.Contains(k)) pick.Add(k); }
            day = today; List = pick; Prog.Clear(); Got.Clear(); AllGot = false; Save();
        }
        /// <summary>その日はじめてなら、ログインボーナスを渡す（戻り値：もらった日の番号 1〜7。0＝今日はもうもらった）</summary>
        public static int Login()
        {
            Init(); var today = DayKey(DateTime.Now);
            if (Last == today) return 0;
            Streak = Last == DayKey(DateTime.Now.AddDays(-1)) ? Streak % 7 + 1 : 1;   // 続けてログインで進む。1日空くと1日目から
            Last = today; Total++;
            Profile.Grant(LoginRew[Streak - 1], $"ログインボーナス{Streak}日目");
            Save();
            return Streak;
        }
        public static (string k, string t, int n, (string k, int v, string s) r) Def(string k) => Pool.First(p => p.k == k);
        public static void Add(string k, int n = 1)
        {
            Init(); if (!List.Contains(k)) return;
            Prog[k] = Math.Min(Def(k).n, P(k) + n); Save();
        }
        public static int P(string k) => Prog.TryGetValue(k, out var v) ? v : 0;
        public static bool Done(string k) => P(k) >= Def(k).n;
        public static bool AllDone => List.All(k => Got.Contains(k));
        public static int Claimable() { Init(); return List.Count(k => Done(k) && !Got.Contains(k)) + (AllDone && !AllGot ? 1 : 0); }
        /// <summary>受け取る（k＝ミッション、"all"＝3つ全部のボーナス）。戻り値：もらったもの</summary>
        public static string Claim(string k)
        {
            Init();
            if (k == "all") { if (!AllDone || AllGot) return null; AllGot = true; Profile.Grant(new List<(string, int, string)> { All }, "毎日ミッション"); Save(); return Profile.RewardText(All); }
            if (!List.Contains(k) || !Done(k) || Got.Contains(k)) return null;
            Got.Add(k); var r = Def(k).r; Profile.Grant(new List<(string, int, string)> { r }, "毎日ミッション"); Save();
            return Profile.RewardText(r);
        }
        /// <summary>ほかの場所からのできごとをつなぐ（アプリの起動時に1回）</summary>
        public static void Wire()
        {
            Battle.OnWin = () => Add("rpg");
            Pon.OnEvent = k => Add(k);
            Collection.OnOpen = () => Add("pack");
            Inf.GemHook = (n, why) => Profile.AddGems(n, why);
        }
    }

    public partial class App
    {
        int loginDay; bool loginChecked; string msGot;

        /// <summary>タイトルを開いたとき：今日のログインボーナス</summary>
        void LoginCheck() { if (loginChecked) return; loginChecked = true; loginDay = Daily.Login(); }

        void LoginGUI()
        {
            Dialog(out var inner, $"ログインボーナス {loginDay}日目");
            var r = Daily.LoginRew[loginDay - 1];
            Ui.Text(new Rect(inner.x, inner.y + 6, inner.width, 24), "今日のログインボーナスを受け取りました！", 14, Color.white, TextAnchor.MiddleCenter, false);
            Ui.Text(new Rect(inner.x, inner.y + 36, inner.width, 50), string.Join("\n", r.Select(Profile.RewardText)), 18, Ui.Gold2, TextAnchor.MiddleCenter, false);
            float bw = (inner.width - 6 * 6) / 7, y = inner.y + 96;
            for (int i = 0; i < 7; i++) DayBox(new Rect(inner.x + i * (bw + 6), y, bw, 70), i, 9);
            if (Ui.Button(new Rect(inner.x, inner.yMax - 46, inner.width, 42), "OK", 15)) loginDay = 0;
        }

        void DayBox(Rect b, int i, int fs)
        {
            bool got = i < Daily.Streak, today = i == Daily.Streak - 1;
            Ui.Box(b, today ? new Color(0.62f, 0.32f, 0.85f, 0.6f) : got ? new Color(0.2f, 0.4f, 0.3f, 0.6f) : new Color(1, 1, 1, 0.06f), i == 6 ? Ui.Gold2 : new Color(Ui.Gold.r, Ui.Gold.g, Ui.Gold.b, 0.5f), today ? 2 : 1);
            Ui.Text(new Rect(b.x, b.y + 2, b.width, 16), $"{i + 1}日目", fs, Ui.Gold2, TextAnchor.MiddleCenter, false);
            Ui.Text(new Rect(b.x + 2, b.y + 18, b.width - 4, b.height - 20), string.Join("\n", Daily.LoginRew[i].Select(RwShort)) + (got ? "\n<color=#9fe8a8>✓</color>" : ""), fs, Color.white, TextAnchor.UpperCenter, false);
        }
        static string RwShort((string k, int v, string s) x) => x.k == "coin" ? $"コイン{x.v:N0}" : x.k == "gem" ? $"ジェム{x.v:N0}" : x.k == "ticket" ? $"パック×{x.v}" : Profile.RewardText(x);

        void MissionsGUI()
        {
            float W = Ui.W, H = Ui.H; Daily.Init();
            Ui.Fill(new Rect(0, 0, W, H), new Color(0.07f, 0.05f, 0.13f));
            Ui.Block = msGot != null;
            TopBar("ミッション", "title");
            float lw = W * 0.42f, x = 16, y = 60;
            Ui.Text(new Rect(x, y, lw, 20), "ログインボーナス（続けてログインで進みます・7日で1周）", 12, Ui.Gold2, TextAnchor.MiddleLeft, false); y += 26;
            float bw = (lw - 3 * 8) / 4, bh = 84;
            for (int i = 0; i < 7; i++) DayBox(new Rect(x + (i % 4) * (bw + 8), y + (i / 4) * (bh + 8), bw, bh), i, 11);
            y += (bh + 8) * 2 + 6;
            Ui.Text(new Rect(x, y, lw, 20), $"ログインした日数：合計 {Daily.Total}日", 11, new Color(1, 1, 1, 0.7f), TextAnchor.MiddleLeft, false);

            float rx = x + lw + 24, rw = W - rx - 16; y = 60;
            Ui.Text(new Rect(rx, y, rw, 20), "今日のミッション（毎日0時に入れかわります）", 12, Ui.Gold2, TextAnchor.MiddleLeft, false); y += 26;
            void Row(string head, string t, string rew, bool got, bool can, string k)
            {
                var r = new Rect(rx, y, rw, 64);
                Ui.Box(r, can ? new Color(0.45f, 0.3f, 0.1f, 0.5f) : new Color(1, 1, 1, got ? 0.03f : 0.06f), can ? Ui.Gold2 : new Color(Ui.Gold.r, Ui.Gold.g, Ui.Gold.b, 0.35f), 1);
                Ui.Text(new Rect(r.x + 8, r.y, 60, r.height), head, 15, got ? new Color(0.6f, 1f, 0.7f) : Color.white, TextAnchor.MiddleCenter, false);
                Ui.Text(new Rect(r.x + 74, r.y + 8, r.width - 200, 24), t, 14, got ? new Color(1, 1, 1, 0.55f) : Color.white, TextAnchor.MiddleLeft, false);
                Ui.Text(new Rect(r.x + 74, r.y + 34, r.width - 200, 20), "報酬：" + rew, 11, Ui.Gold2, TextAnchor.MiddleLeft, false);
                var br = new Rect(r.xMax - 120, r.y + 14, 110, 36);
                if (got) Ui.Text(br, "受け取り済み", 11, new Color(1, 1, 1, 0.55f), TextAnchor.MiddleCenter, false);
                else if (can) { if (Ui.Button(br, "受け取る", 13, new Color(0.8f, 0.55f, 0.15f))) { msGot = Daily.Claim(k); Sfx.Play("fx"); } }
                else Ui.Text(br, "挑戦中", 11, new Color(1, 1, 1, 0.55f), TextAnchor.MiddleCenter, false);
                y += 72;
            }
            foreach (var k in Daily.List)
            {
                var d = Daily.Def(k); bool got = Daily.Got.Contains(k);
                Row(got ? "✓" : $"{Daily.P(k)}/{d.n}", d.t, Profile.RewardText(d.r), got, !got && Daily.Done(k), k);
            }
            Row(Daily.AllGot ? "✓" : "★", "3つ全部クリア", Profile.RewardText(Daily.All), Daily.AllGot, !Daily.AllGot && Daily.AllDone, "all");
            Ui.Block = false;
            if (msGot != null)
            {
                Dialog(out var inner, "受け取りました");
                Ui.Text(new Rect(inner.x, inner.y + 10, inner.width, 60), msGot, 18, Ui.Gold2, TextAnchor.MiddleCenter, false);
                if (Ui.Button(new Rect(inner.x, inner.yMax - 46, inner.width, 42), "OK", 15)) msGot = null;
            }
        }
    }
}

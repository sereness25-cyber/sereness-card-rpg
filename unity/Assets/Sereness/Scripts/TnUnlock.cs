// 大会キャラの解放（ブラウザ版の SAVE.tn と同じ考え方）
// 条件：init＝はじめから / total:N＝大会で累計N回優勝 / win:id＝そのキャラで優勝 / hard＝HARD以上で優勝
//       vhard＝VERY HARDで優勝 / flaw＝1回目の挑戦で優勝 / def＝大会で対戦して勝つ
// 保存：PlayerPrefs（sereness.tnUnl＝解放したid、sereness.tnWins＝「id:むずかしさ」=回数、sereness.tnDef＝倒した相手、
//       sereness.tnFlaw＝無敗で優勝したことがあるか）
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Sereness
{
    public static class TnUnlock
    {
        static HashSet<string> unl, def; static Dictionary<string, int> wins; static bool loaded;
        /// <summary>まだ見せていない「NEW CHARACTER」</summary>
        public static readonly List<string> NewQueue = new List<string>();

        static List<object> List => J.L(Db.Get("tournament_chars"));
        static string Cond(string id) { var t = List.FirstOrDefault(x => J.Str(J.L(x)[0]) == id); return t != null && J.L(t).Count > 6 ? J.Str(J.L(t)[6]) : "init"; }

        static void Load()
        {
            if (loaded) return; loaded = true;
            unl = new HashSet<string>(PlayerPrefs.GetString("sereness.tnUnl", "").Split(',').Where(s => s.Length > 0));
            def = new HashSet<string>(PlayerPrefs.GetString("sereness.tnDef", "").Split(',').Where(s => s.Length > 0));
            wins = new Dictionary<string, int>();
            foreach (var kv in PlayerPrefs.GetString("sereness.tnWins", "").Split(',').Where(s => s.Contains("=")))
            { var a = kv.Split('='); if (int.TryParse(a[1], out var n)) wins[a[0]] = n; }
            foreach (var t in List) { var id = J.Str(J.L(t)[0]); if (Cond(id) == "init") unl.Add(id); }
            Check(true);
        }
        static void Save()
        {
            PlayerPrefs.SetString("sereness.tnUnl", string.Join(",", unl));
            PlayerPrefs.SetString("sereness.tnDef", string.Join(",", def));
            PlayerPrefs.SetString("sereness.tnWins", string.Join(",", wins.Select(kv => kv.Key + "=" + kv.Value)));
            PlayerPrefs.Save();
        }

        /// <summary>デバッグ：全員を解放</summary>
        public static void UnlockAll() { Load(); foreach (var t in List) unl.Add(J.Str(J.L(t)[0])); Save(); }
        public static bool Has(string id) { Load(); return unl.Contains(id); }
        public static int Total { get { Load(); return wins.Values.Sum(); } }
        public static bool Flaw { get => PlayerPrefs.GetInt("sereness.tnFlaw", 0) == 1; set { PlayerPrefs.SetInt("sereness.tnFlaw", value ? 1 : 0); PlayerPrefs.Save(); } }
        public static int UnlockedCount { get { Load(); return List.Count(t => unl.Contains(J.Str(J.L(t)[0]))); } }
        /// <summary>そのキャラで、そのむずかしさで優勝したか</summary>
        public static bool Won(string id, string diff) { Load(); return wins.TryGetValue(id + ":" + diff, out var n) && n > 0; }

        static bool Ok(string id)
        {
            var c = Cond(id).Split(':'); var k = c[0]; var v = c.Length > 1 ? c[1] : "";
            switch (k)
            {
                case "init": return true;
                case "total": return Total >= int.Parse(v);
                case "win": return wins.Any(kv => kv.Value > 0 && kv.Key.StartsWith(v + ":"));
                case "hard": return wins.Any(kv => kv.Value > 0 && (kv.Key.EndsWith(":hard") || kv.Key.EndsWith(":vhard")));
                case "vhard": return wins.Any(kv => kv.Value > 0 && kv.Key.EndsWith(":vhard"));
                case "flaw": return Flaw;
                case "def": return def.Contains(id);
            }
            return false;
        }

        /// <summary>条件を満たしたキャラを解放する。新しく解放したキャラの id を返す</summary>
        public static List<string> Check(bool quiet = false)
        {
            Load();
            var got = new List<string>();
            foreach (var t in List) { var id = J.Str(J.L(t)[0]); if (!unl.Contains(id) && Ok(id)) { unl.Add(id); got.Add(id); } }
            if (got.Count > 0) { Save(); if (!quiet) NewQueue.AddRange(got); }
            return got;
        }

        /// <summary>大会で相手に勝った</summary>
        public static List<string> Defeated(string opp) { Load(); if (def.Add(opp)) Save(); return Check(); }
        /// <summary>大会で優勝した（attempt＝何回目の挑戦か）</summary>
        public static List<string> Champion(string cid, string diff, int attempt)
        {
            Load();
            var key = cid + ":" + diff; wins[key] = (wins.TryGetValue(key, out var n) ? n : 0) + 1;
            if (attempt == 1) Flaw = true;
            Save(); return Check();
        }

        public static string Text(string id, System.Func<string, string> name)
        {
            var c = Cond(id).Split(':'); var v = c.Length > 1 ? c[1] : "";
            switch (c[0])
            {
                case "init": return "はじめから使えます";
                case "total": return $"大会で累計{v}回優勝する";
                case "win": return $"「{name(v)}」で大会に優勝する";
                case "hard": return "HARD以上の難易度で優勝する";
                case "vhard": return "VERY HARDで優勝する";
                case "flaw": return "1回目の挑戦で大会に優勝する（一度も負けずに優勝）";
                case "def": return "大会で対戦して勝つ";
            }
            return "";
        }
    }
}

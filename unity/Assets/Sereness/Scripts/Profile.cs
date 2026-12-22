// プレイヤーのレベル・経験値・ジェム・名前・アイコン・称号（ブラウザ版の SAVE.lv / gems / icons / titles と同じ決まり）
// レベル：最大100。Lv → Lv+1 に必要な経験値は 80＋20×(Lv−1)。
// ごほうび：毎レベル コイン200 ／ 5レベルごと ジェム100・カードパック1 ／ 10レベルごと アイコン ／ Lv50・Lv100 特別。
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Sereness
{
    public static class Profile
    {
        public const int LvCap = 100;
        public static int Need(int lv) => 80 + 20 * (lv - 1);
        public static readonly Dictionary<string, (int win, int lose, int draw)> ExpTable = new Dictionary<string, (int, int, int)>
        { { "cpu", (60, 20, 30) }, { "story", (120, 30, 40) } };

        static int GI(string k, int d) => PlayerPrefs.GetInt("sereness." + k, d);
        static void SI(string k, int v) { PlayerPrefs.SetInt("sereness." + k, v); PlayerPrefs.Save(); }
        static string GS(string k, string d = "") => PlayerPrefs.GetString("sereness." + k, d);
        static void SS(string k, string v) { PlayerPrefs.SetString("sereness." + k, v); PlayerPrefs.Save(); }

        public static int Lv { get => GI("lv", 1); set => SI("lv", value); }
        public static int Exp { get => GI("exp", 0); set => SI("exp", value); }
        public static int TotalExp { get => GI("totalExp", 0); set => SI("totalExp", value); }
        public static int Gems { get => GI("gems", 0); set => SI("gems", Mathf.Max(0, value)); }
        public static string Name { get => GS("pname", "プレイヤー"); set => SS("pname", value); }
        public static int Avatar { get => GI("avatar", -1); set => SI("avatar", value); }
        public static List<int> LvGot => GS("lvGot").Split(',').Where(x => x.Length > 0).Select(int.Parse).ToList();
        public static List<string> Titles => GS("titles").Split('|').Where(x => x.Length > 0).ToList();
        public static void AddTitle(string t) { var l = Titles; if (!l.Contains(t)) { l.Add(t); SS("titles", string.Join("|", l)); } }

        // ジェムの履歴（最新100件）："日付\t増減\t理由"
        public static List<(string day, int n, string why)> GemLog => GS("gemLog").Split('\n').Where(x => x.Contains("\t"))
            .Select(x => { var a = x.Split('\t'); return (a[0], int.Parse(a[1]), a.Length > 2 ? a[2] : ""); }).ToList();
        public static void AddGems(int n, string why)
        {
            if (n == 0) return;
            Gems += n;
            var l = GemLog; l.Add((System.DateTime.Now.ToString("yyyy/MM/dd"), n, why));
            SS("gemLog", string.Join("\n", l.Skip(Mathf.Max(0, l.Count - 100)).Select(g => $"{g.day}\t{g.n}\t{g.why}")));
        }

        // ---- アイコン（st/av0〜）：0〜5 はじめから、6〜15 はレベル10ごと、16 は大会優勝、47・48 はカードタワー、それ以外はジェムで交換 ----
        public const int IconCount = 72, IconPrice = 300;
        public static List<int> Icons
        {
            get { var s = GS("icons", "0,1,2,3,4,5"); return s.Split(',').Where(x => x.Length > 0).Select(int.Parse).ToList(); }
        }
        public static bool HasIcon(int i) => i < 0 || Icons.Contains(i);
        public static bool GrantIcon(int i)
        {
            if (i < 0 || HasIcon(i)) return false;
            var l = Icons; l.Add(i); SS("icons", string.Join(",", l)); return true;
        }
        public static string IconSrc(int i) => i < 6 ? "start" : i < 16 ? "level" : i == 16 ? "story" : i == 47 || i == 48 ? "tower" : i >= 49 && i < 59 ? "event" : i >= 59 && i < 65 ? "achv" : i >= 65 ? "rank" : "shop";
        public static string IconCond(int i)
        {
            switch (IconSrc(i))
            {
                case "start": return "はじめから所持";
                case "level": return $"プレイヤーレベル{(i - 5) * 10}で解放";
                case "story": return "セレネスカード大会で優勝すると解放";
                case "tower": return $"カードタワー{(i == 47 ? 30 : 100)}階を初回クリア";
                case "event": return "期間限定イベント報酬";
                case "achv": return "実績達成で解放";
                case "rank": return "ランクマッチ シーズン報酬";
                default: return $"ジェム{IconPrice}と交換";
            }
        }

        // ---- レベルのごほうび ----
        public static List<(string k, int v, string s)> Rewards(int lv)
        {
            var r = new List<(string, int, string)> { ("coin", 200, null) };
            if (lv % 5 == 0) { r.Add(("gem", 100, null)); r.Add(("ticket", 1, null)); }
            if (lv % 10 == 0) r.Add(("icon", 5 + lv / 10, null));
            if (lv == 50) { r.Add(("gem", 1000, null)); r.Add(("premium", 1, null)); }
            if (lv == 100) { r.Add(("gem", 3000, null)); r.Add(("premium", 3, null)); r.Add(("title", 0, "セレネスの伝説")); }
            return r;
        }
        public static string RewardText((string k, int v, string s) x) =>
            x.k == "coin" ? $"コイン {x.v:N0}" : x.k == "gem" ? $"ジェム {x.v:N0}" : x.k == "ticket" ? $"カードパック {x.v}個" : x.k == "premium" ? $"UR確定パック {x.v}個" : x.k == "srTicket" ? $"SR以上確定パック {x.v}個"
            : x.k == "icon" ? $"キャラクターアイコン No.{x.v + 1}" : x.k == "title" ? $"称号「{x.s}」" : "";
        public static void Grant(List<(string k, int v, string s)> list, string why)
        {
            foreach (var x in list)
            {
                if (x.k == "coin") Party.Coins += x.v;
                else if (x.k == "gem") AddGems(x.v, why);
                else if (x.k == "ticket") for (int i = 0; i < x.v; i++) Collection.Ticket();
                else if (x.k == "premium") for (int i = 0; i < x.v; i++) Collection.Ticket("UR");
                else if (x.k == "srTicket") for (int i = 0; i < x.v; i++) Collection.Ticket("SR");
                else if (x.k == "icon") GrantIcon(x.v);
                else if (x.k == "title") AddTitle(x.s);
            }
        }

        /// <summary>まだ見せていないレベルアップ（画面に「LEVEL UP!」を出す）</summary>
        public static readonly List<(int lv, List<(string k, int v, string s)> r)> LvUps = new List<(int, List<(string, int, string)>)>();

        /// <summary>経験値を足す。何レベルも上がることがある。ごほうびはその場でもらえる</summary>
        public static void GainExp(int n)
        {
            if (n <= 0) return;
            TotalExp += n;
            if (Lv >= LvCap) return;
            int exp = Exp + n, lv = Lv; var got = LvGot;
            while (lv < LvCap && exp >= Need(lv))
            {
                exp -= Need(lv); lv++;
                if (!got.Contains(lv)) { var r = Rewards(lv); Lv = lv; Grant(r, $"Lv.{lv}到達"); got.Add(lv); LvUps.Add((lv, r)); }
            }
            Lv = lv; Exp = lv >= LvCap ? 0 : exp;
            SS("lvGot", string.Join(",", got));
        }
        /// <summary>対戦の結果で経験値をもらう（kind："cpu" か "story"、w：0勝ち 1負け -1引き分け）。もらった量を返す</summary>
        public static int BattleExp(string kind, int w)
        {
            var t = ExpTable[kind]; int n = w == 0 ? t.win : w == 1 ? t.lose : t.draw;
            GainExp(n); return n;
        }
        /// <summary>まだもらっていないレベルのごほうびを受け取る（レベルロード）</summary>
        public static bool Claim(int lv)
        {
            var got = LvGot; if (got.Contains(lv) || Lv < lv) return false;
            Grant(Rewards(lv), $"Lv.{lv}到達"); got.Add(lv); SS("lvGot", string.Join(",", got)); return true;
        }
    }
}

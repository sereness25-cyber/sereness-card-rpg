// RPG の会話イベント（data/talks.json）。順番ではなく、そのときの場所・パーティ・できごとに合わせて出る。ブラウザ版の rpgTalk と同じ
// ev：world（ワールドマップ）／enter（ダンジョンに入った）／clear（初クリアのあと）／town（町）。lines：[話す人, 表情, セリフ]（sys＝ナレーション）
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Sereness
{
    public static class Talk
    {
        public class Line { public string who, ex, text; }
        static readonly List<string> Q = new List<string>();   // あとで出す会話（"clear:3" など）
        public static void Queue(string ev, int area) => Q.Add(ev + ":" + area);

        static HashSet<string> seen;
        static HashSet<string> Seen => seen ?? (seen = new HashSet<string>(PlayerPrefs.GetString("sereness.talk", "").Split(',').Where(x => x.Length > 0)));
        public static void ResetSeen() => seen = null;
        static void Mark(string id) { Seen.Add(id); PlayerPrefs.SetString("sereness.talk", string.Join(",", Seen)); PlayerPrefs.Save(); }

        /// <summary>ブラウザ版の when（条件）。ctx：町の名前／ワールドが物語の世界か</summary>
        static bool When(string id, string ctx)
        {
            var cl = Dungeon.Cleared;
            switch (id)
            {
                case "tut_start": return !cl.Contains(1);
                case "story1": return cl.Contains(7) && ctx == "story";
                case "lib1": return ctx == "library";
                case "aca1": return ctx == "academy";
                case "town1": return ctx == "capital";
                case "in17": return !Party.Joined.Contains("stella");
                case "pr_re": return cl.Contains(1);
                case "lv20": return Party.Members.All(m => Party.Get(m).lv >= 20);
                case "lv50": return Party.Members.All(m => Party.Get(m).lv >= 50);
            }
            return true;
        }

        /// <summary>出せる会話があれば、そのセリフを返す（一度出した会話は二度と出ない）</summary>
        public static List<Line> Find(string ev, int area = 0, string ctx = null)
        {
            foreach (var T in J.L(Db.Get("talks")))
            {
                var id = J.S(T, "id"); if (Seen.Contains(id) || J.S(T, "ev") != ev) continue;
                int a = J.I(T, "area", 0); if (a != 0 && a != area) continue;
                if (!When(id, ctx)) continue;
                var need = J.L(J.G(T, "need")).Select(J.Str).ToList(); if (!need.All(Party.Members.Contains)) continue;
                var guest = J.L(J.G(T, "guest")).Select(J.Str).ToList();
                bool InP(string who) => who == "sys" || Party.Members.Contains(who) || guest.Contains(who) || (ev == "world" || ev == "clear") && (who == "eri" || who == "ana" || who == "p01") && Party.Joined.Contains(who);
                var L = J.L(J.G(T, "lines")).Select(l => J.L(l)).Where(l => l.Count >= 3 && InP(J.Str(l[0]))).Select(l => new Line { who = J.Str(l[0]), ex = J.Str(l[1]), text = J.Str(l[2]) }).ToList();
                if (!L.Any(l => l.who != "sys")) continue;
                Mark(id); return L;
            }
            if (ev == "enter" && Random.value < .3f && Party.Members.Count > 0)   // ひとこと
            {
                var who = Party.Members[Random.Range(0, Party.Members.Count)]; var B = J.L(J.G(Db.Get("banter"), who));
                if (B.Count > 0) { var b = J.L(B[Random.Range(0, B.Count)]); return new List<Line> { new Line { who = who, ex = J.Str(b[0]), text = J.Str(b[1]) } }; }
            }
            return null;
        }

        /// <summary>ワールドマップを開いたとき：たまっている会話 → world の会話</summary>
        public static List<Line> Check(string ctx)
        {
            while (Q.Count > 0) { var p = Q[0].Split(':'); Q.RemoveAt(0); var L = Find(p[0], int.Parse(p[1]), ctx); if (L != null) return L; }
            return Find("world", 0, ctx);
        }
    }
}

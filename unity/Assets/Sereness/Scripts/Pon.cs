// カードでポン！（カード自販機）と、カードでポン！対戦（5枚で勝負、先に3勝で勝ち）
// ブラウザ版の PON_CARDS / ponBuy / pbNew / pbPlay と同じ決まり。保存は PlayerPrefs "sereness.pon"（JSON）
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Sereness
{
    public class PonCard
    {
        public string id, name, series, rarity, quote, desc, image;
        public int number, weight, power;
        public string No => "No." + number.ToString("000");
    }

    public class PonSeries { public string id, name; public int no; public bool open; }

    public class PonHist { public long t; public string series, id; public int coin; public bool fresh; }

    /// <summary>対戦で使う1枚（k は手札の場所、used は出したか）</summary>
    public class PbSlot { public int k; public string id; public bool used; }

    public class PbGame
    {
        public List<PbSlot> me, cpu;
        public int[] win = new int[2];
        public int round; public bool over; public string result; public int reward;
        public int sel = -1;
        // いま見せている勝負（m＝自分のカード、c＝CPUのカード、r＝0自分の勝ち/1CPUの勝ち/-1引き分け）
        public string showM, showC; public int showR; public bool showing;
    }

    public static class Pon
    {
        public const int Price = 300;                                    // 1回のコイン（仮）
        public static readonly Dictionary<string, int> Reward = new Dictionary<string, int> { { "win", 50 }, { "draw", 20 }, { "lose", 10 } };

        public static readonly PonSeries[] Series = {
            new PonSeries { id = "CP-SERIES-001", no = 1, name = "カフェの仲間たち", open = true },
            new PonSeries { id = "CP-SERIES-002", no = 2, name = "童話大戦" },
            new PonSeries { id = "CP-SERIES-003", no = 3, name = "時計塔の秘密" },
            new PonSeries { id = "CP-SERIES-004", no = 4, name = "幻想の英雄" },
            new PonSeries { id = "CP-SERIES-005", no = 5, name = "スペシャルコレクション" },
        };

        static PonCard C(string id, int no, string name, string rar, int w, int pow, string img, string quote, string desc)
            => new PonCard { id = id, number = no, name = name, series = "CP-SERIES-001", rarity = rar, weight = w, power = pow, image = img, quote = quote, desc = desc };

        public static readonly PonCard[] Cards = {
            C("CP-001", 1, "エリ", "R", 40, 1500, "pon/cp_001", "今日は、ゆっくりしていこ？", "カフェの時間は、ちょっと特別なんだよね♪"),
            C("CP-002", 2, "アナ", "R", 40, 1000, "pon/cp_002", "焦らなくて大丈夫。みんなと一緒なら、きっと勝てます", "カフェの仲間たちをまとめる、しっかり者のリーダー。"),
            C("CP-003", 3, "エリ＆アナ", "SR", 15, 2000, "pon/cp_003", "これからも、ずっと一緒！", "カフェで出会った、大切な親友。"),
            C("CP-004", 4, "エリ＆アナ", "SSR", 5, 2000, "pon/cp_004", "最高の時間を、これからも一緒に！", "カフェで出会い、深まった特別な絆。"),
            C("CP-006", 6, "エリ＆レイン", "SR", 12, 1900, "pon/cp_006", "レイン久しぶりだね！", "幼馴染と久々の再会"),
            C("CP-007", 7, "エリ＆レイン", "SR", 12, 1900, "pon/cp_007", "背、高くなった？", "幼馴染と久々の再会"),
            C("CP-008", 8, "剣士 レイン", "SSR", 4, 2400, "pon/cp_008", "この一太刀で、決めるぜ。", "一閃で勝負を決める剣士"),
            C("CP-009", 9, "魔王 セレネ", "UR", 1, 4000, "pon/cp_009", "さあ、私を超えてみなさい。", "圧倒的な魔力を誇る魔王"),
        };
        public static readonly Dictionary<string, PonCard> ById = Cards.ToDictionary(c => c.id);

        // ---- 保存するもの ----
        public static Dictionary<string, int> Owned = new Dictionary<string, int>();
        public static List<PonHist> Hist = new List<PonHist>();
        public static string Cur = "CP-SERIES-001";                     // 自販機で選んでいるシリーズ
        public static List<string> Deck = new List<string>();
        public static int RecWin, RecLose, RecDraw;
        static bool loaded;

        const string Key = "sereness.pon";

        public static void Load()
        {
            if (loaded) return; loaded = true;
            var o = Json.Parse(PlayerPrefs.GetString(Key, "")) as Dictionary<string, object>;
            if (o == null) return;
            if (J.O(J.G(o, "owned")) is Dictionary<string, object> ow) foreach (var kv in ow) Owned[kv.Key] = (int)Math.Round(kv.Value is double d ? d : 0);
            foreach (var h in J.L(J.G(o, "hist"))) Hist.Add(new PonHist { t = (long)J.D(h, "t"), series = J.S(h, "s"), id = J.S(h, "id"), coin = J.I(h, "coin"), fresh = J.B(h, "fresh") });
            Cur = J.S(o, "series", Cur);
            Deck = J.L(J.G(o, "deck")).Select(J.Str).Where(ById.ContainsKey).ToList();
            RecWin = J.I(o, "win"); RecLose = J.I(o, "lose"); RecDraw = J.I(o, "draw");
        }

        public static void Store()
        {
            var o = new Dictionary<string, object>
            {
                { "owned", Owned.ToDictionary(kv => kv.Key, kv => (object)kv.Value) },
                { "hist", Hist.Select(h => (object)new Dictionary<string, object> { { "t", (double)h.t }, { "s", h.series }, { "id", h.id }, { "coin", h.coin }, { "fresh", h.fresh } }).ToList() },
                { "series", Cur }, { "deck", Deck.Cast<object>().ToList() },
                { "win", RecWin }, { "lose", RecLose }, { "draw", RecDraw },
            };
            PlayerPrefs.SetString(Key, JsonW.Write(o)); PlayerPrefs.Save();
        }

        public static int Have(string id) => Owned.TryGetValue(id, out var n) ? n : 0;
        public static List<PonCard> SeriesCards(string sid) => Cards.Where(c => c.series == sid).OrderBy(c => c.number).ToList();
        /// <summary>集めた種類・全部の種類・％</summary>
        public static (int n, int tot, int pct) Rate(string sid)
        {
            var s = SeriesCards(sid); int n = s.Count(c => Have(c.id) > 0);
            return (n, s.Count, s.Count > 0 ? n * 100 / s.Count : 0);
        }

        static PonCard Draw(List<PonCard> pool)
        {
            float r = UnityEngine.Random.value * pool.Sum(c => c.weight);
            foreach (var c in pool) { r -= c.weight; if (r < 0) return c; }
            return pool[pool.Count - 1];
        }

        /// <summary>1回買う：コインを払う → 抽選 → 保存（演出はそのあと。スキップしても結果は同じ）</summary>
        /// <summary>毎日ミッション用（"ponbuy"＝自販機で買った、"pon"＝対戦した）</summary>
        public static Action<string> OnEvent;
        public static (PonCard card, bool fresh)? Buy()
        {
            Load();
            var pool = SeriesCards(Cur);
            if (pool.Count == 0 || Party.Coins < Price) return null;
            var c = Draw(pool); bool fresh = Have(c.id) == 0;
            Party.Coins -= Price; Owned[c.id] = Have(c.id) + 1; OnEvent?.Invoke("ponbuy");
            Hist.Add(new PonHist { t = DateTimeOffset.Now.ToUnixTimeMilliseconds(), series = Cur, id = c.id, coin = Price, fresh = fresh });
            if (Hist.Count > 100) Hist.RemoveRange(0, Hist.Count - 100);
            Store();
            return (c, fresh);
        }

        // ---- 対戦 ----
        /// <summary>持っている枚数ぶんだけ編成できる</summary>
        public static List<string> OwnedCopies() => Cards.SelectMany(c => Enumerable.Repeat(c.id, Have(c.id))).ToList();
        /// <summary>保存したデッキのうち、いま持っているカードだけ（5枚まで）</summary>
        public static List<string> ValidDeck()
        {
            var left = Cards.ToDictionary(c => c.id, c => Have(c.id)); var d = new List<string>();
            foreach (var id in Deck) if (left.TryGetValue(id, out var n) && n > 0) { left[id] = n - 1; d.Add(id); }
            return d.Take(5).ToList();
        }
        public static bool CanAdd(List<string> deck, string id) => deck.Count < 5 && deck.Count(x => x == id) < Have(id);
        /// <summary>おまかせ：POWER の高い順に5枚</summary>
        public static List<string> AutoDeck() => OwnedCopies().OrderByDescending(id => ById[id].power).Take(5).ToList();

        public static PbGame NewGame()
        {
            var mine = ValidDeck(); if (mine.Count < 5) return null;
            var pool = SeriesCards(Cur); if (pool.Count == 0) pool = Cards.ToList();
            var g = new PbGame
            {
                me = mine.Select((id, i) => new PbSlot { k = i, id = id }).ToList(),
                cpu = Enumerable.Range(0, 5).Select(i => new PbSlot { k = i, id = Draw(pool).id }).ToList(),
            };
            return g;
        }

        /// <summary>両者が1枚ずつ出して同時に公開。CPU はランダムに出す</summary>
        public static void Play(PbGame g, int k)
        {
            if (g == null || g.over || g.showing) return;
            var m = g.me.FirstOrDefault(x => x.k == k && !x.used); if (m == null) return;
            var left = g.cpu.Where(x => !x.used).ToList();
            var c = left[UnityEngine.Random.Range(0, left.Count)];
            m.used = c.used = true; g.round++;
            int a = ById[m.id].power, b = ById[c.id].power, r = a > b ? 0 : b > a ? 1 : -1;
            if (r >= 0) g.win[r]++;
            g.showM = m.id; g.showC = c.id; g.showR = r; g.showing = true; g.sel = -1;
            Sfx.Play(r == 0 ? "fx" : r == 1 ? "hit" : "click");
            if (g.win[0] >= 3 || g.win[1] >= 3 || g.round >= 5)
            {
                g.over = true; g.result = g.win[0] > g.win[1] ? "win" : g.win[1] > g.win[0] ? "lose" : "draw";
                if (g.result == "win") RecWin++; else if (g.result == "lose") RecLose++; else RecDraw++;
                g.reward = Reward[g.result]; Party.Coins += g.reward; OnEvent?.Invoke("pon");
                Store();
            }
        }
    }
}

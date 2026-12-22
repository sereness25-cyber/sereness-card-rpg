// CPU の考え方と、デッキを自動で組むしくみ
using System;
using Random = UnityEngine.Random;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Sereness.Tcg
{
    public static class Decks
    {
        // AIタイプ → デッキの傾向（ブラウザ版の TN_AI と ST_THEME）
        public static string ThemeOf(string ai)
        {
            switch (ai)
            {
                case "balance": return "control"; case "combo": return "equip"; case "attack": return "aggro";
                case "defense": return "heal"; case "disrupt": return "rush"; case "expand": return "support";
                case "long": return "heal"; case "magic": return "magic"; default: return "control";
            }
        }
        public static string ThemeName(string t)
        {
            switch (t)
            {
                case "magic": return "魔法コントロール"; case "rush": return "連続攻撃"; case "aggro": return "高火力速攻";
                case "equip": return "装備強化"; case "heal": return "守り重視"; case "support": return "サポート連鎖"; default: return "総合コントロール";
            }
        }
        /// <summary>デッキに合わせて進化デッキを作る（進化元がデッキにある進化カード。最大5枚）</summary>
        public static List<string> EvoFor(List<string> deck)
        {
            var l = new List<string>();
            bool Has(string id) => deck.Contains(id);
            if (Has("S019") || Has("S147")) { l.Add("S013"); l.Add("S013"); l.Add("S014"); }
            if (Has("S023") && Has("S232")) l.Add("S035");
            if (Has("S100") && Has("S094")) l.Add("S169");
            if (deck.Any(id => id == "S001" || id == "S002") && !l.Contains("S013") && deck.Any(id => id == "S019")) l.Add("S013");
            return l.Take(Rule.EvoMax).ToList();
        }
        static int Rar(string r) => r == "UR" ? 5 : r == "SSR" ? 4 : r == "SR" ? 3 : r == "R" ? 2 : 1;

        static double Score(string theme, CardDef d)
        {
            bool ch = d.IsChar;
            switch (theme)
            {
                case "magic": return (d.job == "sorcerer" ? 9 : 0) + (ch ? d.atk : 0);
                case "rush": return (d.job == "attacker" ? 8 : 0) + (d.id == "S020" ? 9 : 0) - d.cost * 1.2;
                case "aggro": return (ch ? d.atk * 2.2 - d.cost : 0) + (d.job == "attacker" ? 4 : 0);
                case "equip": return (d.type == "equip" ? 12 : 0) + (ch ? d.hp * 0.8 : 0);
                case "heal": return (d.job == "defender" ? 7 : 0) + (ch ? d.hp * 0.8 : 0);
                case "support": return (d.job == "supporter" ? 8 : 0) + (d.name.Contains("カフェ") ? 3 : 0);
                default: return Rar(d.rarity) * 2 + (ch ? 2 : 0);
            }
        }

        /// <summary>テーマに合わせて40枚を組む（いまは Unity版で使えるカードだけ）</summary>
        /// <summary>bias＝カードごとの加点（カードタワーのエリアの色など）、noise＝ばらつき（小さいほど強いカードがそろう）、rng＝決まった並び（ボスの固定デッキ）</summary>
        public static List<string> Build(string theme, double rare = 0, Func<CardDef, double> bias = null, double noise = 2.5, System.Random rng = null)
        {
            var pool = CardDef.All.Values.Where(d => d.Ready && d.type != "evolution" && d.type != "cost").ToList();
            var cur = new Dictionary<int, int> { { 1, 5 }, { 2, 7 }, { 3, 8 }, { 4, 7 }, { 5, 5 }, { 6, 4 }, { 7, 4 } };
            var cnt = new Dictionary<int, int>(); var nc = new Dictionary<string, int>(); var list = new List<string>();
            int eqN = 0;
            while (list.Count < Rule.Deck && pool.Count > 0)
            {
                CardDef best = null; double bs = -1e9;
                foreach (var d in pool)
                {
                    if ((nc.TryGetValue(d.name, out var n) ? n : 0) >= Rule.CopyMax) continue;
                    if (d.type == "equip" && eqN >= (theme == "equip" ? 10 : 5)) continue;
                    int k = Mathf.Clamp(d.cost, 1, 7);
                    double v = Score(theme, d) + rare * Rar(d.rarity) + ((cur.TryGetValue(k, out var c0) ? c0 : 4) - (cnt.TryGetValue(k, out var c1) ? c1 : 0)) * 2 + (d.IsChar ? 3 : 0) + (bias != null ? bias(d) : 0) + (rng != null ? rng.NextDouble() : Random.value) * noise;
                    if (v > bs) { bs = v; best = d; }
                }
                if (best == null) break;
                list.Add(best.id);
                nc[best.name] = (nc.TryGetValue(best.name, out var m) ? m : 0) + 1;
                int kk = Mathf.Clamp(best.cost, 1, 7); cnt[kk] = (cnt.TryGetValue(kk, out var m2) ? m2 : 0) + 1;
                if (best.type == "equip") eqN++;
            }
            return list;
        }
    }

    /// <summary>CPU：1回呼ぶごとに1つ行動する（画面で1手ずつ見せるため）。もうやることがなければ false</summary>
    public static class Cpu
    {
        /// <summary>手かげん（フリーマッチの EASY など）：出せるカードを出さない・攻撃しない確率</summary>
        public static float SkipPlay, SkipAtk;

        public static bool Step(Game g, int pi)
        {
            if (g.status != "playing" || g.cur != pi) return false;
            var me = g.P(pi); var op = g.P(1 - pi);
            if (g.phase == "main")
            {
                // 1. コストを置く：すぐには出せない高いカードか、いちばん弱いカード
                if (g.CostWhy(pi) == "" && me.hand.Count > 0)
                {
                    int canPay = me.cost.Count + 1;
                    var c = me.hand.Where(h => !h.D.Ready || h.D.type == "cost").FirstOrDefault()
                         ?? (me.cost.Count < 6 ? me.hand.OrderByDescending(h => h.D.cost > canPay + 2 ? 100 + h.D.cost : -Value(h.D)).First()
                                               : me.hand.OrderBy(h => Value(h.D)).First());
                    if (me.hand.Count > 1 || me.cost.Count < 3) { g.PlaceCost(pi, c); return true; }
                }
                // システムの「発動」
                var ac = me.sys.FirstOrDefault(s => Effects.CpuAct(g, pi, s));
                if (ac != null) { Effects.Activate(g, pi, ac); return true; }
                var ua = me.chars.FirstOrDefault(x => Effects.UActWhy(g, pi, x) == "");   // ユニットの効果（進化・プリンセス）
                if (ua != null) { Effects.UActivate(g, pi, ua); return true; }
                if (SkipPlay > 0 && Random.value < SkipPlay) { g.ToBattle(pi); return true; }   // 手かげん
                // 2. 魔法・アイテム・システム（使う価値があるものだけ）
                var sp = me.hand.Where(h => !h.D.IsChar && h.D.type != "equip" && h.D.type != "cost" && g.WhyNot(pi, h) == "" && Effects.CpuWants(g, pi, h))
                              .OrderByDescending(h => h.D.cost).FirstOrDefault();
                if (sp != null) { g.Play(pi, sp); return true; }
                // 3. キャラを出す（高いものから）
                var ch = me.hand.Where(h => h.D.IsChar && g.WhyNot(pi, h) == "").OrderByDescending(h => h.D.cost * 10 + h.D.atk + h.D.hp).FirstOrDefault();
                if (ch != null) { g.Play(pi, ch); return true; }
                // 3. 装備（いちばん強いキャラへ）
                var eq = me.hand.Where(h => h.D.type == "equip" && g.WhyNot(pi, h) == "").OrderByDescending(h => h.D.cost).FirstOrDefault();
                if (eq != null)
                {
                    var t = me.chars.Where(x => g.EquipOk(pi, eq, x)).OrderByDescending(x => g.Atk(pi, x) + g.CurHp(pi, x)).FirstOrDefault();
                    if (t != null) { g.Play(pi, eq, t); return true; }
                }
                g.ToBattle(pi);
                return true;
            }
            if (g.phase == "battle")
            {
                foreach (var x in me.chars.OrderByDescending(y => y.Has("lure")).ToList())
                {
                    if (g.AtkWhy(pi, x) != "") continue;
                    if (SkipAtk > 0 && Random.value < SkipAtk) { x.attacks = 0; continue; }   // 手かげん
                    var ts = g.AttackTargets(pi, x, out bool master);
                    int A = g.Atk(pi, x), H = g.CurHp(pi, x);
                    // 倒せて、こちらは倒れない相手を優先。なければマスター。守護がいれば守護
                    var good = ts.Where(t => g.CurHp(1 - pi, t) <= A && g.Atk(1 - pi, t) < H).OrderByDescending(t => g.Atk(1 - pi, t) + t.D.cost).FirstOrDefault();
                    if (!master) good = good ?? ts.OrderBy(t => g.CurHp(1 - pi, t)).FirstOrDefault();
                    if (good == null && !master) { x.attacks = 0; continue; }
                    if (good == null && master && op.hp <= me.chars.Where(y => g.AtkWhy(pi, y) == "").Sum(y => g.Atk(pi, y))) { if (!g.Attack(pi, x, null)) x.attacks = 0; return true; }
                    if (good == null && master)
                    {
                        // 相手のキャラが強ければ、相打ちで止めることもある
                        var trade = ts.Where(t => g.CurHp(1 - pi, t) <= A && g.Atk(1 - pi, t) >= 4 && t.D.cost >= x.D.cost).FirstOrDefault();
                        if (!g.Attack(pi, x, trade)) x.attacks = 0;
                        return true;
                    }
                    if (!g.Attack(pi, x, good)) x.attacks = 0;
                    return true;
                }
                if (!g.EndTurn(pi)) foreach (var x in me.chars) x.f.Remove("lure");   // 念のため（止まらないように）
                return true;
            }
            return false;
        }

        static double Value(CardDef d) => d.IsChar ? d.atk + d.hp + d.cost : d.cost;
    }
}

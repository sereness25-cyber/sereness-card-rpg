// カードごとの効果
// ブラウザ版では、カードの効果は1枚ずつプログラムで書かれている（234種類）。ここに同じものを1枚ずつ移していく。
// ここに登録したカードは「効果まで動く」。まだのカードは、キャラ・装備なら能力値だけで戦い、魔法などはデッキに入らない。
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Sereness.Tcg
{
    public class Def
    {
        public Func<Game, int, Card, string> why;                 // 使えない理由（なければ null）
        public Action<Game, int, Card, int> use;                  // 魔法・アイテムを使った（int は払ったコスト）
        public Action<Game, int, Unit, bool, bool> summon;        // 場に出た（手札から？, 墓地から？）
        public Action<Game, int, Unit, string> destroyed;         // このユニットが破壊された
        public Action<Game, int, Card> sysStart, sysEnd;          // システム：自分のターン開始時／終了時
        public Action<Game, int, Unit> unitStart, unitEnd;        // ユニット：自分のターン開始時／終了時
        public Func<Game, int, Card, bool> cpu;                   // CPU：いま使う価値があるか
        public Func<Game, int, Card, string> actWhy;              // システムの「発動」：できない理由
        public Action<Game, int, Card> act;                       // システムの「発動」
        public Func<Game, int, Unit, string> uactWhy;             // ユニットの「効果を使う」：できない理由
        public Action<Game, int, Unit> uact;                      // ユニットの「効果を使う」
        public string uactName;
    }

    public static partial class Effects
    {
        static Dictionary<string, Def> defs;
        static readonly HashSet<string> passive = new HashSet<string>();   // 場にいるだけで働くカード（下の各フックで処理）
        static Dictionary<string, Def> Defs { get { if (defs == null) { defs = new Dictionary<string, Def>(); Build(); } return defs; } }

        public static bool Has(string id) { var _ = Defs; return defs.ContainsKey(id) || passive.Contains(id); }
        static Def Get(string id) => Defs.TryGetValue(id, out var d) ? d : null;
        static void On(string id, Func<Game, int, Card, string> why = null, Action<Game, int, Card, int> use = null, Action<Game, int, Unit, bool, bool> summon = null,
            Action<Game, int, Unit, string> destroyed = null, Action<Game, int, Card> sysStart = null, Action<Game, int, Card> sysEnd = null,
            Action<Game, int, Unit> unitStart = null, Action<Game, int, Unit> unitEnd = null, Func<Game, int, Card, bool> cpu = null,
            Func<Game, int, Card, string> actWhy = null, Action<Game, int, Card> act = null,
            Func<Game, int, Unit, string> uactWhy = null, Action<Game, int, Unit> uact = null, string uactName = null)
            => defs[id] = new Def { why = why, use = use, summon = summon, destroyed = destroyed, sysStart = sysStart, sysEnd = sysEnd, unitStart = unitStart, unitEnd = unitEnd, cpu = cpu, actWhy = actWhy, act = act, uactWhy = uactWhy, uact = uact, uactName = uactName };

        /// <summary>ユニットの「効果を使う」ボタンの名前（null なら使える効果なし）</summary>
        public static string UActName(Unit x) => Get(x.id)?.uact != null ? (Get(x.id).uactName ?? "効果を使う") : null;
        public static string UActWhy(Game g, int pi, Unit x)
        {
            var d = Get(x.id); if (d?.uact == null) return null;
            if (g.status != "playing" || g.cur != pi || g.phase != "main") return "自分のメインフェイズにだけ使えます";
            if (g.pending != null) return "選択中の処理を先に終えてください";
            return d.uactWhy?.Invoke(g, pi, x) ?? "";
        }
        public static bool UActivate(Game g, int pi, Unit x)
        {
            if (g.Owner(x) != pi || UActWhy(g, pi, x) != "") return false;
            Get(x.id).uact(g, pi, x); g.Check(); return true;
        }

        /// <summary>システムの「発動」ができるか（空ならできる。null なら発動できるカードではない）</summary>
        public static string ActWhy(Game g, int pi, Card s)
        {
            var d = Get(s.id); if (d?.act == null) return null;
            if (g.status != "playing" || g.cur != pi || g.phase != "main") return "自分のメインフェイズにだけ発動できます";
            if (g.pending != null) return "選択中の処理を先に終えてください";
            return d.actWhy?.Invoke(g, pi, s) ?? "";
        }
        public static bool Activate(Game g, int pi, Card s)
        {
            if (!g.P(pi).sys.Contains(s) || ActWhy(g, pi, s) != "") return false;
            g.Log($"システム「{s.D.name}」を発動");
            Get(s.id).act(g, pi, s); g.Check(); return true;
        }
        public static bool CpuAct(Game g, int pi, Card s) { var d = Get(s.id); return d?.act != null && ActWhy(g, pi, s) == "" && (d.cpu == null || d.cpu(g, pi, s)); }
        static void Passive(params string[] ids) { foreach (var i in ids) passive.Add(i); }

        // ================= 道具（よく使う処理） =================
        static List<Unit> Mine(Game g, int pi) => g.P(pi).chars;
        static List<Unit> Foes(Game g, int pi) => g.P(1 - pi).chars;
        static bool OnField(Game g, int pi, string id) => g.P(pi).chars.Any(x => x.id == id);
        static bool OnFieldName(Game g, int pi, string w) => g.P(pi).chars.Any(x => x.D.name.Contains(w));
        static bool HasSys(Game g, int pi, string id) => g.P(pi).sys.Any(s => s.id == id);
        static int Fairies(Game g, int pi) => g.P(pi).chars.Count(x => x.D.Fairy);
        static int Cnt(Game g, int pi, Func<Unit, bool> f) => g.P(pi).chars.Count(f);
        /// <summary>相手の魔法で選べる相手ユニット（夜番 ノエルの「選ばれない」を除く）</summary>
        static List<Unit> Targetable(Game g, int pi, Func<Unit, bool> f = null) => Foes(g, pi).Where(x => !(x.Has("shroudUntil") && x.F("shroudUntil") > g.turn) && (f == null || f(x))).ToList();
        static double KillScore(Game g, int pi, Unit x, int dmg) { int q = 1 - pi; return (g.CurHp(q, x) <= dmg ? 100 : 0) + g.Atk(q, x) * 3 + x.D.cost + Math.Min(dmg, g.CurHp(q, x)); }
        static double Strong(Game g, int q, Unit x) => g.Atk(q, x) * 3 + g.CurHp(q, x) + x.D.cost;

        /// <summary>ユニットを1体選ぶ</summary>
        static void PickU(Game g, int pi, IEnumerable<Unit> list, string label, Func<Unit, double> score, Action<Unit> then, bool optional = false)
            => g.Choose(new Pick { pi = pi, label = label, opts = list.Cast<object>().ToList(), optional = optional, score = o => score((Unit)o), then = r =>
            {
                if (r.Count > 0 && Dodge(g, pi, (Unit)r[0])) { if (!optional) then(null); return; }
                if (r.Count > 0) then((Unit)r[0]); else if (!optional) then(null);
            } });
        /// <summary>歯車兎 ルッカ：相手の効果で選ばれたら、コスト1枚を墓地に送って手札に戻る</summary>
        static bool Dodge(Game g, int pi, Unit x)
        {
            int q = g.Owner(x); if (q < 0 || q == pi || x.id != "S193" || g.P(q).cost.Count == 0) return false;
            SendCost(g, q, 1); g.Log("歯車兎 ルッカ：コスト1枚を墓地に送り、手札に戻った"); g.Bounce(x); return true;
        }
        /// <summary>振子守 リュシエル：マスターが相手の効果でダメージを受ける時、最大4を肩代わり</summary>
        public static int MasterReduce(Game g, int pi, int n)
        {
            if (g.cur == pi || n < 2) return n;
            var x = g.P(pi).chars.FirstOrDefault(y => y.id == "S098");
            if (x == null || g.P(pi).cost.Count == 0 || !g.TakeOnce(pi, "リュシエル")) return n;
            int r = Math.Min(4, n); SendCost(g, pi, 1); g.Log($"振子守 リュシエル：マスターへのダメージを{r}減らし、自分が受けた"); g.Damage(x, r, "effect");
            return n - r;
        }
        /// <summary>ユニットを何体か選ぶ</summary>
        static void PickUs(Game g, int pi, IEnumerable<Unit> list, int max, string label, Func<Unit, double> score, Action<List<Unit>> then)
            => g.Choose(new Pick { pi = pi, label = label, opts = list.Cast<object>().ToList(), optional = true, max = max, score = o => score((Unit)o), then = r => then(r.Cast<Unit>().ToList()) });
        /// <summary>カードを選ぶ（手札・デッキ・墓地など）</summary>
        static void PickC(Game g, int pi, IEnumerable<Card> list, int max, string label, Func<Card, double> score, Action<List<Card>> then, bool optional = true)
            => g.Choose(new Pick { pi = pi, label = label, opts = list.Cast<object>().ToList(), optional = optional, max = max, score = o => score((Card)o), then = r => then(r.Cast<Card>().ToList()) });
        /// <summary>文字の選択肢から選ぶ</summary>
        static void PickS(Game g, int pi, string label, string[] opts, Func<string, double> score, Action<string> then)
            => g.Choose(new Pick { pi = pi, label = label, opts = opts.Cast<object>().ToList(), score = o => score((string)o), then = r => then(r.Count > 0 ? (string)r[0] : null) });

        static double CardVal(Card c) => c.D.IsChar ? c.D.atk + c.D.hp + c.D.cost * 1.5 : c.D.cost * 2 + 1;

        /// <summary>デッキ（と墓地）から条件に合うカードを1枚手札に加える</summary>
        static void Fetch(Game g, int pi, Func<CardDef, bool> f, string what, bool deck = true, bool grave = false, Action<Card> then = null, int max = 1)
        {
            var pl = g.P(pi);
            var l = (deck ? pl.deck : new List<Card>()).Concat(grave ? pl.grave : new List<Card>()).Where(c => f(c.D)).ToList();
            if (l.Count == 0) { g.Log($"{what}が見つからなかった"); then?.Invoke(null); return; }
            PickC(g, pi, l, max, $"手札に加える{what}を選んでください", CardVal, r =>
            {
                foreach (var c in r)
                {
                    bool fromDeck = pl.deck.Remove(c); if (!fromDeck) pl.grave.Remove(c);
                    pl.hand.Add(c); g.Log($"「{c.D.name}」を手札に加えた");
                    if (fromDeck) Game.Shuffle(pl.deck);
                }
                then?.Invoke(r.FirstOrDefault());
            });
        }
        /// <summary>デッキ・墓地から条件に合うユニットを場に出す</summary>
        static void Call(Game g, int pi, Func<CardDef, bool> f, string what, int max, bool deck, bool grave, Action<List<Unit>> then = null, bool noEffect = false, bool optional = true)
        {
            var pl = g.P(pi);
            int room = Rule.CharMax - pl.chars.Count; max = Math.Min(max, room);
            var l = (deck ? pl.deck : new List<Card>()).Concat(grave ? pl.grave : new List<Card>()).Where(c => c.D.IsChar && f(c.D)).ToList();
            if (l.Count == 0 || max <= 0) { if (max > 0) g.Log($"{what}がいなかった"); then?.Invoke(new List<Unit>()); return; }
            PickC(g, pi, l, max, $"場に出す{what}を選んでください（{max}体まで）", CardVal, r =>
            {
                var outL = new List<Unit>();
                foreach (var c in r)
                {
                    bool fromDeck = pl.deck.Remove(c), fromGrave = !fromDeck && pl.grave.Remove(c);
                    var u = g.Summon(pi, c, false, fromGrave, noEffect); if (u != null) outL.Add(u);
                }
                if (deck) Game.Shuffle(pl.deck);
                then?.Invoke(outL);
            }, optional);
        }
        /// <summary>デッキの上から n 枚を見て、条件に合うカードを手札に加え、残りはデッキの下へ</summary>
        static void LookTop(Game g, int pi, int n, Func<CardDef, bool> f, string what, int take = 1, Action<List<Card>> then = null)
        {
            var pl = g.P(pi); var top = pl.deck.Skip(Math.Max(0, pl.deck.Count - n)).Reverse().ToList();
            if (top.Count == 0) { then?.Invoke(new List<Card>()); return; }
            g.Log($"デッキの上から{top.Count}枚を見た");
            PickC(g, pi, top.Where(c => f(c.D)), take, $"手札に加える{what}を選んでください", CardVal, r =>
            {
                foreach (var c in r) { pl.deck.Remove(c); pl.hand.Add(c); g.Log($"「{c.D.name}」を手札に加えた"); }
                foreach (var c in top.Where(c => !r.Contains(c))) { pl.deck.Remove(c); pl.deck.Insert(0, c); }   // 残りはデッキの下
                then?.Invoke(r);
            });
        }
        /// <summary>デッキの一番上を見て、いらなければデッキの下へ</summary>
        static void PeekTop(Game g, int pi)
        {
            var pl = g.P(pi); if (pl.deck.Count == 0) return;
            var c = pl.deck[pl.deck.Count - 1];
            PickS(g, pi, $"デッキの一番上は「{c.D.name}」（コスト{c.D.cost}）でした", new[] { "そのまま", "デッキの下に置く" },
                s => s == "そのまま" ? (c.D.cost <= pl.cost.Count + 1 ? 1 : 0) : (c.D.cost <= pl.cost.Count + 1 ? 0 : 1),
                s => { if (s == "デッキの下に置く") { pl.deck.Remove(c); pl.deck.Insert(0, c); g.Log("デッキの一番上をデッキの下に置いた"); } });
        }
        /// <summary>デッキの上を見て並べ替える（いちばん出しやすいカードを上に）</summary>
        static void SortTop(Game g, int pi, int n)
        {
            var pl = g.P(pi); int k = Math.Min(n, pl.deck.Count); if (k <= 0) return;
            var top = pl.deck.GetRange(pl.deck.Count - k, k);
            pl.deck.RemoveRange(pl.deck.Count - k, k);
            int can = pl.cost.Count + 1;
            pl.deck.AddRange(top.OrderBy(c => c.D.cost <= can ? CardVal(c) : -10 - c.D.cost));   // 最後（＝一番上）が良いカード
            g.Log($"デッキの上から{k}枚を見て並べ替えた");
        }
        /// <summary>墓地から手札へ</summary>
        static void GraveToHand(Game g, int pi, Func<CardDef, bool> f, string what, int max = 1, Action<List<Card>> then = null)
        {
            var pl = g.P(pi); var l = pl.grave.Where(c => f(c.D)).ToList();
            if (l.Count == 0) { then?.Invoke(new List<Card>()); return; }
            PickC(g, pi, l, max, $"手札に戻す{what}を選んでください", CardVal, r =>
            {
                foreach (var c in r) { pl.grave.Remove(c); pl.hand.Add(c); g.Log($"墓地の「{c.D.name}」を手札に戻した"); }
                then?.Invoke(r);
            });
        }
        /// <summary>手札1枚をデッキの下へ戻して1枚引く（できるなら）</summary>
        static void Cycle(Game g, int pi, string who, Func<Card, bool> f = null, int draw = 1, Action after = null)
        {
            var pl = g.P(pi); var l = pl.hand.Where(c => f == null || f(c)).ToList();
            int can = pl.cost.Count + 2;
            PickC(g, pi, l, 1, $"{who}：デッキの一番下に戻す手札を選んでください（戻すと{draw}枚引きます）", c => c.D.cost > can ? 5 + c.D.cost : -1, r =>
            {
                if (r.Count > 0) { pl.hand.Remove(r[0]); pl.deck.Insert(0, r[0]); g.Log($"{who}：手札1枚をデッキの下に戻して{draw}枚引いた"); g.Draw(pi, draw); }
                after?.Invoke();
            });
        }

        /// <summary>コストゾーンのカードを墓地に送る（使用済みから）。送った枚数を返す</summary>
        public static int SendCost(Game g, int pi, int n)
        {
            var pl = g.P(pi); int k = 0;
            for (int i = 0; i < n && pl.cost.Count > 0; i++)
            {
                var s = pl.cost.FirstOrDefault(c => c.used) ?? pl.cost[pl.cost.Count - 1];
                pl.cost.Remove(s); pl.grave.Add(s.card);
                if (pl.costGoneTurn != g.turn) { pl.costGoneTurn = g.turn; pl.costGone.Clear(); }
                pl.costGone.Add(s.card); k++;
                if (s.card.id == "S185" && g.TakeOnce(pi, "ティック")) LookTop(g, pi, 3, d => d.Clock, "「時計塔」カード");   // 伝令鳥 ティック
            }
            if (k > 0)
            {
                g.Log($"{pl.name}はコストゾーンのカード{k}枚を墓地に送った");
                CostSent(g, pi, k);
            }
            return k;
        }
        /// <summary>カードをコストゾーンに置く（効果で）</summary>
        public static bool PutCost(Game g, int pi, Card c, bool used)
        {
            var pl = g.P(pi); if (pl.cost.Count >= Rule.CostMax) return false;
            pl.cost.Add(new CostSlot { card = c, used = used });
            CostPlaced(g, pi, c, false);
            return true;
        }
        static void CostSent(Game g, int pi, int k)
        {
            var pl = g.P(pi);
            if (HasSys(g, pi, "S135") && g.TakeOnce(pi, "分針工房")) PeekTop(g, pi);
            foreach (var x in pl.chars.ToList())
                foreach (var e in x.eq)
                    if (e.id == "S141" && x.dmg > 0 && g.TakeOnce(pi, "金環ブローチ")) { g.Log("金環ブローチ：HPを1回復"); g.Heal(x, 1); }
            if (OnField(g, pi, "S188") && pl.chars.Any(x => x.dmg > 0) && g.TakeOnce(pi, "エルシア"))
                PickU(g, pi, pl.chars.Where(x => x.dmg > 0), "エルシア：HPを2回復するユニットを選んでください", x => x.dmg, x => { if (x != null) g.Heal(x, 2); });
        }

        // ================= ゲームから呼ばれるところ =================
        public static string WhyNot(Game g, int pi, Card c)
        {
            var d = Get(c.id);
            if (c.id == "S010" && HasSys(g, pi, "S010")) return "「ピークタイム」は自分の場に1枚までです";
            return d?.why?.Invoke(g, pi, c);
        }
        public static bool CpuWants(Game g, int pi, Card c) { var d = Get(c.id); return d?.cpu == null || d.act != null || d.cpu(g, pi, c); }

        public static int BaseCost(Game g, int pi, Card c) => c.id == "S073" ? g.P(pi).cost.Count : c.D.cost;
        public static int Discount(Game g, int pi, Card c)
        {
            var pl = g.P(pi); var d = c.D; int v = 0;
            if (d.type == "equip" && g.cur == pi && HasSys(g, pi, "S107") && g.CanOnce(pi, "作業台")) v += 1;
            if (c.id == "S032" && g.cur == pi && OnField(g, pi, "S033") && g.CanOnce(pi, "黒き魔女")) v += 2;
            if (c.id == "S023" && HasSys(g, pi, "S059") && (OnField(g, pi, "S232") || OnFieldName(g, pi, "王子様")) && g.CanOnce(pi, "かぼちゃの馬車")) v += 1;
            if (d.Fairy) v += (pl.chars.Count(x => x.eq.Any(e => e.id == "S023")) > 0 ? 1 : 0) + (OnField(g, pi, "S035") ? 1 : 0);
            if (d.Clock && pl.once.TryGetValue("零時割引", out var zt) && zt == g.turn) v += 4;
            return v;
        }
        public static void Paying(Game g, int pi, Card c, int cst)
        {
            var d = c.D;
            if (d.type == "equip" && g.cur == pi && HasSys(g, pi, "S107") && g.TakeOnce(pi, "作業台")) g.Log("「旅支度の作業台」の効果：コストが1下がった");
            if (c.id == "S032" && g.cur == pi && OnField(g, pi, "S033")) g.TakeOnce(pi, "黒き魔女");
            if (d.Clock && g.P(pi).once.TryGetValue("零時割引", out var zt) && zt == g.turn) { g.P(pi).once.Remove("零時割引"); g.Log("「零時機関」の効果でコストが4下がった"); }
            if (c.id == "S023" && HasSys(g, pi, "S059") && (OnField(g, pi, "S232") || OnFieldName(g, pi, "王子様"))) g.TakeOnce(pi, "かぼちゃの馬車");
        }

        public static void Use(Game g, int pi, Card c, int cst) { var d = Get(c.id); if (d?.use != null) g.Ev("fx", pi, c.id, c.D.type == "item" ? "アイテム 発動" : "魔法 発動"); d?.use?.Invoke(g, pi, c, cst); }

        public static void Summoned(Game g, int pi, Unit x, bool fromHand, bool fromGrave)
        {
            var sh = Get(x.id)?.summon; if (sh != null) { g.Ev("fx", pi, x.id, "登場時効果 発動"); sh(g, pi, x, fromHand, fromGrave); }
            // 場に出たことに反応する他のカード
            var pl = g.P(pi);
            if (x.D.Fairy && x.D.cost == 1 && HasSys(g, pi, "S077") && pl.hand.Count > 0 && g.TakeOnce(pi, "帽子屋のお茶会")) Cycle(g, pi, "帽子屋のお茶会");
            if (x.D.name.Contains("ヘンゼル") && pl.chars.Any(y => y != x && y.id == "S037") && g.TakeOnce(pi, "グレーテル"))
            { g.Log("グレーテルの効果：相手のユニットすべてに1ダメージ"); foreach (var y in Foes(g, pi).ToList()) g.Damage(y, 1, "effect"); }
        }
        public static void Equipped(Game g, int pi, Card e, Unit x)
        {
            if (e.id == "S030" && g.P(1 - pi).sys.Count > 0 && g.cur == pi && g.TakeOnce(pi, "鬼に金棒")) KanaboBreak(g, pi);
            if (e.id == "S023" && x.id == "S232")   // ガラスの靴をシンデレラに：プリンセス シンデレラへ
            {
                var ev = g.P(pi).evo.FirstOrDefault(v => v.id == "S035");
                if (ev == null) { g.Log("進化デッキに「プリンセス シンデレラ」がない"); return; }
                int at = g.P(pi).chars.IndexOf(x); g.ToGrave(x); g.EvoSummon(pi, ev, at);
            }
        }
        static void KanaboBreak(Game g, int pi)
            => PickC(g, pi, g.P(1 - pi).sys, 1, "鬼に金棒：破壊する相手のシステムカードを選んでください", s => s.D.cost, r => { foreach (var s in r) BreakSys(g, 1 - pi, s); });
        static void BreakSys(Game g, int q, Card s) { if (g.P(q).sys.Remove(s)) { g.P(q).grave.Add(s); g.Log($"システム「{s.D.name}」を破壊した"); } }

        public static void MagicUsed(Game g, int pi, Card c)
        {
            var pl = g.P(pi); var d = c.D;
            if (d.CafeMagic && HasSys(g, pi, "S006") && pl.chars.Any(x => x.dmg > 0) && g.TakeOnce(pi, "コーヒーマシン"))
                PickU(g, pi, pl.chars.Where(x => x.dmg > 0), "コーヒーマシン：HPを1回復するユニットを選んでください", x => x.dmg, x => { if (x != null) g.Heal(x, 1); });
            if (d.type == "magic" && g.cur == pi && HasSys(g, pi, "S091") && g.TakeOnce(pi, "灯火の書庫")) { g.Log("灯火の書庫：カードを1枚引く"); g.Draw(pi, 1); }
            if (c.id == "S070" && OnField(g, pi, "S068") && g.TakeOnce(pi, "花咲かじいさん")) { g.Log("花咲かじいさん：マスターHPを1回復"); g.HealMaster(pi, 1); }
            if (d.CafeMagic && g.cur == pi) AnnaRally(g, pi);
            if (d.CafeMagic && g.CafeKindsNow(pi) == 2)
            {
                if (OnField(g, pi, "S214") && pl.chars.Count > 0 && g.TakeOnce(pi, "接客主任リゼット"))
                    PickU(g, pi, pl.chars, "リゼット：ATK+2するユニットを選んでください", x => g.Atk(pi, x) + (x.attacks > 0 ? 3 : 0), x => { if (x != null) g.TempAtk(x, 2, g.turn); });
                if (OnField(g, pi, "S219") && Foes(g, pi).Count > 0 && g.TakeOnce(pi, "マユラ"))
                    PickU(g, pi, Foes(g, pi), "マユラ：ATK-2する相手ユニットを選んでください", x => g.Atk(1 - pi, x), x => { if (x != null) g.TempAtk(x, -2, g.turn + 1); });
            }
            if (d.type == "magic" && d.name.Contains("スイーツ") && OnField(g, pi, "S011"))   // パティシエ サクラ
            {
                string key = "sweets:" + d.name;
                if (!g.CanOnce(pi, key)) return;
                g.TakeOnce(pi, key);
                int n = pl.once.Count(kv => kv.Key.StartsWith("sweets:") && kv.Value == g.turn);
                if (n == 1 && pl.chars.Any(x => x.dmg > 0) && g.TakeOnce(pi, "サクラ1")) PickU(g, pi, pl.chars.Where(x => x.dmg > 0), "サクラ：HPを2回復するユニット", x => x.dmg, x => { if (x != null) g.Heal(x, 2); });
                if (n == 2 && pl.chars.Count > 0 && g.TakeOnce(pi, "サクラ2")) PickU(g, pi, pl.chars, "サクラ：ATK+2するユニット", x => g.Atk(pi, x), x => { if (x != null) g.TempAtk(x, 2, g.turn); });
                if (n == 3 && Foes(g, pi).Count > 0 && g.TakeOnce(pi, "サクラ3")) PickU(g, pi, Foes(g, pi), "サクラ：3ダメージを与える相手ユニット", x => KillScore(g, pi, x, 3), x => { if (x != null) g.Damage(x, 3, "effect"); });
            }
        }

        public static void CostPlaced(Game g, int pi, Card c, bool fromHand)
        {
            var pl = g.P(pi);
            if (fromHand && c.id == "S039" && pl.chars.Any(x => x.D.Cafe)) { g.Log("カフェインエネルギー：マスターHPを1回復"); g.HealMaster(pi, 1); }
            if (fromHand && c.id == "S040" && Cnt(g, pi, x => x.D.Cafe) >= 2) PeekTop(g, pi);
            var pat = pl.chars.FirstOrDefault(x => x.id == "S171" && x.dmg > 0);
            if (pat != null && g.TakeOnce(pi, "パット")) g.Heal(pat, 1);
            if (!fromHand && OnField(g, pi, "S197") && Foes(g, pi).Count > 0 && g.TakeOnce(pi, "リューラ"))
                PickU(g, pi, Foes(g, pi), "リューラ：2ダメージを与える相手ユニットを選んでください", x => KillScore(g, pi, x, 2), x => { if (x != null) g.Damage(x, 2, "effect"); });
        }

        public static void TurnStart(Game g, int pi)
        {
            var pl = g.P(pi);
            foreach (var x in pl.chars.ToList())   // ファイヤーボールのやけど
                if (x.Has("burn")) { x.f.Remove("burn"); g.Log($"「{x.D.name}」にファイヤーボールの追加ダメージ"); g.Damage(x, 1, "magic"); }
            foreach (var s in pl.sys.ToList()) if (pl.sys.Contains(s)) Get(s.id)?.sysStart?.Invoke(g, pi, s);
            foreach (var x in pl.chars.ToList()) if (g.Owner(x) == pi) Get(x.id)?.unitStart?.Invoke(g, pi, x);
            foreach (var x in pl.chars.ToList())   // 鬼に金棒：相手のシステムを壊す
                if (x.eq.Any(e => e.id == "S030") && g.P(1 - pi).sys.Count > 0 && g.TakeOnce(pi, "鬼に金棒")) KanaboBreak(g, pi);
        }
        public static void TurnEnd(Game g, int pi)
        {
            var pl = g.P(pi);
            foreach (var s in pl.sys.ToList()) if (pl.sys.Contains(s)) Get(s.id)?.sysEnd?.Invoke(g, pi, s);
            foreach (var x in pl.chars.ToList()) if (g.Owner(x) == pi) Get(x.id)?.unitEnd?.Invoke(g, pi, x);
            foreach (var x in pl.chars) if (x.Has("lure") && x.F("lureSet") != g.turn) x.f.Remove("lure");   // 赤ずきんの罠は1ターンだけ
            foreach (var s in g.P(1 - pi).sys.ToList())   // 平和な日常：2回目の相手のターン終了時に墓地へ
                if (s.id == "S018") { s.f["ends"] = s.F("ends") + 1; if (s.F("ends") >= 2) { g.P(1 - pi).sys.Remove(s); g.P(1 - pi).grave.Add(s); g.Log("「平和な日常」が終わった"); } }
        }

        public static void Destroyed(Game g, int q, Unit x, string cause)
        {
            var pl = g.P(q);
            var dh = Get(x.id)?.destroyed; if (dh != null) { g.Ev("fx", q, x.id, "破壊時効果 発動"); dh(g, q, x, cause); }
            var card = pl.grave.LastOrDefault(c => c.uid == x.uid);
            // 白雪姫：「童話」ユニットが破壊されたら墓地からHP1で戻す
            if (x.D.Fairy && card != null && OnField(g, q, "S025") && g.TakeOnce(q, "白雪姫"))
            {
                pl.grave.Remove(card); var u = g.Summon(q, card, false, true, true);
                if (u != null) { u.dmg = g.MaxHp(q, u) - 1; g.Log($"白雪姫の力で「{u.D.name}」がHP1で戻った"); }
            }
            // カフェブースト：「カフェ」ユニットが破壊されたら、デッキからコスト4以下の「カフェ」ユニットを出す
            if (x.D.Cafe && HasSys(g, q, "S008") && g.TakeOnce(q, "カフェブースト"))
                Call(g, q, d => d.Cafe && d.cost <= 4, "コスト4以下の「カフェ」ユニット", 1, true, false);
        }
        public static bool PreventDestroy(Game g, int q, Unit x, string cause)
        {
            // 人魚姫：他の「童話」ユニットが相手の魔法で破壊される時、手札に戻す
            if (cause == "magic" && x.D.Fairy && x.id != "S071" && OnField(g, q, "S071") && g.TakeOnce(q, "人魚姫")) { g.Log("人魚姫の力で手札に戻った"); g.Bounce(x); return true; }
            return false;
        }

        // ---- 攻撃・戦闘 ----
        public static bool Twice(Game g, int pi, Unit x) => x.id == "S020" && new[] { "童話お供 犬", "童話お供 猿", "童話お供 キジ" }.All(n => g.P(pi).chars.Any(y => y.D.name == n));
        public static string AtkWhy(Game g, int pi, Unit x)
        {
            if (g.P(0).sys.Any(s => s.id == "S018") || g.P(1).sys.Any(s => s.id == "S018")) return "「平和な日常」の効果で、お互いのキャラは攻撃できません";
            if (x.eq.Any(e => e.id == "S030") && !x.D.Oni) return "「鬼に金棒」を装備したキャラは攻撃できません（名前に「鬼」を含むキャラは例外）";
            if (x.id == "S130" && Foes(g, pi).Count == 0) return "このユニットは相手のマスターを攻撃できません";
            return null;
        }
        public static bool IgnoreGuard(Game g, Unit a) => a.id == "S069";
        public static bool NoMaster(Game g, Unit a) => a.id == "S130";
        public static bool NoCounter(Game g, int pi, Unit x)
        {
            if (x.id == "S021") return true;
            if (x.Has("noCounter") && x.F("noCounter") == g.turn) { x.f.Remove("noCounter"); return true; }
            return false;
        }
        public static int CounterAtk(Game g, int o, Unit t, Unit attacker)
        {
            if (attacker.id == "S021") g.TempAtk(t, -1, g.turn);   // 猿：攻撃した相手のATK-1
            int B = g.Atk(o, t), pi = 1 - o;
            if (attacker.id == "S187" && B > 0 && g.P(pi).cost.Count >= 2 && (B >= g.CurHp(pi, attacker) || B >= 3) && g.TakeOnce(pi, "ヴェルナー"))
            { SendCost(g, pi, 2); g.Log("決闘人形 ヴェルナー：攻撃対象のATKをこの戦闘中0にした"); return 0; }
            return B;
        }
        public static int BattleBonus(Game g, int pi, Unit x, Unit t, bool extra)
        {
            int v = 0; var pl = g.P(pi); int gone = g.CostGoneN(pi);
            if (t != null)
            {
                if (x.id == "S065" && t.D.atk > x.D.atk) { v += 1; g.Log("一寸法師：この戦闘中ATK+1"); }
                if (x.id == "S081" && t.D.cost >= 5) { v += 2; g.Log("ジャック：この戦闘中ATK+2"); }
                if (x.id == "S175" && t.dmg > 0) { v += 1; g.Log("伝令兵 パル：この戦闘中ATK+1"); }
                if (x.id == "S161" && g.Guard(t)) { v += gone > 0 ? 2 : 1; g.Log("監察騎士 ヴェガ：この戦闘中ATK上昇"); }
                if (x.id == "S100") { int k = Math.Min(3, gone); x.f["ignX"] = k; if (k > 0) { v += k; g.Log($"イグナート：この戦闘中ATK+{k}"); } }
                if (x.id == "S212" && g.CafeKindsNow(pi) >= 2) { v += 3; g.Log("ドジっ子カフェスタッフA：この攻撃中ATK+3"); }
                int w = x.eq.Count(e => e.id == "S110"); if (w > 0) { v += w; g.Log($"練習用の木剣：この戦闘中ATK+{w}"); }
                if (extra && x.id == "S105") { v -= 2; g.Log("カイの追加攻撃：この戦闘中ATK-2"); }
            }
            if (x.id == "S183" && gone > 0) { v += 1; g.Log("秒針兵 ノクス：この戦闘中ATK+1"); }
            return v;
        }
        public static void MasterHit(Game g, int pi, Unit x, int A)
        {
            if (A <= 0) return;
            if (x.id == "S208") { g.Log("客Aの効果：マスターHPを1回復"); g.HealMaster(pi, 1); }
            if (x.id == "S069") { var t = Mine(g, pi).Where(y => y.D.Fairy).OrderByDescending(y => g.Atk(pi, y) + (y.attacks > 0 ? 3 : 0)).FirstOrDefault(); if (t != null) { g.Log("キジの効果：ATK+1"); g.AddAtk(t, 1); } }
        }
        public static void AfterBattle(Game g, int pi, Unit x, Unit t, bool killed, bool alive, bool hit, bool extra)
        {
            int o = 1 - pi; var pl = g.P(pi); int gone = g.CostGoneN(pi);
            if (alive && x.id == "S005" && hit && x.dmg > 0) { g.Log("ポルカの効果：HPを1回復"); g.Heal(x, 1); }
            if (!killed) return;
            if (x.id == "S100" && x.F("ignX") > 0) { g.Log($"イグナート：相手マスターに{x.F("ignX")}ダメージ"); g.DamageMaster(o, x.F("ignX")); }
            if (x.id == "S210" && x.F("eriMode") == 15) { g.Log("エリの力でマスターHPを1回復"); g.HealMaster(pi, 1); }
            foreach (var e in x.eq.ToList())
            {
                if (e.id == "S109" && g.TakeOnce(pi, "焦点の指輪")) { g.Log("焦点の指輪：相手マスターに1ダメージ"); g.DamageMaster(o, 1); }
                if (e.id == "S064" && alive && g.TakeOnce(pi, "打ち出の小槌")) { g.Log("打ち出の小槌：最大HP+1"); g.AddMaxHp(x, 1); }
            }
            if (x.id == "S081" && g.TakeOnce(pi, "ジャック")) { g.Log("ジャックの効果：カードを1枚引く"); g.Draw(pi, 1); }
            if (!alive) return;
            if (x.id == "S163" && x.dmg > 0 && gone > 0 && g.TakeOnce(pi, "ヴォルン")) { g.Log("歯車獣 ヴォルン：HPを2回復"); g.Heal(x, 2); }
            if (x.id == "S172" && gone > 0) { g.Log("双輪兵 ディノ：マスターHPを1回復"); g.HealMaster(pi, 1); }
            if (x.id == "S220") { x.f["shroudUntil"] = g.turn + 2; g.Log("夜番 ノエル：次の自分のターン開始時まで、相手の魔法で選ばれない"); }
            if (x.D.Cafe && g.cur == pi && HasSys(g, pi, "S227") && g.TakeOnce(pi, "晩餐会")) { g.Log("カフェの晩餐会：相手マスターに2ダメージ"); g.DamageMaster(o, 2); }
            string ex = x.id == "S105" ? "カイ" : x.id == "S169" ? "零刻騎士" : (x.id == "S195" && gone > 0) ? "ロゼッタ" : null;
            if (ex != null && !extra && Foes(g, pi).Count > 0 && g.TakeOnce(pi, ex))
            { x.attacks += 1; x.f["extraAtk"] = g.turn; x.pop = "追加攻撃"; x.popCol = new Color(1f, 0.85f, 0.4f); x.popT = 1f; g.Log($"{ex}：相手ユニットにもう1回攻撃できる"); }
        }

        // ---- 能力値の補正 ----
        public static int AtkAura(Game g, int pi, Unit x)
        {
            var d = x.D; var pl = g.P(pi); int v = 0;
            if (d.Oni) v += pl.sys.Count(s => s.id == "S029") + x.eq.Count(e => e.id == "S030");
            if (x.id == "S178") v += pl.chars.Count(y => y.D.Oni);
            if (x.id == "S020") v += Fairies(g, pi);
            if (x.id == "S031") v += x.eq.Count;
            if (x.id == "S232" && Fairies(g, pi) >= 2) v += 2;
            if (x.id == "S210" && x.F("eriMode") == 20 && x.F("eriUntil") >= g.turn) v += 5;
            if (pl.cost.Count <= 3) v += x.eq.Count(e => e.id == "S138") * 2;
            v -= g.P(1 - pi).chars.Count(y => y.id == "S229");   // 美女：相手のATK-1
            return v;
        }
        public static int HpAura(Game g, int pi, Unit x)
        {
            var pl = g.P(pi); int v = 0;
            if (x.id == "S031") v += x.eq.Count;
            if (x.id == "S177" && pl.chars.Any(y => y.D.name == "赤鬼")) v += 2;
            if (x.id == "S036" && OnFieldName(g, pi, "グレーテル")) v += 2;
            if (x.id == "S048" && OnFieldName(g, pi, "赤ずきん")) v += 1;
            if (x.id == "S210" && x.F("eriMode") == 20 && x.F("eriUntil") >= g.turn) v += 3;
            return v;
        }
        public static bool ExtraGuard(Game g, Unit x)
        {
            int q = g.Owner(x); if (q < 0) return false;
            if (x.id == "S036" && OnFieldName(g, q, "グレーテル")) return true;
            if (x.id == "S210" && x.F("eriMode") == 20 && x.F("eriUntil") >= g.turn) return true;
            return false;
        }
        public static string JobOf(Game g, Unit x) => ExtraGuard(g, x) ? "defender" : x.D.job;
        public static bool EquipOk(Game g, int pi, Card e, Unit x)
        {
            switch (e.id)
            {
                case "S023": case "S079": return x.D.Fairy;
                case "S064": return x.D.Fairy && x.D.cost <= 2;
                case "S097": case "S138": case "S139": return x.D.Clock;
                default: return true;
            }
        }

        static readonly System.Text.RegularExpressions.Regex IceRx = new System.Text.RegularExpressions.Regex("ファイア|ファイヤ|炎|火|アイス|氷");
        public static string Src;   // いま効果を使っているカードの名前（アイスシールド用）

        /// <summary>受けるダメージを減らす効果</summary>
        public static int Reduce(Game g, int q, Unit x, int n, string kind, Unit from)
        {
            var pl = g.P(q); bool battle = kind == "battle"; bool myTurn = g.cur == q;
            string srcName = battle ? from?.D.name : Src;
            if (x.Has("iceUntil") && x.F("iceUntil") >= g.turn && srcName != null && IceRx.IsMatch(srcName)) { g.Log("アイスシールドがダメージを防いだ"); return 0; }
            if (x.id == "S034" && x.F("pinoTurn") != g.turn) { x.f["pinoTurn"] = g.turn; g.AddAtk(x, 1); g.Log("ピノキオ：ダメージを0にしてATK+1"); return 0; }
            if (battle)
            {
                if (x.Has("bShield") && x.F("bShieldUntil") >= g.turn) { int r = x.F("bShield"); x.f.Remove("bShield"); n -= r; g.Log($"「{x.D.name}」が受ける戦闘ダメージを{r}減らした"); }
                if (x.id == "S004" && g.CafeKindsNow(q) > 0 && g.TakeOnce(q, "客B")) n -= 1;
                if (x.id != "S089" && OnField(g, q, "S089") && g.TakeOnce(q, "旅路の護衛")) { n -= 1; g.Log("旅路の護衛：ダメージを1減らした"); }
                if (x.eq.Any(e => e.id == "S133") && x.F("starTurn") != g.turn) { x.f["starTurn"] = g.turn; n -= 1; }
                if (x.id == "S184" && pl.cost.Count < g.P(1 - q).cost.Count) n -= 1;
                if (x.id == "S167" && myTurn && g.P(1 - q).sys.Count >= 2) n -= 1;
                if (myTurn && x.D.Clock && x.eq.Any(e => e.id == "S140")) n -= 1;
                if (!myTurn && pl.cost.Count <= 3 && x.eq.Any(e => e.id == "S139") && x.F("rewindTurn") != g.turn) { x.f["rewindTurn"] = g.turn; n -= 2; }
                if (myTurn && x.D.Fairy && from != null && from.D.cost >= 5 && HasSys(g, q, "S085") && g.TakeOnce(q, "天空の豆の木")) { int r = x.id == "S081" ? 3 : 2; n -= r; g.Log($"天空の豆の木：ダメージを{r}減らした"); }
                if (x.id == "S106" && !myTurn && x.F("almaTurn") != g.turn) { x.f["almaTurn"] = g.turn; if (n > 3) { n = 3; g.Log("白銀の盾姫 アルマ：ダメージを3にした"); } }
                var shoe = x.eq.FirstOrDefault(e => e.id == "S023" && e.F("used") == 0);
                if (shoe != null && n >= g.CurHp(q, x)) { shoe.f["used"] = 1; g.Log("ガラスの靴が破壊を防いだ"); return 0; }
            }
            else
            {
                if (x.Has("eShield") && x.F("eShieldUntil") >= g.turn && !myTurn) { int r = x.F("eShield"); x.f.Remove("eShield"); n -= r; g.Log($"「{x.D.name}」が受ける効果ダメージを{r}減らした"); }
                if (!myTurn && x.eq.Any(e => e.id == "S103") && x.F("coatTurn") != g.turn) { x.f["coatTurn"] = g.turn; n -= 1; }
                if (!myTurn && n > 0 && x.eq.Any(e => e.id == "S097") && pl.cost.Count > 0 && (n >= g.CurHp(q, x) || n >= 2))
                { var e = x.eq.First(v => v.id == "S097"); x.eq.Remove(e); pl.grave.Add(e); SendCost(g, q, 1); g.Log("刻返しの外套：ダメージを0にした"); return 0; }
                if (!myTurn && n > 0 && x.id != "S194" && OnField(g, q, "S194") && pl.cost.Count > 0 && n >= 2 && g.TakeOnce(q, "ガルド")) { SendCost(g, q, 1); n -= 2; g.Log("装甲兵 ガルド：ダメージを2減らした"); }
            }
            if (battle && x.D.Fairy && n > 1 && OnField(g, q, "S026") && g.TakeOnce(q, "覚醒白雪姫")) { n = 1; g.Log("覚醒 白雪姫：戦闘ダメージを1にした"); }
            if (x.D.Oni && OnField(g, q, "S177")) n -= 1;
            if (x.id == "S234" && OnField(g, q, "S020")) n -= 1;
            if (x.id == "S124" && pl.chars.Count == 1 && g.TakeOnce(q, "大門の重装兵")) n -= 1;
            return Math.Max(0, n);
        }
    }
}

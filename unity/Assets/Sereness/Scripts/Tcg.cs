// カードバトル（40枚デッキ・CPU対戦）の本体
// ブラウザ版の「3. ゲームエンジン」の基本ルールを移したもの。
// いまは：コスト配置・キャラ召喚・装備・攻撃（守護・同時ダメージ）・マスターHP・デッキ切れ・手札上限。
// カードごとの特別な効果（魔法・アイテム・システム・登場時効果など）は、これから少しずつ足す（Effects）。
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Sereness.Tcg
{
    public static class Rule
    {
        public const int HP = 20, Hand0 = 5, HandMax = 7, CharMax = 5, SysMax = 4, CostMax = 10, EqMax = 2, Deck = 40, CopyMax = 3;
    }

    public class CardDef
    {
        public string id, name, type, attr, rarity, job, text, shortName;
        public int cost, atk, hp, eqAtk, eqHp;
        public bool twice;
        public bool IsChar => type == "character" || type == "evolution";
        public bool Guard => job == "defender";
        static Dictionary<string, CardDef> all;

        public static Dictionary<string, CardDef> All
        {
            get
            {
                if (all != null) return all;
                all = new Dictionary<string, CardDef>();
                foreach (var kv in Db.Cards ?? new Dictionary<string, object>())
                {
                    var o = kv.Value;
                    all[kv.Key] = new CardDef
                    {
                        id = kv.Key, name = J.S(o, "name"), type = J.S(o, "type"), attr = J.S(o, "attr", "normal"), rarity = J.S(o, "rarity", "N"),
                        job = J.S(o, "job"), text = J.S(o, "text"), shortName = J.S(o, "short"),
                        cost = J.I(o, "cost"), atk = J.I(o, "atk"), hp = J.I(o, "hp"),
                        eqAtk = J.I(J.G(o, "eq"), "atk"), eqHp = J.I(J.G(o, "eq"), "hp"), twice = J.B(o, "twice"),
                    };
                }
                return all;
            }
        }
        public static CardDef Of(string id) => All.TryGetValue(id, out var d) ? d : null;

        /// <summary>いまの Unity 版で、効果まで正しく動くカードか（まだのカードはデッキに入れない）</summary>
        public bool Ready => type == "character" || type == "equip" || Effects.Has(id);
        /// <summary>カードに書いてある効果が、Unity版でもう動くか（false なら能力値だけで戦う）</summary>
        public bool EffectReady => text == "なし" || string.IsNullOrEmpty(text) || Effects.Has(id);
    }

    public class Card { public int uid; public string id; public CardDef D => CardDef.Of(id); }

    public class Unit
    {
        public int uid; public string id;
        public int dmg, atkMod, hpMod, attacks;
        public bool ready;
        public List<Card> eq = new List<Card>();
        public CardDef D => CardDef.Of(id);
        // 画面の動き
        public float shake, flash; public string pop; public Color popCol; public float popT;
    }

    public class CostSlot { public Card card; public bool used; }

    public class Player
    {
        public string name; public bool cpu;
        public int hp = Rule.HP, costCount, turns;
        public List<Card> deck = new List<Card>(), hand = new List<Card>(), grave = new List<Card>();
        public List<Unit> chars = new List<Unit>();
        public List<CostSlot> cost = new List<CostSlot>();
        public int Available => cost.Count(c => !c.used);
        // 画面の動き
        public float shake; public string pop; public float popT;
    }

    public class Game
    {
        public Player[] p = new Player[2];
        public int turn, cur, first, winner = -1;
        public string phase = "main", status = "playing", reason = "";
        public List<string> log = new List<string>();
        int uid = 1;

        public Player P(int i) => p[i];
        public void Log(string s) { log.Add(s); if (log.Count > 300) log.RemoveAt(0); }

        public static Game New(string myName, List<string> myDeck, string cpuName, List<string> cpuDeck, int first = -1)
        {
            var g = new Game();
            g.p[0] = g.MakePlayer(myName, myDeck, false);
            g.p[1] = g.MakePlayer(cpuName, cpuDeck, true);
            g.first = first >= 0 ? first : Random.value < 0.5f ? 0 : 1;
            g.cur = g.first;
            for (int pi = 0; pi < 2; pi++) for (int i = 0; i < Rule.Hand0; i++) g.Draw1(pi);
            g.Log($"{g.p[g.first].name}が先攻");
            g.StartTurn(g.first);
            return g;
        }

        Player MakePlayer(string name, List<string> deck, bool cpu)
        {
            var pl = new Player { name = name, cpu = cpu };
            foreach (var id in deck) pl.deck.Add(new Card { uid = uid++, id = id });
            for (int i = pl.deck.Count - 1; i > 0; i--) { int j = Random.Range(0, i + 1); (pl.deck[i], pl.deck[j]) = (pl.deck[j], pl.deck[i]); }
            return pl;
        }

        bool Draw1(int pi)
        {
            var pl = p[pi];
            if (pl.deck.Count == 0) { Lose(pi, "デッキが0枚でカードを引けなかった"); return false; }
            var c = pl.deck[pl.deck.Count - 1]; pl.deck.RemoveAt(pl.deck.Count - 1); pl.hand.Add(c);
            return true;
        }
        public bool Draw(int pi, int n) { for (int i = 0; i < n; i++) if (!Draw1(pi)) return false; return true; }

        void Lose(int pi, string why)
        {
            if (status != "playing") return;
            status = "over"; winner = 1 - pi; reason = why;
            Log($"{p[pi].name}の負け（{why}）");
        }

        int CostLimit(int pi) => pi != first && p[pi].turns == 1 ? 2 : 1;   // 後攻の最初のターンだけ2枚
        int DrawCount(int pi) => pi == first && p[pi].turns == 1 ? 2 : 1;    // 先攻の最初のターンは2枚（ブラウザ版と同じ）
        public bool FirstTurnBlock(int pi) => pi == first && p[pi].turns == 1;

        public void StartTurn(int pi)
        {
            var pl = p[pi];
            cur = pi; turn++; pl.turns++; phase = "draw";
            foreach (var c in pl.cost) c.used = false;
            pl.costCount = 0;
            foreach (var x in pl.chars) { x.ready = true; x.attacks = x.D.twice ? 2 : 1; }
            Log($"#{pl.name}のターン {pl.turns}");
            Effects.TurnStart(this, pi);
            if (status != "playing") return;
            if (!Draw(pi, DrawCount(pi))) return;
            phase = "main";
        }

        // ---- ステータス ----
        public int Atk(int pi, Unit x) => Mathf.Max(0, x.D.atk + x.atkMod + x.eq.Sum(e => e.D.eqAtk) + Effects.AtkAura(this, pi, x));
        public int MaxHp(int pi, Unit x) => x.D.hp + x.hpMod + x.eq.Sum(e => e.D.eqHp) + Effects.HpAura(this, pi, x);
        public int CurHp(int pi, Unit x) => MaxHp(pi, x) - x.dmg;
        public int Owner(Unit x) => p[0].chars.Contains(x) ? 0 : p[1].chars.Contains(x) ? 1 : -1;
        public int CostOf(int pi, CardDef d) => Mathf.Max(0, d.cost);

        // ---- できるか ----
        public string CostWhy(int pi)
        {
            var pl = p[pi];
            if (status != "playing" || cur != pi || phase != "main") return "メインフェイズにだけ置けます";
            if (pl.costCount >= CostLimit(pi)) return $"このターンのコスト配置は{CostLimit(pi)}枚までです";
            if (pl.cost.Count >= Rule.CostMax) return $"コストゾーンは最大{Rule.CostMax}枚です";
            return "";
        }

        public string WhyNot(int pi, Card c)
        {
            var pl = p[pi]; var d = c.D;
            if (status != "playing") return "対戦は終了しています";
            if (cur != pi) return "相手のターンには使えません";
            if (phase != "main") return "メインフェイズにだけ使えます";
            if (d.type == "cost") return "コストカードは使用できません。コストゾーンに置いてください";
            if (!d.Ready) return "このカードの効果は、Unity版ではまだ準備中です（コストゾーンには置けます）";
            if (CostOf(pi, d) > pl.Available) return $"コストが足りません（必要 {CostOf(pi, d)}／使用可能 {pl.Available}）";
            if (d.IsChar && pl.chars.Count >= Rule.CharMax) return $"キャラクターゾーンが満員です（最大{Rule.CharMax}体）";
            if (d.type == "equip" && !pl.chars.Any(x => x.eq.Count < Rule.EqMax)) return pl.chars.Count == 0 ? "装備するキャラがいません" : "装備できるキャラがいません";
            return Effects.WhyNot(this, pi, c) ?? "";
        }
        public bool NeedsTarget(Card c) => c.D.type == "equip" || Effects.NeedsTarget(c.id);

        public string AtkWhy(int pi, Unit x)
        {
            if (status != "playing" || cur != pi) return "相手のターンです";
            if (phase != "battle") return "攻撃はバトルフェイズにできます";
            if (FirstTurnBlock(pi)) return "先攻の最初のターンは攻撃できません";
            if (!x.ready) return "召喚したターンは攻撃できません（アタッカーを除く）";
            if (x.attacks <= 0) return "このターンはもう攻撃しました";
            return "";
        }

        /// <summary>攻撃できる相手。null はマスター。守護キャラがいれば守護キャラだけ</summary>
        public List<Unit> AttackTargets(int pi, out bool master)
        {
            var o = p[1 - pi];
            var g = o.chars.Where(x => x.D.Guard).ToList();
            master = g.Count == 0;
            return g.Count > 0 ? g : o.chars.ToList();
        }

        // ---- 操作 ----
        public bool PlaceCost(int pi, Card c)
        {
            var pl = p[pi];
            if (!pl.hand.Contains(c) || CostWhy(pi) != "") return false;
            pl.hand.Remove(c); pl.cost.Add(new CostSlot { card = c, used = false });
            pl.costCount++;
            Log($"{pl.name}は手札1枚をコストゾーンに置いた（コスト {pl.cost.Count}）");
            return true;
        }

        void Pay(int pi, int n) { foreach (var s in p[pi].cost) if (!s.used && n > 0) { s.used = true; n--; } }

        public bool Play(int pi, Card c, Unit target = null, Unit enemyTarget = null)
        {
            var pl = p[pi]; var d = c.D;
            if (!pl.hand.Contains(c) || WhyNot(pi, c) != "") return false;
            if (d.type == "equip" && (target == null || !pl.chars.Contains(target) || target.eq.Count >= Rule.EqMax)) return false;
            Pay(pi, CostOf(pi, d));
            pl.hand.Remove(c);
            if (d.IsChar)
            {
                var x = new Unit { uid = c.uid, id = c.id, ready = d.job == "attacker", attacks = d.twice ? 2 : 1 };
                pl.chars.Add(x);
                Log($"{pl.name}は「{d.name}」を召喚した");
                Effects.Summoned(this, pi, x);
            }
            else if (d.type == "equip")
            {
                target.eq.Add(c);
                Log($"{pl.name}は「{target.D.name}」に「{d.name}」を装備した");
            }
            else
            {
                Log($"{pl.name}は「{d.name}」を使った");
                Effects.Use(this, pi, c, target, enemyTarget);
                pl.grave.Add(c);
            }
            Check();
            return true;
        }

        public bool ToBattle(int pi) { if (cur != pi || phase != "main" || status != "playing") return false; phase = "battle"; return true; }

        public bool Attack(int pi, Unit x, Unit t)   // t == null ならマスターを攻撃
        {
            int o = 1 - pi;
            if (!p[pi].chars.Contains(x) || AtkWhy(pi, x) != "") return false;
            var ok = AttackTargets(pi, out bool master);
            if (t == null ? !master : !ok.Contains(t)) return false;
            x.attacks--;
            int A = Atk(pi, x);
            if (t == null)
            {
                DamageMaster(o, A);
                Log($"「{x.D.name}」が{p[o].name}のマスターを攻撃！ {A}ダメージ");
            }
            else
            {
                int B = Atk(o, t);   // 同時ダメージ
                Log($"「{x.D.name}」(ATK{A}) と「{t.D.name}」(ATK{B}) が戦闘");
                Damage(o, t, A);
                Damage(pi, x, B);
            }
            Check();
            return true;
        }

        public void Damage(int pi, Unit x, int n)
        {
            if (n <= 0) return;
            x.dmg += n; x.shake = 0.35f; x.flash = 0.4f; x.pop = "-" + n; x.popCol = new Color(1f, 0.4f, 0.45f); x.popT = 1.1f;
        }
        public void Heal(int pi, Unit x, int n)
        {
            int v = Mathf.Min(n, x.dmg); if (v <= 0) return;
            x.dmg -= v; x.pop = "+" + v; x.popCol = new Color(0.5f, 1f, 0.7f); x.popT = 1.1f;
        }
        public void DamageMaster(int pi, int n)
        {
            if (n <= 0) return;
            var pl = p[pi]; pl.hp = Mathf.Max(0, pl.hp - n); pl.shake = 0.4f; pl.pop = "-" + n; pl.popT = 1.1f;
        }
        public void HealMaster(int pi, int n) { var pl = p[pi]; pl.hp = Mathf.Min(Rule.HP, pl.hp + n); pl.pop = "+" + n; pl.popT = 1.1f; }

        /// <summary>倒れたキャラを墓地へ・マスターHP0で負け</summary>
        public void Check()
        {
            for (int pi = 0; pi < 2; pi++)
            {
                foreach (var x in p[pi].chars.ToList())
                {
                    if (CurHp(pi, x) > 0) continue;
                    p[pi].chars.Remove(x);
                    p[pi].grave.Add(new Card { uid = x.uid, id = x.id });
                    foreach (var e in x.eq) p[pi].grave.Add(e);
                    Log($"「{x.D.name}」は破壊された");
                }
            }
            for (int pi = 0; pi < 2; pi++) if (p[pi].hp <= 0) Lose(pi, "マスターHPが0になった");
        }

        public bool EndTurn(int pi)
        {
            if (cur != pi || status != "playing" || (phase != "main" && phase != "battle")) return false;
            phase = "end";
            var pl = p[pi];
            while (pl.hand.Count > Rule.HandMax)   // 手札上限：コストのいちばん高いカードから墓地へ（いまは自動）
            {
                var h = pl.hand.OrderByDescending(c => c.D.cost).First();
                pl.hand.Remove(h); pl.grave.Add(h);
                Log($"手札が多すぎるので「{h.D.name}」を墓地へ送った");
            }
            Effects.TurnEnd(this, pi);
            if (status == "playing") StartTurn(1 - pi);
            return true;
        }
    }
}

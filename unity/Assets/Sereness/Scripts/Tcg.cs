// カードバトル（40枚デッキ・CPU対戦）の本体
// ブラウザ版の「3. ゲームエンジン」を移したもの。カードごとの効果は Effects.cs（ここの道具を組み合わせて書く）。
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Sereness.Tcg
{
    public static class Rule
    {
        public const int HP = 20, Hand0 = 5, HandMax = 7, CharMax = 5, SysMax = 4, CostMax = 10, EqMax = 2, EvoMax = 5, Deck = 40, CopyMax = 3;
    }

    public class CardDef
    {
        public string id, name, type, attr, rarity, job, text, shortName, pack, basePack;
        public int cost, atk, hp, eqAtk, eqHp;
        public List<string> from = new List<string>();   // 進化カード：進化元
        public bool IsChar => type == "character" || type == "evolution";
        public bool IsSpell => type == "magic" || type == "item";
        public bool IsSys => type == "system";
        public bool Fairy => name.Contains("童話");
        public bool Oni => name.Contains("鬼") && IsChar;
        public bool Cafe => name.Contains("カフェ");
        public bool Clock => name.Contains("時計塔");
        public bool CafeMagic => type == "magic" && Cafe;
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
                        id = kv.Key, name = J.S(o, "name"), type = J.S(o, "type"), attr = J.S(o, "attr", "normal"), rarity = J.S(o, "rarity", "N"), pack = J.S(o, "pack", "pack001"),
                        job = J.S(o, "job"), text = J.S(o, "text"), shortName = J.S(o, "short"),
                        cost = J.I(o, "cost"), atk = J.I(o, "atk"), hp = J.I(o, "hp"),
                        eqAtk = J.I(J.G(o, "eq"), "atk"), eqHp = J.I(J.G(o, "eq"), "hp"),
                        from = (J.L(J.G(o, "from")) ?? new List<object>()).Select(J.Str).ToList(),
                    };
                    all[kv.Key].basePack = all[kv.Key].pack;
                }
                // パック収録の編集（PlayerPrefs "id=pack,..."）
                foreach (var t in PlayerPrefs.GetString(PackMapKey, "").Split(','))
                { var a = t.Split('='); if (a.Length == 2 && all.TryGetValue(a[0], out var d)) d.pack = a[1]; }
                return all;
            }
        }
        public static CardDef Of(string id) => All.TryGetValue(id, out var d) ? d : null;
        const string PackMapKey = "sereness.packMap";
        /// <summary>そのカードが出るパックを変える（"none"＝パックに入れない）</summary>
        public static void SetPack(string id, string pk)
        {
            var d = Of(id); if (d == null) return; d.pack = pk;
            PlayerPrefs.SetString(PackMapKey, string.Join(",", All.Values.Where(x => x.pack != x.basePack).Select(x => x.id + "=" + x.pack))); PlayerPrefs.Save();
        }
        public static void ResetPacks() { foreach (var d in All.Values) d.pack = d.basePack; PlayerPrefs.SetString(PackMapKey, ""); PlayerPrefs.Save(); }

        /// <summary>デッキに入れて使えるか（効果を Unity版で作ったカードと、キャラ・装備・コストカード）</summary>
        public bool Ready => type != "evolution" && (type == "character" || type == "equip" || type == "cost" || Effects.Has(id));
        /// <summary>カードに書いてある効果が、Unity版でもう動くか（false なら能力値だけで戦う）</summary>
        public bool EffectReady => text == "なし" || string.IsNullOrEmpty(text) || Effects.Has(id);
    }

    public class Card
    {
        public int uid; public string id; public int disc, discTurn = -1;
        public Dictionary<string, int> f = new Dictionary<string, int>();   // システムカードの数え（ピークタイムの回数など）
        public CardDef D => CardDef.Of(id);
        public int F(string k) => f.TryGetValue(k, out var v) ? v : 0;
    }

    public class Buff { public int atk, hp, until; }

    public class Unit
    {
        public int uid; public string id;
        public int dmg, atkMod, hpMod, attacks;
        public bool ready, fromHand;
        public List<Card> eq = new List<Card>();
        public List<Buff> tmp = new List<Buff>();
        public Dictionary<string, int> f = new Dictionary<string, int>();   // いろいろな一時的な印（攻撃できない・盾など）
        public CardDef D => CardDef.Of(id);
        public int F(string k) => f.TryGetValue(k, out var v) ? v : 0;
        public bool Has(string k) => f.ContainsKey(k);
        // 画面の動き
        public float shake, flash; public string pop; public Color popCol; public float popT;
    }

    public class CostSlot { public Card card; public bool used; }

    public class Player
    {
        public string name; public bool cpu;
        public int hp = Rule.HP, maxHp = Rule.HP, costCount, turns, bonus;
        // 記録（カードタワーのチャレンジ）：召喚した数・使った魔法／アイテム／装備・進化・マスターが受けたダメージ
        public int nSummon, nMagic, nItem, nEquip, nEvo, dmgTaken;
        public List<Card> deck = new List<Card>(), hand = new List<Card>(), grave = new List<Card>(), sys = new List<Card>();
        public List<Card> evo = new List<Card>();   // 進化デッキ（最大5枚）
        public List<Unit> chars = new List<Unit>();
        public List<CostSlot> cost = new List<CostSlot>();
        public Dictionary<string, int> once = new Dictionary<string, int>();   // 「1ターンに1回」の記録（名前 → ターン）
        public List<string> cafeKinds = new List<string>(); public int cafeTurn = -1;   // このターンに使った「カフェ」魔法の名前
        public List<Card> costGone = new List<Card>(); public int costGoneTurn = -1;   // このターンにコストゾーンから墓地へ送ったカード
        public int healTurn = -1, handUnitTurn = -1, shieldN, shieldUntil = -1;
        public int Available => cost.Count(c => !c.used) + bonus;
        // 画面の動き
        public float shake; public string pop; public float popT;
    }

    /// <summary>選んでもらう（自分のターンのプレイヤーなら画面に出す。CPU と自動のものはすぐ決める）</summary>
    public class Pick
    {
        public int pi; public string label;
        public List<object> opts = new List<object>();
        public bool optional; public int max = 1;
        public Func<object, double> score;   // 自動で選ぶときの点数（高いほど選ぶ。optional なら 0 以下は選ばない）
        public Action<List<object>> then;
    }

    public partial class Game
    {
        public Player[] p = new Player[2];
        public int turn, cur, first, winner = -1;
        public string phase = "main", status = "playing", reason = "";
        public List<string> log = new List<string>();
        public Pick pending; public Queue<Pick> pickQ = new Queue<Pick>();
        public List<Action> After = new List<Action>();
        int uid = 1;
        public int NewUid() => uid++;

        public Player P(int i) => p[i];
        public void Log(string s) { log.Add(s); if (log.Count > 400) log.RemoveAt(0); }

        /// <summary>mull＝true なら、手札の交換（マリガン）をしてから Begin() で始める</summary>
        public static Game New(string myName, List<string> myDeck, string cpuName, List<string> cpuDeck, int first = -1, bool mull = false)
        {
            var g = new Game();
            g.p[0] = g.MakePlayer(myName, myDeck, false);
            g.p[1] = g.MakePlayer(cpuName, cpuDeck, true);
            g.first = first >= 0 ? first : Random.value < 0.5f ? 0 : 1;
            g.cur = g.first;
            for (int pi = 0; pi < 2; pi++) for (int i = 0; i < Rule.Hand0; i++) g.Draw1(pi);
            g.Log($"{g.p[g.first].name}が先攻");
            if (mull) g.phase = "mulligan"; else g.StartTurn(g.first);
            return g;
        }

        /// <summary>手札の交換：選んだカードを山札に戻して切りなおし、同じ枚数を引く（1回だけ）</summary>
        public void Mulligan(int pi, List<Card> back)
        {
            var pl = p[pi]; back = back.Where(c => pl.hand.Contains(c)).ToList();
            if (back.Count == 0) return;
            foreach (var c in back) pl.hand.Remove(c);
            pl.deck.AddRange(back); Shuffle(pl.deck);
            for (int i = 0; i < back.Count; i++) { pl.hand.Add(pl.deck[pl.deck.Count - 1]); pl.deck.RemoveAt(pl.deck.Count - 1); }
            Log($"{pl.name}は手札を{back.Count}枚交換した");
        }
        /// <summary>マリガンのあと、対戦を始める</summary>
        public void Begin() { if (phase == "mulligan") StartTurn(first); }

        /// <summary>次の対戦で自分が使う進化デッキ（null ならデッキから自動）</summary>
        public static List<string> MyEvo;
        Player MakePlayer(string name, List<string> deck, bool cpu)
        {
            var pl = new Player { name = name, cpu = cpu };
            foreach (var id in deck) pl.deck.Add(new Card { uid = uid++, id = id });
            foreach (var id in (!cpu && MyEvo != null ? MyEvo : Decks.EvoFor(deck))) pl.evo.Add(new Card { uid = uid++, id = id });
            Shuffle(pl.deck);
            return pl;
        }
        public static void Shuffle<T>(List<T> a) { for (int i = a.Count - 1; i > 0; i--) { int j = Random.Range(0, i + 1); (a[i], a[j]) = (a[j], a[i]); } }

        bool Draw1(int pi)
        {
            var pl = p[pi];
            if (pl.deck.Count == 0) { Lose(pi, "デッキが0枚でカードを引けなかった"); return false; }
            var c = pl.deck[pl.deck.Count - 1]; pl.deck.RemoveAt(pl.deck.Count - 1); pl.hand.Add(c);
            return true;
        }
        public bool Draw(int pi, int n)
        {
            var ids = OnEvent != null ? new List<string>() : null;
            for (int i = 0; i < n; i++) { if (!Draw1(pi)) return false; ids?.Add(p[pi].hand[p[pi].hand.Count - 1].id); }
            if (ids != null && ids.Count > 0 && phase != "mulligan") Ev("draw", pi, string.Join(",", ids), "ドロー");
            return true;
        }
        /// <summary>画面に知らせるできごと（セリフ・効果音・演出用。ゲームの結果は変えない）。type, pi, カードid, 見出し</summary>
        public Action<string, int, string, string> OnEvent;
        public void Ev(string type, int pi, string id = null, string title = null) => OnEvent?.Invoke(type, pi, id, title);

        void Lose(int pi, string why)
        {
            if (status != "playing") return;
            status = "over"; winner = 1 - pi; reason = why; pending = null; pickQ.Clear(); After.Clear();
            Log($"{p[pi].name}の負け（{why}）");
        }

        int CostLimit(int pi) => pi != first && p[pi].turns == 1 ? 2 : 1;   // 後攻の最初のターンだけ2枚
        int DrawCount(int pi) => pi == first && p[pi].turns == 1 ? 2 : 1;    // 先攻の最初のターンは2枚
        public bool FirstTurnBlock(int pi) => pi == first && p[pi].turns == 1;

        // ---- 1ターンに1回・このターンの記録 ----
        public bool CanOnce(int pi, string k) => !(p[pi].once.TryGetValue(k, out var t) && t == turn);
        public bool TakeOnce(int pi, string k) { if (!CanOnce(pi, k)) return false; p[pi].once[k] = turn; return true; }
        public int CafeKindsNow(int pi) => p[pi].cafeTurn == turn ? p[pi].cafeKinds.Count : 0;
        public int CostGoneN(int pi) => p[pi].costGoneTurn == turn ? p[pi].costGone.Count : 0;

        public void StartTurn(int pi)
        {
            if (status != "playing") return;
            var pl = p[pi];
            cur = pi; turn++; pl.turns++; phase = "draw";
            foreach (var c in pl.cost) c.used = false;
            pl.costCount = 0; pl.bonus = 0;
            foreach (var x in pl.chars) { x.ready = true; x.attacks = MaxAttacks(pi, x); }
            Log($"#{pl.name}のターン {pl.turns}");
            Effects.TurnStart(this, pi);
            Check();
            if (status != "playing") return;
            if (OnTurnStart != null) { OnTurnStart(this, pi); Check(); if (status != "playing") return; }   // カードタワーのボス能力
            if (!Draw(pi, DrawCount(pi))) return;
            phase = "main";
            Ev("turn", pi);
        }

        // ---- ステータス ----
        public int MaxAttacks(int pi, Unit x) => Effects.Twice(this, pi, x) ? 2 : 1;
        public int Atk(int pi, Unit x) => Mathf.Max(0, x.D.atk + x.atkMod + x.tmp.Sum(t => t.atk) + x.eq.Sum(e => e.D.eqAtk) + (pi >= 0 ? Effects.AtkAura(this, pi, x) + (AtkBonus != null ? AtkBonus(this, pi, x) : 0) : 0));
        /// <summary>ターンの始め（カードの効果のあと・ドローの前）に呼ぶ。カードタワーのボス能力</summary>
        public Action<Game, int> OnTurnStart;
        /// <summary>ATK の追加（カードタワーのボス能力「王の威厳」など）</summary>
        public Func<Game, int, Unit, int> AtkBonus;
        public int MaxHp(int pi, Unit x) => x.D.hp + x.hpMod + x.tmp.Sum(t => t.hp) + x.eq.Sum(e => e.D.eqHp) + (pi >= 0 ? Effects.HpAura(this, pi, x) : 0);
        public int CurHp(int pi, Unit x) => MaxHp(pi, x) - x.dmg;
        public int Owner(Unit x) => p[0].chars.Contains(x) ? 0 : p[1].chars.Contains(x) ? 1 : -1;
        public int CostOf(int pi, Card c) => Mathf.Max(0, Effects.BaseCost(this, pi, c) - (c.discTurn == turn ? c.disc : 0) - Effects.Discount(this, pi, c));
        public bool Guard(Unit x) => (x.D.job == "defender" && x.F("atkJob") != turn) || Effects.ExtraGuard(this, x);
        public string JobOf(Unit x) => x.F("atkJob") == turn && x.Has("atkJob") ? "attacker" : Effects.JobOf(this, x);

        // ---- できるか ----
        public string CostWhy(int pi)
        {
            var pl = p[pi];
            if (status != "playing" || cur != pi || phase != "main") return "メインフェイズにだけ置けます";
            if (pending != null) return "選択中の処理を先に終えてください";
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
            if (pending != null) return "選択中の処理を先に終えてください";
            if (d.type == "cost") return "コストカードは使用できません。コストゾーンに置いてください";
            if (!d.Ready) return "このカードの効果は、Unity版ではまだ準備中です（コストゾーンには置けます）";
            if (CostOf(pi, c) > pl.Available) return $"コストが足りません（必要 {CostOf(pi, c)}／使用可能 {pl.Available}）";
            if (d.IsChar && pl.chars.Count >= Rule.CharMax) return $"キャラクターゾーンが満員です（最大{Rule.CharMax}体）";
            if (d.type == "equip" && !pl.chars.Any(x => EquipOk(pi, c, x))) return pl.chars.Count == 0 ? "装備するキャラがいません" : "装備できるキャラがいません";
            if (d.IsSys && pl.sys.Count >= Rule.SysMax) return $"システムゾーンがいっぱいです（最大{Rule.SysMax}枚）";
            return Effects.WhyNot(this, pi, c) ?? "";
        }
        public bool EquipOk(int pi, Card c, Unit x) => x.eq.Count < Rule.EqMax && Effects.EquipOk(this, pi, c, x);

        public string AtkWhy(int pi, Unit x)
        {
            if (status != "playing" || cur != pi) return "相手のターンです";
            if (phase != "battle") return "攻撃はバトルフェイズにできます";
            if (pending != null) return "選択中の処理を先に終えてください";
            if (FirstTurnBlock(pi)) return "先攻の最初のターンは攻撃できません";
            if (x.Has("noAtkUntil") && x.F("noAtkUntil") >= turn) return "このターンは攻撃できません";
            var w = Effects.AtkWhy(this, pi, x); if (!string.IsNullOrEmpty(w)) return w;
            if (!x.ready) return "召喚したターンは攻撃できません（アタッカーを除く）";
            if (x.attacks <= 0) return "このターンはもう攻撃しました";
            return "";
        }

        /// <summary>攻撃できる相手。master は相手マスターを狙えるか。守護キャラがいれば守護キャラだけ</summary>
        public List<Unit> AttackTargets(int pi, Unit a, out bool master)
        {
            var o = p[1 - pi];
            bool ign = a != null && Effects.IgnoreGuard(this, a);
            var g = ign ? new List<Unit>() : o.chars.Where(Guard).ToList();
            master = g.Count == 0 && !(a != null && Effects.NoMaster(this, a));
            if (a != null && a.Has("extraAtk") && a.F("extraAtk") == turn && a.attacks == 1) master = false;   // 追加攻撃はユニットだけ
            return g.Count > 0 ? g : o.chars.ToList();
        }

        // ---- 操作 ----
        public bool PlaceCost(int pi, Card c)
        {
            var pl = p[pi];
            if (!pl.hand.Contains(c) || CostWhy(pi) != "") return false;
            pl.hand.Remove(c); pl.cost.Add(new CostSlot { card = c, used = false });
            pl.costCount++;
            Log(c.D.type == "cost" ? $"{pl.name}はコストカード「{c.D.name}」をコストゾーンに置いた（コスト {pl.cost.Count}）" : $"{pl.name}は手札1枚をコストゾーンに置いた（コスト {pl.cost.Count}）");
            Effects.CostPlaced(this, pi, c, true);
            Check();
            return true;
        }

        public void Pay(int pi, int n)
        {
            var pl = p[pi]; int b = Mathf.Min(pl.bonus, n); pl.bonus -= b; n -= b;
            foreach (var s in pl.cost) if (!s.used && n > 0) { s.used = true; n--; }
        }

        public bool Play(int pi, Card c, Unit equipTo = null)
        {
            var pl = p[pi]; var d = c.D;
            if (!pl.hand.Contains(c) || WhyNot(pi, c) != "") return false;
            if (d.type == "equip" && (equipTo == null || !pl.chars.Contains(equipTo) || !EquipOk(pi, c, equipTo))) return false;
            int cst = CostOf(pi, c);
            Effects.Paying(this, pi, c, cst);
            Pay(pi, cst);
            pl.hand.Remove(c);
            if (d.type == "magic") pl.nMagic++; else if (d.type == "item") pl.nItem++; else if (d.type == "equip") pl.nEquip++;
            if (!d.IsChar) Ev("play", pi, c.id);
            if (d.IsChar)
            {
                pl.handUnitTurn = turn;
                Summon(pi, c, true, false);
            }
            else if (d.type == "equip")
            {
                equipTo.eq.Add(c);
                Log($"{pl.name}は「{equipTo.D.name}」に「{d.name}」を装備した");
                Effects.Equipped(this, pi, c, equipTo);
            }
            else if (d.IsSys)
            {
                pl.sys.Add(c);
                Log($"{pl.name}はシステム「{d.name}」を置いた");
            }
            else
            {
                Log($"{pl.name}は「{d.name}」を使った");
                pl.grave.Add(c);
                if (d.CafeMagic && pl.cafeTurn != turn) { pl.cafeTurn = turn; pl.cafeKinds.Clear(); }
                Effects.Use(this, pi, c, cst);   // 「前に別名のカフェ魔法を使っていたら」は使う前の数で判定する
                if (d.CafeMagic && !pl.cafeKinds.Contains(d.name)) pl.cafeKinds.Add(d.name);
                AfterPick(() => Effects.MagicUsed(this, pi, c));
            }
            Check();
            return true;
        }

        /// <summary>選択が全部終わってから動かす（プレイヤーの選択待ちなら、そのあと）</summary>
        public void AfterPick(Action a) { if (pending == null && pickQ.Count == 0) a(); else After.Add(a); }

        /// <summary>ユニットを場に出す（手札・デッキ・墓地から）。場に出た時の効果も動く</summary>
        public Unit Summon(int pi, Card c, bool fromHand, bool fromGrave, bool noEffect = false)
        {
            var pl = p[pi]; var d = c.D;
            if (pl.chars.Count >= Rule.CharMax || !d.IsChar) return null;
            var x = new Unit { uid = c.uid, id = c.id, ready = d.job == "attacker", fromHand = fromHand };
            x.attacks = MaxAttacks(pi, x);
            pl.chars.Add(x); pl.nSummon++;
            x.pop = "登場"; x.popCol = new Color(1f, 0.9f, 0.5f); x.popT = 0.9f;
            Log(fromHand ? $"{pl.name}は「{d.name}」を召喚した" : fromGrave ? $"墓地から「{d.name}」が場に出た" : $"「{d.name}」が場に出た");
            Ev(fromGrave ? "revive" : "summon", pi, c.id);
            if (!noEffect) Effects.Summoned(this, pi, x, fromHand, fromGrave);
            return x;
        }

        public bool ToBattle(int pi) { if (cur != pi || phase != "main" || status != "playing" || pending != null) return false; phase = "battle"; return true; }

        public bool Attack(int pi, Unit x, Unit t)   // t == null ならマスターを攻撃
        {
            int o = 1 - pi;
            if (!p[pi].chars.Contains(x) || AtkWhy(pi, x) != "") return false;
            var ok = AttackTargets(pi, x, out bool master);
            if (t == null ? !master : !ok.Contains(t)) return false;
            x.attacks--;
            Ev("attack", pi, x.id);
            bool extra = x.Has("extraAtk") && x.F("extraAtk") == turn && x.attacks == 0;
            if (t != null) x.f["hitUnitTurn"] = turn;
            if (x.Has("lure"))   // 赤ずきんの罠：攻撃は無効、3ダメージ
            {
                int lp = x.F("lure") - 1; x.f.Remove("lure");
                Log($"赤ずきんの罠！「{x.D.name}」の攻撃は無効になった");
                Damage(x, 3, "effect"); Check();
                if (Owner(x) < 0 && status == "playing") Draw(lp, 1);
                return true;
            }
            int A = Atk(pi, x) + Effects.BattleBonus(this, pi, x, t, extra);
            if (x.Has("mistUntil") && x.F("mistUntil") >= turn) { x.f.Remove("mistUntil"); A = Mathf.Max(0, A - 2); Log("霧の幕：この戦闘中ATK-2"); }
            if (x.D.id == "S034") A = Mathf.Min(A, 1);   // ピノキオ：与えるダメージは1
            A = Mathf.Max(0, A);
            if (t == null)
            {
                Log($"「{x.D.name}」が{p[o].name}のマスターを攻撃！ {A}ダメージ");
                DamageMaster(o, A, true);
                if (status == "playing") Effects.MasterHit(this, pi, x, A);
            }
            else
            {
                int B = Effects.CounterAtk(this, o, t, x);   // 同時ダメージ：先に両方の値を決める
                Log($"「{x.D.name}」(ATK{A}) と「{t.D.name}」(ATK{B}) が戦闘");
                int d0 = t.dmg;
                Damage(t, A, "battle", x);
                bool hit = t.dmg > d0;
                if (Effects.NoCounter(this, pi, x)) Log("反撃を受けない");
                else Damage(x, B, "battle", t);
                Check();
                bool killed = Owner(t) < 0, alive = Owner(x) == pi;
                if (status == "playing") Effects.AfterBattle(this, pi, x, t, killed, alive, hit, extra);
            }
            Check();
            return true;
        }

        /// <summary>ダメージ。kind は battle（戦闘）／effect（効果）／magic（魔法）</summary>
        public void Damage(Unit x, int n, string kind, Unit from = null)
        {
            int q = Owner(x); if (q < 0 || n <= 0) return;
            n = Effects.Reduce(this, q, x, n, kind, from);
            if (n <= 0) { x.pop = "0"; x.popCol = Color.white; x.popT = 0.9f; return; }
            x.dmg += n; x.shake = 0.35f; x.flash = 0.4f; x.pop = "-" + n; x.popCol = new Color(1f, 0.4f, 0.45f); x.popT = 1.1f;
            if (kind != "battle") Check();
        }
        public void Heal(Unit x, int n)
        {
            int v = Mathf.Min(n, x.dmg); if (v <= 0) return;
            x.dmg -= v; x.pop = "+" + v; x.popCol = new Color(0.5f, 1f, 0.7f); x.popT = 1.1f;
        }
        public void TempAtk(Unit x, int n, int until)
        {
            x.tmp.Add(new Buff { atk = n, until = until });
            x.pop = (n >= 0 ? "ATK+" : "ATK") + n; x.popCol = n >= 0 ? new Color(1f, 0.85f, 0.4f) : new Color(0.7f, 0.7f, 1f); x.popT = 1f;
        }
        public void AddMaxHp(Unit x, int n) { x.hpMod += n; x.pop = "HP+" + n; x.popCol = new Color(0.5f, 1f, 0.7f); x.popT = 1f; }
        public void AddAtk(Unit x, int n) { x.atkMod += n; x.pop = "ATK+" + n; x.popCol = new Color(1f, 0.85f, 0.4f); x.popT = 1f; }

        public void DamageMaster(int pi, int n, bool battle = false)
        {
            if (n <= 0 || status != "playing") return;
            var pl = p[pi];
            if (pl.shieldN > 0 && pl.shieldUntil >= turn) { int r = Mathf.Min(pl.shieldN, n); n -= r; pl.shieldN = 0; Log($"反転結界：マスターへのダメージを{r}減らした"); }
            if (n <= 0) return;
            if (!battle) n = Effects.MasterReduce(this, pi, n);
            if (n <= 0) return;
            Ev("hit", pi, null, n.ToString());
            pl.hp = Mathf.Max(0, pl.hp - n); pl.dmgTaken += n; pl.shake = 0.4f; pl.pop = "-" + n; pl.popT = 1.1f;
            // 負けの判定は Check() でまとめて行う（両方が同時に0なら引き分け）
        }
        public void HealMaster(int pi, int n)
        {
            var pl = p[pi]; int v = Mathf.Min(n, pl.maxHp - pl.hp); if (v <= 0) return;
            pl.hp += v; pl.pop = "+" + v; pl.popT = 1.1f; pl.healTurn = turn;
        }

        /// <summary>ユニットを破壊して墓地へ（守る効果があれば守る）</summary>
        public void Destroy(Unit x, string cause)
        {
            int q = Owner(x); if (q < 0) return;
            if (Effects.PreventDestroy(this, q, x, cause)) return;
            Remove(x, q, p[q].grave);
            Log($"「{x.D.name}」は破壊された");
            Ev("lost", q, x.id);
            Effects.Destroyed(this, q, x, cause);
        }
        /// <summary>場から取り除く（装備は墓地へ。本体は to へ。to が null なら消える）</summary>
        public void Remove(Unit x, int q, List<Card> to, bool bottom = false)
        {
            p[q].chars.Remove(x);
            foreach (var e in x.eq) p[q].grave.Add(e);
            x.eq.Clear();
            if (to != null) { var c = new Card { uid = x.uid, id = x.id }; if (bottom) to.Insert(0, c); else to.Add(c); }
        }
        /// <summary>破壊ではなく墓地に送る（破壊された時の効果は動かない）</summary>
        public void ToGrave(Unit x)
        {
            int q = Owner(x); if (q < 0) return;
            Remove(x, q, p[q].grave);
            Log($"「{x.D.name}」を墓地に送った");
        }
        /// <summary>進化デッキのカードを場に出す（at があればその枠に）</summary>
        public Unit EvoSummon(int pi, Card e, int at = -1)
        {
            var pl = p[pi]; if (!pl.evo.Remove(e) || pl.chars.Count >= Rule.CharMax) return null;
            var x = new Unit { uid = e.uid, id = e.id, ready = e.D.job == "attacker" };
            x.attacks = MaxAttacks(pi, x);
            if (at >= 0 && at <= pl.chars.Count) pl.chars.Insert(at, x); else pl.chars.Add(x);
            pl.nEvo++;
            x.pop = "進化！"; x.popCol = new Color(1f, 0.85f, 0.4f); x.popT = 1.2f;
            Log($"進化デッキから「{e.D.name}」を場に出した（進化デッキ残り{pl.evo.Count}枚）");
            Ev("summon", pi, e.id); Ev("fx", pi, e.id, "進化！");
            Effects.Summoned(this, pi, x, false, false);
            return x;
        }

        public void Bounce(Unit x)
        {
            int q = Owner(x); if (q < 0) return;
            Remove(x, q, p[q].hand);
            Log($"「{x.D.name}」は手札に戻った");
        }

        /// <summary>倒れたキャラを墓地へ</summary>
        public void Check()
        {
            for (int guard = 0; guard < 20; guard++)
            {
                bool any = false;
                for (int pi = 0; pi < 2; pi++)
                    foreach (var x in p[pi].chars.ToList())
                        if (Owner(x) == pi && CurHp(pi, x) <= 0) { Destroy(x, "damage"); any = true; }
                if (!any) break;
            }
            if (status == "playing" && p[0].hp <= 0 && p[1].hp <= 0)
            { status = "over"; winner = -1; reason = "両者が同時に敗北条件を満たした（引き分け）"; pending = null; pickQ.Clear(); After.Clear(); Log(reason); return; }
            for (int pi = 0; pi < 2; pi++) if (p[pi].hp <= 0) Lose(pi, "マスターHPが0になった");
        }

        // ---- 選ぶ ----
        public void Choose(Pick k)
        {
            if (status != "playing") return;
            k.opts = k.opts.Where(o => o != null).Distinct().ToList();
            if (k.opts.Count == 0) { k.then?.Invoke(new List<object>()); return; }
            bool human = !p[k.pi].cpu && cur == k.pi;
            if (!human) { k.then?.Invoke(AutoChoose(k)); return; }
            if (pending == null) pending = k; else pickQ.Enqueue(k);
        }
        public static List<object> AutoChoose(Pick k)
        {
            var s = k.score ?? (_ => 1);
            var l = k.opts.OrderByDescending(s).ToList();
            if (k.optional) l = l.Where(o => s(o) > 0).ToList();
            return l.Take(k.max).ToList();
        }
        /// <summary>プレイヤーが選び終えた</summary>
        public void Answer(List<object> sel)
        {
            var k = pending; if (k == null) return;
            pending = null;
            k.then?.Invoke(sel);
            Check();
            if (pending == null && pickQ.Count > 0) pending = pickQ.Dequeue();
            while (pending == null && After.Count > 0) { var a = After[0]; After.RemoveAt(0); a(); Check(); }
        }

        /// <summary>ターンを終われない理由（赤ずきんの罠にかかったユニットは、攻撃できるなら攻撃しなければならない）</summary>
        public string EndWhy(int pi)
        {
            var x = p[pi].chars.FirstOrDefault(y => y.Has("lure") && y.ready && y.attacks > 0 && !FirstTurnBlock(pi) && !(y.Has("noAtkUntil") && y.F("noAtkUntil") >= turn) && string.IsNullOrEmpty(Effects.AtkWhy(this, pi, y)));
            return x != null ? $"「{x.D.name}」は赤ずきんの罠で、このターン必ず攻撃しなければなりません" : "";
        }

        public bool EndTurn(int pi)
        {
            if (cur != pi || status != "playing" || pending != null || (phase != "main" && phase != "battle")) return false;
            if (EndWhy(pi) != "") return false;
            phase = "end";
            var pl = p[pi];
            Ev("end", pi);
            Effects.TurnEnd(this, pi);
            Check();
            if (status != "playing") return true;
            AfterPick(() => FinishTurn(pi));
            return true;
        }
        void FinishTurn(int pi)
        {
            var pl = p[pi];
            while (pl.hand.Count > Rule.HandMax)   // 手札上限：コストのいちばん高いカードから墓地へ
            {
                var h = pl.hand.OrderByDescending(c => c.D.cost).First();
                pl.hand.Remove(h); pl.grave.Add(h);
                Log($"手札が多すぎるので「{h.D.name}」を墓地へ送った");
            }
            for (int q = 0; q < 2; q++)
                foreach (var x in p[q].chars)
                {
                    if (x.tmp.Count == 0) continue;
                    x.tmp.RemoveAll(t => t.until <= turn);
                    if (CurHp(q, x) <= 0) x.dmg = MaxHp(q, x) - 1;   // 一時的な最大HPの終わりではHP1で残る
                }
            pl.bonus = 0;
            StartTurn(1 - pi);
        }
    }
}

// カードバトルRPG の戦闘（コマンド式）
// ブラウザ版の rpgBattle / rbGo / rbAct / rbTurnEnd / rbEnd を移したもの。
// コマンド：たたかう・固有・気力をためる・防御・道具・にげる
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Sereness
{
    public class Unit
    {
        public string id, cid, name;          // id＝仲間のキャラ、cid＝敵のカード
        public int lv, hp, max, atk, def, ki, spd;
        public double eva, guard;
        public string fav;
        public bool boss, strong, ally;
        public Dictionary<string, int> st = new Dictionary<string, int>();
        public int S(string k) => st.TryGetValue(k, out var v) ? v : 0;
        public void Set(string k, int v) => st[k] = v;
        public bool Alive => hp > 0;
        // 画面の動き
        public float shake, flash, lunge;
        public string pop; public Color popCol; public float popT;
    }

    public class Act { public bool foe; public int i, n; public string k; public SkillDef sk; public int target = -1, at = -1; public int order; }

    public class Battle
    {
        public List<Unit> allies = new List<Unit>(), foes = new List<Unit>();
        public Dictionary<int, Act> pick = new Dictionary<int, Act>();   // 仲間 i が選んだ行動
        public List<Act> queue = new List<Act>();
        public List<string> log = new List<string>(), hist = new List<string>();
        public string phase = "pick";   // pick（コマンドを選ぶ）／run（行動中）／win／lose／run_away
        public int turn = 1, sel = 0;
        public bool isBoss; public string kind;
        public int area;
        public Act cur;
        public string banner;
        // 結果
        public int gotExp, gotCoin; public List<string> ups = new List<string>();
        public double rw = 1;   // ダンジョンの難易度の報酬倍率（経験値・コインも増える）
        bool miracle;
        Dictionary<string, List<string>> known0 = new Dictionary<string, List<string>>();

        static readonly Dictionary<string, string> STN = new Dictionary<string, string>
            { {"psn","毒"},{"par","麻痺"},{"slp","睡眠"},{"cnf","混乱"},{"seal","封印"},{"curse","呪い"},{"weak","弱体"},{"blind","幻惑"} };
        static readonly string[] BadSt = { "psn", "par", "slp", "cnf", "seal", "curse", "weak", "blind" };

        public static string FoeName(string cid)
        {
            var nm = J.S(J.G(Db.Cards, cid), "name", "まもの");
            foreach (var p in new[] { "童話お供 ", "童話お供", "童話 ", "童話", "時計塔の" }) if (nm.StartsWith(p)) { nm = nm.Substring(p.Length); break; }
            return nm;
        }

        static Unit Foe(string cid, int lv, string kind)
        {
            double m = kind == "boss" ? 2.4 : kind == "strong" ? 1.7 : 1;
            int hp = Mathf.RoundToInt((float)((26 + lv * 13) * m));
            return new Unit
            {
                cid = cid, name = FoeName(cid), lv = lv, hp = hp, max = hp,
                atk = Mathf.RoundToInt((float)(6 + lv * 2.6 * (kind != null ? 1.15 : 1))), def = Mathf.RoundToInt(3 + lv * 1.6f),
                boss = kind == "boss", strong = kind == "strong",
            };
        }

        static Unit Ally(string id)
        {
            var c = Party.Get(id); var s = Party.StatOf(id); var d = c.Def;
            return new Unit { id = id, name = d.name, lv = c.lv, hp = Mathf.Max(1, Mathf.Min(c.hp, s.hp)), max = s.hp, atk = s.atk, def = s.def, ki = c.ki, fav = d.fav, spd = d.spd + (P(id, "swift") ? 2 : 0), eva = d.eva + (P(id, "nimble") ? 0.1 : 0), ally = true };
        }
        static bool P(string id, string k) => id != null && Party.Pas(id, k);

        /// <summary>戦闘を始める。kind は null（ふつう）／"strong"／"boss"</summary>
        /// <summary>dg：ダンジョンの中なら、その階・ボスの番号・難易度の倍率を使う</summary>
        public static Battle Start(int areaIndex, string kind, double diffMul = 1, Dungeon dg = null)
        {
            var A = Db.Areas[areaIndex];
            if (kind == "rand") kind = null;
            var b = new Battle { area = areaIndex, kind = kind, isBoss = kind == "boss" || kind == "hidden" };
            var lvr = J.L(J.G(A, "lv"));
            int lo = lvr.Count > 0 ? (int)(double)lvr[0] : 1, hi = lvr.Count > 1 ? (int)(double)lvr[1] : lo;
            if (dg != null) { diffMul = Dungeon.Diffs[dg.diff].m; lo = lo + Mathf.RoundToInt((hi - lo) * dg.f / (float)Mathf.Max(1, dg.n - 1)); }
            if (kind == "hidden")
            {
                var h = J.G(A, "hidden");
                b.foes.Add(Foe(J.S(h, "cid"), J.I(h, "lv"), "boss"));
            }
            else if (kind == "boss")
            {
                var bs = J.L(J.G(A, "bosses"));
                var bo = bs[dg != null ? Mathf.Clamp(dg.boss, 0, bs.Count - 1) : Random.Range(0, bs.Count)];
                b.foes.Add(Foe(J.S(bo, "cid"), J.I(bo, "lv"), "boss"));
            }
            else if (kind == "strong")
            {
                var ss = J.L(J.G(A, "strong"));
                b.foes.Add(Foe(J.Str(ss[Random.Range(0, ss.Count)]), hi + 1, "strong"));
            }
            else
            {
                var fs = J.L(J.G(A, "foes"));
                int n = 1 + Random.Range(0, 3);
                for (int i = 0; i < n; i++)
                    b.foes.Add(Foe(J.Str(fs[Random.Range(0, fs.Count)]), Mathf.Max(1, (dg != null ? lo + Random.Range(0, 3) : Random.Range(lo, hi + 1)) - (n > 2 ? 1 : 0)), null));
            }
            if (diffMul != 1) foreach (var f in b.foes) { f.hp = f.max = Mathf.RoundToInt((float)(f.max * diffMul)); f.atk = Mathf.RoundToInt((float)(f.atk * diffMul)); f.def = Mathf.RoundToInt((float)(f.def * diffMul)); }
            // 同じ名前の敵には A・B・C を付ける
            var cnt = b.foes.GroupBy(f => f.name).Where(g => g.Count() > 1).Select(g => g.Key).ToList();
            foreach (var nm in cnt) { int k = 0; foreach (var f in b.foes.Where(f => f.name == nm)) f.name += "ABC"[k++ % 3]; }
            foreach (var id in Party.Members) b.allies.Add(Ally(id));
            b.rw = dg != null ? Dungeon.Diffs[dg.diff].rw : 1;
            foreach (var a in b.allies) if (P(a.id, "kistart")) a.ki = Mathf.Min(Party.KiMax, a.ki + 30);
            if (b.allies.Any(a => P(a.id, "guardall"))) foreach (var a in b.allies) { a.Set("db", 1); a.Set("dbT", 2); }
            foreach (var id in Party.Joined) b.known0[id] = Party.Skills(id).Select(s => s.id).ToList();
            b.log.Add(kind == "boss" ? "ボスが立ちはだかった！" : kind == "strong" ? "強敵があらわれた！" : "敵があらわれた！");
            b.NextSel();
            return b;
        }

        public void NextSel()
        {
            for (int i = 0; i < allies.Count; i++) if (allies[i].Alive && !pick.ContainsKey(i)) { sel = i; return; }
            sel = -1;
        }
        public bool AllPicked => allies.Select((a, i) => !a.Alive || pick.ContainsKey(i)).All(x => x);
        public int HerbLeft => Party.Herb - pick.Values.Count(p => p.k == "薬");

        // ---- コマンドを選ぶ ----
        public void Choose(int i, string k, SkillDef sk = null, int at = -1)
        {
            var a = new Act { i = i, k = k, n = k == "防" ? 5 : Random.Range(3, 7), sk = sk, at = at };
            if (pick.TryGetValue(i, out var old)) a.target = old.target;
            if (a.target < 0 || a.target >= foes.Count || !foes[a.target].Alive) a.target = foes.FindIndex(f => f.Alive);
            pick[i] = a;
            NextSel();
        }
        // ---- 交代（1ターンに1回・控えの仲間と入れかえ） ----
        public bool swapUsed;
        public List<string> Bench => Party.Joined.Concat(Party.Members).Distinct().Where(id => !allies.Any(x => x.id == id)).ToList();
        public bool Swap(int i, string id)
        {
            if (phase != "pick" || swapUsed || i < 0 || i >= allies.Count || !Bench.Contains(id) || Party.Get(id).hp <= 0) return false;
            var old = allies[i]; var oc = Party.Get(old.id); oc.hp = old.hp; oc.ki = old.ki;
            var nu = Ally(id); allies[i] = nu;
            if (i < Party.Members.Count) Party.Members[i] = id;
            if (!known0.ContainsKey(id)) known0[id] = Party.Skills(id).Select(s => s.id).ToList();
            pick.Remove(i); swapUsed = true; sel = i;
            log.Add($"{old.name}と{nu.name}が交代した！");
            return true;
        }
        public void Target(int i, int foe) { if (pick.TryGetValue(i, out var a)) a.target = foe; }

        // ---- 行動開始 ----
        public void Go()
        {
            if (phase != "pick") return;
            var acts = new List<Act>();
            foreach (var kv in pick) if (allies[kv.Key].Alive) acts.Add(kv.Value);
            for (int i = 0; i < foes.Count; i++) if (foes[i].Alive) acts.Add(FoeAct(i));
            foreach (var a in acts)
            {
                var u = a.foe ? foes[a.i] : allies[a.i];
                a.order = a.n + u.spd + (a.k == "突" ? 3 : 0) + (u.S("hst") > 0 ? 3 : 0) - (u.S("slow") > 0 ? 3 : 0);
            }
            acts = acts.OrderByDescending(a => a.order).ThenBy(a => a.foe ? 1 : 0).ThenBy(a => a.i).ToList();
            foreach (var a in acts)   // 防御はそのターンのはじめから効く
            {
                var me = a.foe ? foes[a.i] : allies[a.i];
                if (a.k == "防") me.guard = Mathf.Min(0.8f, (float)((0.08 + 0.08 * a.n) * Fav(me, a.k)));
                if (a.k == "守") me.guard = Mathf.Min(0.6f, (float)((0.05 + 0.05 * a.n) * Fav(me, a.k)));
            }
            hist.AddRange(log); log.Clear(); log.Add($"― ターン{turn} ―");
            queue = acts; phase = "run";
        }

        Act FoeAct(int i)
        {
            var f = foes[i]; int n = Random.Range(1, 8);
            string k;
            if (f.ki >= 100 && f.boss && Random.value < 0.5f) k = "奥";
            else if (f.ki >= 50 && Random.value < 0.55f) k = f.boss ? (Random.value < 0.5f ? "覇" : "極") : "技";
            else
            {
                var pool = f.boss ? "攻攻攻連強爆斬防守気気毒麻弱呪" : f.strong ? "攻攻攻連強突打防気気守毒弱" : "攻攻攻攻連突打射防守気気毒麻";
                k = pool[Random.Range(0, pool.Length)].ToString();
            }
            return new Act { foe = true, i = i, n = n, k = k };
        }

        static double Fav(Unit u, string k) => u.fav != null && u.fav == k ? 1.4 : 1;

        /// <summary>1つ行動を進める。全部終わったら false</summary>
        public bool Step()
        {
            banner = null;
            if (!foes.Any(f => f.Alive)) { End(true); return false; }
            if (!allies.Any(a => a.Alive)) { End(false); return false; }
            if (queue.Count == 0)
            {
                TurnEnd();
                if (!foes.Any(f => f.Alive)) { End(true); return false; }
                if (!allies.Any(a => a.Alive)) { End(false); return false; }
                turn++; pick.Clear(); phase = "pick"; swapUsed = false; NextSel();
                return false;
            }
            cur = queue[0]; queue.RemoveAt(0);
            Do(cur);
            return true;
        }

        // ---- 行動の中身 ----
        Unit me; List<Unit> enemies, friends; Act A; string fv;

        void Say(string t) => log.Add($"{me.name}【{CmdName(A)}】 {t}");
        static string CmdName(Act a) => a.foe ? a.k : a.k == "攻" ? "たたかう" : a.k == "技" ? "固有" : a.k == "気" ? "気力をためる" : a.k == "防" ? "防御" : a.k == "薬" ? "道具" : a.k;

        Unit PickT()
        {
            if (me.S("cnf") > 0 && Random.value < 0.5f) { var l = allies.Concat(foes).Where(x => x.Alive && x != me).ToList(); return l[Random.Range(0, l.Count)]; }
            if (A.foe) { var l = allies.Where(x => x.Alive).ToList(); return l[Random.Range(0, l.Count)]; }
            var t = A.target >= 0 && A.target < foes.Count ? foes[A.target] : null;
            return t != null && t.Alive ? t : foes.First(f => f.Alive);
        }

        static double AtkOf(Unit u) => u.atk * (u.ally && (double)u.hp / u.max <= .3 && P(u.id, "brave") ? 1.3 : 1) * (1 + (u.S("up") > 0 ? .3 : 0) + (u.S("abT") > 0 ? (u.S("ab") == 2 ? .6 : .35) : 0)) * (u.S("weak") > 0 ? .75 : 1) * (u.S("curse") > 0 ? .8 : 1);
        static double DefOf(Unit u) => u.def * (1 + (u.S("up") > 0 ? .3 : 0) + (u.S("dbT") > 0 ? (u.S("db") == 2 ? .7 : .4) : 0)) * (u.S("weak") > 0 ? .75 : 1) * (u.S("curse") > 0 ? .8 : 1);
        static int Dmg(double atk, int n, double mul, Unit t, double pierce = 0)
            => Mathf.Max(1, Mathf.RoundToInt((float)((atk * (0.55 + 0.15 * n) * mul - DefOf(t) * 0.5 * (1 - pierce)) * (1 - t.guard))));
        int D(Unit t, double mul, double pierce = 0)
        {
            double m = mul * Fav(me, A.k);
            if (me.S("mirNext") > 0) { m *= 1.5; me.Set("mirNext", 0); }
            if (me.S("abT") > 0 && me.S("ab") == 2 && Random.value < 0.3f) m *= 1.5;
            if (me.ally)   // パッシブ
            {
                var id = me.id;
                m *= (P(id, "stardmg") ? 1.15 : 1) * (P(id, "starlord") ? 1.12 : 1) * (P(id, "goddess") ? 1.15 : 1) * (P(id, "fullhp") && me.hp >= me.max ? 1.25 : 1)
                    * (allies.Any(x => x.Alive && P(x.id, "resonance")) ? 1.1 : 1) * (turn == 1 && P(id, "first") ? 1.5 : 1) * (P(id, "crit") && Random.value < .15f ? 1.5 : 1);
            }
            return Dmg(AtkOf(me), A.n, m, t, pierce);
        }

        string Hurt(Unit t, int d, bool sure = false)
        {
            if (t == null || !t.Alive) return "";
            if (!sure && me.S("blind") > 0 && Random.value < 0.35f) return $"{t.name}への攻撃は外れた！";
            double ev = t.eva + (t.S("mir") > 0 ? 0.3 : 0);
            if (!sure && ev > 0 && Random.value < ev) return $"{t.name}はひらりとかわした！";
            if (t.S("dbT") > 0 && t.S("db") == 2) d = Mathf.Max(1, Mathf.RoundToInt(d * 0.8f));
            t.hp = Mathf.Max(0, t.hp - d);
            if (t.S("slp") > 0) t.Set("slp", 0);
            t.shake = 0.35f; t.flash = 0.45f; t.pop = "-" + d; t.popCol = new Color(1f, 0.45f, 0.5f); t.popT = 1.1f;
            string pre = "";
            if (t.Alive && t.ally && t != me && me.Alive && P(t.id, "counter") && Random.value < .2f) { int cd = Mathf.Max(1, Mathf.RoundToInt(d * .5f)); me.hp = Mathf.Max(0, me.hp - cd); me.shake = 0.35f; pre += $"{t.name}のカウンター！（{me.name}に{cd}） "; }
            if (!t.Alive && t.ally && !miracle && allies.Any(x => x.Alive && P(x.id, "miracle")) && Random.value < .25f) { miracle = true; t.hp = Mathf.Max(1, Mathf.RoundToInt(t.max * .3f)); pre += $"奇跡の星光！ {t.name}がよみがえった！ "; }
            if (!t.Alive && t.ally && P(t.id, "ophelia") && t.S("oph") == 0) { t.Set("oph", 1); t.hp = 1; pre += $"{t.name}は不屈の心で踏みとどまった！ "; }
            if (!t.Alive && t.S("guts") > 0) { int g = t.S("guts"); t.Set("guts", 0); t.hp = g == 2 ? Mathf.Max(1, Mathf.RoundToInt(t.max * 0.3f)) : 1; pre = $"{t.name}は{(g == 2 ? "よみがえった" : "踏みとどまった")}！ "; }
            var s = $"{pre}{t.name}に{d}ダメージ";
            if (!t.Alive) s += $"！ {t.name}をたおした";
            return s;
        }

        string Heal(Unit t, double h)
        {
            if (me != null && me.ally && A != null && !A.foe) h *= (P(me.id, "healup") ? 1.25 : 1) * (P(me.id, "goddess") ? 1.25 : 1);
            int v = Mathf.Max(1, Mathf.RoundToInt((float)h));
            t.hp = Mathf.Min(t.max, t.hp + v);
            t.pop = "+" + v; t.popCol = new Color(0.55f, 1f, 0.75f); t.popT = 1.1f;
            return $"{t.name}+{v}";
        }

        string Inflict(Unit t, string key, int turns, double rate)
        {
            if (me != null && me.ally && P(me.id, "hex")) rate = Mathf.Min(.98f, (float)(rate * 1.2));
            if (t == null || !t.Alive || Random.value > rate) return "";
            if (t.ally && P(t.id, "resist") && Random.value < .5f) return $" {t.name}は冷静に状態異常を防いだ！";
            t.Set(key, Mathf.Max(t.S(key), turns));
            var tx = $" {t.name}は{STN[key]}状態になった！";
            if (me != null && me.ally && me.id == "lum" && P("lum", "chain") && Random.value < .5f)
            {
                var o = enemies.Where(x => x.Alive && x != t && x.S(key) == 0).ToList();
                if (o.Count > 0) { var x = o[Random.Range(0, o.Count)]; x.Set(key, turns); tx += $" カースチェイン！ {x.name}にも{STN[key]}が広がった！"; }
            }
            return tx;
        }

        void Cure(Unit t) { foreach (var k in BadSt) t.Set(k, 0); }

        Unit Low() => friends.Where(x => x.Alive).OrderBy(x => (double)x.hp / x.max).First();

        void Do(Act a)
        {
            A = a; me = a.foe ? foes[a.i] : allies[a.i];
            if (!me.Alive) return;
            enemies = a.foe ? allies : foes; friends = a.foe ? foes : allies;
            fv = Fav(me, a.k) > 1 ? "（得意！）" : "";
            me.lunge = 0.3f;
            if (a.k == "薬")
            {
                if (Party.Herb <= 0) { Say("やくそうがない！"); return; }
                Party.Herb--; var t = Low(); Say($"やくそうで{Heal(t, Party.HerbHeal)} 回復（残り{Party.Herb}個）"); return;
            }
            if (me.S("slp") > 0) { Say("眠っていて動けない…"); return; }
            if (me.S("par") > 0) { me.Set("par", 0); Say("麻痺して動けない！"); return; }
            if (me.S("seal") > 0 && (a.k == "技" || a.k == "極" || a.k == "奥" || a.k == "覇")) { Say("技が封じられていて使えない！"); return; }
            int kc = a.k == "技" ? (a.foe ? 50 : Mathf.RoundToInt((a.sk?.ki ?? 50) * (P(me.id, "kisave") ? .8f : 1f))) : a.k == "極" ? 50 : a.k == "奥" ? 100 : 0;
            if (kc > 0 && me.ki < kc) { var t = PickT(); Say($"気力が足りない…弱い攻撃 {Hurt(t, Dmg(AtkOf(me), a.n, 0.5, t))}"); return; }
            me.ki -= kc;

            switch (a.k)
            {
                case "攻": { var t = PickT(); Say(Hurt(t, D(t, 1)) + fv); break; }
                case "連": { var t = PickT(); int n = 2 + (Random.value < 0.4f ? 1 : 0); var p = new List<string>(); for (int i = 0; i < n && t.Alive; i++) p.Add(Hurt(t, D(t, 0.5))); Say($"{n}回攻撃！ {string.Join("、", p)}"); break; }
                case "強": { var t = PickT(); Say(Hurt(t, D(t, 1.5))); break; }
                case "突": { var t = PickT(); Say(Hurt(t, D(t, 1.05))); break; }
                case "斬": { var t = PickT(); Say("防御を断ち切る！ " + Hurt(t, D(t, 1, 1))); break; }
                case "打": { var t = PickT(); Say(Hurt(t, D(t, 1)) + Inflict(t, "par", 1, 0.25 + 0.04 * a.n)); break; }
                case "射": { var t = PickT(); Say(Hurt(t, D(t, 0.95), true)); break; }
                case "爆": Say("敵全体に爆発！ " + string.Join("、", enemies.Where(x => x.Alive).ToList().Select(t => Hurt(t, D(t, 0.6))))); break;
                case "防": case "守": Say($"身を守っている（ダメージ{Mathf.RoundToInt((float)me.guard * 100)}%カット）"); break;
                case "気":
                    {
                        int g = a.foe ? a.n * 10 : Mathf.RoundToInt((float)((Party.KiCharge + Random.value * 10) * Fav(me, "気")));
                        me.ki = Mathf.Min(Party.KiMax, me.ki + g); Say($"気力が{g}たまった（{me.ki}/{Party.KiMax}）"); break;
                    }
                case "毒": case "麻": case "眠": case "混": case "封": case "呪": case "弱":
                    {
                        var map = new Dictionary<string, (string, int)> { { "毒", ("psn", 3) }, { "麻", ("par", 1) }, { "眠", ("slp", 2) }, { "混", ("cnf", 2) }, { "封", ("seal", 2) }, { "呪", ("curse", 3) }, { "弱", ("weak", 3) } };
                        var (key, tn) = map[a.k]; var t = PickT();
                        var r = Inflict(t, key, tn, Mathf.Min(0.95f, (float)(0.35 + 0.08 * a.n))); Say(r != "" ? r.Trim() : $"{t.name}には効かなかった…"); break;
                    }
                case "極": { var t = PickT(); banner = "究極の一撃"; Say("究極の一撃！ " + Hurt(t, D(t, 2.8))); break; }
                case "覇": banner = "覇気"; Say("覇気が敵を圧倒する！ " + string.Join("、", enemies.Where(x => x.Alive).ToList().Select(t => Hurt(t, D(t, 0.8)) + Inflict(t, "par", 1, 0.3)))); break;
                case "奥": { var t = PickT(); banner = "奥義"; Say("奥義！ " + Hurt(t, D(t, 3.8))); break; }
                case "技":
                    if (a.foe) { var t = PickT(); banner = "ちからため攻撃"; Say("ちからため攻撃！ " + Hurt(t, D(t, 1.9))); }
                    else { Skill(a.sk); AfterSkill(a.sk); }
                    break;
                default: { var t = PickT(); Say(Hurt(t, D(t, 1))); break; }
            }
        }

        void Skill(SkillDef S)
        {
            if (S == null) { var t0 = PickT(); Say(Hurt(t0, D(t0, 1))); return; }
            var c = Party.Get(me.id); c.sm[S.id] = (c.sm.TryGetValue(S.id, out var u) ? u : 0) + 1;
            banner = S.nm;
            var at = A.at >= 0 && A.at < friends.Count ? friends[A.at] : null;
            var alive = enemies.Where(x => x.Alive).ToList();
            switch (S.fx)
            {
                case "one": { var t = PickT(); var r = Hurt(t, D(t, S.mul, S.pierce ? 1 : 0)); if (S.chase > 0 && t.Alive) r += "、追撃 " + Hurt(t, D(t, S.chase)); Say(r + fv); break; }
                case "multi": { var t = PickT(); var p = new List<string>(); for (int i = 0; i < S.hits && t.Alive; i++) p.Add(Hurt(t, D(t, S.mul))); Say($"{S.hits}回連続攻撃！ {string.Join("、", p)}"); break; }
                case "rand":
                    {
                        var p = new List<string>();
                        for (int i = 0; i < S.hits; i++) { var l = enemies.Where(x => x.Alive).ToList(); if (l.Count == 0) break; var t = l[Random.Range(0, l.Count)]; p.Add(Hurt(t, D(t, S.mul))); }
                        Say($"{S.hits}回の連続攻撃！ {string.Join("、", p.Take(6))}{(p.Count > 6 ? $" …ほか{p.Count - 6}回" : "")}"); break;
                    }
                case "all":
                    Say(string.Join("、", alive.Select(t => Hurt(t, D(t, S.mul)) + (S.stun > 0 ? Inflict(t, "par", 1, S.stun) : "") + (S.slow && t.Alive ? Slow(t) : ""))) + fv); break;
                case "genesis":
                    {
                        var r = string.Join("、", alive.Select(t => Hurt(t, D(t, S.mul))));
                        foreach (var f in friends) { f.st.Clear(); f.hp = f.max; f.ki = Party.KiMax; }
                        Say(r + "　星界創世の光で、味方全員のHPと気力が全回復した！"); break;
                    }
                case "heal":
                    {
                        var t = at != null && at.Alive ? at : Low(); var r = Heal(t, t.max * S.pct);
                        if (S.regen > 0) { t.Set("rg", (int)S.regen); r += "（継続回復）"; }
                        if (S.cure) { Cure(t); r += "（状態異常も回復）"; }
                        Say(r + " 回復"); break;
                    }
                case "healall":
                    Say(string.Join("、", friends.Where(x => x.Alive).ToList().Select(t => { if (S.cure) Cure(t); return Heal(t, t.max * S.pct); })) + (S.cure ? "（状態異常も回復）" : "")); break;
                case "regenall":
                    foreach (var t in friends.Where(x => x.Alive)) { t.Set("rg", (int)S.regen); if (S.ki2 > 0) t.ki = Mathf.Min(Party.KiMax, t.ki + (int)S.ki2); }
                    Say($"味方全員に継続回復がついた（{(int)S.regen}ターン）"); break;
                case "atkup": case "defup":
                    {
                        var t = S.self ? me : at != null && at.Alive ? at : me; bool up = S.fx == "atkup";
                        if (up) { t.Set("ab", S.big ? 2 : 1); t.Set("abT", 3); } else { t.Set("db", S.big ? 2 : 1); t.Set("dbT", 3); }
                        Say($"{t.name}の{(up ? "攻撃力" : "防御力")}が{(S.big ? "大きく" : "")}上がった！（3ターン）"); break;
                    }
                case "upall":
                    foreach (var t in friends.Where(x => x.Alive)) { if (S.atk) { t.Set("ab", S.big ? 2 : 1); t.Set("abT", 3); } if (S.def) { t.Set("db", S.big ? 2 : 1); t.Set("dbT", 3); } if (S.regen > 0) t.Set("rg", (int)S.regen); }
                    Say($"味方全員の{(S.atk && S.def ? "攻撃力と防御力" : S.atk ? "攻撃力" : "防御力")}が{(S.big ? "大きく" : "")}上がった！"); break;
                case "haste": { var t = at != null && at.Alive ? at : me; t.Set("hst", 2); Say($"{t.name}の素早さが上がった！"); break; }
                case "guts": { var t = at != null && at.Alive ? at : me; t.Set("guts", S.g >= 2 ? 2 : 1); Say($"{t.name}に{(S.g >= 2 ? "自動復活" : "致死ダメージ耐性")}がついた！"); break; }
                case "kiall": foreach (var t in friends.Where(x => x.Alive)) t.ki = Mathf.Min(Party.KiMax, t.ki + (int)S.ki2); Say($"味方全員の気力が{(int)S.ki2}回復した！"); break;
                case "balance":
                    {
                        var L = friends.Where(x => x.Alive).ToList(); double r = L.Average(t => (double)t.hp / t.max);
                        foreach (var t in L) t.hp = Mathf.Max(1, Mathf.RoundToInt((float)(t.max * r)));
                        Say($"味方全員のHPが{Mathf.RoundToInt((float)r * 100)}%にそろった！"); break;
                    }
                case "stat": { var t = PickT(); var tx = S.mul > 0 ? Hurt(t, D(t, S.mul)) : ""; var r = Inflict(t, S.st, S.turns, Mathf.Min(0.98f, (float)S.rate)); Say((tx + (r != "" ? r : $" {t.name}には効かなかった…")).Trim()); break; }
                case "statall": Say(string.Join("、", alive.Select(t => (S.mul > 0 ? Hurt(t, D(t, S.mul)) : t.name) + (Inflict(t, S.st, S.turns, Mathf.Min(0.98f, (float)S.rate)) is var r && r != "" ? r : " 効かなかった")))); break;
                case "steal":
                    {
                        var t = PickT(); var tx = Hurt(t, D(t, S.mul));
                        if (t.Alive && Random.value < S.rate) { var r = Random.value; if (r < 0.6f) { Party.Herb++; tx += "、やくそうを盗んだ！"; } else { int cn = 20 + t.lv * 15; Party.Coins += cn; tx += $"、{cn}コインを盗んだ！"; } }
                        Say(tx); break;
                    }
                case "mirage": me.Set("mir", 2); me.Set("mirNext", 1); Say("残像を残して動く！ 回避率アップ＋次の攻撃が強化された"); break;
                case "illusion":
                    {
                        var t = PickT(); var p = new List<string>(); for (int i = 0; i < 4 && t.Alive; i++) p.Add(Hurt(t, D(t, 0.6)));
                        if (t.Alive) p.Add("背後から " + Hurt(t, D(t, 1.5)));
                        me.Set("mir", 2); Say("「ふふっ……本物の私は、どこかしら？♡」 " + string.Join("、", p)); break;
                    }
                case "revive":
                    {
                        var t = at != null && !at.Alive ? at : friends.FirstOrDefault(x => !x.Alive);
                        if (t == null) Say("倒れた仲間がいないので、何も起きなかった…"); else { t.st.Clear(); t.hp = 0; Say($"{t.name}が復活した！ {Heal(t, t.max * S.pct)}"); }
                        break;
                    }
                case "reviveall":
                    {
                        var dead = friends.Where(x => !x.Alive).ToList();
                        if (dead.Count == 0) Say(string.Join("、", friends.Where(x => x.Alive).ToList().Select(t => Heal(t, t.max * 0.2))) + " 回復");
                        else Say(string.Join("、", dead.Select(t => { t.st.Clear(); return $"{t.name}が復活！ {Heal(t, t.max * S.pct)}"; })));
                        break;
                    }
                default: { var t = PickT(); Say(Hurt(t, D(t, S.mul))); break; }
            }
        }

        string Slow(Unit t) { t.Set("slow", 2); return ""; }

        /// <summary>技で攻撃したあとのパッシブ（流星の導き・星界との契約）</summary>
        void AfterSkill(SkillDef S)
        {
            if (S == null || !me.ally) return;
            if (!new[] { "one", "multi", "all", "rand", "stat", "statall", "steal", "illusion", "genesis" }.Contains(S.fx)) return;
            if (P(me.id, "meteor") && Random.value < .2f) { var l = enemies.Where(x => x.Alive).ToList(); if (l.Count > 0) { var t = l[Random.Range(0, l.Count)]; log.Add($"流星の導き！ {Hurt(t, D(t, .7))}"); } }
            if (P(me.id, "kidrain")) me.ki = Mathf.Min(Party.KiMax, me.ki + 5);
        }

        void TurnEnd()
        {
            foreach (var a in allies) if (a.Alive) a.ki = Mathf.Min(Party.KiMax, a.ki + Party.KiTurn + (P(a.id, "kiup") ? 5 : 0));
            foreach (var a in allies.Where(x => x.Alive && P(x.id, "regen"))) { int h = Mathf.Max(1, Mathf.RoundToInt(a.max * .05f)); a.hp = Mathf.Min(a.max, a.hp + h); }
            if (allies.Any(a => a.Alive && P(a.id, "cheer"))) foreach (var a in allies.Where(x => x.Alive)) a.hp = Mathf.Min(a.max, a.hp + Mathf.Max(1, Mathf.RoundToInt(a.max * .03f)));
            foreach (var u in allies.Concat(foes))
            {
                u.guard = 0;
                if (u.Alive && u.S("psn") > 0) { int d = Mathf.Max(1, Mathf.RoundToInt(u.max * 0.07f)); u.hp = Mathf.Max(u.boss ? 1 : 0, u.hp - d); log.Add($"{u.name}は毒で{d}ダメージ"); }
                if (u.Alive && u.S("rg") > 0) { int h = Mathf.Max(1, Mathf.RoundToInt(u.max * 0.08f)); u.hp = Mathf.Min(u.max, u.hp + h); log.Add($"{u.name}は継続回復で{h}回復"); }
                foreach (var k in new[] { "psn", "slp", "cnf", "seal", "curse", "weak", "blind", "up", "hst", "slow", "abT", "dbT", "rg", "mir" })
                    if (u.S(k) > 0) u.Set(k, u.S(k) - 1);
            }
        }

        public void RunAway()
        {
            if (isBoss) return;
            SaveBack();
            phase = "run_away";
        }

        void SaveBack()
        {
            foreach (var a in allies) { var c = Party.Get(a.id); c.hp = Mathf.Max(phase == "lose" ? 1 : 1, a.hp); c.ki = a.ki; }
        }

        void End(bool won)
        {
            cur = null;
            foreach (var a in allies) { var c = Party.Get(a.id); c.hp = won ? Mathf.Max(1, a.hp) : Party.StatOf(a.id).hp; c.ki = won ? a.ki : 0; }
            foreach (var id in Party.Joined) { var c = Party.Get(id); if (c.hp < 1) c.hp = won ? 1 : Party.StatOf(id).hp; }   // 交代で控えに戻った人も
            if (!won) { phase = "lose"; return; }
            double Mul(Unit f) => (f.boss ? 3 : f.strong ? 2 : 1) * rw;
            gotExp = foes.Sum(f => Mathf.RoundToInt((float)((f.lv * 9 + 6) * Mul(f))));
            gotCoin = Mathf.RoundToInt(foes.Sum(f => Mathf.RoundToInt((float)((f.lv * 10 + 10) * Mul(f)))) * (allies.Any(a => P(a.id, "thief")) ? 1.2f : 1f));
            Party.Coins += gotCoin;
            foreach (var a in allies)
            {
                var c = Party.Get(a.id); c.exp += Mathf.RoundToInt(gotExp * (P(a.id, "expup") ? 1.2f : 1f));
                var learned0 = Party.PasLearned(a.id);
                while (c.lv < 999 && c.exp >= Party.Need(c.lv))
                {
                    c.exp -= Party.Need(c.lv); var up = Party.LvUp(a.id);
                    ups.Add($"{a.name} Lv.{c.lv}！ HP+{up.hp} 攻撃+{up.atk} 防御+{up.def}");
                    if (up.cap > 0) ups.Add($"{a.name}のパッシブコスト上限が{up.cap}増えて{c.pcap}になった！");
                }
                foreach (var k in Party.PasLearned(a.id).Except(learned0)) ups.Add($"{a.name}はパッシブ「{Party.PasName(a.id, k)}」を覚えた！");
                // 装備品のパッシブの熟練度（ボス+20・強敵+10・ふつう+5。100で習得）
                var plist = Party.PasList(a.id);
                foreach (var k in Party.PasEq(a.id).Distinct())
                {
                    int i = plist.IndexOf(k);
                    if ((c.pm.TryGetValue(k, out var v) ? v : 0) >= 100 || (i >= 0 && c.lv >= Party.PasLvAt(a.id, i))) continue;
                    c.pm[k] = Mathf.Min(100, v + (isBoss ? 20 : kind == "strong" ? 10 : 5));
                    if (c.pm[k] >= 100) ups.Add($"{a.name}はパッシブ「{Party.PasName(a.id, k)}」をマスターした！（いつでも付け替えできる）");
                }
            }
            foreach (var id in Party.Joined)
            {
                var k0 = known0.TryGetValue(id, out var k) ? k : new List<string>();
                var c = Party.Get(id);
                foreach (var s in c.Def.skills) if (Party.Has(c, s) && !k0.Contains(s.id)) ups.Add($"{c.Def.name}は{(string.IsNullOrEmpty(s.baseId) ? "技" : "上位技")}「{s.nm}」を覚えた！");
            }
            phase = "win"; OnWin?.Invoke();
        }
        /// <summary>戦闘に勝ったとき（毎日ミッション「RPGで戦闘に勝つ」）</summary>
        public static System.Action OnWin;

        // ---- オート：技・回復・攻撃をかんたんに選ぶ ----
        public void AutoPick()
        {
            for (int i = 0; i < allies.Count; i++)
            {
                var a = allies[i]; if (!a.Alive || pick.ContainsKey(i)) continue;
                var L = Party.Skills(a.id).Where(s => s.ki <= a.ki).ToList();
                var low = allies.Where(x => x.Alive).OrderBy(x => (double)x.hp / x.max).First();
                var dead = allies.FindIndex(x => !x.Alive);
                SkillDef best = null; int at = -1;
                if (dead >= 0) best = L.FirstOrDefault(s => s.fx == "revive" || s.fx == "reviveall");
                if (best != null) at = dead;
                if (best == null && (double)low.hp / low.max < 0.45) { best = L.FirstOrDefault(s => s.fx == "heal" || s.fx == "healall"); at = allies.IndexOf(low); }
                if (best == null) best = L.Where(s => s.fx == "one" || s.fx == "all" || s.fx == "multi" || s.fx == "rand").OrderByDescending(s => s.ki).FirstOrDefault();
                if (best != null) Choose(i, "技", best, at);
                else if (a.ki < 50) Choose(i, "気");
                else Choose(i, "攻");
            }
        }
    }
}

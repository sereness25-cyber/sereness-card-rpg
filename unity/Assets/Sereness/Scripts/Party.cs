// 仲間の育ち具合（レベル・経験値・HP・気力・技の熟練度）と、持ち物
// ※セーブはまだ（⑥で作る）。いまは起動するたびに Lv1 から。
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Sereness
{
    public class CharState
    {
        public string id;
        public int lv = 1, exp, hp, ki;
        public int gHp, gAtk, gDef;          // レベルアップで実際に伸びた量（ランダム）
        public Dictionary<string, int> sm = new Dictionary<string, int>();   // 技を使った回数（上位技の条件）
        public string eqW, eqA, eqX;          // 身につけている装備（決まった装備の id か、ランダム装備の uid）
        public List<string> pslot;            // つけているパッシブ（null＝まだ一度も決めていない→覚えたものを自動でつける）
        public Dictionary<string, int> pm = new Dictionary<string, int>();   // 装備品のパッシブの熟練度（100で習得）
        public int pcap = 30;                 // パッシブのコスト上限
        public CharDef Def => Db.Chars[id];
    }

    public struct Stat { public int hp, atk, def, cap; }
    /// <summary>装備1つの中身（決まった装備もランダム装備も同じ形で見る）</summary>
    public class EqInfo { public string key, nm, s, rar, pas; public int atk, def, hp; public bool gear; }

    public static class Party
    {
        public static readonly Dictionary<string, CharState> Ch = new Dictionary<string, CharState>();
        public static List<string> Members = new List<string> { "eri", "ana", "p01" };
        public static List<string> Joined = new List<string> { "eri", "ana", "p01" };
        /// <summary>コイン（カードバトル・RPG 共通。PlayerPrefs に保存）</summary>
        public static int Coins
        {
            get => PlayerPrefs.GetInt("sereness.coins", 1000);
            set { PlayerPrefs.SetInt("sereness.coins", Mathf.Max(0, value)); PlayerPrefs.Save(); }
        }
        public static int Herb = 3, HHerb = 0, Esc = 1;   // やくそう・上やくそう・脱出の羽
        /// <summary>持っている決まった装備（id → 数）とランダム装備</summary>
        public static readonly Dictionary<string, int> Eq = new Dictionary<string, int> { { "tsword", 1 }, { "leather", 1 } };   // 最初の装備
        public static readonly Dictionary<string, Gear> Gear = new Dictionary<string, Gear>();
        public const int KiMax = 100, KiTurn = 10, KiCharge = 35, HerbHeal = 40;

        public static CharState Get(string id)
        {
            if (!Ch.TryGetValue(id, out var c))
            {
                c = new CharState { id = id };
                Ch[id] = c;
                c.hp = StatOf(id).hp;
            }
            return c;
        }

        public static Stat StatOf(string id)
        {
            var d = Db.Chars[id];
            var c = Ch.TryGetValue(id, out var x) ? x : null;
            int eh = 0, ea = 0, ed = 0;
            if (c != null) foreach (var k in new[] { c.eqW, c.eqA, c.eqX }) { var e = Eqi(k); if (e == null) continue; eh += e.hp; ea += e.atk; ed += e.def; }
            float M(string k) => c != null && Pas(id, k) ? 1.1f : 1f;
            return new Stat
            {
                hp = Mathf.RoundToInt((d.baseHp + (c?.gHp ?? 0) + eh) * M("hpup")),
                atk = Mathf.RoundToInt((d.baseAtk + (c?.gAtk ?? 0) + ea) * M("atkup")),
                def = Mathf.RoundToInt((d.baseDef + (c?.gDef ?? 0) + ed) * M("defup")),
            };
        }

        public const int PartyMax = 3;

        // ---- 装備 ----
        public static EqInfo Eqi(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;
            if (Gear.TryGetValue(key, out var g)) return new EqInfo { key = key, nm = g.Nm, s = g.s, rar = g.rar, pas = g.pas, atk = g.atk, def = g.def, hp = g.hp, gear = true };
            var o = J.G(Db.Get("equipment"), key); if (o == null) return null;
            return new EqInfo { key = key, nm = J.S(o, "nm", key), s = J.S(o, "s", "w"), pas = J.S(o, "pas", null), atk = J.I(o, "atk", 0), def = J.I(o, "def", 0), hp = J.I(o, "hp", 0) };
        }
        /// <summary>持っている数（ランダム装備は1）</summary>
        public static int Owned(string key) => Gear.ContainsKey(key) ? 1 : Eq.TryGetValue(key, out var n) ? n : 0;
        /// <summary>ほかの仲間が何個身につけているか</summary>
        public static int UsedBy(string key, string except = null) => Ch.Values.Count(c => c.id != except && (c.eqW == key || c.eqA == key || c.eqX == key));
        public static bool InUse(string key) => UsedBy(key) > 0;
        /// <summary>その部位につけられる装備（持っていて、ほかの仲間が使い切っていないもの）。強い順</summary>
        public static List<EqInfo> EqChoices(string id, string slot)
        {
            var c = Get(id); var cur = slot == "w" ? c.eqW : slot == "a" ? c.eqA : c.eqX;
            return Eq.Keys.Concat(Gear.Keys).Distinct().Select(Eqi).Where(e => e != null && e.s == slot && (Owned(e.key) - UsedBy(e.key, id) > 0 || e.key == cur))
                .OrderByDescending(e => e.atk + e.def + e.hp / 3f).ToList();
        }
        public static void Equip(string id, string slot, string key)
        {
            var c = Get(id);
            if (slot == "w") c.eqW = key; else if (slot == "a") c.eqA = key; else c.eqX = key;
            PasFix(id); c.hp = Mathf.Min(c.hp, StatOf(id).hp);
        }

        // ---- パッシブ ----
        public static List<string> PasList(string id) => J.L(J.G(J.G(Db.Get("passives"), "byChar"), id)).Select(J.Str).ToList();
        public static int PasLvAt(string id, int i)
        {
            var L = J.L(J.G(J.G(Db.Get("passives"), "levelsByChar"), id)); if (L.Count == 0) L = J.L(J.G(Db.Get("passives"), "levels"));
            return i < L.Count ? (int)(double)L[i] : 999;
        }
        public static int PasCost(string k) => J.I(J.G(Db.Get("passives"), "cost"), k, 1);
        public static string PasName(string id, string k) { var n = J.S(J.G(J.G(Db.Get("passives"), "names"), id), k, null); return n ?? J.Str(J.L(J.G(Db.PassiveDef, k)).FirstOrDefault()) ?? k; }
        public static string PasDesc(string k) { var L = J.L(J.G(Db.PassiveDef, k)); return L.Count > 1 ? J.Str(L[1]) : ""; }
        public static List<string> PasEq(string id) { var c = Get(id); return new[] { c.eqW, c.eqA, c.eqX }.Select(Eqi).Where(e => e?.pas != null).Select(e => e.pas).ToList(); }
        public static List<string> PasLearned(string id)
        {
            var c = Get(id); var L = PasList(id).Where((k, i) => c.lv >= PasLvAt(id, i)).ToList();
            foreach (var kv in c.pm) if (kv.Value >= 100 && !L.Contains(kv.Key)) L.Add(kv.Key);
            return L;
        }
        public static int PasUsed(string id) => (Get(id).pslot ?? new List<string>()).Sum(PasCost);
        /// <summary>覚えていないものを外し、上限をこえたら外す。最初の1回は覚えたものを上限までつける</summary>
        public static void PasFix(string id)
        {
            var c = Get(id); var L = PasLearned(id); bool fresh = c.pslot == null;
            c.pslot = (c.pslot ?? new List<string>()).Where(L.Contains).ToList();
            while (PasUsed(id) > c.pcap && c.pslot.Count > 0) c.pslot.RemoveAt(c.pslot.Count - 1);
            if (fresh) foreach (var k in L) if (!c.pslot.Contains(k) && PasUsed(id) + PasCost(k) <= c.pcap) c.pslot.Add(k);
        }
        /// <summary>そのパッシブが効いているか（つけている、または装備品に付いている）</summary>
        public static bool Pas(string id, string k)
        {
            if (id == null || !Ch.TryGetValue(id, out var c)) return false;
            if (c.pslot == null) PasFix(id);
            if (c.pslot.Contains(k)) return true;
            foreach (var key in new[] { c.eqW, c.eqA, c.eqX }) { if (key == null) continue; var e = Eqi(key); if (e?.pas == k) return true; }
            return false;
        }

        public static int Need(int lv) => 20 + lv * lv * 10;

        /// <summary>1レベル上がる。ステータスはランダムに伸び、得意なステータスはよく伸びる</summary>
        public static Stat LvUp(string id)
        {
            var c = Get(id); var d = c.Def;
            int Grow(int g, string k)
            {
                float v = g * (0.3f + Random.value * 1.2f);
                if (d.apt == k) { v *= 1.35f; if (Random.value < 0.2f) v *= 2; }
                return Mathf.Max(0, Mathf.RoundToInt(v));
            }
            var up = new Stat { hp = Grow(d.growHp, "hp"), atk = Grow(d.growAtk, "atk"), def = Grow(d.growDef, "def") };
            c.gHp += up.hp; c.gAtk += up.atk; c.gDef += up.def;
            c.lv++;
            if (Random.value < 0.1f) { up.cap = 1 + Random.Range(0, 10); c.pcap += up.cap; }   // コスト上限はたまに増える（10%で+1〜10）
            c.hp += up.hp;
            return up;
        }

        /// <summary>その技を覚えているか（上位技は、もとの技を need 回使う＋Lv）</summary>
        public static bool Has(CharState c, SkillDef s)
        {
            if (!string.IsNullOrEmpty(s.baseId))
                return (c.sm.TryGetValue(s.baseId, out var n) ? n : 0) >= s.need && c.lv >= s.lv;
            return c.lv >= s.lv;
        }

        /// <summary>いま使える技（上位技を覚えたら、もとの技と入れかわる）</summary>
        public static List<SkillDef> Skills(string id)
        {
            var c = Get(id);
            var known = c.Def.skills.FindAll(s => Has(c, s));
            return known.FindAll(s => !known.Exists(u => u.baseId == s.id));
        }

        public static void HealAll()
        {
            foreach (var id in Joined) { var c = Get(id); c.hp = StatOf(id).hp; }
        }
    }
}

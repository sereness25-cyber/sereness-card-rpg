// RPG のセーブ（仲間・レベル・装備・パッシブ・持ち物・パーティ・ダンジョンの途中）。PlayerPrefs "sereness.rpg" に JSON で入れる
// コインは前から PlayerPrefs "sereness.coins"、ダンジョンのクリア記録は "sereness.dg.<id>"、見た会話は "sereness.talk"
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Sereness
{
    public static class Save
    {
        const string Key = "sereness.rpg";
        static string last;
        public static bool Loaded;

        static object D(Dictionary<string, int> d) => d.ToDictionary(kv => kv.Key, kv => (object)kv.Value);

        public static string ToJson(Dungeon dg)
        {
            var ch = new Dictionary<string, object>();
            foreach (var c in Party.Ch.Values)
                ch[c.id] = new Dictionary<string, object>
                {
                    { "lv", c.lv }, { "exp", c.exp }, { "hp", c.hp }, { "ki", c.ki }, { "gHp", c.gHp }, { "gAtk", c.gAtk }, { "gDef", c.gDef },
                    { "sm", D(c.sm) }, { "eqW", c.eqW }, { "eqA", c.eqA }, { "eqX", c.eqX }, { "pslot", c.pslot?.Cast<object>().ToList() }, { "pm", D(c.pm) }, { "pcap", c.pcap },
                };
            var gear = Party.Gear.Values.ToDictionary(g => g.uid, g => (object)new Dictionary<string, object>
                { { "nm", g.nm }, { "s", g.s }, { "rar", g.rar }, { "pas", g.pas }, { "ilv", g.ilv }, { "atk", g.atk }, { "def", g.def }, { "hp", g.hp }, { "pl", g.pl }, { "ba", g.ba }, { "bd", g.bd }, { "bh", g.bh } });
            var o = new Dictionary<string, object>
            {
                { "v", 1 }, { "ch", ch }, { "members", Party.Members.Cast<object>().ToList() }, { "joined", Party.Joined.Cast<object>().ToList() },
                { "herb", Party.Herb }, { "hherb", Party.HHerb }, { "esc", Party.Esc }, { "eq", D(Party.Eq) }, { "gear", gear },
            };
            if (dg != null)
                o["dg"] = new Dictionary<string, object>
                {
                    { "area", dg.area }, { "diff", dg.diff }, { "n", dg.n }, { "boss", dg.boss }, { "f", dg.f }, { "room", dg.room }, { "hidden", dg.hidden }, { "hiddenDone", dg.hiddenDone },
                    { "liz", dg.liz }, { "lum", dg.lum }, { "lizTemp", dg.lizTemp }, { "lumTemp", dg.lumTemp }, { "lizF", dg.lizF }, { "lizR", dg.lizR }, { "lumF", dg.lumF }, { "lizSwap", dg.lizSwap }, { "lumSwap", dg.lumSwap },
                };
            return JsonW.Write(o);
        }

        /// <summary>変わっていたら書きこむ</summary>
        public static bool Wiped;   // オプションで「セーブデータを全部消す」をしたあと（もう書かない）
        public static void Write(Dungeon dg)
        {
            if (!Loaded) return;   // 読みこむ前に書いて、前のセーブを消さないように
            if (Wiped) return;   // セーブデータを全部消したあとは書かない
            var s = ToJson(dg); if (s == last) return;
            last = s; PlayerPrefs.SetString(Key, s); PlayerPrefs.Save();
        }

        static Dictionary<string, int> DI(object v) { var d = new Dictionary<string, int>(); var o = J.O(v); if (o != null) foreach (var kv in o) d[kv.Key] = (int)System.Math.Round(kv.Value is double x ? x : 0); return d; }
        static string SN(object v, string k) => J.G(v, k) as string;

        /// <summary>起動したとき1回。ダンジョンの途中なら、それを返す</summary>
        public static Dungeon Read()
        {
            Inf.Apply(true);   // 無限の回廊の途中なら、その層の敵にしておく
            Loaded = true;
            var s = PlayerPrefs.GetString(Key, ""); if (s == "") return null;
            object o; try { o = Json.Parse(s); } catch { Debug.LogWarning("RPGのセーブが読めませんでした"); return null; }
            if (J.O(o) == null) return null;
            last = s;
            Party.Gear.Clear();
            foreach (var kv in J.O(J.G(o, "gear")) ?? new Dictionary<string, object>())
                Party.Gear[kv.Key] = new Gear { uid = kv.Key, nm = J.S(kv.Value, "nm"), s = J.S(kv.Value, "s", "w"), rar = J.S(kv.Value, "rar", "N"), pas = SN(kv.Value, "pas"), ilv = J.I(kv.Value, "ilv"), atk = J.I(kv.Value, "atk"), def = J.I(kv.Value, "def"), hp = J.I(kv.Value, "hp"), pl = J.I(kv.Value, "pl"), ba = J.I(kv.Value, "ba"), bd = J.I(kv.Value, "bd"), bh = J.I(kv.Value, "bh") };
            Party.Eq.Clear(); foreach (var kv in DI(J.G(o, "eq"))) Party.Eq[kv.Key] = kv.Value;
            Party.Herb = J.I(o, "herb", 3); Party.HHerb = J.I(o, "hherb"); Party.Esc = J.I(o, "esc");
            var ids = Db.Chars.Keys.ToList();
            var jn = J.L(J.G(o, "joined")).Select(J.Str).Where(ids.Contains).ToList(); if (jn.Count > 0) Party.Joined = jn;
            Party.Ch.Clear();
            foreach (var kv in J.O(J.G(o, "ch")) ?? new Dictionary<string, object>())
            {
                if (!ids.Contains(kv.Key)) continue; var v = kv.Value;
                var c = new CharState
                {
                    id = kv.Key, lv = Mathf.Max(1, J.I(v, "lv", 1)), exp = J.I(v, "exp"), hp = J.I(v, "hp"), ki = J.I(v, "ki"), gHp = J.I(v, "gHp"), gAtk = J.I(v, "gAtk"), gDef = J.I(v, "gDef"),
                    sm = DI(J.G(v, "sm")), eqW = SN(v, "eqW"), eqA = SN(v, "eqA"), eqX = SN(v, "eqX"), pm = DI(J.G(v, "pm")), pcap = J.I(v, "pcap", 30),
                    pslot = J.G(v, "pslot") is List<object> pl ? pl.Select(J.Str).ToList() : null,
                };
                Party.Ch[c.id] = c;
            }
            // 持っていない装備を身につけていたら外す
            foreach (var c in Party.Ch.Values) { if (Party.Eqi(c.eqW) == null) c.eqW = null; if (Party.Eqi(c.eqA) == null) c.eqA = null; if (Party.Eqi(c.eqX) == null) c.eqX = null; }
            foreach (var id in Party.Ch.Keys.ToList()) { Party.PasFix(id); var c = Party.Ch[id]; c.hp = Mathf.Clamp(c.hp, 1, Party.StatOf(id).hp); }
            Dungeon dg = null; var dv = J.G(o, "dg");
            if (dv != null && J.I(dv, "area") < Db.Areas.Count)
                dg = new Dungeon
                {
                    area = J.I(dv, "area"), diff = Mathf.Clamp(J.I(dv, "diff"), 0, 2), n = Mathf.Max(1, J.I(dv, "n", 1)), boss = J.I(dv, "boss"), f = J.I(dv, "f"), room = J.I(dv, "room"),
                    hidden = J.B(dv, "hidden"), hiddenDone = J.B(dv, "hiddenDone"), liz = J.B(dv, "liz"), lum = J.B(dv, "lum"), lizTemp = J.B(dv, "lizTemp"), lumTemp = J.B(dv, "lumTemp"),
                    lizF = J.I(dv, "lizF"), lizR = J.I(dv, "lizR"), lumF = J.I(dv, "lumF"), lizSwap = SN(dv, "lizSwap"), lumSwap = SN(dv, "lumSwap"),
                };
            var mem = J.L(J.G(o, "members")).Select(J.Str).Where(id => Party.Joined.Contains(id) || dg != null && (id == "liz" && dg.lizTemp || id == "lum" && dg.lumTemp)).Distinct().Take(Party.PartyMax).ToList();
            if (mem.Count > 0) Party.Members = mem;
            return dg;
        }

        /// <summary>RPG のデータを消して最初から（コイン・カードは残す）</summary>
        public static void Reset()
        {
            PlayerPrefs.SetString(Key, ""); PlayerPrefs.SetString("sereness.talk", ""); Inf.Reset();
            foreach (var a in Db.Areas) PlayerPrefs.SetString("sereness.dg." + J.I(a, "id"), "");
            PlayerPrefs.Save();
            Party.Ch.Clear(); Party.Gear.Clear(); Party.Eq.Clear(); Party.Eq["tsword"] = 1; Party.Eq["leather"] = 1;
            Party.Herb = 3; Party.HHerb = 0; Party.Esc = 1;
            Party.Members = new List<string> { "eri", "ana", "p01" }; Party.Joined = new List<string> { "eri", "ana", "p01" };
            last = null; Talk.ResetSeen();
        }
    }
}

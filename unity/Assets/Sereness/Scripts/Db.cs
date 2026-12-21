// ゲームのデータ（Resources/Sereness/data/*.json）を読みこむ
// data/ はブラウザ版から tools/export-data.js で書き出したもの。ブラウザ版と同じ中身。
using System.Collections.Generic;
using UnityEngine;

namespace Sereness
{
    public class SkillDef
    {
        public string id, nm, kind, fx, d, baseId, st;
        public int ki, lv, need, hits, turns;
        public double mul, pct, chase, stun, rate, regen, ki2, g;
        public bool cure, big, self, pierce, slow, atk, def;

        public static SkillDef From(object o) => new SkillDef
        {
            id = J.S(o, "id"), nm = J.S(o, "nm"), kind = J.S(o, "kind"), fx = J.S(o, "fx"), d = J.S(o, "d"),
            baseId = J.S(o, "base", J.S(o, "req")), st = J.S(o, "st"),
            ki = J.I(o, "ki"), lv = J.I(o, "lv", 1), need = J.I(o, "need"), hits = J.I(o, "hits"), turns = J.I(o, "turns"),
            mul = J.D(o, "mul", 1), pct = J.D(o, "pct"), chase = J.D(o, "chase"), stun = J.D(o, "stun"), rate = J.D(o, "rate"),
            regen = J.D(o, "regen"), ki2 = J.D(o, "ki2"), g = J.D(o, "g", 1),
            cure = J.B(o, "cure"), big = J.B(o, "big"), self = J.B(o, "self"), pierce = J.B(o, "pierce"), slow = J.B(o, "slow"),
            atk = J.B(o, "atk"), def = J.B(o, "def"),
        };
    }

    public class CharDef
    {
        public string id, name, fav, apt;
        public int baseHp, baseAtk, baseDef, growHp, growAtk, growDef, spd;
        public double eva;
        public List<string> titles = new List<string>();
        public List<SkillDef> skills = new List<SkillDef>();
        public List<string> passives = new List<string>();
        public List<int> passiveLv = new List<int>();
        // 表情 → 画像（Resources 内の場所）
        public Dictionary<string, string> full = new Dictionary<string, string>(), bust = new Dictionary<string, string>();
        public Dictionary<string, string> alias = new Dictionary<string, string>();
        public string defFace = "smile";

        /// <summary>表情の名前から、使える表情の名前に直す（ない表情は似た表情か、ふだんの表情）</summary>
        public string Face(string ex)
        {
            if (string.IsNullOrEmpty(ex)) ex = defFace;
            if (full.ContainsKey(ex)) return ex;
            if (alias.TryGetValue(ex, out var a) && full.ContainsKey(a)) return a;
            return defFace;
        }
        public string FullImg(string ex = null) => full.TryGetValue(Face(ex), out var p) ? p : null;
        public string BustImg(string ex = null)
        {
            var f = Face(ex);
            return bust.TryGetValue(f, out var p) ? p : bust.TryGetValue(defFace, out p) ? p : FullImg(ex);
        }
    }

    public static class Db
    {
        public static bool Loaded;
        public static readonly Dictionary<string, object> Raw = new Dictionary<string, object>();
        public static readonly Dictionary<string, CharDef> Chars = new Dictionary<string, CharDef>();
        public static readonly List<string> CharOrder = new List<string> { "eri", "ana", "p01", "liz", "lum", "stella" };
        public static List<object> Areas => J.L(Get("areas"));
        public static Dictionary<string, object> Cards => J.O(Get("cards"));
        public static Dictionary<string, object> PassiveDef => J.O(J.G(Get("passives"), "def"));

        public static object Get(string name) => Raw.TryGetValue(name, out var v) ? v : null;

        public static void Load()
        {
            if (Loaded) return;
            foreach (var t in Resources.LoadAll<TextAsset>("Sereness/data"))
                Raw[t.name] = Json.Parse(t.text);

            var chars = J.O(Get("rpg_characters"));
            var skills = J.O(Get("rpg_skills"));
            var imgs = J.O(Get("character_images"));
            var apt = J.O(Get("aptitude"));
            var pas = Get("passives");
            var pasBy = J.O(J.G(pas, "byChar"));
            var pasLv = J.L(J.G(pas, "levels"));
            var pasLvBy = J.O(J.G(pas, "levelsByChar"));
            if (chars != null)
            {
                foreach (var kv in chars)
                {
                    var o = kv.Value;
                    var c = new CharDef
                    {
                        id = kv.Key, name = J.S(o, "name"), fav = J.S(o, "fav"),
                        baseHp = J.I(J.G(o, "base"), "hp"), baseAtk = J.I(J.G(o, "base"), "atk"), baseDef = J.I(J.G(o, "base"), "def"),
                        growHp = J.I(J.G(o, "grow"), "hp"), growAtk = J.I(J.G(o, "grow"), "atk"), growDef = J.I(J.G(o, "grow"), "def"),
                        spd = J.I(o, "spd"), eva = J.D(o, "eva"),
                        apt = apt != null && apt.TryGetValue(kv.Key, out var ap) ? J.Str(ap) : "",
                    };
                    foreach (var t in J.L(J.G(o, "titles"))) c.titles.Add(J.Str(t));
                    if (skills != null && skills.TryGetValue(kv.Key, out var sl))
                        foreach (var s in J.L(sl)) c.skills.Add(SkillDef.From(s));
                    if (pasBy != null && pasBy.TryGetValue(kv.Key, out var pl))
                        foreach (var p in J.L(pl)) c.passives.Add(J.Str(p));
                    var lvList = pasLvBy != null && pasLvBy.TryGetValue(kv.Key, out var lb) ? J.L(lb) : pasLv;
                    foreach (var l in lvList) c.passiveLv.Add((int)(double)l);
                    var X = imgs != null && imgs.TryGetValue(kv.Key, out var xo) ? xo : null;
                    if (X != null)
                    {
                        foreach (var f in J.O(J.G(X, "full")) ?? new Dictionary<string, object>()) c.full[f.Key] = J.Str(f.Value);
                        foreach (var f in J.O(J.G(X, "bust")) ?? new Dictionary<string, object>()) c.bust[f.Key] = J.Str(f.Value);
                        foreach (var f in J.O(J.G(X, "alias")) ?? new Dictionary<string, object>()) c.alias[f.Key] = J.Str(f.Value);
                        c.defFace = J.S(X, "def", "smile");
                    }
                    Chars[kv.Key] = c;
                }
            }
            Loaded = true;
        }

        public static string PassiveName(string charId, string key)
        {
            var nm = J.G(J.G(J.G(Get("passives"), "names"), charId), key);
            if (nm is string s) return s;
            return J.Str(J.L(J.G(PassiveDef, key)).Count > 0 ? J.L(J.G(PassiveDef, key))[0] : key);
        }
    }
}

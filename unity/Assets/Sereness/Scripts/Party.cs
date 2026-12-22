// 仲間の育ち具合（レベル・経験値・HP・気力・技の熟練度）と、持ち物
// ※セーブはまだ（⑥で作る）。いまは起動するたびに Lv1 から。
using System.Collections.Generic;
using UnityEngine;

namespace Sereness
{
    public class CharState
    {
        public string id;
        public int lv = 1, exp, hp, ki;
        public int gHp, gAtk, gDef;          // レベルアップで実際に伸びた量（ランダム）
        public Dictionary<string, int> sm = new Dictionary<string, int>();   // 技を使った回数（上位技の条件）
        public CharDef Def => Db.Chars[id];
    }

    public struct Stat { public int hp, atk, def; }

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
        public static int Herb = 3, HHerb = 0, Esc = 0;   // やくそう・上やくそう・脱出の羽
        /// <summary>持っている決まった装備（id → 数）とランダム装備</summary>
        public static readonly Dictionary<string, int> Eq = new Dictionary<string, int>();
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
            return new Stat
            {
                hp = d.baseHp + (c?.gHp ?? 0),
                atk = d.baseAtk + (c?.gAtk ?? 0),
                def = d.baseDef + (c?.gDef ?? 0),
            };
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

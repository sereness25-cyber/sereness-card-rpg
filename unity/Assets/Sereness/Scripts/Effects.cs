// カードごとの効果（これから少しずつ足していく場所）
// ブラウザ版では、カードの効果は1枚ずつプログラムで書かれている（234種類）。
// Has(id) が true のカードは、ここで効果を動かす。まだのカードは、能力値（ATK・HP・装備の＋値）だけで戦う。
using System.Collections.Generic;

namespace Sereness.Tcg
{
    public static class Effects
    {
        static readonly HashSet<string> Done = new HashSet<string>();

        public static bool Has(string id) => Done.Contains(id);
        public static bool NeedsTarget(string id) => false;
        public static string WhyNot(Game g, int pi, Card c) => null;

        public static int AtkAura(Game g, int pi, Unit x) => 0;
        public static int HpAura(Game g, int pi, Unit x) => 0;

        public static void Summoned(Game g, int pi, Unit x) { }
        public static void Use(Game g, int pi, Card c, Unit target, Unit enemyTarget) { }
        public static void TurnStart(Game g, int pi) { }
        public static void TurnEnd(Game g, int pi) { }
    }
}

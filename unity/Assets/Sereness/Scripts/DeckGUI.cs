// デッキ編集（デッキ一覧 → 編集画面）。デッキは PlayerPrefs に保存（Windows・iOS どちらでも使える）
using System.Collections.Generic;
using System.Linq;
using Sereness.Tcg;
using UnityEngine;

namespace Sereness
{
    public class DeckData
    {
        public string name = "新しいデッキ";
        public Dictionary<string, int> cards = new Dictionary<string, int>();
        public Dictionary<string, int> evo = new Dictionary<string, int>();
        public int Size => cards.Values.Sum();
        public int EvoSize => evo.Values.Sum();
        public List<string> List() => cards.SelectMany(kv => Enumerable.Repeat(kv.Key, kv.Value)).ToList();
        public List<string> EvoList() => evo.SelectMany(kv => Enumerable.Repeat(kv.Key, kv.Value)).ToList();
        public string Key => string.Join(",", cards.OrderBy(k => k.Key).Select(k => k.Key + k.Value)) + "|" + string.Join(",", evo.OrderBy(k => k.Key).Select(k => k.Key + k.Value)) + "|" + name;
        public DeckData Copy() => new DeckData { name = name, cards = new Dictionary<string, int>(cards), evo = new Dictionary<string, int>(evo) };

        /// <summary>デッキの問題点（空ならこのデッキで遊べる）</summary>
        public List<string> Problems()
        {
            var o = new List<string>();
            if (Size != Rule.Deck) o.Add($"デッキは{Rule.Deck}枚ちょうどにしてください（いま{Size}枚）");
            foreach (var g in cards.Where(kv => kv.Value > 0).GroupBy(kv => CardDef.Of(kv.Key)?.name ?? kv.Key))
                if (g.Sum(kv => kv.Value) > Rule.CopyMax) o.Add($"「{g.Key}」は{Rule.CopyMax}枚までです");
            if (EvoSize > Rule.EvoMax) o.Add($"進化デッキは{Rule.EvoMax}枚までです");
            foreach (var kv in cards) { var d = CardDef.Of(kv.Key); if (d != null && !d.Ready) o.Add($"「{d.name}」はまだ使えません"); }
            foreach (var kv in cards.Concat(evo)) { var d = CardDef.Of(kv.Key); if (d != null && kv.Value > Collection.Owned(kv.Key)) o.Add($"「{d.name}」の所持枚数が足りません（所持{Collection.Owned(kv.Key)}枚）"); }
            return o;
        }
    }

    /// <summary>デッキの保存（1行1デッキ：名前 TAB カード TAB 進化。カードは「S001*3,S002*1」）</summary>
    public static class DeckStore
    {
        const string Key = "sereness.decks", ActiveKey = "sereness.activeDeck";
        static List<DeckData> decks;
        public static List<DeckData> Decks { get { if (decks == null) Load(); return decks; } }
        public static int Active
        {
            get { int i = PlayerPrefs.GetInt(ActiveKey, 0); return Decks.Count == 0 ? -1 : Mathf.Clamp(i, 0, Decks.Count - 1); }
            set { PlayerPrefs.SetInt(ActiveKey, value); PlayerPrefs.Save(); }
        }
        static Dictionary<string, int> Parse(string s)
        {
            var d = new Dictionary<string, int>();
            foreach (var t in (s ?? "").Split(',').Where(x => x.Length > 0))
            {
                var a = t.Split('*'); int n = a.Length > 1 && int.TryParse(a[1], out var v) ? v : 1;
                if (CardDef.Of(a[0]) != null) d[a[0]] = n;
            }
            return d;
        }
        static string Join(Dictionary<string, int> d) => string.Join(",", d.Where(kv => kv.Value > 0).Select(kv => kv.Key + "*" + kv.Value));
        public static void Load()
        {
            decks = new List<DeckData>();
            foreach (var line in PlayerPrefs.GetString(Key, "").Split('\n').Where(x => x.Length > 0))
            {
                var a = line.Split('\t');
                decks.Add(new DeckData { name = a[0], cards = Parse(a.Length > 1 ? a[1] : ""), evo = Parse(a.Length > 2 ? a[2] : "") });
            }
        }
        public static void Save()
        {
            PlayerPrefs.SetString(Key, string.Join("\n", Decks.Select(d => d.name.Replace("\t", " ").Replace("\n", " ") + "\t" + Join(d.cards) + "\t" + Join(d.evo))));
            PlayerPrefs.Save();
        }
        /// <summary>遊べるデッキ（問題のないもの）</summary>
        public static List<DeckData> Playable => Decks.Where(d => d.Problems().Count == 0).ToList();
    }

}

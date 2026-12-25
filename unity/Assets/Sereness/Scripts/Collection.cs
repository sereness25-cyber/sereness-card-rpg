// 持っているカードと、未開封のパック（PlayerPrefs に保存）。パックの中身はブラウザ版と同じ決め方
using System.Collections.Generic;
using System.Linq;
using Sereness.Tcg;
using UnityEngine;

namespace Sereness
{
    public class PackInfo
    {
        public string id, name, sub, img; public int series, price = 500, count = 5;
        public static readonly Dictionary<string, int> Rates = new Dictionary<string, int> { { "N", 50 }, { "R", 30 }, { "SR", 13 }, { "SSR", 6 }, { "UR", 1 } };
        public List<CardDef> Pool => CardDef.All.Values.Where(d => d.pack == id).ToList();
        /// <summary>収録カードが1枚もないパックは売らない（パック収録の編集で全部外した時）</summary>
        public bool Enabled => CardDef.All.Values.Any(d => d.pack == id);
        /// <summary>収録のないレア度を除いて、残りで100%になるように配り直した確率</summary>
        public Dictionary<string, float> EffRates()
        {
            var pool = Pool; var has = Collection.Rarities.Where(r => pool.Any(c => c.rarity == r)).ToList();
            float sum = has.Sum(r => Rates[r]);
            return Collection.Rarities.ToDictionary(r => r, r => has.Contains(r) ? Rates[r] / sum * 100f : 0f);
        }
        public string DrawOne()
        {
            var er = EffRates(); float v = Random.value * 100f, acc = 0; string rar = "UR";
            foreach (var r in Collection.Rarities) { acc += er[r]; if (v < acc) { rar = r; break; } }
            var c = Pool.Where(d => d.rarity == rar).ToList();
            if (c.Count == 0) c = Pool;
            return c[Random.Range(0, c.Count)].id;
        }
        public List<string> Draw() => Enumerable.Range(0, count).Select(_ => DrawOne()).ToList();
    }

    public class OwnedPack { public string pack; public List<string> ids; public bool gift; }

    public static class Collection
    {
        public static readonly string[] Rarities = { "N", "R", "SR", "SSR", "UR" };
        public static readonly PackInfo[] Packs =
        {
            new PackInfo { id = "pack003", series = 3, name = "時を喰らう時計塔", img = "st/pack3" },
            new PackInfo { id = "pack002", series = 2, name = "童話大戦", sub = "絵本の扉", img = "st/pack2" },
            new PackInfo { id = "pack001", series = 1, name = "運命のファーストオーダー", img = "st/pack1" },
        };
        public static PackInfo Pack(string id) => Packs.FirstOrDefault(p => p.id == id) ?? Packs[Packs.Length - 1];

        const string KOwned = "sereness.owned", KPacks = "sereness.packs", KInit = "sereness.collInit";
        static Dictionary<string, int> owned;
        static List<OwnedPack> packs;

        static void Load()
        {
            if (owned != null) return;
            owned = new Dictionary<string, int>();
            foreach (var t in PlayerPrefs.GetString(KOwned, "").Split(',').Where(x => x.Length > 0))
            {
                var a = t.Split('*'); if (CardDef.Of(a[0]) != null && a.Length > 1 && int.TryParse(a[1], out var n)) owned[a[0]] = n;
            }
            packs = new List<OwnedPack>();
            foreach (var line in PlayerPrefs.GetString(KPacks, "").Split('\n').Where(x => x.Length > 0))
            {
                var a = line.Split(':'); if (a.Length < 2) continue;
                var ids = a[1].Split(',').Where(id => CardDef.Of(id) != null).ToList();
                if (ids.Count > 0) packs.Add(new OwnedPack { pack = a[0], ids = ids, gift = a.Length > 2 });
            }
        }
        static void Save()
        {
            PlayerPrefs.SetString(KOwned, string.Join(",", owned.Where(kv => kv.Value > 0).Select(kv => kv.Key + "*" + kv.Value)));
            PlayerPrefs.SetString(KPacks, string.Join("\n", packs.Select(p => p.pack + ":" + string.Join(",", p.ids) + (p.gift ? ":g" : ""))));
            PlayerPrefs.Save();
        }

        public static int Owned(string id) { Load(); return owned.TryGetValue(id, out var n) ? n : 0; }
        public static int Kinds { get { Load(); return owned.Count(kv => kv.Value > 0); } }
        public static List<OwnedPack> Unopened { get { Load(); return packs; } }

        /// <summary>はじめての時：デッキが組める10パック（同じ名前は3枚まで・進化カードなし）をプレゼント</summary>
        public static bool Init()
        {
            Load();
            if (PlayerPrefs.GetInt(KInit, 0) == 1) return false;
            var cnt = new Dictionary<string, int>();
            var pool = Packs.Where(p => p.id != "pack003").ToArray();
            for (int i = 0; i < 10; i++)
            {
                var pk = pool[i % pool.Length]; var ids = new List<string>();
                for (int k = 0; k < pk.count; k++)
                {
                    string id = null;
                    for (int t = 0; t < 60; t++)
                    {
                        var c = pk.DrawOne(); var d = CardDef.Of(c);
                        if (d.type == "evolution" || (cnt.TryGetValue(d.name, out var n) ? n : 0) >= Rule.CopyMax || !(d.Ready)) continue;
                        id = c; break;
                    }
                    if (id == null) continue;
                    var nm = CardDef.Of(id).name; cnt[nm] = (cnt.TryGetValue(nm, out var m) ? m : 0) + 1; ids.Add(id);
                }
                packs.Add(new OwnedPack { pack = pk.id, ids = ids, gift = true });
            }
            PlayerPrefs.SetInt(KInit, 1); Save();
            return true;
        }

        /// <summary>デバッグ：全カードを n 枚ずつ足す。戻り値は種類の数</summary>
        public static int AddAll(int n)
        {
            Load(); int k = 0;
            foreach (var d in CardDef.All.Values) { owned[d.id] = Owned(d.id) + n; k++; }
            Save(); return k;
        }

        /// <summary>パックを買う（コインが足りなければ null）</summary>
        public static OwnedPack Buy(PackInfo pk)
        {
            Load();
            if (Party.Coins < pk.price || !pk.Enabled) return null;
            var p = new OwnedPack { pack = pk.id, ids = pk.Draw() };
            Party.Coins -= pk.price; packs.Add(p); Save();
            return p;
        }

        /// <summary>チケット＝未開封パックをもらう（min＝このレア度以上を1枚保証。null なら普通）</summary>
        public static OwnedPack Ticket(string min = null)
        {
            Load();
            var en = Packs.Where(x => x.Enabled).ToArray(); if (en.Length == 0) return null;
            var pk = en[Random.Range(0, en.Length)]; var ids = pk.Draw();
            int need = min == null ? -1 : System.Array.IndexOf(Rarities, min);
            if (need >= 0 && !ids.Any(id => System.Array.IndexOf(Rarities, CardDef.Of(id).rarity) >= need))
            {
                var ok = pk.Pool.Where(c => System.Array.IndexOf(Rarities, c.rarity) >= need).ToList();
                if (ok.Count > 0) ids[ids.Count - 1] = ok[Random.Range(0, ok.Count)].id;
            }
            var p = new OwnedPack { pack = pk.id, ids = ids, gift = true }; packs.Add(p); Save();
            return p;
        }
        public const int UrPackGems = 2000;
        /// <summary>UR確定パック（ジェム2000）：最後の1枚が、そのパックのURから確定</summary>
        public static OwnedPack BuyUr(PackInfo pk)
        {
            Load();
            var urs = pk.Pool.Where(c => c.rarity == "UR").ToList();
            if (urs.Count == 0 || Profile.Gems < UrPackGems) return null;
            var ids = Enumerable.Range(0, pk.count - 1).Select(_ => pk.DrawOne()).ToList(); ids.Add(urs[Random.Range(0, urs.Count)].id);
            Profile.AddGems(-UrPackGems, $"UR確定パック（{pk.name}）");
            var p = new OwnedPack { pack = pk.id, ids = ids }; packs.Add(p); Save();
            return p;
        }

        /// <summary>パックを開ける。カードがコレクションに入る。戻り値：それぞれが初めて手に入ったか</summary>
        public static System.Action OnOpen;   // 毎日ミッション「パックを開ける」
        public static List<bool> Open(OwnedPack p)
        {
            Load();
            if (!packs.Remove(p)) return null;
            var isNew = new List<bool>();
            foreach (var id in p.ids) { isNew.Add(Owned(id) == 0); owned[id] = Owned(id) + 1; }
            Save(); OnOpen?.Invoke();
            return isNew;
        }
    }
}

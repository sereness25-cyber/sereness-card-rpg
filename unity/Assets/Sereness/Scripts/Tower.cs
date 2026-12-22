// カードタワー（ブラウザ版の「カードタワー統合仕様書」と同じデータ）
// 100階・10エリア。5階ごとに中ボス、10階ごとに大ボス（50階は特殊ボス、100階は最終ボス）。
// ボスは専用の能力を持つ。各階にチャレンジ（達成でジェム）。初回クリア・くり返しクリアで報酬。
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Sereness.Tcg;
using UnityEngine;

namespace Sereness
{
    public class TowerArea
    {
        public int id; public string name, tag, mark; public Color a, b;
        public (string name, string theme, string extra)[] pool;
    }
    public class TowerBoss { public int f, av; public string name, ai, theme; public string[] ab; }
    public class TowerFloor
    {
        public int f, area, hp, diff;          // diff：0 EASY 〜 3 VERY HARD
        public string type, enemy;             // type：normal/mid/boss/special/final。enemy：大会キャラの id（ボスは null）
        public List<(string id, string k, int n)> ch = new List<(string, string, int)>();
        public string[] ab = new string[0];
    }
    public class TowerResult
    {
        public List<string> first = new List<string>(); public int coin, exp; public string area; public int next;
        public List<(string t, bool ok, bool fresh)> ch = new List<(string, bool, bool)>();
    }

    public static class Tower
    {
        static Color H(string h) { int v = Convert.ToInt32(h.Substring(1), 16); return new Color((v >> 16 & 255) / 255f, (v >> 8 & 255) / 255f, (v & 255) / 255f); }
        static bool Re(string s, string pat) => Regex.IsMatch(s ?? "", pat);
        static bool Rar3(CardDef d) => d.rarity == "SSR" || d.rarity == "UR";

        public static readonly Dictionary<string, Func<CardDef, bool>> Tags = new Dictionary<string, Func<CardDef, bool>>
        {
            { "cafe", d => d.name.Contains("カフェ") }, { "fairy", d => d.name.Contains("童話") || d.name.Contains("鬼") }, { "clock", d => d.name.Contains("時計塔") },
            { "school", d => d.type == "magic" || d.job == "sorcerer" }, { "kingdom", d => Re(d.name, "騎士|剣士|盾|王|姫") || d.job == "defender" || d.type == "equip" },
            { "machine", d => d.type == "system" || d.type == "equip" || d.type == "item" || Re(d.name, "工房|機|歯車") }, { "sea", d => Re(d.name, "人魚|波|海|泉|水") || Re(d.text, "回復") },
            { "sky", d => Re(d.name, "天|空|星|翼|風|鳥|キジ") || d.job == "attacker" }, { "illusion", d => Re(d.name, "幻|影|夢|月|夜|魔女") || d.type == "magic" }, { "end", Rar3 },
        };
        static double Extra(string k, CardDef d) => k == "sys" ? (d.type == "system" ? 6 : 0) : k == "unit" ? (d.IsChar ? 4 : 0) : k == "magic" ? (d.type == "magic" ? 6 : 0) : k == "equip" ? (d.type == "equip" ? 6 : 0) : k == "heal" ? (Re(d.text, "回復") ? 5 : 0) : 0;

        public static readonly TowerArea[] Areas =
        {
            new TowerArea { id = 1, name = "カフェの街", tag = "cafe", mark = "珈", a = H("#6b3f2a"), b = H("#d39b6a"), pool = new[] { ("カフェ初心者デッキ", "support", ""), ("ユニット展開デッキ", "rush", "unit"), ("カフェ魔法デッキ", "magic", "magic"), ("カフェコンボデッキ", "equip", "equip"), ("カフェシステムデッキ", "control", "sys") } },
            new TowerArea { id = 2, name = "童話の森", tag = "fairy", mark = "森", a = H("#1f4a2e"), b = H("#6fbf7a"), pool = new[] { ("童話の仲間デッキ", "support", "unit"), ("お供の行進デッキ", "rush", "unit"), ("魔女の呪いデッキ", "magic", "magic"), ("鬼ヶ島デッキ", "aggro", "equip"), ("森の守りデッキ", "heal", "heal") } },
            new TowerArea { id = 3, name = "時計塔都市", tag = "clock", mark = "時", a = H("#3a2f1a"), b = H("#c9a24a"), pool = new[] { ("歯車の兵団デッキ", "rush", "unit"), ("刻の魔法デッキ", "magic", "magic"), ("時計塔装備デッキ", "equip", "equip"), ("時計塔システムデッキ", "control", "sys"), ("時の番人デッキ", "heal", "heal") } },
            new TowerArea { id = 4, name = "魔法学院", tag = "school", mark = "学", a = H("#2a2a6a"), b = H("#8a7aff"), pool = new[] { ("見習い魔法デッキ", "magic", ""), ("攻撃魔法デッキ", "aggro", "magic"), ("召喚術デッキ", "support", "unit"), ("魔導具デッキ", "equip", "equip"), ("結界術デッキ", "heal", "sys") } },
            new TowerArea { id = 5, name = "忘れられた王国", tag = "kingdom", mark = "城", a = H("#4a2a2a"), b = H("#c98a6a"), pool = new[] { ("近衛騎士デッキ", "equip", "equip"), ("王国軍デッキ", "rush", "unit"), ("城壁守備デッキ", "heal", "heal"), ("王家の秘宝デッキ", "control", "sys"), ("亡国の剣デッキ", "aggro", "") } },
            new TowerArea { id = 6, name = "機械都市", tag = "machine", mark = "機", a = H("#2a3a44"), b = H("#8ab0c0"), pool = new[] { ("工房デッキ", "equip", "equip"), ("量産兵デッキ", "rush", "unit"), ("動力炉デッキ", "control", "sys"), ("機巧魔導デッキ", "magic", "magic"), ("自動修復デッキ", "heal", "heal") } },
            new TowerArea { id = 7, name = "深海神殿", tag = "sea", mark = "海", a = H("#0a2a4a"), b = H("#3aa0c8"), pool = new[] { ("潮騒デッキ", "heal", "heal"), ("深海の群れデッキ", "support", "unit"), ("水流魔法デッキ", "magic", "magic"), ("神殿守護デッキ", "control", "sys"), ("大渦デッキ", "aggro", "") } },
            new TowerArea { id = 8, name = "天空城", tag = "sky", mark = "空", a = H("#4a78b8"), b = H("#f0d890"), pool = new[] { ("天翔ける騎士デッキ", "rush", "unit"), ("風の魔法デッキ", "magic", "magic"), ("天空の宝具デッキ", "equip", "equip"), ("雲上の守りデッキ", "heal", "heal"), ("天空城の軍勢デッキ", "aggro", "unit") } },
            new TowerArea { id = 9, name = "幻影世界", tag = "illusion", mark = "幻", a = H("#3a1a4a"), b = H("#d070c0"), pool = new[] { ("幻惑デッキ", "magic", "magic"), ("影の軍勢デッキ", "rush", "unit"), ("悪夢の装具デッキ", "equip", "equip"), ("夢幻システムデッキ", "control", "sys"), ("月影の癒やしデッキ", "heal", "heal") } },
            new TowerArea { id = 10, name = "終焉の塔", tag = "end", mark = "終", a = H("#1a0a14"), b = H("#a02040"), pool = new[] { ("終焉の魔法デッキ", "magic", "magic"), ("終焉の軍勢デッキ", "aggro", "unit"), ("終焉の装備デッキ", "equip", "equip"), ("終焉の要塞デッキ", "control", "sys"), ("終焉の連鎖デッキ", "support", "") } },
        };
        public const int Top = 100;
        public static TowerArea AreaOf(int f) => Areas[(f - 1) / 10];
        static int DiffOf(int f) { int a = (f - 1) / 10 + 1, p = (f - 1) % 10; return a == 1 ? 0 : a == 2 ? (p < 5 ? 0 : 1) : a <= 4 ? 1 : a == 5 ? (p < 5 ? 1 : 2) : a <= 8 ? 2 : 3; }
        static readonly Dictionary<string, int> HpOf = new Dictionary<string, int> { { "normal", 20 }, { "mid", 25 }, { "boss", 30 }, { "special", 40 }, { "final", 40 } };
        public static readonly Dictionary<string, string> TypeName = new Dictionary<string, string> { { "normal", "通常" }, { "mid", "中ボス" }, { "boss", "大ボス" }, { "special", "特殊ボス" }, { "final", "最終ボス" } };

        public static readonly Dictionary<int, TowerBoss> Bosses = new[]
        {
            (5, "カフェの先輩", 47, "expand", "support", new[] { "aura:カフェ|先輩の手ほどき" }),
            (10, "カフェマスター", 48, "expand", "support", new[] { "aura:カフェ|マスターの指揮", "summon|看板メニュー" }),
            (15, "森の番人", 49, "defense", "heal", new[] { "regen:1|森の恵み", "curse|茨の守り" }),
            (20, "黒き魔女", 50, "magic", "magic", new[] { "forbid|禁断の魔法", "regen|魔女の秘薬" }),
            (25, "時計塔の番人", 51, "long", "control", new[] { "cost|歯車の加速" }),
            (30, "時計塔の支配者", 52, "balance", "control", new[] { "cost|時の支配", "aura:時計塔|時計塔の加護" }),
            (35, "魔法学院の主席", 53, "magic", "magic", new[] { "draw|首席の叡智", "shock|雷撃魔法" }),
            (40, "大魔導師", 54, "magic", "magic", new[] { "forbid|大魔法", "draw|魔導の書", "regen|魔力循環" }),
            (45, "王国の守護騎士", 55, "defense", "equip", new[] { "majesty|騎士の誓い" }),
            (50, "失われた王", 56, "balance", "control", new[] { "majesty|王の威厳", "regen|王家の血", "cost|失われた財宝" }),
            (55, "機械兵団長", 57, "attack", "rush", new[] { "summon|機械兵の増援", "shock|放電" }),
            (60, "機械都市の管理者", 58, "long", "control", new[] { "cost|動力炉", "summon|量産ライン", "curse|妨害電波" }),
            (65, "深海の守護者", 59, "defense", "heal", new[] { "regen|深海の癒やし", "curse|水圧" }),
            (70, "深海の女王", 60, "magic", "heal", new[] { "regen:3|女王の潮", "shock|大渦", "rage|海神の怒り" }),
            (75, "天空の騎士", 61, "attack", "aggro", new[] { "majesty|天空の翼", "draw|風の導き" }),
            (80, "天空城の女王", 62, "balance", "aggro", new[] { "majesty|女王の号令", "rage|雷雲", "regen|天の恵み" }),
            (85, "幻影の魔術師", 63, "disrupt", "magic", new[] { "curse|幻惑", "forbid|幻影の刃" }),
            (90, "幻影の支配者", 64, "disrupt", "magic", new[] { "curse|悪夢", "forbid|幻影の槍", "draw|虚構の書" }),
            (95, "塔の守護者", 65, "defense", "control", new[] { "majesty|守護の誓い", "regen|不滅", "shock|塔の雷" }),
            (100, "カードタワーの支配者", 66, "balance", "control", new[] { "domain|絶対領域", "majesty|支配者の威光", "cost|塔の力", "curse|支配の眼" }),
        }.ToDictionary(x => x.Item1, x => new TowerBoss { f = x.Item1, name = x.Item2, av = x.Item3, ai = x.Item4, theme = x.Item5, ab = x.Item6 });

        // ---- チャレンジ ----
        static readonly string[] ChK = { "turns", "hp", "summon", "magic", "equip", "item", "evo", "nodmg" };
        static int ChN(string k, int f) => k == "turns" ? Math.Max(7, 12 - f / 20) : k == "hp" ? Math.Min(16, 10 + f / 25 * 2) : k == "summon" ? 4 + f / 34 : k == "magic" ? 2 + f / 50 : k == "evo" ? 1 : k == "equip" || k == "item" ? 2 : 0;
        public static string ChText(string k, int n) => k == "turns" ? $"自分のターン{n}回以内に勝利" : k == "hp" ? $"マスターHP{n}以上で勝利" : k == "summon" ? $"ユニットを{n}体以上召喚して勝利" : k == "magic" ? $"魔法を{n}枚以上使って勝利"
            : k == "nodmg" ? "マスターがダメージを受けずに勝利" : k == "evo" ? "進化を1回以上行って勝利" : k == "equip" ? $"装備カードを{n}枚以上使って勝利" : $"アイテムを{n}枚以上使って勝利";
        static bool ChOk(string k, int n, Player me) => k == "turns" ? me.turns <= n : k == "hp" ? me.hp >= n : k == "summon" ? me.nSummon >= n : k == "magic" ? me.nMagic >= n
            : k == "nodmg" ? me.dmgTaken == 0 : k == "evo" ? me.nEvo >= 1 : k == "equip" ? me.nEquip >= n : me.nItem >= n;
        public static int ChGem(int f) => Floors[f - 1].type == "normal" ? 20 : 50;

        public static readonly TowerFloor[] Floors = Enumerable.Range(1, Top).Select(f =>
        {
            var type = f == 100 ? "final" : f == 50 ? "special" : f % 10 == 0 ? "boss" : f % 5 == 0 ? "mid" : "normal";
            string c0 = ChK[f * 3 % ChK.Length], c1 = ChK[(f * 5 + 2) % ChK.Length];
            var chs = type == "normal" ? new[] { c0 } : new[] { c0, c1 == c0 ? ChK[(f * 5 + 3) % ChK.Length] : c1 };
            var F = new TowerFloor { f = f, area = (f - 1) / 10 + 1, type = type, diff = DiffOf(f), hp = HpOf[type] };
            for (int j = 0; j < chs.Length; j++) F.ch.Add(($"c{f:000}_{j + 1}", chs[j], ChN(chs[j], f)));
            if (Bosses.TryGetValue(f, out var b)) F.ab = b.ab;
            return F;
        }).ToArray();
        /// <summary>通常階の相手（大会キャラ）。ボス階は null</summary>
        public static string EnemyOf(int f)
        {
            if (Bosses.ContainsKey(f)) return null;
            var L = J.L(Db.Get("tournament_chars")); return J.Str(J.L(L[(f * 11 + 3) % L.Count])[0]);
        }

        /// <summary>敵のデッキ（上の階ほど強いカード・まとまり）。ボスは毎回同じデッキ</summary>
        public static (string name, List<string> list) DeckOf(int f, int poolIdx)
        {
            var A = AreaOf(f); int p = (f - 1) % 10, a = A.id - 1; Bosses.TryGetValue(f, out var boss);
            var (name, theme, extra) = boss != null ? (boss.name + "専用デッキ", boss.theme, "") : A.pool[poolIdx];
            double rare = Math.Min(4, a * .35 + p * .12 + (boss != null ? 1 : 0)), noise = boss != null ? .3 : Math.Max(.4, 9 - p * .9 - a * .7);
            var tag = Tags[A.tag];
            return (name, Decks.Build(theme, rare, d => (tag(d) ? 7 : 0) + Extra(extra, d), noise, boss != null ? new System.Random(f * 7919) : null));
        }

        // ---- ボスの能力 ----
        public static (string k, string v, string nm) Ab(string a) { var s = a.Split('|'); var kv = s[0].Split(':'); return (kv[0], kv.Length > 1 ? kv[1] : "", s.Length > 1 ? s[1] : null); }
        public static string AbName(string a)
        {
            var (k, v, nm) = Ab(a); if (nm != null) return nm;
            return k == "aura" ? $"{v}の加護" : k == "regen" ? "再生" : k == "curse" ? "威圧" : k == "summon" ? "呼び声" : k == "cost" ? "時の加速" : k == "shock" ? "雷鳴" : k == "draw" ? "叡智" : k == "forbid" ? "禁断の魔法" : k == "domain" ? "絶対領域" : k == "rage" ? "逆鱗" : "王の威厳";
        }
        public static string AbText(string a)
        {
            var (k, v, _) = Ab(a);
            switch (k)
            {
                case "regen": return $"ボスのターン開始時、ボスのマスターHPを{(v == "" ? "2" : v)}回復する（最大HPまで）。";
                case "curse": return "ボスのターン開始時、あなたのATKが最も高いユニットのATKを、次のあなたのターン終了時まで－1する。";
                case "summon": return "3ターンごとのボスのターン開始時、デッキからコスト3以下のユニット1体を場に出す。";
                case "cost": return "3ターンごとのボスのターン開始時、デッキの上のカード1枚をコストゾーンに置く。";
                case "shock": return "2ターンごとのボスのターン開始時、あなたのユニット全員に1ダメージを与える。";
                case "draw": return "ボスのターン開始時、カードを1枚多く引く。";
                case "forbid": return "2ターンごとのボスのターン開始時、あなたのATKが最も高いユニットに2ダメージを与える。";
                case "domain": return "ボスのマスターHPが半分以下になった後の最初のボスのターン開始時（1回だけ）、あなたのユニット全員に2ダメージを与え、ボスのマスターHPを5回復する。";
                case "rage": return "ボスのマスターHPが最大HPの半分以下の間、ボスのユニット全員のATK＋1。";
                case "majesty": return "ボスのユニット全員のATK＋1。";
                default: return $"ボスの場の、名前に「{v}」を含むユニットのATK＋1。";
            }
        }

        /// <summary>対戦にボスの能力をつける（敵＝プレイヤー1）。発動したときは announce(能力名)</summary>
        public static void Apply(Game g, string[] abs, Action<string> announce)
        {
            if (abs.Length == 0) return;
            bool domain = false;
            g.OnTurnStart = (G, pi) =>
            {
                if (pi != 1) return;
                var me = G.P(1); var op = G.P(0);
                foreach (var a in abs)
                {
                    var (k, v, _) = Ab(a); bool did = false;
                    Sereness.Tcg.Unit Top() => op.chars.OrderByDescending(x => G.Atk(0, x)).FirstOrDefault();
                    switch (k)
                    {
                        case "regen": if (me.hp < me.maxHp) { G.HealMaster(1, v == "" ? 2 : int.Parse(v)); did = true; } break;
                        case "curse": { var x = Top(); if (x != null) { G.TempAtk(x, -1, G.turn + 1); did = true; } } break;
                        case "summon":
                            if (me.turns % 3 == 0 && me.chars.Count < Rule.CharMax)
                            {
                                var c = me.deck.LastOrDefault(h => h.D.type == "character" && h.D.cost <= 3);
                                if (c != null) { me.deck.Remove(c); G.Summon(1, c, false, false); did = true; }
                            }
                            break;
                        case "cost":
                            if (me.turns % 3 == 0 && me.cost.Count < Rule.CostMax && me.deck.Count > 0)
                            { var c = me.deck[me.deck.Count - 1]; me.deck.RemoveAt(me.deck.Count - 1); me.cost.Add(new CostSlot { card = c, used = false }); did = true; }
                            break;
                        case "shock": if (me.turns % 2 == 0 && op.chars.Count > 0) { foreach (var x in op.chars.ToList()) G.Damage(x, 1, "effect"); did = true; } break;
                        case "draw": if (me.deck.Count > 3) { G.Draw(1, 1); did = true; } break;
                        case "forbid": if (me.turns % 2 == 0) { var x = Top(); if (x != null) { G.Damage(x, 2, "effect"); did = true; } } break;
                        case "domain":
                            if (!domain && me.hp * 2 <= me.maxHp) { domain = true; foreach (var x in op.chars.ToList()) G.Damage(x, 2, "effect"); G.HealMaster(1, 5); did = true; }
                            break;
                    }
                    if (did) { G.Log($"ボス能力「{AbName(a)}」"); announce?.Invoke(AbName(a)); G.Check(); if (G.status != "playing") return; }
                }
            };
            g.AtkBonus = (G, pi, x) =>
            {
                if (pi != 1) return 0;
                int s = 0;
                foreach (var a in abs)
                {
                    var (k, v, _) = Ab(a);
                    if (k == "majesty") s++;
                    else if (k == "rage" && G.P(1).hp * 2 <= G.P(1).maxHp) s++;
                    else if (k == "aura" && x.D.name.Contains(v)) s++;
                }
                return s;
            };
        }

        // ---- 報酬 ----
        static readonly Dictionary<int, List<(string k, int v, string s)>> Mile = new Dictionary<int, List<(string, int, string)>>
        {
            { 10, new List<(string, int, string)> { ("gem", 100, null), ("ticket", 1, null) } }, { 20, new List<(string, int, string)> { ("ticket", 2, null) } },
            { 30, new List<(string, int, string)> { ("icon", 47, null) } }, { 40, new List<(string, int, string)> { ("gem", 300, null) } },
            { 50, new List<(string, int, string)> { ("premium", 1, null), ("title", 0, "塔の中腹を越えし者") } }, { 60, new List<(string, int, string)> { ("ticket", 3, null) } },
            { 70, new List<(string, int, string)> { ("gem", 500, null) } }, { 80, new List<(string, int, string)> { ("title", 0, "塔の踏破者") } },
            { 90, new List<(string, int, string)> { ("premium", 1, null), ("srTicket", 1, null) } },
            { 100, new List<(string, int, string)> { ("premium", 3, null), ("gem", 3000, null), ("title", 0, "タワーの頂点"), ("icon", 48, null) } },
        };
        public static List<(string k, int v, string s)> FirstReward(int f)
        {
            var F = Floors[f - 1]; var r = new List<(string, int, string)> { ("coin", 100 + f * 10, null) };
            if (F.type == "mid") r.Add(("gem", 50, null)); else if (F.type != "normal") r.Add(("gem", 100, null));
            if (Mile.TryGetValue(f, out var m)) r.AddRange(m);
            return r;
        }
        public static int RepeatCoin(int f) => (30 + f * 3) * (Floors[f - 1].type == "normal" ? 1 : 2);
        public static string RewardText((string k, int v, string s) x) => x.k == "icon" ? $"限定アイコン No.{x.v + 1}" : Profile.RewardText(x);

        // ---- 攻略の記録（PlayerPrefs） ----
        static HashSet<string> Set(string k) => new HashSet<string>(PlayerPrefs.GetString("sereness.tw" + k, "").Split(',').Where(x => x.Length > 0));
        static void SaveSet(string k, HashSet<string> s) { PlayerPrefs.SetString("sereness.tw" + k, string.Join(",", s)); PlayerPrefs.Save(); }
        public static int Hi { get => PlayerPrefs.GetInt("sereness.twHi", 0); set { PlayerPrefs.SetInt("sereness.twHi", value); PlayerPrefs.Save(); } }
        public static bool Cleared(int f) => Set("Clr").Contains(f.ToString());
        public static int ClearedCount => Set("Clr").Count;
        public static bool ChDone(string id) => Set("Ch").Contains(id);
        public static bool FirstGot(int f) => Set("First").Contains(f.ToString());
        public static bool Open(int f) => f >= 1 && f <= Math.Min(Top, Hi + 1);
        public static int ChDoneCount => Set("Ch").Count;
        public static int ChAll => Floors.Sum(x => x.ch.Count);

        /// <summary>勝ち負けの記録と報酬（w：0勝ち 1負け -1引き分け）</summary>
        public static TowerResult Settle(int f, Game g, int w)
        {
            var F = Floors[f - 1]; var r = new TowerResult();
            r.exp = w == 0 ? 40 + f / 2 : 15; Profile.GainExp(r.exp);
            if (w == 0)
            {
                r.coin = RepeatCoin(f); Party.Coins += r.coin;
                var clr = Set("Clr"); clr.Add(f.ToString()); SaveSet("Clr", clr);
                var fs = Set("First");
                if (fs.Add(f.ToString()))
                {
                    SaveSet("First", fs); var list = FirstReward(f);
                    Profile.Grant(list, $"タワー{f}階 初回クリア"); r.first = list.Select(RewardText).ToList();
                    if (f % 10 == 0) r.area = AreaOf(f).name;
                }
                if (f > Hi) { Hi = f; if (f < Top) r.next = f + 1; }
                var chs = Set("Ch");
                foreach (var c in F.ch)
                {
                    bool ok = ChOk(c.k, c.n, g.P(0)), had = chs.Contains(c.id);
                    if (ok && !had) { chs.Add(c.id); Profile.AddGems(ChGem(f), $"タワー{f}階チャレンジ"); }
                    r.ch.Add((ChText(c.k, c.n), ok || had, ok && !had));
                }
                SaveSet("Ch", chs);
            }
            else foreach (var c in F.ch) r.ch.Add((ChText(c.k, c.n), ChDone(c.id), false));
            return r;
        }
    }
}

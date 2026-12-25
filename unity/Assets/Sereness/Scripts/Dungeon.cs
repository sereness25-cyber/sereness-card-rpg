// カードバトルRPG のダンジョン（部屋選び式）。ブラウザ版の dgGen / dgDoorGen / dgDoor / dgChestRank / dgClear と同じ決まり
// 1階に4部屋。扉カード2〜3枚から選ぶ → 4部屋のあと階段（最上階はボス）。入るたびに階層数・ボスが変わる
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Sereness
{
    public class Door { public string t, c, dg; public int v, r; }   // t：battle/strong/chest/rest/event/secret/hidden/stairs/boss。r：宝箱のランク。dg：隠し扉の見た目

    /// <summary>ランダム装備（ハクスラ）。レア度・ランダム能力・パッシブ付き</summary>
    public class Gear
    {
        public string uid, nm, s, rar, pas; public int ilv, atk, def, hp;
        public int pl, ba, bd, bh;   // 鍛冶屋の強化値（+1〜+10）と、強化する前の能力（ba/bd/bh。0＝まだ強化していない）
        public string Nm => nm + (pl > 0 ? " +" + pl : "");
    }

    public class DgRec { public bool first; public int open; public int[] clears = new int[3]; public List<string> laps = new List<string>(); public Dictionary<string, int> kills = new Dictionary<string, int>(); public int Total => clears.Sum(); }

    public class Dungeon
    {
        public int area, diff, n, boss, f, room;   // area：Db.Areas の番号。f：いまの階（0から）
        public bool hidden, hiddenDone;
        // 仲間との出会い：リゼット（どこかの階の隠し扉）、ルミナ（時計塔の上から2番目の階）
        public bool liz, lum, lizTemp, lumTemp; public int lizF, lizR, lumF; public string lizSwap, lumSwap;
        public string join;   // 直前の扉で出会った仲間（"liz"／"lum"）。画面で「一緒に行く」を押すと TempJoin
        public List<Door> doors;
        public List<string> got = new List<string>();
        public List<string> joined = new List<string>();   // クリアで正式に仲間になった人   // 直前のできごとの結果（宝箱など）
        public object A => Db.Areas[area];
        public int AreaId => J.I(A, "id");
        public const int RPF = 4;

        public static readonly (string nm, double m, double rw)[] Diffs = { ("通常", 1, 1), ("ハード", 2, 1.8), ("エキスパート", 3.5, 3) };
        static readonly Dictionary<string, int[]> Tier = new Dictionary<string, int[]>
        { { "回廊", new[] { 1, 1 } }, { "入門", new[] { 1, 2 } }, { "初歩", new[] { 2, 3 } }, { "初級", new[] { 3, 5 } }, { "中級", new[] { 6, 10 } }, { "中上級", new[] { 8, 12 } }, { "上級", new[] { 11, 20 } }, { "物語", new[] { 10, 16 } }, { "超級", new[] { 21, 30 } } };
        public static int[] Floors(object A) => Tier.TryGetValue(J.S(A, "tier"), out var t) ? t : new[] { 2, 3 };
        public static readonly Dictionary<string, (string icon, string nm, string desc)> DoorInfo = new Dictionary<string, (string, string, string)>
        {
            { "battle", ("⚔", "戦闘", "魔物の気配がする…") }, { "strong", ("鬼", "強敵", "強い魔物が待ち構えている") }, { "chest", ("宝", "宝箱", "宝箱が置いてある部屋") },
            { "rest", ("休", "休憩所", "ひと休みできそうだ（HP・気力が回復）") }, { "event", ("？", "？？？", "何が起きるかわからない") }, { "secret", ("◆", "隠し扉", "壁の模様が少しずれている…") },
            { "hidden", ("★", "禍々しい扉", "ただならぬ気配…（隠しボス）") }, { "stairs", ("↑", "次の階へ", "上のフロアへ続く階段") }, { "boss", ("王", "ボスの部屋", "このダンジョンの主がいる") },
            { "liz", ("◆", "隠し扉", "誰かの気配がする…") }, { "lum", ("人", "静かな部屋", "人形を抱いた少女がいる…") },
        };
        // 宝箱のランク（1〜8）：名前・絵・出やすさ・コイン・装備[確率, 最低レア, 最高レア, レアの出やすさ]・アイテム
        public static readonly (string nm, string img, double w, int c0, int c1, double gp, int gmin, int gmax, double gb, (string k, double p)[] item)[] Crank =
        {
            default,
            ("古びた木箱", "chest_w2", 30, 40, 120, 0, 0, 0, 0, new[] { ("herb", .5) }),
            ("苔むした木箱", "chest_w3", 22, 80, 200, .3, 0, 1, 0, new[] { ("herb", .6) }),
            ("鉄の宝箱", "chest_w1", 16, 150, 300, .6, 0, 2, 0, new[] { ("hherb", .4) }),
            ("青い宝箱", "chest_s2", 12, 200, 350, 1, 1, 2, 0, new[] { ("hherb", .3) }),
            ("蒼玉の宝箱", "chest_s1", 9, 250, 450, 1, 1, 3, .3, new[] { ("hherb", .6), ("esc", .2) }),
            ("黄金の宝箱", "chest_g3", 6, 400, 700, 1, 2, 3, .3, new[] { ("hherb", .5) }),
            ("紅玉の宝箱", "chest_g1", 3.5, 600, 900, 1, 2, 4, .8, new[] { ("esc", .5), ("hherb", .6) }),
            ("天翼の宝箱", "chest_g2", 1.5, 900, 1500, 1, 3, 4, 1.5, new[] { ("hherb", 1.0), ("esc", 1.0) }),
        };
        static readonly Dictionary<string, string[]> Card = new Dictionary<string, string[]>
        { { "battle", new[] { "battle1", "battle2", "battle3", "battle4", "battle5" } }, { "event", new[] { "event" } }, { "liz", new[] { "secret" } }, { "stairs", new[] { "stairs" } }, { "strong", new[] { "strong" } }, { "boss", new[] { "boss" } }, { "rest", new[] { "rest" } } };
        static readonly Dictionary<string, string[]> Pool = new Dictionary<string, string[]> { { "s", new[] { "steel", "chain", "mring", "staff", "thiefgem" } }, { "g", new[] { "mithril", "lightarmor", "sage", "twindag" } } };
        static readonly (int n, string k, string v)[] Laps = { (1, "coin", "500"), (3, "esc", "2"), (5, "eq", "g"), (10, "coin", "3000"), (20, "eq", "g") };

        // ---- 記録（PlayerPrefs） ----
        public static DgRec Rec(int areaId)
        {
            var s = PlayerPrefs.GetString("sereness.dg." + areaId, ""); var r = new DgRec();
            if (s == "") return r;
            var a = s.Split('|');
            r.first = a[0] == "1"; int.TryParse(a[1], out r.open);
            var c = a[2].Split(','); for (int i = 0; i < 3 && i < c.Length; i++) int.TryParse(c[i], out r.clears[i]);
            if (a.Length > 3) r.laps = a[3].Split(',').Where(x => x.Length > 0).ToList();
            if (a.Length > 4) foreach (var kv in a[4].Split(',').Where(x => x.Contains("="))) { var q = kv.Split('='); int.TryParse(q[1], out var v); r.kills[q[0]] = v; }
            return r;
        }
        public static void SaveRec(int areaId, DgRec r)
        {
            PlayerPrefs.SetString("sereness.dg." + areaId, $"{(r.first ? 1 : 0)}|{r.open}|{string.Join(",", r.clears)}|{string.Join(",", r.laps)}|{string.Join(",", r.kills.Select(kv => kv.Key + "=" + kv.Value))}");
            PlayerPrefs.Save();
        }
        public static List<int> Cleared => Db.Areas.Select(a => J.I(a, "id")).Where(id => Rec(id).first).ToList();
        /// <summary>入れるか（はじまりの街道は最初から。物語の世界は黒の塔クリアで。ほかは、はじまりの街道クリアで）</summary>
        public static bool Open(int areaId) => areaId == 1 || (areaId == Inf.Id && Rec(1).first) || (areaId >= 8 && areaId <= 16 ? Rec(7).first : Rec(1).first);
        public static int RecLv(object A, int d)
        {
            var bs = J.L(J.G(A, "bosses")); int lv = bs.Count > 0 ? bs.Max(b => J.I(b, "lv", 5)) : J.I(A, "bossLv", 5);
            return Math.Max(1, (int)Math.Round(lv * Diffs[d].m));
        }

        // ---- 入る ----
        public static Dungeon Enter(int areaIndex, int diff)
        {
            var A = Db.Areas[areaIndex]; int id = J.I(A, "id"); var rec = Rec(id); var fl = Floors(A);
            if (id == Inf.Id) { diff = 0; Inf.Apply(true); }
            var g = new Dungeon { area = areaIndex, diff = diff, n = Random.Range(fl[0], fl[1] + 1), boss = Random.Range(0, Math.Max(1, J.L(J.G(A, "bosses")).Count)) };
            g.hidden = J.G(A, "hidden") != null && rec.first && (id == 3 || diff >= 1) && Random.value < .3f;
            g.liz = !Party.Joined.Contains("liz") && Random.value < .5f;   // リゼット出現（すべてのダンジョンで50%）
            g.lum = id == 3 && !Party.Joined.Contains("lum");
            g.lumF = Math.Max(0, g.n - 2); g.lizF = Random.Range(0, g.n); g.lizR = Random.Range(0, RPF);
            return g;
        }

        bool Last => f == n - 1;
        public List<Door> Doors()
        {
            if (doors != null) return doors;
            if (room >= RPF) return doors = new List<Door> { new Door { t = Last ? "boss" : "stairs" } };
            bool sense = Sense;
            var pool = new (string t, double w)[] { ("battle", 40), ("chest", sense ? 26 : 18), ("rest", 11), ("event", 15), ("strong", f > 0 ? 12 : 0) };
            string Pk() { double x = Random.value * pool.Sum(p => p.w); foreach (var p in pool) { x -= p.w; if (x < 0) return p.t; } return "battle"; }
            var L = new List<Door>(); int cnt = 2 + (Random.value < .5f ? 1 : 0);
            for (int i = 0; i < 20 && L.Count < cnt; i++)
            {
                var t = Pk(); if (L.Count(d => d.t == t) >= (t == "battle" ? 2 : 1)) continue;
                var d = new Door { t = t, v = Random.Range(0, 6) }; if (t == "chest") { d.r = CrankPick(8, sense); d.c = CrankC(d.r); }
                L.Add(d);
            }
            if (!(liz && !lizTemp && f == lizF && room == lizR) && Random.value < (sense ? .3f : .12f))   // 隠し扉：見た目はふつうの「戦闘」か「宝箱」
            {
                var sd = new Door { t = "secret", v = Random.Range(0, 6) };
                if (Random.value < .5f) sd.dg = "battle"; else { sd.dg = "chest"; sd.r = CrankPick(5); sd.c = CrankC(sd.r); }
                if (L.Count >= 3) L[Random.Range(0, L.Count)] = sd; else L.Insert(Random.Range(0, L.Count + 1), sd);
            }
            if (lum && !lumTemp && !Party.Joined.Contains("lum") && f == lumF && room == 1) L[0] = new Door { t = "lum" };
            if (liz && !lizTemp && !Party.Joined.Contains("liz") && f == lizF && room == lizR) L[L.Count - 1] = new Door { t = "liz" };
            if (hidden && !hiddenDone && Last && room == RPF - 1) L[0] = new Door { t = "hidden" };
            return doors = L.Take(3).ToList();
        }
        /// <summary>リゼットのトレジャーセンス（宝箱・隠し扉が出やすく、宝箱が豪華になりやすい）</summary>
        public static bool Sense => Party.Members.Contains("liz") && Party.Pas("liz", "sense");
        static int CrankPick(int max = 8, bool sense = false)
        {
            double W(int i) => Crank[i].w * (sense && i >= 4 ? 1.6 : 1);
            double sum = 0; for (int i = 1; i <= max; i++) sum += W(i);
            double x = Random.value * sum; for (int i = 1; i <= max; i++) { x -= W(i); if (x < 0) return i; }
            return 1;
        }
        static string CrankC(int r) => r <= 3 ? "w" : r <= 5 ? "s" : "g";
        /// <summary>扉のカードの絵（rpg/door/）</summary>
        public string CardImg(Door d, int i)
        {
            if (d.t == "secret") return CardImg(new Door { t = d.dg ?? "battle", r = d.r, c = d.c, v = d.v }, i);
            if (d.t == "chest" && d.r > 0) return "rpg/door/" + Crank[d.r].img;
            if (d.t == "hidden") return "rpg/door/hidden_frame";
            if (!Card.TryGetValue(d.t, out var L)) return null;
            return "rpg/door/" + L[(d.v + f * 7 + room * 3 + i) % L.Length];
        }

        // ---- 扉を選んだ ----
        /// <summary>扉を開ける。戦闘なら kind（null/strong/boss/hidden）を返す。それ以外は got に結果を入れて msgTitle を返す</summary>
        public string Choose(int i, out string battle)
        {
            battle = null; got.Clear(); join = null;
            var d = Doors()[i]; doors = null;
            if (d.t != "stairs" && d.t != "boss") room++;
            switch (d.t)
            {
                case "battle": battle = "rand"; return null;
                case "strong": battle = "strong"; return null;
                case "hidden": battle = "hidden"; return null;
                case "boss": battle = "boss"; return null;
                case "stairs": f++; room = 0; got.Add($"{f + 1}階へ進んだ"); return null;
                case "chest": got.AddRange(ChestRank(d.r)); return Crank[d.r].nm;
                case "rest":
                    foreach (var id in Party.Members) { var c = Party.Get(id); int m = Party.StatOf(id).hp; c.hp = Mathf.Min(m, Mathf.Max(1, c.hp) + Mathf.RoundToInt(m * .35f)); c.ki = Mathf.Min(Party.KiMax, c.ki + 20); }
                    got.Add("焚き火のそばでひと休みした。HPが少し回復し、気力が20たまった！"); return "休憩所";
                case "event":
                    {
                        float r = Random.value;
                        if (r < .3f) { foreach (var id in Party.Members) Party.Get(id).hp = Party.StatOf(id).hp; got.Add("澄んだ泉の水を飲んだ。パーティーのHPが全回復した！"); return "不思議な泉"; }
                        if (r < .55f) { int c = 50 + AreaId * 30 + Random.Range(0, 6) * 20; Party.Coins += c; got.Add($"床に{c}コインが落ちていた！"); return "落とし物"; }
                        if (r < .8f) { foreach (var id in Party.Members) { var c = Party.Get(id); c.hp = Mathf.Max(1, c.hp - Mathf.RoundToInt(Party.StatOf(id).hp * .15f)); } got.Add("床が崩れた！ パーティーのHPが減った…"); return "罠だ！"; }
                        battle = "rand"; return null;
                    }
                case "lum":
                    join = "lum";
                    got.Add("薄暗い部屋で、人形を抱いた少女を見つけた。\n？？？「……あなたたち……誰……？」");
                    got.Add("事情を話すと、少女は少しずつ警戒を解いた。名前はルミナ。過去の記憶をなくしていて、覚えているのは腕の中の人形「オフィーリア」の名前だけだという。\n――そのとき、止まっていた歯車が突然動き出した！");
                    return "止まった時計と忘れられた少女";
                case "liz":
                case "secret" when liz && !lizTemp && !Party.Joined.Contains("liz"):
                    join = "liz";
                    got.Add("？？？「あら……先客がいたのね。ふふっ、私を信用していいのかしら？」");
                    got.Add("宝物を探していた怪盗リゼットと出会った。目的が同じなので、しばらく一緒に行くことに！\n（このダンジョンをクリアすると正式に仲間になります）");
                    return "怪盗と秘密の宝物";
                case "secret":
                    got.Add(d.dg == "battle" ? "魔物の気配……と思って身構えたが、聞こえていたのは壁のすき間を抜ける風の音だった。壁を押してみると、奥へと続く隠し部屋が現れた！"
                        : d.dg == "chest" ? "宝箱に手をかけた瞬間、カチッと音がして、うしろの壁がゆっくり動き出した！ 宝箱はただの仕掛けで、本当の入口は壁の奥にあった。" : "ずれた壁の模様を押すと、ほこりっぽい小さな部屋が現れた。");
                    {
                        var who = Party.Members.Contains("liz") ? "liz" : Party.Members[Random.Range(0, Party.Members.Count)];
                        if (Say.TryGetValue(who, out var sl)) got.Add($"{Db.Chars[who].name}「{sl[Random.Range(0, sl.Length)]}」");
                    }
                    var g7 = ChestRank(7); got.Add("紅玉の宝箱を見つけた！ " + string.Join("、", g7) + "を手に入れた！");
                    return "隠し部屋";
            }
            return null;
        }

        static readonly Dictionary<string, string[]> Say = new Dictionary<string, string[]>
        {
            { "liz", new[] { "ほらね、光ってる扉には何かあるって言ったでしょ？♡", "こういう部屋を見つけるのが、怪盗のお仕事なの♡", "誰にも見つからずに眠ってたのね……ふふっ、いただくわ♡" } },
            { "eri", new[] { "わあ……！ こんな所に部屋があったなんて！" } }, { "ana", new[] { "壁の向こうに部屋が……誰が作ったのでしょう？" } },
            { "p01", new[] { "へえ、隠し部屋か。こういうの、嫌いじゃないぜ。" } }, { "lum", new[] { "……ひみつの、おへや……" } },
        };

        /// <summary>出会った仲間を一時的にパーティへ（3人いれば最後の1人と入れかえ）</summary>
        public void TempJoin(string id)
        {
            if (id == "liz") lizTemp = true; else lumTemp = true;
            var c = Party.Get(id); c.hp = Party.StatOf(id).hp;
            if (!Party.Members.Contains(id))
            {
                if (Party.Members.Count < Party.PartyMax) Party.Members.Add(id);
                else { var sw = Party.Members[Party.Members.Count - 1]; if (id == "liz") lizSwap = sw; else lumSwap = sw; Party.Members[Party.Members.Count - 1] = id; }
            }
        }
        /// <summary>一時加入のままダンジョンを出たら離脱</summary>
        public void Leave()
        {
            foreach (var id in new[] { "liz", "lum" })
            {
                bool tmp = id == "liz" ? lizTemp : lumTemp; if (!tmp || Party.Joined.Contains(id)) continue;
                var sw = id == "liz" ? lizSwap : lumSwap; int i = Party.Members.IndexOf(id);
                if (i >= 0) { if (sw != null && !Party.Members.Contains(sw)) Party.Members[i] = sw; else Party.Members.RemoveAt(i); }
                if (id == "liz") lizTemp = false; else lumTemp = false;
            }
            if (Party.Members.Count == 0) Party.Members.Add("eri");
        }
        /// <summary>途中加入：パーティの最高レベルまで育った状態で加わる（ステラ）</summary>
        public static void JoinLv(string id)
        {
            int t = Math.Min(999, Math.Max(1, Party.Members.Where(x => x != id).Select(x => Party.Get(x).lv).DefaultIfEmpty(1).Max()));
            var c = Party.Get(id); for (int n = 0; c.lv < t && n < 999; n++) Party.LvUp(id);
            c.hp = Party.StatOf(id).hp; c.ki = 0; Party.PasFix(id);
        }

        int Ilv => J.I(A, "bossLv", J.L(J.G(A, "bosses")).Count > 0 ? J.I(J.L(J.G(A, "bosses"))[0], "lv", 5) : 5) + f;
        public List<string> ChestRank(int r)
        {
            var C = Crank[Mathf.Clamp(r, 1, 8)]; var o = new List<string>(); double mul = Diffs[diff].rw;
            Give("coin", ((int)Math.Round((C.c0 + Random.value * (C.c1 - C.c0)) * mul * (1 + AreaId * .2) / 10) * 10).ToString(), o);
            if (Random.value < C.gp) { var g = GearMin(Ilv + (r >= 6 ? 2 : 0), C.gb + diff * .2, diff >= 2, C.gmin, C.gmax); o.Add($"装備「{g.rar} {g.nm}」"); }
            foreach (var (k, p) in C.item) if (Random.value < p) Give(k, "1", o);
            return o;
        }

        public static void Give(string kind, string v, List<string> o)
        {
            if (kind == "coin") { int c = int.Parse(v); Party.Coins += c; o.Add($"{c}コイン"); }
            else if (kind == "eq")
            {
                var id = Pool.TryGetValue(v, out var L) ? L[Random.Range(0, L.Length)] : v;
                Party.Eq[id] = (Party.Eq.TryGetValue(id, out var n) ? n : 0) + 1;
                o.Add($"装備「{J.S(J.G(Db.Get("equipment"), id), "nm", id)}」");
            }
            else
            {
                int n = int.Parse(v);
                if (kind == "herb") Party.Herb += n; else if (kind == "hherb") Party.HHerb += n; else if (kind == "esc") Party.Esc += n;
                o.Add($"{(kind == "herb" ? "やくそう" : kind == "hherb" ? "上やくそう" : "脱出の羽")}×{n}");
            }
        }

        // ---- ランダム装備 ----
        static readonly (string r, double w, double m)[] Rar = { ("N", 52, 1), ("R", 28, 1.25), ("SR", 13, 1.55), ("SSR", 5.5, 1.9), ("UR", 1.5, 2.4) };
        static readonly Dictionary<string, string[]> Base = new Dictionary<string, string[]>
        { { "w", new[] { "ショートソード", "ロングソード", "ダガー", "メイス", "ワンド", "ブレード", "スピア", "カタナ" } }, { "a", new[] { "レザーアーマー", "チェインメイル", "ローブ", "プレートメイル", "クローク", "ドレス" } }, { "x", new[] { "リング", "アミュレット", "ブローチ", "イヤリング", "チャーム" } } };
        static readonly Dictionary<string, string[]> Pre = new Dictionary<string, string[]> { { "atk", new[] { "鋭い", "猛き", "覇者の" } }, { "def", new[] { "堅き", "守護の", "鉄壁の" } }, { "hp", new[] { "生命の", "癒しの", "不死の" } } };
        public static Color RarColor(string r) => r == "UR" ? new Color(1f, .29f, .42f) : r == "SSR" ? new Color(1f, .69f, .19f) : r == "SR" ? new Color(.75f, .44f, 1f) : r == "R" ? new Color(.35f, .66f, 1f) : new Color(.78f, .78f, .78f);
        public static int RarIndex(string r) => Array.FindIndex(Rar, x => x.r == r);

        /// <summary>装備を1つ作って持ち物に入れる。ilv＝強さ、boost＝レアの出やすさ、ur＝URが出てよいか（エキスパートだけ）</summary>
        public static Gear GearRoll(int ilv, double boost, bool ur, bool keep = true, int force = -1)
        {
            int cnt = ur ? 5 : 4; double W(int i) => Rar[i].w * (i > 0 ? 1 + boost * i : 1);
            double x = Random.value * Enumerable.Range(0, cnt).Sum(W); int ri = 0;
            for (int i = 0; i < cnt; i++) { x -= W(i); if (x < 0) { ri = i; break; } }
            if (force >= 0) ri = Math.Min(Rar.Length - 1, force);
            var (rar, _, m) = Rar[ri]; var sl = new[] { "w", "a", "x" }[Random.Range(0, 3)];
            int V(double v) => Math.Max(1, (int)Math.Round(v * (0.85 + Random.value * 0.3)));
            var g = new Gear { s = sl, rar = rar, ilv = ilv };
            if (sl == "w") g.atk = V((3 + ilv * 1.2) * m); else if (sl == "a") { g.def = V((2 + ilv * 1.0) * m); g.hp = V(ilv * 1.5 * m); } else g.hp = V((6 + ilv * 2) * m);
            string top = null;
            for (int i = 0; i < ri; i++)
            {
                var a = new[] { "atk", "def", "hp" }[Random.Range(0, 3)];
                int add = a == "hp" ? V((4 + ilv * 1.5) * m * .6) : V((1 + ilv * .6) * m * .6);
                if (a == "atk") g.atk += add; else if (a == "def") g.def += add; else g.hp += add;
                top = top ?? a;
            }
            if (Random.value < new[] { 0, .1, .35, .65, 1 }[ri])
            {
                var ks = (Db.PassiveDef?.Keys ?? Enumerable.Empty<string>()).Where(k => k != "sense" && k != "chain" && k != "goddess" && k != "miracle").ToList();
                if (ks.Count > 0) g.pas = ks[Random.Range(0, ks.Count)];
            }
            var bl = Base[sl]; g.nm = (top != null ? Pre[top][Math.Min(2, ri / 2)] : "") + bl[Random.Range(0, bl.Length)];
            g.uid = "g" + DateTime.Now.Ticks.ToString("x") + Random.Range(0, 99999);
            if (keep) Party.Gear[g.uid] = g;
            return g;
        }
        /// <summary>武具屋の装備箱（k=1：R以上、k=2：SR以上・URなし）。強さはクリアしたダンジョンの数で上がる</summary>
        public static Gear BuyBox(int k, int clearedCount)
        {
            int lv = 5 + clearedCount * 5; Gear g = null;
            for (int t = 0; t < 50; t++) { g = GearRoll(lv, k == 2 ? 2.5 : 1, false, false); if (RarIndex(g.rar) >= (k == 2 ? 2 : 1)) break; }
            Party.Gear[g.uid] = g; return g;
        }
        public static Gear GearMin(int ilv, double boost, bool ur, int min, int max)
        {
            Gear g = null;
            for (int t = 0; t < 80; t++) { g = GearRoll(ilv, boost, ur, false); int ri = RarIndex(g.rar); if ((ri >= Math.Min(min, ur ? 4 : 3) && ri <= max) || t == 79) break; }
            Party.Gear[g.uid] = g; return g;
        }
        public static string GearStat(Gear g) => string.Join(" ", new[] { g.atk > 0 ? $"攻+{g.atk}" : null, g.def > 0 ? $"防+{g.def}" : null, g.hp > 0 ? $"HP+{g.hp}" : null, g.pas != null ? "✦" + (J.Str(J.L(J.G(Db.PassiveDef, g.pas)).FirstOrDefault()) ?? g.pas) : null }.Where(s => s != null));

        // ---- 戦闘のあと ----
        /// <summary>勝った戦闘の装備ドロップ（ボス・強敵ほど出やすい）</summary>
        public List<string> Drops(Battle b)
        {
            var o = new List<string>(); int lv = b.foes.Max(x => x.lv);
            bool boss = b.foes.Any(x => x.boss);
            int cnt = boss ? 1 + (Random.value < .5f ? 1 : 0) : b.kind == "strong" ? (Random.value < .7f ? 1 : 0) : (Random.value < .28f ? 1 : 0);
            for (int i = 0; i < cnt; i++) { var g = GearRoll(lv, (boss ? .6 : b.kind == "strong" ? .3 : 0) + diff * .35, diff >= 2); o.Add($"装備「{g.rar} {g.nm}」"); }
            return o;
        }

        /// <summary>ボスを倒した＝ダンジョンクリア。報酬・記録・解放</summary>
        public List<string> Clear(out string unlock, out bool firstNow)
        {
            var A = this.A; int id = AreaId; var rec = Rec(id); var o = new List<string>(); unlock = null;
            var bo = J.L(J.G(A, "bosses"))[boss];
            rec.clears[diff]++; var cid = J.S(bo, "cid"); rec.kills[cid] = (rec.kills.TryGetValue(cid, out var k) ? k : 0) + 1;
            firstNow = !rec.first; rec.first = true;
            if (id != Inf.Id && rec.open < Math.Min(Diffs.Length - 1, diff + 1)) { rec.open = Math.Min(Diffs.Length - 1, diff + 1); unlock = Diffs[rec.open].nm; }
            var drop = J.L(J.G(bo, "drop"));
            if (drop.Count > 1 && Random.value < J.D(new Dictionary<string, object> { { "p", drop[1] } }, "p")) Give("eq", J.Str(drop[0]), o);
            Give("coin", ((int)Math.Round(J.I(A, "reward", 300) * Diffs[diff].rw)).ToString(), o); Give("hherb", "1", o);
            if (Random.value < .3f) Give("eq", "g", o);
            foreach (var (nn, kk, vv) in Laps)
            {
                var key = nn + kk;
                if (rec.Total >= nn && !rec.laps.Contains(key)) { rec.laps.Add(key); var oo = new List<string>(); Give(kk, vv, oo); o.Add($"クリア{nn}回達成：{string.Join("、", oo)}"); }
            }
            SaveRec(id, rec);
            if (id == Inf.Id) o.AddRange(Inf.Cleared());
            // 仲間の正式加入
            joined.Clear();
            if (lizTemp && !Party.Joined.Contains("liz")) { Party.Joined.Add("liz"); joined.Add("liz"); }
            if (lumTemp && !Party.Joined.Contains("lum")) { Party.Joined.Add("lum"); joined.Add("lum"); }
            if (id == 17 && !Party.Joined.Contains("stella")) { Party.Joined.Add("stella"); JoinLv("stella"); joined.Add("stella"); }
            if (firstNow) Talk.Queue("clear", id);
            return o;
        }
        /// <summary>隠しボスを倒した</summary>
        public List<string> HiddenClear()
        {
            hiddenDone = true; var o = new List<string>(); var h = J.G(A, "hidden"); var drop = J.L(J.G(h, "drop"));
            if (drop.Count > 1 && Random.value < J.D(new Dictionary<string, object> { { "p", drop[1] } }, "p")) Give("eq", J.Str(drop[0]), o);
            return o;
        }
    }

    /// <summary>鍛冶屋：強化（+1〜+10）と合成（同じレア度3つ → 1つ上のレア度）。ブラウザ版の fgEnhance / fgMix と同じ</summary>
    public static class Forge
    {
        public const int Max = 10;
        static readonly int[] Rate = { 100, 100, 100, 100, 100, 80, 70, 60, 50, 40 };   // +1〜+10 の成功率（%）
        static int Ri(Gear g) => Math.Max(0, Dungeon.RarIndex(g.rar));
        public static int Cost(Gear g) => (int)Math.Round((60 + g.ilv * 8) * new[] { 1, 1.5, 2.5, 4, 6 }[Ri(g)] * (g.pl + 1));
        /// <summary>成功率。素材が同じレア度以上なら +15%</summary>
        public static int RateOf(Gear g, Gear m) => Math.Min(100, Rate[Math.Min(Max - 1, g.pl)] + (m != null && Ri(m) >= Ri(g) ? 15 : 0));
        public static bool Bonus(Gear g, Gear m) => m != null && Ri(m) >= Ri(g);
        static (int a, int d, int h) Base(Gear g) => g.pl > 0 || g.ba + g.bd + g.bh > 0 ? (g.ba, g.bd, g.bh) : (g.atk, g.def, g.hp);
        /// <summary>強化値 pl のときの能力（+1ごとに、もとの能力の10%）</summary>
        public static (int atk, int def, int hp) At(Gear g, int pl) { var b = Base(g); double k = 1 + pl * 0.1; return ((int)Math.Round(b.a * k), (int)Math.Round(b.d * k), (int)Math.Round(b.h * k)); }
        /// <summary>強化する。戻り値："ok"／"fail"（素材はなくなる。強化値は下がらない）／null（できない）</summary>
        public static string Enhance(string uid, string mat)
        {
            if (uid == null || mat == null || uid == mat || !Party.Gear.TryGetValue(uid, out var g) || !Party.Gear.TryGetValue(mat, out var m)) return null;
            if (Party.InUse(mat) || g.pl >= Max || Party.Coins < Cost(g)) return null;
            int rate = RateOf(g, m); Party.Coins -= Cost(g); Party.Gear.Remove(mat);
            if (Random.value * 100 >= rate) return "fail";
            var b = Base(g); g.ba = b.a; g.bd = b.d; g.bh = b.h; g.pl++;
            var n = At(g, g.pl); g.atk = n.atk; g.def = n.def; g.hp = n.hp;
            return "ok";
        }
        public static readonly Dictionary<string, int> MixCost = new Dictionary<string, int> { { "N", 100 }, { "R", 300 }, { "SR", 1000 } };
        /// <summary>合成に使う3つ（使っていない装備から、強化値とアイテムレベルの低いもの）</summary>
        public static List<Gear> MixPick(string rar) => Party.Gear.Values.Where(g => g.rar == rar && !Party.InUse(g.uid)).OrderBy(g => g.pl).ThenBy(g => g.ilv).Take(3).ToList();
        public static int Free(string rar) => Party.Gear.Values.Count(g => g.rar == rar && !Party.InUse(g.uid));
        public static Gear Mix(string rar)
        {
            var ks = MixPick(rar);
            if (ks.Count < 3 || !MixCost.TryGetValue(rar, out var c) || Party.Coins < c) return null;
            int ilv = ks.Max(g => g.ilv); Party.Coins -= c;
            foreach (var g in ks) Party.Gear.Remove(g.uid);
            return Dungeon.GearRoll(ilv, 0, false, true, Dungeon.RarIndex(rar) + 1);
        }
        public static int Price(Gear g) => (int)Math.Round((20 + g.ilv * 6) * new[] { 1, 2, 5, 14, 40 }[Math.Max(0, Dungeon.RarIndex(g.rar))] * (1 + g.pl * 0.3));
    }

    /// <summary>無限の回廊（やりこみダンジョン。1層＝扉4部屋＋ボス。深いほど敵が強く、報酬も増える）。ブラウザ版の infInit / infLv / infSrc と同じ</summary>
    public static class Inf
    {
        public const int Id = 18;
        static readonly int[] Order = { 1, 2, 3, 4, 17, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16 };   // 3層ごとに、どのダンジョンの魔物が出るか
        const string Key = "sereness.inf";
        public static Action<int, string> GemHook;   // ジェムを渡す（Unity では Profile.AddGems）
        public static int Cur { get => Get(0, 1); set => Set(value, Best); }
        public static int Best { get => Get(1, 0); set => Set(Cur, value); }
        static int Get(int i, int def) { var a = PlayerPrefs.GetString(Key, "").Split('|'); return a.Length > i && int.TryParse(a[i], out var v) ? v : def; }
        static void Set(int cur, int best) { PlayerPrefs.SetString(Key, cur + "|" + best); PlayerPrefs.Save(); }
        public static void Reset() { PlayerPrefs.SetString(Key, ""); applied = -1; }
        public static int Lv(int f) => Math.Min(990, 2 + f * 3);
        public static int BossLv(int f) => Math.Min(999, Lv(f) + 6);
        public static object Src(int f) { int id = Order[((f - 1) / 3) % Order.Length]; return Db.Areas.FirstOrDefault(a => J.I(a, "id") == id); }
        public static string SrcName(int f) => J.S(Src(f), "name");
        static int applied = -1;
        /// <summary>いまの層に合わせて、エリア18のデータ（敵・レベル・ボス・報酬）を書きかえる</summary>
        public static void Apply(bool force = false)
        {
            int f = Cur; if (!force && applied == f) return;
            var A = J.O(Db.Areas.FirstOrDefault(a => J.I(a, "id") == Id)); var S = Src(f); if (A == null || S == null) return;
            applied = f; int l = Lv(f);
            A["lv"] = new List<object> { (double)l, (double)(l + 3) };
            A["foes"] = J.L(J.G(S, "foes")); A["strong"] = J.L(J.G(S, "strong")); A["bg"] = J.S(S, "bg");
            A["bosses"] = J.L(J.G(S, "bosses")).Select(b => (object)new Dictionary<string, object> { { "cid", J.S(b, "cid") }, { "lv", (double)BossLv(f) } }).ToList();
            A["reward"] = (double)(300 + f * 120);
            A.Remove("hidden");
        }
        /// <summary>ボスを倒した：最高記録・5層ごとにSR以上の装備・10層ごとに初回ジェム。次の層へ</summary>
        public static List<string> Cleared()
        {
            var o = new List<string>(); int f = Cur; bool first = f > Best;
            if (f % 5 == 0) { var g = Dungeon.GearMin(Lv(f) + 4, 1.5, f >= 30, 2, 4); o.Add($"装備「{g.rar} {g.nm}」"); }
            if (f % 10 == 0 && first) { int gm = 100 + f * 2; GemHook?.Invoke(gm, $"無限の回廊 第{f}層"); o.Add($"ジェム{gm}"); }
            o.Add(first ? $"最高到達 第{f}層！" : $"第{f}層クリア");
            Set(f + 1, first ? f : Best); Apply();
            return o;
        }
        /// <summary>入れる層（続き・第1層・10層ごとのチェックポイント 11, 21, …）</summary>
        public static List<int> Starts()
        {
            var l = new List<int> { Cur }; if (Cur > 1) l.Add(1);
            for (int f = 11; f <= Best + 1; f += 10) if (!l.Contains(f)) l.Add(f);
            return l;
        }
    }
}

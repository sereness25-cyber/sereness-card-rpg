// ドラフト戦：3枚から1枚選ぶ（2枚入る）×20回で40枚のデッキ → CPUと最大3連戦 → 勝ち数で報酬。ブラウザ版の drStart / drPick / drBattle / draftHTML と同じ決まり
using System;
using System.Collections.Generic;
using System.Linq;
using Sereness.Tcg;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Sereness
{
    public static class Draft
    {
        public const int Price = 500, Picks = 20, Games = 3;
        static readonly (string r, int w)[] Rate = { ("N", 50), ("R", 30), ("SR", 13), ("SSR", 6), ("UR", 1) };
        public static readonly List<(string k, int v, string s)>[] Rew =   // 勝ち数ごとの報酬
        {
            new List<(string, int, string)> { ("coin", 100, null) }, new List<(string, int, string)> { ("coin", 400, null) },
            new List<(string, int, string)> { ("coin", 900, null), ("ticket", 1, null) }, new List<(string, int, string)> { ("coin", 2000, null), ("ticket", 2, null), ("gem", 100, null) },
        };
        static readonly string[] Themes = { "control", "aggro", "rush", "equip", "heal", "support", "magic" };

        // 状態：st＝""（していない）/pick/battle/done/claimed
        public static string St = ""; public static List<string> List = new List<string>(), Offer = new List<string>(), Opp = new List<string>(); public static int Wins, Round;
        const string Key = "sereness.draft";
        static bool loaded;
        public static int Best { get => PlayerPrefs.GetInt("sereness.drBest", -1); set { PlayerPrefs.SetInt("sereness.drBest", value); PlayerPrefs.Save(); } }
        static List<string> Csv(string s) => s.Split(',').Where(x => x.Length > 0).ToList();
        public static void Load()
        {
            if (loaded) return; loaded = true;
            var a = PlayerPrefs.GetString(Key, "").Split('|'); if (a.Length < 6) return;
            St = a[0]; List = Csv(a[1]); Offer = Csv(a[2]); Opp = Csv(a[3]); int.TryParse(a[4], out Wins); int.TryParse(a[5], out Round);
        }
        static void Save() { PlayerPrefs.SetString(Key, $"{St}|{string.Join(",", List)}|{string.Join(",", Offer)}|{string.Join(",", Opp)}|{Wins}|{Round}"); PlayerPrefs.Save(); }

        /// <summary>1回分の候補3枚（同じ名前は3枚までなので、すでに2枚以上ある名前は出さない）</summary>
        static List<string> MakeOffer() => MakeOffer(List);
        static List<string> MakeOffer(List<string> list)
        {
            var nc = new Dictionary<string, int>(); foreach (var id in list) { var n = CardDef.Of(id).name; nc[n] = (nc.TryGetValue(n, out var c) ? c : 0) + 1; }
            var pool = CardDef.All.Values.Where(d => d.type != "evolution" && d.type != "cost" && d.pack != "none" && d.Ready && (nc.TryGetValue(d.name, out var c) ? c : 0) <= Rule.CopyMax - 2).ToList();
            var o = new List<string>();
            for (int t = 0; t < 200 && o.Count < 3; t++)
            {
                double x = Random.value * 100; string rar = "N"; foreach (var (r, w) in Rate) { x -= w; if (x < 0) { rar = r; break; } }
                var L = pool.Where(d => d.rarity == rar && !o.Any(id => CardDef.Of(id).name == d.name)).ToList(); if (L.Count == 0) continue;
                o.Add(L[Random.Range(0, L.Count)].id);
            }
            return o;
        }
        public static bool Start()
        {
            Load(); if (Party.Coins < Price) return false;
            Party.Coins -= Price; St = "pick"; List.Clear(); Wins = 0; Round = 0;
            Opp = Enumerable.Range(0, Games).Select(_ => Themes[Random.Range(0, Themes.Length)]).ToList();
            Offer = MakeOffer(); Save(); return true;
        }
        public static void Pick(string id)
        {
            if (St != "pick" || !Offer.Contains(id)) return;
            List.Add(id); List.Add(id);
            if (List.Count >= Picks * 2) { St = "battle"; Offer.Clear(); } else Offer = MakeOffer();
            Save();
        }
        /// <summary>進化デッキ：進化元がデッキにある進化カード（最大5枚）</summary>
        public static List<string> Evo(List<string> list)
        {
            var evo = new List<string>();
            for (int pass = 0; pass < 3; pass++)
                foreach (var d in CardDef.All.Values)
                    if (d.type == "evolution" && !evo.Contains(d.id) && evo.Count < Rule.EvoMax && d.from.Any(f => list.Contains(f) || evo.Contains(f))) evo.Add(d.id);
            return evo;
        }
        /// <summary>CPUがよいと思うカード（レア度が高い・コストのわりに強いキャラ）</summary>
        public static double Score(CardDef d) => Array.IndexOf(new[] { "N", "R", "SR", "SSR", "UR" }, d.rarity) * 3 + (d.IsChar ? (d.atk + d.hp) / (double)Math.Max(1, d.cost) : 2);
        /// <summary>相手のデッキ：相手も同じようにドラフトで組む（2戦目・3戦目は選び方がうまくなる）</summary>
        public static List<string> OppDeck()
        {
            double skill = new[] { 0.0, 0.5, 1.0 }[Math.Min(Round, 2)]; var l = new List<string>();
            while (l.Count < Picks * 2)
            {
                var o = MakeOffer(l); if (o.Count == 0) break;
                var id = Random.value < skill ? o.OrderByDescending(x => Score(CardDef.Of(x))).First() : o[Random.Range(0, o.Count)];
                l.Add(id); l.Add(id);
            }
            return l;
        }
        public static string OppName => new[] { "1戦目の相手は気まぐれに選ぶ", "2戦目の相手はわりと上手に選ぶ", "3戦目の相手はとても上手に選ぶ" }[Math.Min(Round, 2)];
        /// <summary>1試合の結果（w＝勝った方 0/1/-1）</summary>
        public static void Result(int w)
        {
            if (St != "battle") return;
            if (w == 0) Wins++;
            Round++;
            if (w != 0 || Round >= Games) { St = "done"; Best = Math.Max(Best, Wins); }
            Save();
        }
        public static List<(string k, int v, string s)> Claim()
        {
            if (St != "done") return null;
            var r = Rew[Wins]; Profile.Grant(r, "ドラフト戦"); St = "claimed"; Save(); return r;
        }
    }

    public partial class App
    {
        string drSel, drMsg; int drLastW, drGot, drExp; Vector2 drScroll;

        void DraftStart() { Draft.Load(); drSel = null; PlayBgm("select"); Go("draft"); }

        void DraftBattle()
        {
            Draft.Load(); if (Draft.St != "battle") return;
            Game.MyEvo = Draft.Evo(Draft.List); Cpu.SkipPlay = Cpu.SkipAtk = 0;
            int g = Draft.Round;
            StartTcg($"ドラフト戦 {g + 1}戦目\n相手もドラフトで組んだデッキ", Profile.Name, Draft.List.ToList(), $"ドラフト{g + 1}戦目", Draft.OppDeck(), w =>
            {
                if (Draft.St == "battle" && Draft.Round == g) Draft.Result(w);   // 「最初から」でやり直しても1回だけ記録
                drLastW = w; drGot = w == 0 ? FcWinCoin : FcLoseCoin; Party.Coins += drGot; drExp = Profile.BattleExp("cpu", w);
                PlayBgm("select"); Go("drover");
            });
        }

        void RewRow(Rect r, int highlight)
        {
            float w = (r.width - 3 * 6) / 4;
            for (int i = 0; i < Draft.Rew.Length; i++)
            {
                var b = new Rect(r.x + i * (w + 6), r.y, w, r.height);
                Ui.Box(b, i == highlight ? new Color(0.62f, 0.32f, 0.85f, 0.55f) : new Color(1, 1, 1, 0.05f), i == highlight ? Ui.Gold2 : new Color(Ui.Gold.r, Ui.Gold.g, Ui.Gold.b, 0.4f), 1);
                Ui.Text(new Rect(b.x, b.y + 2, b.width, 18), $"{i}勝", 13, Ui.Gold2, TextAnchor.MiddleCenter, false);
                Ui.Text(new Rect(b.x + 2, b.y + 20, b.width - 4, b.height - 22), string.Join("\n", Draft.Rew[i].Select(RwShort)), 10, Color.white, TextAnchor.UpperCenter, false);
            }
        }

        /// <summary>デッキの中身（コスト順・同じカードはまとめる）とコストの山</summary>
        void DraftList(Rect r)
        {
            var g = Draft.List.GroupBy(x => x).Select(x => (d: CardDef.Of(x.Key), n: x.Count())).OrderBy(x => x.d.cost).ThenBy(x => x.d.id).ToList();
            // コストの山
            var cv = new int[8]; foreach (var id in Draft.List) cv[Mathf.Clamp(CardDef.Of(id).cost, 1, 7)]++;
            int mx = Mathf.Max(1, cv.Max()); float cw = r.width / 7, chh = 50;
            for (int k = 1; k <= 7; k++)
            {
                var b = new Rect(r.x + (k - 1) * cw + 3, r.y, cw - 6, chh);
                float h = (chh - 30) * cv[k] / mx; Ui.Fill(new Rect(b.x + 4, b.y + 16 + (chh - 30) - h, b.width - 8, h), new Color(0.75f, 0.5f, 1f, 0.8f));
                Ui.Text(new Rect(b.x, b.y, b.width, 16), cv[k].ToString(), 10, Color.white, TextAnchor.MiddleCenter, false);
                Ui.Text(new Rect(b.x, b.yMax - 14, b.width, 14), k + (k == 7 ? "+" : ""), 9, new Color(1, 1, 1, 0.6f), TextAnchor.MiddleCenter, false);
            }
            var lr = new Rect(r.x, r.y + chh + 6, r.width, r.height - chh - 6); float rh = 22;
            drScroll = Ui.Scroll(lr, drScroll, new Rect(0, 0, lr.width - 18, g.Count * rh));
            for (int i = 0; i < g.Count; i++)
            {
                var (d, n) = g[i]; var rr = new Rect(0, i * rh, lr.width - 18, rh - 2);
                Ui.Fill(rr, new Color(1, 1, 1, 0.04f));
                Ui.Text(new Rect(rr.x + 4, rr.y, 24, rh), d.cost.ToString(), 11, Ui.Gold2, TextAnchor.MiddleCenter, false);
                Ui.Text(new Rect(rr.x + 30, rr.y, rr.width - 70, rh), d.name, 11, RarityColor(d.rarity), TextAnchor.MiddleLeft, false);
                Ui.Text(new Rect(rr.xMax - 36, rr.y, 32, rh), "×" + n, 11, Color.white, TextAnchor.MiddleRight, false);
            }
            GUI.EndScrollView();
        }

        void DraftGUI()
        {
            float W = Ui.W, H = Ui.H; Draft.Load();
            Ui.Fill(new Rect(0, 0, W, H), new Color(0.07f, 0.05f, 0.13f));
            var st = Draft.St;
            if (drMsg != null)
            {
                Dialog(out var inner, "ドラフト戦の報酬");
                Ui.Text(new Rect(inner.x, inner.y + 10, inner.width, 80), drMsg, 18, Ui.Gold2, TextAnchor.MiddleCenter, false);
                if (Ui.Button(new Rect(inner.x, inner.yMax - 46, inner.width, 42), "OK", 15)) drMsg = null;
                return;
            }
            if (st == "" || st == "claimed")
            {
                TopBar("ドラフト戦", "title"); CoinChip(new Rect(W - 150, 10, 140, 30));
                var box = new Rect(W / 2 - 330, 64, 660, H - 80);
                Ui.Box(box, new Color(0.1f, 0.07f, 0.17f, 0.95f), new Color(Ui.Gold.r, Ui.Gold.g, Ui.Gold.b, 0.5f), 1);
                float x = box.x + 20, w = box.width - 40, yy = box.y + 14;
                Ui.Text(new Rect(x, yy, w, 26), "ドラフト戦のあそびかた", 17, Ui.Gold2, TextAnchor.MiddleLeft); yy += 32;
                Ui.Text(new Rect(x, yy, w, 96), $"① 3枚のカードから1枚を選ぶと、そのカードが2枚デッキに入ります。これを{Draft.Picks}回くりかえして40枚のデッキを作ります（持っていないカードも使えます）。\n② 作ったデッキでCPUと最大{Draft.Games}連戦（相手もドラフトでデッキを組み、だんだん上手になります）。負けたらそこで終わりです。\n③ 勝った数に応じて報酬がもらえます。", 12, new Color(1, 1, 1, 0.85f)); yy += 100;
                RewRow(new Rect(x, yy, w, 74), -1); yy += 84;
                Ui.Text(new Rect(x, yy, w, 22), "これまでの最高：" + (Draft.Best >= 0 ? $"{Draft.Best}勝" : "まだなし"), 12, new Color(1, 1, 1, 0.7f), TextAnchor.MiddleLeft, false);
                if (Ui.Button(new Rect(x, box.yMax - 66, w, 50), $"はじめる（{Draft.Price}コイン）", 17, new Color(0.62f, 0.32f, 0.85f), Party.Coins >= Draft.Price)) { if (Draft.Start()) { drSel = null; Sfx.Play("fx"); } }
                return;
            }
            if (st == "pick")
            {
                TopBar($"ドラフト戦　{Draft.List.Count / 2 + 1} / {Draft.Picks} 枚目", "title");
                float lw = W * 0.66f, rx = lw + 20, rw = W - rx - 12;
                Ui.Text(new Rect(12, 52, lw, 22), "1枚選んでください（2枚入ります）", 14, Ui.Gold2, TextAnchor.MiddleCenter, false);
                float ch = Mathf.Min(H - 190, (lw - 60) / 3 * 1.4f), cw = ch / 1.4f, gap = 18, x0 = 12 + (lw - (cw * 3 + gap * 2)) / 2, cy = 82;
                for (int i = 0; i < Draft.Offer.Count; i++)
                {
                    var id = Draft.Offer[i]; var d = CardDef.Of(id); var r = new Rect(x0 + i * (cw + gap), cy - (id == drSel ? 6 : 0), cw, ch);
                    DrawCard(r, d, null, 0, false, id == drSel);
                    if (Ui.Hit(r)) { drSel = id; Sfx.Play("click"); }
                }
                var sd = drSel != null && Draft.Offer.Contains(drSel) ? CardDef.Of(drSel) : null;
                float ty = cy + ch + 8;
                Ui.Text(new Rect(12, ty, lw, 44), sd == null ? "カードを押して選んでください" : $"<b>{sd.name}</b>　<size=11>{sd.text}</size>", 12, Color.white, TextAnchor.UpperCenter, false);
                if (Ui.Button(new Rect(12 + lw / 2 - 150, H - 58, 300, 48), "このカードにする", 17, new Color(0.62f, 0.32f, 0.85f), sd != null)) { Draft.Pick(drSel); drSel = null; Sfx.Play("fx"); }
                Ui.Text(new Rect(rx, 52, rw, 20), $"デッキ {Draft.List.Count} / 40 枚", 13, Ui.Gold2, TextAnchor.MiddleLeft, false);
                DraftList(new Rect(rx, 76, rw, H - 88));
                return;
            }
            // battle / done
            TopBar("ドラフト戦", "title"); CoinChip(new Rect(W - 150, 10, 140, 30));
            float lx = 14, lw2 = W * 0.36f;
            Ui.Text(new Rect(lx, 52, lw2, 20), "できたデッキ（40枚）", 13, Ui.Gold2, TextAnchor.MiddleLeft, false);
            DraftList(new Rect(lx, 76, lw2, H - 88));
            float px = lx + lw2 + 20, pw = W - px - 14, y = 60;
            if (st == "battle")
            {
                Ui.Text(new Rect(px, y, pw, 34), $"いま {Draft.Wins}勝　次は {Draft.Round + 1}戦目", 22, Color.white, TextAnchor.MiddleLeft); y += 40;
                Ui.Text(new Rect(px, y, pw, 22), $"相手もドラフトで組んだデッキ（{Draft.OppName}）。負けたらそこで終わり", 12, new Color(1, 1, 1, 0.75f), TextAnchor.MiddleLeft, false); y += 34;
                RewRow(new Rect(px, y, pw, 80), Draft.Wins); y += 96;
                if (Ui.Button(new Rect(px, y, pw, 56), $"{Draft.Round + 1}戦目へ", 19, new Color(0.75f, 0.2f, 0.3f))) DraftBattle();
            }
            else
            {
                Ui.Text(new Rect(px, y, pw, 40), $"ドラフト戦おわり：{Draft.Wins}勝", 26, Ui.Gold2, TextAnchor.MiddleLeft); y += 50;
                RewRow(new Rect(px, y, pw, 80), Draft.Wins); y += 96;
                Ui.Text(new Rect(px, y, pw, 26), "報酬：" + string.Join("、", Draft.Rew[Draft.Wins].Select(Profile.RewardText)), 14, Color.white, TextAnchor.MiddleLeft, false); y += 36;
                if (Ui.Button(new Rect(px, y, pw, 56), "報酬を受け取る", 19, new Color(0.8f, 0.55f, 0.15f))) { var r = Draft.Claim(); if (r != null) { drMsg = string.Join("\n", r.Select(Profile.RewardText)); Sfx.Play("fx"); } }
            }
        }

        void DraftOverGUI()
        {
            float W = Ui.W, H = Ui.H;
            Ui.Fill(new Rect(0, 0, W, H), new Color(0.08f, 0.04f, 0.14f));
            Ui.Text(new Rect(0, H * 0.12f, W, 26), $"ドラフト戦 {Mathf.Max(1, Draft.Round)}戦目の結果", 14, Ui.Gold2, TextAnchor.MiddleCenter, false);
            Ui.Text(new Rect(0, H * 0.12f + 28, W, 70), drLastW == 0 ? "勝利！" : drLastW == 1 ? "敗北…" : "引き分け", 52, drLastW == 0 ? Ui.Gold2 : Color.white, TextAnchor.MiddleCenter);
            Ui.Text(new Rect(0, H * 0.12f + 104, W, 26), Draft.St == "done" ? $"いま {Draft.Wins}勝（ドラフト戦おわり）" : $"いま {Draft.Wins}勝　次は {Draft.Round + 1}戦目", 17, Color.white, TextAnchor.MiddleCenter, false);
            Ui.Text(new Rect(0, H * 0.12f + 136, W, 28), $"+{drGot} コイン獲得！（所持 {Party.Coins} コイン）　⭐ +{drExp} EXP（Lv.{Profile.Lv}）", 15, Ui.Gold2, TextAnchor.MiddleCenter, false);
            float bw = 280, by = H - 90;
            if (Draft.St == "done") { if (Ui.Button(new Rect(W / 2 - bw / 2, by, bw, 52), "結果と報酬へ", 15, new Color(0.62f, 0.32f, 0.85f))) Go("draft"); }
            else
            {
                if (Ui.Button(new Rect(W / 2 - bw - 6, by, bw, 52), $"{Draft.Round + 1}戦目へ", 15, new Color(0.75f, 0.2f, 0.3f))) { DraftBattle(); return; }
                if (Ui.Button(new Rect(W / 2 + 6, by, bw, 52), "ドラフト画面へ", 15, new Color(0.3f, 0.3f, 0.45f))) Go("draft");
            }
        }
    }
}

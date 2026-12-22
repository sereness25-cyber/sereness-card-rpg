// プロフィール（名前・レベル・経験値・ジェム・称号・アイコン）、レベル報酬ロード、「LEVEL UP!」の窓
using System.Linq;
using UnityEngine;

namespace Sereness
{
    public partial class App
    {
        int pfIconInfo = -1; Vector2 pfScroll; bool pfGemLog;

        static Texture2D IconTex(int i) => Img.Get("st/av" + Mathf.Max(0, i));
        void ProfileStart() { pfIconInfo = -1; pfScroll = Vector2.zero; Go("profile"); }

        // 左上などに出す、レベルとジェムの札
        void LvChip(Rect r)
        {
            Ui.Box(r, new Color(0.1f, 0.06f, 0.18f, 0.9f), new Color(1, 1, 1, 0.3f), 1);
            Ui.Text(new Rect(r.x + 8, r.y, r.width - 16, r.height * 0.62f), $"Lv.<b>{Profile.Lv}</b>", 13, Color.white, TextAnchor.MiddleLeft, false);
            var bar = new Rect(r.x + 8, r.yMax - 9, r.width - 16, 4);
            Ui.Fill(bar, new Color(1, 1, 1, 0.15f));
            Ui.Fill(new Rect(bar.x, bar.y, bar.width * ExpRate(), bar.height), Ui.Gold);
        }
        void GemChip(Rect r)
        {
            Ui.Box(r, new Color(0.23f, 0.16f, 0.42f, 0.95f), new Color(0.66f, 0.55f, 1f), 1);
            Ui.Text(r, $"◆ <b>{Profile.Gems:N0}</b> ジェム", 12, new Color(0.91f, 0.86f, 1f), TextAnchor.MiddleCenter, false);
        }
        static float ExpRate() => Profile.Lv >= Profile.LvCap ? 1 : Mathf.Clamp01(Profile.Exp / (float)Profile.Need(Profile.Lv));
        static string ExpLine() => Profile.Lv >= Profile.LvCap ? "最大レベルです" : $"EXP {Profile.Exp} / {Profile.Need(Profile.Lv)}（次のレベルまで {Profile.Need(Profile.Lv) - Profile.Exp}）";

        // ---- プロフィール ----
        void ProfileGUI()
        {
            float W = Ui.W, H = Ui.H; bool over = pfIconInfo >= 0; Ui.Block = over;
            Ui.Fill(new Rect(0, 0, W, H), new Color(0.13f, 0.07f, 0.2f));
            if (Ui.Button(new Rect(8, 8, 80, 30), "◀ 戻る", 12, new Color(0.22f, 0.12f, 0.32f))) { Go("title"); return; }
            Ui.Text(new Rect(W / 2 - 150, 4, 300, 38), "プロフィール", 22, Ui.Gold2, TextAnchor.MiddleCenter, false);

            // 左：名前・レベルなど
            var lp = new Rect(12, 50, 380, H - 60);
            Ui.Box(lp, new Color(0.09f, 0.05f, 0.14f), new Color(Ui.Gold.r, Ui.Gold.g, Ui.Gold.b, 0.5f), 1);
            var av = new Rect(lp.x + 12, lp.y + 12, 96, 96);
            Ui.Box(av, new Color(0.15f, 0.1f, 0.25f), Ui.Gold, 2);
            Ui.Cover(new Rect(av.x + 3, av.y + 3, av.width - 6, av.height - 6), IconTex(Profile.Avatar));
            float tx = av.xMax + 12, tw = lp.xMax - tx - 12;
            Ui.Box(new Rect(tx, av.y, tw, 30), new Color(0.12f, 0.06f, 0.18f), new Color(1, 1, 1, 0.3f), 1);
            var nm = GUI.TextField(new Rect(tx + 6, av.y + 4, tw - 12, 22), Profile.Name, 12, SmallField());
            if (nm != Profile.Name) Profile.Name = nm;
            Ui.Text(new Rect(tx, av.y + 34, tw, 30), $"Lv.<size=24><b>{Profile.Lv}</b></size> / {Profile.LvCap}", 13, Color.white, TextAnchor.MiddleLeft, false);
            Ui.Fill(new Rect(tx, av.y + 70, tw, 8), new Color(1, 1, 1, 0.15f));
            Ui.Fill(new Rect(tx, av.y + 70, tw * ExpRate(), 8), Ui.Gold);
            float y = av.yMax + 10;
            Ui.Text(new Rect(lp.x + 12, y, lp.width - 24, 34), ExpLine() + $"\n累計 {Profile.TotalExp:N0} EXP", 11, new Color(1, 1, 1, 0.8f)); y += 40;
            GemChip(new Rect(lp.x + 12, y, 170, 30)); CoinChip(new Rect(lp.x + 190, y, 170, 30)); y += 40;
            var ti = Profile.Titles;
            Ui.Text(new Rect(lp.x + 12, y, lp.width - 24, 40), $"称号：{(ti.Count > 0 ? string.Join("、", ti) : "なし")}\nフリーマッチ {FcWin}勝{FcLose}敗" + (FcWin + FcLose > 0 ? $"（勝率{Mathf.RoundToInt(FcWin * 100f / (FcWin + FcLose))}%）" : ""), 11, Color.white); y += 46;
            if (Ui.Button(new Rect(lp.x + 12, y, lp.width - 24, 42), "レベル報酬ロード", 15, new Color(0.62f, 0.32f, 0.85f))) { pfScroll = Vector2.zero; Go("lvroad"); return; }
            y += 50;
            if (Ui.Button(new Rect(lp.x + 12, y, lp.width - 24, 30), pfGemLog ? "ジェム履歴を閉じる" : "ジェム履歴を見る", 11, new Color(0.22f, 0.12f, 0.32f))) pfGemLog = !pfGemLog;
            y += 34;
            if (pfGemLog)
            {
                var log = Profile.GemLog; log.Reverse();
                if (log.Count == 0) Ui.Text(new Rect(lp.x + 12, y, lp.width - 24, 20), "まだ履歴はありません", 11, new Color(1, 1, 1, 0.6f), TextAnchor.MiddleLeft, false);
                foreach (var g in log.Take(Mathf.FloorToInt((lp.yMax - y - 6) / 18)))
                {
                    Ui.Text(new Rect(lp.x + 12, y, lp.width - 90, 18), $"{g.day} {g.why}", 10, new Color(1, 1, 1, 0.8f), TextAnchor.MiddleLeft, false);
                    Ui.Text(new Rect(lp.xMax - 90, y, 78, 18), (g.n > 0 ? "+" : "") + g.n.ToString("N0"), 11, g.n < 0 ? new Color(1f, 0.6f, 0.6f) : Ui.Gold2, TextAnchor.MiddleRight, false);
                    y += 18;
                }
            }

            // 右：アイコン
            var rp = new Rect(lp.xMax + 12, 50, W - lp.xMax - 24, H - 60);
            Ui.Box(rp, new Color(0.09f, 0.05f, 0.14f), new Color(Ui.Gold.r, Ui.Gold.g, Ui.Gold.b, 0.5f), 1);
            int ownN = Enumerable.Range(0, Profile.IconCount).Count(Profile.HasIcon);
            Ui.Text(new Rect(rp.x + 10, rp.y + 4, rp.width - 20, 22), $"キャラクターアイコン　<size=10><color=#ffffffaa>所持 {ownN}/{Profile.IconCount}・押すと設定します。暗いアイコンは押すと入手条件が見られます</color></size>", 13, Ui.Gold2, TextAnchor.MiddleLeft, false);
            var ga = new Rect(rp.x + 6, rp.y + 30, rp.width - 12, rp.height - 36);
            int cols = 9; float gap = 6, cw = (ga.width - 18 - gap * (cols - 1)) / cols;
            var order = Enumerable.Range(0, Profile.IconCount).OrderBy(i => Profile.HasIcon(i) ? 0 : 1).ThenBy(i => i).ToList();
            pfScroll = GUI.BeginScrollView(ga, pfScroll, new Rect(0, 0, ga.width - 18, Mathf.Ceil(order.Count / (float)cols) * (cw + gap)));
            for (int k = 0; k < order.Count; k++)
            {
                int i = order[k]; bool has = Profile.HasIcon(i), on = Profile.Avatar == i || (Profile.Avatar < 0 && i == 0);
                var r = new Rect((k % cols) * (cw + gap), (k / cols) * (cw + gap), cw, cw);
                Ui.Box(r, new Color(0.15f, 0.1f, 0.25f), on ? new Color(1f, 0.85f, 0.4f) : new Color(1, 1, 1, 0.2f), on ? 2.5f : 1);
                var o = GUI.color; if (!has) GUI.color = new Color(0.25f, 0.25f, 0.3f);
                Ui.Cover(new Rect(r.x + 2, r.y + 2, r.width - 4, r.height - 4), IconTex(i));
                GUI.color = o;
                if (!over && GUI.Button(r, GUIContent.none, GUIStyle.none)) { if (has) Profile.Avatar = i; else pfIconInfo = i; }
            }
            GUI.EndScrollView();
            Ui.Block = false;

            if (pfIconInfo >= 0)
            {
                int i = pfIconInfo;
                Dialog(out var inner, $"キャラクター No.{i + 1}");
                Ui.Cover(new Rect(inner.center.x - 60, inner.y, 120, 120), IconTex(i));
                Ui.Text(new Rect(inner.x, inner.y + 128, inner.width, 24), "入手条件：" + Profile.IconCond(i), 13, Color.white, TextAnchor.MiddleCenter, false);
                float by = inner.yMax - 44;
                if (Profile.IconSrc(i) == "shop")
                {
                    bool can = Profile.Gems >= Profile.IconPrice;
                    Ui.Text(new Rect(inner.x, inner.y + 156, inner.width, 20), $"所持 ◆{Profile.Gems:N0}" + (can ? "" : "（ジェムが不足しています）"), 11, can ? Ui.Gold2 : new Color(1f, 0.7f, 0.6f), TextAnchor.MiddleCenter, false);
                    if (Ui.Button(new Rect(inner.x, by - 50, inner.width, 44), $"◆{Profile.IconPrice}で交換する", 15, new Color(0.62f, 0.32f, 0.85f), can))
                    { Profile.AddGems(-Profile.IconPrice, $"アイコン No.{i + 1}"); Profile.GrantIcon(i); Profile.Avatar = i; pfIconInfo = -1; }
                }
                if (Ui.Button(new Rect(inner.x, by, inner.width, 40), "閉じる", 13, new Color(0.3f, 0.3f, 0.45f))) pfIconInfo = -1;
            }
        }

        // ---- レベル報酬ロード ----
        void LvRoadGUI()
        {
            float W = Ui.W, H = Ui.H;
            Ui.Fill(new Rect(0, 0, W, H), new Color(0.13f, 0.07f, 0.2f));
            if (Ui.Button(new Rect(8, 8, 80, 30), "◀ 戻る", 12, new Color(0.22f, 0.12f, 0.32f))) { Go("profile"); return; }
            Ui.Text(new Rect(W / 2 - 150, 4, 300, 38), "レベル報酬ロード", 22, Ui.Gold2, TextAnchor.MiddleCenter, false);
            Ui.Text(new Rect(16, 46, 300, 26), $"現在 Lv.<b>{Profile.Lv}</b> ／ 最大 Lv.{Profile.LvCap}", 15, Color.white, TextAnchor.MiddleLeft, false);
            Ui.Fill(new Rect(320, 56, W - 340, 8), new Color(1, 1, 1, 0.15f)); Ui.Fill(new Rect(320, 56, (W - 340) * ExpRate(), 8), Ui.Gold);
            Ui.Text(new Rect(16, 72, W - 32, 18), ExpLine() + "　毎レベル：コイン ／ 5レベルごと：ジェム・カードパック ／ 10レベルごと：アイコン ／ Lv.50・Lv.100：特別報酬", 10, new Color(1, 1, 1, 0.7f), TextAnchor.MiddleLeft, false);
            var area = new Rect(12, 96, W - 24, H - 104);
            float rh = 46; var got = Profile.LvGot;
            pfScroll = GUI.BeginScrollView(area, pfScroll, new Rect(0, 0, area.width - 18, 99 * rh));
            int first = Mathf.Max(0, Mathf.FloorToInt(pfScroll.y / rh)), last = Mathf.Min(99, first + Mathf.CeilToInt(area.height / rh) + 1);
            for (int k = first; k < last; k++)
            {
                int lv = k + 2; bool g = got.Contains(lv), can = !g && Profile.Lv >= lv, sp = lv == 50 || lv == 100;
                var r = new Rect(0, k * rh, area.width - 18, rh - 4);
                Ui.Box(r, g ? new Color(0.1f, 0.22f, 0.16f) : can ? new Color(0.35f, 0.25f, 0.08f) : new Color(0.12f, 0.08f, 0.18f), sp ? Ui.Gold : new Color(1, 1, 1, 0.15f), sp ? 2 : 1);
                Ui.Text(new Rect(r.x + 10, r.y, 70, r.height), $"Lv.{lv}", 15, sp ? Ui.Gold2 : Color.white, TextAnchor.MiddleLeft, false);
                float cx = r.x + 84;
                foreach (var x in Profile.Rewards(lv))
                {
                    var t = Profile.RewardText(x); float cw = 26 + t.Length * 11;
                    var c = new Rect(cx, r.y + 8, cw, r.height - 16);
                    Ui.Box(c, x.k == "gem" || x.k == "premium" ? new Color(0.35f, 0.25f, 0.6f, 0.6f) : x.k == "icon" ? new Color(0.6f, 0.45f, 0.15f, 0.5f) : new Color(1, 1, 1, 0.08f), new Color(1, 1, 1, 0.2f), 1);
                    if (x.k == "icon") Ui.Cover(new Rect(c.x + 3, c.y + 2, c.height - 4, c.height - 4), IconTex(x.v));
                    Ui.Text(new Rect(c.x + (x.k == "icon" ? c.height : 6), c.y, c.width - 8, c.height), t, 10, Color.white, TextAnchor.MiddleLeft, false);
                    cx += cw + 6;
                }
                var st = new Rect(r.xMax - 130, r.y + 6, 120, r.height - 12);
                if (g) Ui.Text(st, "✓ 獲得済み", 12, new Color(0.6f, 1f, 0.75f), TextAnchor.MiddleCenter, false);
                else if (can) { if (Ui.Button(st, "受け取る", 12, new Color(0.75f, 0.2f, 0.3f))) Profile.Claim(lv); }
                else Ui.Text(st, $"Lv.{lv}で解放", 11, new Color(1, 1, 1, 0.5f), TextAnchor.MiddleCenter, false);
            }
            GUI.EndScrollView();
        }

        // ---- 「LEVEL UP!」（何レベル分もまとめて1枚で出す） ----
        void LvUpGUI()
        {
            var q = Profile.LvUps;
            int from = q.Min(u => u.lv) - 1, to = q.Max(u => u.lv);
            var sum = new System.Collections.Generic.Dictionary<string, int>(); var list = new System.Collections.Generic.List<(string k, int v, string s)>();
            foreach (var u in q) foreach (var x in u.r) { if (x.k == "icon" || x.k == "title") list.Add(x); else sum[x.k] = (sum.TryGetValue(x.k, out var n) ? n : 0) + x.v; }
            var all = new[] { "coin", "gem", "ticket", "premium" }.Where(sum.ContainsKey).Select(k => (k: k, v: sum[k], s: (string)null)).Concat(list).ToList();
            Dialog(out var inner, "LEVEL UP!");
            Ui.Text(new Rect(inner.x, inner.y, inner.width, 40), $"Lv.{from} → <b><size=30>Lv.{to}</size></b>", 18, Ui.Gold2, TextAnchor.MiddleCenter);
            float y = inner.y + 50;
            foreach (var x in all.Take(10))
            {
                if (x.k == "icon") Ui.Cover(new Rect(inner.center.x - 140, y, 24, 24), IconTex(x.v));
                Ui.Text(new Rect(inner.x, y, inner.width, 26), Profile.RewardText(x), 14, Color.white, TextAnchor.MiddleCenter, false); y += 28;
            }
            Ui.Text(new Rect(inner.x, inner.yMax - 72, inner.width, 20), Profile.Lv >= Profile.LvCap ? "最大レベルに到達しました" : $"次のレベルまで {Profile.Need(Profile.Lv) - Profile.Exp} EXP", 11, new Color(1, 1, 1, 0.7f), TextAnchor.MiddleCenter, false);
            if (Ui.Button(new Rect(inner.x, inner.yMax - 46, inner.width, 44), "受け取る", 16, new Color(0.75f, 0.2f, 0.3f))) q.Clear();
        }
    }
}

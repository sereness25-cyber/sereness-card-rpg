// 町の「鍛冶屋」：装備の強化（+1〜+10）と合成（同じレア度3つ → 1つ上のレア度）。ブラウザ版の forgeHTML と同じ
using System.Linq;
using UnityEngine;

namespace Sereness
{
    public partial class App
    {
        string fgMode = "up", fgT, fgM; Vector2 fgS1, fgS2;

        static string GearLine(Gear g) => $"<color=#{ColorHex(Dungeon.RarColor(g.rar))}>[{g.rar}] {g.Nm}</color>";

        void ForgeGUI(Rect bi)
        {
            float mw = Mathf.Min(220, (bi.width - 8) / 2);
            if (Ui.Button(new Rect(bi.x, bi.y, mw, 32), $"強化（+1〜+{Forge.Max}）", 12, fgMode == "up" ? new Color(0.62f, 0.32f, 0.85f) : new Color(0.25f, 0.22f, 0.35f))) fgMode = "up";
            if (Ui.Button(new Rect(bi.x + mw + 8, bi.y, mw, 32), "合成（3つ → 1つ上のレア度）", 12, fgMode == "mix" ? new Color(0.62f, 0.32f, 0.85f) : new Color(0.25f, 0.22f, 0.35f))) fgMode = "mix";
            var body = new Rect(bi.x, bi.y + 40, bi.width, bi.height - 40);
            if (fgMode == "mix") { ForgeMix(body); return; }

            // 左：強化する装備
            float cw = (body.width - 12) / 2, rh = 44;
            var lr = new Rect(body.x, body.y + 20, cw, body.height - 20);
            Ui.Text(new Rect(lr.x, body.y, cw, 18), "強化する装備を選ぶ", 11, Ui.Gold2, TextAnchor.MiddleLeft, false);
            var all = Party.Gear.Values.OrderByDescending(g => Dungeon.RarIndex(g.rar)).ThenByDescending(g => g.pl).ThenByDescending(g => g.ilv).ToList();
            if (all.Count == 0) Ui.Text(lr, "装備を持っていません。ダンジョンや武具屋で手に入ります。", 12, new Color(1, 1, 1, 0.6f), TextAnchor.MiddleCenter);
            fgS1 = Ui.Scroll(lr, fgS1, new Rect(0, 0, lr.width - 18, all.Count * rh));
            for (int i = 0; i < all.Count; i++)
            {
                var g = all[i]; var r = new Rect(0, i * rh, lr.width - 18, rh - 4);
                Ui.Fill(r, g.uid == fgT ? new Color(0.62f, 0.32f, 0.85f, 0.45f) : new Color(1, 1, 1, 0.05f));
                Ui.Text(new Rect(r.x + 8, r.y + 2, r.width - 12, 20), GearLine(g) + (Party.InUse(g.uid) ? "　<size=10><color=#7fe0a0>装備中</color></size>" : ""), 12, Color.white, TextAnchor.MiddleLeft, false);
                Ui.Text(new Rect(r.x + 8, r.y + 21, r.width - 12, 16), Dungeon.GearStat(g), 10, new Color(1, 1, 1, 0.7f), TextAnchor.MiddleLeft, false);
                if (!Ui.Block && Ui.Hit(r)) { fgT = g.uid; fgM = null; fgS2 = Vector2.zero; Sfx.Play("click"); }
            }
            GUI.EndScrollView();

            // 右：くわしく・素材
            var rr = new Rect(body.x + cw + 12, body.y, cw, body.height);
            if (fgT == null || !Party.Gear.TryGetValue(fgT, out var t))
            {
                Ui.Text(rr, "左から装備を選んでください。\n素材にした装備はなくなります。+6からは失敗することがあります（失敗しても強化値は下がりません）。", 12, new Color(1, 1, 1, 0.7f), TextAnchor.MiddleCenter);
                return;
            }
            Gear m = fgM != null && fgM != fgT && Party.Gear.TryGetValue(fgM, out var mm) && !Party.InUse(fgM) ? mm : null;
            var top = new Rect(rr.x, rr.y, rr.width, 74); Ui.Box(top, new Color(1, 1, 1, 0.05f), new Color(Ui.Gold.r, Ui.Gold.g, Ui.Gold.b, 0.4f), 1);
            Ui.Text(new Rect(top.x + 8, top.y + 2, top.width - 16, 22), GearLine(t), 14, Color.white, TextAnchor.MiddleLeft, false);
            if (t.pl >= Forge.Max)
            {
                Ui.Text(new Rect(top.x + 8, top.y + 26, top.width - 16, 40), Dungeon.GearStat(t) + "\n<b>最大まで強化しました</b>", 11, Color.white, TextAnchor.UpperLeft, false);
                return;
            }
            var nx = Forge.At(t, t.pl + 1);
            string St(string l, int a, int b) => a > 0 || b > 0 ? $"{l} {a} → <color=#9fe8a8><b>{b}</b></color>　" : "";
            Ui.Text(new Rect(top.x + 8, top.y + 24, top.width - 16, 18), $"+{t.pl} → +{t.pl + 1}　" + St("攻", t.atk, nx.atk) + St("防", t.def, nx.def) + St("HP", t.hp, nx.hp), 11, Color.white, TextAnchor.MiddleLeft, false);
            Ui.Text(new Rect(top.x + 8, top.y + 44, top.width - 16, 26), $"費用 {Forge.Cost(t):N0}コイン　成功率 <b>{Forge.RateOf(t, m)}%</b>" + (Forge.Bonus(t, m) ? "<size=10>（同じレア度以上の素材 +15%）</size>" : ""), 11, Ui.Gold2, TextAnchor.MiddleLeft, false);
            Ui.Text(new Rect(rr.x, top.yMax + 4, rr.width, 18), "素材にする装備（使っていないもの）", 11, Ui.Gold2, TextAnchor.MiddleLeft, false);
            var mats = Party.Gear.Values.Where(g => g.uid != fgT && !Party.InUse(g.uid)).OrderBy(g => Dungeon.RarIndex(g.rar)).ThenBy(g => g.ilv).ToList();
            var ml = new Rect(rr.x, top.yMax + 24, rr.width, rr.yMax - top.yMax - 24 - 48);
            if (mats.Count == 0) Ui.Text(ml, "素材にできる装備がありません", 12, new Color(1, 1, 1, 0.6f), TextAnchor.MiddleCenter);
            fgS2 = Ui.Scroll(ml, fgS2, new Rect(0, 0, ml.width - 18, mats.Count * rh));
            for (int i = 0; i < mats.Count; i++)
            {
                var g = mats[i]; var r = new Rect(0, i * rh, ml.width - 18, rh - 4);
                Ui.Fill(r, g.uid == fgM ? new Color(0.85f, 0.55f, 0.2f, 0.45f) : new Color(1, 1, 1, 0.05f));
                Ui.Text(new Rect(r.x + 8, r.y + 2, r.width - 12, 20), GearLine(g), 12, Color.white, TextAnchor.MiddleLeft, false);
                Ui.Text(new Rect(r.x + 8, r.y + 21, r.width - 12, 16), Dungeon.GearStat(g), 10, new Color(1, 1, 1, 0.7f), TextAnchor.MiddleLeft, false);
                if (!Ui.Block && Ui.Hit(r)) { fgM = g.uid; Sfx.Play("click"); }
            }
            GUI.EndScrollView();
            if (Ui.Button(new Rect(rr.x, rr.yMax - 42, rr.width, 42), $"強化する（{Forge.Cost(t):N0}コイン）", 14, new Color(0.62f, 0.32f, 0.85f), m != null && Party.Coins >= Forge.Cost(t)))
            {
                var res = Forge.Enhance(fgT, m.uid); fgM = null;
                if (res == "ok") { Sfx.Play("fx"); TownMsg("強化成功！", GearLine(t) + $"\n<size=12>{Dungeon.GearStat(t)}</size>"); }
                else if (res == "fail") { Sfx.Play("hit"); TownMsg("強化失敗……", $"素材はなくなりましたが、{GearLine(t)} の強化値はそのままです。"); }
            }
        }

        void ForgeMix(Rect body)
        {
            Ui.Text(new Rect(body.x, body.y, body.width, 40), "「同じレア度の装備を3つくれれば、1つ上のレア度の装備に打ち直してやるぞ」\n<size=10>使っていない装備から、強化値とアイテムレベルの低いものを3つ使います。</size>", 12, Color.white);
            float y = body.y + 50;
            var rars = new[] { "N", "R", "SR" };
            for (int i = 0; i < rars.Length; i++)
            {
                var rar = rars[i]; var to = new[] { "R", "SR", "SSR" }[i]; var ks = Forge.MixPick(rar); int cost = Forge.MixCost[rar];
                var r = new Rect(body.x, y, body.width, 62); Ui.Fill(r, new Color(1, 1, 1, 0.05f));
                Ui.Text(new Rect(r.x + 10, r.y + 4, r.width - 180, 24), $"<color=#{ColorHex(Dungeon.RarColor(rar))}>[{rar}]</color> ×3 → <color=#{ColorHex(Dungeon.RarColor(to))}>[{to}]</color> ランダム装備", 14, Color.white, TextAnchor.MiddleLeft, false);
                Ui.Text(new Rect(r.x + 10, r.y + 30, r.width - 180, 28), $"使える[{rar}]：{Forge.Free(rar)}個" + (ks.Count > 0 ? "　素材：" + string.Join("、", ks.Select(g => g.Nm)) : ""), 10, new Color(1, 1, 1, 0.7f), TextAnchor.UpperLeft, false);
                if (Ui.Button(new Rect(r.xMax - 166, r.y + 12, 158, 38), $"{cost}コインで合成", 12, new Color(0.62f, 0.32f, 0.85f), ks.Count >= 3 && Party.Coins >= cost))
                {
                    var g = Forge.Mix(rar);
                    if (g != null) { Sfx.Play(Dungeon.RarIndex(g.rar) >= 3 ? "ur" : "fx"); TownMsg("合成", GearLine(g) + $"\n<size=12>{Dungeon.GearStat(g)}</size>\nができた！"); }
                }
                y += 70;
            }
        }
    }
}

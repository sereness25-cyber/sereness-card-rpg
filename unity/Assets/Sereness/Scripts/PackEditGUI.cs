// パック収録の編集（ブラウザ版の packEditHTML）：カードごとに、どのパックから出るかを選ぶ
using System.Collections.Generic;
using System.Linq;
using Sereness.Tcg;
using UnityEngine;

namespace Sereness
{
    public partial class App
    {
        string peF = "all", peQ = ""; Vector2 peScroll; bool peReset;

        void PackEditGUI()
        {
            float W = Ui.W, H = Ui.H;
            Ui.Fill(new Rect(0, 0, W, H), new Color(0.08f, 0.05f, 0.14f));
            Ui.Block = peReset;
            TopBar("パック収録の編集", "options");
            Ui.Text(new Rect(12, 48, W - 24, 34), "カードごとに、どのパックから出るかを選べます。「入れない」にしたカードはパックから出なくなります（持っているカードはそのまま）。設定はこの端末に保存されます。", 11, new Color(1, 1, 1, 0.75f));
            var packs = Collection.Packs.OrderBy(p => p.series).ToList();
            int Cnt(string id) => CardDef.All.Values.Count(d => d.pack == id);
            var chips = new List<(string v, string l)> { ("all", "すべて") };
            chips.AddRange(packs.Select(p => (p.id, $"第{p.series}弾（{Cnt(p.id)}）")));
            chips.Add(("none", $"入れない（{Cnt("none")}）")); chips.Add(("changed", "変更したカード"));
            float cx = 12;
            foreach (var c in chips)
            {
                float w = 30 + c.l.Length * 12;
                if (Ui.Button(new Rect(cx, 86, w, 28), c.l, 11, peF == c.v ? new Color(0.55f, 0.3f, 0.75f) : new Color(0.18f, 0.14f, 0.28f))) { peF = c.v; peScroll = Vector2.zero; }
                cx += w + 6;
            }
            var qr = new Rect(Mathf.Max(cx + 10, W - 230), 86, 218, 28);
            Ui.Box(qr, new Color(0.05f, 0.03f, 0.1f), new Color(1, 1, 1, 0.3f), 1);
            var q0 = peQ; peQ = GUI.TextField(new Rect(qr.x + 3, qr.y + 4, qr.width - 6, 20), peQ, 16, SmallField()); if (q0 != peQ) peScroll = Vector2.zero;
            if (peQ == "") Ui.Text(new Rect(qr.x + 6, qr.y, qr.width - 8, qr.height), "カード名で探す", 10, new Color(1, 1, 1, 0.35f), TextAnchor.MiddleLeft, false);

            var list = CardDef.All.Values.Where(d => (peF == "all" || d.pack == peF || (peF == "changed" && d.pack != d.basePack)) && (peQ == "" || d.name.Contains(peQ))).OrderBy(d => d.id).ToList();
            var area = new Rect(12, 122, W - 24, H - 180);
            float rh = 64; var opts = packs.Select(p => (p.id, $"第{p.series}弾")).Concat(new[] { ("none", "入れない") }).ToList();
            peScroll = GUI.BeginScrollView(area, peScroll, new Rect(0, 0, area.width - 18, Mathf.Max(1, list.Count) * rh));
            int i0 = Mathf.Max(0, (int)(peScroll.y / rh) - 1), i1 = Mathf.Min(list.Count, i0 + (int)(area.height / rh) + 3);
            for (int i = i0; i < i1; i++)
            {
                var d = list[i]; var r = new Rect(0, i * rh, area.width - 18, rh - 4);
                Ui.Box(r, new Color(0.12f, 0.08f, 0.2f), new Color(1, 1, 1, 0.12f), 1);
                DrawCard(new Rect(r.x + 4, r.y + 2, (rh - 8) / 1.45f, rh - 8), d);
                float nx = r.x + 4 + (rh - 8) / 1.45f + 10;
                Ui.Text(new Rect(nx, r.y + 6, 300, 22), $"<b>{d.name}</b>", 13, Color.white, TextAnchor.MiddleLeft, false);
                Ui.Text(new Rect(nx, r.y + 30, 300, 20), $"{d.id}・{d.rarity}・{TypeName(d)}" + (d.pack != d.basePack ? "・<color=#ffb3c9>変更済み</color>" : ""), 11, new Color(1, 1, 1, 0.7f), TextAnchor.MiddleLeft, false);
                float bw = 84, bx = r.xMax - opts.Count * (bw + 4) - 4;
                for (int k = 0; k < opts.Count; k++)
                    if (Ui.Button(new Rect(bx + k * (bw + 4), r.y + 14, bw, 30), opts[k].Item2, 11, d.pack == opts[k].Item1 ? new Color(0.55f, 0.3f, 0.75f) : new Color(0.18f, 0.14f, 0.28f)) && d.pack != opts[k].Item1)
                        CardDef.SetPack(d.id, opts[k].Item1);
            }
            GUI.EndScrollView();
            if (list.Count == 0) Ui.Text(area, "該当するカードがありません", 13, new Color(1, 1, 1, 0.6f), TextAnchor.MiddleCenter, false);
            if (Ui.Button(new Rect(12, H - 50, 260, 40), "すべて最初の設定に戻す", 13, new Color(0.3f, 0.3f, 0.45f))) peReset = true;
            Ui.Block = false;
            if (peReset)
            {
                Dialog(out var inner, "最初の設定に戻す");
                Ui.Text(new Rect(inner.x, inner.y, inner.width, 60), "パック収録をすべて最初の設定に戻しますか？", 14, Color.white);
                if (Ui.Button(new Rect(inner.x, inner.yMax - 96, inner.width, 42), "戻す", 15, new Color(0.75f, 0.2f, 0.3f))) { CardDef.ResetPacks(); peReset = false; }
                if (Ui.Button(new Rect(inner.x, inner.yMax - 46, inner.width, 42), "やめる", 14, new Color(0.3f, 0.3f, 0.45f))) peReset = false;
            }
        }
    }
}

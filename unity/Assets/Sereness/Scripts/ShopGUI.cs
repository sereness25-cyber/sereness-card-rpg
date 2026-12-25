// ショップ（パックを買う）と、パックを開ける画面
using System.Collections.Generic;
using System.Linq;
using Sereness.Tcg;
using UnityEngine;

namespace Sereness
{
    public partial class App
    {
        int shopI; PackInfo shopConfirm, shopRates; string shopMsg; float shopMsgT;
        bool shopGift;                                   // はじめてのプレゼントを知らせる
        OwnedPack opPack; List<bool> opNew; bool[] opFlip; float[] opT; float opShake; CardDef opZoom;

        void ShopStart()
        {
            shopGift = Collection.Init();
            shopConfirm = null; shopRates = null;
            Go("shop");
        }

        void CoinChip(Rect r)
        {
            Ui.Box(r, new Color(0.1f, 0.06f, 0.16f, 0.9f), Ui.Gold, 1);
            Ui.Text(r, $"コイン {Party.Coins:N0}", 12, Ui.Gold2, TextAnchor.MiddleCenter, false);
        }

        // ---- ショップ（左：パックの絵、右：説明とボタン） ----
        void ShopGUI()
        {
            bool over = shopConfirm != null || shopRates != null || shopGift; Ui.Block = over;
            TopBar("パックショップ", "title");
            CoinChip(new Rect(Ui.W - 150, 12, 140, 30));
            var P = Collection.Packs; shopI = Mathf.Clamp(shopI, 0, P.Length - 1); var pk = P[shopI];
            float lw = Ui.W * 0.46f, top = 52, ih = Ui.H - top - 40;
            if (Ui.Button(new Rect(12, top + ih / 2 - 30, 44, 60), "‹", 24, new Color(0.25f, 0.2f, 0.4f), shopI > 0)) shopI--;
            if (Ui.Button(new Rect(lw - 44, top + ih / 2 - 30, 44, 60), "›", 24, new Color(0.25f, 0.2f, 0.4f), shopI < P.Length - 1)) shopI++;
            float bob = Mathf.Sin(Time.time * 2f) * 4;
            Ui.Fit(new Rect(64, top + bob, lw - 116, ih), Img.Get(pk.img), false);
            for (int i = 0; i < P.Length; i++) Ui.Fill(new Rect(lw / 2 + 6 - P.Length * 9 + i * 18, Ui.H - 26, 10, 10), i == shopI ? Ui.Gold : new Color(1, 1, 1, 0.3f));
            // 右側
            float x = lw + 20, w = Ui.W - x - 30, y = top + 20;
            Ui.Text(new Rect(x, y, w, 20), $"第{pk.series}弾", 13, Ui.Gold2, TextAnchor.MiddleLeft, false); y += 22;
            Ui.Text(new Rect(x, y, w, 34), pk.name, 26, Color.white, TextAnchor.MiddleLeft, false); y += 36;
            if (pk.sub != null) { Ui.Text(new Rect(x, y, w, 20), $"〜{pk.sub}〜", 13, new Color(1, 1, 1, 0.75f), TextAnchor.MiddleLeft, false); y += 22; }
            Ui.Text(new Rect(x, y, w, 20), $"{pk.count}枚入り・収録{pk.Pool.Count}種", 13, new Color(1, 1, 1, 0.75f), TextAnchor.MiddleLeft, false); y += 30;
            Ui.Text(new Rect(x, y, w, 30), $"{pk.price} コイン", 22, Ui.Gold2, TextAnchor.MiddleLeft, false); y += 40;
            bool can = Party.Coins >= pk.price && pk.Enabled;
            float bw = Mathf.Min(w, 380);
            if (Ui.Button(new Rect(x, y, bw, 52), "購入する", 18, new Color(0.75f, 0.2f, 0.3f), can)) shopConfirm = pk;
            y += 58;
            if (!can) { Ui.Text(new Rect(x, y, bw, 20), !pk.Enabled ? "このパックには収録カードがありません（オプションの「パック収録の編集」）" : "コインが足りません。ストーリーで勝ってコインを集めましょう！", 11, new Color(1f, 0.75f, 0.6f), TextAnchor.MiddleLeft, false); y += 24; }
            if (Ui.Button(new Rect(x, y, (bw - 8) / 2, 40), "排出率確認", 13, new Color(0.25f, 0.25f, 0.4f))) shopRates = pk;
            int un = Collection.Unopened.Count;
            if (Ui.Button(new Rect(x + (bw + 8) / 2, y, (bw - 8) / 2, 40), $"未開封パック（{un}）", 13, new Color(0.45f, 0.35f, 0.15f), un > 0)) OpenNext();
            y += 48;
            if (pk.Pool.Any(c => c.rarity == "UR"))
            {
                bool gc = Profile.Gems >= Collection.UrPackGems;
                if (Ui.Button(new Rect(x, y, bw, 40), $"◆ UR確定パック（{Collection.UrPackGems}ジェム）", 13, new Color(0.4f, 0.28f, 0.7f), gc))
                { var p = Collection.BuyUr(pk); if (p != null) StartOpen(p); }
                Ui.Text(new Rect(x, y + 42, bw, 18), $"5枚入り。最後の1枚はURが確定　所持 ◆{Profile.Gems:N0}", 10, new Color(0.85f, 0.8f, 1f), TextAnchor.MiddleLeft, false);
                y += 64;
            }
            if (Ui.Button(new Rect(x, y, bw, 40), $"カードでポン！（カード自販機・1回{Pon.Price}コイン）", 13, new Color(0.2f, 0.45f, 0.55f))) PonStart();
            y += 48;
            Ui.Text(new Rect(x, y, bw, 20), $"持っているカード {Collection.Kinds}種類", 11, new Color(1, 1, 1, 0.6f), TextAnchor.MiddleLeft, false);
            if (shopMsgT > 0) { shopMsgT -= Time.deltaTime; Ui.Fill(new Rect(Ui.W / 2 - 200, Ui.H - 70, 400, 30), new Color(0, 0, 0, 0.8f)); Ui.Text(new Rect(Ui.W / 2 - 200, Ui.H - 70, 400, 30), shopMsg, 12, Ui.Gold2, TextAnchor.MiddleCenter, false); }
            Ui.Block = false;

            if (shopGift)
            {
                Dialog(out var inner, "はじめてのプレゼント");
                Ui.Text(new Rect(inner.x, inner.y, inner.width, 120), "ようこそ！\nデッキが組めるように、パックを10個プレゼントします。\n\n「未開封パック」から開けて、カードを集めましょう。集めたカードは「デッキ編集」で使えます。", 13);
                if (Ui.Button(new Rect(inner.x, inner.yMax - 92, inner.width, 42), "いますぐ開ける", 14, new Color(0.75f, 0.2f, 0.3f))) { shopGift = false; OpenNext(); }
                if (Ui.Button(new Rect(inner.x, inner.yMax - 44, inner.width, 40), "あとで", 13, new Color(0.3f, 0.3f, 0.45f))) shopGift = false;
            }
            else if (shopConfirm != null)
            {
                var c = shopConfirm;
                Dialog(out var inner, "購入の確認");
                Ui.Text(new Rect(inner.x, inner.y, inner.width, 90), $"「{c.name}」を{c.price}コインで購入しますか？\n\n所持コイン {Party.Coins:N0} → {Party.Coins - c.price:N0}", 13);
                if (Ui.Button(new Rect(inner.x, inner.yMax - 92, inner.width, 42), "購入してすぐ開ける", 14, new Color(0.75f, 0.2f, 0.3f)))
                { var p = Collection.Buy(c); shopConfirm = null; if (p != null) StartOpen(p); }
                if (Ui.Button(new Rect(inner.x, inner.yMax - 44, inner.width / 2 - 4, 40), "購入だけ", 13, new Color(0.45f, 0.35f, 0.15f)))
                { if (Collection.Buy(c) != null) { shopMsg = "未開封パックに入れました"; shopMsgT = 2f; } shopConfirm = null; }
                if (Ui.Button(new Rect(inner.x + inner.width / 2 + 4, inner.yMax - 44, inner.width / 2 - 4, 40), "やめる", 13, new Color(0.3f, 0.3f, 0.45f))) shopConfirm = null;
            }
            else if (shopRates != null) RatesGUI(shopRates);
        }

        void RatesGUI(PackInfo pk)
        {
            Dialog(out var inner, $"排出率（{pk.name}）");
            var pool = pk.Pool; var er = pk.EffRates();
            float y = inner.y, cw = inner.width / 4;
            string[] head = { "レア度", "確率", "種類", "1種あたり" };
            for (int i = 0; i < 4; i++) Ui.Text(new Rect(inner.x + i * cw, y, cw, 20), head[i], 11, Ui.Gold2, TextAnchor.MiddleCenter, false);
            y += 24;
            foreach (var r in Collection.Rarities.Reverse())
            {
                int n = pool.Count(c => c.rarity == r);
                Ui.Fill(new Rect(inner.x, y, inner.width, 28), new Color(1, 1, 1, 0.05f));
                Ui.Fill(new Rect(inner.x + cw / 2 - 20, y + 4, 40, 20), RarityColor(r));
                Ui.Text(new Rect(inner.x, y, cw, 28), r, 12, r == "N" ? Color.black : Color.white, TextAnchor.MiddleCenter, false);
                Ui.Text(new Rect(inner.x + cw, y, cw, 28), n > 0 ? $"{er[r]:0.#}%" : "−", 12, Color.white, TextAnchor.MiddleCenter, false);
                Ui.Text(new Rect(inner.x + cw * 2, y, cw, 28), $"{n}種", 12, Color.white, TextAnchor.MiddleCenter, false);
                Ui.Text(new Rect(inner.x + cw * 3, y, cw, 28), n > 0 ? $"{er[r] / n:0.00}%" : "−", 12, Color.white, TextAnchor.MiddleCenter, false);
                y += 32;
            }
            Ui.Text(new Rect(inner.x, y + 6, inner.width, 60), $"1パック{pk.count}枚。1枚ずつ、上の確率でレア度が決まり、そのレア度のカードから同じ確率で1枚選ばれます。", 11, new Color(1, 1, 1, 0.75f));
            if (Ui.Button(new Rect(inner.x, inner.yMax - 44, inner.width, 40), "閉じる", 13, new Color(0.3f, 0.3f, 0.45f))) shopRates = null;
        }

        void OpenNext()
        {
            var p = Collection.Unopened.FirstOrDefault();
            if (p != null) StartOpen(p);
        }

        void StartOpen(OwnedPack p)
        {
            opPack = p; opNew = null; opFlip = new bool[p.ids.Count]; opT = new float[p.ids.Count]; opShake = 0; opZoom = null;
            Go("packopen");
        }

        static int RarRank(string r) => System.Array.IndexOf(Collection.Rarities, r);

        // ---- パックを開ける ----
        void PackOpenGUI()
        {
            if (opPack == null) { Go("shop"); return; }
            var pk = Collection.Pack(opPack.pack);
            Ui.Fill(new Rect(0, 0, Ui.W, Ui.H), new Color(0.06f, 0.03f, 0.1f));
            Ui.Text(new Rect(0, 10, Ui.W, 26), $"第{pk.series}弾 {pk.name}", 16, Ui.Gold2, TextAnchor.MiddleCenter, false);
            if (opNew == null)
            {
                // まだ開けていない：パックを押すと開く
                float sx = opShake > 0 ? Mathf.Sin(Time.time * 60) * 6 * opShake : 0;
                float bob = Mathf.Sin(Time.time * 2f) * 5;
                float ph = Ui.H - 140, pw = ph * 0.6f;
                var pr = new Rect((Ui.W - pw) / 2 + sx, 44 + bob, pw, ph);
                Ui.Fit(pr, Img.Get(pk.img), false);
                float k = Mathf.Repeat(Time.time * 0.35f, 1.6f) - 0.3f;
                Ui.Fill(new Rect(pr.x + pr.width * k, pr.y, pr.width * 0.12f, pr.height), new Color(1, 1, 1, 0.08f));
                Ui.Text(new Rect(0, Ui.H - 92, Ui.W, 28), "パックを押して開ける", 16, Color.white, TextAnchor.MiddleCenter, false);
                if (opShake > 0) { opShake -= Time.deltaTime * 2.5f; if (opShake <= 0) opNew = Collection.Open(opPack) ?? opPack.ids.Select(_ => false).ToList(); }
                else if (Ui.Hit(pr)) opShake = 1f;
                if (Ui.Button(new Rect(Ui.W / 2 - 130, Ui.H - 56, 260, 44), "あとで開ける", 13, new Color(0.3f, 0.3f, 0.45f))) { opPack = null; Go("shop"); }
                return;
            }
            // カードを横に並べる（押すとめくれる）
            int n = opPack.ids.Count;
            float gap = 16, ch = Ui.H - 160, cw = Mathf.Min(ch / 1.45f, (Ui.W - 60 - gap * (n - 1)) / n); ch = cw * 1.45f;
            float x0 = (Ui.W - (cw * n + gap * (n - 1))) / 2;
            for (int i = 0; i < n; i++)
            {
                var r = new Rect(x0 + i * (cw + gap), 52, cw, ch);
                var d = CardDef.Of(opPack.ids[i]);
                if (opFlip[i] && opT[i] < 1) opT[i] = Mathf.Min(1, opT[i] + Time.deltaTime * 3.5f);
                float t = opT[i];
                float sxs = Mathf.Abs(Mathf.Cos(t * Mathf.PI));
                var rr = new Rect(r.center.x - r.width * sxs / 2, r.y, r.width * sxs, r.height);
                if (t < 0.5f)
                {
                    int rk = RarRank(d.rarity);
                    if (rk >= 2) Ui.Fill(new Rect(rr.x - 4, rr.y - 4, rr.width + 8, rr.height + 8), new Color(1f, 0.85f, 0.35f, 0.25f + 0.2f * Mathf.Sin(Time.time * 5) + rk * 0.1f));
                    Ui.Box(rr, new Color(0.22f, 0.12f, 0.36f), Ui.Gold, 2);
                    Ui.Fit(new Rect(rr.x + 6, rr.y + rr.height * 0.25f, rr.width - 12, rr.height * 0.5f), Img.Get(pk.img), false);
                }
                else
                {
                    DrawCard(rr, d, null, 0, false, RarRank(d.rarity) >= 3);
                    if (t >= 1)
                    {
                        if (opNew[i]) { Ui.Fill(new Rect(r.x - 4, r.y - 8, 44, 18), new Color(0.9f, 0.2f, 0.3f)); Ui.Text(new Rect(r.x - 4, r.y - 8, 44, 18), "NEW", 11, Color.white, TextAnchor.MiddleCenter, false); }
                        Ui.Text(new Rect(r.x, r.yMax + 4, r.width, 18), $"{d.rarity}・所持{Collection.Owned(d.id)}枚", 11, new Color(1, 1, 1, 0.8f), TextAnchor.MiddleCenter, false);
                    }
                }
                if (opZoom == null && Ui.Hit(r)) { if (!opFlip[i]) { opFlip[i] = true; if (d.rarity == "UR") Sfx.Play("ur"); } else if (t >= 1) opZoom = d; }
            }
            bool all = opFlip.All(f => f);
            float by = Ui.H - 62;
            if (!all) { if (Ui.Button(new Rect(Ui.W / 2 - 160, by, 320, 50), "全部めくる", 16, new Color(0.75f, 0.2f, 0.3f), opZoom == null)) { bool ur = false; for (int i = 0; i < n; i++) { if (!opFlip[i] && CardDef.Of(opPack.ids[i]).rarity == "UR") ur = true; opFlip[i] = true; } if (ur) Sfx.Play("ur"); } }
            else
            {
                int un = Collection.Unopened.Count; float bw = 240;
                float bx = Ui.W / 2 - (bw * 3 + 20) / 2;
                if (Ui.Button(new Rect(bx, by, bw, 50), "ショップへ", 14, new Color(0.3f, 0.3f, 0.45f), opZoom == null)) { opPack = null; Go("shop"); }
                if (Ui.Button(new Rect(bx + bw + 10, by, bw, 50), un > 0 ? $"次のパックを開ける（あと{un}）" : "もう1パック買う", 14, new Color(0.75f, 0.2f, 0.3f), opZoom == null && (un > 0 || Party.Coins >= pk.price)))
                {
                    if (un > 0) OpenNext(); else { var p = Collection.Buy(pk); if (p != null) StartOpen(p); }
                }
                if (Ui.Button(new Rect(bx + (bw + 10) * 2, by, bw, 50), "デッキ編集へ", 14, new Color(0.45f, 0.35f, 0.15f), opZoom == null)) { opPack = null; DecksStart(); }
            }
            if (opZoom != null)
            {
                Ui.Fill(new Rect(0, 0, Ui.W, Ui.H), new Color(0, 0, 0, 0.8f));
                float h = Ui.H - 40, w = h / 1.45f, x1 = (Ui.W - (w + 20 + 400)) / 2;
                DrawCard(new Rect(x1, 20, w, h), opZoom);
                var tr = new Rect(x1 + w + 20, 20, 400, Ui.H - 100);
                Ui.Box(tr, new Color(0.13f, 0.08f, 0.22f, 0.97f), Ui.Gold, 1.5f);
                Ui.Text(new Rect(tr.x + 12, tr.y + 10, tr.width - 24, tr.height - 20), $"<b>{opZoom.name}</b>　{opZoom.rarity}\n\n{opZoom.text}", 13);
                if (Ui.Button(new Rect(tr.x, Ui.H - 66, tr.width, 46), "閉じる", 14, new Color(0.3f, 0.3f, 0.45f))) opZoom = null;
            }
        }
    }
}

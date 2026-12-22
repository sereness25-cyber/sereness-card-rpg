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

        // ---- ショップ ----
        void ShopGUI()
        {
            bool over = shopConfirm != null || shopRates != null || shopGift; Ui.Block = over;
            TopBar("ショップ", "title");
            CoinChip(new Rect(Ui.W - 130, 14, 120, 28));
            var P = Collection.Packs; shopI = Mathf.Clamp(shopI, 0, P.Length - 1); var pk = P[shopI];
            float y = 54, ih = Mathf.Min(Ui.H * 0.42f, 300);
            if (Ui.Button(new Rect(8, y + ih / 2 - 24, 40, 48), "‹", 22, new Color(0.25f, 0.2f, 0.4f), shopI > 0)) shopI--;
            if (Ui.Button(new Rect(Ui.W - 48, y + ih / 2 - 24, 40, 48), "›", 22, new Color(0.25f, 0.2f, 0.4f), shopI < P.Length - 1)) shopI++;
            float bob = Mathf.Sin(Time.time * 2f) * 4;
            Ui.Fit(new Rect(56, y + bob, Ui.W - 112, ih), Img.Get(pk.img), false);
            y += ih + 8;
            // 点（何番目のパックか）
            for (int i = 0; i < P.Length; i++) Ui.Fill(new Rect(Ui.W / 2 - P.Length * 9 + i * 18 + 4, y, 10, 10), i == shopI ? Ui.Gold : new Color(1, 1, 1, 0.3f));
            y += 18;
            Ui.Text(new Rect(0, y, Ui.W, 18), $"第{pk.series}弾", 12, Ui.Gold2, TextAnchor.MiddleCenter, false); y += 18;
            Ui.Text(new Rect(0, y, Ui.W, 26), pk.name, 19, Color.white, TextAnchor.MiddleCenter, false); y += 26;
            if (pk.sub != null) { Ui.Text(new Rect(0, y, Ui.W, 18), $"〜{pk.sub}〜", 11, new Color(1, 1, 1, 0.75f), TextAnchor.MiddleCenter, false); y += 18; }
            Ui.Text(new Rect(0, y, Ui.W, 18), $"{pk.count}枚入り・収録{pk.Pool.Count}種", 11, new Color(1, 1, 1, 0.75f), TextAnchor.MiddleCenter, false); y += 22;
            Ui.Text(new Rect(0, y, Ui.W, 24), $"{pk.price} コイン", 17, Ui.Gold2, TextAnchor.MiddleCenter, false); y += 28;
            bool can = Party.Coins >= pk.price;
            if (Ui.Button(new Rect(40, y, Ui.W - 80, 46), "購入する", 17, new Color(0.75f, 0.2f, 0.3f), can)) shopConfirm = pk;
            y += 50;
            if (!can) { Ui.Text(new Rect(0, y, Ui.W, 18), "コインが足りません。ストーリーで勝ってコインを集めましょう！", 10, new Color(1f, 0.75f, 0.6f), TextAnchor.MiddleCenter, false); y += 20; }
            if (Ui.Button(new Rect(40, y, (Ui.W - 88) / 2, 36), "排出率", 13, new Color(0.25f, 0.25f, 0.4f))) shopRates = pk;
            int un = Collection.Unopened.Count;
            if (Ui.Button(new Rect(48 + (Ui.W - 88) / 2, y, (Ui.W - 88) / 2, 36), $"未開封パック（{un}）", 12, new Color(0.45f, 0.35f, 0.15f), un > 0)) OpenNext();
            y += 42;
            Ui.Text(new Rect(0, y, Ui.W, 18), $"持っているカード {Collection.Kinds}種類", 10, new Color(1, 1, 1, 0.6f), TextAnchor.MiddleCenter, false);
            if (shopMsgT > 0) { shopMsgT -= Time.deltaTime; Ui.Fill(new Rect(30, Ui.H - 70, Ui.W - 60, 30), new Color(0, 0, 0, 0.8f)); Ui.Text(new Rect(30, Ui.H - 70, Ui.W - 60, 30), shopMsg, 12, Ui.Gold2, TextAnchor.MiddleCenter, false); }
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
            Ui.Text(new Rect(0, 14, Ui.W, 26), $"第{pk.series}弾 {pk.name}", 15, Ui.Gold2, TextAnchor.MiddleCenter, false);
            if (opNew == null)
            {
                // まだ開けていない：パックを押すと開く
                float sx = opShake > 0 ? Mathf.Sin(Time.time * 60) * 6 * opShake : 0;
                float bob = Mathf.Sin(Time.time * 2f) * 5;
                var pr = new Rect(Ui.W * 0.18f + sx, Ui.H * 0.12f + bob, Ui.W * 0.64f, Ui.H * 0.6f);
                Ui.Fit(pr, Img.Get(pk.img), false);
                // きらっと光る帯
                float k = Mathf.Repeat(Time.time * 0.35f, 1.6f) - 0.3f;
                Ui.Fill(new Rect(pr.x + pr.width * k, pr.y, pr.width * 0.12f, pr.height), new Color(1, 1, 1, 0.08f));
                Ui.Text(new Rect(0, Ui.H * 0.75f, Ui.W, 30), "パックを押して開ける", 16, Color.white, TextAnchor.MiddleCenter, false);
                if (opShake > 0) { opShake -= Time.deltaTime * 2.5f; if (opShake <= 0) opNew = Collection.Open(opPack) ?? opPack.ids.Select(_ => false).ToList(); }
                else if (GUI.Button(pr, GUIContent.none, GUIStyle.none)) opShake = 1f;
                if (Ui.Button(new Rect(30, Ui.H - 58, Ui.W - 60, 44), "あとで開ける", 13, new Color(0.3f, 0.3f, 0.45f))) { opPack = null; Go("shop"); }
                return;
            }
            // カードを並べる（押すとめくれる）
            int n = opPack.ids.Count;
            float cw = (Ui.W - 40) / 3f, ch = cw * 1.45f;
            for (int i = 0; i < n; i++)
            {
                int row = i < 3 ? 0 : 1, col = row == 0 ? i : i - 3, inRow = row == 0 ? Mathf.Min(3, n) : n - 3;
                float x0 = (Ui.W - inRow * cw - (inRow - 1) * 10) / 2;
                var r = new Rect(x0 + col * (cw + 10), 60 + row * (ch + 34), cw, ch);
                var d = CardDef.Of(opPack.ids[i]);
                if (opFlip[i] && opT[i] < 1) opT[i] = Mathf.Min(1, opT[i] + Time.deltaTime * 3.5f);
                float t = opT[i];
                float sxs = Mathf.Abs(Mathf.Cos(t * Mathf.PI));          // 横に縮んでから広がる
                var rr = new Rect(r.center.x - r.width * sxs / 2, r.y, r.width * sxs, r.height);
                if (t < 0.5f)
                {
                    // 裏：レア度が高いほど光る
                    int rk = RarRank(d.rarity);
                    if (rk >= 2) Ui.Fill(new Rect(rr.x - 3, rr.y - 3, rr.width + 6, rr.height + 6), new Color(1f, 0.85f, 0.35f, 0.25f + 0.2f * Mathf.Sin(Time.time * 5) + rk * 0.1f));
                    Ui.Box(rr, new Color(0.22f, 0.12f, 0.36f), Ui.Gold, 2);
                    Ui.Fit(new Rect(rr.x + 6, rr.y + rr.height * 0.25f, rr.width - 12, rr.height * 0.5f), Img.Get(pk.img), false);
                }
                else
                {
                    DrawCard(rr, d, null, 0, false, RarRank(d.rarity) >= 3);
                    if (t >= 1)
                    {
                        if (opNew[i]) { Ui.Fill(new Rect(r.x - 4, r.y - 8, 38, 16), new Color(0.9f, 0.2f, 0.3f)); Ui.Text(new Rect(r.x - 4, r.y - 8, 38, 16), "NEW", 10, Color.white, TextAnchor.MiddleCenter, false); }
                        Ui.Text(new Rect(r.x, r.yMax + 2, r.width, 16), $"{d.rarity}・所持{Collection.Owned(d.id)}枚", 10, new Color(1, 1, 1, 0.8f), TextAnchor.MiddleCenter, false);
                    }
                }
                if (opZoom == null && GUI.Button(r, GUIContent.none, GUIStyle.none)) { if (!opFlip[i]) opFlip[i] = true; else if (t >= 1) opZoom = d; }
            }
            bool all = opFlip.All(f => f);
            float by = Ui.H - 110;
            if (!all) { if (Ui.Button(new Rect(30, by, Ui.W - 60, 46), "全部めくる", 15, new Color(0.75f, 0.2f, 0.3f), opZoom == null)) for (int i = 0; i < n; i++) opFlip[i] = true; }
            else
            {
                int un = Collection.Unopened.Count;
                if (Ui.Button(new Rect(30, by, Ui.W - 60, 46), un > 0 ? $"次のパックを開ける（あと{un}）" : "もう1パック買う", 14, new Color(0.75f, 0.2f, 0.3f), opZoom == null && (un > 0 || Party.Coins >= pk.price)))
                {
                    if (un > 0) OpenNext(); else { var p = Collection.Buy(pk); if (p != null) StartOpen(p); }
                }
                if (Ui.Button(new Rect(30, by + 52, (Ui.W - 68) / 2, 40), "ショップへ", 13, new Color(0.3f, 0.3f, 0.45f), opZoom == null)) { opPack = null; Go("shop"); }
                if (Ui.Button(new Rect(38 + (Ui.W - 68) / 2, by + 52, (Ui.W - 68) / 2, 40), "デッキ編集へ", 13, new Color(0.45f, 0.35f, 0.15f), opZoom == null)) { opPack = null; DecksStart(); }
            }
            if (opZoom != null)
            {
                Ui.Fill(new Rect(0, 0, Ui.W, Ui.H), new Color(0, 0, 0, 0.8f));
                float w = Ui.W * 0.6f, h = w * 1.45f;
                DrawCard(new Rect((Ui.W - w) / 2, 40, w, h), opZoom);
                Ui.Box(new Rect(20, 50 + h, Ui.W - 40, Ui.H - h - 130), new Color(0.13f, 0.08f, 0.22f, 0.97f), Ui.Gold, 1.5f);
                Ui.Text(new Rect(30, 58 + h, Ui.W - 60, Ui.H - h - 146), $"<b>{opZoom.name}</b>　{opZoom.rarity}\n\n{opZoom.text}", 12);
                if (Ui.Button(new Rect(30, Ui.H - 60, Ui.W - 60, 44), "閉じる", 13, new Color(0.3f, 0.3f, 0.45f))) opZoom = null;
            }
        }
    }
}

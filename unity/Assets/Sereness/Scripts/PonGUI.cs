// カードでポン！の画面：自販機（"pon"）・図鑑（"ponbook"）・対戦のデッキ（"pbhome"）・対戦（"pbgame"）
// ブラウザ版の ponHTML / ponBookHTML / pbHomeHTML / pbGameHTML と同じ作り（横画面）
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Sereness
{
    public partial class App
    {
        // 自販機の状態：idle → ready（コインを入れた）→ turn（ハンドルが回る）→ out（カードが出る）→ wait（タップ待ち）→ open（めくる）→ done
        string ponStage = "idle"; float ponT; PonCard ponCard; bool ponFresh, ponShow;
        bool ponSelOpen, ponHistOpen; Vector2 ponHistScroll;
        float ponDragSum; float? ponDragLast; bool ponDragging;
        string ponBookSer; PonCard ponView; bool ponViewBack;
        List<string> pbEdit; PbGame pb; Vector2 pbPickScroll;
        float pbShowT;

        const float PonAspect = 1.5f;                                    // ポンのカードは横長（900×600）

        void PonStart() { Pon.Load(); if (ponStage != "ready") { ponStage = "idle"; ponShow = false; } ponSelOpen = ponHistOpen = false; Go("pon"); }
        void PonBookStart() { Pon.Load(); ponView = null; ponBookSer = Pon.Cur; Go("ponbook"); }
        void PbHomeStart() { Pon.Load(); pbEdit = null; Go("pbhome"); }

        /// <summary>ポンのカード1枚（表・裏・持っていないシルエット）</summary>
        void PonCardDraw(Rect r, PonCard c, bool back = false, bool sil = false)
        {
            if (back || c == null)
            {
                Ui.Box(r, new Color(0.35f, 0.16f, 0.5f), Ui.Gold, 2);
                Ui.Box(new Rect(r.x + r.width * 0.08f, r.y + r.height * 0.12f, r.width * 0.84f, r.height * 0.76f), new Color(0.22f, 0.1f, 0.34f), new Color(1, 0.85f, 0.5f, 0.6f), 1);
                Ui.Text(new Rect(r.x, r.y + r.height * 0.3f, r.width, r.height * 0.25f), "カードでポン！", Mathf.Max(9, (int)(r.height * 0.15f)), Ui.Gold2, TextAnchor.MiddleCenter, false);
                Ui.Text(new Rect(r.x, r.y + r.height * 0.55f, r.width, r.height * 0.15f), "Sereness Card Game", Mathf.Max(7, (int)(r.height * 0.07f)), new Color(1, 1, 1, 0.7f), TextAnchor.MiddleCenter, false);
                return;
            }
            if (sil)
            {
                Ui.Box(r, new Color(0.1f, 0.07f, 0.16f, 0.9f), new Color(1, 1, 1, 0.25f), 1);
                Ui.Text(new Rect(r.x + 6, r.y + 4, r.width, 16), c.No, Mathf.Max(8, (int)(r.height * 0.1f)), new Color(1, 1, 1, 0.5f), TextAnchor.UpperLeft, false);
                Ui.Text(r, "？", Mathf.Max(12, (int)(r.height * 0.4f)), new Color(1, 1, 1, 0.3f), TextAnchor.MiddleCenter, false);
                return;
            }
            var t = Img.Get(c.image);
            if (t != null) GUI.DrawTexture(r, t, ScaleMode.ScaleToFit);
            else { Ui.Box(r, Ui.Panel, Ui.Gold); Ui.Text(r, $"{c.No}\n{c.name}\nPOWER {c.power}", 12, Color.white, TextAnchor.MiddleCenter); }
            // レア度の光
            Color glow = c.rarity == "UR" ? new Color(1f, 0.5f, 0.9f) : c.rarity == "SSR" ? new Color(1f, 0.85f, 0.3f) : c.rarity == "SR" ? new Color(0.5f, 0.8f, 1f) : Color.clear;
            if (glow.a > 0) { glow.a = 0.55f + 0.35f * Mathf.Sin(Time.time * 3); Ui.Box(new Rect(r.x - 2, r.y - 2, r.width + 4, r.height + 4), Color.clear, glow, 2.5f); }
        }

        // ================= 自販機 =================
        void PonGUI()
        {
            Pon.Load();
            var S = Pon.Series.FirstOrDefault(s => s.id == Pon.Cur) ?? Pon.Series[0];
            var (n, tot, pct) = Pon.Rate(S.id);
            bool over = ponSelOpen || ponHistOpen || ponShow; Ui.Block = over;
            // 時間で進む演出
            float el = Time.time - ponT;
            if (ponStage == "turn" && el > 0.9f) { ponStage = "out"; ponT = Time.time; Sfx.Play("draw"); }
            else if (ponStage == "out" && el > 0.7f) { ponStage = "wait"; ponT = Time.time; }
            else if (ponStage == "open" && el > 1.4f) { ponStage = "done"; }
            if (ponStage == "turn") { int k = (int)(el / 0.18f); if (k != ponClickK && k <= 3) { ponClickK = k; if (k > 0) Sfx.Play("click"); } }

            TopBar("カードでポン！", "shop");
            CoinChip(new Rect(Ui.W - 150, 12, 140, 30));
            float top = 52, mh = Ui.H - top - 10, mw = mh / 1.5f, mx = 20 + Mathf.Max(0, (Ui.W * 0.45f - mw) / 2);
            var mac = new Rect(mx, top, mw, mh);
            var mt = Img.Get("ex/pon_machine");
            if (mt != null) GUI.DrawTexture(mac, mt, ScaleMode.ScaleAndCrop); else Ui.Box(mac, Ui.Panel, Ui.Gold);
            Rect P(float x, float y, float w, float h) => new Rect(mac.x + mac.width * x, mac.y + mac.height * y, mac.width * w, mac.height * h);
            // 値札
            Ui.Text(P(0.175f, 0.632f, 0.21f, 0.063f), ponStage == "ready" ? "ハンドルを\n回してね" : $"1回\n{Pon.Price}コイン", Mathf.Max(8, (int)(mh * 0.018f)), new Color(0.48f, 0.35f, 0.12f), TextAnchor.MiddleCenter);
            // ハンドル（光る輪と、回る印）
            var hr = P(0.415f, 0.656f, 0.146f, 0.146f * 2f / 3f * 1.5f); hr.height = hr.width;
            if (ponStage == "ready" || ponStage == "turn")
            {
                var c = Ui.Gold2; c.a = ponStage == "ready" ? 0.55f + 0.4f * Mathf.Sin(Time.time * 5) : 0.9f;
                Ui.Box(new Rect(hr.x - 3, hr.y - 3, hr.width + 6, hr.height + 6), new Color(1, 0.85f, 0.4f, 0.12f), c, 3);
                float ang = ponStage == "turn" ? Mathf.SmoothStep(0, 360, Mathf.Clamp01(el / 0.9f)) : ponDragSum;
                var m = GUI.matrix; GUIUtility.RotateAroundPivot(ang, hr.center);
                Ui.Fill(new Rect(hr.center.x - 3, hr.y + 2, 6, hr.height / 2 - 2), new Color(1, 0.9f, 0.5f, 0.9f));
                GUI.matrix = m;
            }
            if (ponStage == "ready" && !over) PonHandleInput(hr);
            if (ponStage == "ready") Ui.Text(P(0.62f, 0.64f, 0.1f, 0.06f), "●", 14, Ui.Gold2, TextAnchor.MiddleCenter, false);
            // 出てきたカード
            if (ponStage == "out" || ponStage == "wait")
            {
                float k = ponStage == "out" ? Mathf.Clamp01(el / 0.7f) : 1, bob = ponStage == "wait" ? Mathf.Sin(Time.time * 4.5f) * 3 : 0;
                var cr = P(0.24f, 0.81f, 0.38f, 0.38f / PonAspect * 1.5f); cr.height = cr.width / PonAspect; cr.y += (1 - k) * -cr.height * 0.4f + bob;
                PonCardDraw(cr, ponCard, back: true);
                if (!over && Ui.Hit(cr)) PonOpen();
            }

            // 右側
            float x = mac.xMax + 24, w = Mathf.Min(Ui.W - x - 20, 420), y = top + 6;
            Ui.Box(new Rect(x, y, w, 64), Ui.Panel, Ui.Gold);
            Ui.Text(new Rect(x + 12, y + 6, w - 130, 18), $"第{S.no}弾", 12, Ui.Gold2, TextAnchor.MiddleLeft, false);
            Ui.Text(new Rect(x + 12, y + 22, w - 130, 22), S.name, 17, Color.white, TextAnchor.MiddleLeft, false);
            Ui.Text(new Rect(x + 12, y + 42, w - 130, 18), $"収集 {n}/{tot}（{pct}%）", 11, new Color(1, 1, 1, 0.75f), TextAnchor.MiddleLeft, false);
            bool busy = ponStage == "turn" || ponStage == "out";
            if (Ui.Button(new Rect(x + w - 112, y + 16, 100, 32), "シリーズ変更", 11, null, !busy)) ponSelOpen = true;
            y += 76;
            Ui.Text(new Rect(x, y, w, 22), $"所持 {Party.Coins:N0} コイン", 14, Ui.Gold2, TextAnchor.MiddleLeft, false); y += 30;
            bool can = Party.Coins >= Pon.Price;
            if (ponStage == "idle" || ponStage == "done")
            {
                if (Ui.Button(new Rect(x, y, w, 56), $"コインを入れる（{Pon.Price}コイン）", 17, new Color(0.75f, 0.2f, 0.3f), can)) PonBuy();
                y += 62;
                if (!can) { Ui.Text(new Rect(x, y, w, 20), "コインが足りません", 12, new Color(1f, 0.75f, 0.6f), TextAnchor.MiddleCenter, false); y += 24; }
            }
            else if (ponStage == "ready")
            {
                if (Ui.Button(new Rect(x, y, w, 56), "ハンドルを回す", 17, new Color(0.75f, 0.2f, 0.3f))) PonTurn();
                y += 62;
                Ui.Text(new Rect(x, y, w, 34), "ハンドルをタップするか、指でぐるっと回してください", 11, new Color(1, 1, 1, 0.7f), TextAnchor.UpperCenter); y += 38;
            }
            else if (ponStage == "wait") { Ui.Text(new Rect(x, y, w, 40), "出てきたカードをタップしてください", 13, Color.white, TextAnchor.MiddleCenter); y += 46; }
            else y += 62;
            if (busy || ponStage == "wait") { if (Ui.Button(new Rect(x, y, w, 36), "スキップ", 13, new Color(0.3f, 0.3f, 0.45f))) { ponStage = "done"; ponShow = true; } }
            float by = Ui.H - 56, bw3 = (w - 12) / 3;
            if (Ui.Button(new Rect(x, by, bw3, 44), "図鑑", 13, new Color(0.3f, 0.3f, 0.45f), !busy)) PonBookStart();
            if (Ui.Button(new Rect(x + bw3 + 6, by, bw3, 44), "排出履歴", 13, new Color(0.3f, 0.3f, 0.45f), !busy)) ponHistOpen = true;
            if (Ui.Button(new Rect(x + (bw3 + 6) * 2, by, bw3, 44), "対戦", 13, Ui.Plum, !busy)) PbHomeStart();
            Ui.Block = false;

            if (ponShow) PonRevealGUI();
            else if (ponSelOpen)
            {
                Dialog(out var inner, "シリーズを選ぶ");
                float yy = inner.y;
                foreach (var s in Pon.Series)
                {
                    var (a, b, _) = Pon.Rate(s.id);
                    if (Ui.Button(new Rect(inner.x, yy, inner.width, 44), $"第{s.no}弾 {s.name}　{(s.open ? $"収集 {a}/{b}" : "準備中")}", 13, s.id == Pon.Cur ? new Color(0.6f, 0.45f, 0.15f) : new Color(0.25f, 0.2f, 0.4f), s.open))
                    { Pon.Cur = s.id; Pon.Store(); ponSelOpen = false; }
                    yy += 50;
                }
                if (Ui.Button(new Rect(inner.x, inner.yMax - 42, inner.width, 38), "閉じる", 13, new Color(0.3f, 0.3f, 0.4f))) ponSelOpen = false;
            }
            else if (ponHistOpen)
            {
                Dialog(out var inner, "排出履歴");
                var H = Enumerable.Reverse(Pon.Hist).Take(50).ToList();
                var area = new Rect(inner.x, inner.y, inner.width, inner.height - 50);
                if (H.Count == 0) Ui.Text(area, "まだ買っていません", 13, new Color(1, 1, 1, 0.7f), TextAnchor.UpperCenter);
                ponHistScroll = Ui.Scroll(area, ponHistScroll, new Rect(0, 0, area.width - 20, H.Count * 26));
                for (int i = 0; i < H.Count; i++)
                {
                    var h = H[i]; Pon.ById.TryGetValue(h.id, out var k);
                    var dt = System.DateTimeOffset.FromUnixTimeMilliseconds(h.t).ToLocalTime();
                    Ui.Text(new Rect(0, i * 26, 110, 24), dt.ToString("M/d HH:mm"), 11, new Color(1, 1, 1, 0.6f), TextAnchor.MiddleLeft, false);
                    Ui.Text(new Rect(110, i * 26, area.width - 140, 24), k != null ? $"{k.No} {k.name}（{k.rarity}）{(h.fresh ? "  NEW" : "")}" : h.id, 12, h.fresh ? Ui.Gold2 : Color.white, TextAnchor.MiddleLeft, false);
                }
                GUI.EndScrollView();
                if (Ui.Button(new Rect(inner.x, inner.yMax - 42, inner.width, 38), "閉じる", 13, new Color(0.3f, 0.3f, 0.4f))) ponHistOpen = false;
            }
        }
        int ponClickK;

        void PonBuy()
        {
            if (ponStage != "idle" && ponStage != "done") return;
            var r = Pon.Buy(); if (r == null) return;
            ponCard = r.Value.card; ponFresh = r.Value.fresh; ponStage = "ready"; ponShow = false; ponDragSum = 0; ponDragLast = null;
            Sfx.Play("click");
        }

        void PonTurn()
        {
            if (ponStage != "ready") return;
            ponStage = "turn"; ponT = Time.time; ponClickK = 0; ponDragSum = 0; Sfx.Play("click");
        }

        void PonOpen()
        {
            if (ponCard == null) return;
            ponStage = "open"; ponT = Time.time; ponShow = true;
            Sfx.Play(ponCard.rarity == "SSR" || ponCard.rarity == "UR" ? "fx" : "draw");
        }

        /// <summary>ハンドル：タップで回る。指でぐるっと（270度）なぞっても回る</summary>
        void PonHandleInput(Rect hr)
        {
            var e = Event.current; var big = new Rect(hr.x - hr.width * 0.6f, hr.y - hr.height * 0.6f, hr.width * 2.2f, hr.height * 2.2f);
            if (e.type == EventType.MouseDown && big.Contains(e.mousePosition)) { ponDragging = true; ponDragLast = null; ponDragSum = 0; ponDragMoved = false; e.Use(); }
            else if (e.type == EventType.MouseDrag && ponDragging)
            {
                var d0 = e.mousePosition - hr.center; float a = Mathf.Atan2(d0.y, d0.x) * Mathf.Rad2Deg;
                if (ponDragLast != null)
                {
                    float d = Mathf.DeltaAngle(ponDragLast.Value, a);
                    if (d > 0) { int before = (int)(ponDragSum / 60); ponDragSum += d; if (d > 1) ponDragMoved = true; if ((int)(ponDragSum / 60) > before) Sfx.Play("click"); }
                }
                ponDragLast = a; e.Use();
                if (ponDragSum >= 270) { ponDragging = false; PonTurn(); }
            }
            else if (e.type == EventType.MouseUp && ponDragging)
            {
                ponDragging = false; e.Use();
                if (!ponDragMoved && big.Contains(e.mousePosition)) PonTurn();       // タップ
                else if (ponStage == "ready") ponDragSum = 0;
            }
        }
        bool ponDragMoved;

        /// <summary>カードをめくって見せる（タップで閉じる）</summary>
        void PonRevealGUI()
        {
            var c = ponCard; if (c == null) { ponShow = false; return; }
            Ui.Fill(new Rect(0, 0, Ui.W, Ui.H), new Color(0.03f, 0.01f, 0.08f, 0.88f));
            float ch = Mathf.Min(Ui.H - 130, (Ui.W - 80) / PonAspect), cw = ch * PonAspect;
            var r = new Rect((Ui.W - cw) / 2, 24, cw, ch);
            float k = ponStage == "open" ? Mathf.Clamp01((Time.time - ponT) / 0.9f) : 1;       // 裏 → 表に回る
            float sx = Mathf.Abs(Mathf.Cos(k * Mathf.PI)); bool front = k >= 0.5f;
            var rr = new Rect(r.center.x - cw * sx / 2, r.y, cw * sx, ch);
            if (rr.width > 1) PonCardDraw(rr, c, back: !front);
            if (front && (c.rarity == "SSR" || c.rarity == "UR") && k >= 1)
            {
                var g = c.rarity == "UR" ? new Color(1f, 0.5f, 0.9f, 0.25f + 0.15f * Mathf.Sin(Time.time * 4)) : new Color(1f, 0.85f, 0.3f, 0.2f + 0.12f * Mathf.Sin(Time.time * 4));
                Ui.Box(new Rect(r.x - 8, r.y - 8, r.width + 16, r.height + 16), Color.clear, g, 6);
            }
            float y = r.yMax + 14;
            if (k >= 1)
            {
                string head = ponFresh ? "NEW!  " : $"×{Pon.Have(c.id)}  ";
                Ui.Text(new Rect(0, y, Ui.W, 30), head + $"{c.No} {c.name}（{c.rarity}）", 20, ponFresh ? Ui.Gold2 : Color.white, TextAnchor.MiddleCenter, false);
                Ui.Text(new Rect(0, y + 32, Ui.W, 20), $"POWER {c.power}　「{c.quote}」", 12, new Color(1, 1, 1, 0.8f), TextAnchor.MiddleCenter, false);
                Ui.Text(new Rect(0, y + 54, Ui.W, 20), "図鑑に登録しました。タップで閉じる", 11, Ui.Gold2, TextAnchor.MiddleCenter, false);
                if (Ui.Hit(new Rect(0, 0, Ui.W, Ui.H))) { ponShow = false; ponStage = "done"; }
            }
        }

        // ================= 図鑑 =================
        void PonBookGUI()
        {
            Pon.Load();
            var sid = ponBookSer ?? Pon.Cur; var S = Pon.Series.FirstOrDefault(s => s.id == sid) ?? Pon.Series[0];
            var cards = Pon.SeriesCards(S.id); var (n, tot, pct) = Pon.Rate(S.id);
            Ui.Block = ponView != null;
            TopBar("カードでポン！ 図鑑", "pon");
            var opens = Pon.Series.Where(s => s.open).ToList();
            float x = 110 + 190;
            for (int i = 0; i < opens.Count; i++)
                if (Ui.Button(new Rect(x + i * 86, 14, 80, 28), $"第{opens[i].no}弾", 12, opens[i].id == S.id ? new Color(0.6f, 0.45f, 0.15f) : new Color(0.25f, 0.2f, 0.4f))) ponBookSer = opens[i].id;
            Ui.Text(new Rect(16, 50, Ui.W - 32, 22), $"第{S.no}弾 {S.name}　コンプリート率 {pct}%（{n}/{tot}枚）", 13, Ui.Gold2, TextAnchor.MiddleLeft, false);
            Ui.Fill(new Rect(16, 74, Ui.W - 32, 6), new Color(1, 1, 1, 0.12f)); Ui.Fill(new Rect(16, 74, (Ui.W - 32) * pct / 100f, 6), Ui.Gold);
            // カードを並べる（横長なので4列）
            int cols = 4; float gap = 10, top = 90, bottom = 30;
            float cw = (Ui.W - 32 - gap * (cols - 1)) / cols, ch = cw / PonAspect;
            int rows = Mathf.CeilToInt(cards.Count / (float)cols);
            if (rows * (ch + gap) > Ui.H - top - bottom) { ch = (Ui.H - top - bottom) / rows - gap; cw = ch * PonAspect; }
            float ox = (Ui.W - (cw * cols + gap * (cols - 1))) / 2;
            for (int i = 0; i < cards.Count; i++)
            {
                var c = cards[i]; int k = Pon.Have(c.id);
                var r = new Rect(ox + (i % cols) * (cw + gap), top + (i / cols) * (ch + gap), cw, ch);
                PonCardDraw(r, c, sil: k == 0);
                if (k > 0)
                {
                    Ui.Box(new Rect(r.xMax - 40, r.yMax - 22, 38, 20), new Color(0, 0, 0, 0.75f), Ui.Gold, 1);
                    Ui.Text(new Rect(r.xMax - 40, r.yMax - 22, 38, 20), $"×{k}", 11, Ui.Gold2, TextAnchor.MiddleCenter, false);
                    if (ponView == null && Ui.Hit(r)) { ponView = c; ponViewBack = false; }
                }
            }
            Ui.Text(new Rect(16, Ui.H - 24, Ui.W - 32, 20), "集めたカードで「カードでポン！対戦」ができます（5枚で勝負、先に3勝で勝ち）。", 11, new Color(1, 1, 1, 0.6f), TextAnchor.MiddleLeft, false);
            Ui.Block = false;
            if (ponView != null)
            {
                Ui.Fill(new Rect(0, 0, Ui.W, Ui.H), new Color(0.03f, 0.01f, 0.08f, 0.88f));
                float vh = Mathf.Min(Ui.H - 110, (Ui.W - 80) / PonAspect), vw = vh * PonAspect;
                var r = new Rect((Ui.W - vw) / 2, 24, vw, vh);
                PonCardDraw(r, ponView, back: ponViewBack);
                Ui.Text(new Rect(0, r.yMax + 10, Ui.W, 26), $"×{Pon.Have(ponView.id)}  {ponView.No} {ponView.name}（{ponView.rarity}）  POWER {ponView.power}", 16, Color.white, TextAnchor.MiddleCenter, false);
                Ui.Text(new Rect(0, r.yMax + 38, Ui.W, 20), "カードをタップで表裏切り替え・外側をタップで閉じる", 11, Ui.Gold2, TextAnchor.MiddleCenter, false);
                if (Ui.Hit(r)) ponViewBack = !ponViewBack;
                else if (Ui.Hit(new Rect(0, 0, Ui.W, Ui.H))) ponView = null;
            }
        }

        // ================= 対戦：デッキ =================
        void PbHomeGUI()
        {
            Pon.Load();
            var deck = Pon.ValidDeck(); var own = Pon.OwnedCopies(); bool ed = pbEdit != null; var list = ed ? pbEdit : deck;
            TopBar("カードでポン！ 対戦", "pon");
            float lw = Ui.W * 0.62f, top = 52;
            Ui.Box(new Rect(16, top, lw - 16, 50), Ui.Panel, Ui.Gold);
            Ui.Text(new Rect(26, top + 4, lw - 36, 20), "5枚で勝負！ 先に3勝した方が勝ち！", 14, Ui.Gold2, TextAnchor.MiddleLeft, false);
            Ui.Text(new Rect(26, top + 24, lw - 36, 24), "毎ラウンド1枚ずつ出して、POWERが高い方の勝ち。同じPOWERは引き分け。使ったカードはその対戦では使えません。", 10, new Color(1, 1, 1, 0.8f));
            float y = top + 58;
            Ui.Text(new Rect(16, y, lw, 20), $"デッキ（{list.Count}/5）{(ed ? "　編集中：タップで外す" : "")}", 12, Color.white, TextAnchor.MiddleLeft, false); y += 22;
            // デッキ5枚（2段：3枚＋2枚）
            float gap = 8, cw = (lw - 16 - gap * 2) / 3, ch = cw / PonAspect;
            float maxH = ed ? (Ui.H - y) * 0.42f : Ui.H - y - 40;
            if (ch * 2 + gap > maxH) { ch = (maxH - gap) / 2; cw = ch * PonAspect; }
            for (int i = 0; i < 5; i++)
            {
                int row = i / 3, col = i % 3; float rowW = (row == 0 ? 3 : 2) * cw + ((row == 0 ? 3 : 2) - 1) * gap;
                var r = new Rect(16 + (lw - 16 - rowW) / 2 + col * (cw + gap), y + row * (ch + gap), cw, ch);
                if (i < list.Count)
                {
                    PonCardDraw(r, Pon.ById[list[i]]);
                    if (ed) { Ui.Text(new Rect(r.xMax - 22, r.y + 2, 20, 20), "×", 16, new Color(1, 0.5f, 0.5f), TextAnchor.MiddleCenter, false); if (Ui.Hit(r)) { pbEdit.RemoveAt(i); break; } }
                }
                else { Ui.Box(r, new Color(0, 0, 0, 0.3f), new Color(1, 1, 1, 0.25f), 1); Ui.Text(r, (i + 1).ToString(), 20, new Color(1, 1, 1, 0.3f), TextAnchor.MiddleCenter, false); }
            }
            y += ch * 2 + gap + 8;
            if (ed)
            {
                // 所持カード（タップで入れる）
                Ui.Text(new Rect(16, y, lw, 20), "所持カード（タップで入れる）", 12, Color.white, TextAnchor.MiddleLeft, false); y += 22;
                var cards = Pon.Cards.Where(c => Pon.Have(c.id) > 0).ToList();
                var area = new Rect(16, y, lw - 16, Ui.H - y - 8);
                int cols = 4; float pw = (area.width - 20 - gap * (cols - 1)) / cols, ph = pw / PonAspect;
                pbPickScroll = Ui.Scroll(area, pbPickScroll, new Rect(0, 0, area.width - 20, Mathf.Ceil(cards.Count / (float)cols) * (ph + gap)));
                for (int i = 0; i < cards.Count; i++)
                {
                    var c = cards[i]; var r = new Rect((i % cols) * (pw + gap), (i / cols) * (ph + gap), pw, ph);
                    bool ok = Pon.CanAdd(pbEdit, c.id);
                    PonCardDraw(r, c); if (!ok) Ui.Fill(r, new Color(0, 0, 0, 0.55f));
                    Ui.Box(new Rect(r.xMax - 44, r.yMax - 20, 42, 18), new Color(0, 0, 0, 0.75f), Ui.Gold, 1);
                    Ui.Text(new Rect(r.xMax - 44, r.yMax - 20, 42, 18), $"{pbEdit.Count(x => x == c.id)}/{Pon.Have(c.id)}", 10, Ui.Gold2, TextAnchor.MiddleCenter, false);
                    if (ok && Ui.Hit(r)) pbEdit.Add(c.id);
                }
                GUI.EndScrollView();
            }
            // 右側：ボタン
            float x = lw + 20, w = Ui.W - x - 16, by = top;
            if (ed)
            {
                if (Ui.Button(new Rect(x, by, w, 50), "デッキを保存", 15, new Color(0.75f, 0.2f, 0.3f), pbEdit.Count == 5)) { Pon.Deck = pbEdit.ToList(); Pon.Store(); pbEdit = null; }
                by += 58;
                if (Ui.Button(new Rect(x, by, w, 42), "おまかせ", 13, new Color(0.3f, 0.3f, 0.45f))) pbEdit = Pon.AutoDeck();
                by += 50;
                if (Ui.Button(new Rect(x, by, w, 42), "やめる", 13, new Color(0.3f, 0.3f, 0.45f))) pbEdit = null;
            }
            else
            {
                if (Ui.Button(new Rect(x, by, w, 56), "CPUフリーバトル", 17, new Color(0.75f, 0.2f, 0.3f), deck.Count == 5)) PbStart();
                by += 62;
                if (deck.Count < 5) { Ui.Text(new Rect(x, by, w, 40), own.Count < 5 ? $"対戦にはカードが5枚必要です（いま{own.Count}枚）。自販機で集めましょう！" : "デッキを5枚にしてください", 11, new Color(1f, 0.75f, 0.6f)); by += 44; }
                if (Ui.Button(new Rect(x, by, w, 42), "デッキ編集", 13, new Color(0.3f, 0.3f, 0.45f), own.Count > 0)) { pbEdit = deck.ToList(); pbPickScroll = Vector2.zero; }
                by += 50;
                if (Ui.Button(new Rect(x, by, w, 42), "自販機へ", 13, new Color(0.3f, 0.3f, 0.45f))) PonStart();
            }
            Ui.Text(new Rect(x, Ui.H - 62, w, 56), $"戦績：{Pon.RecWin}勝 {Pon.RecLose}敗 {Pon.RecDraw}分\n報酬：勝ち{Pon.Reward["win"]}・引き分け{Pon.Reward["draw"]}・負け{Pon.Reward["lose"]}コイン", 11, new Color(1, 1, 1, 0.7f));
        }

        void PbStart() { var g = Pon.NewGame(); if (g == null) return; pb = g; Go("pbgame"); }

        // ================= 対戦 =================
        void PbGameGUI()
        {
            var g = pb; if (g == null) { Go("pbhome"); return; }
            Ui.Block = g.over;
            if (Ui.Button(new Rect(12, 12, 86, 32), "◀ やめる", 13)) { pb = null; Go("pbhome"); Ui.Block = false; return; }
            Ui.Text(new Rect(0, 10, Ui.W, 36), $"ROUND {Mathf.Min(5, g.round + (g.showing ? 0 : 1))}/5", 20, Ui.Gold2, TextAnchor.MiddleCenter, false);
            // 左：場（CPU のカード・VS・自分のカード）
            float fw = Ui.W * 0.58f, top = 54, fh = Ui.H * 0.5f;
            float ch = Mathf.Min(fh - 40, (fw - 120) / 2 / PonAspect), cw = ch * PonAspect;
            var cpuR = new Rect(16 + (fw - 16 - cw * 2 - 80) / 2, top + 30, cw, ch);
            var meR = new Rect(cpuR.xMax + 80, cpuR.y, cw, ch);
            Stars(new Rect(cpuR.x, top, cw, 24), "CPU", g.win[1], g.cpu.Count(s => !s.used));
            Stars(new Rect(meR.x, top, cw, 24), "YOU", g.win[0], g.me.Count(s => !s.used));
            int R = g.showing ? g.showR : 9;
            float k = g.showing ? Mathf.Clamp01((Time.time - pbShowT) / 0.5f) : 0;
            if (g.showing)
            {
                PbFlip(cpuR, Pon.ById[g.showC], k); PbFlip(meR, Pon.ById[g.showM], k);
                if (k >= 1)
                {
                    PbMark(cpuR, R == 1, R == 0); PbMark(meR, R == 0, R == 1);
                    Ui.Text(new Rect(cpuR.x, cpuR.yMax + 2, cw, 26), Pon.ById[g.showC].power.ToString(), 20, R == 1 ? Ui.Gold2 : Color.white, TextAnchor.MiddleCenter, false);
                    Ui.Text(new Rect(meR.x, meR.yMax + 2, cw, 26), Pon.ById[g.showM].power.ToString(), 20, R == 0 ? Ui.Gold2 : Color.white, TextAnchor.MiddleCenter, false);
                }
            }
            else
            {
                PonCardDraw(cpuR, null, back: true);
                if (g.sel >= 0) PonCardDraw(meR, Pon.ById[g.me.First(s => s.k == g.sel).id]);
                else { Ui.Box(meR, new Color(0, 0, 0, 0.3f), new Color(1, 1, 1, 0.3f), 1); Ui.Text(meR, "カードを選んでね", 13, new Color(1, 1, 1, 0.6f), TextAnchor.MiddleCenter, false); }
            }
            string vs = g.showing && k >= 1 ? (R == 0 ? "WIN!" : R == 1 ? "LOSE…" : "DRAW") : "VS";
            Color vc = vs == "WIN!" ? Ui.Gold2 : vs == "LOSE…" ? new Color(0.6f, 0.7f, 1f) : Color.white;
            Ui.Text(new Rect(cpuR.xMax, cpuR.center.y - 20, 80, 40), vs, vs == "VS" ? 22 : 18, vc, TextAnchor.MiddleCenter, false);

            // 下：残りカード（5枚）
            float hy = top + 30 + ch + 34, hh = Ui.H - hy - 10;
            Ui.Text(new Rect(16, hy - 2, 200, 18), "残りカード", 12, Color.white, TextAnchor.MiddleLeft, false);
            float hgap = 8, hw = Mathf.Min((fw - 16 - hgap * 4) / 5, (hh - 40) * PonAspect), hch = hw / PonAspect;
            for (int i = 0; i < g.me.Count; i++)
            {
                var s = g.me[i]; var r = new Rect(16 + i * (hw + hgap), hy + 18 + (g.sel == s.k ? -6 : 0), hw, hch);
                PonCardDraw(r, Pon.ById[s.id]);
                if (s.used) Ui.Fill(r, new Color(0, 0, 0, 0.65f));
                if (g.sel == s.k) Ui.Box(new Rect(r.x - 2, r.y - 2, r.width + 4, r.height + 4), Color.clear, Ui.Gold2, 2.5f);
                Ui.Text(new Rect(r.x, r.yMax + 2, r.width, 18), Pon.ById[s.id].power.ToString(), 12, s.used ? new Color(1, 1, 1, 0.4f) : Ui.Gold2, TextAnchor.MiddleCenter, false);
                if (!s.used && !g.showing && !g.over && Ui.Hit(r)) { g.sel = s.k; Sfx.Play("click"); }
            }
            // 右：ボタン
            float x = fw + 20, w = Ui.W - x - 16;
            Ui.Box(new Rect(x, top, w, Ui.H - top - 90), Ui.Panel, Ui.Gold);
            Ui.Text(new Rect(x + 10, top + 8, w - 20, 22), "ルール", 13, Ui.Gold2, TextAnchor.MiddleLeft, false);
            Ui.Text(new Rect(x + 10, top + 32, w - 20, 120), "毎ラウンド1枚ずつ出して、POWERが高い方の勝ち。\n先に3勝した方が勝ち！\nCPUのカードは、出すまでわかりません。", 11, new Color(1, 1, 1, 0.85f));
            if (g.showing && !g.over)
            { if (Ui.Button(new Rect(x, Ui.H - 74, w, 60), "次のラウンドへ", 16, new Color(0.75f, 0.2f, 0.3f))) g.showing = false; }
            else if (Ui.Button(new Rect(x, Ui.H - 74, w, 60), "このカードで勝負！", 16, new Color(0.75f, 0.2f, 0.3f), g.sel >= 0 && !g.over))
            { Pon.Play(g, g.sel); pbShowT = Time.time; }
            Ui.Block = false;

            if (g.over && Time.time - pbShowT > 1.2f)
            {
                Ui.Fill(new Rect(0, 0, Ui.W, Ui.H), new Color(0.03f, 0.01f, 0.08f, 0.85f));
                float y = Ui.H * 0.12f;
                Ui.Text(new Rect(0, y, Ui.W, 20), "カードでポン！ 対戦", 13, Ui.Gold2, TextAnchor.MiddleCenter, false); y += 24;
                Ui.Text(new Rect(0, y, Ui.W, 64), g.result == "win" ? "YOU WIN!" : g.result == "lose" ? "YOU LOSE" : "DRAW", 48, g.result == "win" ? Ui.Gold2 : Color.white, TextAnchor.MiddleCenter, false); y += 70;
                Ui.Text(new Rect(0, y, Ui.W, 24), $"YOU {g.win[0]}勝 ／ CPU {g.win[1]}勝", 16, Color.white, TextAnchor.MiddleCenter, false); y += 30;
                Ui.Text(new Rect(0, y, Ui.W, 26), $"+{g.reward} コイン（所持 {Party.Coins:N0}）", 16, Ui.Gold2, TextAnchor.MiddleCenter, false); y += 44;
                float bw = 200;
                if (Ui.Button(new Rect(Ui.W / 2 - bw - 6, y, bw, 46), "もう一度", 15, new Color(0.75f, 0.2f, 0.3f))) PbStart();
                if (Ui.Button(new Rect(Ui.W / 2 + 6, y, bw, 46), "デッキを変える", 14, new Color(0.3f, 0.3f, 0.45f))) { pb = null; PbHomeStart(); }
                if (Ui.Button(new Rect(Ui.W / 2 - bw / 2, y + 54, bw, 40), "自販機へ戻る", 13, new Color(0.3f, 0.3f, 0.45f))) { pb = null; PonStart(); }
            }
        }

        void Stars(Rect r, string who, int win, int left)
        {
            string st = new string('★', win) + new string('☆', 5 - win);
            Ui.Text(r, $"{who}  {st}  残り{left}枚", 12, Color.white, TextAnchor.MiddleCenter, false);
        }

        // めくる（0.5秒で裏→表）
        void PbFlip(Rect r, PonCard c, float k)
        {
            float sx = Mathf.Abs(Mathf.Cos(k * Mathf.PI)); var rr = new Rect(r.center.x - r.width * sx / 2, r.y, r.width * sx, r.height);
            if (rr.width > 1) PonCardDraw(rr, c, back: k < 0.5f);
        }

        void PbMark(Rect r, bool won, bool lost)
        {
            if (won) Ui.Box(new Rect(r.x - 4, r.y - 4, r.width + 8, r.height + 8), Color.clear, new Color(1, 0.85f, 0.4f, 0.7f + 0.3f * Mathf.Sin(Time.time * 6)), 4);
            if (lost) Ui.Fill(r, new Color(0, 0, 0, 0.45f));
        }
    }
}

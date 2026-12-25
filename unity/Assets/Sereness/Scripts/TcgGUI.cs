// カードバトルの画面（横画面：左＝マスター・情報、真ん中＝場と手札、右＝操作ボタン）
using System;
using System.Linq;
using Sereness.Tcg;
using UnityEngine;
using TUnit = Sereness.Tcg.Unit;
using TCard = Sereness.Tcg.Card;

namespace Sereness
{
    public partial class App
    {
        Game tg;
        TCard tSel;              // 選んでいる手札
        TUnit tAtk;              // 攻撃に使うキャラ
        bool tEquipPick;        // 装備先を選んでいる
        float tCpuT;
        string tTitle;          // 上に出す大会名など
        Action<int> tDone;      // 対戦が終わったとき（勝った方：0＝自分、1＝相手、-1＝引き分け）
        readonly System.Collections.Generic.List<TCard> tMull = new System.Collections.Generic.List<TCard>();   // 交換するカード
        bool tBoard;            // 対戦後に「盤面を見る」
        TCard tZoom; TUnit tZoomU; int tZoomOwner;
        bool tLog;
        bool tMenu, tFxList; int tPile = -1; bool tPileCost; Vector2 tPileScroll, tFxScroll;
        Action tRestart;        // メニューの「同じデッキで最初から」
        Vector2 tLogScroll;

        static readonly Color[] RarCol =
        {
            new Color(0.55f, 0.54f, 0.6f), new Color(0.72f, 0.78f, 0.86f), new Color(0.9f, 0.9f, 0.95f), new Color(0.95f, 0.78f, 0.36f), new Color(0.94f, 0.75f, 1f)
        };
        static Color RarityColor(string r) => RarCol[r == "UR" ? 4 : r == "SSR" ? 3 : r == "SR" ? 2 : r == "R" ? 1 : 0];

        /// <summary>first：-1＝ランダム、0＝自分が先攻、1＝後攻。cpuMull：CPU も手札を交換するか（EASY はしない）</summary>
        public void StartTcg(string title, string myName, System.Collections.Generic.List<string> myDeck, string cpuName, System.Collections.Generic.List<string> cpuDeck, Action<int> done, int first = -1, bool cpuMull = true)
        {
            var done0 = done;
            done = w => { Daily.Add("tcg"); if (w == 0) Daily.Add("tcgwin"); done0?.Invoke(w); };   // 毎日ミッション
            tg = Game.New(myName, myDeck, cpuName, cpuDeck, first, true);
            speed = Options.Speed; TcgFxReset(tg);
            tMull.Clear(); tBoard = false; tCpuMull = cpuMull; tAnnT = 0;
            tMenu = tFxList = false; tPile = -1;
            var a = (title, myName, myDeck.ToList(), cpuName, cpuDeck.ToList(), done0, first, cpuMull);
            tRestart = () => StartTcg(a.title, a.myName, a.Item3.ToList(), a.cpuName, a.Item5.ToList(), a.done0, a.first, a.cpuMull);
            tTitle = title; tDone = done; tSel = null; tAtk = null; tEquipPick = false; tZoom = null; tZoomU = null; tLog = false;
            tCpuT = 1f;
            PlayBgm(UnityEngine.Random.value < 0.5f ? "battle1" : "battle4");
            Go("tcg");
        }

        void TcgUpdate(float dt)
        {
            if (tg == null) return;
            foreach (var pl in tg.p)
            {
                pl.shake = Mathf.Max(0, pl.shake - dt); pl.popT = Mathf.Max(0, pl.popT - dt);
                foreach (var x in pl.chars) { x.shake = Mathf.Max(0, x.shake - dt); x.flash = Mathf.Max(0, x.flash - dt); x.popT = Mathf.Max(0, x.popT - dt); }
            }
            if (tg.status == "playing" && tg.phase != "mulligan" && tg.P(tg.cur).cpu)
            {
                if (fxCur == null && fxQ.Count == 0) tCpuT -= dt * speed;   // 演出の間は待つ
                if (tCpuT <= 0) { Cpu.Step(tg, tg.cur); tCpuT = 0.7f; }
            }
        }

        // ---- カード1枚を描く ----
        static string TypeName(CardDef d) => d.type == "equip" ? "装備" : d.type == "magic" ? "魔法" : d.type == "item" ? "アイテム" : d.type == "system" ? "システム" : d.type == "cost" ? "コスト" : d.type;

        /// <summary>カード1枚（ブラウザ版と同じ作り：枠・絵・名前の札・COST/HP/ATK の六角形）</summary>
        void DrawCard(Rect r, CardDef d, TUnit u = null, int owner = 0, bool dim = false, bool glow = false)
        {
            var o = GUI.color;
            float q = r.width / 100f;   // ブラウザ版の cqi（カード幅の1%）
            if (glow) CardLook.Draw(new Rect(r.x - 3, r.y - 3, r.width + 6, r.height + 6), Ui.White, 8 * q + 3, new Color(1f, 0.85f, 0.35f, 0.95f));
            CardLook.Draw(r, CardLook.Frame(d.rarity), 7 * q);
            CardLook.Draw(new Rect(r.x + 1.8f * q, r.y + 1.8f * q, r.width - 3.6f * q, r.height - 3.6f * q), Ui.White, 6 * q, new Color(0.082f, 0.047f, 0.118f));
            float pad = 3.5f * q, gap = 2.2f * q;
            var c = new Rect(r.x + pad, r.y + pad, r.width - pad * 2, r.height - pad * 2);
            float statH = Mathf.Max(18, 27 * q), nameH = Mathf.Max(10, 11 * q);
            var art = new Rect(c.x, c.y, c.width, c.height - statH - nameH - gap * 2);
            if (dim) GUI.color = new Color(0.5f, 0.5f, 0.55f);
            Ui.Cover(art, Img.Card(d.id), 0.82f);
            GUI.color = o;
            var ln = new Color(0.91f, 0.91f, 0.95f, 0.75f);
            Ui.Fill(new Rect(art.x, art.y, art.width, 1), ln); Ui.Fill(new Rect(art.x, art.yMax - 1, art.width, 1), ln);
            Ui.Fill(new Rect(art.x, art.y, 1, art.height), ln); Ui.Fill(new Rect(art.xMax - 1, art.y, 1, art.height), ln);
            // 絵の上の札（守護・装備・進化）
            float tx = art.x + 2, th = Mathf.Max(10, 9 * q);
            void Tag(string s, bool kw)
            {
                float w = s.Length * th * 0.8f + 6;
                Ui.Fill(new Rect(tx, art.yMax - th - 2, w, th), kw ? Ui.Gold : new Color(0.06f, 0.03f, 0.09f, 0.85f));
                Ui.Text(new Rect(tx, art.yMax - th - 2, w, th), s, Mathf.Max(7, Mathf.RoundToInt(th * 0.72f)), kw ? new Color(0.16f, 0.1f, 0.06f) : Ui.Gold2, TextAnchor.MiddleCenter, false);
                tx += w + 2;
            }
            if (d.IsChar && (u != null && tg != null ? tg.Guard(u) : d.job == "defender")) Tag("守護", true);
            if (d.type == "evolution") Tag("進化", false);
            if (u != null && u.eq.Count > 0) Tag("装備" + u.eq.Count, false);
            // 名前の札
            var nr = new Rect(c.x, art.yMax + gap, c.width, nameH);
            CardLook.Draw(nr, CardLook.Shape("#2a2530", "#07050a", 0.05f));
            var nm = d.name;
            int nfs = Mathf.Clamp(Mathf.FloorToInt(nr.width * 0.9f / Mathf.Max(1, nm.Length)), 6, Mathf.Max(7, Mathf.RoundToInt(nameH * 0.8f)));
            if (nfs < 7) { nm = nm.Replace("童話お供 ", "").Replace("童話 ", "").Replace("時計塔の", ""); nfs = Mathf.Clamp(Mathf.FloorToInt(nr.width * 0.9f / Mathf.Max(1, nm.Length)), 6, Mathf.Max(7, Mathf.RoundToInt(nameH * 0.8f))); }
            Ui.Text(nr, nm, nfs, Color.white, TextAnchor.MiddleCenter, false);
            // COST / HP / ATK
            var sr = new Rect(c.x, nr.yMax + gap, c.width, statH);
            float g2 = 1.5f * q, cw = (sr.width - g2 * 2) / 3f;
            var r0 = new Rect(sr.x, sr.y, cw, sr.height);
            if (d.type == "evolution") CardLook.Stat(r0, "EVO", "★", "#9a52e8", "#4a1a86", CardLook.Yellow, q);
            else CardLook.Stat(r0, "COST", d.type == "cost" ? "−" : d.cost.ToString(), "#9a52e8", "#4a1a86", CardLook.Yellow, q);
            if (d.IsChar)
            {
                int A = u != null && tg != null ? tg.Atk(owner, u) : d.atk, H = u != null && tg != null ? tg.CurHp(owner, u) : d.hp;
                int MH = u != null && tg != null ? tg.MaxHp(owner, u) : d.hp;
                var hc = u != null && u.dmg > 0 ? CardLook.Down : MH > d.hp ? CardLook.Up : CardLook.Yellow;
                var ac = A > d.atk ? CardLook.Up : A < d.atk ? CardLook.Down : Color.white;
                CardLook.Stat(new Rect(sr.x + cw + g2, sr.y, cw, sr.height), "HP", H.ToString(), "#2c2833", "#0a080c", hc, q);
                CardLook.Stat(new Rect(sr.x + (cw + g2) * 2, sr.y, cw, sr.height), "ATK", A.ToString(), "#ff5040", "#a3121b", ac, q);
            }
            else
            {
                var tr = new Rect(sr.x + cw + g2, sr.y, cw * 2 + g2, sr.height);
                CardLook.Draw(tr, CardLook.Shape("#2c2833", "#0a080c", 0.1f));
                Ui.Text(tr, TypeName(d), Mathf.Max(8, Mathf.RoundToInt(9 * q)), Color.white, TextAnchor.MiddleCenter, false);
            }
        }

        void UnitPop(TUnit u, Rect r)
        {
            if (u.flash > 0) Ui.Fill(r, new Color(1, 0.15f, 0.15f, u.flash));
            if (u.popT > 0 && u.pop != null)
            {
                float t = 1.1f - u.popT; var c = u.popCol; c.a = Mathf.Clamp01(u.popT * 2);
                Ui.Text(new Rect(r.x - 10, r.y + r.height * 0.3f - t * 28, r.width + 20, 34), u.pop, 24, c, TextAnchor.MiddleCenter, false);
            }
        }

        // ---- 対戦画面 ----
        void TcgGUI()
        {
            var g = tg; if (g == null) { Go("title"); return; }
            float W = Ui.W, H = Ui.H;
            Ui.Fill(new Rect(0, 0, W, H), new Color(0.13f, 0.07f, 0.19f));
            var TH = Theme.Cur; Theme.DrawBg(new Rect(0, 0, W, H), TH);
            bool myTurn = g.cur == 0 && g.status == "playing";
            bool over = tZoom != null || tZoomU != null || tLog || tMenu || tFxList || tPile >= 0 || g.status != "playing" || g.phase == "mulligan" || (g.pending != null && g.pending.pi == 0);
            Ui.Block = over;
            var me = g.P(0); var op = g.P(1);
            const float LW = 200, RW = 176;
            float fx = LW + 14, fw = W - LW - RW - 28;   // 真ん中（場と手札）
            Theme.DrawTop(new Rect(fx + fw * 0.1f, 0, fw * 0.8f, 0), TH);

            // ---- 左の列：相手のマスター → 情報 → 自分のマスター ----
            var opBar = new Rect(8, 6, LW, 68);
            MasterBar(opBar, op, 1, g);
            SysStrip(new Rect(8, opBar.yMax + 4, LW, 40), op, over);
            var myBar = new Rect(8, H - 74, LW, 68);
            SysStrip(new Rect(8, myBar.y - 44, LW, 40), me, over);
            MasterBar(myBar, me, 0, g);
            var info = new Rect(8, opBar.yMax + 50, LW, myBar.y - 50 - (opBar.yMax + 50));
            Ui.Box(info, new Color(TH.mat.r * 0.6f, TH.mat.g * 0.6f, TH.mat.b * 0.6f, 0.9f), new Color(TH.line.r, TH.line.g, TH.line.b, 0.35f), 1);
            string phaseNm = g.status != "playing" ? "対戦終了" : !myTurn ? "相手のターン" : g.phase == "battle" ? "バトルフェイズ" : "メインフェイズ";
            Ui.Text(new Rect(info.x + 6, info.y + 4, info.width - 12, 20), $"{phaseNm}　ターン{g.turn}", 12, Ui.Gold2, TextAnchor.MiddleLeft, false);
            bool masterOk = false;
            var targets = tAtk != null ? g.AttackTargets(0, tAtk, out masterOk) : null;
            string hint = tEquipPick ? "装備するキャラを選んでね" : tAtk != null ? (masterOk ? "攻撃する相手（キャラか、左上の相手のHP）を押してね" : "守護キャラがいるので、守護キャラしか攻撃できない") : g.log.Count > 0 ? g.log[g.log.Count - 1] : "";
            Ui.Text(new Rect(info.x + 6, info.y + 26, info.width - 12, info.height - 92), hint, 11, Color.white);
            if (Ui.Button(new Rect(info.x + 6, info.yMax - 62, info.width / 2 - 9, 26), "メニュー", 11, new Color(0.25f, 0.2f, 0.35f))) tMenu = true;
            if (Ui.Button(new Rect(info.x + info.width / 2 + 3, info.yMax - 62, info.width / 2 - 9, 26), "場の効果", 11, new Color(0.25f, 0.2f, 0.35f))) { tFxList = true; tFxScroll = Vector2.zero; }
            if (Ui.Button(new Rect(info.x + 6, info.yMax - 32, info.width / 2 - 9, 26), "履歴", 11, new Color(0.25f, 0.2f, 0.35f))) { tLog = true; tLogScroll = new Vector2(0, 99999); }
            if (Ui.Button(new Rect(info.x + info.width / 2 + 3, info.yMax - 32, info.width / 2 - 9, 26), "速さ " + SpeedLabel[speed].Replace("▶", "").Trim(), 11, new Color(0.25f, 0.2f, 0.35f))) speed = speed % 3 + 1;
            // 相手のHPを押してマスター攻撃
            if (tAtk != null && masterOk)
            {
                Ui.Fill(new Rect(opBar.x - 3, opBar.y - 3, opBar.width + 6, opBar.height + 6), new Color(1f, 0.85f, 0.35f, 0.4f + 0.3f * Mathf.Sin(Time.time * 6)));
                MasterBar(opBar, op, 1, g);
                Ui.Text(new Rect(opBar.x, opBar.yMax - 16, opBar.width - 6, 14), "ここを押してマスターを攻撃", 9, new Color(1f, 0.9f, 0.5f), TextAnchor.MiddleRight, false);
                if (!over && Ui.Hit(opBar)) { g.Attack(0, tAtk, null); tAtk = null; }
            }
            else if (!over)
            {
                if (Ui.Hit(opBar)) { tPile = 1; tPileCost = false; tPileScroll = Vector2.zero; }
                if (Ui.Hit(myBar)) { tPile = 0; tPileCost = false; tPileScroll = Vector2.zero; }
            }

            // ---- 真ん中：相手の場・自分の場・手札 ----
            float gap = 8;
            float handTop = H * 0.665f;
            float rowH = (handTop - 6 - 16 - 6) / 2f;                         // 場の1列の高さ
            float cw = Mathf.Min((fw - 4 * gap) / 5f, rowH / 1.45f), chh = cw * 1.45f;
            float rx0 = fx + (fw - (cw * 5 + gap * 4)) / 2;
            float oy = 6, yy = oy + rowH + 16 + (rowH - chh);
            Ui.Fill(new Rect(fx, oy + rowH + 7, fw, 2), new Color(TH.line.r, TH.line.g, TH.line.b, 0.4f));   // 真ん中の線
            for (int i = 0; i < Rule.CharMax; i++)
            {
                var r = new Rect(rx0 + i * (cw + gap), oy, cw, chh);
                if (i >= op.chars.Count) { Theme.EmptySlot(r, TH); continue; }
                var x = op.chars[i];
                float sx = x.shake > 0 ? Mathf.Sin(Time.time * 70) * 5 * (x.shake / 0.35f) : 0;
                var rr = new Rect(r.x + sx, r.y, r.width, r.height);
                bool isT = targets != null && targets.Contains(x);
                DrawCard(rr, x.D, x, 1, false, isT);
                UnitPop(x, rr);
                if (!over && Ui.Hit(rr))
                {
                    if (isT) { g.Attack(0, tAtk, x); tAtk = null; }
                    else { tZoomU = x; tZoomOwner = 1; }
                }
            }
            for (int i = 0; i < Rule.CharMax; i++)
            {
                var r = new Rect(rx0 + i * (cw + gap), yy, cw, chh);
                if (i >= me.chars.Count) { Theme.EmptySlot(r, TH); continue; }
                var x = me.chars[i];
                float sx = x.shake > 0 ? Mathf.Sin(Time.time * 70) * 5 * (x.shake / 0.35f) : 0;
                var rr = new Rect(r.x + sx, r.y - (tAtk == x ? 10 : 0), r.width, r.height);
                bool canA = myTurn && g.phase == "battle" && g.AtkWhy(0, x) == "";
                bool eqT = tEquipPick && tSel != null && g.EquipOk(0, tSel, x);
                DrawCard(rr, x.D, x, 0, myTurn && g.phase == "battle" && !canA, canA || eqT || tAtk == x);
                UnitPop(x, rr);
                if (!over && Ui.Hit(rr))
                {
                    if (eqT && tSel != null) { g.Play(0, tSel, x); tSel = null; tEquipPick = false; }
                    else if (canA) tAtk = tAtk == x ? null : x;
                    else { tZoomU = x; tZoomOwner = 0; }
                }
            }
            // 手札
            Ui.Fill(new Rect(fx, handTop - 4, fw, H - handTop + 4), new Color(0.08f, 0.04f, 0.12f, 0.6f));
            float hh = H - handTop - 6, hw = hh / 1.45f;
            int n = me.hand.Count;
            float step = n <= 1 ? 0 : Mathf.Min(hw + 6, (fw - 8 - hw) / (n - 1));
            float hx0 = fx + (fw - (n <= 1 ? hw : step * (n - 1) + hw)) / 2;
            for (int i = 0; i < n; i++)
            {
                var c = me.hand[i];
                var r = new Rect(hx0 + i * step, handTop + 2 + (tSel == c ? -14 : 0), hw, hh);
                bool can = myTurn && g.WhyNot(0, c) == "";
                DrawCard(r, c.D, null, 0, myTurn && !can, tSel == c);
                if (!over && Ui.Hit(r)) { tSel = tSel == c ? null : c; tEquipPick = false; tAtk = null; }
            }

            // ---- 右の列：操作ボタン ----
            var rp = new Rect(W - RW - 8, 6, RW, H - 12);
            Ui.Box(rp, new Color(TH.mat.r * 0.6f, TH.mat.g * 0.6f, TH.mat.b * 0.6f, 0.9f), new Color(TH.line.r, TH.line.g, TH.line.b, 0.5f), 1);
            if (!string.IsNullOrEmpty(tTitle)) Ui.Text(new Rect(rp.x + 6, rp.y + 6, rp.width - 12, 40), tTitle, 11, Ui.Gold2, TextAnchor.UpperCenter);
            float bx = rp.x + 8, bw = rp.width - 16, by = rp.yMax - 8;
            if (myTurn && tSel != null)
            {
                var why = g.WhyNot(0, tSel);
                by -= 34; if (Ui.Button(new Rect(bx, by, bw, 34), "× 選ぶのをやめる", 12, new Color(0.3f, 0.3f, 0.45f))) { tSel = null; tEquipPick = false; }
                by -= 40; if (Ui.Button(new Rect(bx, by, bw, 34), "詳しく見る", 12, new Color(0.3f, 0.3f, 0.45f))) tZoom = tSel;
                by -= 48; if (Ui.Button(new Rect(bx, by, bw, 42), "コストに置く", 14, null, tSel != null && g.CostWhy(0) == "")) { g.PlaceCost(0, tSel); tSel = null; }
                by -= 54; if (Ui.Button(new Rect(bx, by, bw, 48), "使う", 17, new Color(0.75f, 0.2f, 0.3f), why == ""))
                {
                    if (tSel.D.type == "equip") tEquipPick = true;
                    else { g.Play(0, tSel); tSel = null; }
                }
                if (tSel != null)
                {
                    Ui.Text(new Rect(bx, by - 120, bw, 116), $"<b>{tSel.D.name}</b>\n" + (why != "" && !tEquipPick ? $"<color=#ffcc99>{why}</color>" : tEquipPick ? "装備するキャラを押してね" : "使えます"), 11, Color.white, TextAnchor.LowerLeft);
                }
            }
            else if (myTurn)
            {
                var ew = g.EndWhy(0);
                by -= 52; if (Ui.Button(new Rect(bx, by, bw, 48), "ターン終了", 16, TH.btn * 0.75f + new Color(0, 0, 0, 0.25f), ew == "")) { g.EndTurn(0); tAtk = null; tSel = null; tCpuT = 0.9f; }
                if (g.phase == "main") { by -= 58; if (Ui.Button(new Rect(bx, by, bw, 52), "バトルへ ▶", 17, TH.btn)) { g.ToBattle(0); tAtk = null; } }
                else { by -= 58; Ui.Text(new Rect(bx, by, bw, 52), "光っているキャラを押して攻撃", 12, Ui.Gold2, TextAnchor.MiddleCenter); }
                if (ew != "") Ui.Text(new Rect(bx, by - 64, bw, 60), ew, 11, new Color(1f, 0.8f, 0.6f), TextAnchor.LowerCenter);
                else Ui.Text(new Rect(bx, by - 80, bw, 76), "手札を押すと、使う・コストに置くを選べます。", 11, new Color(1, 1, 1, 0.7f), TextAnchor.LowerCenter);
            }
            else if (g.status == "playing") Ui.Text(new Rect(bx, rp.y + rp.height / 2 - 20, bw, 40), "相手が考えています…", 14, Color.white, TextAnchor.MiddleCenter);

            Ui.Block = false;
            if (tAnnT > 0 && tAnn != null)   // ボス能力などのお知らせ
            {
                tAnnT -= Time.deltaTime; var ar = new Rect(fx + fw / 2 - 200, H * 0.42f, 400, 44);
                Ui.Box(ar, new Color(0.45f, 0.08f, 0.15f, 0.92f * Mathf.Clamp01(tAnnT * 2)), new Color(1f, 0.85f, 0.4f), 2);
                Ui.Text(ar, tAnn, 17, Color.white, TextAnchor.MiddleCenter);
            }
            if (g.phase == "mulligan") { MullGUI(g); return; }
            if (g.status == "playing") { LinesGUI(fx, fw); FxGUI(fx, fw); }
            if (tZoom != null || tZoomU != null) ZoomGUI();
            else if (g.pending != null && g.pending.pi == 0 && g.status == "playing") PickGUI(g);
            else if (tLog) TcgLogGUI();
            else if (tMenu && g.status == "playing") TcgMenuGUI();
            else if (tFxList) TcgFxListGUI(g);
            else if (tPile >= 0) TcgPileGUI(g);
            else if (g.status != "playing") TcgOverGUI();
        }

        // マスターのバー（左の列。HP の玉・名前・枚数・コスト）
        void MasterBar(Rect r, Player pl, int pi, Game g)
        {
            Ui.Box(r, new Color(0.18f, 0.1f, 0.28f, 0.95f), Ui.Gold, 1.5f);
            float sx = pl.shake > 0 ? Mathf.Sin(Time.time * 70) * 4 : 0;
            var orb = new Rect(r.x + 5 + sx, r.y + 6, 44, 44);
            CardLook.Draw(orb, Ui.White, 22, new Color(0.75f, 0.15f, 0.25f));
            CardLook.Num(orb, pl.hp.ToString(), 20, Color.white, false);
            Ui.Text(new Rect(r.x + 4, r.y + 50, 50, 14), "HP", 9, new Color(1, 1, 1, 0.7f), TextAnchor.MiddleCenter, false);
            float tx = r.x + 56, tw = r.width - 60;
            Ui.Text(new Rect(tx, r.y + 2, tw, 18), pl.name, 12, Color.white, TextAnchor.MiddleLeft, false);
            Ui.Text(new Rect(tx, r.y + 19, tw, 14), $"手札{pl.hand.Count} 山札{pl.deck.Count} 墓地{pl.grave.Count}" + (pl.evo.Count > 0 ? $" 進化{pl.evo.Count}" : ""), 9, new Color(1, 1, 1, 0.75f), TextAnchor.MiddleLeft, false);
            Ui.Text(new Rect(tx, r.y + 34, tw, 14), $"コスト {pl.Available}/{pl.cost.Count}", 10, Ui.Gold2, TextAnchor.MiddleLeft, false);
            float pw = (tw - 2) / Rule.CostMax;
            for (int i = 0; i < Rule.CostMax; i++)
            {
                var c = new Rect(tx + i * pw, r.y + 51, pw - 2, 10);
                Color col = i < pl.cost.Count ? (pl.cost[i].used ? new Color(0.35f, 0.3f, 0.4f) : new Color(0.75f, 0.5f, 1f)) : new Color(1, 1, 1, 0.1f);
                Ui.Fill(c, col);
            }
            if (pl.popT > 0 && pl.pop != null)
                Ui.Text(new Rect(orb.x + 30, orb.y - (1.1f - pl.popT) * 24, 80, 30), pl.pop, 20, pl.pop.StartsWith("+") ? new Color(0.5f, 1f, 0.7f) : new Color(1f, 0.4f, 0.45f), TextAnchor.MiddleLeft, false);
        }

        // システムの札（2×2）
        void SysStrip(Rect r, Player pl, bool over)
        {
            float w = (r.width - 4) / 2f, h = (r.height - 4) / 2f;
            for (int i = 0; i < Rule.SysMax; i++)
            {
                var c = new Rect(r.x + (i % 2) * (w + 4), r.y + (i / 2) * (h + 4), w, h);
                if (i >= pl.sys.Count) { Ui.Box(c, new Color(0.2f, 0.12f, 0.28f, 0.35f), new Color(1, 1, 1, 0.08f), 1); continue; }
                var s = pl.sys[i];
                Ui.Box(c, new Color(0.25f, 0.4f, 0.55f, 0.95f), Ui.Gold, 1);
                Ui.Text(new Rect(c.x + 3, c.y, c.width - 6, c.height), s.D.name.Replace("時計塔の", "").Replace("童話 ", ""), 9, Color.white, TextAnchor.MiddleCenter, false);
                if (!over && Ui.Hit(c)) tZoom = s;
            }
        }

        // ---- カードの効果で「選ぶ」窓 ----
        System.Collections.Generic.List<object> tPickSel = new System.Collections.Generic.List<object>();
        Sereness.Tcg.Pick tPickFor;
        Vector2 tPickScroll;
        void PickGUI(Game g)
        {
            var k = g.pending;
            if (tPickFor != k) { tPickFor = k; tPickSel.Clear(); tPickScroll = Vector2.zero; }
            Ui.Fill(new Rect(0, 0, Ui.W, Ui.H), new Color(0, 0, 0, 0.6f));
            float bwid = Mathf.Min(Ui.W - 40, 820);
            var box = new Rect((Ui.W - bwid) / 2, 16, bwid, Ui.H - 32);
            Ui.Box(box, new Color(0.13f, 0.08f, 0.22f, 0.98f), Ui.Gold, 2);
            Ui.Text(new Rect(box.x + 10, box.y + 8, box.width - 20, 46), k.label + (k.max > 1 ? $"（{k.max}つまで）" : ""), 13, Ui.Gold2, TextAnchor.UpperLeft);
            var area = new Rect(box.x + 8, box.y + 58, box.width - 16, box.height - 120);
            bool cards = k.opts.All(o => !(o is string));
            float cw = 96, chh = cw * 1.45f, gap = 10;
            int cols = Mathf.Max(1, Mathf.FloorToInt((area.width - 18 + gap) / (cw + gap)));
            float contentH = cards ? Mathf.Ceil(k.opts.Count / (float)cols) * (chh + gap) : k.opts.Count * 48;
            tPickScroll = Ui.Scroll(area, tPickScroll, new Rect(0, 0, area.width - 18, Mathf.Max(area.height, contentH)));
            for (int i = 0; i < k.opts.Count; i++)
            {
                var o = k.opts[i]; bool on = tPickSel.Contains(o);
                Rect r;
                if (cards) r = new Rect((i % cols) * (cw + gap), (i / cols) * (chh + gap), cw, chh);
                else r = new Rect(0, i * 48, area.width - 18, 42);
                if (o is TUnit u) DrawCard(r, u.D, u, g.Owner(u) < 0 ? 0 : g.Owner(u), false, on);
                else if (o is Card c) DrawCard(r, c.D, null, 0, false, on);
                else
                {
                    Ui.Box(r, on ? new Color(0.55f, 0.25f, 0.45f) : new Color(0.25f, 0.18f, 0.38f), on ? new Color(1f, 0.85f, 0.4f) : Ui.Gold, on ? 2 : 1);
                    Ui.Text(new Rect(r.x + 8, r.y, r.width - 16, r.height), o.ToString(), 13, Color.white, TextAnchor.MiddleLeft, false);
                }
                if (o is TUnit u2 && g.Owner(u2) == 1) Ui.Text(new Rect(r.x, r.yMax - 14, r.width, 12), "相手", 9, new Color(1f, 0.6f, 0.6f), TextAnchor.MiddleCenter, false);
                if (Ui.Hit(r))
                {
                    if (on) tPickSel.Remove(o);
                    else if (k.max <= 1) { tPickSel.Clear(); tPickSel.Add(o); }
                    else if (tPickSel.Count < k.max) tPickSel.Add(o);
                }
            }
            GUI.EndScrollView();
            float by = box.yMax - 54, bw = k.optional ? 220 : 300, bx0 = box.x + (box.width - (k.optional ? bw * 2 + 10 : bw)) / 2;
            if (Ui.Button(new Rect(bx0, by, bw, 44), "決定", 15, new Color(0.75f, 0.2f, 0.3f), tPickSel.Count > 0))
            { var sel = tPickSel.ToList(); tPickSel.Clear(); tPickFor = null; g.Answer(sel); }
            if (k.optional && Ui.Button(new Rect(bx0 + bw + 10, by, bw, 44), "選ばない", 14, new Color(0.3f, 0.3f, 0.45f)))
            { tPickSel.Clear(); tPickFor = null; g.Answer(new System.Collections.Generic.List<object>()); }
        }

        // カードを大きく見る（左にカード、右に説明とボタン）
        void ZoomGUI()
        {
            var d = tZoom != null ? tZoom.D : tZoomU.D;
            Ui.Fill(new Rect(0, 0, Ui.W, Ui.H), new Color(0, 0, 0, 0.75f));
            float h = Ui.H - 40, w = h / 1.45f, total = w + 20 + 420, x0 = (Ui.W - total) / 2;
            DrawCard(new Rect(x0, 20, w, h), d, tZoomU, tZoomOwner);
            var tr = new Rect(x0 + w + 20, 20, 420, Ui.H - 40 - 160);
            Ui.Box(tr, new Color(0.13f, 0.08f, 0.22f, 0.97f), Ui.Gold, 1.5f);
            var jobNm = d.job == "attacker" ? "アタッカー" : d.job == "defender" ? "ディフェンダー（守護）" : d.job == "supporter" ? "サポーター" : d.job == "sorcerer" ? "ソーサラー" : "";
            string body = $"<b>{d.name}</b>　{d.rarity}・コスト{d.cost}{(d.IsChar ? $"\nATK {d.atk}／HP {d.hp}　{jobNm}" : d.type == "equip" ? $"\n装備：ATK+{d.eqAtk}／HP+{d.eqHp}" : "")}\n\n{d.text}";
            if (tZoomU != null && tZoomU.eq.Count > 0) body += "\n\n装備：" + string.Join("、", tZoomU.eq.Select(e => e.D.name));
            Ui.Text(new Rect(tr.x + 12, tr.y + 10, tr.width - 24, tr.height - 20), body, 13);
            var aw = tZoom != null && tg.P(0).sys.Contains(tZoom) ? Effects.ActWhy(tg, 0, tZoom) : null;
            var uw = tZoomU != null && tg.Owner(tZoomU) == 0 ? Effects.UActWhy(tg, 0, tZoomU) : null;
            float bx = tr.x, bw = tr.width, by = Ui.H - 20;
            by -= 46; if (Ui.Button(new Rect(bx, by, bw, 44), "閉じる", 14, new Color(0.3f, 0.3f, 0.45f))) { tZoom = null; tZoomU = null; }
            if (uw != null)
            {
                by -= 52; if (Ui.Button(new Rect(bx, by, bw, 46), Effects.UActName(tZoomU), 14, new Color(0.75f, 0.2f, 0.3f), uw == "")) { var u = tZoomU; tZoomU = null; Effects.UActivate(tg, 0, u); }
                if (uw != "") Ui.Text(new Rect(bx, by - 24, bw, 22), uw, 11, new Color(1f, 0.8f, 0.6f), TextAnchor.MiddleCenter, false);
            }
            if (aw != null)
            {
                by -= 52; if (Ui.Button(new Rect(bx, by, bw, 46), "発動する", 15, new Color(0.75f, 0.2f, 0.3f), aw == "")) { var s = tZoom; tZoom = null; Effects.Activate(tg, 0, s); }
                if (aw != "") Ui.Text(new Rect(bx, by - 24, bw, 22), aw, 11, new Color(1f, 0.8f, 0.6f), TextAnchor.MiddleCenter, false);
            }
        }

        void TcgLogGUI()
        {
            Dialog(out var inner, "対戦の履歴");
            var L = tg.log; float rowH = 22;
            tLogScroll = Ui.Scroll(new Rect(inner.x, inner.y, inner.width, inner.height - 50), tLogScroll, new Rect(0, 0, inner.width - 18, L.Count * rowH));
            for (int i = 0; i < L.Count; i++) Ui.Text(new Rect(0, i * rowH, inner.width - 18, rowH), L[i], 10, L[i].StartsWith("#") ? Ui.Gold2 : Color.white, TextAnchor.MiddleLeft, false);
            GUI.EndScrollView();
            if (Ui.Button(new Rect(inner.x, inner.yMax - 42, inner.width, 38), "閉じる", 13, new Color(0.3f, 0.3f, 0.4f))) tLog = false;
        }

        // ---- メニュー（最初から・やめる・デザイン変更） ----
        void TcgMenuGUI()
        {
            Dialog(out var inner, "メニュー");
            float y = inner.y, w = inner.width;
            if (Ui.Button(new Rect(inner.x, y, w, 44), "同じデッキで最初から", 14, new Color(0.75f, 0.2f, 0.3f))) { tMenu = false; tRestart?.Invoke(); return; }
            y += 52;
            if (Ui.Button(new Rect(inner.x, y, w, 40), "タイトルに戻る（この対戦は報酬なし）", 13, new Color(0.3f, 0.3f, 0.45f))) { tMenu = false; tg = null; Cpu.SkipPlay = Cpu.SkipAtk = 0; PlayBgm("select"); Go("title"); return; }
            y += 52;
            Ui.Text(new Rect(inner.x, y, w, 20), "デザイン変更（対戦画面の背景）", 12, Ui.Gold2, TextAnchor.MiddleLeft, false); y += 24;
            var T = Theme.All; int cols = 3; float bw = (w - 8 * (cols - 1)) / cols;
            for (int i = 0; i < T.Length; i++)
            {
                var t = T[i]; bool on = Theme.Cur.k == t.k;
                if (Ui.Button(new Rect(inner.x + (i % cols) * (bw + 8), y + (i / cols) * 40, bw, 34), (on ? "● " : "") + t.name, 12, on ? new Color(0.6f, 0.45f, 0.15f) : t.btn * 0.8f)) Theme.Set(t.k);
            }
            y += Mathf.Ceil(T.Length / (float)cols) * 40 + 6;
            Ui.Text(new Rect(inner.x, y, w, inner.yMax - 48 - y), "ルール：先に相手のHPを0にした方の勝ち。コストゾーンに置いたカードが使えるコストになります（1ターンに1枚）。", 11, new Color(1, 1, 1, 0.75f));
            if (Ui.Button(new Rect(inner.x, inner.yMax - 42, w, 38), "閉じる", 13, new Color(0.3f, 0.3f, 0.4f))) tMenu = false;
        }

        // ---- 場の効果（場のキャラとシステムの効果の一覧） ----
        void TcgFxListGUI(Game g)
        {
            Dialog(out var inner, "場の効果");
            var rows = new System.Collections.Generic.List<(string who, string head, string text)>();
            foreach (var pi in new[] { 1, 0 })
            {
                var p = g.P(pi);
                foreach (var x in p.chars)
                {
                    var d = x.D; string eq = x.eq.Count > 0 ? "（装備：" + string.Join("、", x.eq.Select(e => e.D.name)) + "）" : "";
                    rows.Add((p.name, $"{d.name}　ATK{g.Atk(pi, x)} / HP{g.CurHp(pi, x)}", d.text + eq));
                }
                foreach (var c in p.sys) rows.Add((p.name, c.D.name, c.D.text));
            }
            var area = new Rect(inner.x, inner.y, inner.width, inner.height - 50); float rh = 58;
            if (rows.Count == 0) Ui.Text(area, "場にカードはありません", 13, new Color(1, 1, 1, 0.7f), TextAnchor.UpperCenter);
            tFxScroll = Ui.Scroll(area, tFxScroll, new Rect(0, 0, area.width - 20, rows.Count * rh));
            for (int i = 0; i < rows.Count; i++)
            {
                var r = rows[i]; var rr = new Rect(0, i * rh, area.width - 20, rh - 4);
                Ui.Box(rr, new Color(1, 1, 1, 0.05f), new Color(1, 1, 1, 0.12f), 1);
                Ui.Text(new Rect(rr.x + 6, rr.y + 2, 90, 18), r.who, 10, new Color(1, 1, 1, 0.6f), TextAnchor.MiddleLeft, false);
                Ui.Text(new Rect(rr.x + 96, rr.y + 2, rr.width - 100, 18), r.head, 12, Ui.Gold2, TextAnchor.MiddleLeft, false);
                Ui.Text(new Rect(rr.x + 6, rr.y + 20, rr.width - 12, rh - 24), r.text, 10, Color.white);
            }
            GUI.EndScrollView();
            if (Ui.Button(new Rect(inner.x, inner.yMax - 42, inner.width, 38), "閉じる", 13, new Color(0.3f, 0.3f, 0.4f))) tFxList = false;
        }

        // ---- 墓地・コストゾーンを見る（マスターのバーを押す） ----
        void TcgPileGUI(Game g)
        {
            var p = g.P(tPile);
            Dialog(out var inner, tPileCost ? $"{p.name}のコストゾーン（{p.cost.Count}/{Rule.CostMax}）" : $"{p.name}の墓地（{p.grave.Count}枚）");
            float tw = (inner.width - 8) / 2;
            if (Ui.Button(new Rect(inner.x, inner.y, tw, 30), $"墓地（{p.grave.Count}）", 12, !tPileCost ? new Color(0.6f, 0.45f, 0.15f) : new Color(0.25f, 0.2f, 0.4f))) { tPileCost = false; tPileScroll = Vector2.zero; }
            if (Ui.Button(new Rect(inner.x + tw + 8, inner.y, tw, 30), $"コストゾーン（{p.Available}/{p.cost.Count}）", 12, tPileCost ? new Color(0.6f, 0.45f, 0.15f) : new Color(0.25f, 0.2f, 0.4f))) { tPileCost = true; tPileScroll = Vector2.zero; }
            var L = tPileCost ? p.cost.Select(c => (c.card, c.used)).ToList() : p.grave.Select(c => (card: c, used: false)).ToList();
            var area = new Rect(inner.x, inner.y + 38, inner.width, inner.height - 38 - 50);
            if (tPileCost) Ui.Text(new Rect(area.x, area.y, area.width, 18), "1枚につき1コスト。暗いカードはこのターン使用済み。", 10, new Color(1, 1, 1, 0.7f), TextAnchor.MiddleLeft, false);
            if (tPileCost) { area.y += 20; area.height -= 20; }
            int cols = 6; float gap = 6, cw = (area.width - 20 - gap * (cols - 1)) / cols, ch = cw * 1.4f;
            if (L.Count == 0) Ui.Text(area, tPileCost ? "コストゾーンは空です" : "墓地にカードはありません", 13, new Color(1, 1, 1, 0.7f), TextAnchor.UpperCenter);
            tPileScroll = Ui.Scroll(area, tPileScroll, new Rect(0, 0, area.width - 20, Mathf.Ceil(L.Count / (float)cols) * (ch + gap)));
            for (int i = 0; i < L.Count; i++)
            {
                var r = new Rect((i % cols) * (cw + gap), (i / cols) * (ch + gap), cw, ch);
                DrawCard(r, L[i].card.D, null, tPile, L[i].used);
                if (Ui.Hit(r)) { tZoom = L[i].card; tZoomU = null; }
            }
            GUI.EndScrollView();
            if (Ui.Button(new Rect(inner.x, inner.yMax - 42, inner.width, 38), "閉じる", 13, new Color(0.3f, 0.3f, 0.4f))) tPile = -1;
        }

        bool tCpuMull;
        Game tgLast;   // 終わったばかりの対戦（カードタワーのチャレンジ判定など）
        void TcgOverGUI()
        {
            int w = tg.winner; bool won = w == 0;
            if (tBoard)   // 盤面を見ている：小さなボタンだけ
            {
                if (Ui.Button(new Rect(Ui.W / 2 - 110, Ui.H / 2 - 24, 220, 48), "結果に戻る", 15, new Color(0.62f, 0.32f, 0.85f))) tBoard = false;
                return;
            }
            Ui.Fill(new Rect(0, 0, Ui.W, Ui.H), new Color(0.03f, 0.01f, 0.08f, 0.8f));
            Ui.Text(new Rect(0, Ui.H * 0.3f, Ui.W, 60), won ? "勝利！" : w == 1 ? "敗北…" : "引き分け", 44, won ? Ui.Gold2 : Color.white, TextAnchor.MiddleCenter);
            Ui.Text(new Rect(20, Ui.H * 0.3f + 64, Ui.W - 40, 40), tg.reason, 13, Color.white, TextAnchor.MiddleCenter);
            AfterLineGUI(new Rect(Ui.W / 2 - 260, Ui.H * 0.3f + 108, 520, 96));
            if (Ui.Button(new Rect(Ui.W / 2 - 160, Ui.H - 90, 320, 54), "つぎへ", 17))
            {
                var done = tDone; tgLast = tg; tg = null; done?.Invoke(w);
                return;
            }
            if (Ui.Button(new Rect(Ui.W / 2 - 100, Ui.H - 140, 200, 38), "盤面を見る", 13, new Color(0.3f, 0.3f, 0.45f))) tBoard = true;
        }

        // ---- 手札の交換（マリガン） ----
        void MullGUI(Game g)
        {
            var pl = g.P(0);
            Ui.Fill(new Rect(0, 0, Ui.W, Ui.H), new Color(0.05f, 0.02f, 0.1f, 0.92f));
            Ui.Text(new Rect(0, 14, Ui.W, 40), "手札の交換", 26, Ui.Gold2, TextAnchor.MiddleCenter);
            Ui.Text(new Rect(Ui.W * 0.1f, 56, Ui.W * 0.8f, 44),
                $"交換したいカードを押してください。0〜5枚を1回だけ交換できます。あなたは<b>{(g.first == 0 ? "先攻" : "後攻")}</b>です。" +
                (g.first == 0 ? "先攻の最初のターンは2枚ドローしますが、キャラは攻撃できません。" : "後攻の最初のターンは、コストを2枚まで置けます。"), 12, Color.white, TextAnchor.MiddleCenter);
            int n = pl.hand.Count; float gap = 14, ch = Ui.H - 220, cw = Mathf.Min(ch / 1.45f, (Ui.W - 60 - gap * (n - 1)) / Mathf.Max(1, n)); ch = cw * 1.45f;
            float x0 = (Ui.W - (cw * n + gap * (n - 1))) / 2;
            for (int i = 0; i < n; i++)
            {
                var c = pl.hand[i]; bool m = tMull.Contains(c);
                var r = new Rect(x0 + i * (cw + gap), 110 + (m ? 14 : 0), cw, ch);
                DrawCard(r, c.D, null, 0, m, false);
                if (m)
                {
                    Ui.Fill(new Rect(r.x, r.center.y - 16, r.width, 32), new Color(0.75f, 0.2f, 0.3f, 0.9f));
                    Ui.Text(new Rect(r.x, r.center.y - 16, r.width, 32), "交換する", 14, Color.white, TextAnchor.MiddleCenter, false);
                }
                if (Ui.Hit(r)) { if (m) tMull.Remove(c); else tMull.Add(c); }
            }
            if (Ui.Button(new Rect(Ui.W / 2 - 160, Ui.H - 70, 320, 54), tMull.Count > 0 ? $"{tMull.Count}枚交換して開始" : "この手札で開始", 17, new Color(0.75f, 0.2f, 0.3f)))
            {
                g.Mulligan(0, tMull.ToList()); tMull.Clear();
                if (tCpuMull) g.Mulligan(1, g.P(1).hand.Where(h => h.D.cost >= 4).ToList());   // CPU：重いカードを戻す
                g.Begin(); tCpuT = 1f;
            }
        }
    }
}

// カードバトルの画面（縦長スマホ）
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
        Action<bool> tDone;     // 対戦が終わったとき（勝ったか）
        TCard tZoom; TUnit tZoomU; int tZoomOwner;
        bool tLog;
        Vector2 tLogScroll;

        static readonly Color[] RarCol =
        {
            new Color(0.55f, 0.54f, 0.6f), new Color(0.72f, 0.78f, 0.86f), new Color(0.9f, 0.9f, 0.95f), new Color(0.95f, 0.78f, 0.36f), new Color(0.94f, 0.75f, 1f)
        };
        static Color RarityColor(string r) => RarCol[r == "UR" ? 4 : r == "SSR" ? 3 : r == "SR" ? 2 : r == "R" ? 1 : 0];

        public void StartTcg(string title, string myName, System.Collections.Generic.List<string> myDeck, string cpuName, System.Collections.Generic.List<string> cpuDeck, Action<bool> done)
        {
            tg = Game.New(myName, myDeck, cpuName, cpuDeck);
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
            if (tg.status == "playing" && tg.P(tg.cur).cpu)
            {
                tCpuT -= dt * speed;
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
            bool myTurn = g.cur == 0 && g.status == "playing";
            bool over = tZoom != null || tZoomU != null || tLog || g.status != "playing" || (g.pending != null && g.pending.pi == 0);
            Ui.Block = over;
            var me = g.P(0); var op = g.P(1);

            // 相手のバー
            MasterBar(new Rect(8, 6, W - 16, 40), op, 1, g);
            SysStrip(new Rect(8, 48, W - 16, 18), op, over);
            // 相手のキャラ
            float cw = (W - 16 - 4 * 6) / 5f, chh = cw * 1.45f;
            float oy = 70;
            bool masterOk = false;
            var targets = tAtk != null ? g.AttackTargets(0, tAtk, out masterOk) : null;
            for (int i = 0; i < Rule.CharMax; i++)
            {
                var r = new Rect(8 + i * (cw + 6), oy, cw, chh);
                if (i >= op.chars.Count) { Ui.Box(r, new Color(0.2f, 0.12f, 0.28f, 0.5f), new Color(1, 1, 1, 0.12f), 1); continue; }
                var x = op.chars[i];
                float sx = x.shake > 0 ? Mathf.Sin(Time.time * 70) * 5 * (x.shake / 0.35f) : 0;
                var rr = new Rect(r.x + sx, r.y, r.width, r.height);
                bool isT = targets != null && targets.Contains(x);
                DrawCard(rr, x.D, x, 1, false, isT);
                UnitPop(x, rr);
                if (!over && GUI.Button(rr, GUIContent.none, GUIStyle.none))
                {
                    if (isT) { g.Attack(0, tAtk, x); tAtk = null; }
                    else { tZoomU = x; tZoomOwner = 1; }
                }
            }

            // 真ん中：ログとボタン
            float my = oy + chh + 6;
            Ui.Box(new Rect(8, my, W - 16, 44), new Color(0.06f, 0.03f, 0.1f, 0.9f), new Color(1, 1, 1, 0.15f), 1);
            string phaseNm = g.status != "playing" ? "対戦終了" : !myTurn ? "相手のターン" : g.phase == "battle" ? "バトルフェイズ" : "メインフェイズ";
            Ui.Text(new Rect(14, my + 2, 130, 18), $"{phaseNm}　T{g.turn}", 11, Ui.Gold2, TextAnchor.MiddleLeft, false);
            string hint = tEquipPick ? "装備するキャラを選んでね" : tAtk != null ? (masterOk ? "攻撃する相手（キャラか、相手のHP）を押してね" : "守護キャラがいるので、守護キャラしか攻撃できない") : g.log.Count > 0 ? g.log[g.log.Count - 1] : "";
            Ui.Text(new Rect(14, my + 20, W - 110, 22), hint, 10, Color.white, TextAnchor.MiddleLeft, false);
            if (Ui.Button(new Rect(W - 92, my + 8, 40, 28), "履歴", 10, new Color(0.25f, 0.2f, 0.35f))) { tLog = true; tLogScroll = new Vector2(0, 99999); }
            if (Ui.Button(new Rect(W - 48, my + 8, 36, 28), SpeedLabel[speed].Replace("▶", "").Trim(), 10, new Color(0.25f, 0.2f, 0.35f))) speed = speed % 3 + 1;

            // 自分のキャラ
            float yy = my + 50;
            for (int i = 0; i < Rule.CharMax; i++)
            {
                var r = new Rect(8 + i * (cw + 6), yy, cw, chh);
                if (i >= me.chars.Count) { Ui.Box(r, new Color(0.2f, 0.12f, 0.28f, 0.5f), new Color(1, 1, 1, 0.12f), 1); continue; }
                var x = me.chars[i];
                float sx = x.shake > 0 ? Mathf.Sin(Time.time * 70) * 5 * (x.shake / 0.35f) : 0;
                var rr = new Rect(r.x + sx, r.y - (tAtk == x ? 10 : 0), r.width, r.height);
                bool canA = myTurn && g.phase == "battle" && g.AtkWhy(0, x) == "";
                bool eqT = tEquipPick && tSel != null && g.EquipOk(0, tSel, x);
                DrawCard(rr, x.D, x, 0, myTurn && g.phase == "battle" && !canA, canA || eqT || tAtk == x);
                UnitPop(x, rr);
                if (!over && GUI.Button(rr, GUIContent.none, GUIStyle.none))
                {
                    if (eqT && tSel != null) { g.Play(0, tSel, x); tSel = null; tEquipPick = false; }
                    else if (canA) tAtk = tAtk == x ? null : x;
                    else { tZoomU = x; tZoomOwner = 0; }
                }
            }

            // 自分のバー
            float by = yy + chh + 6;
            MasterBar(new Rect(8, by, W - 16, 40), me, 0, g);
            SysStrip(new Rect(8, by + 42, W - 16, 18), me, over);
            // 相手のHPを押してマスター攻撃
            if (tAtk != null && masterOk)
            {
                var orb = new Rect(8, 6, 120, 40);
                Ui.Fill(new Rect(orb.x - 2, orb.y - 2, orb.width + 4, orb.height + 4), new Color(1f, 0.85f, 0.35f, 0.5f + 0.3f * Mathf.Sin(Time.time * 6)));
                MasterBar(new Rect(8, 6, W - 16, 40), op, 1, g);
                if (!over && GUI.Button(orb, GUIContent.none, GUIStyle.none)) { g.Attack(0, tAtk, null); tAtk = null; }
            }

            // 手札
            float hy = by + 68, hh = H - hy - 56, hw = Mathf.Min(hh / 1.45f, (W - 16) / 5.2f);
            int n = me.hand.Count;
            float step = n <= 1 ? 0 : Mathf.Min(hw + 4, (W - 16 - hw) / (n - 1));
            for (int i = 0; i < n; i++)
            {
                var c = me.hand[i];
                var r = new Rect(8 + i * step, hy + (tSel == c ? -12 : 0), hw, hw * 1.45f);
                bool can = myTurn && g.WhyNot(0, c) == "";
                DrawCard(r, c.D, null, 0, myTurn && !can, tSel == c);
                if (!over && GUI.Button(r, GUIContent.none, GUIStyle.none)) { tSel = tSel == c ? null : c; tEquipPick = false; tAtk = null; }
            }

            // 下のボタン
            float bb = H - 50;
            if (myTurn && tSel != null)
            {
                var why = g.WhyNot(0, tSel);
                if (Ui.Button(new Rect(8, bb, 110, 42), "使う", 15, new Color(0.75f, 0.2f, 0.3f), why == ""))
                {
                    if (tSel.D.type == "equip") tEquipPick = true;
                    else { g.Play(0, tSel); tSel = null; }
                }
                if (Ui.Button(new Rect(124, bb, 130, 42), "コストに置く", 14, null, g.CostWhy(0) == "")) { g.PlaceCost(0, tSel); tSel = null; }
                if (Ui.Button(new Rect(260, bb, 60, 42), "詳しく", 12, new Color(0.3f, 0.3f, 0.45f))) tZoom = tSel;
                if (Ui.Button(new Rect(326, bb, W - 334, 42), "×", 14, new Color(0.3f, 0.3f, 0.45f))) { tSel = null; tEquipPick = false; }
                if (why != "" && !tEquipPick) Ui.Text(new Rect(8, bb - 22, W - 16, 20), why, 10, new Color(1f, 0.8f, 0.6f), TextAnchor.MiddleCenter, false);
            }
            else if (myTurn)
            {
                if (g.phase == "main" && Ui.Button(new Rect(8, bb, (W - 22) / 2, 42), "バトルへ ▶", 15, new Color(0.75f, 0.2f, 0.3f))) { g.ToBattle(0); tAtk = null; }
                if (g.phase == "battle") Ui.Text(new Rect(8, bb, (W - 22) / 2, 42), "光っているキャラを押して攻撃", 11, Ui.Gold2, TextAnchor.MiddleCenter);
                var ew = g.EndWhy(0);
                if (ew != "") Ui.Text(new Rect(8, bb - 22, W - 16, 20), ew, 10, new Color(1f, 0.8f, 0.6f), TextAnchor.MiddleCenter, false);
                if (Ui.Button(new Rect(14 + (W - 22) / 2, bb, (W - 22) / 2, 42), "ターン終了", 15, new Color(0.3f, 0.3f, 0.5f), ew == "")) { g.EndTurn(0); tAtk = null; tSel = null; tCpuT = 0.9f; }
            }
            else if (g.status == "playing") Ui.Text(new Rect(8, bb, W - 16, 42), "相手が考えています…", 14, Color.white, TextAnchor.MiddleCenter);

            Ui.Block = false;
            if (tZoom != null || tZoomU != null) ZoomGUI();
            else if (g.pending != null && g.pending.pi == 0 && g.status == "playing") PickGUI(g);
            else if (tLog) TcgLogGUI();
            else if (g.status != "playing") TcgOverGUI();
        }

        void MasterBar(Rect r, Player pl, int pi, Game g)
        {
            Ui.Box(r, new Color(0.18f, 0.1f, 0.28f, 0.95f), Ui.Gold, 1.5f);
            float sx = pl.shake > 0 ? Mathf.Sin(Time.time * 70) * 4 : 0;
            var orb = new Rect(r.x + 4 + sx, r.y + 3, 34, 34);
            Ui.Fill(orb, new Color(0.75f, 0.15f, 0.25f));
            Ui.Text(orb, pl.hp.ToString(), 16, Color.white, TextAnchor.MiddleCenter, false);
            Ui.Text(new Rect(r.x + 44, r.y + 2, 120, 18), pl.name, 12, Color.white, TextAnchor.MiddleLeft, false);
            Ui.Text(new Rect(r.x + 44, r.y + 20, 150, 16), $"手札 {pl.hand.Count}・山札 {pl.deck.Count}・墓地 {pl.grave.Count}" + (pl.evo.Count > 0 ? $"・進化 {pl.evo.Count}" : ""), 9, new Color(1, 1, 1, 0.75f), TextAnchor.MiddleLeft, false);
            // コスト（使える数／全部）
            float cx = r.xMax - 150;
            Ui.Text(new Rect(cx, r.y + 2, 146, 16), $"コスト {pl.Available}/{pl.cost.Count}", 11, Ui.Gold2, TextAnchor.MiddleRight, false);
            for (int i = 0; i < Rule.CostMax; i++)
            {
                var c = new Rect(cx + 2 + i * 14.4f, r.y + 22, 11, 12);
                Color col = i < pl.cost.Count ? (pl.cost[i].used ? new Color(0.35f, 0.3f, 0.4f) : new Color(0.75f, 0.5f, 1f)) : new Color(1, 1, 1, 0.1f);
                Ui.Fill(c, col);
            }
            if (pl.popT > 0 && pl.pop != null)
                Ui.Text(new Rect(orb.x - 6, orb.y - (1.1f - pl.popT) * 24, 60, 30), pl.pop, 20, pl.pop.StartsWith("+") ? new Color(0.5f, 1f, 0.7f) : new Color(1f, 0.4f, 0.45f), TextAnchor.MiddleLeft, false);
        }

        void SysStrip(Rect r, Player pl, bool over)
        {
            float w = (r.width - 3 * 4) / 4f;
            for (int i = 0; i < Rule.SysMax; i++)
            {
                var c = new Rect(r.x + i * (w + 4), r.y, w, r.height);
                if (i >= pl.sys.Count) { Ui.Box(c, new Color(0.2f, 0.12f, 0.28f, 0.35f), new Color(1, 1, 1, 0.08f), 1); continue; }
                var s = pl.sys[i];
                Ui.Box(c, new Color(0.25f, 0.4f, 0.55f, 0.95f), Ui.Gold, 1);
                Ui.Text(new Rect(c.x + 3, c.y, c.width - 6, c.height), s.D.name.Replace("時計塔の", "").Replace("童話 ", ""), 9, Color.white, TextAnchor.MiddleCenter, false);
                if (!over && GUI.Button(c, GUIContent.none, GUIStyle.none)) tZoom = s;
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
            var box = new Rect(10, Ui.H * 0.16f, Ui.W - 20, Ui.H * 0.7f);
            Ui.Box(box, new Color(0.13f, 0.08f, 0.22f, 0.98f), Ui.Gold, 2);
            Ui.Text(new Rect(box.x + 10, box.y + 8, box.width - 20, 46), k.label + (k.max > 1 ? $"（{k.max}つまで）" : ""), 13, Ui.Gold2, TextAnchor.UpperLeft);
            var area = new Rect(box.x + 8, box.y + 58, box.width - 16, box.height - 120);
            bool cards = k.opts.All(o => !(o is string));
            float cw = 78, chh = cw * 1.45f, gap = 8;
            int cols = Mathf.Max(1, Mathf.FloorToInt((area.width - 18 + gap) / (cw + gap)));
            float contentH = cards ? Mathf.Ceil(k.opts.Count / (float)cols) * (chh + gap) : k.opts.Count * 48;
            tPickScroll = GUI.BeginScrollView(area, tPickScroll, new Rect(0, 0, area.width - 18, Mathf.Max(area.height, contentH)));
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
                if (GUI.Button(r, GUIContent.none, GUIStyle.none))
                {
                    if (on) tPickSel.Remove(o);
                    else if (k.max <= 1) { tPickSel.Clear(); tPickSel.Add(o); }
                    else if (tPickSel.Count < k.max) tPickSel.Add(o);
                }
            }
            GUI.EndScrollView();
            float by = box.yMax - 54, bw = k.optional ? (box.width - 30) / 2 : box.width - 20;
            if (Ui.Button(new Rect(box.x + 10, by, bw, 44), "決定", 15, new Color(0.75f, 0.2f, 0.3f), tPickSel.Count > 0))
            { var sel = tPickSel.ToList(); tPickSel.Clear(); tPickFor = null; g.Answer(sel); }
            if (k.optional && Ui.Button(new Rect(box.x + 20 + bw, by, bw, 44), "選ばない", 14, new Color(0.3f, 0.3f, 0.45f)))
            { tPickSel.Clear(); tPickFor = null; g.Answer(new System.Collections.Generic.List<object>()); }
        }

        void ZoomGUI()
        {
            var d = tZoom != null ? tZoom.D : tZoomU.D;
            Ui.Fill(new Rect(0, 0, Ui.W, Ui.H), new Color(0, 0, 0, 0.75f));
            float w = Ui.W * 0.6f, h = w * 1.45f;
            DrawCard(new Rect((Ui.W - w) / 2, 40, w, h), d, tZoomU, tZoomOwner);
            var tr = new Rect(20, 50 + h, Ui.W - 40, Ui.H - h - 175);
            Ui.Box(tr, new Color(0.13f, 0.08f, 0.22f, 0.97f), Ui.Gold, 1.5f);
            var jobNm = d.job == "attacker" ? "アタッカー" : d.job == "defender" ? "ディフェンダー（守護）" : d.job == "supporter" ? "サポーター" : d.job == "sorcerer" ? "ソーサラー" : "";
            string body = $"<b>{d.name}</b>　{d.rarity}・コスト{d.cost}{(d.IsChar ? $"\nATK {d.atk}／HP {d.hp}　{jobNm}" : d.type == "equip" ? $"\n装備：ATK+{d.eqAtk}／HP+{d.eqHp}" : "")}\n\n{d.text}";
            if (!d.EffectReady) body += "\n\n<color=#ffb070>※この効果は Unity版ではまだ準備中です（いまは能力値だけで戦います）</color>";
            if (tZoomU != null && tZoomU.eq.Count > 0) body += "\n\n装備：" + string.Join("、", tZoomU.eq.Select(e => e.D.name));
            Ui.Text(new Rect(tr.x + 10, tr.y + 8, tr.width - 20, tr.height - 16), body, 12);
            var aw = tZoom != null && tg.P(0).sys.Contains(tZoom) ? Effects.ActWhy(tg, 0, tZoom) : null;
            var uw = tZoomU != null && tg.Owner(tZoomU) == 0 ? Effects.UActWhy(tg, 0, tZoomU) : null;
            if (uw != null)
            {
                if (uw != "") Ui.Text(new Rect(20, Ui.H - 128, Ui.W - 40, 20), uw, 10, new Color(1f, 0.8f, 0.6f), TextAnchor.MiddleCenter, false);
                if (Ui.Button(new Rect(40, Ui.H - 106, Ui.W - 80, 44), Effects.UActName(tZoomU), 14, new Color(0.75f, 0.2f, 0.3f), uw == "")) { var u = tZoomU; tZoomU = null; Effects.UActivate(tg, 0, u); }
            }
            if (aw != null)
            {
                if (aw != "") Ui.Text(new Rect(20, Ui.H - 128, Ui.W - 40, 20), aw, 10, new Color(1f, 0.8f, 0.6f), TextAnchor.MiddleCenter, false);
                if (Ui.Button(new Rect(40, Ui.H - 106, Ui.W - 80, 44), "発動する", 15, new Color(0.75f, 0.2f, 0.3f), aw == "")) { var s = tZoom; tZoom = null; Effects.Activate(tg, 0, s); }
            }
            if (Ui.Button(new Rect(40, Ui.H - 56, Ui.W - 80, 44), "閉じる", 14, new Color(0.3f, 0.3f, 0.45f))) { tZoom = null; tZoomU = null; }
        }

        void TcgLogGUI()
        {
            Dialog(out var inner, "対戦の履歴");
            var L = tg.log; float rowH = 22;
            tLogScroll = GUI.BeginScrollView(new Rect(inner.x, inner.y, inner.width, inner.height - 50), tLogScroll, new Rect(0, 0, inner.width - 18, L.Count * rowH));
            for (int i = 0; i < L.Count; i++) Ui.Text(new Rect(0, i * rowH, inner.width - 18, rowH), L[i], 10, L[i].StartsWith("#") ? Ui.Gold2 : Color.white, TextAnchor.MiddleLeft, false);
            GUI.EndScrollView();
            if (Ui.Button(new Rect(inner.x, inner.yMax - 42, inner.width, 38), "閉じる", 13, new Color(0.3f, 0.3f, 0.4f))) tLog = false;
        }

        void TcgOverGUI()
        {
            bool won = tg.winner == 0;
            Ui.Fill(new Rect(0, 0, Ui.W, Ui.H), new Color(0.03f, 0.01f, 0.08f, 0.8f));
            Ui.Text(new Rect(0, Ui.H * 0.3f, Ui.W, 60), won ? "勝利！" : "敗北…", 44, won ? Ui.Gold2 : Color.white, TextAnchor.MiddleCenter);
            Ui.Text(new Rect(20, Ui.H * 0.3f + 64, Ui.W - 40, 40), tg.reason == "" ? "" : (won ? "相手の" : "") + tg.reason, 13, Color.white, TextAnchor.MiddleCenter);
            if (Ui.Button(new Rect(40, Ui.H - 120, Ui.W - 80, 50), "つぎへ", 16))
            {
                var done = tDone; tg = null; done?.Invoke(won);
            }
        }
    }
}

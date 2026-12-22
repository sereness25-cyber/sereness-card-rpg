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
        void DrawCard(Rect r, CardDef d, TUnit u = null, int owner = 0, bool dim = false, bool glow = false)
        {
            var o = GUI.color;
            if (glow) Ui.Fill(new Rect(r.x - 3, r.y - 3, r.width + 6, r.height + 6), new Color(1f, 0.85f, 0.35f, 0.9f));
            Ui.Fill(r, RarityColor(d.rarity));
            var inner = new Rect(r.x + 2, r.y + 2, r.width - 4, r.height - 4);
            Ui.Fill(inner, new Color(0.08f, 0.05f, 0.12f));
            if (dim) GUI.color = new Color(0.55f, 0.55f, 0.6f);
            float nameH = Mathf.Max(11, r.height * 0.13f);
            var art = new Rect(inner.x, inner.y, inner.width, inner.height - nameH - (d.IsChar ? r.height * 0.17f : 0));
            Ui.Cover(art, Img.Card(d.id), 0.6f);
            GUI.color = o;
            int fs = Mathf.Max(8, Mathf.RoundToInt(r.width * 0.13f));
            // 名前
            Ui.Fill(new Rect(inner.x, art.yMax, inner.width, nameH), new Color(0, 0, 0, 0.85f));
            var nm = d.name.Replace("童話お供 ", "").Replace("童話 ", "").Replace("時計塔の", "");
            Ui.Text(new Rect(inner.x + 1, art.yMax, inner.width - 2, nameH), nm, Mathf.Max(7, fs - 2), Color.white, TextAnchor.MiddleCenter, false);
            // コスト
            float cs = Mathf.Max(14, r.width * 0.28f);
            Ui.Fill(new Rect(r.x, r.y, cs, cs), new Color(0.45f, 0.15f, 0.75f, 0.95f));
            Ui.Text(new Rect(r.x, r.y, cs, cs), d.cost.ToString(), fs + 1, new Color(1f, 0.95f, 0.4f), TextAnchor.MiddleCenter, false);
            if (!d.EffectReady)
            {
                Ui.Fill(new Rect(r.xMax - cs * 0.62f, r.y, cs * 0.62f, cs * 0.62f), new Color(0.2f, 0.2f, 0.25f, 0.9f));
                Ui.Text(new Rect(r.xMax - cs * 0.62f, r.y, cs * 0.62f, cs * 0.62f), "効", Mathf.Max(7, fs - 3), new Color(1, 1, 1, 0.55f), TextAnchor.MiddleCenter, false);
            }
            if (d.IsChar)
            {
                int A = u != null && tg != null ? tg.Atk(owner, u) : d.atk, H = u != null && tg != null ? tg.CurHp(owner, u) : d.hp;
                float sy = r.yMax - r.height * 0.17f - 2, sh = r.height * 0.17f, half = (inner.width) / 2;
                Ui.Fill(new Rect(inner.x, sy, half, sh), new Color(0.65f, 0.1f, 0.12f));
                Ui.Fill(new Rect(inner.x + half, sy, half, sh), new Color(0.12f, 0.38f, 0.7f));
                Ui.Text(new Rect(inner.x, sy, half, sh), A.ToString(), fs + 1, A > d.atk ? new Color(0.6f, 1f, 0.75f) : Color.white, TextAnchor.MiddleCenter, false);
                Ui.Text(new Rect(inner.x + half, sy, half, sh), H.ToString(), fs + 1, u != null && u.dmg > 0 ? new Color(1f, 0.7f, 0.7f) : Color.white, TextAnchor.MiddleCenter, false);
                if (d.Guard) { Ui.Fill(new Rect(inner.x, art.y + art.height - 14, 30, 13), new Color(0.15f, 0.35f, 0.75f, 0.95f)); Ui.Text(new Rect(inner.x, art.y + art.height - 14, 30, 13), "守護", 8, Color.white, TextAnchor.MiddleCenter, false); }
                if (u != null && u.eq.Count > 0) { Ui.Fill(new Rect(inner.xMax - 22, art.y + art.height - 14, 22, 13), new Color(0.7f, 0.5f, 0.1f, 0.95f)); Ui.Text(new Rect(inner.xMax - 22, art.y + art.height - 14, 22, 13), "装" + u.eq.Count, 8, Color.white, TextAnchor.MiddleCenter, false); }
            }
            else
            {
                Ui.Fill(new Rect(inner.x, inner.y + cs, 40, 12), new Color(0, 0, 0, 0.7f));
                Ui.Text(new Rect(inner.x, inner.y + cs, 40, 12), d.type == "equip" ? "装備" : d.type == "magic" ? "魔法" : d.type == "item" ? "アイテム" : d.type == "system" ? "システム" : d.type, 8, Ui.Gold2, TextAnchor.MiddleCenter, false);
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
            bool over = tZoom != null || tZoomU != null || tLog || g.status != "playing";
            Ui.Block = over;
            var me = g.P(0); var op = g.P(1);

            // 相手のバー
            MasterBar(new Rect(8, 6, W - 16, 40), op, 1, g);
            // 相手のキャラ
            float cw = (W - 16 - 4 * 6) / 5f, chh = cw * 1.45f;
            float oy = 52;
            bool masterOk = false;
            var targets = tAtk != null ? g.AttackTargets(0, out masterOk) : null;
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
                bool eqT = tEquipPick && x.eq.Count < Rule.EqMax;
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
            // 相手のHPを押してマスター攻撃
            if (tAtk != null && masterOk)
            {
                var orb = new Rect(8, 6, 120, 40);
                Ui.Fill(new Rect(orb.x - 2, orb.y - 2, orb.width + 4, orb.height + 4), new Color(1f, 0.85f, 0.35f, 0.5f + 0.3f * Mathf.Sin(Time.time * 6)));
                MasterBar(new Rect(8, 6, W - 16, 40), op, 1, g);
                if (!over && GUI.Button(orb, GUIContent.none, GUIStyle.none)) { g.Attack(0, tAtk, null); tAtk = null; }
            }

            // 手札
            float hy = by + 46, hh = H - hy - 56, hw = Mathf.Min(hh / 1.45f, (W - 16) / 5.2f);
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
                if (Ui.Button(new Rect(14 + (W - 22) / 2, bb, (W - 22) / 2, 42), "ターン終了", 15, new Color(0.3f, 0.3f, 0.5f))) { g.EndTurn(0); tAtk = null; tSel = null; tCpuT = 0.9f; }
            }
            else if (g.status == "playing") Ui.Text(new Rect(8, bb, W - 16, 42), "相手が考えています…", 14, Color.white, TextAnchor.MiddleCenter);

            Ui.Block = false;
            if (tZoom != null || tZoomU != null) ZoomGUI();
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
            Ui.Text(new Rect(r.x + 44, r.y + 20, 150, 16), $"手札 {pl.hand.Count}・山札 {pl.deck.Count}・墓地 {pl.grave.Count}", 9, new Color(1, 1, 1, 0.75f), TextAnchor.MiddleLeft, false);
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

        void ZoomGUI()
        {
            var d = tZoom != null ? tZoom.D : tZoomU.D;
            Ui.Fill(new Rect(0, 0, Ui.W, Ui.H), new Color(0, 0, 0, 0.75f));
            float w = Ui.W * 0.6f, h = w * 1.45f;
            DrawCard(new Rect((Ui.W - w) / 2, 40, w, h), d, tZoomU, tZoomOwner);
            var tr = new Rect(20, 50 + h, Ui.W - 40, Ui.H - h - 120);
            Ui.Box(tr, new Color(0.13f, 0.08f, 0.22f, 0.97f), Ui.Gold, 1.5f);
            var jobNm = d.job == "attacker" ? "アタッカー" : d.job == "defender" ? "ディフェンダー（守護）" : d.job == "supporter" ? "サポーター" : d.job == "sorcerer" ? "ソーサラー" : "";
            string body = $"<b>{d.name}</b>　{d.rarity}・コスト{d.cost}{(d.IsChar ? $"\nATK {d.atk}／HP {d.hp}　{jobNm}" : d.type == "equip" ? $"\n装備：ATK+{d.eqAtk}／HP+{d.eqHp}" : "")}\n\n{d.text}";
            if (!d.EffectReady) body += "\n\n<color=#ffb070>※この効果は Unity版ではまだ準備中です（いまは能力値だけで戦います）</color>";
            if (tZoomU != null && tZoomU.eq.Count > 0) body += "\n\n装備：" + string.Join("、", tZoomU.eq.Select(e => e.D.name));
            Ui.Text(new Rect(tr.x + 10, tr.y + 8, tr.width - 20, tr.height - 16), body, 12);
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

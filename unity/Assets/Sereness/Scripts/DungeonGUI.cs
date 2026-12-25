// ダンジョンの画面：難易度を選ぶ → 部屋（扉カードを選ぶ）→ 戦闘 → クリア
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Sereness
{
    public partial class App
    {
        Dungeon dg;
        int dgPickA = -1;                 // 難易度を選んでいるエリア（Db.Areas の番号）
        string dgMsgT; List<string> dgMsg; // 扉を開けた結果のお知らせ
        string dgToast; float dgToastT;
        bool dgItems;                     // アイテムを使う
        // クリアの結果
        List<string> dgClr, dgDrop; string dgUnlock, dgBossCid; bool dgFirst;

        void DgEnter(int ai, int diff)
        {
            dg = Dungeon.Enter(ai, diff); dgPickA = -1; dgMsg = null; dgItems = false;
            DgToast(dg.AreaId == Inf.Id ? $"無限の回廊 第{Inf.Cur}層に入った" : $"{J.S(dg.A, "name")}（{Dungeon.Diffs[diff].nm}・全{dg.n}階）に入った");
            PlayBgm("select"); Go("dungeon");
            TalkStart(Talk.Find("enter", dg.AreaId));
        }
        void DgToast(string s) { dgToast = s; dgToastT = 2.6f; }

        // ---- 難易度を選ぶ（エリア選択の上に出す） ----
        void DgPickGUI()
        {
            var A = Db.Areas[dgPickA]; int id = J.I(A, "id"); var rec = Dungeon.Rec(id); var fl = Dungeon.Floors(A);
            if (id == Inf.Id) { InfPickGUI(); return; }
            Dialog(out var inner, J.S(A, "name"));
            Ui.Text(new Rect(inner.x, inner.y, inner.width, 20), $"{J.S(A, "tier")}ダンジョン・{fl[0]}〜{fl[1]}階", 12, Ui.Gold2, TextAnchor.MiddleLeft, false);
            Ui.Text(new Rect(inner.x, inner.y + 22, inner.width, 36), "入るたびに階層数・宝箱・ボスが変わります。" + (rec.first ? $"合計クリア {rec.Total}回" : ""), 11, new Color(1, 1, 1, 0.75f));
            float y = inner.y + 62;
            for (int i = 0; i < Dungeon.Diffs.Length; i++)
            {
                bool ok = i <= rec.open; var r = new Rect(inner.x, y, inner.width, 64);
                if (Ui.Button(r, "", 12, ok ? new Color(0.28f, 0.16f, 0.4f) : new Color(0.2f, 0.2f, 0.25f), ok)) { DgEnter(dgPickA, i); return; }
                Ui.Text(new Rect(r.x + 14, r.y + 6, r.width - 120, 26), $"<b>{Dungeon.Diffs[i].nm}</b>　<size=12><color=#ffd66b>推奨Lv.{Dungeon.RecLv(A, i)}</color></size>", 16, Color.white, TextAnchor.MiddleLeft, false);
                Ui.Text(new Rect(r.x + 14, r.y + 34, r.width - 120, 22), ok ? $"クリア {rec.clears[i]}回" : $"{Dungeon.Diffs[i - 1].nm}をクリアで解放", 11, new Color(1, 1, 1, 0.7f), TextAnchor.MiddleLeft, false);
                Ui.Text(new Rect(r.xMax - 100, r.y, 90, r.height), ok ? "入る ▶" : "未解放", 14, ok ? Ui.Gold2 : new Color(1, 1, 1, 0.5f), TextAnchor.MiddleRight, false);
                y += 70;
            }
            if (Ui.Button(new Rect(inner.x, inner.yMax - 44, inner.width, 40), "やめる", 14, new Color(0.3f, 0.3f, 0.45f))) dgPickA = -1;
        }

        /// <summary>無限の回廊に入る（続きから・第1層から・10層ごとのチェックポイント）</summary>
        void InfPickGUI()
        {
            Dialog(out var inner, "無限の回廊");
            Ui.Text(new Rect(inner.x, inner.y, inner.width, 54), "1層＝扉4部屋＋ボス。ボスを倒すと次の層へ。深いほど敵が強く、報酬も増えます（5層ごとにSR以上の装備、10層ごとに初回ジェム）。\n最高到達：" + (Inf.Best > 0 ? $"<b>第{Inf.Best}層</b>" : "まだなし"), 11, new Color(1, 1, 1, 0.8f));
            var L = Inf.Starts(); float rh = 58;
            var lr = new Rect(inner.x, inner.y + 60, inner.width, inner.height - 60 - 50);
            popScroll = Ui.Scroll(lr, popScroll, new Rect(0, 0, lr.width - 18, L.Count * rh));
            for (int i = 0; i < L.Count; i++)
            {
                int f = L[i]; var r = new Rect(0, i * rh, lr.width - 18, rh - 6);
                if (Ui.Button(r, "", 12, new Color(0.28f, 0.16f, 0.4f))) { Inf.Cur = f; GUI.EndScrollView(); DgEnter(dgPickA, 0); return; }
                string t = i == 0 ? $"続きから（第{f}層）" : $"第{f}層から";
                Ui.Text(new Rect(r.x + 14, r.y + 4, r.width - 120, 26), $"<b>{t}</b>　<size=12><color=#ffd66b>推奨Lv.{Inf.BossLv(f)}</color></size>", 15, Color.white, TextAnchor.MiddleLeft, false);
                Ui.Text(new Rect(r.x + 14, r.y + 30, r.width - 120, 20), $"{Inf.SrcName(f)}の魔物が出る", 11, new Color(1, 1, 1, 0.7f), TextAnchor.MiddleLeft, false);
                Ui.Text(new Rect(r.xMax - 100, r.y, 90, r.height), "入る ▶", 14, Ui.Gold2, TextAnchor.MiddleRight, false);
            }
            GUI.EndScrollView();
            if (Ui.Button(new Rect(inner.x, inner.yMax - 44, inner.width, 40), "やめる", 14, new Color(0.3f, 0.3f, 0.45f))) dgPickA = -1;
        }

        void PartyPanel(Rect r)
        {
            Ui.Box(r, new Color(0.06f, 0.03f, 0.12f, 0.85f), new Color(Ui.Gold.r, Ui.Gold.g, Ui.Gold.b, 0.5f), 1);
            float h = (r.height - 8) / Mathf.Max(1, Party.Members.Count);
            for (int i = 0; i < Party.Members.Count; i++)
            {
                var id = Party.Members[i]; var c = Party.Get(id); var s = Party.StatOf(id); var d = Db.Chars[id];
                var rr = new Rect(r.x + 4, r.y + 4 + i * h, r.width - 8, h - 4);
                var ir = new Rect(rr.x, rr.y, Mathf.Min(rr.height, 64), Mathf.Min(rr.height, 64));
                Ui.Fill(ir, new Color(0.15f, 0.1f, 0.25f)); Ui.TopCrop(ir, Img.Get(d.BustImg()));
                float tx = ir.xMax + 8, tw = rr.xMax - tx;
                Ui.Text(new Rect(tx, rr.y, tw, 18), $"{d.name} Lv.{c.lv}", 12, Color.white, TextAnchor.MiddleLeft, false);
                Bar(new Rect(tx, rr.y + 21, tw, 9), c.hp, s.hp, new Color(0.4f, 0.9f, 0.5f));
                Ui.Text(new Rect(tx, rr.y + 30, tw, 14), $"HP {c.hp}/{s.hp}", 9, new Color(1, 1, 1, 0.75f), TextAnchor.MiddleLeft, false);
                Bar(new Rect(tx, rr.y + 45, tw, 6), c.ki, Party.KiMax, new Color(1f, 0.8f, 0.3f));
            }
        }

        // ---- 部屋（扉を選ぶ） ----
        void DungeonGUI()
        {
            var g = dg; if (g == null) { Go("areas"); return; }
            float W = Ui.W, H = Ui.H; var A = g.A;
            Ui.Fill(new Rect(0, 0, W, H), new Color(0.05f, 0.03f, 0.1f));
            { var o = GUI.color; GUI.color = new Color(0.45f, 0.42f, 0.5f); Ui.Cover(new Rect(0, 0, W, H), Img.Card(J.S(A, "bg"))); GUI.color = o; }
            bool busy = dgMsg != null || dgItems || TalkOn;
            Ui.Block = busy;
            if (Ui.Button(new Rect(10, 10, 90, 32), "◀ 外へ", 12, new Color(0.3f, 0.3f, 0.45f), g.f == 0 && g.room == 0)) { g.Leave(); dg = null; Go("areas"); return; }
            Ui.Text(new Rect(110, 6, W - 220, 26), $"{J.S(A, "name")}　<color=#ffd66b>{(g.AreaId == Inf.Id ? $"第{Inf.Cur}層" : $"{g.f + 1}F / {g.n}F")}</color>", 18, Color.white, TextAnchor.MiddleLeft);
            Ui.Text(new Rect(110, 30, W - 220, 18), (g.AreaId == Inf.Id ? $"{Inf.SrcName(Inf.Cur)}の魔物" : $"{J.S(A, "tier")}・{Dungeon.Diffs[g.diff].nm}"), 11, new Color(1, 1, 1, 0.7f), TextAnchor.MiddleLeft, false);
            CoinChip(new Rect(W - 150, 10, 140, 30));
            PartyPanel(new Rect(10, 56, 230, H - 120));
            // 進み具合
            float px = 260, pw = W - px - 12;
            int rm = g.room;
            for (int i = 0; i <= Dungeon.RPF; i++)
            {
                var r = new Rect(px + pw / 2 - (Dungeon.RPF + 1) * 22 + i * 44, 60, 30, 30);
                Ui.Box(r, i < rm ? new Color(0.6f, 0.5f, 0.25f) : i == rm ? new Color(0.85f, 0.3f, 0.45f) : new Color(0.15f, 0.12f, 0.22f), Ui.Gold, i == rm ? 2 : 1);
                if (i == Dungeon.RPF) Ui.Text(r, g.f == g.n - 1 ? "王" : "↑", 14, Color.white, TextAnchor.MiddleCenter, false);
                if (i < Dungeon.RPF) Ui.Fill(new Rect(r.xMax, r.center.y - 1, 14, 2), new Color(1, 1, 1, 0.3f));
            }
            Ui.Text(new Rect(px, 96, pw, 28), rm >= Dungeon.RPF ? (g.f == g.n - 1 ? "最上階にたどり着いた…" : "階段を見つけた！") : "どの扉に進む？", 17, Color.white, TextAnchor.MiddleCenter);
            // 扉カード
            var doors = g.Doors(); int n = doors.Count;
            float ch = H - 230, cw = ch * 360f / 604f, gap = 22; float tw = n * cw + (n - 1) * gap, x0 = px + pw / 2 - tw / 2;
            for (int i = 0; i < n; i++)
            {
                var d = doors[i]; var r = new Rect(x0 + i * (cw + gap), 132, cw, ch);
                bool hov = !busy && r.Contains(Event.current.mousePosition);
                if (hov) r = new Rect(r.x - 6, r.y - 10, r.width + 12, r.height + 12);
                if (d.t == "hidden")
                {
                    var art = new Rect(r.x + r.width * 0.095f, r.y + r.height * 0.092f, r.width * (1 - 0.095f - 0.087f), r.height * (1 - 0.092f - 0.437f));
                    Ui.Cover(art, Img.Card(J.S(J.G(A, "hidden"), "cid")));
                    float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 3);
                    Ui.Fill(new Rect(r.x - 4, r.y - 4, r.width + 8, r.height + 8), new Color(0.8f, 0.1f, 0.2f, 0.12f + 0.12f * pulse));
                }
                var img = g.CardImg(d, i); var tex = img != null ? Img.Get(img) : null;
                if (tex == null) img = null;
                if (tex != null) GUI.DrawTexture(r, tex, ScaleMode.ScaleToFit);
                else { Ui.Box(r, new Color(0.2f, 0.12f, 0.3f), Ui.Gold, 2); }
                if (d.t == "lum") { Ui.Box(r, new Color(0.15f, 0.1f, 0.25f), Ui.Gold, 2); Ui.TopCrop(new Rect(r.x + 3, r.y + 3, r.width - 6, r.height - 76), Img.Get(Db.Chars["lum"].BustImg("sad"))); }
                if (d.t == "secret" && Party.Members.Contains("liz")) { float p = 0.5f + 0.5f * Mathf.Sin(Time.time * 5); Ui.Box(new Rect(r.x - 3, r.y - 3, r.width + 6, r.height + 6), new Color(1f, 0.9f, 0.5f, 0.1f * p), new Color(1f, 0.85f, 0.4f, 0.5f + 0.5f * p), 3); }
                if (img == null || d.t == "hidden")
                {
                    var inf = Dungeon.DoorInfo[d.t];
                    Ui.Text(new Rect(r.x, r.yMax - 66, r.width, 28), inf.nm, 16, Color.white, TextAnchor.MiddleCenter);
                    Ui.Text(new Rect(r.x + 6, r.yMax - 38, r.width - 12, 34), inf.desc, 10, new Color(1, 1, 1, 0.85f), TextAnchor.UpperCenter);
                }
                if (!busy && Ui.Hit(r)) { DgDoor(i); return; }
            }
            // 下のボタン
            float by = H - 56;
            if (Ui.Button(new Rect(px + pw / 2 - 250, by, 240, 44), $"アイテム（やくそう{Party.Herb}・上やくそう{Party.HHerb}）", 12, new Color(0.2f, 0.4f, 0.3f))) dgItems = true;
            if (Ui.Button(new Rect(px + pw / 2 + 10, by, 240, 44), $"脱出の羽（{Party.Esc}）：入口へ戻る", 12, new Color(0.35f, 0.3f, 0.5f), Party.Esc > 0 && (g.f > 0 || g.room > 0)))
            { Party.Esc--; g.f = 0; g.room = 0; g.doors = null; DgToast("脱出の羽で、ダンジョンの入口に戻った"); }
            Ui.Block = false;
            if (dgToastT > 0 && dgToast != null && !busy)
            {
                dgToastT -= Time.deltaTime; var tr = new Rect(px + pw / 2 - 260, 132 + ch / 2 - 22, 520, 44);
                Ui.Box(tr, new Color(0.05f, 0.03f, 0.1f, 0.9f * Mathf.Clamp01(dgToastT * 2)), Ui.Gold, 1.5f);
                Ui.Text(tr, dgToast, 14, Color.white, TextAnchor.MiddleCenter);
            }
            if (dgMsg != null)
            {
                Dialog(out var inner, dgMsgT);
                float tx = inner.x;
                if (dgFace != null) { var fr = new Rect(inner.x, inner.y, 150, inner.height - 56); Ui.Fit(fr, Img.Get(dgFace)); tx = fr.xMax + 10; }
                Ui.Text(new Rect(tx, inner.y, inner.xMax - tx, inner.height - 56), string.Join("\n\n", dgMsg), 14, Color.white);
                string lbl = dgJoin == "liz" ? "一緒に行く" : dgJoin == "lum" ? "ルミナと一緒に戦う" : dgBossTalk ? "ボスに挑む" : "OK";
                if (Ui.Button(new Rect(inner.x, inner.yMax - 46, inner.width, 42), lbl, 15, dgJoin != null || dgBossTalk ? new Color(0.62f, 0.32f, 0.85f) : (Color?)null))
                {
                    dgMsg = null; dgFace = null;
                    if (dgJoin == "liz") { g.TempJoin("liz"); DgToast("リゼットが一時的に仲間になった！"); }
                    else if (dgJoin == "lum") { g.TempJoin("lum"); dgJoin = null; StartBattle(g.area, null); bt.log.Clear(); bt.log.Add("ルミナが一時的に仲間になった！"); bt.log.Add("歯車の音とともに、魔物があらわれた！"); return; }
                    else if (dgBossTalk) { dgBossTalk = false; StartBattle(g.area, "boss"); return; }
                    dgJoin = null;
                }
            }
            if (dgItems) DgItemsGUI();
            TalkGUI();
        }

        void DgItemsGUI()
        {
            Dialog(out var inner, "アイテム");
            Ui.Text(new Rect(inner.x, inner.y, inner.width, 20), $"やくそう（HPを{Party.HerbHeal}回復）×{Party.Herb}　上やくそう（HPを120回復）×{Party.HHerb}", 11, new Color(1, 1, 1, 0.8f), TextAnchor.MiddleLeft, false);
            float y = inner.y + 28, rh = Mathf.Min(64, (inner.height - 90) / Mathf.Max(1, Party.Members.Count));
            foreach (var id in Party.Members)
            {
                var c = Party.Get(id); var s = Party.StatOf(id);
                Ui.Text(new Rect(inner.x, y, inner.width - 230, rh - 6), $"{Db.Chars[id].name}　HP {c.hp}/{s.hp}", 13, Color.white, TextAnchor.MiddleLeft, false);
                bool full = c.hp >= s.hp;
                if (Ui.Button(new Rect(inner.xMax - 224, y + 4, 108, rh - 14), "やくそう", 12, new Color(0.2f, 0.45f, 0.3f), Party.Herb > 0 && !full)) { Party.Herb--; c.hp = Mathf.Min(s.hp, c.hp + Party.HerbHeal); }
                if (Ui.Button(new Rect(inner.xMax - 110, y + 4, 108, rh - 14), "上やくそう", 12, new Color(0.15f, 0.5f, 0.45f), Party.HHerb > 0 && !full)) { Party.HHerb--; c.hp = Mathf.Min(s.hp, c.hp + 120); }
                y += rh;
            }
            if (Ui.Button(new Rect(inner.x, inner.yMax - 44, inner.width, 40), "閉じる", 14, new Color(0.3f, 0.3f, 0.45f))) dgItems = false;
        }

        void DgDoor(int i)
        {
            var g = dg; var title = g.Choose(i, out var battle);
            if (battle == "boss" && g.lumTemp && Party.Members.Contains("lum"))   // ボス戦の前のルミナとオフィーリアの会話
            {
                dgMsgT = "最深部"; dgFace = Db.Chars["lum"].BustImg("sad"); dgBossTalk = true;
                dgMsg = new List<string> { "ルミナ「……オフィーリア……怖い……」", "オフィーリア「大丈夫ですわ、ルミナ。わたくしがついておりますもの」", "ルミナ「……うん……！」" };
                return;
            }
            if (battle != null) { StartBattle(g.area, battle == "rand" ? null : battle); return; }
            if (g.join != null) { dgJoin = g.join; dgFace = Db.Chars[g.join].BustImg(g.join == "liz" ? "smile" : "surprise"); }
            if (title != null) { dgMsgT = title; dgMsg = g.got.ToList(); Sfx.Play(title == "罠だ！" ? "hit" : "fx"); }
            else if (g.got.Count > 0) DgToast(g.got[0]);
        }

        /// <summary>ダンジョンの戦闘が終わった（ResultGUI のボタンから）</summary>
        void DgAfterBattle(Battle b)
        {
            var g = dg; bt = null;
            if (b.phase == "lose") { g.Leave(); dg = null; DgToast(""); PlayBgm("select"); Go("areas"); dgAreaMsg = "全滅してしまった…　エリアの入口に戻って、体勢を立て直します（HPは全回復）。"; return; }
            if (b.phase == "win" && b.kind == "boss") { PlayBgm("title"); Go("dgclear"); return; }
            PlayBgm("select"); Go("dungeon");
        }
        string dgAreaMsg, dgJoin, dgFace; bool dgBossTalk;

        /// <summary>勝ったときに一度だけ：装備ドロップ・クリア報酬</summary>
        void DgOnWin(Battle b)
        {
            var g = dg; if (g == null) return;
            b.ups.InsertRange(0, g.Drops(b).Select(x => x + "を手に入れた！"));
            if (b.kind == "hidden") b.ups.InsertRange(0, g.HiddenClear().Select(x => "隠しボスの宝：" + x));
            if (b.kind == "boss")
            {
                dgBossCid = J.S(J.L(J.G(g.A, "bosses"))[g.boss], "cid");
                dgClr = g.Clear(out dgUnlock, out dgFirst); dgDrop = b.ups.ToList();
            }
        }

        void DgClearGUI()
        {
            var g = dg; if (g == null) { Go("areas"); return; }
            float W = Ui.W, H = Ui.H; var A = g.A;
            Ui.Fill(new Rect(0, 0, W, H), new Color(0.08f, 0.04f, 0.14f));
            var ir = new Rect(40, 50, 260, 380); Ui.Box(ir, new Color(0.15f, 0.1f, 0.25f), Ui.Gold, 2); Ui.Cover(new Rect(ir.x + 3, ir.y + 3, ir.width - 6, ir.height - 6), Img.Card(dgBossCid));
            float x = 330, w = W - x - 30, y = 40;
            Ui.Text(new Rect(x, y, w, 24), (g.AreaId == Inf.Id ? $"{J.S(A, "name")}・第{Inf.Cur - 1}層" : $"{J.S(A, "name")}・{Dungeon.Diffs[g.diff].nm}"), 14, Ui.Gold2, TextAnchor.MiddleLeft, false); y += 26;
            Ui.Text(new Rect(x, y, w, 56), "DUNGEON CLEAR!", 40, Ui.Gold2, TextAnchor.MiddleLeft); y += 62;
            if (dgFirst) { Ui.Text(new Rect(x, y, w, 22), "はじめてクリアしました！", 15, new Color(0.6f, 1f, 0.75f), TextAnchor.MiddleLeft, false); y += 26; }
            if (dgUnlock != null) { Ui.Text(new Rect(x, y, w, 22), $"難易度「{dgUnlock}」が選べるようになりました", 14, new Color(1f, 0.85f, 0.5f), TextAnchor.MiddleLeft, false); y += 26; }
            foreach (var jid in g.joined) { Ui.Text(new Rect(x, y, w, 24), $"{Db.Chars[jid].name}が正式に仲間になった！", 16, new Color(1f, 0.75f, 0.9f), TextAnchor.MiddleLeft); y += 28; }
            if (dgFirst && J.I(A, "id") == 1) { Ui.Text(new Rect(x, y, w, 22), "ほかのダンジョンにも行けるようになりました！", 14, new Color(1f, 0.85f, 0.5f), TextAnchor.MiddleLeft, false); y += 26; }
            if (dgFirst && J.I(A, "id") == 7) { Ui.Text(new Rect(x, y, w, 22), "物語の世界のダンジョンに行けるようになりました！", 14, new Color(1f, 0.85f, 0.5f), TextAnchor.MiddleLeft, false); y += 26; }
            y += 6;
            Ui.Text(new Rect(x, y, w, 20), "<b>クリア報酬</b>", 13, Ui.Gold2, TextAnchor.MiddleLeft, false); y += 22;
            Ui.Text(new Rect(x + 8, y, w - 8, 60), string.Join("、", dgClr ?? new List<string>()), 13, Color.white); y += 62;
            if (dgDrop != null && dgDrop.Count > 0) { Ui.Text(new Rect(x, y, w, 20), "<b>戦闘の結果</b>", 13, Ui.Gold2, TextAnchor.MiddleLeft, false); y += 22; Ui.Text(new Rect(x + 8, y, w - 8, H - y - 80), string.Join("\n", dgDrop.Take(10)), 11, new Color(0.75f, 1f, 0.85f)); }
            if (Ui.Button(new Rect(x, H - 64, 260, 48), "エリア選択へ", 15, new Color(0.62f, 0.32f, 0.85f))) { dg = null; PlayBgm("select"); Go("areas"); }
            if (Ui.Button(new Rect(x + 270, H - 64, 260, 48), "もう一度入る", 15, new Color(0.3f, 0.3f, 0.45f))) { int a = g.area, d = g.diff; dg = null; DgEnter(a, d); }
        }
    }
}

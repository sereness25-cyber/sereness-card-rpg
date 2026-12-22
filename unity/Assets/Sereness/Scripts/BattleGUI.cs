// 戦闘画面・エリアを選ぶ画面
using System.Linq;
using UnityEngine;

namespace Sereness
{
    public partial class App
    {
        Battle bt;
        float stepT;
        int speed = 1;
        bool auto;
        string popup;          // "skill"（技を選ぶ）／"ally"（だれに使う？）／"log"（履歴）
        SkillDef pendSkill;
        Vector2 popScroll;
        int lastArea = 0;
        bool btWinDone;   // 勝ったときの処理（ダンジョンのドロップなど）をしたか
        static readonly string[] SpeedLabel = { "", "▶ ×1", "▶▶ ×2", "▶▶▶ ×3" };

        void StartBattle(int area, string kind)
        {
            lastArea = area;
            bt = Battle.Start(area, kind, 1, dg);
            btWinDone = false;
            popup = null; stepT = 0.6f;
            PlayBgm(kind == "boss" || kind == "hidden" ? "battle3" : kind == "strong" ? "battle2" : "battle0");
            Go("battle");
        }

        void Update()
        {
            if (screen == "tcg") { TcgUpdate(Time.deltaTime); return; }
            if (screen != "battle" || bt == null) return;
            float dt = Time.deltaTime;
            foreach (var u in bt.allies.Concat(bt.foes))
            {
                u.shake = Mathf.Max(0, u.shake - dt); u.flash = Mathf.Max(0, u.flash - dt);
                u.lunge = Mathf.Max(0, u.lunge - dt); u.popT = Mathf.Max(0, u.popT - dt * speed);
            }
            if (bt.phase == "pick" && auto && popup == null) { bt.AutoPick(); bt.Go(); stepT = 0.2f; }
            if (bt.phase == "run")
            {
                stepT -= dt * speed;
                if (stepT <= 0) { bt.Step(); stepT = 1.0f; }
            }
        }

        // ---- エリアを選ぶ（2列） ----
        void AreasGUI()
        {
            TopBar("カードバトルRPG", "title");
            Ui.Block = dgPickA >= 0 || dgAreaMsg != null;
            Ui.Text(new Rect(300, 12, Ui.W - 520, 34), $"パーティ：{string.Join("・", Party.Members.Select(id => $"{Db.Chars[id].name} Lv{Party.Get(id).lv}"))}\nコイン {Party.Coins}・やくそう {Party.Herb}・上やくそう {Party.HHerb}・脱出の羽 {Party.Esc}", 11, Ui.Gold2);
            if (Ui.Button(new Rect(Ui.W - 210, 10, 200, 34), "全員を回復する（宿屋）", 12, new Color(0.15f, 0.45f, 0.3f))) { Party.HealAll(); Party.Herb = Mathf.Max(Party.Herb, 3); }
            var area = new Rect(12, 54, Ui.W - 24, Ui.H - 62);
            var list = Db.Areas;
            float rowH = 62, colW = (area.width - 18 - 10) / 2;
            scroll = GUI.BeginScrollView(area, scroll, new Rect(0, 0, area.width - 18, Mathf.Ceil(list.Count / 2f) * rowH));
            for (int i = 0; i < list.Count; i++)
            {
                var A = list[i]; float y = (i / 2) * rowH, x = (i % 2) * (colW + 10), w = colW;
                Ui.Box(new Rect(x, y, w, rowH - 6), Ui.Panel, new Color(Ui.Gold.r, Ui.Gold.g, Ui.Gold.b, 0.6f), 1);
                Ui.Cover(new Rect(x + 2, y + 2, 54, rowH - 10), Img.Card(J.S(A, "bg")));
                int id = J.I(A, "id"); var dr = Dungeon.Rec(id); bool open = Dungeon.Open(id); var fl = Dungeon.Floors(A);
                Ui.Text(new Rect(x + 62, y + 4, w - 200, 22), J.S(A, "name") + (dr.first ? "　<color=#7fe0a0><size=11>クリア済み</size></color>" : ""), 14, Color.white, TextAnchor.UpperLeft, false);
                Ui.Text(new Rect(x + 62, y + 26, w - 200, 20), open ? $"{J.S(A, "tier")}・{fl[0]}〜{fl[1]}階・推奨Lv.{Dungeon.RecLv(A, 0)}" : (id >= 8 && id <= 16 ? "黒の塔をクリアすると入れる" : "はじまりの街道をクリアすると入れる"), 11, open ? Ui.Gold2 : new Color(1, 1, 1, 0.5f), TextAnchor.UpperLeft, false);
                if (Ui.Button(new Rect(x + w - 130, y + 10, 124, 36), open ? "入る ▶" : "未解放", 13, new Color(0.45f, 0.2f, 0.6f), open)) dgPickA = i;
            }
            GUI.EndScrollView();
            Ui.Block = false;
            if (dgPickA >= 0) DgPickGUI();
            else if (dgAreaMsg != null)
            {
                Dialog(out var inner, "全滅…");
                Ui.Text(new Rect(inner.x, inner.y, inner.width, inner.height - 56), dgAreaMsg, 14, Color.white);
                if (Ui.Button(new Rect(inner.x, inner.yMax - 46, inner.width, 42), "OK", 15)) dgAreaMsg = null;
            }
        }

        // ---- 戦闘 ----
        void BattleGUI()
        {
            var b = bt; if (b == null) { Go("areas"); return; }
            float W = Ui.W, H = Ui.H;
            bool over = popup != null || b.phase == "win" || b.phase == "lose" || b.phase == "run_away";
            Ui.Block = over;
            // 上のバー
            Ui.Fill(new Rect(0, 0, W, 40), new Color(0.08f, 0.04f, 0.16f, 0.95f));
            Ui.Text(new Rect(10, 6, 140, 28), b.isBoss ? "👑 BOSS" : "BATTLE", 16, Ui.Gold2, TextAnchor.MiddleLeft);
            Ui.Text(new Rect(96, 6, 80, 28), $"TURN {b.turn}", 11, Color.white, TextAnchor.MiddleLeft);
            if (Ui.Button(new Rect(W - 236, 6, 74, 28), SpeedLabel[speed], 11)) speed = speed % 3 + 1;
            if (Ui.Button(new Rect(W - 158, 6, 74, 28), auto ? "AUTO ON" : "AUTO OFF", 11, auto ? new Color(0.8f, 0.55f, 0.1f) : (Color?)null)) auto = !auto;
            if (Ui.Button(new Rect(W - 80, 6, 72, 28), "にげる", 11, new Color(0.3f, 0.3f, 0.4f), !b.isBoss && b.phase == "pick")) { b.RunAway(); }

            // 横画面：左が戦場（上に敵・下に味方）、右がコマンド
            float L = W - 262;
            // 敵
            float fy = 46, fh = H * 0.40f;
            int n = b.foes.Count; float fw = Mathf.Min(fh * 0.72f, (L - 24 - (n - 1) * 8) / n), fx0 = (L - (fw * n + (n - 1) * 8)) / 2;
            int tgt = b.sel >= 0 && b.pick.TryGetValue(b.sel, out var sp) ? sp.target : -1;
            for (int i = 0; i < n; i++)
            {
                var f = b.foes[i];
                float sx = f.shake > 0 ? Mathf.Sin(Time.time * 70) * 6 * (f.shake / 0.35f) : 0, ly = f.lunge > 0 ? 10 * Mathf.Sin(f.lunge / 0.3f * Mathf.PI) : 0;
                var r = new Rect(fx0 + i * (fw + 8) + sx, fy + ly, fw, fh);
                var col = f.Alive ? (i == tgt && b.phase == "pick" ? new Color(1f, 0.85f, 0.4f) : Ui.Gold) : new Color(0.3f, 0.3f, 0.3f);
                Ui.Box(r, new Color(0.1f, 0.06f, 0.16f), col, i == tgt && b.phase == "pick" ? 3 : 1.5f);
                var img = new Rect(r.x + 3, r.y + 3, r.width - 6, r.height - 40);
                var o = GUI.color; if (!f.Alive) GUI.color = new Color(0.3f, 0.3f, 0.3f, 0.6f);
                Ui.Cover(img, Img.Card(f.cid), 0.8f);
                GUI.color = o;
                if (f.flash > 0) Ui.Fill(img, new Color(1, 0.15f, 0.15f, f.flash));
                Ui.Text(new Rect(r.x, r.yMax - 37, r.width, 18), f.name, 11, Color.white, TextAnchor.MiddleCenter, false);
                Ui.Text(new Rect(r.x, r.yMax - 22, r.width, 14), $"Lv.{f.lv}  HP {f.hp}/{f.max}", 9, Ui.Gold2, TextAnchor.MiddleCenter, false);
                Bar(new Rect(r.x + 6, r.yMax - 8, r.width - 12, 5), f.hp, f.max, new Color(0.3f, 0.85f, 0.45f));
                Pop(f, img);
                if (!over && f.Alive && b.phase == "pick" && b.sel >= 0 && GUI.Button(r, GUIContent.none, GUIStyle.none))
                {
                    if (!b.pick.ContainsKey(b.sel)) b.Choose(b.sel, "攻");
                    b.Target(b.pick.Keys.Contains(b.sel) ? b.sel : b.sel, i);
                }
            }

            // ログ
            float ly0 = fy + fh + 6;
            Ui.Box(new Rect(8, ly0, L - 16, 40), new Color(0.06f, 0.03f, 0.1f, 0.9f), new Color(1, 1, 1, 0.15f), 1);
            var last = b.log.Count > 0 ? b.log[b.log.Count - 1] : "";
            if (b.banner != null) Ui.Text(new Rect(14, ly0 - 26, L - 28, 24), $"『{b.banner}』", 16, new Color(1f, 0.85f, 0.4f), TextAnchor.MiddleCenter);
            Ui.Text(new Rect(14, ly0 + 2, L - 80, 38), last, 11, Color.white, TextAnchor.MiddleLeft);
            if (Ui.Button(new Rect(L - 62, ly0 + 7, 50, 26), "履歴", 10, new Color(0.25f, 0.2f, 0.35f))) { popup = "log"; popScroll = new Vector2(0, 99999); }

            // 味方
            float ay = ly0 + 48, ah = H - ay - 8;
            float aw = Mathf.Min(ah * 0.95f, (L - 16 - 2 * 6) / 3f), ax0 = (L - (aw * 3 + 12)) / 2;
            for (int i = 0; i < b.allies.Count; i++)
            {
                var a = b.allies[i];
                float sx = a.shake > 0 ? Mathf.Sin(Time.time * 70) * 6 * (a.shake / 0.35f) : 0, lu = a.lunge > 0 ? -12 * Mathf.Sin(a.lunge / 0.3f * Mathf.PI) : 0;
                var r = new Rect(ax0 + i * (aw + 6) + sx, ay + lu, aw, ah);
                bool on = i == b.sel && b.phase == "pick";
                Ui.Box(r, new Color(0.13f, 0.08f, 0.22f), on ? new Color(1f, 0.85f, 0.4f) : Ui.Gold, on ? 3 : 1.5f);
                var img = new Rect(r.x + 3, r.y + 3, r.width - 6, r.height - 62);
                var o = GUI.color; if (!a.Alive) GUI.color = new Color(0.35f, 0.35f, 0.35f, 0.7f);
                var face = !a.Alive ? "sad" : a.flash > 0 ? "surprise" : a.popT > 0 && a.pop != null && a.pop.StartsWith("+") ? "cheer" : null;
                Ui.TopCrop(img, Img.Get(Db.Chars[a.id].BustImg(face)));
                GUI.color = o;
                if (a.flash > 0) Ui.Fill(img, new Color(1, 0.15f, 0.15f, a.flash * 0.8f));
                if (b.pick.TryGetValue(i, out var pa))
                {
                    var lbl = pa.k == "技" && pa.sk != null ? pa.sk.nm : pa.k == "攻" ? "たたかう" : pa.k == "気" ? "気力をためる" : pa.k == "防" ? "防御" : pa.k == "薬" ? "道具" : pa.k;
                    Ui.Fill(new Rect(img.x, img.y, img.width, 18), new Color(0.05f, 0.02f, 0.1f, 0.8f));
                    Ui.Text(new Rect(img.x, img.y, img.width, 18), lbl, 10, new Color(1f, 0.85f, 0.4f), TextAnchor.MiddleCenter, false);
                }
                var sts = string.Join("", a.st.Where(kv => kv.Value > 0 && StIcon(kv.Key) != null).Select(kv => StIcon(kv.Key)));
                if (sts != "") Ui.Text(new Rect(img.x + 2, img.yMax - 18, img.width, 16), sts, 10, new Color(0.7f, 1f, 0.8f), TextAnchor.LowerLeft, false);
                Ui.Text(new Rect(r.x + 6, r.yMax - 58, r.width - 8, 18), $"{a.name} Lv{a.lv}", 12, Color.white, TextAnchor.MiddleLeft, false);
                Ui.Text(new Rect(r.x + 6, r.yMax - 41, r.width - 8, 14), $"HP {a.hp}/{a.max}", 9, Color.white, TextAnchor.MiddleLeft, false);
                Bar(new Rect(r.x + 6, r.yMax - 27, r.width - 12, 5), a.hp, a.max, new Color(0.3f, 0.85f, 0.45f));
                Ui.Text(new Rect(r.x + 6, r.yMax - 22, r.width - 8, 14), $"気力 {a.ki}/{Party.KiMax}", 9, Color.white, TextAnchor.MiddleLeft, false);
                Bar(new Rect(r.x + 6, r.yMax - 8, r.width - 12, 5), a.ki, Party.KiMax, new Color(1f, 0.75f, 0.25f));
                Pop(a, img);
                if (!over && a.Alive && b.phase == "pick" && GUI.Button(r, GUIContent.none, GUIStyle.none)) b.sel = i;
            }

            // コマンド（右の列）
            var cp0 = new Rect(W - 254, 46, 246, H - 54);
            Ui.Box(cp0, new Color(0.1f, 0.05f, 0.17f, 0.92f), Ui.Gold, 1);
            float cy = cp0.y + 8;
            var selA = b.sel >= 0 ? b.allies[b.sel] : null;
            if (b.phase == "pick")
            {
                Ui.Text(new Rect(cp0.x + 6, cy, cp0.width - 12, 40), selA != null ? $"{selA.name}はどうする？" : "「行動開始！」を押してね", 14, Ui.Gold2, TextAnchor.MiddleCenter);
                float bw = (cp0.width - 16 - 6) / 2f, bh = Mathf.Min(64, (cp0.height - 60 - 12) / 3f), by = cy + 46;
                float X0 = cp0.x + 8, X1 = cp0.x + 8 + bw + 6;
                string cur = selA != null && b.pick.TryGetValue(b.sel, out var cp) ? cp.k : null;
                bool can = selA != null;
                if (Ui.Button(new Rect(X0, by, bw, bh), "たたかう", 14, cur == "攻" ? new Color(0.8f, 0.5f, 0.1f) : (Color?)null, can)) b.Choose(b.sel, "攻");
                if (Ui.Button(new Rect(X1, by, bw, bh), "固有", 14, cur == "技" ? new Color(0.8f, 0.5f, 0.1f) : (Color?)null, can)) { popup = "skill"; popScroll = Vector2.zero; }
                if (Ui.Button(new Rect(X0, by + bh + 6, bw, bh), "気力をためる", 13, cur == "気" ? new Color(0.8f, 0.5f, 0.1f) : (Color?)null, can)) b.Choose(b.sel, "気");
                if (Ui.Button(new Rect(X1, by + bh + 6, bw, bh), "防御", 14, cur == "防" ? new Color(0.8f, 0.5f, 0.1f) : (Color?)null, can)) b.Choose(b.sel, "防");
                if (Ui.Button(new Rect(X0, by + (bh + 6) * 2, bw, bh), $"道具×{b.HerbLeft}", 14, cur == "薬" ? new Color(0.8f, 0.5f, 0.1f) : (Color?)null, can && (b.HerbLeft > 0 || cur == "薬"))) b.Choose(b.sel, "薬");
                if (Ui.Button(new Rect(X1, by + (bh + 6) * 2, bw, bh), "行動開始！", 14, new Color(0.75f, 0.2f, 0.25f), b.AllPicked)) { b.Go(); stepT = 0.15f; }
            }
            else if (b.phase == "run")
            {
                Ui.Text(new Rect(cp0.x, cy + 40, cp0.width, 30), "行動中…", 14, Color.white, TextAnchor.MiddleCenter);
            }

            Ui.Block = false;
            if (popup == "skill" && selA != null) SkillPopup(b, selA);
            else if (popup == "ally" && selA != null) AllyPopup(b);
            else if (popup == "log") LogPopup(b);

            if (b.phase == "win" || b.phase == "lose" || b.phase == "run_away") ResultGUI(b);
        }

        static string StIcon(string k)
        {
            switch (k)
            {
                case "psn": return "毒"; case "par": return "麻"; case "slp": return "眠"; case "cnf": return "混"; case "seal": return "封";
                case "curse": return "呪"; case "weak": return "弱"; case "blind": return "幻"; case "abT": return "攻↑"; case "dbT": return "防↑";
                case "rg": return "再"; case "hst": return "速"; case "guts": return "護"; case "mir": return "影";
                default: return null;
            }
        }

        void Bar(Rect r, int v, int max, Color c)
        {
            Ui.Fill(r, new Color(0, 0, 0, 0.5f));
            Ui.Fill(new Rect(r.x, r.y, r.width * Mathf.Clamp01(max > 0 ? (float)v / max : 0), r.height), c);
        }

        void Pop(Unit u, Rect r)
        {
            if (u.popT <= 0 || u.pop == null) return;
            float t = 1.1f - u.popT;
            var c = u.popCol; c.a = Mathf.Clamp01(u.popT * 2);
            Ui.Text(new Rect(r.x, r.y + r.height * 0.35f - t * 30, r.width, 40), u.pop, 26, c, TextAnchor.MiddleCenter, false);
        }

        static bool NeedsAlly(SkillDef s) => !s.self && (s.fx == "heal" || s.fx == "atkup" || s.fx == "defup" || s.fx == "haste" || s.fx == "guts" || s.fx == "revive");

        void SkillPopup(Battle b, Unit a)
        {
            var r = Dialog(out var inner, $"{a.name}の技　気力 {a.ki}/{Party.KiMax}");
            var L = Party.Skills(a.id);
            float rowH = 46;
            popScroll = GUI.BeginScrollView(new Rect(inner.x, inner.y, inner.width, inner.height - 50), popScroll, new Rect(0, 0, inner.width - 18, L.Count * rowH));
            for (int i = 0; i < L.Count; i++)
            {
                var s = L[i]; bool ok = a.ki >= s.ki; float y = i * rowH, w = inner.width - 18;
                Ui.Box(new Rect(0, y, w, rowH - 4), ok ? new Color(0.22f, 0.15f, 0.35f) : new Color(0.15f, 0.12f, 0.2f), new Color(1, 1, 1, 0.15f), 1);
                Ui.Text(new Rect(8, y + 2, w - 80, 20), s.nm, 13, ok ? Color.white : new Color(1, 1, 1, 0.4f), TextAnchor.UpperLeft, false);
                Ui.Text(new Rect(8, y + 21, w - 16, 18), s.d, 10, new Color(1, 1, 1, ok ? 0.8f : 0.35f), TextAnchor.UpperLeft, false);
                Ui.Text(new Rect(w - 80, y + 2, 72, 20), $"気力{s.ki}", 11, Ui.Gold2, TextAnchor.UpperRight, false);
                if (ok && GUI.Button(new Rect(0, y, w, rowH - 4), GUIContent.none, GUIStyle.none))
                {
                    if (NeedsAlly(s)) { pendSkill = s; popup = "ally"; }
                    else { b.Choose(b.sel, "技", s); popup = null; }
                }
            }
            GUI.EndScrollView();
            if (Ui.Button(new Rect(inner.x, inner.yMax - 42, inner.width, 38), "やめる", 13, new Color(0.3f, 0.3f, 0.4f))) popup = null;
        }

        void AllyPopup(Battle b)
        {
            var s = pendSkill;
            Dialog(out var inner, $"{s.nm}：だれに使う？");
            for (int i = 0; i < b.allies.Count; i++)
            {
                var x = b.allies[i]; bool ok = s.fx == "revive" ? !x.Alive : x.Alive;
                if (Ui.Button(new Rect(inner.x, inner.y + i * 52, inner.width, 46), $"{x.name}　HP {x.hp}/{x.max}{(x.Alive ? "" : "（戦闘不能）")}", 13, null, ok))
                { b.Choose(b.sel, "技", s, i); popup = null; }
            }
            if (Ui.Button(new Rect(inner.x, inner.yMax - 42, inner.width, 38), "もどる", 13, new Color(0.3f, 0.3f, 0.4f))) popup = "skill";
        }

        void LogPopup(Battle b)
        {
            Dialog(out var inner, "戦闘の履歴");
            var lines = b.hist.Concat(b.log).ToList();
            float rowH = 34;
            popScroll = GUI.BeginScrollView(new Rect(inner.x, inner.y, inner.width, inner.height - 50), popScroll, new Rect(0, 0, inner.width - 18, lines.Count * rowH));
            for (int i = 0; i < lines.Count; i++) Ui.Text(new Rect(0, i * rowH, inner.width - 18, rowH), lines[i], 10, lines[i].StartsWith("―") ? Ui.Gold2 : Color.white);
            GUI.EndScrollView();
            if (Ui.Button(new Rect(inner.x, inner.yMax - 42, inner.width, 38), "閉じる", 13, new Color(0.3f, 0.3f, 0.4f))) popup = null;
        }

        Rect Dialog(out Rect inner, string title)
        {
            Ui.Fill(new Rect(0, 0, Ui.W, Ui.H), new Color(0, 0, 0, 0.6f));
            float dw = Mathf.Min(560, Ui.W - 28), dh = Mathf.Min(Ui.H - 24, 500);
            var r = new Rect((Ui.W - dw) / 2, (Ui.H - dh) / 2, dw, dh);
            Ui.Box(r, new Color(0.13f, 0.08f, 0.22f, 0.98f), Ui.Gold, 2);
            Ui.Text(new Rect(r.x + 12, r.y + 8, r.width - 24, 28), title, 16, Ui.Gold2, TextAnchor.MiddleLeft);
            inner = new Rect(r.x + 10, r.y + 42, r.width - 20, r.height - 52);
            // うしろのボタンは Ui.Block で止める（ここで全面ボタンを置くと、ダイアログの中のボタンまで押せなくなる）
            return r;
        }

        void ResultGUI(Battle b)
        {
            Ui.Fill(new Rect(0, 0, Ui.W, Ui.H), new Color(0.03f, 0.01f, 0.08f, 0.85f));
            float y = Ui.H * 0.14f;
            if (b.phase == "win" && !btWinDone) { btWinDone = true; DgOnWin(b); }
            string title = b.phase == "win" ? (b.isBoss ? "ボス撃破！" : "勝利！") : b.phase == "lose" ? "全滅してしまった…" : "うまく逃げられた";
            Ui.Text(new Rect(0, y, Ui.W, 50), title, 34, b.phase == "win" ? Ui.Gold2 : Color.white, TextAnchor.MiddleCenter);
            y += 64;
            if (b.phase == "win")
            {
                Ui.Text(new Rect(0, y, Ui.W, 26), $"⭐ {b.gotExp} EXP（全員）", 17, Color.white, TextAnchor.MiddleCenter); y += 30;
                Ui.Text(new Rect(0, y, Ui.W, 26), $"+{b.gotCoin} コイン（所持 {Party.Coins}）", 15, Ui.Gold2, TextAnchor.MiddleCenter); y += 40;
                var ups = b.ups.Take(12).ToList(); float hw = (Ui.W - 48) / 2;
                for (int i = 0; i < ups.Count; i++) Ui.Text(new Rect(24 + (i % 2) * hw, y + (i / 2) * 24, hw, 22), ups[i], 12, new Color(0.7f, 1f, 0.8f), TextAnchor.MiddleCenter);
            }
            else if (b.phase == "lose") { Ui.Text(new Rect(24, y, Ui.W - 48, 40), "HPを回復して、もう一度挑戦しよう。", 13, Color.white, TextAnchor.MiddleCenter); }
            float by = Ui.H - 64, bw = 260;
            if (dg != null)
            {
                string lbl = b.phase == "lose" ? "エリア選択へ" : b.phase == "win" && b.kind == "boss" ? "クリア報酬へ ▶" : "先へ進む ▶";
                if (Ui.Button(new Rect(Ui.W / 2 - 160, by, 320, 48), lbl, 16, new Color(0.62f, 0.32f, 0.85f))) DgAfterBattle(b);
                return;
            }
            if (Ui.Button(new Rect(Ui.W / 2 - bw - 8, by, bw, 48), "もう一度戦う", 15)) { StartBattle(lastArea, b.kind); return; }
            if (Ui.Button(new Rect(Ui.W / 2 + 8, by, bw, 48), "エリア選択へ", 15, new Color(0.3f, 0.3f, 0.45f))) { bt = null; PlayBgm("select"); Go("areas"); }
        }
    }
}

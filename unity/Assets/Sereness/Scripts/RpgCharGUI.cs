// RPG のキャラクター画面（能力・装備・技・パッシブ）とパーティ編成。ブラウザ版の rpgCharHTML / rpgPartyHTML と同じ
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Sereness
{
    public partial class App
    {
        string rcId; string rcPop;     // rcPop：null／"w"・"a"・"x"（装備を選ぶ）／"skill"／"pas"
        Vector2 rcScroll; bool rpReset;

        /// <summary>キャラの設定資料（ブラウザ版の CX[..].sheet）。ない人は null</summary>
        static string SheetOf(string id) => id == "eri" ? "ex/eri_sheet" : id == "ana" ? "ex/ana_sheet" : id == "p01" ? "ex/rein2_sheet" : id == "liz" ? "ex/liz_sheet" : id == "lum" ? "ex/lum_sheet" : null;

        void RpgCharGUI()
        {
            float W = Ui.W, H = Ui.H;
            var ids = Party.Joined;
            if (rcId == null || !ids.Contains(rcId)) rcId = Party.Members.FirstOrDefault() ?? ids[0];
            var id = rcId; var c = Party.Get(id); var s = Party.StatOf(id); var d = c.Def;
            if (c.pslot == null) Party.PasFix(id);
            Ui.Fill(new Rect(0, 0, W, H), new Color(0.06f, 0.04f, 0.1f));
            Ui.Block = rcPop != null;
            TopBar("キャラクター", "areas");
            // キャラの切りかえ
            float tw = Mathf.Min(110, (W - 300) / Mathf.Max(1, ids.Count) - 6);
            for (int i = 0; i < ids.Count; i++)
                if (Ui.Button(new Rect(230 + i * (tw + 6), 12, tw, 32), Db.Chars[ids[i]].name, 13, ids[i] == id ? new Color(0.62f, 0.32f, 0.85f) : new Color(0.25f, 0.22f, 0.35f))) rcId = ids[i];
            if (Ui.Button(new Rect(W - 130, 12, 118, 32), "パーティ編成", 12, new Color(0.45f, 0.3f, 0.2f))) Go("rpgparty");
            // 左：絵
            var ir = new Rect(10, 54, W * 0.3f, H - 64);
            Ui.Box(ir, new Color(0.12f, 0.08f, 0.2f), new Color(Ui.Gold.r, Ui.Gold.g, Ui.Gold.b, 0.5f), 1);
            Ui.Fit(new Rect(ir.x + 4, ir.y + 4, ir.width - 8, ir.height - 8), Img.Get(d.FullImg()));
            var sheet = SheetOf(id);
            if (sheet != null && Ui.Button(new Rect(ir.x + 8, ir.yMax - 38, 104, 30), "設定資料", 12, new Color(0.25f, 0.22f, 0.35f))) rcPop = "sheet";
            // 右：能力
            float x = ir.xMax + 16, w = W - x - 12, y = 56;
            Ui.Text(new Rect(x, y, w, 30), $"{d.name}　<size=15>Lv.{c.lv}</size>", 22, Color.white, TextAnchor.MiddleLeft); y += 30;
            var aptNm = d.apt == "hp" ? "HP" : d.apt == "atk" ? "攻撃力" : d.apt == "def" ? "防御力" : "-";
            Ui.Text(new Rect(x, y, w, 18), (d.titles.Count > 0 ? $"<color=#ffd66b><b>{d.titles[Mathf.Min(d.titles.Count - 1, c.lv / 100)]}</b></color>　" : "") + $"得意：{aptNm}（よく伸びる）", 11, new Color(1, 1, 1, 0.75f), TextAnchor.MiddleLeft, false); y += 24;
            float hw = (w - 10) / 2;
            var rows = new[] { ("HP", $"{c.hp} / {s.hp}"), ("攻撃力", s.atk.ToString()), ("防御力", s.def.ToString()), ("気力", $"{c.ki} / {Party.KiMax}"), ("次のLvまで", c.lv >= 999 ? "MAX" : $"{Party.Need(c.lv) - c.exp} EXP"), ("パッシブ", $"コスト {Party.PasUsed(id)} / {c.pcap}") };
            for (int i = 0; i < rows.Length; i++)
            {
                var rr = new Rect(x + (i % 2) * (hw + 10), y + (i / 2) * 28, hw, 24);
                Ui.Fill(rr, new Color(1, 1, 1, 0.05f));
                Ui.Text(new Rect(rr.x + 8, rr.y, 90, rr.height), rows[i].Item1, 12, Ui.Gold2, TextAnchor.MiddleLeft, false);
                Ui.Text(new Rect(rr.x + 90, rr.y, rr.width - 98, rr.height), rows[i].Item2, 13, Color.white, TextAnchor.MiddleRight, false);
            }
            y += 3 * 28 + 2;
            Bar(new Rect(x, y, w, 6), c.exp, Party.Need(c.lv), new Color(0.5f, 0.75f, 1f)); y += 14;
            // 装備
            Ui.Text(new Rect(x, y, w, 20), "<b>装備</b>（押すと付けかえ）", 12, Ui.Gold2, TextAnchor.MiddleLeft, false); y += 22;
            foreach (var (sl, nm, key) in new[] { ("w", "武器", c.eqW), ("a", "防具", c.eqA), ("x", "アクセ", c.eqX) })
            {
                var e = Party.Eqi(key); var r = new Rect(x, y, w, 38);
                if (Ui.Button(r, "", 12, new Color(0.18f, 0.13f, 0.28f))) { rcPop = sl; rcScroll = Vector2.zero; }
                Ui.Text(new Rect(r.x + 10, r.y, 60, r.height), nm, 12, Ui.Gold2, TextAnchor.MiddleLeft, false);
                Ui.Text(new Rect(r.x + 70, r.y + 2, r.width - 80, 18), e == null ? "なし" : (e.rar != null ? $"[{e.rar}] " : "") + e.nm, 13, e?.rar != null ? Dungeon.RarColor(e.rar) : Color.white, TextAnchor.MiddleLeft, false);
                Ui.Text(new Rect(r.x + 70, r.y + 19, r.width - 80, 16), e == null ? "" : EqStat(id, e), 10, new Color(1, 1, 1, 0.7f), TextAnchor.MiddleLeft, false);
                y += 42;
            }
            // 技・パッシブ
            y += 4;
            var known = Party.Skills(id).Count;
            if (Ui.Button(new Rect(x, y, hw, 40), $"固有（技） {known}", 14, new Color(0.62f, 0.32f, 0.85f))) { rcPop = "skill"; rcScroll = Vector2.zero; }
            if (Ui.Button(new Rect(x + hw + 10, y, hw, 40), "パッシブ", 14, new Color(0.62f, 0.32f, 0.85f))) { rcPop = "pas"; rcScroll = Vector2.zero; }
            y += 46;
            var sl0 = c.pslot ?? new List<string>();
            Ui.Text(new Rect(x, y, w, H - y - 8), "つけているパッシブ：" + (sl0.Count == 0 ? "なし" : string.Join("・", sl0.Select(k => Party.PasName(id, k)))), 11, new Color(1, 1, 1, 0.8f));
            Ui.Block = false;
            if (rcPop == "w" || rcPop == "a" || rcPop == "x") EqPopGUI(id, rcPop);
            else if (rcPop == "skill") SkillListGUI(id);
            else if (rcPop == "pas") PasPopGUI(id);
            else if (rcPop == "sheet")
            {
                Ui.Fill(new Rect(0, 0, W, H), new Color(0, 0, 0, 0.85f));
                Ui.Fit(new Rect(10, 10, W - 20, H - 40), Img.Get(SheetOf(id)), false);
                Ui.Text(new Rect(0, H - 26, W, 20), "押すと閉じる", 11, Ui.Gold2, TextAnchor.MiddleCenter, false);
                if (Ui.Hit(new Rect(0, 0, W, H))) rcPop = null;
            }
        }

        static string EqStat(string id, EqInfo e) => string.Join(" ", new[] { e.atk > 0 ? $"攻+{e.atk}" : null, e.def > 0 ? $"防+{e.def}" : null, e.hp > 0 ? $"HP+{e.hp}" : null, e.pas != null ? "✦" + Party.PasName(id, e.pas) : null }.Where(t => t != null));

        void EqPopGUI(string id, string slot)
        {
            var c = Party.Get(id); var cur = slot == "w" ? c.eqW : slot == "a" ? c.eqA : c.eqX;
            Dialog(out var inner, $"{c.Def.name}の{(slot == "w" ? "武器" : slot == "a" ? "防具" : "アクセ")}");
            var list = Party.EqChoices(id, slot); float rh = 46;
            var lr = new Rect(inner.x, inner.y, inner.width, inner.height - 50);
            rcScroll = Ui.Scroll(lr, rcScroll, new Rect(0, 0, lr.width - 18, (list.Count + 1) * rh));
            int first = Mathf.Max(0, (int)(rcScroll.y / rh) - 1), last = Mathf.Min(list.Count + 1, first + (int)(lr.height / rh) + 3);
            for (int i = first; i < last; i++)
            {
                var r = new Rect(0, i * rh, lr.width - 18, rh - 4);
                if (i == 0)
                {
                    if (Ui.Button(r, "", 12, cur == null ? new Color(0.35f, 0.2f, 0.5f) : new Color(0.18f, 0.13f, 0.28f))) { Party.Equip(id, slot, null); rcPop = null; }
                    Ui.Text(new Rect(r.x + 12, r.y, r.width, r.height), "なし（外す）", 13, Color.white, TextAnchor.MiddleLeft, false);
                    continue;
                }
                var e = list[i - 1]; bool on = e.key == cur;
                if (Ui.Button(r, "", 12, on ? new Color(0.35f, 0.2f, 0.5f) : new Color(0.18f, 0.13f, 0.28f))) { Party.Equip(id, slot, e.key); rcPop = null; }
                int left = Party.Owned(e.key) - Party.UsedBy(e.key, id);
                Ui.Text(new Rect(r.x + 12, r.y + 3, r.width - 110, 20), (e.rar != null ? $"[{e.rar}] " : "") + e.nm + (on ? "　<color=#7fe0a0><size=10>装備中</size></color>" : ""), 13, e.rar != null ? Dungeon.RarColor(e.rar) : Color.white, TextAnchor.MiddleLeft, false);
                Ui.Text(new Rect(r.x + 12, r.y + 22, r.width - 110, 18), EqStat(id, e), 10, new Color(1, 1, 1, 0.7f), TextAnchor.MiddleLeft, false);
                if (!e.gear) Ui.Text(new Rect(r.xMax - 100, r.y, 90, r.height), $"のこり {left}", 11, new Color(1, 1, 1, 0.6f), TextAnchor.MiddleRight, false);
            }
            GUI.EndScrollView();
            if (list.Count == 0) Ui.Text(new Rect(inner.x, inner.y + 60, inner.width, 40), "この部位の装備を持っていません。宝箱・ボス・武具屋で手に入ります。", 12, new Color(1, 1, 1, 0.6f), TextAnchor.MiddleCenter);
            if (Ui.Button(new Rect(inner.x, inner.yMax - 42, inner.width, 38), "閉じる", 13, new Color(0.3f, 0.3f, 0.4f))) rcPop = null;
        }

        void SkillListGUI(string id)
        {
            var c = Party.Get(id); var all = c.Def.skills;
            Dialog(out var inner, $"{c.Def.name}の固有（習得 {all.Count(x => Party.Has(c, x))}/{all.Count}）");
            float rh = 48; var lr = new Rect(inner.x, inner.y, inner.width, inner.height - 50);
            rcScroll = Ui.Scroll(lr, rcScroll, new Rect(0, 0, lr.width - 18, all.Count * rh));
            int first = Mathf.Max(0, (int)(rcScroll.y / rh) - 1), last = Mathf.Min(all.Count, first + (int)(lr.height / rh) + 3);
            for (int i = first; i < last; i++)
            {
                var x = all[i]; bool has = Party.Has(c, x); var bs = string.IsNullOrEmpty(x.baseId) ? null : all.Find(u => u.id == x.baseId);
                bool rep = has && all.Exists(u => u.baseId == x.id && Party.Has(c, u));
                var r = new Rect(0, i * rh, lr.width - 18, rh - 4); Ui.Fill(r, new Color(1, 1, 1, has ? 0.07f : 0.03f));
                var tr = new Rect(r.x + 4, r.y + 8, 44, 20); Ui.Fill(tr, x.kind == "攻撃" ? new Color(0.6f, 0.2f, 0.25f) : x.kind == "回復" ? new Color(0.2f, 0.5f, 0.3f) : new Color(0.3f, 0.3f, 0.6f)); Ui.Text(tr, x.kind, 10, Color.white, TextAnchor.MiddleCenter, false);
                string nm = has || bs == null ? x.nm : "？？？（上位技）";
                string dd = has || bs == null ? x.d : $"「{bs.nm}」を{x.need}回使う＋Lv.{x.lv}以上で習得（いま{(c.sm.TryGetValue(bs.id, out var n) ? n : 0)}回）";
                if (rep) dd += "（上位技に強化済み）";
                Ui.Text(new Rect(r.x + 56, r.y + 2, r.width - 150, 20), nm, 13, has ? Color.white : new Color(1, 1, 1, 0.55f), TextAnchor.MiddleLeft, false);
                Ui.Text(new Rect(r.x + 56, r.y + 22, r.width - 150, 20), dd, 10, new Color(1, 1, 1, 0.7f), TextAnchor.MiddleLeft, false);
                Ui.Text(new Rect(r.xMax - 92, r.y, 86, r.height), has || bs == null ? $"気力{x.ki}" + (has ? "" : $"\nLv.{x.lv}で習得") : "", 10, Ui.Gold2, TextAnchor.MiddleRight, false);
            }
            GUI.EndScrollView();
            if (Ui.Button(new Rect(inner.x, inner.yMax - 42, inner.width, 38), "閉じる", 13, new Color(0.3f, 0.3f, 0.4f))) rcPop = null;
        }

        void PasPopGUI(string id)
        {
            var c = Party.Get(id); var L = Party.PasLearned(id); var eqk = Party.PasEq(id); var sl = c.pslot;
            var lvList = Party.PasList(id);
            var extra = eqk.Concat(c.pm.Keys).Distinct().Where(k => !lvList.Contains(k) && J.G(Db.PassiveDef, k) != null).ToList();
            Dialog(out var inner, $"{c.Def.name}のパッシブ");
            int used = Party.PasUsed(id);
            Ui.Text(new Rect(inner.x, inner.y, inner.width, 20), $"<b>コスト {used} / {c.pcap}</b>　<size=10>コストの範囲内なら何個でもつけられる。上限はレベルアップ時にときどき（1〜10）増えます</size>", 12, Color.white, TextAnchor.MiddleLeft, false);
            Bar(new Rect(inner.x, inner.y + 22, inner.width, 6), used, c.pcap, new Color(0.7f, 0.5f, 1f));
            float rh = 46; var lr = new Rect(inner.x, inner.y + 34, inner.width, inner.height - 84);
            int n = lvList.Count + extra.Count + 2;
            rcScroll = Ui.Scroll(lr, rcScroll, new Rect(0, 0, lr.width - 18, n * rh));
            float y = 0, rw = lr.width - 18;
            void Row(string k, string how)
            {
                bool on = sl.Contains(k), lrn = L.Contains(k), viaEq = eqk.Contains(k);
                var r = new Rect(0, y, rw, rh - 4); Ui.Fill(r, new Color(1, 1, 1, lrn || viaEq ? 0.07f : 0.03f));
                var tr = new Rect(r.x + 4, r.y + 8, 58, 20);
                Ui.Fill(tr, on ? new Color(0.2f, 0.5f, 0.3f) : viaEq ? new Color(0.3f, 0.3f, 0.6f) : new Color(0.25f, 0.25f, 0.3f));
                Ui.Text(tr, on ? "セット中" : viaEq ? "装備品" : lrn ? "習得" : "未習得", 10, Color.white, TextAnchor.MiddleCenter, false);
                Ui.Text(new Rect(r.x + 70, r.y + 2, r.width - 170, 20), $"{Party.PasName(id, k)}　<size=10><color=#ffd66b>コスト{Party.PasCost(k)}</color></size>", 13, lrn || viaEq ? Color.white : new Color(1, 1, 1, 0.55f), TextAnchor.MiddleLeft, false);
                Ui.Text(new Rect(r.x + 70, r.y + 22, r.width - 170, 20), Party.PasDesc(k) + how, 10, new Color(1, 1, 1, 0.7f), TextAnchor.MiddleLeft, false);
                if (lrn)
                {
                    var br = new Rect(r.xMax - 92, r.y + 7, 86, 28);
                    if (on) { if (Ui.Button(br, "外す", 12, new Color(0.4f, 0.3f, 0.3f))) { sl.Remove(k); c.hp = Mathf.Min(c.hp, Party.StatOf(id).hp); } }
                    else if (Ui.Button(br, "つける", 12, new Color(0.62f, 0.32f, 0.85f), used + Party.PasCost(k) <= c.pcap)) sl.Add(k);
                }
                y += rh;
            }
            Ui.Text(new Rect(0, y, rw, rh), $"レベルで覚えるパッシブ（Lv.999までに{lvList.Count}個）", 12, Ui.Gold2, TextAnchor.MiddleLeft, false); y += rh;
            for (int i = 0; i < lvList.Count; i++) Row(lvList[i], c.lv >= Party.PasLvAt(id, i) ? "" : $"　Lv.{Party.PasLvAt(id, i)}で習得");
            Ui.Text(new Rect(0, y, rw, rh), "装備品から覚えるパッシブ（装備して戦うと熟練度がたまり、100で習得）", 12, Ui.Gold2, TextAnchor.MiddleLeft, false); y += rh;
            foreach (var k in extra) { int v = c.pm.TryGetValue(k, out var q) ? q : 0; Row(k, $"　熟練度 {v}/100" + (v >= 100 ? "（マスター）" : eqk.Contains(k) ? "（装備して戦うとたまる）" : "")); }
            GUI.EndScrollView();
            if (Ui.Button(new Rect(inner.x, inner.yMax - 42, inner.width, 38), "閉じる", 13, new Color(0.3f, 0.3f, 0.4f))) rcPop = null;
        }

        // ---- パーティ編成 ----
        void RpgPartyGUI()
        {
            float W = Ui.W, H = Ui.H;
            Ui.Fill(new Rect(0, 0, W, H), new Color(0.06f, 0.04f, 0.1f));
            TopBar("パーティ編成", "areas");
            Ui.Text(new Rect(16, 52, W - 32, 22), $"戦闘に出る仲間（1〜{Party.PartyMax}人）を選びます。経験値は戦闘に出ている仲間だけに入ります。", 12, new Color(1, 1, 1, 0.8f), TextAnchor.MiddleLeft, false);
            var ids = Party.Joined; int cols = Mathf.Max(3, ids.Count);
            float cw = Mathf.Min(170, (W - 32 - 10 * (cols - 1)) / cols), ch = H - 160, x0 = W / 2 - (ids.Count * cw + (ids.Count - 1) * 10) / 2;
            for (int i = 0; i < ids.Count; i++)
            {
                var id = ids[i]; var c = Party.Get(id); int pi = Party.Members.IndexOf(id);
                var r = new Rect(x0 + i * (cw + 10), 84, cw, ch);
                Ui.Box(r, pi >= 0 ? new Color(0.22f, 0.14f, 0.32f) : new Color(0.1f, 0.08f, 0.14f), pi >= 0 ? Ui.Gold2 : new Color(1, 1, 1, 0.25f), pi >= 0 ? 2 : 1);
                var g = GUI.color; if (pi < 0) GUI.color = new Color(0.6f, 0.6f, 0.6f);
                Ui.TopCrop(new Rect(r.x + 3, r.y + 3, r.width - 6, r.height - 110), Img.Get(c.Def.BustImg()));
                GUI.color = g;
                if (pi >= 0) { var nr = new Rect(r.x + 6, r.y + 6, 30, 30); Ui.Box(nr, new Color(0.62f, 0.32f, 0.85f), Ui.Gold2, 1.5f); Ui.Text(nr, (pi + 1).ToString(), 16, Color.white, TextAnchor.MiddleCenter, false); }
                Ui.Text(new Rect(r.x, r.yMax - 104, r.width, 22), c.Def.name, 15, Color.white, TextAnchor.MiddleCenter);
                Ui.Text(new Rect(r.x, r.yMax - 82, r.width, 18), $"Lv.{c.lv}　HP {c.hp}/{Party.StatOf(id).hp}", 11, Ui.Gold2, TextAnchor.MiddleCenter, false);
                if (pi >= 0)
                {
                    if (Ui.Button(new Rect(r.x + 6, r.yMax - 56, r.width / 2 - 9, 46), "◀ 前へ", 12, new Color(0.3f, 0.3f, 0.45f), pi > 0)) { Party.Members.RemoveAt(pi); Party.Members.Insert(pi - 1, id); }
                    if (Ui.Button(new Rect(r.x + r.width / 2 + 3, r.yMax - 56, r.width / 2 - 9, 46), "外す", 12, new Color(0.45f, 0.25f, 0.25f), Party.Members.Count > 1)) Party.Members.Remove(id);
                }
                else if (Ui.Button(new Rect(r.x + 6, r.yMax - 56, r.width - 12, 46), "入れる", 13, new Color(0.62f, 0.32f, 0.85f), Party.Members.Count < Party.PartyMax)) Party.Members.Add(id);
            }
            Ui.Block = rpReset;
            if (Ui.Button(new Rect(W / 2 - 130, H - 62, 260, 48), "決定", 16, new Color(0.62f, 0.32f, 0.85f))) Go("areas");
            if (Ui.Button(new Rect(12, H - 46, 170, 34), "RPGのデータを消す", 11, new Color(0.4f, 0.2f, 0.2f))) rpReset = true;
            Ui.Block = false;
            if (rpReset)
            {
                Dialog(out var inner, "RPGのデータを消す");
                Ui.Text(new Rect(inner.x, inner.y, inner.width, inner.height - 110), "仲間・レベル・装備・持ち物・ダンジョンのクリア記録・見た会話を消して、RPGを最初からやり直します。\n（コイン・カード・デッキは消えません）\n\n本当に消しますか？", 14, Color.white);
                if (Ui.Button(new Rect(inner.x, inner.yMax - 96, inner.width, 42), "消して最初から", 14, new Color(0.6f, 0.2f, 0.2f))) { Save.Reset(); dg = null; rpReset = false; Go("areas"); }
                if (Ui.Button(new Rect(inner.x, inner.yMax - 46, inner.width, 42), "やめる", 14, new Color(0.3f, 0.3f, 0.45f))) rpReset = false;
            }
        }
    }
}

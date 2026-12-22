// カード図鑑（ブラウザ版の「カード図鑑」と「カード一覧」をひとつに）
// 上：全カード・入手済み・未入手・収集率。左：絞り込み（表示・種類・パック・コスト・レア・検索）。右：カードの格子。
// 持っていないカードは暗く「未入手」。「未入手を隠す」で名前と効果も隠せる。押すと大きく見られる。
using System.Linq;
using Sereness.Tcg;
using UnityEngine;

namespace Sereness
{
    public partial class App
    {
        bool zkOwnedOnly, zkHide;
        string zkType = "", zkPack = "", zkCost = "", zkRar = "", zkQ = "";
        Vector2 zkScroll; CardDef zkZoom;

        static readonly (string k, string l)[] ZkTypes = { ("", "全部"), ("char", "キャラ"), ("magic", "魔法"), ("equip", "装備"), ("item", "アイテム"), ("system", "システム"), ("evolution", "進化") };
        static bool ZkTypeOk(CardDef d, string k) => k == "" || (k == "char" ? d.IsChar && d.type != "evolution" : k == "system" ? d.type == "system" || d.type == "cost" : d.type == k);

        void ZukanStart() { zkHide = PlayerPrefs.GetInt("sereness.zkHide", 0) == 1; zkScroll = Vector2.zero; zkZoom = null; Go("zukan"); }

        void ZukanGUI()
        {
            float W = Ui.W, H = Ui.H;
            bool over = zkZoom != null; Ui.Block = over;
            Ui.Fill(new Rect(0, 0, W, H), new Color(0.13f, 0.07f, 0.2f));
            if (Ui.Button(new Rect(8, 8, 80, 30), "◀ 戻る", 12, new Color(0.22f, 0.12f, 0.32f))) { Go("title"); return; }
            Ui.Text(new Rect(W / 2 - 150, 4, 300, 38), "カード図鑑", 22, Ui.Gold2, TextAnchor.MiddleCenter, false);
            CoinChip(new Rect(W - 148, 8, 140, 30));

            var all = CardDef.All.Values.OrderBy(d => d.id).ToList();
            int total = all.Count, got = all.Count(d => Collection.Owned(d.id) > 0);

            // ---- 左：数字と絞り込み ----
            var side = new Rect(8, 46, 210, H - 54);
            Ui.Box(side, new Color(0.09f, 0.05f, 0.14f), new Color(Ui.Gold.r, Ui.Gold.g, Ui.Gold.b, 0.5f), 1);
            float x = side.x + 8, w = side.width - 16, y = side.y + 8;
            (string v, string l)[] st = { (total.ToString(), "全カード"), (got.ToString(), "入手済み"), ((total - got).ToString(), "未入手"), ((total == 0 ? 0 : got * 100f / total).ToString("0.0") + "%", "収集率") };
            float sw = (w - 6) / 2;
            for (int i = 0; i < 4; i++)
            {
                var r = new Rect(x + (i % 2) * (sw + 6), y + (i / 2) * 44, sw, 40);
                Ui.Box(r, new Color(0.15f, 0.08f, 0.24f), new Color(1, 1, 1, 0.15f), 1);
                Ui.Text(new Rect(r.x, r.y + 2, r.width, 22), st[i].v, 16, Ui.Gold2, TextAnchor.MiddleCenter, false);
                Ui.Text(new Rect(r.x, r.y + 23, r.width, 14), st[i].l, 9, new Color(1, 1, 1, 0.7f), TextAnchor.MiddleCenter, false);
            }
            y += 90;
            Ui.Fill(new Rect(x, y, w, 6), new Color(1, 1, 1, 0.12f));
            Ui.Fill(new Rect(x, y, w * (total == 0 ? 0 : (float)got / total), 6), Ui.Gold);
            y += 14;
            // 表示
            float hw = (w - 4) / 2;
            if (Ui.Button(new Rect(x, y, hw, 28), "全カード", 11, !zkOwnedOnly ? new Color(0.8f, 0.62f, 0.25f) : new Color(0.2f, 0.11f, 0.3f))) { zkOwnedOnly = false; zkScroll = Vector2.zero; }
            if (Ui.Button(new Rect(x + hw + 4, y, hw, 28), "持っているカード", 10, zkOwnedOnly ? new Color(0.8f, 0.62f, 0.25f) : new Color(0.2f, 0.11f, 0.3f))) { zkOwnedOnly = true; zkScroll = Vector2.zero; }
            y += 34;
            // 種類
            Ui.Text(new Rect(x, y, w, 16), "種類", 10, Ui.Gold2, TextAnchor.MiddleLeft, false); y += 17;
            float tw = (w - 8) / 3;
            for (int i = 0; i < ZkTypes.Length; i++)
            {
                var r = new Rect(x + (i % 3) * (tw + 4), y + (i / 3) * 28, tw, 24);
                if (Ui.Button(r, ZkTypes[i].l, 10, zkType == ZkTypes[i].k ? new Color(0.8f, 0.62f, 0.25f) : new Color(0.2f, 0.11f, 0.3f))) { zkType = ZkTypes[i].k; zkScroll = Vector2.zero; }
            }
            y += 3 * 28 + 4;
            // パック・コスト・レア（押すたびに切りかわる）
            var packIds = new[] { "" }.Concat(Collection.Packs.Select(p => p.id).Reverse()).ToArray();
            if (Ui.Button(new Rect(x, y, w, 26), zkPack == "" ? "パック：全部" : $"パック：第{Collection.Pack(zkPack).series}弾 {Collection.Pack(zkPack).name}", 10, new Color(0.2f, 0.11f, 0.3f))) { zkPack = Cycle(packIds, zkPack); zkScroll = Vector2.zero; }
            y += 30;
            if (Ui.Button(new Rect(x, y, hw, 26), zkCost == "" ? "コスト：全部" : $"コスト{zkCost}", 10, new Color(0.2f, 0.11f, 0.3f))) { zkCost = Cycle(CostOpts, zkCost); zkScroll = Vector2.zero; }
            if (Ui.Button(new Rect(x + hw + 4, y, hw, 26), zkRar == "" ? "レア：全部" : zkRar, 10, new Color(0.2f, 0.11f, 0.3f))) { zkRar = Cycle(new[] { "", "UR", "SSR", "SR", "R", "N" }, zkRar); zkScroll = Vector2.zero; }
            y += 30;
            var qr = new Rect(x, y, w, 26);
            Ui.Box(qr, new Color(0.12f, 0.06f, 0.18f), new Color(1, 1, 1, 0.3f), 1);
            var q0 = zkQ; zkQ = GUI.TextField(new Rect(qr.x + 3, qr.y + 3, qr.width - 6, 20), zkQ, 16, SmallField()); if (q0 != zkQ) zkScroll = Vector2.zero;
            if (zkQ == "") Ui.Text(new Rect(qr.x + 6, qr.y, qr.width - 8, 26), "名前・効果で検索", 10, new Color(1, 1, 1, 0.35f), TextAnchor.MiddleLeft, false);
            y += 32;
            bool filt = zkType != "" || zkPack != "" || zkCost != "" || zkRar != "" || zkQ != "";
            if (filt && Ui.Button(new Rect(x, y, w, 24), "× 絞り込みをやめる", 10, new Color(0.35f, 0.15f, 0.2f))) { zkType = zkPack = zkCost = zkRar = zkQ = ""; zkScroll = Vector2.zero; }
            // 未入手を隠す
            var hr = new Rect(x, side.yMax - 32, w, 26);
            if (Ui.Button(hr, (zkHide ? "☑" : "☐") + " 未入手の名前と効果を隠す", 10, new Color(0.2f, 0.11f, 0.3f))) { zkHide = !zkHide; PlayerPrefs.SetInt("sereness.zkHide", zkHide ? 1 : 0); PlayerPrefs.Save(); }

            // ---- 右：カードの格子 ----
            var list = all.Where(d => (!zkOwnedOnly || Collection.Owned(d.id) > 0) && ZkTypeOk(d, zkType)
                    && (zkPack == "" || d.pack == zkPack) && (zkCost == "" || d.cost.ToString() == zkCost) && (zkRar == "" || d.rarity == zkRar)
                    && (zkQ == "" || ((Collection.Owned(d.id) > 0 || !zkHide) && (d.name.Contains(zkQ) || (d.text ?? "").Contains(zkQ))))).ToList();
            var area = new Rect(side.xMax + 8, 46, W - side.xMax - 16, H - 54);
            Ui.Text(new Rect(area.x + 4, area.y, area.width, 18), $"{list.Count}種を表示", 11, new Color(1, 1, 1, 0.7f), TextAnchor.MiddleLeft, false);
            var ga = new Rect(area.x, area.y + 20, area.width, area.height - 20);
            int cols = Mathf.Max(4, Mathf.FloorToInt((ga.width - 16 + 8) / (100 + 8)));
            float cw = (ga.width - 16 - (cols - 1) * 8) / cols, ch = cw * 1.45f, cellH = ch + 22;
            zkScroll = GUI.BeginScrollView(ga, zkScroll, new Rect(0, 0, ga.width - 16, Mathf.Max(ga.height, Mathf.Ceil(list.Count / (float)cols) * cellH + 4)));
            int first = Mathf.Max(0, Mathf.FloorToInt(zkScroll.y / cellH) * cols), last = Mathf.Min(list.Count, first + (Mathf.CeilToInt(ga.height / cellH) + 1) * cols);
            for (int i = first; i < last; i++)
            {
                var d = list[i]; var r = new Rect((i % cols) * (cw + 8), (i / cols) * cellH + 2, cw, ch);
                int own = Collection.Owned(d.id); int no = all.IndexOf(d) + 1;
                if (own == 0 && zkHide)
                {
                    Ui.Box(r, new Color(0.1f, 0.07f, 0.15f), new Color(1, 1, 1, 0.15f), 1);
                    Ui.Text(r, "？", Mathf.RoundToInt(cw * 0.4f), new Color(1, 1, 1, 0.25f), TextAnchor.MiddleCenter, false);
                    Ui.Text(new Rect(r.x, r.yMax + 2, r.width, 16), $"No.{no:000}", 10, new Color(1, 1, 1, 0.5f), TextAnchor.MiddleCenter, false);
                    continue;
                }
                DrawCard(r, d, null, 0, own == 0);
                Ui.Text(new Rect(r.x, r.yMax + 2, r.width, 16), own > 0 ? $"No.{no:000}　×{own}" : $"No.{no:000}　未入手", 10, own > 0 ? Color.white : new Color(1, 1, 1, 0.5f), TextAnchor.MiddleCenter, false);
                if (!over && GUI.Button(r, GUIContent.none, GUIStyle.none)) zkZoom = d;
            }
            if (list.Count == 0) Ui.Text(new Rect(0, 30, ga.width - 16, 40), zkOwnedOnly && got == 0 ? "まだカードを持っていません。パックショップでパックを開けましょう。" : "条件に合うカードはありません", 12, new Color(1, 1, 1, 0.7f), TextAnchor.MiddleCenter);
            GUI.EndScrollView();
            Ui.Block = false;

            if (zkZoom != null)
            {
                var d = zkZoom; int own = Collection.Owned(d.id);
                Ui.Fill(new Rect(0, 0, W, H), new Color(0, 0, 0, 0.8f));
                float h = H - 40, cw2 = h / 1.45f, x0 = (W - (cw2 + 20 + 420)) / 2;
                DrawCard(new Rect(x0, 20, cw2, h), d, null, 0, own == 0);
                var tr = new Rect(x0 + cw2 + 20, 20, 420, H - 100);
                Ui.Box(tr, new Color(0.13f, 0.08f, 0.22f, 0.97f), Ui.Gold, 1.5f);
                var jobNm = d.job == "attacker" ? "アタッカー" : d.job == "defender" ? "ディフェンダー（守護）" : d.job == "supporter" ? "サポーター" : d.job == "sorcerer" ? "ソーサラー" : "";
                var pk = Collection.Pack(d.pack);
                Ui.Text(new Rect(tr.x + 12, tr.y + 10, tr.width - 24, tr.height - 20),
                    $"<b>{d.name}</b>　{d.rarity}・{TypeName(d)}・コスト{d.cost}{(d.IsChar ? $"\nATK {d.atk}／HP {d.hp}　{jobNm}" : d.type == "equip" ? $"\n装備：ATK+{d.eqAtk}／HP+{d.eqHp}" : "")}\n\n{d.text}\n\n<size=11><color=#f7dd9e>{(pk != null ? $"第{pk.series}弾 {pk.name}" : "")}　{(own > 0 ? $"所持 {own}枚" : "未入手")}</color></size>", 13);
                if (Ui.Button(new Rect(tr.x, H - 66, tr.width, 46), "閉じる", 14, new Color(0.3f, 0.3f, 0.45f))) zkZoom = null;
            }
        }
    }
}

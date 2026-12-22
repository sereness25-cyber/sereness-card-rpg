// デッキ編集（ブラウザ版と同じ作り）
// 上：デッキ名・枚数・マイデッキの切りかえ → タブ（メインデッキ／進化デッキ／システム／自動編成）
// → 「デッキ」の列（入れたカード）→ 「カード一覧」（持っているカード。下の − n/所持 ＋ で出し入れ）→ 下：コピー・削除・保存
using System.Collections.Generic;
using System.Linq;
using Sereness.Tcg;
using UnityEngine;

namespace Sereness
{
    public partial class App
    {
        DeckData edDeck; int edIndex = -1; string edSaved;   // 編集中（コピー）・元の番号（-1 は未保存）・保存したときの中身
        string edTab = "main"; Vector2 edScroll; float edDeckX, edChipX;
        string edCost = "", edRar = "", edPack = "", edQ = "";
        CardDef edZoom; bool edAuto, edInfo, edDelAsk; string edMsg; float edMsgT;
        System.Action edAfterAsk; bool edAsk;   // 保存していない変更があるときの確認

        static bool EditSys(CardDef d) => d.type == "system" || d.type == "cost";
        bool InTab(CardDef d) => edTab == "evo" ? d.type == "evolution" : edTab == "sys" ? EditSys(d) : d.type != "evolution" && !EditSys(d);
        bool Dirty => edDeck != null && edDeck.Key != edSaved;

        void DecksStart()
        {
            Collection.Init();
            var L = DeckStore.Decks;
            if (L.Count > 0) LoadDeck(Mathf.Max(0, DeckStore.Active)); else NewDeck();
            edTab = "main"; edScroll = Vector2.zero;
            Go("decks");
        }
        void LoadDeck(int i) { edIndex = i; edDeck = DeckStore.Decks[i].Copy(); edSaved = edDeck.Key; edDeckX = 0; edScroll = Vector2.zero; }
        void NewDeck() { edIndex = -1; edDeck = new DeckData { name = "デッキ" + (DeckStore.Decks.Count + 1) }; edSaved = null; edDeckX = 0; edScroll = Vector2.zero; }
        void AskThen(System.Action a) { if (Dirty) { edAsk = true; edAfterAsk = a; } else a(); }
        void SaveDeck()
        {
            if (edIndex >= 0) DeckStore.Decks[edIndex] = edDeck.Copy();
            else { DeckStore.Decks.Add(edDeck.Copy()); edIndex = DeckStore.Decks.Count - 1; }
            if (edDeck.Problems().Count == 0 || DeckStore.Decks.Count == 1) DeckStore.Active = edIndex;
            DeckStore.Save(); edSaved = edDeck.Key; Toast("保存しました");
        }
        void Toast(string s) { edMsg = s; edMsgT = 2f; }

        int NameCountIn(Dictionary<string, int> box, string name) => box.Where(kv => CardDef.Of(kv.Key)?.name == name).Sum(kv => kv.Value);
        int InDeck(CardDef d) => (d.type == "evolution" ? edDeck.evo : edDeck.cards).TryGetValue(d.id, out var n) ? n : 0;
        string CanAdd(CardDef d)
        {
            bool evo = d.type == "evolution"; var box = evo ? edDeck.evo : edDeck.cards;
            if (!evo && !d.Ready) return "このカードはまだ使えません";
            if (InDeck(d) >= Collection.Owned(d.id)) return "持っている枚数より多くは入れられません";
            if (NameCountIn(box, d.name) >= Rule.CopyMax) return $"同じ名前のカードは{Rule.CopyMax}枚までです";
            if (evo) return edDeck.EvoSize >= Rule.EvoMax ? $"進化デッキは{Rule.EvoMax}枚までです" : null;
            return edDeck.Size >= Rule.Deck ? $"デッキは{Rule.Deck}枚までです" : null;
        }
        void Add(CardDef d)
        {
            var why = CanAdd(d); if (why != null) { Toast(why); return; }
            var box = d.type == "evolution" ? edDeck.evo : edDeck.cards;
            box[d.id] = (box.TryGetValue(d.id, out var n) ? n : 0) + 1;
        }
        void Sub(CardDef d)
        {
            var box = d.type == "evolution" ? edDeck.evo : edDeck.cards;
            if (!box.TryGetValue(d.id, out var n) || n <= 0) return;
            if (n == 1) box.Remove(d.id); else box[d.id] = n - 1;
        }

        static int RarOrd(string r) => System.Array.IndexOf(Collection.Rarities, r);
        static readonly string[] CostOpts = { "", "1", "2", "3", "4", "5", "6", "7", "8", "9", "10" };
        static string Cycle(string[] opts, string cur) => opts[(System.Array.IndexOf(opts, cur) + 1) % opts.Length];

        /// <summary>横にスクロールする列（マウスのホイールでも動く）</summary>
        static void HScroll(Rect r, float contentW, ref float x)
        {
            var e = Event.current;
            if (r.Contains(e.mousePosition))
            {
                if (e.type == EventType.ScrollWheel) { x += (e.delta.y + e.delta.x) * 18; e.Use(); }
                else if (e.type == EventType.MouseDrag) { x -= e.delta.x; e.Use(); }
            }
            x = Mathf.Clamp(x, 0, Mathf.Max(0, contentW - r.width));
        }

        // ---- デッキ編集の画面 ----
        void DeckEditGUI()
        {
            if (edDeck == null) { DecksStart(); return; }
            float W = Ui.W, H = Ui.H;
            bool over = edZoom != null || edAuto || edInfo || edDelAsk || edAsk; Ui.Block = over;
            Ui.Fill(new Rect(0, 0, W, H), new Color(0.2f, 0.11f, 0.3f));
            // 上のバー
            if (Ui.Button(new Rect(8, 8, 66, 30), "◀ 戻る", 12, new Color(0.22f, 0.12f, 0.32f))) AskThen(() => { edDeck = null; Go("title"); });
            Ui.Text(new Rect(80, 6, W - 210, 34), "デッキ編集", 20, Ui.Gold2, TextAnchor.MiddleCenter, false);
            CoinChip(new Rect(W - 128, 8, 120, 30));
            float y = 44;
            // デッキ名・デッキ情報
            Ui.Box(new Rect(8, y, W - 112, 30), new Color(0.12f, 0.06f, 0.18f), Ui.Gold, 1);
            edDeck.name = GUI.TextField(new Rect(14, y + 3, W - 124, 24), edDeck.name, 16, NameStyle());
            if (Ui.Button(new Rect(W - 100, y, 92, 30), "ⓘ デッキ情報", 11, new Color(0.22f, 0.12f, 0.32f))) edInfo = true;
            y += 34;
            // 枚数
            float hw = (W - 20) / 2;
            Ui.Box(new Rect(8, y, hw, 24), new Color(0.12f, 0.06f, 0.18f), new Color(1, 1, 1, 0.25f), 1);
            Ui.Text(new Rect(16, y, hw - 16, 24), $"メインデッキ　<size=15><color={(edDeck.Size == Rule.Deck ? "#7fe7a0" : "#ffffff")}>{edDeck.Size}</color></size> /{Rule.Deck} 枚", 11, Color.white, TextAnchor.MiddleLeft, false);
            Ui.Box(new Rect(12 + hw, y, hw, 24), new Color(0.12f, 0.06f, 0.18f), new Color(1, 1, 1, 0.25f), 1);
            Ui.Text(new Rect(20 + hw, y, hw - 16, 24), $"進化デッキ　<size=15>{edDeck.EvoSize}</size> /{Rule.EvoMax} 枚", 11, Color.white, TextAnchor.MiddleLeft, false);
            y += 28;
            // マイデッキ（横に並ぶ）
            var L = DeckStore.Decks;
            var chipR = new Rect(8, y, W - 16, 32);
            Ui.Box(chipR, new Color(0.12f, 0.06f, 0.18f), new Color(1, 1, 1, 0.2f), 1);
            var names = L.Select((d, i) => (d.name, i)).ToList();
            if (edIndex < 0) names.Add((edDeck.name + "（未保存）", -1));
            float cx = 0, totalW = names.Sum(n => Mathf.Min(150, n.name.Length * 11 + 24) + 6) + 120;
            if (!over) HScroll(chipR, totalW, ref edChipX);
            GUI.BeginGroup(new Rect(chipR.x + 3, chipR.y + 3, chipR.width - 6, chipR.height - 6));
            foreach (var (nm, i) in names)
            {
                float w = Mathf.Min(150, nm.Length * 11 + 24); var r = new Rect(cx - edChipX, 0, w, 26);
                bool on = i == edIndex;
                if (Ui.Button(r, (i == DeckStore.Active && i >= 0 ? "★" : "") + nm, 11, on ? new Color(0.55f, 0.35f, 0.1f) : new Color(0.22f, 0.12f, 0.32f)) && !on && i >= 0) { int k = i; AskThen(() => LoadDeck(k)); }
                cx += w + 6;
            }
            if (Ui.Button(new Rect(cx - edChipX, 0, 114, 26), "＋ 新規デッキ作成", 11, new Color(0.22f, 0.12f, 0.32f), L.Count < 8)) AskThen(NewDeck);
            GUI.EndGroup();
            y += 36;

            // タブ
            var panel = new Rect(8, y, W - 16, H - y - 92);
            Ui.Box(panel, new Color(0.13f, 0.07f, 0.2f), Ui.Gold, 1);
            float tw = (panel.width - 12 - 9) / 4f, ty = y + 6;
            (string k, string l)[] tabs = { ("main", "メインデッキ"), ("evo", "進化デッキ"), ("sys", "システム") };
            for (int i = 0; i < 3; i++)
                if (Ui.Button(new Rect(panel.x + 6 + i * (tw + 3), ty, tw, 26), tabs[i].l, 11, edTab == tabs[i].k ? new Color(0.8f, 0.62f, 0.25f) : new Color(0.2f, 0.11f, 0.3f))) { edTab = tabs[i].k; edScroll = Vector2.zero; edDeckX = 0; }
            if (Ui.Button(new Rect(panel.x + 6 + 3 * (tw + 3), ty, tw, 26), "⇄ 自動編成", 11, new Color(0.2f, 0.11f, 0.3f))) edAuto = true;
            y = ty + 30;

            // デッキ（入れたカードの列）
            var box = edTab == "evo" ? edDeck.evo : edDeck.cards;
            var inDeck = box.Where(kv => kv.Value > 0).Select(kv => CardDef.Of(kv.Key)).Where(d => d != null && InTab(d)).OrderBy(d => d.cost).ThenBy(d => d.id).ToList();
            float dzH = 104;
            var dz = new Rect(panel.x + 6, y, panel.width - 12, dzH);
            Ui.Box(dz, new Color(0.09f, 0.05f, 0.14f), new Color(0.8f, 0.62f, 0.25f, 0.6f), 1);
            Ui.Text(new Rect(dz.x + 6, dz.y + 2, dz.width - 12, 16), (edTab == "evo" ? $"進化デッキ（{edDeck.EvoSize}/{Rule.EvoMax}枚）" : $"デッキ（{edDeck.Size}/{Rule.Deck}枚）") + "<size=9><color=#ffffff99>　カードを押すと出し入れできます</color></size>", 11, Ui.Gold2, TextAnchor.MiddleLeft, false);
            float dcw = 54, dch = dcw * 1.45f;
            var row = new Rect(dz.x + 4, dz.y + 20, dz.width - 8, dch + 4);
            if (!over) HScroll(row, inDeck.Count * (dcw + 6), ref edDeckX);
            GUI.BeginGroup(row);
            for (int i = 0; i < inDeck.Count; i++)
            {
                var d = inDeck[i]; var r = new Rect(i * (dcw + 6) - edDeckX, 4, dcw, dch);
                if (r.xMax < 0 || r.x > row.width) continue;
                DrawCard(r, d);
                Ui.Fill(new Rect(r.x - 2, r.y - 4, 22, 14), new Color(0.98f, 0.85f, 0.45f)); Ui.Text(new Rect(r.x - 2, r.y - 4, 22, 14), "×" + box[d.id], 9, new Color(0.2f, 0.1f, 0.05f), TextAnchor.MiddleCenter, false);
                if (!over && GUI.Button(r, GUIContent.none, GUIStyle.none)) edZoom = d;
            }
            if (inDeck.Count == 0) Ui.Text(new Rect(0, 10, row.width, dch - 10), "下のカード一覧の「＋」で、ここにカードを入れてください。", 11, new Color(1, 1, 1, 0.6f), TextAnchor.MiddleCenter);
            GUI.EndGroup();
            y += dzH + 4;

            // カード一覧（持っているカード）
            var list = CardDef.All.Values.Where(d => Collection.Owned(d.id) > 0 && InTab(d)
                    && (edCost == "" || d.cost.ToString() == edCost) && (edRar == "" || d.rarity == edRar) && (edPack == "" || d.pack == edPack)
                    && (edQ == "" || d.name.Contains(edQ) || (d.text ?? "").Contains(edQ)))
                .OrderByDescending(d => RarOrd(d.rarity)).ThenBy(d => d.cost).ThenBy(d => d.id).ToList();
            bool filt = edCost != "" || edRar != "" || edPack != "" || edQ != "";
            Ui.Text(new Rect(panel.x + 8, y, panel.width - 16, 18), $"カード一覧　<size=10><color=#ffffffaa>持っているカード（{list.Count}種類{(filt ? "・絞り込み中" : "")}）</color></size>", 13, Ui.Gold2, TextAnchor.MiddleLeft, false);
            y += 20;
            // 絞り込み（押すたびに切りかわる）
            float fw = (panel.width - 12 - 9) / 4f;
            var packIds = new[] { "" }.Concat(Collection.Packs.Select(p => p.id).Reverse()).ToArray();
            if (Ui.Button(new Rect(panel.x + 6, y, fw, 24), edPack == "" ? "パック：全部" : $"第{Collection.Pack(edPack).series}弾", 10, new Color(0.2f, 0.11f, 0.3f))) edPack = Cycle(packIds, edPack);
            if (Ui.Button(new Rect(panel.x + 6 + fw + 3, y, fw, 24), edCost == "" ? "コスト：全部" : $"コスト{edCost}", 10, new Color(0.2f, 0.11f, 0.3f))) edCost = Cycle(CostOpts, edCost);
            if (Ui.Button(new Rect(panel.x + 6 + (fw + 3) * 2, y, fw, 24), edRar == "" ? "レア：全部" : edRar, 10, new Color(0.2f, 0.11f, 0.3f))) edRar = Cycle(new[] { "", "UR", "SSR", "SR", "R", "N" }, edRar);
            var qr = new Rect(panel.x + 6 + (fw + 3) * 3, y, fw, 24);
            Ui.Box(qr, new Color(0.12f, 0.06f, 0.18f), new Color(1, 1, 1, 0.3f), 1);
            edQ = GUI.TextField(new Rect(qr.x + 3, qr.y + 2, qr.width - (filt ? 26 : 6), 20), edQ, 12, SmallField());
            if (edQ == "") Ui.Text(new Rect(qr.x + 5, qr.y, qr.width - 8, 24), "検索", 10, new Color(1, 1, 1, 0.35f), TextAnchor.MiddleLeft, false);
            if (filt && GUI.Button(new Rect(qr.xMax - 22, qr.y + 2, 20, 20), "×")) { edCost = edRar = edPack = edQ = ""; }
            y += 28;
            // カードの格子
            var area = new Rect(panel.x + 4, y, panel.width - 8, panel.yMax - y - 4);
            float cw = (area.width - 16 - 3 * 6) / 4f, ch = cw * 1.45f, cellH = ch + 26;
            edScroll = GUI.BeginScrollView(area, edScroll, new Rect(0, 0, area.width - 16, Mathf.Max(area.height, Mathf.Ceil(list.Count / 4f) * cellH + 4)));
            int first = Mathf.Max(0, Mathf.FloorToInt(edScroll.y / cellH) * 4), last = Mathf.Min(list.Count, first + (Mathf.CeilToInt(area.height / cellH) + 1) * 4);
            for (int i = first; i < last; i++)
            {
                var d = list[i]; var r = new Rect((i % 4) * (cw + 6), (i / 4) * cellH + 4, cw, ch);
                int n = InDeck(d), own = Collection.Owned(d.id);
                DrawCard(r, d, null, 0, false, n > 0);
                if (n > 0) { Ui.Fill(new Rect(r.x - 2, r.y - 4, 24, 15), new Color(0.98f, 0.85f, 0.45f)); Ui.Text(new Rect(r.x - 2, r.y - 4, 24, 15), "×" + n, 10, new Color(0.2f, 0.1f, 0.05f), TextAnchor.MiddleCenter, false); }
                if (!over && GUI.Button(r, GUIContent.none, GUIStyle.none)) edZoom = d;
                float by = r.yMax + 3, bw = 24;
                if (Ui.Button(new Rect(r.x, by, bw, 20), "−", 13, new Color(0.2f, 0.11f, 0.3f), n > 0)) Sub(d);
                Ui.Text(new Rect(r.x + bw, by, cw - bw * 2, 20), $"{n}/{own}", 10, Color.white, TextAnchor.MiddleCenter, false);
                if (Ui.Button(new Rect(r.xMax - bw, by, bw, 20), "＋", 13, new Color(0.2f, 0.11f, 0.3f), CanAdd(d) == null)) Add(d);
            }
            if (list.Count == 0)
            {
                Ui.Text(new Rect(0, 20, area.width - 16, 50), Collection.Kinds == 0 ? "まだカードを持っていません。\nショップでパックを開けて、カードを集めましょう。" : "条件に合うカードはありません。", 12, new Color(1, 1, 1, 0.7f), TextAnchor.MiddleCenter);
                if (Collection.Kinds == 0 && Ui.Button(new Rect((area.width - 16) / 2 - 80, 80, 160, 38), "ショップへ", 14, new Color(0.75f, 0.2f, 0.3f))) AskThen(() => { edDeck = null; ShopStart(); });
            }
            GUI.EndScrollView();

            // 下：状態とボタン
            var pr = edDeck.Problems();
            var wr = new Rect(8, H - 86, W - 16, 26);
            Ui.Box(wr, pr.Count == 0 ? new Color(0.06f, 0.2f, 0.15f) : new Color(0.25f, 0.08f, 0.1f), pr.Count == 0 ? new Color(0.4f, 0.8f, 0.55f) : new Color(0.9f, 0.45f, 0.4f), 1);
            Ui.Text(wr, pr.Count == 0 ? "✓ このデッキで対戦できます" : "⚠ " + pr[0], 11, pr.Count == 0 ? new Color(0.6f, 1f, 0.75f) : new Color(1f, 0.8f, 0.7f), TextAnchor.MiddleCenter, false);
            float bw2 = (W - 16 - 12) / 3f, byy = H - 54;
            if (Ui.Button(new Rect(8, byy, bw2, 44), "デッキをコピー", 12, new Color(0.22f, 0.12f, 0.32f), L.Count < 8))
            { var c = edDeck.Copy(); c.name = (c.name + "（コピー）"); DeckStore.Decks.Add(c); DeckStore.Save(); LoadDeck(DeckStore.Decks.Count - 1); Toast("コピーしました"); }
            if (Ui.Button(new Rect(14 + bw2, byy, bw2, 44), "デッキを削除", 12, new Color(0.4f, 0.14f, 0.22f), edIndex >= 0)) edDelAsk = true;
            if (Ui.Button(new Rect(20 + bw2 * 2, byy, bw2, 44), "✓ 保存する", 15, new Color(0.62f, 0.32f, 0.85f))) SaveDeck();
            if (edMsgT > 0) { edMsgT -= Time.deltaTime; Ui.Fill(new Rect(30, H - 124, W - 60, 30), new Color(0, 0, 0, 0.85f)); Ui.Text(new Rect(30, H - 124, W - 60, 30), edMsg, 12, Ui.Gold2, TextAnchor.MiddleCenter, false); }
            Ui.Block = false;

            if (edZoom != null) EdZoomGUI();
            else if (edAuto) EdAutoGUI();
            else if (edInfo) EdInfoGUI(pr);
            else if (edDelAsk)
            {
                Dialog(out var inner, "デッキの削除");
                Ui.Text(new Rect(inner.x, inner.y, inner.width, 90), $"「{edDeck.name}」を削除しますか？\n\nデッキに入れていたカードは、コレクションに残ります。削除したデッキは元に戻せません。", 13);
                if (Ui.Button(new Rect(inner.x, inner.yMax - 44, inner.width / 2 - 4, 40), "削除する", 14, new Color(0.6f, 0.2f, 0.25f)))
                {
                    L.RemoveAt(edIndex); if (DeckStore.Active >= L.Count) DeckStore.Active = Mathf.Max(0, L.Count - 1); DeckStore.Save();
                    edDelAsk = false; if (L.Count > 0) LoadDeck(Mathf.Max(0, DeckStore.Active)); else NewDeck();
                }
                if (Ui.Button(new Rect(inner.x + inner.width / 2 + 4, inner.yMax - 44, inner.width / 2 - 4, 40), "やめる", 14, new Color(0.3f, 0.3f, 0.45f))) edDelAsk = false;
            }
            else if (edAsk)
            {
                Dialog(out var inner, "保存していない変更があります");
                Ui.Text(new Rect(inner.x, inner.y, inner.width, 60), $"「{edDeck.name}」の変更を保存しますか？", 13);
                float b3 = (inner.width - 8) / 3;
                if (Ui.Button(new Rect(inner.x, inner.yMax - 44, b3, 40), "やめる", 12, new Color(0.3f, 0.3f, 0.45f))) edAsk = false;
                if (Ui.Button(new Rect(inner.x + b3 + 4, inner.yMax - 44, b3, 40), "保存しない", 12, new Color(0.4f, 0.2f, 0.25f))) { edAsk = false; edSaved = edDeck.Key; edAfterAsk?.Invoke(); }
                if (Ui.Button(new Rect(inner.x + (b3 + 4) * 2, inner.yMax - 44, b3, 40), "保存する", 12, new Color(0.62f, 0.32f, 0.85f))) { edAsk = false; SaveDeck(); edAfterAsk?.Invoke(); }
            }
        }

        GUIStyle nameStyle, smallField;
        GUIStyle NameStyle()
        {
            if (nameStyle != null) return nameStyle;
            nameStyle = new GUIStyle(GUI.skin.label) { fontSize = 15, alignment = TextAnchor.MiddleLeft, font = Ui.Font };
            nameStyle.normal.textColor = Color.white; nameStyle.focused.textColor = Color.white; nameStyle.hover.textColor = Color.white;
            return nameStyle;
        }
        GUIStyle SmallField()
        {
            if (smallField != null) return smallField;
            smallField = new GUIStyle(NameStyle()) { fontSize = 11 };
            return smallField;
        }

        void EdInfoGUI(List<string> pr)
        {
            Dialog(out var inner, "デッキ情報");
            var counts = new int[11];
            foreach (var kv in edDeck.cards) { var d = CardDef.Of(kv.Key); if (d != null) counts[Mathf.Clamp(d.cost, 1, 10)] += kv.Value; }
            int mx = Mathf.Max(1, counts.Max());
            Ui.Text(new Rect(inner.x, inner.y, inner.width, 20), $"メインデッキ {edDeck.Size}/{Rule.Deck}枚・進化デッキ {edDeck.EvoSize}/{Rule.EvoMax}枚", 12);
            Ui.Text(new Rect(inner.x, inner.y + 26, inner.width, 18), "デッキ構成（コスト）", 11, Ui.Gold2);
            float bw = inner.width / 10f;
            for (int c = 1; c <= 10; c++)
            {
                float bh = 60f * counts[c] / mx, bx = inner.x + (c - 1) * bw;
                Ui.Fill(new Rect(bx + 4, inner.y + 110 - bh, bw - 8, bh), new Color(0.75f, 0.5f, 1f));
                Ui.Text(new Rect(bx, inner.y + 110, bw, 14), c == 10 ? "10+" : c.ToString(), 9, new Color(1, 1, 1, 0.7f), TextAnchor.MiddleCenter, false);
                if (counts[c] > 0) Ui.Text(new Rect(bx, inner.y + 94 - bh, bw, 14), counts[c].ToString(), 9, Color.white, TextAnchor.MiddleCenter, false);
            }
            float y = inner.y + 132;
            Ui.Text(new Rect(inner.x, y, inner.width, 18), "レア度", 11, Ui.Gold2); y += 20;
            var rs = new[] { "UR", "SSR", "SR", "R", "N" }; float rw = inner.width / 5f;
            for (int i = 0; i < 5; i++)
            {
                int n = edDeck.cards.Where(kv => CardDef.Of(kv.Key)?.rarity == rs[i]).Sum(kv => kv.Value);
                Ui.Fill(new Rect(inner.x + i * rw + 4, y, 36, 18), RarityColor(rs[i]));
                Ui.Text(new Rect(inner.x + i * rw + 4, y, 36, 18), rs[i], 10, rs[i] == "N" ? Color.black : Color.white, TextAnchor.MiddleCenter, false);
                Ui.Text(new Rect(inner.x + i * rw + 42, y, rw - 42, 18), n.ToString(), 12, Color.white, TextAnchor.MiddleLeft, false);
            }
            y += 28;
            Ui.Text(new Rect(inner.x, y, inner.width, 90), pr.Count == 0 ? "このデッキで対戦できます。" : string.Join("\n", pr.Take(4).Select(x => "・" + x)), 11, pr.Count == 0 ? new Color(0.6f, 1f, 0.75f) : new Color(1f, 0.8f, 0.7f));
            y += 94;
            Ui.Text(new Rect(inner.x, y, inner.width, 80), $"ルール：メインデッキはちょうど{Rule.Deck}枚、同じ名前のカードは{Rule.CopyMax}枚まで、進化デッキは{Rule.EvoMax}枚まで。持っている枚数より多くは入れられません。", 10, new Color(1, 1, 1, 0.7f));
            if (Ui.Button(new Rect(inner.x, inner.yMax - 44, inner.width, 40), "閉じる", 13, new Color(0.3f, 0.3f, 0.45f))) edInfo = false;
        }

        void EdZoomGUI()
        {
            var d = edZoom;
            Ui.Fill(new Rect(0, 0, Ui.W, Ui.H), new Color(0, 0, 0, 0.78f));
            float w = Ui.W * 0.5f, h = w * 1.45f;
            DrawCard(new Rect((Ui.W - w) / 2, 24, w, h), d);
            var tr = new Rect(20, 34 + h, Ui.W - 40, Ui.H - h - 150);
            Ui.Box(tr, new Color(0.13f, 0.08f, 0.22f, 0.97f), Ui.Gold, 1.5f);
            var jobNm = d.job == "attacker" ? "アタッカー" : d.job == "defender" ? "ディフェンダー（守護）" : d.job == "supporter" ? "サポーター" : d.job == "sorcerer" ? "ソーサラー" : "";
            Ui.Text(new Rect(tr.x + 10, tr.y + 8, tr.width - 20, tr.height - 16), $"<b>{d.name}</b>　{d.rarity}・コスト{d.cost}{(d.IsChar ? $"\nATK {d.atk}／HP {d.hp}　{jobNm}" : d.type == "equip" ? $"\n装備：ATK+{d.eqAtk}／HP+{d.eqHp}" : "")}\n\n{d.text}\n\n<size=10>所持 {Collection.Owned(d.id)}枚</size>", 12);
            int n = InDeck(d); var why = CanAdd(d);
            Ui.Text(new Rect(20, Ui.H - 108, Ui.W - 40, 18), $"デッキに{n}枚" + (why != null && n < Collection.Owned(d.id) ? $"（{why}）" : ""), 11, Ui.Gold2, TextAnchor.MiddleCenter, false);
            if (Ui.Button(new Rect(30, Ui.H - 88, (Ui.W - 70) / 2, 40), "− 1枚はずす", 13, new Color(0.3f, 0.3f, 0.45f), n > 0)) Sub(d);
            if (Ui.Button(new Rect(40 + (Ui.W - 70) / 2, Ui.H - 88, (Ui.W - 70) / 2, 40), "＋ 1枚入れる", 13, new Color(0.6f, 0.25f, 0.35f), why == null)) Add(d);
            if (Ui.Button(new Rect(30, Ui.H - 44, Ui.W - 60, 36), "閉じる", 13, new Color(0.3f, 0.3f, 0.45f))) edZoom = null;
        }

        // ---- 自動編成 ----
        static readonly (string theme, string label)[] AutoThemes =
        {
            ("control", "総合コントロール"), ("aggro", "高火力速攻"), ("rush", "連続攻撃"), ("equip", "装備強化"),
            ("heal", "守り重視"), ("support", "サポート連鎖"), ("magic", "魔法コントロール"),
        };
        static readonly string[] AutoWords = { "カフェ", "童話", "時計塔", "鬼" };
        void EdAutoGUI()
        {
            Dialog(out var inner, "⇄ 自動編成");
            Ui.Text(new Rect(inner.x, inner.y, inner.width, 34), "持っているカードから40枚を組みます。いまのデッキの中身は入れ替わります（保存するまでは元に戻せます）。進化デッキは、入れたキャラに合う進化カードを自動で入れます。", 10, new Color(1, 1, 1, 0.8f));
            float y = inner.y + 44, bw = (inner.width - 8) / 2;
            Ui.Text(new Rect(inner.x, y, inner.width, 18), "方針", 11, Ui.Gold2, TextAnchor.MiddleLeft, false); y += 20;
            for (int i = 0; i < AutoThemes.Length; i++)
                if (Ui.Button(new Rect(inner.x + (i % 2) * (bw + 8), y + (i / 2) * 40, bw, 34), AutoThemes[i].label, 12, new Color(0.35f, 0.25f, 0.5f)))
                    SetDeck(Decks.Build(AutoThemes[i].theme), AutoThemes[i].label);
            y += 4 * 40 + 6;
            Ui.Text(new Rect(inner.x, y, inner.width, 18), "名前に入っている言葉で集める", 11, Ui.Gold2, TextAnchor.MiddleLeft, false); y += 20;
            float ww = (inner.width - 3 * 6) / 4;
            for (int i = 0; i < AutoWords.Length; i++)
                if (Ui.Button(new Rect(inner.x + i * (ww + 6), y, ww, 34), AutoWords[i], 12, new Color(0.45f, 0.3f, 0.2f))) BuildByWord(AutoWords[i]);
            if (Ui.Button(new Rect(inner.x, inner.yMax - 40, inner.width, 36), "やめる", 13, new Color(0.3f, 0.3f, 0.45f))) edAuto = false;
        }
        void SetDeck(List<string> l, string label)
        {
            edDeck.cards.Clear(); edDeck.evo.Clear();
            foreach (var id in l) { var d = CardDef.Of(id); if (CanAdd(d) == null) Add(d); }
            FillRest(); AutoEvo(); edAuto = false; edTab = "main";
            Toast(edDeck.Size < Rule.Deck ? $"持っているカードが足りず、{edDeck.Size}枚になりました" : $"「{label}」で組みました");
        }
        void BuildByWord(string w)
        {
            edDeck.cards.Clear(); edDeck.evo.Clear();
            var pool = CardDef.All.Values.Where(d => d.Ready && d.type != "evolution" && d.name.Contains(w)).OrderBy(d => d.cost).ToList();
            for (int round = 0; round < Rule.CopyMax; round++)
                foreach (var d in pool) { if (edDeck.Size >= Rule.Deck) break; if (CanAdd(d) == null) Add(d); }
            FillRest(); AutoEvo(); edAuto = false; edTab = "main";
            Toast(edDeck.Size < Rule.Deck ? $"持っているカードが足りず、{edDeck.Size}枚になりました" : $"「{w}」のデッキを組みました");
        }
        /// <summary>40枚に足りない分を、持っているカードの軽い順で埋める</summary>
        void FillRest()
        {
            foreach (var d in CardDef.All.Values.Where(d => d.Ready && d.type != "evolution").OrderBy(d => (d.IsChar ? 0 : 2) + d.cost - RarOrd(d.rarity) * 0.3f))
            { if (edDeck.Size >= Rule.Deck) break; while (CanAdd(d) == null && edDeck.Size < Rule.Deck) Add(d); }
        }
        void AutoEvo()
        {
            edDeck.evo.Clear();
            foreach (var id in Decks.EvoFor(edDeck.List())) { var d = CardDef.Of(id); if (CanAdd(d) == null) Add(d); }
        }
    }
}

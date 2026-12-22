// デッキ編集（デッキ一覧 → 編集画面）。デッキは PlayerPrefs に保存（Windows・iOS どちらでも使える）
using System.Collections.Generic;
using System.Linq;
using Sereness.Tcg;
using UnityEngine;

namespace Sereness
{
    public class DeckData
    {
        public string name = "新しいデッキ";
        public Dictionary<string, int> cards = new Dictionary<string, int>();
        public Dictionary<string, int> evo = new Dictionary<string, int>();
        public int Size => cards.Values.Sum();
        public int EvoSize => evo.Values.Sum();
        public List<string> List() => cards.SelectMany(kv => Enumerable.Repeat(kv.Key, kv.Value)).ToList();
        public List<string> EvoList() => evo.SelectMany(kv => Enumerable.Repeat(kv.Key, kv.Value)).ToList();
        public DeckData Copy() => new DeckData { name = name, cards = new Dictionary<string, int>(cards), evo = new Dictionary<string, int>(evo) };

        /// <summary>デッキの問題点（空ならこのデッキで遊べる）</summary>
        public List<string> Problems()
        {
            var o = new List<string>();
            if (Size != Rule.Deck) o.Add($"デッキは{Rule.Deck}枚ちょうどにしてください（いま{Size}枚）");
            foreach (var g in cards.Where(kv => kv.Value > 0).GroupBy(kv => CardDef.Of(kv.Key)?.name ?? kv.Key))
                if (g.Sum(kv => kv.Value) > Rule.CopyMax) o.Add($"「{g.Key}」は{Rule.CopyMax}枚までです");
            if (EvoSize > Rule.EvoMax) o.Add($"進化デッキは{Rule.EvoMax}枚までです");
            foreach (var kv in cards) { var d = CardDef.Of(kv.Key); if (d != null && !d.Ready) o.Add($"「{d.name}」はまだ使えません"); }
            return o;
        }
    }

    /// <summary>デッキの保存（1行1デッキ：名前 TAB カード TAB 進化。カードは「S001*3,S002*1」）</summary>
    public static class DeckStore
    {
        const string Key = "sereness.decks", ActiveKey = "sereness.activeDeck";
        static List<DeckData> decks;
        public static List<DeckData> Decks { get { if (decks == null) Load(); return decks; } }
        public static int Active
        {
            get { int i = PlayerPrefs.GetInt(ActiveKey, 0); return Decks.Count == 0 ? -1 : Mathf.Clamp(i, 0, Decks.Count - 1); }
            set { PlayerPrefs.SetInt(ActiveKey, value); PlayerPrefs.Save(); }
        }
        static Dictionary<string, int> Parse(string s)
        {
            var d = new Dictionary<string, int>();
            foreach (var t in (s ?? "").Split(',').Where(x => x.Length > 0))
            {
                var a = t.Split('*'); int n = a.Length > 1 && int.TryParse(a[1], out var v) ? v : 1;
                if (CardDef.Of(a[0]) != null) d[a[0]] = n;
            }
            return d;
        }
        static string Join(Dictionary<string, int> d) => string.Join(",", d.Where(kv => kv.Value > 0).Select(kv => kv.Key + "*" + kv.Value));
        public static void Load()
        {
            decks = new List<DeckData>();
            foreach (var line in PlayerPrefs.GetString(Key, "").Split('\n').Where(x => x.Length > 0))
            {
                var a = line.Split('\t');
                decks.Add(new DeckData { name = a[0], cards = Parse(a.Length > 1 ? a[1] : ""), evo = Parse(a.Length > 2 ? a[2] : "") });
            }
        }
        public static void Save()
        {
            PlayerPrefs.SetString(Key, string.Join("\n", Decks.Select(d => d.name.Replace("\t", " ").Replace("\n", " ") + "\t" + Join(d.cards) + "\t" + Join(d.evo))));
            PlayerPrefs.Save();
        }
        /// <summary>遊べるデッキ（問題のないもの）</summary>
        public static List<DeckData> Playable => Decks.Where(d => d.Problems().Count == 0).ToList();
    }

    public partial class App
    {
        DeckData edDeck; int edIndex = -1;   // 編集中（コピー）と、元のデッキの番号（-1 は新しいデッキ）
        string edTab = "unit"; int edCost; bool edShowDeck; Vector2 edScroll;
        CardDef edZoom; bool edAuto; string edMsg; float edMsgT;
        bool edConfirmDel; int edDelIndex = -1;

        static readonly (string key, string label)[] EdTabs = { ("unit", "ユニット"), ("spell", "魔法・アイテム"), ("other", "装備・システム"), ("evo", "進化") };
        static bool InTab(CardDef d, string t) => t == "unit" ? d.type == "character" : t == "spell" ? d.IsSpell : t == "evo" ? d.type == "evolution" : (d.type == "equip" || d.IsSys || d.type == "cost");

        // ---- デッキ一覧 ----
        void DecksGUI()
        {
            TopBar("デッキ編集", "title");
            var L = DeckStore.Decks; int act = DeckStore.Active;
            bool block = edConfirmDel; Ui.Block = block;
            float y = 56;
            Ui.Text(new Rect(14, y, Ui.W - 28, 36), "デッキを押すと編集できます。★は大会などで使うデッキです。いまは全部のカードを3枚ずつ使えます。", 11, new Color(1, 1, 1, 0.8f));
            y += 40;
            scroll = GUI.BeginScrollView(new Rect(8, y, Ui.W - 16, Ui.H - y - 70), scroll, new Rect(0, 0, Ui.W - 34, Mathf.Max(1, L.Count) * 78));
            if (L.Count == 0) Ui.Text(new Rect(0, 20, Ui.W - 34, 40), "まだデッキがありません。下の「新しいデッキ」から作ってください。", 13, Color.white, TextAnchor.MiddleCenter);
            for (int i = 0; i < L.Count; i++)
            {
                var d = L[i]; var pr = d.Problems(); var r = new Rect(0, i * 78, Ui.W - 34, 70);
                Ui.Box(r, i == act ? new Color(0.32f, 0.2f, 0.42f) : Ui.Panel, i == act ? new Color(1f, 0.85f, 0.4f) : Ui.Gold, i == act ? 2.5f : 1);
                var top = d.cards.Keys.Select(CardDef.Of).Where(c => c != null).OrderByDescending(c => c.rarity == "UR" ? 5 : c.rarity == "SSR" ? 4 : c.rarity == "SR" ? 3 : 1).ThenByDescending(c => c.cost).FirstOrDefault();
                if (top != null) Ui.Cover(new Rect(r.x + 4, r.y + 4, 46, 62), Img.Card(top.id), 0.6f);
                Ui.Text(new Rect(r.x + 58, r.y + 6, r.width - 150, 22), (i == act ? "★ " : "") + d.name, 14, Color.white, TextAnchor.MiddleLeft, false);
                Ui.Text(new Rect(r.x + 58, r.y + 30, r.width - 150, 36), pr.Count == 0 ? $"{d.Size}枚・進化{d.EvoSize}枚　遊べます" : pr[0], 10, pr.Count == 0 ? new Color(0.6f, 1f, 0.7f) : new Color(1f, 0.75f, 0.6f));
                if (!block && GUI.Button(new Rect(r.x, r.y, r.width - 92, r.height), GUIContent.none, GUIStyle.none)) OpenEditor(i);
                if (Ui.Button(new Rect(r.xMax - 88, r.y + 6, 40, 28), "★", 13, new Color(0.45f, 0.35f, 0.15f), i != act && pr.Count == 0)) DeckStore.Active = i;
                if (Ui.Button(new Rect(r.xMax - 44, r.y + 6, 40, 28), "削除", 10, new Color(0.45f, 0.2f, 0.25f))) { edConfirmDel = true; edDelIndex = i; }
                if (Ui.Button(new Rect(r.xMax - 88, r.y + 38, 84, 26), "コピー", 10, new Color(0.25f, 0.25f, 0.4f))) { var c = d.Copy(); c.name += "（コピー）"; L.Add(c); DeckStore.Save(); }
            }
            GUI.EndScrollView();
            if (Ui.Button(new Rect(30, Ui.H - 60, Ui.W - 60, 48), "＋ 新しいデッキ", 16, new Color(0.75f, 0.2f, 0.3f))) OpenEditor(-1);
            Ui.Block = false;
            if (edConfirmDel)
            {
                Dialog(out var inner, "デッキを削除");
                Ui.Text(new Rect(inner.x, inner.y, inner.width, 60), $"「{L[edDelIndex].name}」を削除します。元に戻せません。", 13);
                if (Ui.Button(new Rect(inner.x, inner.yMax - 44, inner.width / 2 - 4, 40), "削除する", 14, new Color(0.6f, 0.2f, 0.25f)))
                { L.RemoveAt(edDelIndex); if (DeckStore.Active >= L.Count) DeckStore.Active = Mathf.Max(0, L.Count - 1); DeckStore.Save(); edConfirmDel = false; }
                if (Ui.Button(new Rect(inner.x + inner.width / 2 + 4, inner.yMax - 44, inner.width / 2 - 4, 40), "やめる", 14, new Color(0.3f, 0.3f, 0.45f))) edConfirmDel = false;
            }
        }

        void OpenEditor(int i)
        {
            edIndex = i; edDeck = i >= 0 ? DeckStore.Decks[i].Copy() : new DeckData { name = "デッキ" + (DeckStore.Decks.Count + 1) };
            edTab = "unit"; edCost = 0; edShowDeck = false; edZoom = null; edAuto = false; edScroll = Vector2.zero;
            Go("deckedit");
        }

        int CountName(string name) => edDeck.cards.Where(kv => CardDef.Of(kv.Key)?.name == name).Sum(kv => kv.Value) + edDeck.evo.Where(kv => CardDef.Of(kv.Key)?.name == name).Sum(kv => kv.Value);
        string CanAdd(CardDef d)
        {
            if (!d.Ready && d.type != "evolution") return "このカードはまだ使えません";
            if (CountName(d.name) >= Rule.CopyMax) return $"同じ名前のカードは{Rule.CopyMax}枚まで";
            if (d.type == "evolution") return edDeck.EvoSize >= Rule.EvoMax ? $"進化デッキは{Rule.EvoMax}枚まで" : null;
            return edDeck.Size >= Rule.Deck ? $"デッキは{Rule.Deck}枚まで" : null;
        }
        void Add(CardDef d)
        {
            var why = CanAdd(d); if (why != null) { edMsg = why; edMsgT = 2f; return; }
            var box = d.type == "evolution" ? edDeck.evo : edDeck.cards;
            box[d.id] = (box.TryGetValue(d.id, out var n) ? n : 0) + 1;
        }
        void Sub(CardDef d)
        {
            var box = d.type == "evolution" ? edDeck.evo : edDeck.cards;
            if (!box.TryGetValue(d.id, out var n) || n <= 0) return;
            if (n == 1) box.Remove(d.id); else box[d.id] = n - 1;
        }
        int InDeck(CardDef d) => (d.type == "evolution" ? edDeck.evo : edDeck.cards).TryGetValue(d.id, out var n) ? n : 0;

        // ---- 編集画面 ----
        void DeckEditGUI()
        {
            if (edDeck == null) { Go("decks"); return; }
            bool over = edZoom != null || edAuto; Ui.Block = over;
            float W = Ui.W;
            if (Ui.Button(new Rect(8, 8, 64, 30), "やめる", 12, new Color(0.3f, 0.3f, 0.45f))) { edDeck = null; Go("decks"); Ui.Block = false; return; }
            edDeck.name = GUI.TextField(new Rect(78, 8, W - 160, 30), edDeck.name, 20, NameStyle());
            if (Ui.Button(new Rect(W - 76, 8, 68, 30), "保存", 13, new Color(0.75f, 0.2f, 0.3f)))
            {
                if (edIndex >= 0) DeckStore.Decks[edIndex] = edDeck; else { DeckStore.Decks.Add(edDeck); if (DeckStore.Decks.Count == 1) DeckStore.Active = 0; }
                DeckStore.Save(); edDeck = null; Go("decks"); Ui.Block = false; return;
            }
            // 枚数とコストのグラフ
            var pr = edDeck.Problems();
            Ui.Box(new Rect(8, 44, W - 16, 66), Ui.Panel, Ui.Gold, 1);
            Ui.Text(new Rect(16, 46, 150, 22), $"デッキ {edDeck.Size}/{Rule.Deck}　進化 {edDeck.EvoSize}/{Rule.EvoMax}", 12, edDeck.Size == Rule.Deck ? new Color(0.6f, 1f, 0.7f) : Color.white, TextAnchor.MiddleLeft, false);
            Ui.Text(new Rect(16, 68, 160, 40), pr.Count == 0 ? "このデッキで遊べます" : pr[0], 9, pr.Count == 0 ? new Color(0.6f, 1f, 0.7f) : new Color(1f, 0.75f, 0.6f));
            var counts = new int[8];
            foreach (var kv in edDeck.cards) { var d = CardDef.Of(kv.Key); if (d != null) counts[Mathf.Clamp(d.cost, 1, 7)] += kv.Value; }
            int mx = Mathf.Max(1, counts.Max());
            for (int c = 1; c <= 7; c++)
            {
                float bx = W - 190 + (c - 1) * 25, bh = 40f * counts[c] / mx;
                Ui.Fill(new Rect(bx, 92 - bh, 18, bh), new Color(0.75f, 0.5f, 1f));
                Ui.Text(new Rect(bx - 3, 92, 24, 14), c == 7 ? "7+" : c.ToString(), 9, new Color(1, 1, 1, 0.7f), TextAnchor.MiddleCenter, false);
                if (counts[c] > 0) Ui.Text(new Rect(bx - 3, 78 - bh, 24, 14), counts[c].ToString(), 8, Color.white, TextAnchor.MiddleCenter, false);
            }
            // タブ
            float tw = (W - 16 - 3 * 4) / 4f;
            for (int i = 0; i < EdTabs.Length; i++)
                if (Ui.Button(new Rect(8 + i * (tw + 4), 116, tw, 30), EdTabs[i].label, 11, edTab == EdTabs[i].key ? new Color(0.6f, 0.3f, 0.5f) : new Color(0.22f, 0.16f, 0.32f))) { edTab = EdTabs[i].key; edScroll = Vector2.zero; }
            // コストの絞りこみ・中身の切りかえ
            float cw2 = (W - 16 - 96) / 8f;
            for (int c = 0; c <= 7; c++)
                if (Ui.Button(new Rect(8 + c * cw2, 150, cw2 - 3, 26), c == 0 ? "全" : c == 7 ? "7+" : c.ToString(), 11, edCost == c ? new Color(0.6f, 0.3f, 0.5f) : new Color(0.22f, 0.16f, 0.32f))) { edCost = c; edScroll = Vector2.zero; }
            if (Ui.Button(new Rect(W - 92, 150, 84, 26), edShowDeck ? "全カード" : "デッキの中身", 10, edShowDeck ? new Color(0.45f, 0.35f, 0.15f) : new Color(0.25f, 0.25f, 0.4f))) { edShowDeck = !edShowDeck; edScroll = Vector2.zero; }

            var list = CardDef.All.Values.Where(d => InTab(d, edTab) && (edCost == 0 || (edCost == 7 ? d.cost >= 7 : d.cost == edCost)) && (!edShowDeck || InDeck(d) > 0))
                .OrderBy(d => d.cost).ThenBy(d => d.id).ToList();
            float top = 182, cw = (W - 16 - 18 - 3 * 6) / 4f, chh = cw * 1.45f + 18;
            var area = new Rect(8, top, W - 16, Ui.H - top - 58);
            edScroll = GUI.BeginScrollView(area, edScroll, new Rect(0, 0, area.width - 18, Mathf.Max(area.height, Mathf.Ceil(list.Count / 4f) * (chh + 6))));
            for (int i = 0; i < list.Count; i++)
            {
                var d = list[i]; var r = new Rect((i % 4) * (cw + 6), (i / 4) * (chh + 6), cw, cw * 1.45f);
                int n = InDeck(d); bool usable = d.Ready || d.type == "evolution";
                DrawCard(r, d, null, 0, !usable, n > 0);
                if (n > 0) { Ui.Fill(new Rect(r.xMax - 24, r.yMax - 40, 24, 20), new Color(0.75f, 0.2f, 0.3f)); Ui.Text(new Rect(r.xMax - 24, r.yMax - 40, 24, 20), "×" + n, 11, Color.white, TextAnchor.MiddleCenter, false); }
                if (!over && GUI.Button(r, GUIContent.none, GUIStyle.none)) edZoom = d;
                var br = new Rect(r.x, r.yMax + 2, cw / 2 - 2, 16);
                if (Ui.Button(br, "−", 12, new Color(0.3f, 0.3f, 0.45f), n > 0)) Sub(d);
                if (Ui.Button(new Rect(r.x + cw / 2 + 2, r.yMax + 2, cw / 2 - 2, 16), "＋", 12, new Color(0.6f, 0.25f, 0.35f), CanAdd(d) == null)) Add(d);
            }
            if (list.Count == 0) Ui.Text(new Rect(0, 20, area.width - 18, 40), edShowDeck ? "このタブのカードはデッキに入っていません" : "カードがありません", 12, Color.white, TextAnchor.MiddleCenter);
            GUI.EndScrollView();
            // 下のボタン
            float by = Ui.H - 52;
            if (Ui.Button(new Rect(8, by, (W - 24) / 3, 44), "おまかせ", 14, new Color(0.45f, 0.35f, 0.15f))) edAuto = true;
            if (Ui.Button(new Rect(12 + (W - 24) / 3, by, (W - 24) / 3, 44), "40枚に埋める", 12, new Color(0.25f, 0.25f, 0.4f), edDeck.Size < Rule.Deck)) FillDeck();
            if (Ui.Button(new Rect(16 + 2 * (W - 24) / 3, by, (W - 24) / 3, 44), "全部はずす", 12, new Color(0.45f, 0.2f, 0.25f), edDeck.Size + edDeck.EvoSize > 0)) { edDeck.cards.Clear(); edDeck.evo.Clear(); }
            if (edMsgT > 0) { edMsgT -= Time.deltaTime; Ui.Fill(new Rect(30, by - 34, W - 60, 28), new Color(0, 0, 0, 0.8f)); Ui.Text(new Rect(30, by - 34, W - 60, 28), edMsg, 12, new Color(1f, 0.85f, 0.6f), TextAnchor.MiddleCenter, false); }
            Ui.Block = false;
            if (edZoom != null) EdZoomGUI();
            else if (edAuto) EdAutoGUI();
        }

        GUIStyle nameStyle;
        GUIStyle NameStyle()
        {
            if (nameStyle != null) return nameStyle;
            nameStyle = new GUIStyle(GUI.skin.textField) { fontSize = 14, alignment = TextAnchor.MiddleLeft };
            if (Ui.Font != null) nameStyle.font = Ui.Font;
            return nameStyle;
        }

        /// <summary>足りない分を、デッキのカードに合いそうなカードで埋める</summary>
        void FillDeck()
        {
            var have = edDeck.List(); var theme = "control";
            if (have.Count(id => CardDef.Of(id).Fairy) >= 6) theme = "support";
            var pool = Decks.Build(theme);
            foreach (var id in have.Select(CardDef.Of).Where(d => d.Fairy || d.Cafe || d.Clock || d.Oni).Select(d => d.Fairy ? "童話" : d.Cafe ? "カフェ" : d.Clock ? "時計塔" : "鬼").Distinct()
                     .SelectMany(w => CardDef.All.Values.Where(d => d.Ready && d.type != "evolution" && d.name.Contains(w)).OrderBy(_ => Random.value).Select(d => d.id)).Concat(pool))
            {
                if (edDeck.Size >= Rule.Deck) break;
                var d = CardDef.Of(id); while (CanAdd(d) == null && InDeck(d) < 2 && edDeck.Size < Rule.Deck) Add(d);
            }
            foreach (var d in CardDef.All.Values.Where(d => d.Ready && d.type != "evolution").OrderBy(d => d.cost)) { if (edDeck.Size >= Rule.Deck) break; while (CanAdd(d) == null && edDeck.Size < Rule.Deck) Add(d); }
            AutoEvo();
            edMsg = "40枚に埋めました"; edMsgT = 2f;
        }
        /// <summary>入れたカードに合う進化カードを進化デッキに入れる</summary>
        void AutoEvo()
        {
            edDeck.evo.Clear();
            foreach (var id in Decks.EvoFor(edDeck.List())) { var d = CardDef.Of(id); if (CanAdd(d) == null) Add(d); }
        }

        void EdZoomGUI()
        {
            var d = edZoom;
            Ui.Fill(new Rect(0, 0, Ui.W, Ui.H), new Color(0, 0, 0, 0.75f));
            float w = Ui.W * 0.55f, h = w * 1.45f;
            DrawCard(new Rect((Ui.W - w) / 2, 30, w, h), d);
            var tr = new Rect(20, 40 + h, Ui.W - 40, Ui.H - h - 160);
            Ui.Box(tr, new Color(0.13f, 0.08f, 0.22f, 0.97f), Ui.Gold, 1.5f);
            var jobNm = d.job == "attacker" ? "アタッカー" : d.job == "defender" ? "ディフェンダー（守護）" : d.job == "supporter" ? "サポーター" : d.job == "sorcerer" ? "ソーサラー" : "";
            Ui.Text(new Rect(tr.x + 10, tr.y + 8, tr.width - 20, tr.height - 16), $"<b>{d.name}</b>　{d.rarity}・コスト{d.cost}{(d.IsChar ? $"\nATK {d.atk}／HP {d.hp}　{jobNm}" : d.type == "equip" ? $"\n装備：ATK+{d.eqAtk}／HP+{d.eqHp}" : "")}\n\n{d.text}", 12);
            int n = InDeck(d);
            Ui.Text(new Rect(20, Ui.H - 112, Ui.W - 40, 20), $"デッキに{n}枚" + (CanAdd(d) is string w2 && n < 3 ? $"（{w2}）" : ""), 12, Ui.Gold2, TextAnchor.MiddleCenter, false);
            if (Ui.Button(new Rect(30, Ui.H - 88, (Ui.W - 70) / 2, 40), "− 1枚へらす", 13, new Color(0.3f, 0.3f, 0.45f), n > 0)) Sub(d);
            if (Ui.Button(new Rect(40 + (Ui.W - 70) / 2, Ui.H - 88, (Ui.W - 70) / 2, 40), "＋ 1枚入れる", 13, new Color(0.6f, 0.25f, 0.35f), CanAdd(d) == null)) Add(d);
            if (Ui.Button(new Rect(30, Ui.H - 44, Ui.W - 60, 36), "閉じる", 13, new Color(0.3f, 0.3f, 0.45f))) edZoom = null;
        }

        static readonly (string theme, string label)[] AutoThemes =
        {
            ("control", "総合コントロール"), ("aggro", "高火力速攻"), ("rush", "連続攻撃"), ("equip", "装備強化"),
            ("heal", "守り重視"), ("support", "サポート連鎖"), ("magic", "魔法コントロール"),
        };
        static readonly string[] AutoWords = { "カフェ", "童話", "時計塔", "鬼" };
        void EdAutoGUI()
        {
            Dialog(out var inner, "おまかせ編成");
            Ui.Text(new Rect(inner.x, inner.y, inner.width, 34), "いまのデッキの中身は入れ替わります（保存するまでは「やめる」で元に戻せます）。", 10, new Color(1, 1, 1, 0.8f));
            float y = inner.y + 36, bw = (inner.width - 8) / 2;
            for (int i = 0; i < AutoThemes.Length; i++)
                if (Ui.Button(new Rect(inner.x + (i % 2) * (bw + 8), y + (i / 2) * 40, bw, 34), AutoThemes[i].label, 12, new Color(0.35f, 0.25f, 0.5f)))
                { var l = Decks.Build(AutoThemes[i].theme); SetDeck(l, AutoThemes[i].label); }
            y += 4 * 40 + 6;
            Ui.Text(new Rect(inner.x, y, inner.width, 18), "名前で集める", 11, Ui.Gold2, TextAnchor.MiddleLeft, false);
            y += 20;
            float ww = (inner.width - 3 * 6) / 4;
            for (int i = 0; i < AutoWords.Length; i++)
                if (Ui.Button(new Rect(inner.x + i * (ww + 6), y, ww, 34), AutoWords[i], 12, new Color(0.45f, 0.3f, 0.2f))) BuildByWord(AutoWords[i]);
            if (Ui.Button(new Rect(inner.x, inner.yMax - 40, inner.width, 36), "やめる", 13, new Color(0.3f, 0.3f, 0.45f))) edAuto = false;
        }
        void SetDeck(List<string> l, string label)
        {
            edDeck.cards.Clear(); edDeck.evo.Clear();
            foreach (var id in l) { var d = CardDef.Of(id); if (CanAdd(d) == null) Add(d); }
            AutoEvo(); edAuto = false; edMsg = $"「{label}」で組みました"; edMsgT = 2f;
        }
        /// <summary>名前に言葉が入っているカードを中心に40枚（足りなければ他で埋める）</summary>
        void BuildByWord(string w)
        {
            edDeck.cards.Clear(); edDeck.evo.Clear();
            var pool = CardDef.All.Values.Where(d => d.Ready && d.type != "evolution" && d.name.Contains(w)).OrderBy(d => d.cost).ToList();
            for (int round = 0; round < Rule.CopyMax; round++)
                foreach (var d in pool) { if (edDeck.Size >= Rule.Deck) break; if (CanAdd(d) == null) Add(d); }
            if (edDeck.Size < Rule.Deck) foreach (var id in Decks.Build("control")) { if (edDeck.Size >= Rule.Deck) break; var d = CardDef.Of(id); if (CanAdd(d) == null) Add(d); }
            AutoEvo(); edAuto = false; edMsg = $"「{w}」のデッキを組みました"; edMsgT = 2f;
        }
    }
}

// オプションとヘルプの画面（ブラウザ版の optionsHTML / helpHTML）
using UnityEngine;

namespace Sereness
{

    public partial class App
    {
        /// <summary>BGM の音量（オプションの「鳴らす」「音量」を反映）</summary>
        void ApplyVolume()
        {
            if (bgm == null) return;
            bgm.volume = Options.Bgm ? Options.Vol : 0f;
        }

        bool OptSeg(Rect r, string[] labels, int cur, out int pick)
        {
            pick = cur; float w = (r.width - (labels.Length - 1) * 4) / labels.Length;
            for (int i = 0; i < labels.Length; i++)
                if (Ui.Button(new Rect(r.x + i * (w + 4), r.y, w, r.height), (i == cur ? "● " : "") + labels[i], 12, i == cur ? new Color(0.55f, 0.3f, 0.75f) : new Color(0.18f, 0.14f, 0.28f))) pick = i;
            return pick != cur;
        }

        string optPop, optMsg = "";

        void OptionsGUI()
        {
            float W = Ui.W, H = Ui.H;
            if (Save.Wiped)
            {
                Ui.Fill(new Rect(0, 0, W, H), new Color(0.05f, 0.03f, 0.1f));
                Ui.Text(new Rect(0, H / 2 - 60, W, 120), "セーブデータを全部消しました。\n\nゲームを一度終了して、起動しなおしてください。\n（Unity では ▶ を止めて、もう一度 ▶ を押す）", 16, Color.white, TextAnchor.MiddleCenter);
                return;
            }
            Ui.Block = optPop != null;
            Ui.Fill(new Rect(0, 0, W, H), new Color(0.08f, 0.05f, 0.14f));
            TopBar("オプション", "title");
            var p = new Rect(Mathf.Max(12, W / 2 - 360), 56, Mathf.Min(720, W - 24), H - 64);
            Ui.Box(p, Ui.Panel, Ui.Gold, 1);
            float x = p.x + 16, lw = 290, sx = x + lw, sw = p.xMax - 16 - sx, y = p.y + 10, rh = 35;
            void Row(string label) { Ui.Text(new Rect(x, y, lw - 8, 30), label, 13, Color.white, TextAnchor.MiddleLeft, false); }
            int k;
            Row("CPUの行動スピード（はじめの速さ）");
            if (OptSeg(new Rect(sx, y, sw, 30), new[] { "ふつう", "はやい", "とてもはやい" }, Options.Speed - 1, out k)) Options.Speed = k + 1; y += rh;
            Row("BGM");
            if (OptSeg(new Rect(sx, y, sw, 30), new[] { "鳴らす", "鳴らさない" }, Options.Bgm ? 0 : 1, out k)) { Options.Bgm = k == 0; ApplyVolume(); } y += rh;
            Row("効果音（ボタン・ドロー・効果発動・UR）");
            if (OptSeg(new Rect(sx, y, sw, 30), new[] { "鳴らす", "鳴らさない" }, Options.Sound ? 0 : 1, out k)) Options.Sound = k == 0; y += rh;
            Row("音量");
            if (OptSeg(new Rect(sx, y, sw, 30), new[] { "小", "ふつう", "大" }, Options.VolK, out k)) { Options.VolK = k; ApplyVolume(); } y += rh;
            Row("効果発動・ドローの演出");
            if (OptSeg(new Rect(sx, y, sw, 30), new[] { "表示する", "表示しない" }, Options.Anim ? 0 : 1, out k)) Options.Anim = k == 0; y += rh;
            Row("対戦中のキャラのセリフ");
            if (OptSeg(new Rect(sx, y, sw, 30), new[] { "表示する", "表示しない" }, Options.Lines ? 0 : 1, out k)) Options.Lines = k == 0; y += rh;
            Row("ストーリーの会話（エンディングは必ず）");
            if (OptSeg(new Rect(sx, y, sw, 30), new[] { "表示する", "表示しない" }, Options.StoryTalk ? 0 : 1, out k)) Options.StoryTalk = k == 0; y += rh;
            Row("対戦画面のデザイン");
            if (Ui.Button(new Rect(sx, y, sw, 30), $"デザイン変更（いま：{Theme.Cur.name}）", 13, new Color(0.45f, 0.25f, 0.6f))) { ThemeStart("options"); return; } y += rh;
            Row("あなたのアイコン・名前");
            if (Ui.Button(new Rect(sx, y, sw, 30), "プロフィール・レベル報酬ロードを開く", 13, new Color(0.3f, 0.3f, 0.5f))) { ProfileStart(); return; } y += rh;
            Row("パック収録の編集");
            if (Ui.Button(new Rect(sx, y, sw, 30), "どのカードをどのパックに入れるか", 13, new Color(0.3f, 0.3f, 0.5f))) { Go("packedit"); return; } y += rh;
            Row("ストーリーの記録");
            if (Ui.Button(new Rect(sx, y, sw, 30), "ギャラリー（キャラクター・実績）を開く", 13, new Color(0.45f, 0.25f, 0.6f))) { GalleryStart("options"); return; } y += rh;
            Row("データ");
            float hw2 = (sw - 6) / 2;
            if (Ui.Button(new Rect(sx, y, hw2, 30), "デバッグ（テスト用）", 12, new Color(0.3f, 0.3f, 0.45f))) { optPop = "debug"; optMsg = ""; }
            if (Ui.Button(new Rect(sx + hw2 + 6, y, hw2, 30), "セーブデータを全部消す", 12, new Color(0.6f, 0.2f, 0.25f))) optPop = "wipe";
            y += rh;
            Ui.Block = false;
            if (optPop == "debug") DebugPopGUI();
            else if (optPop == "wipe")
            {
                Dialog(out var inner, "セーブデータを全部消す");
                Ui.Text(new Rect(inner.x, inner.y, inner.width, 120), "カード・デッキ・コイン・ジェム・レベル・ストーリー・タワー・RPG・カードでポン！・設定など、この端末のデータを全部消して、はじめからにします。\n\n消したデータはもとに戻せません。", 13);
                if (Ui.Button(new Rect(inner.x, inner.yMax - 92, inner.width, 42), "全部消す", 14, new Color(0.75f, 0.2f, 0.25f)))
                { Save.Wiped = true; optPop = null; PlayerPrefs.DeleteAll(); PlayerPrefs.Save(); }
                if (Ui.Button(new Rect(inner.x, inner.yMax - 44, inner.width, 40), "やめる", 13, new Color(0.3f, 0.3f, 0.45f))) optPop = null;
            }
            Ui.Text(new Rect(x, p.yMax - 26, p.width - 32, 20), "データはこの端末に保存されます。　BGM（タイトル・バトル）：MusMus　https://musmus.main.jp", 10, new Color(1, 1, 1, 0.65f), TextAnchor.MiddleLeft, false);
        }

        // ---- デバッグ（テスト用：ブラウザ版のデバッグと同じ） ----
        void DebugPopGUI()
        {
            Dialog(out var inner, "デバッグ（テスト用）");
            var items = new (string label, System.Func<string> act)[]
            {
                ("コイン +10,000", () => { Party.Coins += 10000; return "コインを10,000増やしました"; }),
                ("ジェム +1,000", () => { Profile.AddGems(1000, "デバッグ"); return "ジェムを1,000増やしました"; }),
                ("EXP +1,000", () => { Profile.GainExp(1000); return "EXPを1,000増やしました"; }),
                ("全カードを3枚ずつ", () => { int n = Collection.AddAll(3); return $"全{n}種類のカードを3枚ずつ追加しました"; }),
                ("未開封パック +10", () => { for (int i = 0; i < 10; i++) Collection.Ticket(); return "未開封パックを10個追加しました（ショップで開けられます）"; }),
                ("大会キャラを全員解放", () => { TnUnlock.UnlockAll(); return "トーナメントの全キャラクターを解放しました"; }),
                ("タワー +10階", () => { Tower.Hi = Mathf.Min(Tower.Top, Tower.Hi + 10); return $"タワーの最高到達を{Tower.Hi}階にしました"; }),
                ("大会をリセット", () => { st = null; return "大会をリセットしました（キャラクター選択から始まります）"; }),
                ("ポンのカードを全部", () => { Pon.Load(); foreach (var c in Pon.Cards) Pon.Owned[c.id] = Pon.Have(c.id) + 3; Pon.Store(); return "カードでポン！のカードを3枚ずつ追加しました"; }),
            };
            int cols = 3; float bw = (inner.width - 8 * (cols - 1)) / cols;
            for (int i = 0; i < items.Length; i++)
                if (Ui.Button(new Rect(inner.x + (i % cols) * (bw + 8), inner.y + (i / cols) * 46, bw, 40), items[i].label, 12, new Color(0.3f, 0.3f, 0.5f))) optMsg = items[i].act();
            float my = inner.y + Mathf.Ceil(items.Length / (float)cols) * 46 + 6;
            Ui.Text(new Rect(inner.x, my, inner.width, 40), optMsg, 13, Ui.Gold2, TextAnchor.UpperCenter);
            if (Ui.Button(new Rect(inner.x, inner.yMax - 42, inner.width, 38), "閉じる", 13, new Color(0.3f, 0.3f, 0.4f))) optPop = null;
        }

        static readonly (string h, string[] items)[] HelpText =
        {
            ("遊び方", new[]
            {
                "<b>コスト</b>：1ターンに1枚（後攻の最初のターンだけ2枚）、手札のカードをコストゾーンに置ける（最大10枚）。1枚＝1コスト。使ったコストは次の自分のターンに回復。専用コストカードはコストゾーンにだけ置け、置いている間は特殊効果が働く。",
                "<b>ドロー</b>：ターン開始時に1枚（先攻の最初のターンだけ2枚）。山札が足りなければ敗北。",
                "<b>キャラクター</b>：コストがあれば何体でも召喚できる（最大5体）。召喚したターンに攻撃できるのはアタッカーだけ。先攻の最初のターンは誰も攻撃できない。",
                "<b>戦闘</b>：「バトルへ」を押してから、光っている味方を押して攻撃先を選ぶ。守護がいれば守護から。キャラ同士は同時にダメージを与え合い、ダメージは残る。",
                "<b>システム</b>：システムカードと継続魔法は合計4枚まで。満杯なら1枚を墓地へ送って入れ替え。",
                "<b>装備</b>：1体につき2枚まで。キャラが破壊されたり手札に戻ったりすると、装備は墓地へ。",
                "<b>手札上限</b>：7枚。ターン終了時に超えていたら、選んで墓地へ送る。",
                "<b>マリガン</b>：対戦の最初に、引き直したいカードを選んで山札に戻し、同じ枚数を引き直せる（1回だけ）。",
                "<b>勝ち負け</b>：相手のマスターHPを0にすると勝ち。お互い同時に0になったら引き分け。",
            }),
            ("画面の見かた", new[]
            {
                "<b>手札</b>：押すと大きく表示され、「使う」「コストゾーンに置く」を選べる。",
                "<b>バトルへ／ターン終了</b>：メインフェイズでは両方のボタンが出る。攻撃しないなら、そのまま「ターン終了」。",
                "<b>攻撃</b>：バトルフェイズで光っている味方を押し、攻撃先を選ぶ。",
                "<b>盤面を見る</b>：対戦が終わったあと、最後の場のようすを確かめられる。",
            }),
            ("モード", new[]
            {
                "<b>対戦を始める</b>：デッキと先攻・後攻を選んで CPU と対戦。勝ち150・負け50コイン。",
                "<b>ストーリー</b>：32人のトーナメントで5連勝して優勝をめざす。勝つと新しいキャラクターが解放される。",
                "<b>フリーマッチ</b>：自分と相手のキャラ・むずかしさ・デッキを自由に選んで対戦。",
                "<b>カードタワー</b>：100階のタワーを1階ずつ登る。5階ごとにボス（特別な能力つき）。チャレンジを達成するとジェム。",
                "<b>パックショップ</b>：コインでカードパックを買う。ジェムで UR確定パックも買える。",
                "<b>レベル</b>：対戦すると経験値がたまり、レベルが上がるとレベル報酬ロードで報酬を受け取れる。",
            }),
        };
        Vector2 helpScroll;

        void HelpGUI()
        {
            float W = Ui.W, H = Ui.H;
            Ui.Fill(new Rect(0, 0, W, H), new Color(0.08f, 0.05f, 0.14f));
            TopBar("ヘルプ", "title");
            var p = new Rect(Mathf.Max(12, W / 2 - 420), 56, Mathf.Min(840, W - 24), H - 64);
            Ui.Box(p, Ui.Panel, Ui.Gold, 1);
            float iw = p.width - 40;
            // 高さを先に数える
            var st = new GUIStyle(GUI.skin.label) { fontSize = 13, wordWrap = true, richText = true };
            float total = 0;
            foreach (var s in HelpText) { total += 34; foreach (var it in s.items) total += st.CalcHeight(new GUIContent("・" + it), iw - 12) + 6; total += 10; }
            helpScroll = Ui.Scroll(new Rect(p.x + 8, p.y + 8, p.width - 16, p.height - 16), helpScroll, new Rect(0, 0, p.width - 34, total));
            float y = 0;
            foreach (var s in HelpText)
            {
                Ui.Text(new Rect(8, y, iw, 30), s.h, 17, Ui.Gold2, TextAnchor.MiddleLeft); y += 34;
                foreach (var it in s.items) { float h = st.CalcHeight(new GUIContent("・" + it), iw - 12) + 6; Ui.Text(new Rect(16, y, iw - 12, h), "・" + it, 13, Color.white); y += h; }
                y += 10;
            }
            GUI.EndScrollView();
        }
    }
}

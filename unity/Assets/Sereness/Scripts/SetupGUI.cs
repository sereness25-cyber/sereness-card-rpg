// 「対戦を始める」（ブラウザ版の setup 画面）：使うデッキと先攻・後攻を選んで、CPU と1回対戦する
// 相手のデッキは毎回ランダムなテーマ。勝つと150コイン、負け・引き分けでも50コイン。
using System.Linq;
using Sereness.Tcg;
using UnityEngine;

namespace Sereness
{
    public partial class App
    {
        static readonly string[] SuThemes = { "control", "aggro", "rush", "equip", "heal", "support", "magic" };
        static readonly (string k, string l)[] SuOrders = { ("rand", "ランダム"), ("first", "先攻"), ("second", "後攻") };
        string suOrder = "rand", suTheme; int suResult, suGot, suExp;

        void SetupStart() { DeckStore.Load(); scroll = Vector2.zero; Go("setup"); }

        void SetupGUI()
        {
            float W = Ui.W, H = Ui.H;
            Ui.Fill(new Rect(0, 0, W, H), new Color(0.13f, 0.07f, 0.2f));
            if (Ui.Button(new Rect(8, 8, 80, 30), "◀ 戻る", 12, new Color(0.22f, 0.12f, 0.32f))) { Go("title"); return; }
            Ui.Text(new Rect(W / 2 - 150, 4, 300, 38), "対戦", 24, Ui.Gold2, TextAnchor.MiddleCenter, false);
            CoinChip(new Rect(W - 148, 8, 140, 30));
            var L = DeckStore.Decks;
            var act = DeckStore.Active >= 0 && DeckStore.Active < L.Count ? L[DeckStore.Active] : null;
            if (act != null && act.Problems().Count > 0) act = null;
            var sel = act ?? L.FirstOrDefault(d => d.Problems().Count == 0);

            // 左：使うデッキ
            var lp = new Rect(16, 54, W * 0.56f, H - 70);
            Ui.Box(lp, new Color(0.09f, 0.05f, 0.14f), new Color(Ui.Gold.r, Ui.Gold.g, Ui.Gold.b, 0.5f), 1);
            Ui.Text(new Rect(lp.x + 12, lp.y + 6, lp.width, 24), "使うデッキ", 15, Ui.Gold2, TextAnchor.MiddleLeft, false);
            if (L.Count == 0)
            {
                Ui.Text(new Rect(lp.x + 16, lp.y + 50, lp.width - 32, 60), "保存したデッキがまだありません。パックを開けてカードを集め、デッキ編集で40枚のデッキを作ってください。", 13, Color.white);
                if (Ui.Button(new Rect(lp.x + 16, lp.y + 120, 180, 42), "デッキ編集へ", 14)) { DecksStart(); return; }
                if (Ui.Button(new Rect(lp.x + 206, lp.y + 120, 200, 42), $"未開封パック（{Collection.Unopened.Count}）", 13, new Color(0.45f, 0.35f, 0.15f), Collection.Unopened.Count > 0)) { ShopStart(); return; }
            }
            else
            {
                float cw = (lp.width - 36) / 2, rh = 58;
                var area = new Rect(lp.x + 8, lp.y + 36, lp.width - 16, lp.height - 92);
                scroll = GUI.BeginScrollView(area, scroll, new Rect(0, 0, area.width - 18, Mathf.Ceil(L.Count / 2f) * (rh + 8)));
                for (int i = 0; i < L.Count; i++)
                {
                    var d = L[i]; var pr = d.Problems(); bool on = d == sel;
                    var r = new Rect((i % 2) * (cw + 8), (i / 2) * (rh + 8), cw, rh);
                    Ui.Box(r, on ? new Color(0.45f, 0.28f, 0.1f) : new Color(0.18f, 0.1f, 0.28f), on ? new Color(1f, 0.85f, 0.4f) : new Color(1, 1, 1, 0.2f), on ? 2 : 1);
                    Ui.Text(new Rect(r.x + 10, r.y + 4, r.width - 20, 22), d.name, 14, pr.Count == 0 ? Color.white : new Color(1, 1, 1, 0.5f), TextAnchor.MiddleLeft, false);
                    Ui.Text(new Rect(r.x + 10, r.y + 28, r.width - 20, 24), pr.Count == 0 ? $"{d.Size}枚" + (d.EvoSize > 0 ? $"・進化{d.EvoSize}枚" : "") : pr[0], 10, pr.Count == 0 ? Ui.Gold2 : new Color(1f, 0.7f, 0.6f), TextAnchor.MiddleLeft, false);
                    if (pr.Count == 0 && GUI.Button(r, GUIContent.none, GUIStyle.none)) { DeckStore.Active = i; DeckStore.Save(); }
                }
                GUI.EndScrollView();
                if (sel == null) Ui.Text(new Rect(lp.x + 12, lp.yMax - 84, lp.width - 24, 24), "40枚そろったデッキだけ対戦に使えます。", 11, new Color(1f, 0.75f, 0.6f), TextAnchor.MiddleLeft, false);
                if (Ui.Button(new Rect(lp.x + 12, lp.yMax - 52, 200, 42), "デッキ編集へ", 13, new Color(0.3f, 0.3f, 0.45f))) { DecksStart(); return; }
            }

            // 右：先攻・後攻と開始
            float rx = lp.xMax + 16, rw = W - rx - 16, y = 64;
            Ui.Text(new Rect(rx, y, rw, 24), "先攻・後攻", 15, Ui.Gold2, TextAnchor.MiddleLeft, false); y += 30;
            float ow = (rw - 12) / 3;
            for (int i = 0; i < 3; i++)
                if (Ui.Button(new Rect(rx + i * (ow + 6), y, ow, 44), SuOrders[i].l, 14, suOrder == SuOrders[i].k ? new Color(0.8f, 0.62f, 0.25f) : new Color(0.2f, 0.11f, 0.3f))) suOrder = SuOrders[i].k;
            y += 56;
            Ui.Text(new Rect(rx, y, rw, 60), "先攻：最初のターンは2枚ドロー。ただしキャラは攻撃できません。\n後攻：最初のターンは、コストを2枚まで置けます。", 11, new Color(1, 1, 1, 0.75f)); y += 70;
            Ui.Text(new Rect(rx, y, rw, 24), $"報酬：勝利 {FcWinCoin}コイン ／ 敗北 {FcLoseCoin}コイン", 13, Ui.Gold2, TextAnchor.MiddleLeft, false);
            if (Ui.Button(new Rect(rx, H - 86, rw, 64), "対戦開始", 22, new Color(0.75f, 0.2f, 0.3f), sel != null)) SetupFight(true);
        }

        void SetupFight(bool newTheme)
        {
            var L = DeckStore.Decks;
            var d = DeckStore.Active >= 0 && DeckStore.Active < L.Count && L[DeckStore.Active].Problems().Count == 0 ? L[DeckStore.Active] : L.FirstOrDefault(x => x.Problems().Count == 0);
            if (d == null) { DecksStart(); return; }
            DeckStore.Active = L.IndexOf(d); DeckStore.Save();
            if (newTheme || suTheme == null) suTheme = SuThemes[Random.Range(0, SuThemes.Length)];
            Game.MyEvo = d.EvoList();
            Cpu.SkipPlay = Cpu.SkipAtk = 0;
            int first = suOrder == "first" ? 0 : suOrder == "second" ? 1 : -1;
            StartTcg($"CPU対戦\n相手：{Decks.ThemeName(suTheme)}", "あなた", d.List(), "CPU", Decks.Build(suTheme), w =>
            {
                suResult = w; suGot = w == 0 ? FcWinCoin : FcLoseCoin; Party.Coins += suGot; suExp = Profile.BattleExp("cpu", w);
                PlayBgm("select"); Go("setupover");
            }, first);
        }

        void SetupOverGUI()
        {
            float W = Ui.W, H = Ui.H;
            Ui.Fill(new Rect(0, 0, W, H), new Color(0.08f, 0.04f, 0.14f));
            Ui.Text(new Rect(0, H * 0.18f, W, 70), suResult == 0 ? "勝利！" : suResult == 1 ? "敗北…" : "引き分け", 52, suResult == 0 ? Ui.Gold2 : Color.white, TextAnchor.MiddleCenter);
            Ui.Text(new Rect(0, H * 0.18f + 76, W, 26), $"相手：{Decks.ThemeName(suTheme)}", 14, Color.white, TextAnchor.MiddleCenter, false);
            Ui.Text(new Rect(0, H * 0.18f + 108, W, 28), $"+{suGot} コイン獲得！（所持 {Party.Coins} コイン）　⭐ +{suExp} EXP（Lv.{Profile.Lv}）", 16, Ui.Gold2, TextAnchor.MiddleCenter, false);
            float bw = 240, bx = W / 2 - (bw * 3 + 20) / 2, by = H - 90;
            if (Ui.Button(new Rect(bx, by, bw, 52), "もう一度（同じ相手）", 14, new Color(0.62f, 0.32f, 0.85f))) { SetupFight(false); return; }
            if (Ui.Button(new Rect(bx + bw + 10, by, bw, 52), "対戦設定へ", 14, new Color(0.3f, 0.3f, 0.45f))) { Go("setup"); return; }
            if (Ui.Button(new Rect(bx + (bw + 10) * 2, by, bw, 52), "メニューへ", 14, new Color(0.3f, 0.3f, 0.45f))) { PlayBgm("title"); Go("title"); }
        }
    }
}

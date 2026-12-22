// フリーマッチ（コンピュータ対戦）：ブラウザ版と同じ作り
// 左：1P（あなた）と CPU（相手）の札。押した側のキャラを右の一覧から選ぶ（相手は「おまかせ」もできる）。
// 下：むずかしさ（EASY〜VERY HARD）・使うデッキ・対戦開始。勝ち負けは戦績として残る。
using System.Linq;
using Sereness.Tcg;
using UnityEngine;

namespace Sereness
{
    public partial class App
    {
        // むずかしさ：名前・説明・相手のデッキの強さ・手かげん（出さない／攻撃しない確率）
        static readonly (string k, string name, string jp, double rare, float skipPlay, float skipAtk)[] FcDiffs =
        {
            ("easy", "EASY", "初心者向け", 0, 0.25f, 0.35f),
            ("normal", "NORMAL", "標準", 0.3, 0.05f, 0.08f),
            ("hard", "HARD", "上級者向け", 1.5, 0, 0),
            ("vhard", "VERY HARD", "最高難易度", 3, 0, 0),
        };
        const int FcWinCoin = 150, FcLoseCoin = 50;

        string fcMe = "eri", fcOp = "rand"; int fcDiff = 1, fcSide = 0, fcDeckI = -1;
        string fcOpNow, fcLockMsg; bool fcWon, fcDraw; int fcGot, fcExp; float fcLockT;

        static int FcWin { get => PlayerPrefs.GetInt("sereness.fcWin", 0); set { PlayerPrefs.SetInt("sereness.fcWin", value); PlayerPrefs.Save(); } }
        static int FcLose { get => PlayerPrefs.GetInt("sereness.fcLose", 0); set { PlayerPrefs.SetInt("sereness.fcLose", value); PlayerPrefs.Save(); } }

        void FreeStart()
        {
            DeckStore.Load();
            var last = PlayerPrefs.GetString("sereness.fcLast", "");   // 前回の選び方（自分|相手|むずかしさ）
            var p = last.Split('|');
            if (p.Length == 3) { if (Tn(p[0]) != null && TnUnlock.Has(p[0])) fcMe = p[0]; fcOp = p[1] == "rand" || (Tn(p[1]) != null && TnUnlock.Has(p[1])) ? p[1] : "rand"; int.TryParse(p[2], out fcDiff); fcDiff = Mathf.Clamp(fcDiff, 0, 3); }
            fcSide = 0; scroll = Vector2.zero;
            Go("fcsel");
        }

        // 遊べるデッキ（40枚そろっているもの）
        System.Collections.Generic.List<DeckData> FcDecks() => DeckStore.Playable;
        DeckData FcDeck()
        {
            var L = FcDecks(); if (L.Count == 0) return null;
            if (fcDeckI < 0 || fcDeckI >= L.Count)
            {
                var act = DeckStore.Active >= 0 && DeckStore.Active < DeckStore.Decks.Count ? DeckStore.Decks[DeckStore.Active] : null;
                fcDeckI = Mathf.Max(0, L.IndexOf(act));
            }
            return L[fcDeckI];
        }

        // ---- キャラ選択 ----
        void FreeSelGUI()
        {
            float W = Ui.W, H = Ui.H;
            { var o0 = GUI.color; GUI.color = new Color(0.4f, 0.36f, 0.5f); Ui.Cover(new Rect(0, 0, W, H), Img.Get("st/arena")); GUI.color = o0; }
            if (Ui.Button(new Rect(8, 8, 80, 30), "◀ 戻る", 12, new Color(0.22f, 0.12f, 0.32f))) { Go("title"); return; }
            Ui.Text(new Rect(100, 2, 300, 16), "Free Match", 11, Ui.Gold2, TextAnchor.MiddleLeft, false);
            Ui.Text(new Rect(100, 14, 400, 30), "VS COMPUTER", 26, Ui.Gold2, TextAnchor.MiddleLeft, false);
            var rec = new Rect(W - 160, 8, 150, 30);
            Ui.Box(rec, new Color(0.1f, 0.06f, 0.18f, 0.9f), new Color(1, 1, 1, 0.3f), 1);
            Ui.Text(rec, $"戦績 <b>{FcWin}</b>勝 <b>{FcLose}</b>敗", 12, Color.white, TextAnchor.MiddleCenter, false);

            // 左：1P と CPU の札
            float lw = Mathf.Min(470, W * 0.48f), top = 50, sh = H - top - 120;
            float sw = (lw - 8 - 44) / 2;
            for (int i = 0; i < 2; i++)
            {
                var r = new Rect(8 + i * (sw + 44), top, sw, sh);
                bool on = fcSide == i; string id = i == 0 ? fcMe : fcOp;
                Ui.Box(r, i == 0 ? new Color(0.1f, 0.08f, 0.3f, 0.95f) : new Color(0.3f, 0.07f, 0.12f, 0.95f), on ? new Color(1f, 0.85f, 0.4f) : new Color(Ui.Gold.r, Ui.Gold.g, Ui.Gold.b, 0.4f), on ? 3 : 1);
                var tag = new Rect(r.center.x - 50, r.y + 6, 100, 18);
                Ui.Fill(tag, i == 0 ? new Color(0.2f, 0.4f, 0.85f) : new Color(0.8f, 0.2f, 0.3f));
                Ui.Text(tag, i == 0 ? "1P・あなた" : "CPU・相手", 10, Color.white, TextAnchor.MiddleCenter, false);
                var pr = new Rect(r.x + 6, r.y + 28, r.width - 12, r.height - 80);
                if (id == "rand") { Ui.Box(new Rect(pr.x + 14, pr.y + 10, pr.width - 28, pr.height - 20), new Color(0.12f, 0.1f, 0.3f), Ui.Gold2, 2); Ui.Text(pr, "？", 48, Ui.Gold2, TextAnchor.MiddleCenter, false); }
                else Portrait(pr, id, i == 0 ? "smile" : null);
                Ui.Text(new Rect(r.x, r.yMax - 50, r.width, 28), id == "rand" ? "おまかせ" : TnName(id), 18, Color.white, TextAnchor.MiddleCenter, false);
                Ui.Text(new Rect(r.x, r.yMax - 24, r.width, 18), id == "rand" ? "ランダムに選びます" : Decks.ThemeName(Decks.ThemeOf(TnAi(id))), 10, new Color(1, 1, 1, 0.75f), TextAnchor.MiddleCenter, false);
                if (GUI.Button(r, GUIContent.none, GUIStyle.none)) fcSide = i;
            }
            Ui.Text(new Rect(8 + sw, top + sh / 2 - 20, 44, 40), "VS", 22, Ui.Gold2, TextAnchor.MiddleCenter, false);

            // 右：キャラの一覧
            float gx = lw + 20, gw = W - gx - 10;
            Ui.Text(new Rect(gx, top - 2, gw, 20), fcSide == 1 ? "▼ 対戦相手（CPU）を選んでください" : "▼ あなたが使うキャラクターを選んでください", 12, Ui.Gold2, TextAnchor.MiddleLeft, false);
            var L = TnList;
            float gh = H - top - 20 - 120 - (fcSide == 1 ? 36 : 0);
            var area = new Rect(gx, top + 20, gw, gh);
            Ui.Box(area, new Color(0.06f, 0.04f, 0.12f, 0.85f), new Color(1, 1, 1, 0.2f), 1);
            int cols = 7; float gap = 5, cw = (area.width - 22 - (cols - 1) * gap) / cols;
            string cur = fcSide == 0 ? fcMe : fcOp;
            scroll = GUI.BeginScrollView(new Rect(area.x + 3, area.y + 3, area.width - 6, area.height - 6), scroll, new Rect(0, 0, area.width - 22, Mathf.Ceil(L.Count / (float)cols) * (cw + gap)));
            for (int i = 0; i < L.Count; i++)
            {
                var id = J.Str(J.L(L[i])[0]);
                var r = new Rect((i % cols) * (cw + gap), (i / cols) * (cw + gap), cw, cw);
                Ui.Box(r, new Color(0.1f, 0.08f, 0.22f), id == cur ? new Color(1f, 0.85f, 0.4f) : new Color(Ui.Gold.r, Ui.Gold.g, Ui.Gold.b, 0.4f), id == cur ? 2.5f : 1);
                bool has = TnUnlock.Has(id);
                if (has) Portrait(new Rect(r.x + 2, r.y + 2, r.width - 4, r.height - 4), id);
                else { Ui.Fill(new Rect(r.x + 2, r.y + 2, r.width - 4, r.height - 4), new Color(0.08f, 0.06f, 0.12f)); Ui.Text(r, "？", Mathf.RoundToInt(cw * 0.3f), new Color(1, 1, 1, 0.45f), TextAnchor.MiddleCenter, false); }
                if (id == fcMe) { Ui.Fill(new Rect(r.x, r.y, 22, 13), new Color(0.2f, 0.4f, 0.85f)); Ui.Text(new Rect(r.x, r.y, 22, 13), "1P", 9, Color.white, TextAnchor.MiddleCenter, false); }
                if (id == fcOp) { Ui.Fill(new Rect(r.xMax - 28, r.y, 28, 13), new Color(0.8f, 0.2f, 0.3f)); Ui.Text(new Rect(r.xMax - 28, r.y, 28, 13), "CPU", 9, Color.white, TextAnchor.MiddleCenter, false); }
                if (GUI.Button(r, GUIContent.none, GUIStyle.none))
                {
                    if (!has) { fcLockMsg = $"{TnUnlock.Text(id, TnName)}と使えるようになります"; fcLockT = 2.5f; }
                    else if (fcSide == 0) { fcMe = id; fcSide = 1; } else fcOp = id;   // 自分を選んだら、次は相手を選ぶ
                }
            }
            GUI.EndScrollView();
            if (fcLockT > 0) { fcLockT -= Time.deltaTime; Ui.Fill(new Rect(gx, area.yMax - 34, gw, 30), new Color(0, 0, 0, 0.85f)); Ui.Text(new Rect(gx, area.yMax - 34, gw, 30), "未解放：" + fcLockMsg, 11, Ui.Gold2, TextAnchor.MiddleCenter, false); }
            if (fcSide == 1 && Ui.Button(new Rect(gx, area.yMax + 6, 200, 30), "相手はおまかせ（ランダム）", 12, fcOp == "rand" ? new Color(0.55f, 0.35f, 0.1f) : new Color(0.22f, 0.12f, 0.32f))) fcOp = "rand";

            // 下：むずかしさ・デッキ・対戦開始
            float by = H - 112;
            float dw = (lw - 8 - 18) / 4;
            for (int i = 0; i < FcDiffs.Length; i++)
            {
                Color c = i == 0 ? new Color(0.2f, 0.55f, 0.35f) : i == 1 ? new Color(0.2f, 0.4f, 0.75f) : i == 2 ? new Color(0.75f, 0.45f, 0.1f) : new Color(0.7f, 0.12f, 0.2f);
                if (i != fcDiff) c = new Color(c.r * 0.45f, c.g * 0.45f, c.b * 0.45f);
                if (Ui.Button(new Rect(8 + i * (dw + 6), by, dw, 34), FcDiffs[i].name, 12, c)) fcDiff = i;
            }
            Ui.Text(new Rect(8, by + 36, lw, 18), $"{FcDiffs[fcDiff].jp}　勝つと {FcWinCoin} コイン・負けても {FcLoseCoin} コイン", 10, new Color(1, 1, 1, 0.75f), TextAnchor.MiddleLeft, false);
            var dk = FcDeck(); var decks = FcDecks();
            var dr = new Rect(gx, by, gw, 34);
            if (dk != null)
            {
                Ui.Box(dr, new Color(0.1f, 0.06f, 0.18f, 0.95f), new Color(1, 1, 1, 0.3f), 1);
                if (Ui.Button(new Rect(dr.x + 2, dr.y + 2, 34, 30), "‹", 18, new Color(0.22f, 0.12f, 0.32f), decks.Count > 1)) fcDeckI = (fcDeckI + decks.Count - 1) % decks.Count;
                Ui.Text(new Rect(dr.x + 40, dr.y, dr.width - 80, dr.height), $"使うデッキ：<b>{dk.name}</b>　<size=10>({fcDeckI + 1}/{decks.Count})</size>", 12, Color.white, TextAnchor.MiddleCenter, false);
                if (Ui.Button(new Rect(dr.xMax - 36, dr.y + 2, 34, 30), "›", 18, new Color(0.22f, 0.12f, 0.32f), decks.Count > 1)) fcDeckI = (fcDeckI + 1) % decks.Count;
            }
            else Ui.Text(dr, "40枚の使えるデッキがありません。デッキ編集で作ってください。", 11, new Color(1f, 0.75f, 0.6f), TextAnchor.MiddleCenter);
            float gy = H - 58;
            if (Ui.Button(new Rect(8, gy, 160, 50), "デッキ編集", 14, new Color(0.3f, 0.3f, 0.45f))) { DecksStart(); return; }
            if (Ui.Button(new Rect(W - 330, gy, 320, 50), "対戦開始", 20, new Color(0.75f, 0.2f, 0.3f), dk != null)) FreeFight();
        }

        void FreeFight()
        {
            var dk = FcDeck(); if (dk == null) return;
            var pool = TnList.Select(t => J.Str(J.L(t)[0])).Where(x => x != fcMe && TnUnlock.Has(x)).ToList();
            if (pool.Count == 0) pool.Add(fcMe);
            fcOpNow = fcOp == "rand" || Tn(fcOp) == null ? pool[Random.Range(0, pool.Count)] : fcOp;
            var D = FcDiffs[fcDiff];
            PlayerPrefs.SetString("sereness.fcLast", $"{fcMe}|{fcOp}|{fcDiff}"); PlayerPrefs.Save();
            DeckStore.Active = DeckStore.Decks.IndexOf(dk); DeckStore.Save();
            Game.MyEvo = dk.EvoList();
            var op = Decks.Build(Decks.ThemeOf(TnAi(fcOpNow)), D.rare);
            Cpu.SkipPlay = D.skipPlay; Cpu.SkipAtk = D.skipAtk;
            StartTcg($"フリーマッチ {D.name}\nVS {TnName(fcOpNow)}", TnName(fcMe), dk.List(), TnName(fcOpNow), op, w =>
            {
                Cpu.SkipPlay = Cpu.SkipAtk = 0;
                fcWon = w == 0; fcDraw = w < 0; fcGot = fcWon ? FcWinCoin : FcLoseCoin;
                Party.Coins += fcGot; fcExp = Profile.BattleExp("cpu", w);
                if (fcWon) FcWin++; else if (!fcDraw) FcLose++;   // 引き分けは戦績に数えない（ブラウザ版と同じ）
                PlayBgm("select"); Go("fcover");
            }, -1, fcDiff > 0);
        }

        // ---- 結果 ----
        void FreeOverGUI()
        {
            float W = Ui.W, H = Ui.H;
            Ui.Fill(new Rect(0, 0, W, H), new Color(0.08f, 0.04f, 0.14f));
            float ph = H - 40, pw = ph * 0.62f;
            Portrait(new Rect(W * 0.06f, 20, pw, ph), fcWon ? fcMe : fcOpNow, fcWon ? "laugh" : null);
            float x0 = W * 0.06f + pw + 40, w = W - x0 - 30;
            Ui.Text(new Rect(x0, 40, w, 20), $"フリーマッチ {FcDiffs[fcDiff].name}・VS {TnName(fcOpNow)}", 13, Ui.Gold2, TextAnchor.MiddleLeft, false);
            Ui.Text(new Rect(x0, 66, w, 70), fcWon ? "勝利！" : fcDraw ? "引き分け" : "敗北…", 52, fcWon ? Ui.Gold2 : Color.white, TextAnchor.MiddleLeft);
            Ui.Text(new Rect(x0, 142, w, 26), fcWon ? $"{TnName(fcMe)}が {TnName(fcOpNow)} に勝ちました！" : fcDraw ? "決着がつきませんでした。" : $"{TnName(fcOpNow)} に負けてしまいました。", 15, Color.white, TextAnchor.MiddleLeft, false);
            Ui.Text(new Rect(x0, 176, w, 26), $"+{fcGot} コイン獲得！（所持 {Party.Coins} コイン）　⭐ +{fcExp} EXP（Lv.{Profile.Lv}）", 15, Ui.Gold2, TextAnchor.MiddleLeft, false);
            Ui.Text(new Rect(x0, 204, w, 22), $"戦績 {FcWin}勝 {FcLose}敗", 12, new Color(1, 1, 1, 0.75f), TextAnchor.MiddleLeft, false);
            float bw = Mathf.Min(w, 340), by = H - 180;
            if (Ui.Button(new Rect(x0, by, bw, 50), "もう一度対戦", 17, new Color(0.62f, 0.32f, 0.85f))) { FreeFight(); return; }
            if (Ui.Button(new Rect(x0, by + 58, bw, 44), "キャラクター選択へ", 14, new Color(0.3f, 0.3f, 0.45f))) { Go("fcsel"); return; }
            if (Ui.Button(new Rect(x0, by + 110, bw, 44), "メニューへ", 14, new Color(0.3f, 0.3f, 0.45f))) { PlayBgm("title"); Go("title"); }
        }
    }
}

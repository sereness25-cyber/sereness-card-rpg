// カードタワーの画面：エリア選択 → 階の一覧と情報 → 対戦（ボスは BOSS BATTLE の画面から）→ 結果
using System.Linq;
using Sereness.Tcg;
using UnityEngine;

namespace Sereness
{
    public partial class App
    {
        int twArea = -1, twSel = 1, twF, twDeckI = -1; TowerResult twRes; int twW; float twVsT;
        string tAnn; float tAnnT;   // 対戦中のお知らせ（ボス能力の発動）

        void TowerStart() { DeckStore.Load(); twArea = -1; Go("tower"); }

        Texture2D TwIcon(int f)
        {
            if (Tower.Bosses.TryGetValue(f, out var b)) return Img.Get("st/av" + b.av);
            return TnIcon(Tower.EnemyOf(f));
        }
        string TwName(int f) => Tower.Bosses.TryGetValue(f, out var b) ? b.name : TnName(Tower.EnemyOf(f));
        string TwAi(int f) => Tower.Bosses.TryGetValue(f, out var b) ? b.ai : TnAi(Tower.EnemyOf(f));

        void TowerGUI()
        {
            float W = Ui.W, H = Ui.H;
            Ui.Fill(new Rect(0, 0, W, H), new Color(0.08f, 0.05f, 0.14f));
            if (Ui.Button(new Rect(8, 8, 80, 30), "◀ 戻る", 12, new Color(0.22f, 0.12f, 0.32f))) { if (twArea < 0) Go("title"); else twArea = -1; return; }
            Ui.Text(new Rect(W / 2 - 150, 4, 300, 38), "CARD TOWER", 24, Ui.Gold2, TextAnchor.MiddleCenter, false);
            CoinChip(new Rect(W - 148, 8, 140, 30));
            int hi = Tower.Hi, next = Mathf.Min(Tower.Top, hi + 1);
            // 数字
            (string l, string v)[] st = { ("最高到達", hi + "F"), ("攻略率", Tower.ClearedCount * 100 / Tower.Top + "%"), ("チャレンジ", $"{Tower.ChDoneCount}/{Tower.ChAll}") };
            for (int i = 0; i < 3; i++)
            {
                var r = new Rect(100 + i * 130, 44, 122, 36);
                Ui.Box(r, new Color(0.15f, 0.08f, 0.24f), new Color(1, 1, 1, 0.2f), 1);
                Ui.Text(new Rect(r.x + 6, r.y, 60, r.height), st[i].l, 10, new Color(1, 1, 1, 0.7f), TextAnchor.MiddleLeft, false);
                Ui.Text(new Rect(r.x, r.y, r.width - 8, r.height), st[i].v, 16, Ui.Gold2, TextAnchor.MiddleRight, false);
            }

            if (twArea < 0)   // ---- エリア選択 ----
            {
                float cw = (W - 32 - 4 * 8) / 5, chh = (H - 100 - 8) / 2;
                foreach (var A in Tower.Areas)
                {
                    int i = A.id - 1, s0 = i * 10; bool op = Tower.Open(s0 + 1);
                    int cl = Enumerable.Range(s0 + 1, 10).Count(Tower.Cleared);
                    bool cur = next > s0 && next <= s0 + 10 && cl < 10;
                    var r = new Rect(16 + (i % 5) * (cw + 8), 90 + (i / 5) * (chh + 8), cw, chh);
                    Ui.Box(r, op ? A.a : new Color(0.12f, 0.12f, 0.15f), cur ? new Color(1f, 0.85f, 0.4f) : op ? A.b : new Color(1, 1, 1, 0.15f), cur ? 3 : 1.5f);
                    Ui.Text(new Rect(r.x, r.y + 10, r.width, 40), op ? A.mark : "？", 30, op ? A.b : new Color(1, 1, 1, 0.3f), TextAnchor.MiddleCenter, false);
                    Ui.Text(new Rect(r.x, r.y + 54, r.width, 18), $"AREA {A.id}", 11, Ui.Gold2, TextAnchor.MiddleCenter, false);
                    Ui.Text(new Rect(r.x, r.y + 72, r.width, 24), op ? A.name : "？？？", 15, Color.white, TextAnchor.MiddleCenter, false);
                    Ui.Text(new Rect(r.x, r.y + 96, r.width, 18), $"{s0 + 1}〜{s0 + 10}階・{FcDiffs[Tower.Floors[s0].diff].name}", 10, new Color(1, 1, 1, 0.75f), TextAnchor.MiddleCenter, false);
                    Ui.Text(new Rect(r.x, r.y + 116, r.width, 20), cl == 10 ? "制覇" : op ? $"クリア {cl}/10" : "未解放", 12, cl == 10 ? Ui.Gold2 : Color.white, TextAnchor.MiddleCenter, false);
                    if (op) Ui.Text(new Rect(r.x + 6, r.yMax - 40, r.width - 12, 36), $"{Tower.Bosses[s0 + 5].name}・{Tower.Bosses[s0 + 10].name}", 9, new Color(1, 1, 1, 0.6f), TextAnchor.MiddleCenter);
                    if (op && GUI.Button(r, GUIContent.none, GUIStyle.none)) { twArea = A.id; twSel = Mathf.Clamp(next, s0 + 1, s0 + 10); }
                }
                return;
            }

            // ---- 階の一覧と情報 ----
            var Ar = Tower.Areas[twArea - 1]; int a0 = (twArea - 1) * 10;
            Ui.Text(new Rect(500, 44, W - 510, 36), $"<color=#{ColorUtility.ToHtmlStringRGB(Ar.b)}>AREA {Ar.id}</color>　{Ar.name}　<size=11>{a0 + 1}〜{a0 + 10}階</size>", 16, Color.white, TextAnchor.MiddleLeft, false);
            var lp = new Rect(12, 88, 300, H - 96);
            Ui.Box(lp, Ar.a * 0.6f + new Color(0, 0, 0, 0.6f), Ar.b, 1);
            float rh = (lp.height - 8) / 10;
            for (int k = 0; k < 10; k++)
            {
                int f = a0 + 10 - k; var F = Tower.Floors[f - 1]; bool op = Tower.Open(f), done = Tower.Cleared(f), all = F.ch.All(c => Tower.ChDone(c.id));
                var r = new Rect(lp.x + 4, lp.y + 4 + k * rh, lp.width - 8, rh - 3);
                Ui.Box(r, f == twSel ? new Color(0.5f, 0.35f, 0.12f) : F.type != "normal" ? new Color(0.3f, 0.1f, 0.15f) : new Color(0.12f, 0.08f, 0.2f), f == twSel ? new Color(1f, 0.85f, 0.4f) : new Color(1, 1, 1, 0.12f), 1);
                Ui.Text(new Rect(r.x + 6, r.y, 44, r.height), f + "F", 14, Ui.Gold2, TextAnchor.MiddleLeft, false);
                var ic = new Rect(r.x + 50, r.y + 3, r.height - 6, r.height - 6);
                if (op) Ui.Cover(ic, TwIcon(f)); else Ui.Fill(ic, new Color(0, 0, 0, 0.4f));
                Ui.Text(new Rect(ic.xMax + 8, r.y, r.width - ic.xMax - 50 + r.x, r.height), (op ? TwName(f) : "？？？") + (F.type != "normal" ? $"　<size=9><color=#ff9aa8>{Tower.TypeName[F.type]}</color></size>" : ""), 12, Color.white, TextAnchor.MiddleLeft, false);
                Ui.Text(new Rect(r.xMax - 36, r.y, 30, r.height), !op ? "－" : done ? (all ? "★" : "✓") : "▶", 14, done ? Ui.Gold2 : Color.white, TextAnchor.MiddleCenter, false);
                if (GUI.Button(r, GUIContent.none, GUIStyle.none)) twSel = f;
            }
            // 右：情報
            var S = Tower.Floors[twSel - 1]; bool open = Tower.Open(twSel); Tower.Bosses.TryGetValue(twSel, out var boss);
            var ip = new Rect(lp.xMax + 12, 88, W - lp.xMax - 24, H - 96);
            Ui.Box(ip, new Color(0.1f, 0.06f, 0.18f), Ui.Gold, 1);
            float x = ip.x + 12, w = ip.width - 24, y = ip.y + 8;
            Ui.Text(new Rect(x, y, w, 26), $"FLOOR {twSel}" + (S.type != "normal" ? $"　<color=#ff9aa8>{Tower.TypeName[S.type]}</color>" : "") + $"　<size=12>{FcDiffs[S.diff].name}</size>", 18, Ui.Gold2, TextAnchor.MiddleLeft, false); y += 30;
            var eic = new Rect(x, y, 52, 52);
            if (open) Ui.Cover(eic, TwIcon(twSel)); else Ui.Fill(eic, new Color(0, 0, 0, 0.4f));
            Ui.Text(new Rect(x + 60, y + 2, w - 60, 24), open ? TwName(twSel) : "？？？", 16, Color.white, TextAnchor.MiddleLeft, false);
            Ui.Text(new Rect(x + 60, y + 26, w - 60, 20), $"マスターHP {S.hp}", 11, new Color(1, 1, 1, 0.75f), TextAnchor.MiddleLeft, false); y += 58;
            Ui.Text(new Rect(x, y, w, 30), "<b>敵デッキ</b>　" + (boss != null ? $"{boss.name}専用デッキ（固定）" : string.Join("・", Ar.pool.Select(p => p.name)) + "\n<size=9>この中から毎回ランダムで1つ。上の階ほど完成度が高くなります。</size>"), 11, Color.white); y += 34;
            foreach (var ab in S.ab) { Ui.Text(new Rect(x, y, w, 32), $"<b><color=#ffd27a>ボス能力「{Tower.AbName(ab)}」</color></b>　<size=10>{Tower.AbText(ab)}</size>", 11, Color.white); y += 32; }
            Ui.Text(new Rect(x, y, w, 18), "<b>チャレンジ</b>", 11, Ui.Gold2, TextAnchor.MiddleLeft, false); y += 18;
            foreach (var c in S.ch) { bool d = Tower.ChDone(c.id); Ui.Text(new Rect(x + 8, y, w - 8, 18), $"{(d ? "★" : "☆")} {Tower.ChText(c.k, c.n)}　<size=9>◆{Tower.ChGem(twSel)}</size>", 11, d ? Ui.Gold2 : Color.white, TextAnchor.MiddleLeft, false); y += 18; }
            y += 4;
            Ui.Text(new Rect(x, y, w, 34), "<b>報酬</b>　" + (Tower.FirstGot(twSel) ? "初回クリア報酬：受取済み" : (twSel % 10 == 0 ? "エリア制覇・" : "") + "初回：" + string.Join("・", Tower.FirstReward(twSel).Select(Tower.RewardText))) + $"\nクリアごと：コイン{Tower.RepeatCoin(twSel)}・EXP", 11, Color.white);
            // デッキと挑戦
            var decks = DeckStore.Playable; DeckData dk = null;
            if (decks.Count > 0)
            {
                if (twDeckI < 0 || twDeckI >= decks.Count) { var act = DeckStore.Active >= 0 && DeckStore.Active < DeckStore.Decks.Count ? DeckStore.Decks[DeckStore.Active] : null; twDeckI = Mathf.Max(0, decks.IndexOf(act)); }
                dk = decks[twDeckI];
                var dr = new Rect(x, ip.yMax - 100, w, 32);
                Ui.Box(dr, new Color(0.12f, 0.06f, 0.18f), new Color(1, 1, 1, 0.3f), 1);
                if (Ui.Button(new Rect(dr.x + 2, dr.y + 2, 30, 28), "‹", 16, new Color(0.22f, 0.12f, 0.32f), decks.Count > 1)) twDeckI = (twDeckI + decks.Count - 1) % decks.Count;
                Ui.Text(new Rect(dr.x + 36, dr.y, dr.width - 72, dr.height), $"使うデッキ：<b>{dk.name}</b>", 12, Color.white, TextAnchor.MiddleCenter, false);
                if (Ui.Button(new Rect(dr.xMax - 32, dr.y + 2, 30, 28), "›", 16, new Color(0.22f, 0.12f, 0.32f), decks.Count > 1)) twDeckI = (twDeckI + 1) % decks.Count;
            }
            else Ui.Text(new Rect(x, ip.yMax - 100, w, 32), "40枚の使えるデッキがありません。デッキ編集で作ってください。", 11, new Color(1f, 0.75f, 0.6f), TextAnchor.MiddleCenter);
            if (Ui.Button(new Rect(x, ip.yMax - 60, w, 52), open ? (Tower.Cleared(twSel) ? $"{twSel}階に再挑戦する" : $"{twSel}階に挑戦する") : "まだ挑戦できません", 17, new Color(0.75f, 0.2f, 0.3f), open && dk != null))
                TowerGo(twSel);
        }

        void TowerGo(int f)
        {
            if (!Tower.Open(f)) return;
            var decks = DeckStore.Playable; if (decks.Count == 0) { DecksStart(); return; }
            twF = f;
            if (Tower.Bosses.ContainsKey(f)) { twVsT = 3f; Go("twvs"); } else TowerFight();
        }

        void TowerFight()
        {
            int f = twF; var F = Tower.Floors[f - 1]; var decks = DeckStore.Playable;
            var dk = decks[Mathf.Clamp(twDeckI, 0, decks.Count - 1)];
            DeckStore.Active = DeckStore.Decks.IndexOf(dk); DeckStore.Save();
            Game.MyEvo = dk.EvoList();
            var td = Tower.DeckOf(f, Random.Range(0, Tower.AreaOf(f).pool.Length));
            var D = FcDiffs[F.diff]; Cpu.SkipPlay = D.skipPlay; Cpu.SkipAtk = D.skipAtk;
            StartTcg($"CARD TOWER {f}F\n{td.name}" + string.Concat(F.ab.Select(a => $"\nボス能力「{Tower.AbName(a)}」")), Profile.Name, dk.List(), TwName(f), td.list, w =>
            {
                Cpu.SkipPlay = Cpu.SkipAtk = 0;
                twW = w; twRes = Tower.Settle(f, tgLast, w);
                PlayBgm("select"); Go("twover");
            }, -1, F.diff > 0);
            tg.P(1).hp = tg.P(1).maxHp = F.hp;
            Tower.Apply(tg, F.ab, nm => { tAnn = $"ボス能力「{nm}」"; tAnnT = 2.2f; });
            tg.Log($"{TwName(f)}の使用デッキ：{td.name}");
        }

        // ボス戦の前の画面
        void TowerVsGUI()
        {
            twVsT -= Time.deltaTime;
            var F = Tower.Floors[twF - 1]; var A = Tower.AreaOf(twF);
            Ui.Fill(new Rect(0, 0, Ui.W, Ui.H), A.a * 0.5f + new Color(0, 0, 0, 0.5f));
            Ui.Text(new Rect(0, 24, Ui.W, 50), "BOSS BATTLE", 40, new Color(1f, 0.45f, 0.5f), TextAnchor.MiddleCenter);
            Ui.Text(new Rect(0, 76, Ui.W, 24), $"FLOOR {twF}・{Tower.TypeName[F.type]}", 15, Ui.Gold2, TextAnchor.MiddleCenter, false);
            float s = Ui.H * 0.4f; Ui.Cover(new Rect((Ui.W - s) / 2, 110, s, s), TwIcon(twF));
            Ui.Text(new Rect(0, 116 + s, Ui.W, 34), TwName(twF), 24, Color.white, TextAnchor.MiddleCenter);
            Ui.Text(new Rect(0, 150 + s, Ui.W, 22), $"マスターHP {F.hp}　" + string.Join("　", F.ab.Select(a => $"「{Tower.AbName(a)}」")), 13, Ui.Gold2, TextAnchor.MiddleCenter, false);
            Ui.Text(new Rect(0, Ui.H - 28, Ui.W, 20), "押すとスキップ", 10, new Color(1, 1, 1, 0.6f), TextAnchor.MiddleCenter, false);
            if (twVsT <= 0 || GUI.Button(new Rect(0, 0, Ui.W, Ui.H), GUIContent.none, GUIStyle.none)) TowerFight();
        }

        void TowerOverGUI()
        {
            float W = Ui.W, H = Ui.H; int f = twF; var F = Tower.Floors[f - 1]; var r = twRes; bool boss = F.type != "normal";
            Ui.Fill(new Rect(0, 0, W, H), new Color(0.08f, 0.04f, 0.14f));
            var ic = new Rect(40, 60, 200, 200); Ui.Cover(ic, TwIcon(f));
            Ui.Text(new Rect(ic.x, ic.yMax + 6, ic.width, 22), TwName(f), 14, Color.white, TextAnchor.MiddleCenter, false);
            float x = 280, w = W - x - 30, y = 30;
            Ui.Text(new Rect(x, y, w, 20), $"CARD TOWER・FLOOR {f}" + (boss ? "・" + Tower.TypeName[F.type] : ""), 13, Ui.Gold2, TextAnchor.MiddleLeft, false); y += 22;
            Ui.Text(new Rect(x, y, w, 56), twW == 0 ? (f == Tower.Top ? "制覇！" : boss ? "BOSS DEFEATED" : "VICTORY") : twW == 1 ? "DEFEAT" : "DRAW", 40, twW == 0 ? Ui.Gold2 : Color.white, TextAnchor.MiddleLeft); y += 58;
            Ui.Text(new Rect(x, y, w, 22), twW == 0 ? $"{f}階をクリアしました！" : $"{f}階で敗北しました。攻略記録は失われません。", 14, Color.white, TextAnchor.MiddleLeft, false); y += 26;
            if (r.area != null) { Ui.Text(new Rect(x, y, w, 22), $"エリア制覇！「{r.area}」", 15, Ui.Gold2, TextAnchor.MiddleLeft, false); y += 24; }
            Ui.Text(new Rect(x, y, w, 22), (r.coin > 0 ? $"+{r.coin} コイン（所持 {Party.Coins:N0}）　" : "") + $"⭐ +{r.exp} EXP（Lv.{Profile.Lv}）", 13, Ui.Gold2, TextAnchor.MiddleLeft, false); y += 26;
            if (r.first.Count > 0) { Ui.Text(new Rect(x, y, w, 36), "<b>初回クリア報酬</b>　" + string.Join("・", r.first), 12, Color.white); y += 38; }
            Ui.Text(new Rect(x, y, w, 18), "<b>チャレンジ</b>", 12, Ui.Gold2, TextAnchor.MiddleLeft, false); y += 20;
            foreach (var c in r.ch) { Ui.Text(new Rect(x + 8, y, w, 20), $"{(c.ok ? "★" : "☆")} {c.t}" + (c.fresh ? $"　<color=#ffd27a>達成！ ◆{Tower.ChGem(f)}</color>" : ""), 12, c.ok ? Ui.Gold2 : Color.white, TextAnchor.MiddleLeft, false); y += 20; }
            if (r.next > 0) { Ui.Text(new Rect(x, y + 4, w, 20), $"{r.next}階が解放されました", 12, new Color(0.6f, 1f, 0.75f), TextAnchor.MiddleLeft, false); }
            float bw = 220, by = H - 64, bx = x;
            if (twW == 0 && f < Tower.Top && Tower.Open(f + 1)) { if (Ui.Button(new Rect(bx, by, bw, 50), "次の階へ ▶", 15, new Color(0.62f, 0.32f, 0.85f))) { TowerGo(f + 1); return; } bx += bw + 10; }
            if (Ui.Button(new Rect(bx, by, bw, 50), twW == 0 ? "同じ階に再挑戦" : "再挑戦", 14, twW == 0 ? new Color(0.3f, 0.3f, 0.45f) : new Color(0.62f, 0.32f, 0.85f))) { TowerGo(f); return; }
            bx += bw + 10;
            if (Ui.Button(new Rect(bx, by, 180, 50), "タワーへ戻る", 14, new Color(0.3f, 0.3f, 0.45f))) { twSel = Mathf.Min(Tower.Top, Tower.Hi + 1); twArea = (twSel - 1) / 10 + 1; Go("tower"); }
        }
    }
}

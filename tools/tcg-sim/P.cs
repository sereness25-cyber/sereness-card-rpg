// カードバトルを Unity なしで何百回もまわして、止まらないか・エラーが出ないかを確かめる
// 0番は「人」あつかい（選ぶ窓が出る流れ）で、自動で答える。
using System; using System.Linq; using System.Collections.Generic; using Sereness; using Sereness.Tcg;
class P {
  static void Main() {
    Db.Load();
    var ready = CardDef.All.Values.Where(d => d.Ready).ToList();
    Tests();
    Console.WriteLine($"使えるカード {ready.Count}種類（効果つき {CardDef.All.Values.Count(d => d.EffectReady)}／全{CardDef.All.Count}）");
    int[] w = new int[3]; int turns = 0, errs = 0, N = 400; var reasons = new Dictionary<string, int>(); var used = new HashSet<string>();
    var th = new[] { "control", "aggro", "rush", "equip", "heal", "support", "magic" };
    var rnd = new System.Random(1);
    for (int r = 0; r < N; r++) {
      List<string> Deck(int i) {
        if (r % 4 == 1 && i == 0) {   // 進化を試すデッキ
          var combo = new[] { new[] { "S019", "S147", "S001", "S222", "S217", "S218", "S042", "S041", "S226" },
                              new[] { "S232", "S023", "S092", "S022", "S086", "S047", "S070", "S084", "S046" },
                              new[] { "S100", "S094", "S181", "S182", "S176", "S146", "S145", "S183", "S175" },
                              new[] { "S193", "S098", "S195", "S190", "S186", "S181", "S182", "S176", "S175" } }[(r / 4) % 4];
          var cl = new List<string>(); foreach (var id in combo) for (int k = 0; k < 3; k++) cl.Add(id);
          while (cl.Count < 40) { var d = ready[rnd.Next(ready.Count)]; if (d.cost <= 4 && cl.Count(x => x == d.id) < 3) cl.Add(d.id); } return cl;
        }
        if (r % 2 == 0) return Decks.Build(th[(r / 2 + i * 3) % 7]);
        var l = new List<string>(); while (l.Count < 40) { var d = ready[rnd.Next(ready.Count)]; if (l.Count(x => x == d.id) < 3) l.Add(d.id); } return l;   // でたらめなデッキ
      }
      var g = Game.New("A", Deck(0), "B", Deck(1)); int steps = 0;
      foreach (var pl in g.p) foreach (var c in pl.deck) used.Add(c.id);
      try {
        while (g.status == "playing" && steps < 6000) {
          if (g.pending != null) { g.Answer(Game.AutoChoose(g.pending)); steps++; continue; }
          if (!Cpu.Step(g, g.cur)) break; steps++;
        }
      } catch (Exception e) { errs++; if (errs <= 4) Console.WriteLine(e.GetType().Name + ": " + e.Message + "\n" + string.Join("\n", e.StackTrace.Split('\n').Take(5)) + "\n  直前: " + string.Join(" / ", g.log.Skip(Math.Max(0, g.log.Count - 3)))); }
      if (g.status == "playing" || g.winner < 0) w[2]++; else { w[g.winner]++; reasons[g.reason] = reasons.TryGetValue(g.reason, out var v) ? v + 1 : 1; }
      turns += g.turn;
      if ((r == 7 && Environment.GetEnvironmentVariable("SHOWLOG") == "1") || Environment.GetEnvironmentVariable("SHOWLOG") == "2") Console.WriteLine(string.Join("\n", g.log));
    }
    Console.WriteLine($"A {w[0]} B {w[1]} 終わらず {w[2]} エラー {errs} 平均ターン {turns / (double)N:F1}");
    foreach (var kv in reasons) Console.WriteLine("  " + kv.Key + " " + kv.Value);
    // 画面に知らせるできごと（セリフ・効果音・演出用）
    { var cnt = new Dictionary<string, int>();
      var g = Game.New("A", Decks.Build("aggro", 1.0), "B", Decks.Build("magic", 1.0));
      g.OnEvent = (t, pi, id, ti) => cnt[t] = (cnt.TryGetValue(t, out var n) ? n : 0) + 1; int steps = 0;
      while (g.status == "playing" && steps < 8000) { if (g.pending != null) { g.Answer(Game.AutoChoose(g.pending)); steps++; continue; } if (!Cpu.Step(g, g.cur)) break; steps++; }
      Console.WriteLine("  できごと：" + string.Join(" ", cnt.Select(kv => kv.Key + kv.Value)));
      Ok("できごと：ターン・ドロー・召喚・攻撃が届く", new[] { "turn", "draw", "summon", "attack", "end" }.All(cnt.ContainsKey));
      int nl = 0; foreach (var k in new[] { "hello", "start", "myturn", "summon", "attack", "pinch", "win", "lose", "bye", "card_S210" }) if (Sereness.TnStory.Line("eri", k, "serene", out _, out _) != null) nl++;
      Ok($"セリフ：エリの対戦中のセリフ {nl}/10", nl == 10);
    }
    // パック収録の編集
    { var p1 = Sereness.Collection.Pack("pack001"); int n0 = p1.Pool.Count; var id = p1.Pool[0].id;
      CardDef.SetPack(id, "none"); bool gone = !p1.Pool.Any(d => d.id == id) && p1.Pool.Count == n0 - 1;
      bool never = Enumerable.Range(0, 300).All(_ => p1.DrawOne() != id);
      CardDef.ResetPacks(); bool back = p1.Pool.Count == n0;
      Ok("パック収録の編集：「入れない」にしたカードは出ない・元に戻せる", gone && never && back);
    }
    // ストーリーの会話・優勝・実績
    { int nl = 0; bool okS = true; var ids = J.L(Db.Get("tournament_chars")).Select(t => J.Str(J.L(t)[0])).ToList();
      foreach (var c in ids) foreach (var (k, r) in new[] { ("intro", 0), ("match", 0), ("match", 2), ("semi", 3), ("final", 4), ("end", 4) }) {
        var opp = k == "semi" ? Sereness.TnStory.Rival(c) : k == "final" ? Sereness.TnStory.Final(c) : k == "match" ? "p01" : null;
        var L = Sereness.TnStory.Script(k, c, opp, r, "hard"); nl += L.Count; if (L.Any(x => string.IsNullOrEmpty(x.text))) { okS = false; Console.WriteLine($"空のセリフ {c} {k}"); } }
      var eri = Sereness.TnStory.Script("semi", "eri", "ana", 3, "normal");
      Ok($"ストーリー：全キャラの会話を作れる（{nl}行）・エリの準決勝は合間トーク{eri.Count}行", okS && eri.Count >= 5);
      int g0 = Sereness.Profile.Gems;
      var got = Sereness.TnStory.Champion("eri", "normal", 1, "cafe");
      Console.WriteLine("  優勝の報酬：" + string.Join("、", got));
      Ok("ストーリー：優勝で称号・初回ジェム・実績（初優勝・NORMAL・無敗・カフェ）", Sereness.Profile.Titles.Contains("セレネスカードカップ優勝者") && Sereness.TnStory.AchvGot("first") && Sereness.TnStory.AchvGot("flaw") && Sereness.TnStory.AchvGot("cafe") && Sereness.Profile.Gems > g0);
    }
    // カードタワー：全部のボス階（能力つき）と、いくつかの通常階を CPU 同士で
    { int ends = 0, errT = 0, n = 0, bossWin = 0; var abUsed = new HashSet<string>();
      foreach (var f in Sereness.Tower.Bosses.Keys.Concat(new[] { 1, 13, 47, 88, 99 }))
        for (int k = 0; k < 6; k++) {
          n++; var td = Sereness.Tower.DeckOf(f, k % 5); var F = Sereness.Tower.Floors[f - 1];
          var g = Game.New("A", Decks.Build(th[k % 7], 1.0), "B", td.list);
          g.P(1).hp = g.P(1).maxHp = F.hp;
          Sereness.Tower.Apply(g, F.ab, nm => abUsed.Add(nm)); int steps = 0;
          try { while (g.status == "playing" && steps < 8000) { if (g.pending != null) { g.Answer(Game.AutoChoose(g.pending)); steps++; continue; } if (!Cpu.Step(g, g.cur)) break; steps++; } }
          catch (Exception e) { errT++; if (errT <= 3) Console.WriteLine($"タワー{f}階: {e.Message}\n{e.StackTrace.Split('\n')[0]}"); }
          if (g.status != "playing") ends++; if (g.winner == 1 && F.ab.Length > 0) bossWin++;
        }
      Console.WriteLine($"カードタワー {n}試合：終わった {ends} エラー {errT}　ボスの勝ち {bossWin}　発動した能力 {abUsed.Count}種類");
      Ok("カードタワー：ボス戦が全部終わる", ends == n && errT == 0);
      var bd1 = Sereness.Tower.DeckOf(50, 0).list; var bd2 = Sereness.Tower.DeckOf(50, 3).list;
      Ok("カードタワー：ボスのデッキは毎回同じ", bd1.SequenceEqual(bd2) && bd1.Count == 40);
      int gem0 = Sereness.Profile.Gems, c0 = Sereness.Party.Coins;
      var g2 = Game.New("A", Decks.Build("aggro"), "B", Decks.Build("magic"));
      var r = Sereness.Tower.Settle(1, g2, 0);
      Ok($"カードタワー：1階初回クリアで {string.Join("・", r.first)}、2階が解放", r.first.Count > 0 && Sereness.Tower.Open(2) && !Sereness.Tower.Open(3) && Sereness.Party.Coins > c0);
      var r2 = Sereness.Tower.Settle(1, g2, 0);
      Ok("カードタワー：2回目は初回報酬なし", r2.first.Count == 0 && r2.coin == Sereness.Tower.RepeatCoin(1));
    }
    // フリーマッチの EASY（手かげん）でも試合が終わるか
    Cpu.SkipPlay = 0.25f; Cpu.SkipAtk = 0.35f; int ez = 0, eend = 0, ezT = 0;
    for (int r = 0; r < 100; r++) {
      var g = Game.New("A", Decks.Build(th[r % 7]), "B", Decks.Build(th[(r + 3) % 7])); int steps = 0;
      try { while (g.status == "playing" && steps < 8000) { if (g.pending != null) { g.Answer(Game.AutoChoose(g.pending)); steps++; continue; } if (!Cpu.Step(g, g.cur)) break; steps++; } }
      catch (Exception e) { ez++; Console.WriteLine("EASY: " + e.Message); }
      if (g.status != "playing") eend++; ezT += g.turn;
    }
    Cpu.SkipPlay = Cpu.SkipAtk = 0;
    Console.WriteLine($"EASY 100試合：終わった {eend} エラー {ez} 平均ターン {ezT / 100.0:F1}");
  }

  // 決まった場面をつくって、進化などの効果を直接ためす
  static Game Setup(params string[] deck0) {
    var d = Enumerable.Repeat("S016", 40).ToList(); var d0 = deck0.Concat(d).Take(40).ToList();
    var g = Game.New("A", d0, "B", d, 0);
    for (int i = 0; i < 8; i++) g.p[0].cost.Add(new CostSlot { card = new Card { id = "S016", uid = 9000 + i }, used = false });
    return g;
  }
  static Card Give(Game g, string id) { var c = new Card { id = id, uid = g.NewUid() + 5000 }; g.p[0].hand.Add(c); return c; }
  static void Ok(string name, bool cond) => Console.WriteLine((cond ? "  OK   " : "  失敗 ") + name);
  static void Tests() {
    Console.WriteLine("場面テスト:");
    { int c0 = Sereness.Party.Coins, p0 = Sereness.Collection.Unopened.Count;
      Sereness.Profile.GainExp(80);
      Ok($"レベル：80EXPでLv2、コイン+200", Sereness.Profile.Lv == 2 && Sereness.Profile.Exp == 0 && Sereness.Party.Coins == c0 + 200);
      int need = 0; for (int lv = 2; lv < 10; lv++) need += Sereness.Profile.Need(lv);
      Sereness.Profile.GainExp(need + 5);
      Ok($"レベル：まとめてLv10（ジェム{Sereness.Profile.Gems}・パック+{Sereness.Collection.Unopened.Count - p0}・アイコン6）", Sereness.Profile.Lv == 10 && Sereness.Profile.Exp == 5 && Sereness.Profile.Gems == 200 && Sereness.Collection.Unopened.Count - p0 == 2 && Sereness.Profile.HasIcon(6) && Sereness.Profile.LvUps.Count == 9);
      Ok("レベル：経験値の表（フリー勝ち60・ストーリー勝ち120）", Sereness.Profile.ExpTable["cpu"].win == 60 && Sereness.Profile.ExpTable["story"].win == 120); }
    { var d = Decks.Build("aggro"); var g = Game.New("A", d, "B", Decks.Build("magic"), 0, true);
      bool waiting = g.phase == "mulligan" && g.turn == 0; var back = g.p[0].hand.Take(3).ToList(); int deckN = g.p[0].deck.Count;
      g.Mulligan(0, back); g.Begin();
      Ok("マリガン：3枚交換しても手札と山札の数は同じ、そのあと対戦が始まる", waiting && g.p[0].deck.Count == deckN - 2 && g.p[0].hand.Count == 7 && g.turn == 1 && g.phase == "main"); }
    { var g = Setup(); g.DamageMaster(0, 99); g.DamageMaster(1, 99); g.Check();
      Ok("両方のマスターHPが同時に0で引き分け", g.status == "over" && g.winner == -1); }
    { var T = typeof(Sereness.TnUnlock); int n0 = Sereness.TnUnlock.UnlockedCount;
      bool anaBefore = Sereness.TnUnlock.Has("ana");
      var a1 = Sereness.TnUnlock.Champion("eri", "normal", 1);
      Ok($"大会キャラ：はじめ{n0}人→エリで無敗優勝で {string.Join("・", a1)} が解放", !anaBefore && a1.Contains("ana") && Sereness.TnUnlock.Has("ana") && a1.Count >= 3);
      var a2 = Sereness.TnUnlock.Champion("ana", "hard", 2);
      Ok($"大会キャラ：HARDで優勝で {string.Join("・", a2)} が解放", a2.Contains("serene"));
      var dd = Sereness.TnUnlock.Defeated("p1c");
      Ok($"大会キャラ：対戦で勝つと解放（{string.Join("・", dd)}）", Sereness.TnUnlock.Has("p1c"));
      Ok("大会キャラ：解放は保存される", UnityEngine.PlayerPrefs.GetString("sereness.tnUnl").Contains("serene")); }
    { int okN = 0; for (int t = 0; t < 30; t++) {
        UnityEngine.PlayerPrefs.SetInt("sereness.collInit", 0); UnityEngine.PlayerPrefs.SetString("sereness.owned", ""); UnityEngine.PlayerPrefs.SetString("sereness.packs", "");
        typeof(Sereness.Collection).GetField("owned", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).SetValue(null, null);
        Sereness.Collection.Init(); while (Sereness.Collection.Unopened.Count > 0) Sereness.Collection.Open(Sereness.Collection.Unopened[0]);
        int can = CardDef.All.Values.Where(d => d.Ready && d.type != "evolution").GroupBy(d => d.name).Sum(g => Math.Min(3, g.Sum(d => Sereness.Collection.Owned(d.id))));
        if (can >= 40) okN++; }
      Ok($"はじめの10パックで40枚組める（30回中{okN}回）", okN == 30);
      var pk = Sereness.Collection.Packs[0]; Ok("パックを買うとコインが減る", Sereness.Collection.Buy(pk) != null && Sereness.Party.Coins == 500); }
    { var g = Setup("S100", "S094"); g.Summon(0, new Card { id = "S100", uid = 8001 }, false, false); foreach (var s in g.p[0].cost.Take(3)) s.used = true;
      var c = Give(g, "S094"); g.Play(0, c); while (g.pending != null) g.Answer(Game.AutoChoose(g.pending));
      Ok("星刻懐中時計でイグナートが零刻騎士に進化", g.p[0].chars.Any(x => x.id == "S169")); }
    { var g = Setup("S019", "S147"); g.Summon(0, new Card { id = "S019", uid = 8002 }, false, false); while (g.pending != null) g.Answer(Game.AutoChoose(g.pending)); var c = g.p[0].hand.FirstOrDefault(h => h.id == "S147") ?? Give(g, "S147"); g.Play(0, c); while (g.pending != null) g.Answer(Game.AutoChoose(g.pending));
      Ok("タイムカードで先輩カフェスタッフ アナに進化", g.p[0].chars.Any(x => x.id == "S013"));
      var m = Give(g, "S222"); g.Play(0, m); var anna = g.p[0].chars.FirstOrDefault(x => x.id == "S013"); if (anna == null) return;
      while (g.pending != null) g.Answer(Game.AutoChoose(g.pending)); Ok("先輩アナ→リーダー アナ（カフェ魔法のあと）", Effects.UActivate(g, 0, anna) && g.p[0].chars.Any(x => x.id == "S014")); }
    { var g = Setup("S232", "S023"); var cin = g.Summon(0, new Card { id = "S232", uid = 8003 }, false, false); while (g.pending != null) g.Answer(Game.AutoChoose(g.pending));
      var e = Give(g, "S023"); g.Play(0, e, cin); while (g.pending != null) g.Answer(Game.AutoChoose(g.pending));
      Ok("ガラスの靴でプリンセス シンデレラに進化", g.p[0].chars.Any(x => x.id == "S035"));
      var pr = g.p[0].chars.First(x => x.id == "S035"); int hp = g.p[0].hp; g.p[0].hp = 10;
      Effects.UActivate(g, 0, pr); while (g.pending != null) g.Answer(Game.AutoChoose(g.pending));
      Ok("プリンセスの力（2つ使う）", g.log.Count(l => l.Contains("プリンセス")) >= 1 && !Effects.UActivate(g, 0, pr)); }
    { var g = Setup("S001", "S019"); g.Summon(0, new Card { id = "S019", uid = 8004 }, false, false); while (g.pending != null) g.Answer(Game.AutoChoose(g.pending));
      g.Summon(0, new Card { id = "S001", uid = 8005 }, false, false); while (g.pending != null) g.Answer(Game.AutoChoose(g.pending));
      Ok("ライラで新人→先輩アナ", g.p[0].chars.Any(x => x.id == "S013")); }
    { var g = Setup("S098"); var x = g.Summon(0, new Card { id = "S098", uid = 8006 }, false, false); g.cur = 1; g.DamageMaster(0, 5);
      Ok("リュシエルがマスターへの効果ダメージを肩代わり", g.p[0].hp == 19 && x.dmg == 4); }
    { var g = Setup("S193"); var x = g.Summon(0, new Card { id = "S193", uid = 8007 }, false, false); g.cur = 1; g.phase = "main";
      var fb = new Card { id = "S224", uid = 8008 }; g.p[1].hand.Add(fb); for (int i = 0; i < 3; i++) g.p[1].cost.Add(new CostSlot { card = new Card { id = "S016", uid = 8100 + i } });
      g.Play(1, fb); Ok("ルッカが相手の魔法で選ばれて手札に戻る", g.p[0].hand.Any(c => c.uid == 8007) && x.dmg == 0); }
  }
}
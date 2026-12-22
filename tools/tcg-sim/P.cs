// カードバトルを Unity なしで何百回もまわして、止まらないか・エラーが出ないかを確かめる
// 0番は「人」あつかい（選ぶ窓が出る流れ）で、自動で答える。
using System; using System.Linq; using System.Collections.Generic; using Sereness; using Sereness.Tcg;
class P {
  static void Main() {
    Db.Load();
    var ready = CardDef.All.Values.Where(d => d.Ready).ToList();
    Console.WriteLine($"使えるカード {ready.Count}種類（効果つき {CardDef.All.Values.Count(d => d.EffectReady)}／全{CardDef.All.Count}）");
    int[] w = new int[3]; int turns = 0, errs = 0, N = 400; var reasons = new Dictionary<string, int>(); var used = new HashSet<string>();
    var th = new[] { "control", "aggro", "rush", "equip", "heal", "support", "magic" };
    var rnd = new System.Random(1);
    for (int r = 0; r < N; r++) {
      List<string> Deck(int i) {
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
      if (g.status == "playing") w[2]++; else { w[g.winner]++; reasons[g.reason] = reasons.TryGetValue(g.reason, out var v) ? v + 1 : 1; }
      turns += g.turn;
      if ((r == 7 && Environment.GetEnvironmentVariable("SHOWLOG") == "1") || Environment.GetEnvironmentVariable("SHOWLOG") == "2") Console.WriteLine(string.Join("\n", g.log));
    }
    Console.WriteLine($"A {w[0]} B {w[1]} 終わらず {w[2]} エラー {errs} 平均ターン {turns / (double)N:F1}");
    foreach (var kv in reasons) Console.WriteLine("  " + kv.Key + " " + kv.Value);
  }
}

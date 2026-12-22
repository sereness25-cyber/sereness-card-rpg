// カード1枚ずつの効果（ブラウザ版のカードデータの play / on.summon などを移したもの）
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Sereness.Tcg
{
    public static partial class Effects
    {
        // よく使う形
        static void Hit(Game g, int pi, IEnumerable<Unit> l, int n, string kind, string label, bool optional = false)
            => PickU(g, pi, l, label, x => KillScore(g, pi, x, n), x => { if (x != null) { Src = null; g.Damage(x, n, kind); } }, optional);
        static void HealOne(Game g, int pi, IEnumerable<Unit> l, int n, string label)
            => PickU(g, pi, l, label, x => x.dmg * 10 + g.Atk(pi, x), x => { if (x != null) g.Heal(x, n); });
        static void BuffOne(Game g, int pi, IEnumerable<Unit> l, int n, int until, string label)
            => PickU(g, pi, l, label, x => g.Atk(pi, x) + (x.attacks > 0 && x.ready ? 5 : 0), x => { if (x != null) g.TempAtk(x, n, until); });
        static void DestroyOne(Game g, int pi, IEnumerable<Unit> l, string label, string cause = "magic")
            => PickU(g, pi, l, label, x => Strong(g, 1 - pi, x), x => { if (x != null) g.Destroy(x, cause); });
        static string NeedFoe(Game g, int pi, Func<Unit, bool> f = null) => Targetable(g, pi, f).Count > 0 ? null : "対象になる相手ユニットがいません";
        static string NeedMine(Game g, int pi, Func<Unit, bool> f = null) => Mine(g, pi).Any(x => f == null || f(x)) ? null : "対象になる自分のユニットがいません";
        static bool Hurt(Game g, int pi) => Mine(g, pi).Any(x => x.dmg > 0);

        static void Build()
        {
            // ---------- 場にいるだけで働くユニット・装備（各フックで処理） ----------
            Passive("S004", "S005", "S020", "S021", "S034", "S065", "S069", "S081", "S089", "S105", "S124", "S130", "S161", "S163", "S167", "S172",
                    "S175", "S177", "S183", "S184", "S195", "S208", "S212", "S220", "S100", "S106", "S188", "S171", "S197", "S194", "S048", "S036",
                    "S023", "S030", "S064", "S079", "S092", "S103", "S109", "S110", "S133", "S138", "S139", "S140", "S141", "S097",
                    "S011", "S214", "S219", "S039", "S040", "S185", "S229", "S187", "S077");

            // ---------- カフェ ----------
            On("S003", why: (g, pi, c) => g.P(pi).grave.Any(v => v.D.IsChar && v.D.Cafe) ? null : "墓地に「カフェ」ユニットがありません",
               use: (g, pi, c, k) => Call(g, pi, d => d.Cafe, "「カフェ」ユニット", 2, false, true, l => { foreach (var x in Mine(g, pi).Where(y => g.Atk(pi, y) == 0)) g.AddAtk(x, 3); }));
            On("S007", why: (g, pi, c) => NeedMine(g, pi, x => x.D.Cafe && x.D.cost <= 3),
               use: (g, pi, c, k) => PickU(g, pi, Mine(g, pi).Where(x => x.D.Cafe && x.D.cost <= 3), "手札に戻す「カフェ」ユニットを選んでください", x => x.dmg + 5 - x.D.cost, x => { if (x != null) { g.Bounce(x); g.Draw(pi, 2); } }),
               cpu: (g, pi, c) => g.P(pi).hand.Count <= 3);
            On("S009", use: (g, pi, c, k) =>
            {
                foreach (var q in new[] { 0, 1 }) foreach (var x in g.P(q).chars.ToList()) g.Destroy(x, "magic");
                g.Check();
                Call(g, pi, d => d.cost <= 5, "コスト5以下のユニット", 2, true, false);
            }, cpu: (g, pi, c) => Foes(g, pi).Sum(x => x.D.cost) >= Mine(g, pi).Sum(x => x.D.cost) + 5);
            On("S010", sysStart: (g, pi, s) =>
            {
                if (s.F("placed") == 0) { s.f["placed"] = 1; }
                s.f["peak"] = s.F("peak") + 1; g.Log($"「ピークタイム」{s.F("peak")}回目：相手の全ユニットに2ダメージ、味方の全ユニットに1ダメージ");
                foreach (var x in Foes(g, pi).ToList()) g.Damage(x, 2, "effect");
                foreach (var x in Mine(g, pi).ToList()) g.Damage(x, 1, "effect");
                if (s.F("peak") >= 3) { g.P(pi).sys.Remove(s); g.P(pi).grave.Add(s); g.Log("「ピークタイム」は3回発動したので墓地に送られた"); }
            }, cpu: (g, pi, c) => Foes(g, pi).Count >= 2 || Mine(g, pi).Count == 0);
            On("S012", summon: (g, pi, x, h, gr) => { Hit(g, pi, Targetable(g, pi), 1, "effect", "カフェリーダー：1ダメージを与える相手ユニットを選んでください", true); g.AddMaxHp(x, 1); });
            On("S041", summon: (g, pi, x, h, gr) => { int n = g.CafeKindsNow(pi) >= 2 ? 2 : 1; Hit(g, pi, Targetable(g, pi), n, "effect", $"コンビアタック：{n}ダメージを与える相手ユニットを選んでください", true); });
            On("S042", summon: (g, pi, x, h, gr) => g.HealMaster(pi, g.CafeKindsNow(pi) > 0 ? 2 : 1));
            On("S043", summon: (g, pi, x, h, gr) =>
            {
                var s = g.P(pi).cost.FirstOrDefault(v => v.used);
                if (g.CafeKindsNow(pi) > 0 && s != null && g.TakeOnce(pi, "カフェキャット")) { s.used = false; g.Log("カフェキャット：使用済みのコストを1回復"); }
            });
            On("S044", use: (g, pi, c, k) => { g.HealMaster(pi, 1); HealOne(g, pi, Mine(g, pi).Where(x => x.D.Cafe && x.dmg > 0), 1, "HPを1回復する「カフェ」ユニットを選んでください"); });
            On("S203", why: (g, pi, c) => NeedMine(g, pi),
               use: (g, pi, c, k) => { bool before = g.CafeKindsNow(pi) > 0; PickU(g, pi, Mine(g, pi), "アタッカーにするユニットを選んでください", x => g.Atk(pi, x) + (x.ready ? 0 : 8), x => { if (x == null) return; x.f["atkJob"] = g.turn; if (!x.ready) { x.ready = true; x.attacks = Math.Max(1, x.attacks); } if (before) g.TempAtk(x, 1, g.turn); g.Log($"「{x.D.name}」がアタッカーになった"); }); },
               cpu: (g, pi, c) => Mine(g, pi).Any(x => !x.ready));
            On("S204", use: (g, pi, c, k) => { SortTop(g, pi, 2); g.Draw(pi, 1); });
            On("S205", use: (g, pi, c, k) => { g.Draw(pi, 1); if (Cnt(g, pi, x => x.D.Cafe) >= 2) g.HealMaster(pi, 2); });
            On("S206", why: (g, pi, c) => g.P(pi).grave.Any(v => v.D.IsChar && v.D.Cafe && v.D.cost <= 2) ? null : "墓地にコスト2以下の「カフェ」ユニットがありません",
               use: (g, pi, c, k) => GraveToHand(g, pi, d => d.IsChar && d.Cafe && d.cost <= 2, "コスト2以下の「カフェ」ユニット", 2));
            On("S207", summon: (g, pi, x, h, gr) => LookTop(g, pi, 2, d => d.CafeMagic, "「カフェ」魔法"));
            On("S209", summon: (g, pi, x, h, gr) =>
            {
                Hit(g, pi, Targetable(g, pi), 3, "effect", "カンナ：3ダメージを与える相手ユニットを選んでください", true);
                Fetch(g, pi, d => d.type == "magic" && Has(d.id), "魔法", then: c => { if (c != null) { c.disc = 2; c.discTurn = g.turn; } });
            });
            On("S210", summon: (g, pi, x, h, gr) => g.HealMaster(pi, 5), unitStart: (g, pi, x) =>
            {
                int hp = g.P(pi).hp; x.f.Remove("eriMode");
                if (hp >= 20) { x.f["eriMode"] = 20; x.f["eriUntil"] = g.turn + 1; g.Log("エリ：HP20以上！ ATK+5・HP+3・守護を得た"); }
                else if (hp >= 15) { x.f["eriMode"] = 15; g.Log("エリ：このターン、相手ユニットを破壊するたびにマスターHPを1回復"); }
                else if (hp <= 5) { g.Log("エリの力で相手マスターに5ダメージ"); g.DamageMaster(1 - pi, 5); }
            });
            On("S211", unitEnd: (g, pi, x) => { if (g.P(pi).healTurn == g.turn && g.P(pi).hand.Count > 0 && g.TakeOnce(pi, "ミナト")) Cycle(g, pi, "ミナト"); });
            On("S213", summon: (g, pi, x, h, gr) =>
                PickC(g, pi, g.P(pi).hand.Where(c => c.D.IsChar), 1, "チヒロ：デッキの下に戻すユニットを選んでください（戻すと2枚引きます）", c => c.D.cost > g.P(pi).cost.Count + 2 ? 5 : 0.5,
                    r => { if (r.Count > 0) { g.P(pi).hand.Remove(r[0]); g.P(pi).deck.Insert(0, r[0]); g.Draw(pi, 2); g.Log("チヒロ：ユニットをデッキの下に戻して2枚引いた"); } }));
            On("S215", summon: (g, pi, x, h, gr) => LookTop(g, pi, 4, d => d.CafeMagic, "「カフェ」魔法", 1, r => LookTop2Unit(g, pi)));
            On("S216", summon: (g, pi, x, h, gr) => { if (g.TakeOnce(pi, "先輩カフェスタッフ")) GraveToHand(g, pi, d => d.CafeMagic && d.cost == 1, "コスト1の「カフェ」魔法"); });
            On("S217", why: (g, pi, c) => NeedMine(g, pi), use: (g, pi, c, k) => BuffOne(g, pi, Mine(g, pi), 1, g.turn, "ATK+1するユニットを選んでください"), cpu: (g, pi, c) => Mine(g, pi).Any(x => x.ready));
            On("S218", why: (g, pi, c) => NeedMine(g, pi), use: (g, pi, c, k) => HealOne(g, pi, Mine(g, pi), 2, "HPを2回復するユニットを選んでください"), cpu: (g, pi, c) => Hurt(g, pi));
            On("S221", unitEnd: (g, pi, x) => { if (x.F("hitUnitTurn") == g.turn) { g.Log("配膳猫 ラテ：手札に戻った"); g.Bounce(x); } });
            On("S222", use: (g, pi, c, k) => g.HealMaster(pi, 2), cpu: (g, pi, c) => g.P(pi).hp <= 18);
            On("S223", why: (g, pi, c) => NeedMine(g, pi),
               use: (g, pi, c, k) => PickU(g, pi, Mine(g, pi), "戦闘ダメージを2減らすユニットを選んでください", x => g.Atk(pi, x) + g.CurHp(pi, x), x => { if (x != null) { x.f["bShield"] = 2; x.f["bShieldUntil"] = g.turn + 1; } }),
               cpu: (g, pi, c) => Mine(g, pi).Count > 0 && Foes(g, pi).Count > 0);
            On("S224", why: (g, pi, c) => NeedFoe(g, pi), use: (g, pi, c, k) => Hit(g, pi, Targetable(g, pi), 2, "magic", "2ダメージを与える相手ユニットを選んでください"));
            On("S225", why: (g, pi, c) => !Mine(g, pi).Any(x => x.D.job == "sorcerer") ? "自分の場にソーサラーがいる時だけ使えます" : NeedFoe(g, pi),
               use: (g, pi, c, k) =>
               {
                   var before = Foes(g, pi).ToList(); bool two = g.CafeKindsNow(pi) >= 2;
                   foreach (var x in before) g.Damage(x, 3, "magic");
                   g.Check();
                   int dead = Math.Min(3, before.Count(x => g.Owner(x) < 0));
                   if (two && dead > 0) { g.Log($"アストラルバースト：相手マスターに{dead}ダメージ"); g.DamageMaster(1 - pi, dead); }
               }, cpu: (g, pi, c) => Foes(g, pi).Count >= 2);
            On("S226", why: (g, pi, c) => NeedMine(g, pi, x => x.D.Cafe),
               use: (g, pi, c, k) => { bool before = g.CafeKindsNow(pi) > 0; PickUs(g, pi, Mine(g, pi).Where(x => x.D.Cafe), 2, "HPを2回復する「カフェ」ユニットを2体まで選んでください", x => x.dmg + g.Atk(pi, x) + 1, l => { foreach (var x in l) { g.Heal(x, 2); if (before) g.TempAtk(x, 2, g.turn); } }); });
            On("S227");
            On("S228", sysStart: (g, pi, s) => { if (Mine(g, pi).Count == 0 && g.TakeOnce(pi, "予約席")) LookTop(g, pi, 3, d => d.IsChar && d.Cafe && d.cost <= 2, "コスト2以下の「カフェ」ユニット"); });
            On("S230", why: (g, pi, c) => !g.P(pi).grave.Any(v => v.D.IsChar && v.D.type != "evolution") ? "墓地にユニットがありません" : null,
               use: (g, pi, c, k) => { Call(g, pi, d => d.type == "character", "ユニット", 1, false, true, null, true, false); if (g.CafeKindsNow(pi) >= 2) g.HealMaster(pi, 3); });
            On("S231", use: (g, pi, c, k) =>
            {
                Fetch(g, pi, d => d.Cafe && (d.type == "magic" || d.IsSys) && Has(d.id), "「カフェ」魔法かシステム", true, true);
                var s = g.P(pi).cost.FirstOrDefault(v => v.used); if (s != null) { s.used = false; g.Log("コストを1回復"); }
            });
            On("S006"); On("S008"); On("S091"); On("S107");

            // ---------- 童話 ----------
            On("S015", why: (g, pi, c) => NeedFoe(g, pi), use: (g, pi, c, k) =>
                PickU(g, pi, Targetable(g, pi), "1ダメージを与える相手ユニットを選んでください", x => KillScore(g, pi, x, 2), x => { if (x == null) return; int b = x.dmg; Src = c.D.name; g.Damage(x, 1, "magic"); Src = null; if (x.dmg > b) x.f["burn"] = 1; }));
            On("S017", why: (g, pi, c) => NeedMine(g, pi), use: (g, pi, c, k) => PickU(g, pi, Mine(g, pi), "氷の盾を張るユニットを選んでください", x => g.Atk(pi, x) + g.CurHp(pi, x), x => { if (x != null) x.f["iceUntil"] = g.turn + 1; }),
               cpu: (g, pi, c) => Foes(g, pi).Any(x => IceRx.IsMatch(x.D.name)));
            On("S018", cpu: (g, pi, c) => Foes(g, pi).Sum(x => g.Atk(1 - pi, x)) >= Mine(g, pi).Sum(x => g.Atk(pi, x)) + 4);
            On("S022", summon: (g, pi, x, h, gr) => HealOne(g, pi, Mine(g, pi).Where(y => y.D.Fairy), OnFieldName(g, pi, "白雪姫") ? 2 : 1, "HPを回復する「童話」ユニットを選んでください"));
            On("S024", summon: (g, pi, x, h, gr) => Hit(g, pi, Targetable(g, pi, y => y.dmg > 0), OnFieldName(g, pi, "赤ずきん") ? 2 : 1, "effect", "森の猟師：ダメージを与える相手ユニットを選んでください"));
            On("S025", summon: (g, pi, x, h, gr) => Call(g, pi, d => d.name.Contains("小人"), "「小人」ユニット", 2, true, true));
            On("S027", sysEnd: (g, pi, s) => { if (g.P(pi).hand.Count <= 1 && g.TakeOnce(pi, "補給の倉庫")) { g.Log("補給の倉庫：カードを1枚引く"); g.Draw(pi, 1); } });
            On("S029", sysStart: (g, pi, s) => Call(g, pi, d => d.name == "小鬼", "「小鬼」", 1, true, true, null, false, false));
            On("S031", summon: (g, pi, x, h, gr) => Fetch(g, pi, d => d.type == "equip", "装備カード", max: 2));
            On("S032", why: (g, pi, c) => NeedFoe(g, pi), use: (g, pi, c, k) =>
            {
                DestroyOne(g, pi, Targetable(g, pi), "破壊する相手ユニットを選んでください", "magic");
                PickU(g, pi, Mine(g, pi), "破壊する自分のユニットを選んでください（「童話 白雪姫」なら破壊されない）", x => x.D.name == "童話 白雪姫" ? 100 : -Strong(g, pi, x),
                    x => { if (x == null) return; if (x.D.name == "童話 白雪姫") { g.Log("白雪姫への破壊は無効になった"); if (OnField(g, pi, "S033")) { x.f["noAtkUntil"] = g.turn + 2; x.f["eShield"] = 3; x.f["eShieldUntil"] = g.turn + 2; } } else g.Destroy(x, "effect"); });
            }, cpu: (g, pi, c) => Foes(g, pi).Any(x => Strong(g, 1 - pi, x) >= 15) && (Mine(g, pi).Count == 0 || Mine(g, pi).Any(x => x.D.name == "童話 白雪姫" || x.D.cost <= 2)));
            Passive("S033");
            On("S037", summon: (g, pi, x, h, gr) =>
            {
                var hs = g.P(pi).hand.Where(c => c.D.name == "童話 ヘンゼル").ToList();
                if (hs.Count > 0 && g.P(pi).chars.Count < Rule.CharMax) PickC(g, pi, hs, 1, "手札の「童話 ヘンゼル」を場に出しますか？", c => 1, r => { foreach (var c in r) { g.P(pi).hand.Remove(c); g.Summon(pi, c, false, false); } });
            });
            On("S036", summon: (g, pi, x, h, gr) => Fetch(g, pi, d => d.name == "童話 グレーテル", "「童話 グレーテル」"));
            On("S038", summon: (g, pi, x, h, gr) => LookTop(g, pi, 4, d => d.IsChar && d.Fairy && d.cost <= 2, "コスト2以下の「童話」ユニット"),
               destroyed: (g, q, x, cause) =>
               {
                   var l = g.P(q).hand.Where(c => c.D.IsChar && c.D.Fairy && c.D.cost == 1).ToList();
                   if (l.Count > 0 && g.TakeOnce(q, "アリス")) PickC(g, q, l, 1, "アリス：場に出すコスト1の「童話」ユニットを選んでください", CardVal, r => { foreach (var c in r) { g.P(q).hand.Remove(c); g.Summon(q, c, false, false); } });
               });
            On("S045", why: (g, pi, c) => NeedFoe(g, pi), use: (g, pi, c, k) =>
            {
                PickU(g, pi, Targetable(g, pi), "ATK-2する相手ユニットを選んでください", x => g.Atk(1 - pi, x), x => { if (x != null) g.TempAtk(x, -2, g.turn + 1); });
                if (OnField(g, pi, "S033")) GraveToHand(g, pi, d => d.id == "S032", "「童話 毒林檎」");
            });
            On("S046", summon: (g, pi, x, h, gr) => SortTop(g, pi, 2));
            On("S047", why: (g, pi, c) => NeedMine(g, pi, x => x.D.Fairy), use: (g, pi, c, k) =>
                PickU(g, pi, Mine(g, pi).Where(x => x.D.Fairy), "HPを1回復する「童話」ユニットを選んでください", x => x.dmg + (x.D.name == "童話 シンデレラ" || x.D.name.Contains("王子様") ? 5 : 0), x => { if (x == null) return; g.Heal(x, 1); if (x.D.name == "童話 シンデレラ" || x.D.name.Contains("王子様")) g.Draw(pi, 1); }));
            On("S049", use: (g, pi, c, k) => LookTop(g, pi, 3, d => d.name.Contains("赤ずきん") || d.name.Contains("オオカミ"), "「赤ずきん」か「オオカミさん」"));
            On("S048", summon: (g, pi, x, h, gr) => GraveToHand(g, pi, d => d.id == "S049", "「童話 森のおつかい」"));
            On("S050", why: (g, pi, c) => g.P(pi).grave.Any(v => v.D.name.StartsWith("童話お供")) ? null : "墓地に「童話お供」のカードがありません",
               use: (g, pi, c, k) => GraveToHand(g, pi, d => d.name.StartsWith("童話お供"), "「童話お供」", 1, r => { if (OnField(g, pi, "S020")) foreach (var v in r) { v.disc = 1; v.discTurn = g.turn; } }));
            On("S051", sysEnd: (g, pi, s) => { if (Fairies(g, pi) >= 2 && g.TakeOnce(pi, "月明かりの舞踏会")) { g.Log("月明かりの舞踏会：カードを1枚引く"); g.Draw(pi, 1); } });
            On("S052", summon: (g, pi, x, h, gr) => { if (OnField(g, pi, "S232") && g.TakeOnce(pi, "ドレスの妖精")) GraveToHand(g, pi, d => d.id == "S023", "「ガラスの靴」"); });
            On("S053", why: (g, pi, c) => NeedMine(g, pi, x => x.id == "S020"), use: (g, pi, c, k) =>
            {
                PickU(g, pi, Mine(g, pi).Where(x => x.id == "S020"), "反撃を受けなくする「童話 桃太郎」を選んでください", x => 1, x => { if (x != null) x.f["noCounter"] = g.turn; });
                if (Mine(g, pi).Where(x => x.D.name.StartsWith("童話お供")).Select(x => x.D.name).Distinct().Count() >= 2) g.Draw(pi, 1);
            });
            On("S054", summon: (g, pi, x, h, gr) => { if (HasSys(g, pi, "S029") && g.TakeOnce(pi, "見張り番")) Call(g, pi, d => d.name == "小鬼", "「小鬼」", 1, false, true); });
            On("S055", sysEnd: (g, pi, s) => { if (OnFieldName(g, pi, "童話お供") && g.TakeOnce(pi, "桃の里")) { g.Log("桃の里：マスターHPを1回復"); g.HealMaster(pi, 1); } });
            On("S056", summon: (g, pi, x, h, gr) => { if (g.TakeOnce(pi, "灯りのグレーテル")) Call(g, pi, d => d.name.Contains("ヘンゼル") && d.cost <= 2, "コスト2以下の「ヘンゼル」", 1, false, true); });
            On("S057", why: (g, pi, c) => g.P(pi).grave.Any(v => v.D.IsChar && v.D.Fairy && v.D.cost <= 2) ? null : "墓地にコスト2以下の「童話」ユニットがありません",
               use: (g, pi, c, k) => PickC(g, pi, g.P(pi).grave.Where(v => v.D.IsChar && v.D.Fairy && v.D.cost <= 2), 1, "デッキの一番上に戻すユニットを選んでください", CardVal, r => { foreach (var v in r) { g.P(pi).grave.Remove(v); g.P(pi).deck.Add(v); g.Log($"「{v.D.name}」をデッキの一番上に戻した"); } }, false));
            On("S058", summon: (g, pi, x, h, gr) => GraveToHand(g, pi, d => d.id == "S057", "「童話 パンくずの道」"));
            On("S059"); On("S085");
            On("S060", sysStart: (g, pi, s) =>
            {
                if (OnFieldName(g, pi, "ヘンゼル") && OnFieldName(g, pi, "グレーテル") && g.TakeOnce(pi, "お菓子の家"))
                    PickU(g, pi, Targetable(g, pi, x => g.Atk(1 - pi, x) <= 3), "お菓子の家：手札に戻す相手ユニット（ATK3以下）を選んでください", x => Strong(g, 1 - pi, x), x => { if (x != null) g.Bounce(x); g.Draw(pi, 1); });
            });
            On("S061", summon: (g, pi, x, h, gr) => GraveToHand(g, pi, d => d.name == "童話 浦島太郎" || d.id == "S073", "「浦島太郎」か「玉手箱」"));
            On("S062", summon: (g, pi, x, h, gr) => PickU(g, pi, Targetable(g, pi, y => y.D.cost <= 4), "手札に戻す相手ユニット（コスト4以下）を選んでください", y => Strong(g, 1 - pi, y), y => { if (y != null) g.Bounce(y); }, true),
               unitEnd: (g, pi, x) => { if (OnField(g, pi, "S063") && g.TakeOnce(pi, "かぐや姫")) { g.Log("かぐや姫は月へ…手札に戻った"); g.Bounce(x); g.Draw(pi, 1); g.HealMaster(pi, 3); } });
            On("S063", summon: (g, pi, x, h, gr) => LookTop(g, pi, 3, d => d.IsChar && d.name.Contains("かぐや姫"), "「かぐや姫」ユニット"));
            On("S066", summon: (g, pi, x, h, gr) => { Fetch(g, pi, d => d.id == "S073", "「童話 玉手箱」"); if (OnFieldName(g, pi, "浦島太郎")) g.HealMaster(pi, 3); });
            On("S067", unitEnd: (g, pi, x) =>
            {
                if (x.eq.Any(e => e.D.name == "童話 恩返しの織物") && g.TakeOnce(pi, "おつう")) { g.Log("おつう：装備を墓地に送り、手札に戻った"); g.Bounce(x); g.Draw(pi, 2); }
            });
            On("S068", summon: (g, pi, x, h, gr) => GraveToHand(g, pi, d => d.id == "S070", "「童話 枯れ木の桜」"));
            On("S070", why: (g, pi, c) => NeedMine(g, pi, x => x.D.Fairy), use: (g, pi, c, k) =>
                PickUs(g, pi, Mine(g, pi).Where(x => x.D.Fairy), 2, "HPを1回復する「童話」ユニットを2体まで選んでください", x => x.dmg + 1, l =>
                {
                    foreach (var x in l) g.Heal(x, 1);
                    if (OnField(g, pi, "S068") && l.Count > 0) BuffOne(g, pi, l, 1, g.turn, "ATK+1するユニットを選んでください");
                }));
            On("S071", summon: (g, pi, x, h, gr) => { g.HealMaster(pi, 3); HealOne(g, pi, Mine(g, pi).Where(y => y.D.Fairy && y.dmg > 0), 3, "HPを3回復する「童話」ユニットを選んでください"); });
            On("S073", why: (g, pi, c) => NeedFoe(g, pi), use: (g, pi, c, paid) =>
            {
                int left = paid;
                void Step() => PickU(g, pi, Targetable(g, pi, x => x.D.cost <= left), $"破壊する相手ユニットを選んでください（残りコスト {left}）", x => Strong(g, 1 - pi, x), x => { if (x == null) return; left -= x.D.cost; g.Destroy(x, "magic"); Step(); }, true);
                Step();
            }, cpu: (g, pi, c) => Foes(g, pi).Any(x => x.D.cost <= g.P(pi).cost.Count && x.D.cost >= 3));
            On("S074", why: (g, pi, c) => NeedFoe(g, pi, x => x.D.cost <= 4 || OnField(g, pi, "S071")), use: (g, pi, c, k) =>
                PickU(g, pi, Targetable(g, pi, x => x.D.cost <= 4 || OnField(g, pi, "S071")), "次のターン攻撃できなくする相手ユニットを選んでください", x => g.Atk(1 - pi, x), x => { if (x != null) x.f["noAtkUntil"] = g.turn + 1; }));
            On("S076", summon: (g, pi, x, h, gr) => { if (OnFieldName(g, pi, "長靴猫")) GraveToHand(g, pi, d => d.type == "equip" && d.cost <= 2, "コスト2以下の装備カード"); });
            On("S078", why: (g, pi, c) => g.P(pi).grave.Any(v => v.D.IsChar && v.D.Fairy && v.D.cost == 1) ? null : "墓地にコスト1の「童話」ユニットがありません",
               use: (g, pi, c, k) => GraveToHand(g, pi, d => d.IsChar && d.Fairy && d.cost == 1, "コスト1の「童話」ユニット"));
            On("S080", summon: (g, pi, x, h, gr) => { if (HasSys(g, pi, "S085")) Hit(g, pi, Targetable(g, pi), 2, "effect", "巨人：2ダメージを与える相手ユニットを選んでください"); });
            On("S082", destroyed: (g, q, x, cause) => { if (g.cur != q && g.TakeOnce(q, "わらの家")) { g.Log("わらの家の長男：カードを1枚引く"); g.Draw(q, 1); } });
            On("S083", summon: (g, pi, x, h, gr) => { if (g.TakeOnce(pi, "木の家")) Call(g, pi, d => d.id == "S082", "「わらの家の長男」", 1, false, true, l => { foreach (var u in l) g.TempAtk(u, 1, g.turn + 1); }); });
            On("S084", summon: (g, pi, x, h, gr) => HealOne(g, pi, Mine(g, pi).Where(y => y != x && y.dmg > 0), 2, "HPを2回復するユニットを選んでください"));
            On("S086", summon: (g, pi, x, h, gr) => { if (h) g.HealMaster(pi, 1); });
            On("S087", summon: (g, pi, x, h, gr) => PeekTop(g, pi));
            On("S088", summon: (g, pi, x, h, gr) =>
            {
                if (!h) return;
                PickC(g, pi, g.P(pi).hand, 1, "渡し守：墓地に送る手札を選んでください（送ると1枚引いてマスターHP1回復）", c => c.D.cost > g.P(pi).cost.Count + 2 ? 3 : -1,
                    r => { if (r.Count > 0) { g.P(pi).hand.Remove(r[0]); g.P(pi).grave.Add(r[0]); g.Draw(pi, 1); g.HealMaster(pi, 1); } });
            });
            On("S090", why: (g, pi, c) => NeedFoe(g, pi), use: (g, pi, c, k) => { DestroyOne(g, pi, Targetable(g, pi), "破壊する相手ユニットを選んでください"); if (g.P(pi).hp <= 10) g.Draw(pi, 1); },
               cpu: (g, pi, c) => Foes(g, pi).Any(x => Strong(g, 1 - pi, x) >= 12));
            On("S093", why: (g, pi, c) => g.CanOnce(pi, "灯りのしおり") ? null : "「灯りのしおり」は1ターンに1回までです", use: (g, pi, c, k) => { g.TakeOnce(pi, "灯りのしおり"); SortTop(g, pi, 2); g.Draw(pi, 1); });
            On("S132", sysEnd: (g, pi, s) => { if (Hurt(g, pi) && g.TakeOnce(pi, "あずまや")) HealOne(g, pi, Mine(g, pi).Where(x => x.dmg > 0), 1, "あずまや：HPを1回復するユニットを選んでください"); });
            On("S232", summon: (g, pi, x, h, gr) =>
            {
                PickS(g, pi, "シンデレラ：効果を選んでください", new[] { "デッキから「ガラスの靴」を手札に", "墓地のコスト3以下の「童話」ユニットを場に出す" },
                    s => s.StartsWith("デッキ") ? (g.P(pi).deck.Any(c => c.id == "S023") ? 2 : 0) : (g.P(pi).grave.Any(c => c.D.IsChar && c.D.Fairy && c.D.cost <= 3) ? 3 : 0),
                    s =>
                    {
                        void After() { if (Fairies(g, pi) >= 2 && Foes(g, pi).Count > 0) PickU(g, pi, Foes(g, pi), "ATK-2する相手ユニットを選んでください", y => g.Atk(1 - pi, y), y => { if (y != null) g.TempAtk(y, -2, g.turn); }); }
                        if (s != null && s.StartsWith("デッキ")) { Fetch(g, pi, d => d.id == "S023", "「ガラスの靴」"); After(); }
                        else Call(g, pi, d => d.Fairy && d.cost <= 3, "コスト3以下の「童話」ユニット", 1, false, true, l => After());
                    });
            });
            On("S233", sysStart: (g, pi, s) =>
            {
                var l = Mine(g, pi).Where(x => x.D.Fairy).ToList(); if (l.Count == 0) return;
                foreach (var x in l) g.Heal(x, 1);
                BuffOne(g, pi, l, 1, g.turn, "ブレーメンの音楽隊：ATK+1する「童話」ユニットを選んでください");
            });
            On("S234", summon: (g, pi, x, h, gr) => PickU(g, pi, Mine(g, pi).Where(y => y.D.Fairy), "犬：HP1回復・ATK+2する「童話」ユニットを選んでください", y => g.Atk(pi, y) + (y.attacks > 0 && y.ready ? 5 : 0), y => { if (y != null) { g.Heal(y, 1); g.TempAtk(y, 2, g.turn); } }));
            On("S108", sysEnd: (g, pi, s) => { if (g.P(pi).handUnitTurn != g.turn && g.P(pi).hp < g.P(pi).maxHp && g.TakeOnce(pi, "焚き火")) { g.Log("街道の焚き火：マスターHPを2回復"); g.HealMaster(pi, 2); } });

            // ---------- 鬼 ----------
            On("S178", summon: (g, pi, x, h, gr) => Fetch(g, pi, d => d.IsChar && d.Oni, "名前に「鬼」を含むユニット"));

            // ---------- 道具・旅・汎用 ----------
            On("S104", why: (g, pi, c) => Targetable(g, pi).Count > 0 || g.P(1 - pi).sys.Count > 0 ? null : "相手の場にユニットもシステムカードもありません", use: (g, pi, c, k) =>
                PickS(g, pi, "天秤の裁定：効果を選んでください", new[] { "相手のユニット1体を破壊", "相手のシステムを2枚まで破壊" },
                    s => s.StartsWith("相手のユニット") ? (Targetable(g, pi).Count > 0 ? 2 + Targetable(g, pi).Max(x => Strong(g, 1 - pi, x)) / 10 : 0) : g.P(1 - pi).sys.Count * 1.5,
                    s => { if (s != null && s.StartsWith("相手のユニット")) DestroyOne(g, pi, Targetable(g, pi), "破壊する相手ユニットを選んでください"); else PickC(g, pi, g.P(1 - pi).sys, 2, "破壊する相手のシステムを2枚まで選んでください", v => 1, r => { foreach (var v in r) BreakSys(g, 1 - pi, v); }); }),
               cpu: (g, pi, c) => Foes(g, pi).Any(x => Strong(g, 1 - pi, x) >= 12) || g.P(1 - pi).sys.Count >= 2);
            On("S111", why: (g, pi, c) => g.P(pi).grave.Any(v => (v.D.type == "equip" && v.D.cost <= 2) || (v.D.type == "item" && v.D.cost <= 1 && Has(v.id))) ? null : "墓地に戻せる装備・アイテムがありません",
               use: (g, pi, c, k) => GraveToHand(g, pi, d => d.type == "equip" && d.cost <= 2, "コスト2以下の装備", 1, r => GraveToHand(g, pi, d => d.type == "item" && d.cost <= 1 && Has(d.id), "コスト1以下のアイテム")));
            On("S112", why: (g, pi, c) => NeedMine(g, pi, x => x.eq.Count > 0), use: (g, pi, c, k) => HealOne(g, pi, Mine(g, pi).Where(x => x.eq.Count > 0), 2, "HPを2回復する装備中のユニットを選んでください"),
               cpu: (g, pi, c) => Mine(g, pi).Any(x => x.eq.Count > 0 && x.dmg > 0));
            On("S113", use: (g, pi, c, k) => { SortTop(g, pi, 3); if (g.P(pi).hand.Count <= 2) g.Draw(pi, 1); });
            On("S114", why: (g, pi, c) => Targetable(g, pi).Count > 0 || g.P(1 - pi).sys.Count > 0 ? null : "相手の場にユニットもシステムカードもありません", use: (g, pi, c, k) =>
                PickS(g, pi, "静かな封印：効果を選んでください", new[] { "相手のユニット1体に4ダメージ", "相手のシステム1枚を破壊して1枚引く" },
                    s => s.StartsWith("相手のユニット") ? (Targetable(g, pi).Count > 0 ? 2 : 0) : (g.P(1 - pi).sys.Count > 0 ? 1.5 : 0),
                    s => { if (s != null && s.StartsWith("相手のユニット")) Hit(g, pi, Targetable(g, pi), 4, "magic", "4ダメージを与える相手ユニットを選んでください"); else PickC(g, pi, g.P(1 - pi).sys, 1, "破壊する相手のシステムを選んでください", v => 1, r => { foreach (var v in r) { BreakSys(g, 1 - pi, v); g.Draw(pi, 1); } }, false); }));
            On("S115", use: (g, pi, c, k) =>
                g.Choose(new Pick { pi = pi, label = "HPを1回復する相手（ユニットかマスター）を選んでください", opts = Mine(g, pi).Cast<object>().Append("自分のマスター").ToList(),
                    score = o => o is Unit u ? u.dmg * 2 : (g.P(pi).maxHp - g.P(pi).hp), then = r => { if (r.Count == 0) return; if (r[0] is Unit u) g.Heal(u, 1); else g.HealMaster(pi, 1); } }),
               cpu: (g, pi, c) => g.P(pi).hp < g.P(pi).maxHp || Hurt(g, pi));
            On("S116", why: (g, pi, c) => NeedFoe(g, pi, x => x.eq.Count > 0), use: (g, pi, c, k) =>
                PickU(g, pi, Targetable(g, pi, x => x.eq.Count > 0), "装備を破壊する相手ユニットを選んでください", x => x.eq.Sum(e => e.D.cost), x =>
                {
                    if (x == null) return;
                    PickC(g, pi, x.eq, 1, "破壊する装備カードを選んでください", e => e.D.cost, r =>
                    {
                        foreach (var e in r) { x.eq.Remove(e); g.P(1 - pi).grave.Add(e); g.Log($"装備「{e.D.name}」を破壊した"); }
                        g.Check();
                        if (r.Count > 0) HealOne(g, pi, Mine(g, pi).Where(y => y.dmg > 0), 1, "HPを1回復するユニットを選んでください");
                    }, false);
                }));
            On("S117", why: (g, pi, c) => NeedFoe(g, pi), use: (g, pi, c, k) => { var l = Foes(g, pi).ToList(); int n = l.Count >= 3 ? 2 : 1; foreach (var x in l) g.Damage(x, n, "magic"); },
               cpu: (g, pi, c) => Foes(g, pi).Count >= 2);
            On("S118", use: (g, pi, c, k) =>
            {
                g.Draw(pi, 2);
                if (g.P(pi).hand.Count >= 5) PickC(g, pi, g.P(pi).hand, 1, "デッキの一番下に置く手札を選んでください", v => -CardVal(v) + (v.D.cost > g.P(pi).cost.Count + 2 ? 10 : 0), r => { foreach (var v in r) { g.P(pi).hand.Remove(v); g.P(pi).deck.Insert(0, v); } }, false);
            });
            On("S119", why: (g, pi, c) => NeedFoe(g, pi), use: (g, pi, c, k) => PickU(g, pi, Targetable(g, pi), "霧をかける相手ユニットを選んでください", x => g.Atk(1 - pi, x), x => { if (x != null) x.f["mistUntil"] = g.turn + 1; }));
            On("S120", why: (g, pi, c) => NeedFoe(g, pi, x => x.D.cost <= 3), use: (g, pi, c, k) => Hit(g, pi, Targetable(g, pi, x => x.D.cost <= 3), 2, "magic", "2ダメージを与える相手ユニット（コスト3以下）を選んでください"));
            On("S121", why: (g, pi, c) => NeedMine(g, pi), use: (g, pi, c, k) => BuffOne(g, pi, Mine(g, pi), 1, g.turn, "ATK+1するユニットを選んでください"), cpu: (g, pi, c) => Mine(g, pi).Any(x => x.ready));
            On("S122", summon: (g, pi, x, h, gr) => PickUs(g, pi, Mine(g, pi).Where(y => y != x), 2, "効果ダメージを3減らすユニットを2体まで選んでください", y => Strong(g, pi, y), l => { foreach (var y in l) { y.f["eShield"] = 3; y.f["eShieldUntil"] = g.turn + 1; } }));
            On("S123", why: (g, pi, c) => NeedFoe(g, pi, x => x.D.cost <= 2), use: (g, pi, c, k) => PickU(g, pi, Targetable(g, pi, x => x.D.cost <= 2), "ATK-1する相手ユニット（コスト2以下）を選んでください", x => g.Atk(1 - pi, x), x => { if (x != null) g.TempAtk(x, -1, g.turn); }),
               cpu: (g, pi, c) => false);
            On("S125", summon: (g, pi, x, h, gr) => { if (g.TakeOnce(pi, "管制官")) GraveToHand(g, pi, d => d.type == "magic" && d.cost <= 3 && Has(d.id), "コスト3以下の魔法"); });
            On("S126", summon: (g, pi, x, h, gr) => { if (Targetable(g, pi, y => y.eq.Count == 0 && y.D.cost <= 2).Count > 0 && g.TakeOnce(pi, "調停役")) PickU(g, pi, Targetable(g, pi, y => y.eq.Count == 0 && y.D.cost <= 2), "手札に戻す相手ユニットを選んでください", y => Strong(g, 1 - pi, y), y => { if (y != null) g.Bounce(y); }, true); });
            On("S127", summon: (g, pi, x, h, gr) => { g.HealMaster(pi, 1); HealOne(g, pi, Mine(g, pi).Where(y => y.dmg > 0), 1, "HPを1回復するユニットを選んでください"); });
            On("S128", summon: (g, pi, x, h, gr) => { if (h) Cycle(g, pi, "鑑定士"); });
            On("S129", summon: (g, pi, x, h, gr) =>
            {
                var pl = g.P(pi); if (!h || pl.deck.Count == 0) return;
                var c = pl.deck[pl.deck.Count - 1]; pl.deck.RemoveAt(pl.deck.Count - 1);
                if (c.D.type == "equip") { pl.hand.Add(c); g.Log($"工房の助手：「{c.D.name}」を手札に加えた"); } else { pl.deck.Insert(0, c); g.Log($"工房の助手：「{c.D.name}」をデッキの下に置いた"); }
            });
            On("S131", summon: (g, pi, x, h, gr) => { if (h) SortTop(g, pi, 2); });
            On("S106", summon: (g, pi, x, h, gr) => g.HealMaster(pi, 2));
            On("S102", summon: (g, pi, x, h, gr) => { if (g.TakeOnce(pi, "ノア")) LookTop(g, pi, 5, d => d.IsChar, "ユニットカード", 1, r => LookTop(g, pi, 4, d => !d.IsChar, "ユニット以外のカード")); });

            // ---------- 時計塔 ----------
            On("S143", why: (g, pi, c) => NeedMine(g, pi, x => x.D.Clock), use: (g, pi, c, k) =>
            {
                HealOne(g, pi, Mine(g, pi).Where(x => x.D.Clock), 3, "HPを3回復する「時計塔」ユニットを選んでください");
                PickC(g, pi, g.P(pi).grave.Where(v => v.D.type == "equip" && v.D.Clock && v.D.cost <= 2), 1, "デッキの一番上に置く「時計塔」装備を選んでください", v => 1, r => { foreach (var v in r) { g.P(pi).grave.Remove(v); g.P(pi).deck.Add(v); } });
            }, cpu: (g, pi, c) => Mine(g, pi).Any(x => x.D.Clock && x.dmg >= 2));
            On("S144", why: (g, pi, c) => g.P(pi).grave.Any(v => v.D.IsChar && v.D.Clock && v.D.cost <= 1) ? null : "墓地にコスト1以下の「時計塔」ユニットがありません",
               use: (g, pi, c, k) => PickC(g, pi, g.P(pi).grave.Where(v => v.D.IsChar && v.D.Clock && v.D.cost <= 1), 1, "デッキの下に置くユニットを選んでください", v => 1, r => { foreach (var v in r) { g.P(pi).grave.Remove(v); g.P(pi).deck.Insert(0, v); g.HealMaster(pi, 1); } }, false));
            On("S146", why: (g, pi, c) => !g.CanOnce(pi, "予備ゼンマイ") ? "「予備ゼンマイ」は1ターンに1回までです" : g.P(pi).cost.Count == 0 ? "コストゾーンにカードがありません" : null,
               use: (g, pi, c, k) => { g.TakeOnce(pi, "予備ゼンマイ"); SendCost(g, pi, 1); g.Draw(pi, 2); }, cpu: (g, pi, c) => g.P(pi).cost.Count >= 5 && g.P(pi).hand.Count <= 3);
            On("S148", why: (g, pi, c) => g.P(1 - pi).sys.Count > 0 ? null : "相手のシステムカードがありません", use: (g, pi, c, k) =>
                PickC(g, pi, g.P(1 - pi).sys, 1, "破壊する相手のシステムを選んでください", v => v.D.cost, r =>
                {
                    foreach (var v in r) BreakSys(g, 1 - pi, v);
                    if (r.Count > 0 && g.CostGoneN(pi) >= 2) Hit(g, pi, Targetable(g, pi), 2, "magic", "2ダメージを与える相手ユニットを選んでください", true);
                }, false));
            On("S152", why: (g, pi, c) => NeedFoe(g, pi, x => x.D.cost <= (g.CostGoneN(pi) > 0 ? 4 : 2)), use: (g, pi, c, k) =>
                Hit(g, pi, Targetable(g, pi, x => x.D.cost <= (g.CostGoneN(pi) > 0 ? 4 : 2)), 2, "magic", "2ダメージを与える相手ユニットを選んでください"));
            On("S153", why: (g, pi, c) => NeedMine(g, pi), use: (g, pi, c, k) =>
                PickU(g, pi, Mine(g, pi), "戦闘ダメージを減らすユニットを選んでください", x => Strong(g, pi, x) + (x.D.Clock ? 5 : 0), x => { if (x != null) { x.f["bShield"] = x.D.Clock ? 2 : 1; x.f["bShieldUntil"] = g.turn + 1; } }),
               cpu: (g, pi, c) => Mine(g, pi).Count > 0 && Foes(g, pi).Count > 0);
            On("S155", why: (g, pi, c) => g.CostGoneN(pi) == 0 ? "このターンにコストゾーンからカードが墓地に送られている時だけ使えます" : NeedFoe(g, pi),
               use: (g, pi, c, k) => PickU(g, pi, Targetable(g, pi), "手札に戻す相手ユニットを選んでください", x => Strong(g, 1 - pi, x), x => { if (x != null) g.Bounce(x); }));
            On("S156", why: (g, pi, c) => !g.CanOnce(pi, "終鐘") ? "「時計塔の終鐘」は1ターンに1回までです" : g.CostGoneN(pi) < 3 ? $"このターンにコストゾーンからカードが3枚以上墓地に送られている必要があります（いま{g.CostGoneN(pi)}枚）" : NeedFoe(g, pi),
               use: (g, pi, c, k) => { g.TakeOnce(pi, "終鐘"); foreach (var x in Foes(g, pi).ToList()) g.Damage(x, 3, "magic"); });
            On("S151", use: (g, pi, c, k) => { var pl = g.P(pi); pl.shieldN = g.CostGoneN(pi) >= 2 ? 4 : 2; pl.shieldUntil = g.turn + 1; g.Log($"反転結界：マスターが次に受けるダメージを{pl.shieldN}減らす"); },
               cpu: (g, pi, c) => g.P(pi).hp <= 10);
            On("S160", summon: (g, pi, x, h, gr) =>
            {
                var l = Targetable(g, pi, y => y.D.cost <= 3);
                if (g.P(pi).cost.Count > 0 && l.Count > 0 && g.CanOnce(pi, "アスラ"))
                    PickU(g, pi, l, "アスラ：コスト1枚を墓地に送って3ダメージを与える相手ユニットを選んでください（選ばなければ使わない）", y => KillScore(g, pi, y, 3) - (g.CurHp(1 - pi, y) <= 3 ? 0 : 100), y => { if (y == null) return; g.TakeOnce(pi, "アスラ"); SendCost(g, pi, 1); g.Damage(y, 3, "effect"); }, true);
            });
            On("S164", summon: (g, pi, x, h, gr) => { if (gr && g.TakeOnce(pi, "ネージュ")) Hit(g, pi, Targetable(g, pi), 2, "effect", "ネージュ：2ダメージを与える相手ユニットを選んでください", true); });
            On("S168", summon: (g, pi, x, h, gr) => { if (g.P(pi).cost.Count <= 3) HealOne(g, pi, Mine(g, pi).Where(y => y != x && y.D.Clock && y.dmg > 0), 1, "HPを1回復する「時計塔」ユニットを選んでください"); });
            On("S170", summon: (g, pi, x, h, gr) => { if (g.CostGoneN(pi) > 0) PickU(g, pi, Targetable(g, pi, y => y.D.cost <= 3), "ATK-1する相手ユニット（コスト3以下）を選んでください", y => g.Atk(1 - pi, y), y => { if (y != null) g.TempAtk(y, -1, g.turn + 1); }, true); });
            On("S173", summon: (g, pi, x, h, gr) => { if (Mine(g, pi).Any(y => y != x && y.D.Clock)) Hit(g, pi, Targetable(g, pi, y => g.CurHp(1 - pi, y) == 1), 1, "effect", "メラ：1ダメージを与える相手ユニット（HP1）を選んでください", true); });
            On("S174", summon: (g, pi, x, h, gr) => Cycle(g, pi, "帳簿係 シオ", c => c.D.Clock));
            On("S176", summon: (g, pi, x, h, gr) => { if (g.P(pi).grave.Any(v => v.D.Clock)) g.HealMaster(pi, 1); });
            On("S181", summon: (g, pi, x, h, gr) => { if (g.P(pi).cost.Count <= 3) g.HealMaster(pi, 2); });
            On("S182", summon: (g, pi, x, h, gr) => PeekTop(g, pi));
            On("S186", summon: (g, pi, x, h, gr) =>
            {
                var pl = g.P(pi); if (!h || pl.deck.Count == 0 || pl.cost.Count >= Rule.CostMax || !g.TakeOnce(pi, "ルシアン")) return;
                var c = pl.deck[pl.deck.Count - 1]; pl.deck.RemoveAt(pl.deck.Count - 1); PutCost(g, pi, c, true); g.Log("ルシアン：デッキの一番上をコストゾーンに置いた");
            });
            On("S189", summon: (g, pi, x, h, gr) => PickC(g, pi, g.P(pi).grave.Where(v => v.D.IsChar && v.D.Clock), 1, "デッキの一番上に戻す「時計塔」ユニットを選んでください", CardVal, r => { foreach (var v in r) { g.P(pi).grave.Remove(v); g.P(pi).deck.Add(v); } }));
            On("S190", summon: (g, pi, x, h, gr) =>
            {
                if (!h || !g.TakeOnce(pi, "イレーネ")) return; int n = 0;
                foreach (var s in g.P(pi).cost) if (s.used && n < 2) { s.used = false; n++; }
                if (n > 0) g.Log($"イレーネ：使用済みのコスト{n}枚を未使用に戻した");
            });
            On("S192", summon: (g, pi, x, h, gr) => PickU(g, pi, Targetable(g, pi, y => y.D.cost <= 2), "次のターン攻撃できなくする相手ユニット（コスト2以下）を選んでください", y => g.Atk(1 - pi, y), y => { if (y != null) y.f["noAtkUntil"] = g.turn + 1; }));
            On("S198", summon: (g, pi, x, h, gr) =>
            {
                if (!g.TakeOnce(pi, "アウレリア")) return;
                PickC(g, pi, g.P(pi).grave, 2, "コストゾーンに置く墓地のカードを2枚まで選んでください", v => 1, r => { foreach (var v in r) if (g.P(pi).grave.Remove(v) && PutCost(g, pi, v, true)) g.HealMaster(pi, 2); });
            });
            On("S199", summon: (g, pi, x, h, gr) =>
            {
                if (g.P(pi).cost.Count == 0 || g.P(1 - pi).sys.Count == 0) return;
                PickC(g, pi, g.P(1 - pi).sys, 1, "ユスティア：コスト1枚を墓地に送って破壊する相手のシステムを選んでください（選ばなければ使わない）", v => v.D.cost, r => { foreach (var v in r) { SendCost(g, pi, 1); BreakSys(g, 1 - pi, v); } });
            });
            On("S200", summon: (g, pi, x, h, gr) =>
            {
                var l = g.P(pi).hand.Where(c => c.D.IsChar && c.D.Clock && c.D.cost <= 3).ToList();
                if (l.Count == 0 || g.P(pi).cost.Count == 0 || g.P(pi).chars.Count >= Rule.CharMax || !g.CanOnce(pi, "ヴァルト")) return;
                PickC(g, pi, l, 1, "ヴァルト：コスト1枚を墓地に送って場に出す「時計塔」ユニットを選んでください（選ばなければ使わない）", CardVal, r => { foreach (var c in r) { g.TakeOnce(pi, "ヴァルト"); SendCost(g, pi, 1); g.P(pi).hand.Remove(c); g.Summon(pi, c, false, false); } });
            });
            On("S201", summon: (g, pi, x, h, gr) =>
            {
                var others = Mine(g, pi).Where(y => y != x && y.D.Clock).ToList();
                if (g.P(pi).cost.Count < 3 || others.Count == 0 || !g.CanOnce(pi, "クロノヴィア")) return;
                PickS(g, pi, "クロノヴィア：コスト3枚を墓地に送って、他の「時計塔」ユニットをATK+2のアタッカーにしますか？", new[] { "使う", "使わない" }, s => s == "使う" ? (others.Count >= 2 ? 1 : 0) : 0.5, s =>
                {
                    if (s != "使う") return; g.TakeOnce(pi, "クロノヴィア"); SendCost(g, pi, 3);
                    foreach (var y in others) { g.TempAtk(y, 2, g.turn); y.f["atkJob"] = g.turn; if (!y.ready) { y.ready = true; y.attacks = Math.Max(1, y.attacks); } }
                });
            });
            On("S202", summon: (g, pi, x, h, gr) =>
            {
                int mx = Math.Min(3, g.P(pi).cost.Count); if (mx == 0 || !g.CanOnce(pi, "レグルス")) return;
                var opts = Enumerable.Range(0, mx + 1).Select(i => i == 0 ? "使わない" : $"{i}枚送って{i}ダメージ").ToArray();
                PickS(g, pi, "レグルス：コストを何枚墓地に送りますか？", opts, s => s == "使わない" ? 0.5 : (g.P(1 - pi).hp <= int.Parse(s.Substring(0, 1)) ? 10 : (s.StartsWith("1") ? 1 : 0)), s =>
                {
                    if (s == null || s == "使わない") return; g.TakeOnce(pi, "レグルス");
                    int k = SendCost(g, pi, int.Parse(s.Substring(0, 1))); g.Log($"レグルス：相手マスターに{k}ダメージ"); g.DamageMaster(1 - pi, k);
                });
            });
            On("S136", sysEnd: (g, pi, s) => { if (g.P(pi).cost.Count <= 3 && Mine(g, pi).Any(x => x.D.Clock && x.dmg > 0) && g.TakeOnce(pi, "夜番詰所")) HealOne(g, pi, Mine(g, pi).Where(x => x.D.Clock && x.dmg > 0), 1, "夜番詰所：HPを1回復する「時計塔」ユニット"); });
            On("S135");

            // ---------- 時計塔（追加） ----------
            On("S028", summon: (g, pi, x, h, gr) => PickU(g, pi, Targetable(g, pi), "赤ずきん：罠にかける相手ユニットを選んでください", y => g.Atk(1 - pi, y) * 2 + (g.CurHp(1 - pi, y) <= 3 ? 10 : 0), y => { if (y != null) { y.f["lure"] = pi + 1; y.f["lureSet"] = g.turn; g.Log($"「{y.D.name}」は赤ずきんの罠にかかった"); } }));
            On("S072", summon: (g, pi, x, h, gr) =>
            {
                var pl = g.P(pi); if (pl.cost.Count < 2 || pl.chars.Count >= Rule.CharMax || !g.CanOnce(pi, "浦島太郎")) return;
                var top2 = pl.cost.OrderByDescending(v => v.used).Take(2).Select(v => v.card).ToList();
                if (!top2.Any(c => c.D.IsChar && c.D.Fairy)) return;
                PickS(g, pi, "浦島太郎：コスト2枚を墓地に送って、その中の「童話」ユニットを場に出しますか？", new[] { "使う", "使わない" }, sel => sel == "使う" ? 1 : 0.5, sel =>
                {
                    if (sel != "使う") return; g.TakeOnce(pi, "浦島太郎");
                    foreach (var v in pl.cost.Where(v => top2.Contains(v.card)).ToList()) { pl.cost.Remove(v); pl.grave.Add(v.card); if (pl.costGoneTurn != g.turn) { pl.costGoneTurn = g.turn; pl.costGone.Clear(); } pl.costGone.Add(v.card); }
                    CostSent(g, pi, 2);
                    PickC(g, pi, top2.Where(c => c.D.IsChar && c.D.Fairy), 1, "場に出す「童話」ユニットを選んでください", CardVal, r => { foreach (var c in r) { pl.grave.Remove(c); g.Summon(pi, c, false, false); } }, false);
                });
            });
            On("S075", why: (g, pi, c) => g.P(pi).hand.Any(v => v != c && v.D.type == "equip") ? null : "手札に装備カードがありません", use: (g, pi, c, k) =>
                PickC(g, pi, g.P(pi).hand.Where(v => v.D.type == "equip"), 1, "デッキの下に戻す装備カードを選んでください", v => -v.D.cost, r =>
                { foreach (var v in r) { g.P(pi).hand.Remove(v); g.P(pi).deck.Insert(0, v); Fetch(g, pi, d => d.name.Contains("長靴猫"), "「長靴猫」"); } }), cpu: (g, pi, c) => false);
            On("S095", why: (g, pi, c) => g.P(pi).cost.Count == 0 ? "コストゾーンにカードがありません" : NeedFoe(g, pi), use: (g, pi, c, k) =>
            {
                int mx = Math.Min(3, Math.Min(g.P(pi).cost.Count, Targetable(g, pi).Count));
                var opts = Enumerable.Range(1, mx).Select(i => $"{i}枚送って{i}体まで戻す").ToArray();
                PickS(g, pi, "十二刻反転：コストを何枚墓地に送りますか？", opts, sel => sel.StartsWith(mx.ToString()) ? 1 : 0, sel =>
                {
                    int n = SendCost(g, pi, int.Parse(sel.Substring(0, 1)));
                    PickUs(g, pi, Targetable(g, pi), n, $"手札に戻す相手ユニットを{n}体まで選んでください", y => Strong(g, 1 - pi, y), l => { foreach (var y in l) g.Bounce(y); });
                });
            }, cpu: (g, pi, c) => Foes(g, pi).Count >= 2 && Foes(g, pi).Sum(x => x.D.cost) >= 8);
            On("S096", actWhy: (g, pi, s) => !g.CanOnce(pi, "零時機関") ? "このターンはもう発動しました" : g.P(pi).cost.Count < 2 ? "コストゾーンのカードが2枚必要です" : null,
               act: (g, pi, s) => { g.TakeOnce(pi, "零時機関"); SendCost(g, pi, 2); g.P(pi).once["零時割引"] = g.turn; g.Log("零時機関：次の「時計塔」カードのコストが4下がる"); },
               cpu: (g, pi, s) => s.D.IsSys ? g.P(pi).hand.Any(h => h.D.Clock && h.D.cost >= 5 && g.CostOf(pi, h) > g.P(pi).Available && h.D.cost - 4 <= g.P(pi).Available) : true);
            On("S137", actWhy: (g, pi, s) => !g.CanOnce(pi, "時喰いの時計塔") ? "このターンはもう発動しました" : g.P(pi).cost.Count < 3 ? "コストゾーンのカードが3枚必要です" : !g.P(pi).grave.Any(v => v.D.type == "character") ? "墓地にユニットがありません" : g.P(pi).chars.Count >= Rule.CharMax ? "場がいっぱいです" : null,
               act: (g, pi, s) => { g.TakeOnce(pi, "時喰いの時計塔"); SendCost(g, pi, 3); Call(g, pi, d => d.type == "character", "墓地のユニット", 1, false, true, null, false, false); },
               cpu: (g, pi, s) => s.D.IsSys ? g.P(pi).grave.Any(v => v.D.type == "character" && v.D.cost >= 5) && g.P(pi).cost.Count >= 6 : true);
            On("S099", summon: (g, pi, x, h, gr) =>
            {
                if (!g.TakeOnce(pi, "ファルネ")) return;
                LookTop(g, pi, 5, d => d.Clock, "「時計塔」カード", 1, r =>
                {
                    var pl = g.P(pi); var c = pl.deck.Take(4).FirstOrDefault(v => v.D.Clock);   // 残り（デッキの下に置いたもの）から1枚をコストへ
                    if (c != null && pl.cost.Count < Rule.CostMax) { pl.deck.Remove(c); PutCost(g, pi, c, true); g.Log($"ファルネ：「{c.D.name}」をコストゾーンに置いた"); }
                });
            });
            On("S101", sysEnd: (g, pi, s) =>
            {
                var pl = g.P(pi); if (pl.cost.Count > 3 || g.CostGoneN(pi) == 0) return;
                var l = pl.costGone.Where(v => v.D.Clock && pl.grave.Contains(v)).ToList();
                if (l.Count > 0 && g.TakeOnce(pi, "修繕区画")) PickC(g, pi, l, 1, "修繕区画：コストゾーンに戻すカードを選んでください", v => 1, r => { foreach (var v in r) { pl.grave.Remove(v); PutCost(g, pi, v, true); } });
            });
            On("S134", sysEnd: (g, pi, s) =>
            {
                if (g.CostGoneN(pi) < 2 || !g.TakeOnce(pi, "天文観測室")) return;
                int hurt = Mine(g, pi).Where(x => x.D.Clock).Sum(x => Math.Min(2, x.dmg));
                PickS(g, pi, "天文観測室：効果を選んでください", new[] { "カードを2枚引く", "「時計塔」ユニットすべてのHPを2回復" }, sel => sel.StartsWith("カード") ? 3 : hurt, sel =>
                { if (sel != null && sel.StartsWith("カード")) g.Draw(pi, 2); else foreach (var x in Mine(g, pi).Where(x => x.D.Clock)) g.Heal(x, 2); });
            });
            On("S142", why: (g, pi, c) => !g.CanOnce(pi, "交換歯車") ? "1ターンに1回までです" : GoneIn(g, pi, d => d.Clock).Count == 0 ? "このターンにコストゾーンから墓地に送られた「時計塔」カードがありません" : null,
               use: (g, pi, c, k) => { g.TakeOnce(pi, "交換歯車"); PickC(g, pi, GoneIn(g, pi, d => d.Clock), 1, "手札に戻すカードを選んでください", CardVal, r => { foreach (var v in r) { g.P(pi).grave.Remove(v); g.P(pi).hand.Add(v); } }, false); });
            On("S145", use: (g, pi, c, k) => SortTop(g, pi, g.P(pi).cost.Count <= 3 ? 3 : 2), cpu: (g, pi, c) => false);
            On("S149", why: (g, pi, c) => Targetable(g, pi, x => x.dmg > 0).Count > 0 || g.P(pi).grave.Any(v => v.D.IsChar && v.D.Clock && v.D.cost <= 3) ? null : "使える効果がありません", use: (g, pi, c, k) =>
            {
                void One() => DestroyOne(g, pi, Targetable(g, pi, x => x.dmg > 0), "破壊する相手ユニット（HPが減っている）を選んでください");
                void Two() => GraveToHand(g, pi, d => d.IsChar && d.Clock && d.cost <= 3, "コスト3以下の「時計塔」ユニット", 2);
                if (g.CostGoneN(pi) >= 2) { One(); Two(); return; }
                PickS(g, pi, "最後の一秒：効果を選んでください", new[] { "HPが減っている相手ユニットを破壊", "墓地の「時計塔」ユニットを2枚まで手札に" },
                    sel => sel.StartsWith("HP") ? (Targetable(g, pi, x => x.dmg > 0).Count > 0 ? 2 : 0) : 1, sel => { if (sel != null && sel.StartsWith("HP")) One(); else Two(); });
            });
            On("S150", why: (g, pi, c) => GoneIn(g, pi, d => true).Count == 0 ? "このターンにコストゾーンから墓地に送られたカードがありません" : null,
               use: (g, pi, c, k) => PickC(g, pi, GoneIn(g, pi, d => true), 1, "デッキの一番上に置くカードを選んでください", CardVal, r => { foreach (var v in r) { g.P(pi).grave.Remove(v); g.P(pi).deck.Add(v); g.Draw(pi, 1); } }, false));
            On("S154", use: (g, pi, c, k) =>
            {
                var pl = g.P(pi); var top = pl.deck.Skip(Math.Max(0, pl.deck.Count - 3)).ToList();
                PickC(g, pi, top.Where(v => v.D.Clock), 1, "墓地に送る「時計塔」カードを選んでください", v => 1, r => { foreach (var v in r) { pl.deck.Remove(v); pl.grave.Add(v); g.Log($"「{v.D.name}」を墓地に送った"); } SortTop(g, pi, 2); });
            }, cpu: (g, pi, c) => false);
            On("S157", summon: (g, pi, x, h, gr) =>
            {
                if (g.CostGoneN(pi) < 3 || !g.TakeOnce(pi, "オルフェ")) return;
                PickS(g, pi, "オルフェ：効果を選んでください", new[] { "相手のユニット1体を破壊", "墓地のコスト3以下の「時計塔」ユニットを場に出す" },
                    sel => sel.StartsWith("相手") ? (Targetable(g, pi).Count > 0 ? 2 : 0) : 1, sel =>
                    { if (sel != null && sel.StartsWith("相手")) DestroyOne(g, pi, Targetable(g, pi), "破壊する相手ユニットを選んでください", "effect"); else Call(g, pi, d => d.Clock && d.cost <= 3, "コスト3以下の「時計塔」ユニット", 1, false, true); });
            });
            On("S158", summon: (g, pi, x, h, gr) => { if (g.TakeOnce(pi, "セト")) GraveToHand(g, pi, d => d.Clock && (d.type == "equip" || d.type == "item") && d.cost <= 3, "コスト3以下の「時計塔」装備かアイテム", 1, r => { if (gr && r.Count > 0) g.Draw(pi, 1); }); });
            On("S159", unitEnd: (g, pi, x) =>
            {
                var pl = g.P(pi); if (pl.cost.Count > 3) return;
                var c = pl.grave.Where(v => v.D.Clock).OrderByDescending(v => v.D.cost).FirstOrDefault();
                if (c != null && g.TakeOnce(pi, "ガーネット")) { pl.grave.Remove(c); pl.deck.Insert(0, c); g.Heal(x, 2); g.Log("ガーネット：墓地の「時計塔」カードをデッキの下に置き、HPを2回復"); }
            });
            On("S162", summon: (g, pi, x, h, gr) => LookTop(g, pi, 3, d => d.Clock && (d.type == "equip" || d.IsSys), "「時計塔」の装備かシステム"));
            On("S165", summon: (g, pi, x, h, gr) => { if (g.CostGoneN(pi) > 0) { x.f["eShield"] = 2; x.f["eShieldUntil"] = g.turn + 1; } });
            On("S166", summon: (g, pi, x, h, gr) => PickC(g, pi, GoneIn(g, pi, d => true), 1, "デッキの下に置くカードを選んでください（置くとマスターHP1回復）", v => 1, r => { foreach (var v in r) { g.P(pi).grave.Remove(v); g.P(pi).deck.Insert(0, v); g.HealMaster(pi, 1); } }));
            On("S180", unitEnd: (g, pi, x) =>
            {
                var pl = g.P(pi); var l = GoneIn(g, pi, d => true); if (l.Count == 0 || pl.cost.Count >= Rule.CostMax || !g.TakeOnce(pi, "リネット")) return;
                PickC(g, pi, l, 1, "リネット：コストゾーンに戻すカードを選んでください", v => 1, r => { foreach (var v in r) { pl.grave.Remove(v); PutCost(g, pi, v, true); } });
            });
            On("S191", summon: (g, pi, x, h, gr) =>
            {
                var pl = g.P(pi); var slot = pl.cost.FirstOrDefault(v => v.used); if (slot == null || pl.hand.Count == 0) return;
                PickC(g, pi, pl.hand, 1, $"タルト：コストゾーンの「{slot.card.D.name}」と入れ替える手札を選んでください", v => v.D.cost > pl.cost.Count + 2 ? 3 : (slot.card.D.cost <= pl.cost.Count ? 0.5 : -1), r =>
                { foreach (var v in r) { pl.hand.Remove(v); pl.hand.Add(slot.card); slot.card = v; slot.used = true; g.Log("タルト：コストゾーンのカードと手札を入れ替えた"); } });
            });
            On("S196", summon: (g, pi, x, h, gr) => { if (gr && g.TakeOnce(pi, "エルネ")) GraveToHand(g, pi, d => d.type == "magic" && d.Clock && Has(d.id), "「時計塔」魔法"); });

            // ---------- 進化 ----------
            On("S001", summon: (g, pi, x, h, gr) => Raila(g, pi, x));
            On("S002", summon: (g, pi, x, h, gr) => Raila(g, pi, x));
            On("S019", summon: (g, pi, x, h, gr) =>
            {
                if (!g.TakeOnce(pi, "新人カフェスタッフ")) return;
                void Free() { var t = g.P(pi).hand.FirstOrDefault(c => c.id == "S147"); if (t != null) { t.disc = 99; t.discTurn = g.turn; g.Log("「タイムカード」のコストがこのターン0になった"); } }
                Fetch(g, pi, d => d.id == "S147", "「タイムカード」", true, true, c => Free());
            });
            On("S147", why: (g, pi, c) => !Mine(g, pi).Any(x => x.id == "S019") ? "自分の場に「新人カフェスタッフ」がいません" : !g.P(pi).evo.Any(e => e.id == "S013") ? "進化デッキに「先輩カフェスタッフ アナ」がありません" : null,
               use: (g, pi, c, k) => PickU(g, pi, Mine(g, pi).Where(x => x.id == "S019"), "進化させる「新人カフェスタッフ」を選んでください", x => 1, x =>
               {
                   if (x == null) return; var e = g.P(pi).evo.FirstOrDefault(v => v.id == "S013"); if (e == null) return;
                   int at = Mine(g, pi).IndexOf(x); g.ToGrave(x); g.EvoSummon(pi, e, at);
               }));
            On("S013", summon: (g, pi, x, h, gr) =>
            {
                if (!g.TakeOnce(pi, "先輩アナ")) return;
                g.Draw(pi, 1);
                Fetch(g, pi, d => d.CafeMagic && d.cost == 1 && Has(d.id), "コスト1の「カフェ」魔法", true, true);
            }, uactName: "リーダー アナに進化（コスト3）",
               uactWhy: (g, pi, x) => !g.P(pi).evo.Any(e => e.id == "S014") ? "進化デッキに「リーダー アナ」がありません" : !g.CanOnce(pi, "先輩アナ進化") ? "このターンはもう使いました"
                   : g.P(pi).cafeTurn != g.turn ? "このターンに「カフェ」魔法を使う必要があります" : g.P(pi).Available < 3 ? $"コストが足りません（必要 3／使用可能 {g.P(pi).Available}）" : null,
               uact: (g, pi, x) =>
               {
                   g.TakeOnce(pi, "先輩アナ進化"); g.Pay(pi, 3);
                   int at = Mine(g, pi).IndexOf(x); g.ToGrave(x);
                   var e = g.P(pi).evo.First(v => v.id == "S014"); var y = g.EvoSummon(pi, e, at); if (y != null) y.ready = false;
               }, cpu: (g, pi, c) => true);
            On("S014", summon: (g, pi, x, h, gr) =>
                Call(g, pi, d => d.type == "character" && d.Cafe && (d.cost == 1 || d.cost == 2), "墓地のコスト1か2の「カフェ」ユニット", 1, false, true, l => { if (g.cur == pi && g.P(pi).cafeTurn == g.turn) AnnaRally(g, pi); }));
            On("S035", uactName: "プリンセスの力を使う",
               uactWhy: (g, pi, x) => !g.CanOnce(pi, "プリンセス") ? "このターンはもう使いました" : null,
               uact: (g, pi, x) => { g.TakeOnce(pi, "プリンセス"); g.Log("「プリンセス シンデレラ」の効果を使う"); Princess(g, pi, 2, new List<string>()); }, cpu: (g, pi, c) => true);
            On("S026", summon: (g, pi, x, h, gr) => { foreach (var y in Mine(g, pi).Where(y => y.D.Fairy)) { g.AddMaxHp(y, 3); g.AddAtk(y, 2); } });
            On("S094", why: (g, pi, c) => !g.CanOnce(pi, "星刻懐中時計") ? "「星刻懐中時計」は1ターンに1回までです" : !g.P(pi).cost.Any(v => v.used) ? "コストゾーンに使用済みのカードがありません" : null,
               use: (g, pi, c, k) =>
               {
                   g.TakeOnce(pi, "星刻懐中時計"); var pl = g.P(pi);
                   int mx = Math.Min(2, pl.cost.Count(v => v.used));
                   bool canEvo = Mine(g, pi).Any(x => x.id == "S100") && pl.evo.Any(e => e.id == "S169");
                   var opts = Enumerable.Range(1, mx).Select(i => $"使用済みを{i}枚送る" + (i == 2 && canEvo ? "（イグナートが進化）" : "")).ToArray();
                   PickS(g, pi, "星刻懐中時計：使用済みのコストを何枚墓地に送りますか？", opts, o => o.StartsWith("使用済みを2") ? (canEvo ? 3 : 2) : 1, o =>
                   {
                       int want = o != null && o.StartsWith("使用済みを2") ? 2 : 1, n = 0;
                       for (int i = 0; i < want; i++) { var s = pl.cost.FirstOrDefault(v => v.used); if (s == null) break; pl.cost.Remove(s); pl.grave.Add(s.card); if (pl.costGoneTurn != g.turn) { pl.costGoneTurn = g.turn; pl.costGone.Clear(); } pl.costGone.Add(s.card); n++; }
                       if (n > 0) { g.Log($"使用済みのコスト{n}枚を墓地に送った"); CostSent(g, pi, n); }
                       for (int i = 0; i < n && pl.deck.Count > 0 && pl.cost.Count < Rule.CostMax; i++) { var top = pl.deck[pl.deck.Count - 1]; pl.deck.RemoveAt(pl.deck.Count - 1); PutCost(g, pi, top, true); }
                       if (n > 0) g.Log($"デッキの上から{n}枚をコストゾーンに使用済みで置いた");
                       g.Draw(pi, 1);
                       if (n >= 2)
                       {
                           var kn = Mine(g, pi).FirstOrDefault(x => x.id == "S100"); var e = pl.evo.FirstOrDefault(v => v.id == "S169");
                           if (kn != null && e != null) { int at = Mine(g, pi).IndexOf(kn); g.ToGrave(kn); g.EvoSummon(pi, e, at); }
                       }
                   });
               }, cpu: (g, pi, c) => g.P(pi).cost.Count(v => v.used) >= 2 && (Mine(g, pi).Any(x => x.id == "S100") || g.P(pi).hand.Count <= 3));
            Passive("S169", "S098", "S193");
        }

        /// <summary>リーダー アナ：「カフェ」魔法を使った自分のターンに1回、「カフェ」ユニット2体までをATK+4のアタッカーに</summary>
        static void AnnaRally(Game g, int pi)
        {
            if (!OnField(g, pi, "S014") || g.CafeKindsNow(pi) == 0 && g.P(pi).cafeTurn != g.turn || !Mine(g, pi).Any(x => x.D.Cafe) || !g.TakeOnce(pi, "リーダーアナ")) return;
            PickUs(g, pi, Mine(g, pi).Where(x => x.D.Cafe), 2, "リーダー アナ：ATK+4のアタッカーにする「カフェ」ユニットを2体まで選んでください", x => g.Atk(pi, x) + (x.ready ? 0 : 4) + 1, l =>
            {
                foreach (var x in l) { g.TempAtk(x, 4, g.turn); x.f["atkJob"] = g.turn; if (!x.ready) { x.ready = true; x.attacks = Math.Max(1, x.attacks); } g.Log($"リーダー アナ：「{x.D.name}」がATK+4のアタッカーになった"); }
            });
        }
        /// <summary>カフェシスター ライラ：自分の「カフェ」ユニット1体を墓地に送り、その進化カードを進化デッキから出す（なければ2枚引く）</summary>
        static void Raila(Game g, int pi, Unit self)
        {
            var l = Mine(g, pi).Where(x => x != self && x.D.Cafe).ToList();
            if (l.Count == 0) { g.Log("ライラ：墓地に送れる「カフェ」ユニットがいないため、効果は不発"); return; }
            PickU(g, pi, l, "ライラ：墓地に送る「カフェ」ユニットを選んでください", x => (g.P(pi).evo.Any(e => e.D.from.Contains(x.id)) ? 20 : 0) - Strong(g, pi, x), x =>
            {
                if (x == null) return;
                var id = x.id; g.ToGrave(x);
                var e = g.P(pi).evo.Where(v => v.D.from.Contains(id)).OrderByDescending(v => v.D.atk + v.D.hp).FirstOrDefault();
                if (e != null) g.EvoSummon(pi, e);
                else { g.Log("進化デッキに対応する進化カードがないため、カードを2枚引く"); g.Draw(pi, 2); }
            });
        }
        /// <summary>プリンセス シンデレラ：4つから2つ選んで使う</summary>
        static void Princess(Game g, int pi, int left, List<string> done)
        {
            if (left <= 0) return;
            var pl = g.P(pi);
            var opts = new List<string>();
            if (!done.Contains("1") && Targetable(g, pi).Count > 0) opts.Add("① 相手の場のユニット1体を破壊");
            if (!done.Contains("2") && pl.chars.Count < Rule.CharMax && pl.grave.Any(c => c.D.type == "character" && c.D.Fairy)) opts.Add("② 墓地の「童話」ユニット1枚を場に出す");
            if (!done.Contains("3")) opts.Add("③ マスターのHPを5回復");
            if (!done.Contains("4") && pl.deck.Any(c => c.D.Fairy)) opts.Add("④ デッキから「童話」カード1枚を手札に");
            if (opts.Count == 0) return;
            PickS(g, pi, $"プリンセス シンデレラ：効果を選んでください（あと{left}つ）", opts.ToArray(), o =>
                o[0] == '①' ? (Targetable(g, pi).Count > 0 ? 3 + Targetable(g, pi).Max(x => Strong(g, 1 - pi, x)) / 10 : 0) : o[0] == '②' ? 2.5 : o[0] == '③' ? (pl.maxHp - pl.hp) / 3.0 : 1.5, o =>
            {
                if (o == null) return;
                void Next() => Princess(g, pi, left - 1, done.Append(o[0] == '①' ? "1" : o[0] == '②' ? "2" : o[0] == '③' ? "3" : "4").ToList());
                if (o[0] == '①') { DestroyOne(g, pi, Targetable(g, pi), "破壊する相手ユニットを選んでください", "effect"); Next(); }
                else if (o[0] == '②') Call(g, pi, d => d.type == "character" && d.Fairy, "墓地の「童話」ユニット", 1, false, true, l => Next(), false, false);
                else if (o[0] == '③') { g.HealMaster(pi, 5); Next(); }
                else Fetch(g, pi, d => d.Fairy, "「童話」カード", then: c => Next());
            });
        }

        /// <summary>このターンにコストゾーンから墓地に送られて、まだ墓地にあるカード</summary>
        static List<Card> GoneIn(Game g, int pi, Func<CardDef, bool> f) => g.CostGoneN(pi) == 0 ? new List<Card>() : g.P(pi).costGone.Where(v => g.P(pi).grave.Contains(v) && f(v.D)).ToList();

        /// <summary>仕入れ係 ユーノの2つめ（「カフェ」ユニット）</summary>
        static void LookTop2Unit(Game g, int pi) => LookTop(g, pi, 3, d => d.IsChar && d.Cafe, "「カフェ」ユニット");
    }
}

// ワールドマップ（セレネス王国／物語の世界）と町（宿屋・道具屋・武具屋・買取）。ブラウザ版の rpgWorldHTML / rpgTownHTML と同じ
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Sereness
{
    public partial class App
    {
        class WSpot { public string key, nm, town, d, mark; public bool story; public float x, y; public int area; }
        static readonly WSpot[] WSpots =
        {
            new WSpot { key = "port", nm = "港町ルミナリス", x = 25, y = 76, area = 1, d = "海に面したにぎやかな港町。冒険はここから続く街道で始まる。" },
            new WSpot { key = "forest", nm = "精霊の森", x = 12, y = 44, area = 2, d = "精霊が住むといわれる深い森。道に迷いやすい。" },
            new WSpot { key = "grant", nm = "機械都市グラント", x = 50, y = 43, area = 3, d = "機械技術で発展した工業都市。止まったままの古い時計塔がそびえている。" },
            new WSpot { key = "ruins", nm = "古代遺跡", x = 89, y = 45, area = 4, d = "鬼が住みついた古い遺跡。地下には洞窟が広がっている。" },
            new WSpot { key = "capital", nm = "セレネス王都", x = 20, y = 15, town = "capital", d = "セレネス王国の都。宿屋・道具屋・武具屋がそろっている。冒険の準備はここで。" },
            new WSpot { key = "snow", nm = "氷牙の雪原", x = 63, y = 12, area = 5, d = "一年中雪に閉ざされた雪原。白銀の魔物と、氷の女王が眠るという。" },
            new WSpot { key = "observ", nm = "星降りの天文台", x = 40, y = 23, area = 17, mark = "★", d = "星を観測するための古い天文台。ある夜から、ここだけ星が見えなくなったという。（推奨Lv.25）" },
            new WSpot { key = "tower", nm = "黒の塔", x = 91, y = 14, area = 7, d = "不気味な魔力を放つ黒い塔。闇の魔力に魅入られた魔導士たちが住みついている。" },
            new WSpot { key = "corr", nm = "無限の回廊", x = 64, y = 60, area = Inf.Id, mark = "∞", d = "どこまでも続く不思議な回廊。奥へ進むほど魔物が強くなる。どこまで行けるか挑戦しよう。（やりこみ）" },
            new WSpot { key = "desert", nm = "陽炎の砂漠", x = 83, y = 72, area = 6, d = "熱風が吹き荒れる砂漠。砂の下には、今も動き続ける古代の機械兵が眠っている。" },
            new WSpot { key = "library", story = true, nm = "図書館", x = 51, y = 57, town = "library", d = "物語の世界の入口。宿屋と道具屋があり、セレネス王国へ戻る扉もここにある。" },
            new WSpot { key = "academy", story = true, nm = "セレネス学園", x = 51, y = 36, town = "academy", d = "物語の世界に建つ不思議な学園。武具屋と買取所がある。" },
            new WSpot { key = "cind", story = true, nm = "シンデレラの広場", x = 15, y = 54, area = 8, d = "ガラスの靴が輝く舞踏会の広場。12時の鐘が鳴りやまない。" },
            new WSpot { key = "hood", story = true, nm = "赤ずきんの森", x = 88, y = 33, area = 9, d = "おばあさんの家へ続く森。オオカミの気配がする。" },
            new WSpot { key = "candy", story = true, nm = "お菓子の家の森", x = 53, y = 15, area = 10, d = "甘い香りのお菓子の家。魔女が子どもたちを待っている。" },
            new WSpot { key = "bean", story = true, nm = "雲上の豆の木", x = 16, y = 10, area = 11, d = "雲の上まで伸びた豆の木。てっぺんには巨人の城がある。" },
            new WSpot { key = "isle", story = true, nm = "宝島の入り江", x = 86, y = 54, area = 12, d = "海賊船が泊まる入り江。洞窟の奥に宝が眠っている。" },
            new WSpot { key = "ryugu", story = true, nm = "海底の竜宮城", x = 85, y = 72, area = 13, d = "海の底にきらめく竜宮城。帰り道を忘れてしまうほど美しい。" },
            new WSpot { key = "rapun", story = true, nm = "塔の上の居城", x = 13, y = 35, area = 14, d = "長い髪の姫が住むという高い塔。月の光がよく見える。" },
            new WSpot { key = "iceq", story = true, nm = "氷の女王の城", x = 85, y = 14, area = 15, d = "すべてを凍らせる女王の城。凍りついた姫が眠っている。" },
            new WSpot { key = "wonder", story = true, nm = "不思議の国の庭園", x = 23, y = 73, area = 16, d = "トランプとバラの庭園。物語の世界でいちばん奥深い場所。" },
        };
        static readonly Dictionary<string, (string nm, string img, string[] tabs)> Towns = new Dictionary<string, (string, string, string[])>
        {
            { "capital", ("セレネス王都", "S231", new[] { "inn", "shop", "gacha", "forge", "sell" }) },
            { "library", ("図書館", "S091", new[] { "inn", "shop" }) },
            { "academy", ("セレネス学園", "S228", new[] { "gacha", "forge", "sell" }) },
        };
        bool wStory; string wSel; Vector2 wScroll; bool wQuest;
        string townKey = "capital", townTab; string townMsgT, townMsg; Vector2 townScroll;

        static int AreaIndex(int id) => Db.Areas.FindIndex(a => J.I(a, "id") == id);
        static bool StoryOpen => Dungeon.Rec(7).first;

        // ---- ワールドマップ ----
        void WorldGUI()
        {
            float W = Ui.W, H = Ui.H;
            bool story = wStory && StoryOpen;
            var WS = WSpots.Where(w => w.story == story).ToArray();
            var cleared = Dungeon.Cleared; Inf.Apply();
            var sel = WS.FirstOrDefault(w => w.key == wSel) ?? WS.FirstOrDefault(w => w.area > 0 && Dungeon.Open(w.area) && !cleared.Contains(w.area)) ?? WS[0];
            if (talkCheck && dgAreaMsg == null && !TalkOn) { talkCheck = false; TalkStart(Talk.Check(story ? "story" : "kingdom")); }
            bool modal = dgPickA >= 0 || dgAreaMsg != null || dgItems || wQuest || TalkOn;
            Ui.Block = modal;
            Ui.Fill(new Rect(0, 0, W, H), new Color(0.05f, 0.04f, 0.1f));
            TopBar("カードバトルRPG", "title");
            Ui.Text(new Rect(300, 12, 300, 30), cleared.Contains(1) ? "自由探索" : "チュートリアル：はじまりの街道へ", 13, Ui.Gold2, TextAnchor.MiddleLeft, false);
            CoinChip(new Rect(W - 150, 10, 140, 30));
            if (StoryOpen)
            {
                if (Ui.Button(new Rect(W - 470, 10, 150, 30), "セレネス王国", 12, !story ? new Color(0.62f, 0.32f, 0.85f) : new Color(0.25f, 0.22f, 0.35f))) { wStory = false; wSel = null; }
                if (Ui.Button(new Rect(W - 314, 10, 150, 30), "物語の世界", 12, story ? new Color(0.62f, 0.32f, 0.85f) : new Color(0.25f, 0.22f, 0.35f))) { wStory = true; wSel = null; wScroll = Vector2.zero; talkCheck = true; }
            }
            // 地図
            var mr = new Rect(10, 52, W * 0.63f, H - 62);
            Ui.Fill(mr, new Color(0, 0, 0, 0.4f));
            var tex = Img.Get(story ? "rpg/world3.jpg" : "rpg/world2.jpg");
            Rect map; bool scroll = story;
            if (!story) { float ar = 1199f / 878f; float mw = Mathf.Min(mr.width, mr.height * ar), mh = mw / ar; map = new Rect(mr.x + (mr.width - mw) / 2, mr.y + (mr.height - mh) / 2, mw, mh); }
            else { float mw = mr.width - 16, mh = mw * 1244f / 874f; map = new Rect(0, 0, mw, mh); wScroll = Ui.Scroll(mr, wScroll, new Rect(0, 0, mw, mh)); }
            if (tex != null) GUI.DrawTexture(map, tex, ScaleMode.StretchToFill);
            float sw = story ? 0.30f : 0.20f, sh = story ? 0.10f : 0.17f;
            foreach (var w in WS)
            {
                var r = new Rect(map.x + map.width * (w.x / 100f - sw / 2), map.y + map.height * (w.y / 100f - sh / 2), map.width * sw, map.height * sh);
                bool open = w.town != null || Dungeon.Open(w.area), cl = w.area > 0 && cleared.Contains(w.area);
                if (w == sel)
                {
                    float p = 0.5f + 0.5f * Mathf.Sin(Time.time * 4);
                    Ui.Box(r, new Color(1f, 0.9f, 0.55f, 0.12f + 0.1f * p), Ui.Gold2, 2.5f);
                    Ui.Text(new Rect(r.center.x - 10, r.y - 22 - 4 * p, 20, 22), "▼", 18, Ui.Gold2, TextAnchor.MiddleCenter, false);
                }
                if (w.mark != null) { var lr = new Rect(r.center.x - 70, r.center.y - 12, 140, 24); Ui.Box(lr, new Color(0.05f, 0.08f, 0.24f, 0.9f), Ui.Gold, 1.5f); Ui.Text(lr, w.mark + " " + w.nm, 11, Color.white, TextAnchor.MiddleCenter, false); }
                if (!open) { var lr = new Rect(r.center.x - 30, r.yMax - 22, 60, 20); Ui.Fill(lr, new Color(0, 0, 0, 0.7f)); Ui.Text(lr, "未解放", 11, new Color(1, 1, 1, 0.8f), TextAnchor.MiddleCenter, false); }
                else if (cl) { var lr = new Rect(r.center.x - 30, r.yMax - 22, 60, 20); Ui.Fill(lr, new Color(0.1f, 0.4f, 0.25f, 0.85f)); Ui.Text(lr, "CLEAR", 11, Color.white, TextAnchor.MiddleCenter, false); }
                if (!modal && Ui.Hit(r)) { wSel = w.key; Sfx.Play("click"); }
            }
            if (scroll) GUI.EndScrollView();
            // 右の説明
            float px = mr.xMax + 10, pw = W - px - 10, y = 52;
            var A = sel.area > 0 ? Db.Areas[AreaIndex(sel.area)] : null;
            var th = new Rect(px, y, pw, Mathf.Min(150, H * 0.28f));
            Ui.Box(th, new Color(0.12f, 0.08f, 0.2f), Ui.Gold, 1.5f);
            Ui.Cover(new Rect(th.x + 2, th.y + 2, th.width - 4, th.height - 4), Img.Card(A != null ? J.S(A, "bg") : Towns[sel.town].img));
            y = th.yMax + 8;
            Ui.Text(new Rect(px, y, pw, 26), "◆ " + sel.nm, 17, Ui.Gold2, TextAnchor.MiddleLeft); y += 28;
            if (A != null) { Ui.Text(new Rect(px, y, pw, 20), J.S(A, "name") + "（" + J.S(A, "tier") + "）", 12, Color.white, TextAnchor.MiddleLeft, false); y += 22; }
            Ui.Text(new Rect(px, y, pw, 58), sel.d, 12, new Color(1, 1, 1, 0.85f)); y += 60;
            if (A != null)
            {
                int pl = Party.Members.Select(id => Party.Get(id).lv).DefaultIfEmpty(1).Max(), rl = Dungeon.RecLv(A, 0);
                Ui.Text(new Rect(px, y, pw, 22), $"推奨レベル <b>Lv.{rl}</b>　<size=11>（パーティ最高 Lv.{pl}）</size>", 13, pl < rl ? new Color(1f, 0.55f, 0.55f) : new Color(0.7f, 1f, 0.8f), TextAnchor.MiddleLeft, false); y += 26;
            }
            var gr = new Rect(px, y, pw, 46);
            if (sel.town != null) { if (Ui.Button(gr, sel.nm + "に入る ▶", 15, new Color(0.62f, 0.32f, 0.85f))) TownEnter(sel.town); }
            else if (Dungeon.Open(sel.area)) { if (Ui.Button(gr, J.S(A, "name") + "へ行く ▶", 15, new Color(0.62f, 0.32f, 0.85f))) dgPickA = AreaIndex(sel.area); }
            else Ui.Text(gr, sel.area >= 8 && sel.area <= 16 ? "黒の塔をクリアすると行けます" : "チュートリアル（港町の「はじまりの街道」）をクリアすると行けます", 12, new Color(1, 1, 1, 0.6f), TextAnchor.MiddleCenter);
            // 下のボタン
            float bw = (pw - 18) / 4, by = H - 50;
            if (Ui.Button(new Rect(px, by, bw, 40), "パーティ", 13, new Color(0.3f, 0.3f, 0.45f))) Go("rpgparty");
            if (Ui.Button(new Rect(px + (bw + 6), by, bw, 40), "キャラ", 13, new Color(0.3f, 0.3f, 0.45f))) Go("rpgchar");
            if (Ui.Button(new Rect(px + (bw + 6) * 2, by, bw, 40), "アイテム", 13, new Color(0.2f, 0.4f, 0.3f))) dgItems = true;
            if (Ui.Button(new Rect(px + (bw + 6) * 3, by, bw, 40), "クエスト", 13, new Color(0.45f, 0.3f, 0.2f))) wQuest = true;
            Ui.Text(new Rect(px, by - 22, pw, 20), $"やくそう{Party.Herb}・上やくそう{Party.HHerb}・脱出の羽{Party.Esc}・装備{Party.Gear.Count + Party.Eq.Values.Sum()}", 10, new Color(1, 1, 1, 0.6f), TextAnchor.MiddleLeft, false);
            Ui.Block = false;
            if (dgPickA >= 0) DgPickGUI();
            else if (dgAreaMsg != null)
            {
                Dialog(out var inner, "全滅…");
                Ui.Text(new Rect(inner.x, inner.y, inner.width, inner.height - 56), dgAreaMsg, 14, Color.white);
                if (Ui.Button(new Rect(inner.x, inner.yMax - 46, inner.width, 42), "OK", 15)) dgAreaMsg = null;
            }
            else if (dgItems) DgItemsGUI();
            else if (wQuest) QuestGUI(cleared);
            TalkGUI();
        }

        void QuestGUI(List<int> cleared)
        {
            Dialog(out var inner, "クエスト");
            var rows = WSpots.Where(w => w.area > 0).ToList(); float rh = 40;
            popScroll = Ui.Scroll(new Rect(inner.x, inner.y, inner.width, inner.height - 50), popScroll, new Rect(0, 0, inner.width - 18, (rows.Count + 3) * rh));
            float y = 0;
            void Row(string tag, Color tc, string nm, string sub, bool on)
            {
                var r = new Rect(0, y, inner.width - 18, rh - 4);
                Ui.Fill(r, new Color(1, 1, 1, on ? 0.06f : 0.02f));
                var tr = new Rect(r.x + 4, r.y + 7, 64, r.height - 14); Ui.Fill(tr, tc); Ui.Text(tr, tag, 10, Color.white, TextAnchor.MiddleCenter, false);
                Ui.Text(new Rect(r.x + 76, r.y + 1, r.width - 80, 18), nm, 12, on ? Color.white : new Color(1, 1, 1, 0.5f), TextAnchor.MiddleLeft, false);
                Ui.Text(new Rect(r.x + 76, r.y + 18, r.width - 80, 16), sub, 9, new Color(1, 1, 1, 0.6f), TextAnchor.MiddleLeft, false);
                y += rh;
            }
            foreach (var w in rows)
            {
                var A = Db.Areas[AreaIndex(w.area)]; bool o = Dungeon.Open(w.area), c = cleared.Contains(w.area); var rc = Dungeon.Rec(w.area);
                Row(c ? "CLEAR" : o ? "挑戦中" : "未解放", c ? new Color(0.15f, 0.5f, 0.3f) : o ? new Color(0.55f, 0.35f, 0.15f) : new Color(0.25f, 0.25f, 0.3f), J.S(A, "name"),
                    w.nm + "・" + J.S(A, "kind") + (rc.first ? $"　クリア {rc.Total}回・難易度 {Dungeon.Diffs[rc.open].nm}まで解放" : ""), o);
            }
            foreach (var (id, nm, hint, done) in new[] { ("liz", "怪盗と秘密の宝物", "ダンジョンの隠し部屋で…", "リゼットが仲間になった"), ("lum", "止まった時計と忘れられた少女", "時計塔の上層階で…", "ルミナが仲間になった"), ("stella", "星が消えた夜", "星降りの天文台で…（推奨Lv.25）", "ステラが仲間になった") })
            { bool j = Party.Joined.Contains(id); Row("仲間", new Color(0.4f, 0.25f, 0.6f), nm, j ? done : hint, j); }
            GUI.EndScrollView();
            if (Ui.Button(new Rect(inner.x, inner.yMax - 42, inner.width, 38), "閉じる", 13, new Color(0.3f, 0.3f, 0.4f))) wQuest = false;
        }

        // ---- 町 ----
        void TownEnter(string key) { townKey = Towns.ContainsKey(key) ? key : "capital"; townTab = null; townMsg = null; Go("town"); TalkStart(Talk.Find("town", 0, townKey)); }

        static int GearPrice(Gear g) => Forge.Price(g);

        void TownGUI()
        {
            float W = Ui.W, H = Ui.H; var T = Towns[townKey];
            var tab = T.tabs.Contains(townTab) ? townTab : T.tabs[0];
            Ui.Fill(new Rect(0, 0, W, H), new Color(0.06f, 0.04f, 0.1f));
            Ui.Block = townMsg != null || TalkOn;
            TopBar(T.nm, "areas");
            CoinChip(new Rect(W - 150, 10, 140, 30));
            var hero = new Rect(10, 52, W * 0.36f, H - 62);
            Ui.Box(hero, new Color(0.12f, 0.08f, 0.2f), Ui.Gold, 1.5f);
            Ui.Cover(new Rect(hero.x + 2, hero.y + 2, hero.width - 4, hero.height - 4), Img.Card(T.img));
            Ui.Fill(new Rect(hero.x + 2, hero.yMax - 50, hero.width - 4, 48), new Color(0, 0, 0, 0.55f));
            Ui.Text(new Rect(hero.x + 12, hero.yMax - 50, hero.width - 24, 48), T.nm, 22, Ui.Gold2, TextAnchor.MiddleLeft);
            float px = hero.xMax + 14, pw = W - px - 12, y = 56;
            var tabs = new Dictionary<string, string> { { "inn", "宿屋" }, { "shop", "道具屋" }, { "gacha", "武具屋" }, { "forge", "鍛冶屋" }, { "sell", "買取" } };
            float tw = Mathf.Min(150, (pw - 8 * (T.tabs.Length - 1)) / T.tabs.Length);
            for (int i = 0; i < T.tabs.Length; i++)
            {
                var k = T.tabs[i];
                if (Ui.Button(new Rect(px + i * (tw + 8), y, tw, 38), tabs[k], 14, k == tab ? new Color(0.62f, 0.32f, 0.85f) : new Color(0.25f, 0.22f, 0.35f))) { townTab = k; townScroll = Vector2.zero; }
            }
            y += 50;
            var body = new Rect(px, y, pw, H - y - 12);
            Ui.Box(body, new Color(0.1f, 0.07f, 0.17f, 0.95f), new Color(Ui.Gold.r, Ui.Gold.g, Ui.Gold.b, 0.5f), 1);
            var bi = new Rect(body.x + 14, body.y + 12, body.width - 28, body.height - 24);
            if (tab == "inn")
            {
                Ui.Text(new Rect(bi.x, bi.y, bi.width, 30), "「旅のお方、ゆっくり休んでいってくださいね」", 14, Color.white);
                float ry = bi.y + 40;
                foreach (var id in Party.Members) { var c = Party.Get(id); var s = Party.StatOf(id); Ui.Text(new Rect(bi.x, ry, bi.width, 22), $"{Db.Chars[id].name} Lv.{c.lv}　HP {c.hp}/{s.hp}　気力 {c.ki}/{Party.KiMax}", 12, new Color(1, 1, 1, 0.8f), TextAnchor.MiddleLeft, false); ry += 24; }
                if (Ui.Button(new Rect(bi.x, ry + 16, Mathf.Min(360, bi.width), 60), "泊まる（100コイン）\n<size=11>全員のHPと気力が全回復</size>", 15, new Color(0.62f, 0.32f, 0.85f), Party.Coins >= 100))
                {
                    Party.Coins -= 100; Party.HealAll(); foreach (var id in Party.Joined) Party.Get(id).ki = Party.KiMax;
                    Sfx.Play("fx"); TownMsg("宿屋", "ぐっすり眠った。全員のHPと気力が全回復した！");
                }
            }
            else if (tab == "shop")
            {
                var items = new[] { ("やくそう", "HPを40回復", 50, Party.Herb), ("上やくそう", "HPを120回復", 150, Party.HHerb), ("脱出の羽", "ダンジョンの入口へ戻る", 300, Party.Esc) };
                float ry = bi.y;
                for (int i = 0; i < items.Length; i++)
                {
                    var (nm, d, pr, have) = items[i]; var r = new Rect(bi.x, ry, bi.width, 56);
                    Ui.Fill(r, new Color(1, 1, 1, 0.05f));
                    Ui.Text(new Rect(r.x + 12, r.y + 6, r.width - 160, 24), nm, 15, Color.white, TextAnchor.MiddleLeft, false);
                    Ui.Text(new Rect(r.x + 12, r.y + 30, r.width - 160, 20), $"{d}・所持 {have}", 11, new Color(1, 1, 1, 0.7f), TextAnchor.MiddleLeft, false);
                    if (Ui.Button(new Rect(r.xMax - 140, r.y + 9, 130, 38), $"{pr}コイン", 13, new Color(0.2f, 0.45f, 0.3f), Party.Coins >= pr))
                    { Party.Coins -= pr; if (i == 0) Party.Herb++; else if (i == 1) Party.HHerb++; else Party.Esc++; }
                    ry += 64;
                }
            }
            else if (tab == "gacha")
            {
                Ui.Text(new Rect(bi.x, bi.y, bi.width, 30), "「掘り出し物の装備箱だよ！ 何が出るかはお楽しみ！」", 14, Color.white);
                var boxes = new[] { ("装備箱", "ランダム装備1個（R以上確定）", 600, 1), ("豪華装備箱", "ランダム装備1個（SR以上確定・URは出ません）", 2500, 2) };
                float ry = bi.y + 40;
                foreach (var (nm, d, pr, k) in boxes)
                {
                    var r = new Rect(bi.x, ry, bi.width, 60); Ui.Fill(r, new Color(1, 1, 1, 0.05f));
                    Ui.Text(new Rect(r.x + 12, r.y + 6, r.width - 160, 26), nm, 16, Color.white, TextAnchor.MiddleLeft, false);
                    Ui.Text(new Rect(r.x + 12, r.y + 32, r.width - 160, 22), d, 11, new Color(1, 1, 1, 0.7f), TextAnchor.MiddleLeft, false);
                    if (Ui.Button(new Rect(r.xMax - 140, r.y + 11, 130, 38), $"{pr}コイン", 13, new Color(0.62f, 0.32f, 0.85f), Party.Coins >= pr))
                    {
                        Party.Coins -= pr; var g = Dungeon.BuyBox(k, Dungeon.Cleared.Count);
                        Sfx.Play(Dungeon.RarIndex(g.rar) >= 3 ? "ur" : "fx"); TownMsg(nm, $"<color=#{ColorHex(Dungeon.RarColor(g.rar))}>[{g.rar}] {g.nm}</color>\n<size=12>{Dungeon.GearStat(g)}</size>\nを手に入れた！");
                    }
                    ry += 68;
                }
            }
            else if (tab == "forge") ForgeGUI(bi);
            else
            {
                var list = Party.Gear.Values.Where(g => !Party.InUse(g.uid)).OrderByDescending(g => Dungeon.RarIndex(g.rar)).ThenByDescending(g => g.ilv).ToList();
                if (Ui.Button(new Rect(bi.x, bi.y, 180, 34), "Nをまとめて売る", 12, new Color(0.45f, 0.3f, 0.2f))) SellBulk(new[] { "N" });
                if (Ui.Button(new Rect(bi.x + 188, bi.y, 200, 34), "N・Rをまとめて売る", 12, new Color(0.45f, 0.3f, 0.2f))) SellBulk(new[] { "N", "R" });
                var lr = new Rect(bi.x, bi.y + 44, bi.width, bi.height - 44); float rh = 46;
                if (list.Count == 0) Ui.Text(lr, "売れる装備がありません（装備中のものは売れません）", 13, new Color(1, 1, 1, 0.6f), TextAnchor.MiddleCenter);
                townScroll = Ui.Scroll(lr, townScroll, new Rect(0, 0, lr.width - 18, list.Count * rh));
                int first = Mathf.Max(0, (int)(townScroll.y / rh) - 1), last = Mathf.Min(list.Count, first + (int)(lr.height / rh) + 3);
                for (int i = first; i < last; i++)
                {
                    var g = list[i]; var r = new Rect(0, i * rh, lr.width - 18, rh - 4); Ui.Fill(r, new Color(1, 1, 1, 0.05f));
                    Ui.Text(new Rect(r.x + 10, r.y + 2, r.width - 150, 22), $"[{g.rar}] {g.Nm}", 13, Dungeon.RarColor(g.rar), TextAnchor.MiddleLeft, false);
                    Ui.Text(new Rect(r.x + 10, r.y + 22, r.width - 150, 18), Dungeon.GearStat(g), 10, new Color(1, 1, 1, 0.7f), TextAnchor.MiddleLeft, false);
                    if (Ui.Button(new Rect(r.xMax - 132, r.y + 6, 126, 30), $"{GearPrice(g)}で売る", 11, new Color(0.45f, 0.3f, 0.2f))) { Party.Coins += GearPrice(g); Party.Gear.Remove(g.uid); }
                }
                GUI.EndScrollView();
            }
            Ui.Block = false;
            if (townMsg != null)
            {
                Dialog(out var inner, townMsgT);
                Ui.Text(new Rect(inner.x, inner.y + 10, inner.width, inner.height - 66), townMsg, 15, Color.white, TextAnchor.UpperCenter);
                if (Ui.Button(new Rect(inner.x, inner.yMax - 46, inner.width, 42), "OK", 15)) townMsg = null;
            }
            TalkGUI();
        }
        void TownMsg(string t, string s) { townMsgT = t; townMsg = s; }
        static string ColorHex(Color c) => ((int)(c.r * 255)).ToString("x2") + ((int)(c.g * 255)).ToString("x2") + ((int)(c.b * 255)).ToString("x2");
        void SellBulk(string[] rars)
        {
            int n = 0, c = 0;
            foreach (var g in Party.Gear.Values.Where(g => rars.Contains(g.rar) && !Party.InUse(g.uid)).ToList()) { c += GearPrice(g); n++; Party.Gear.Remove(g.uid); }
            Party.Coins += c; TownMsg("買取", $"{n}個の装備を売って、{c}コインを手に入れた！");
        }
    }
}

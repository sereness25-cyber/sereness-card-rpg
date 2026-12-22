// 対戦中の「できごと」への反応：効果音・効果発動／ドローの演出・キャラのセリフ（ストーリー）
using System.Collections.Generic;
using System.Linq;
using Sereness.Tcg;
using UnityEngine;

namespace Sereness
{
    public partial class App
    {
        class FxA { public string kind, title, id; public int pi; public List<string> ids; }
        readonly Queue<FxA> fxQ = new Queue<FxA>(); FxA fxCur; float fxT, fxDur;
        // ストーリーの対戦（null なら普通の対戦）
        string tStMe, tStOp; int tStRound, tStAttempt;
        class Bub { public int who; public string name, text; public Texture2D img; public int pri; public float until; }
        Bub tBub; readonly HashSet<string> tSaid = new HashSet<string>(); readonly Dictionary<string, int> tLineT = new Dictionary<string, int>(); readonly int[] tHpSeen = new int[2];
        float SpeedK => speed >= 3 ? 0.4f : speed == 2 ? 0.55f : 1f;

        void TcgFxReset(Game g)
        {
            fxQ.Clear(); fxCur = null; tBub = null; tSaid.Clear(); tLineT.Clear(); tStMe = tStOp = null;
            tHpSeen[0] = g.P(0).hp; tHpSeen[1] = g.P(1).hp;
            g.OnEvent = TcgEvent;
        }
        /// <summary>ストーリーの対戦にする（キャラのセリフが出る）</summary>
        void TcgStory(string me, string op, int round, int attempt) { tStMe = me; tStOp = op; tStRound = round; tStAttempt = attempt; }

        void TcgEvent(string type, int pi, string id, string title)
        {
            var g = tg; if (g == null) return;
            // 効果音
            if (type == "draw" && pi == 0) Sfx.Play("draw");
            else if (type == "fx") Sfx.Play("fx");
            else if (type == "hit") Sfx.Play("hit");
            // 演出
            if (Options.Anim && (type == "draw" || type == "fx"))
            {
                fxQ.Enqueue(new FxA { kind = type, pi = pi, id = id, title = title, ids = type == "draw" ? id.Split(',').ToList() : null });
                while (fxQ.Count > 5) fxQ.Dequeue();
            }
            LineHook(type, pi, id);
        }

        // ---- 演出 ----
        void FxGUI(float fx, float fw)
        {
            if (fxCur == null) { if (fxQ.Count == 0) return; fxCur = fxQ.Dequeue(); fxDur = (fxCur.kind == "draw" ? 0.95f : 1.25f) * SpeedK; fxT = 0; }
            fxT += Time.deltaTime;
            if (fxT >= fxDur) { fxCur = null; return; }
            var a = fxCur; var g = tg; float W = Ui.W, H = Ui.H;
            float alpha = Mathf.Clamp01(Mathf.Min(fxT / 0.12f, (fxDur - fxT) / 0.15f));
            var o = GUI.color; GUI.color = new Color(1, 1, 1, alpha);
            string who = a.pi == 0 ? "あなた" : g.P(1).name;
            Color accent = a.pi == 0 ? new Color(0.35f, 0.6f, 1f) : new Color(1f, 0.4f, 0.45f);
            if (a.kind == "draw")
            {
                int n = Mathf.Min(5, a.ids.Count); float ch = H * 0.34f, cw = ch / 1.45f, gap = 8;
                float tw = n * cw + (n - 1) * gap, x0 = fx + fw / 2 - tw / 2, y0 = H / 2 - ch / 2 + 10;
                var box = new Rect(x0 - 16, y0 - 42, tw + 32, ch + 58);
                Ui.Box(box, new Color(0.06f, 0.03f, 0.12f, 0.88f), accent, 2);
                Ui.Text(new Rect(box.x + 12, box.y + 6, box.width - 24, 26), $"<size=11>{who}</size>　{a.title}　<size=11>{a.ids.Count}枚</size>", 16, Color.white, TextAnchor.MiddleLeft, false);
                for (int i = 0; i < n; i++)
                {
                    float rise = Mathf.Clamp01((fxT - i * 0.06f) / 0.2f);
                    var r = new Rect(x0 + i * (cw + gap), y0 + (1 - rise) * 20, cw, ch);
                    if (a.pi == 0) DrawCard(r, CardDef.Of(a.ids[i]));
                    else { Ui.Box(r, new Color(0.22f, 0.12f, 0.36f), Ui.Gold, 2); Ui.Text(r, "？", 30, new Color(1, 1, 1, 0.5f), TextAnchor.MiddleCenter, false); }
                }
            }
            else
            {
                var d = CardDef.Of(a.id); if (d == null) { GUI.color = o; fxCur = null; return; }
                float ch = H * 0.46f, cw = ch / 1.45f, tw = cw + 230;
                var box = new Rect(fx + fw / 2 - tw / 2 - 12, H / 2 - ch / 2 - 12, tw + 24, ch + 24);
                Ui.Box(box, new Color(0.06f, 0.03f, 0.12f, 0.9f), accent, 2);
                float pop = 0.9f + 0.1f * Mathf.Clamp01(fxT / 0.18f);
                var cr = new Rect(box.x + 12 + cw * (1 - pop) / 2, box.y + 12 + ch * (1 - pop) / 2, cw * pop, ch * pop);
                DrawCard(cr, d, null, a.pi, false, true);
                float tx = box.x + 24 + cw;
                Ui.Text(new Rect(tx, box.y + ch / 2 - 50, 220, 20), who, 12, accent, TextAnchor.MiddleLeft, false);
                Ui.Text(new Rect(tx, box.y + ch / 2 - 28, 220, 34), a.title, 20, Ui.Gold2, TextAnchor.MiddleLeft);
                Ui.Text(new Rect(tx, box.y + ch / 2 + 8, 220, 48), d.name, 14, Color.white);
            }
            GUI.color = o;
        }

        // ---- セリフ（ブラウザ版の tnSay / tnLineHook / tnBattleLines） ----
        static readonly Dictionary<string, int> LinePri = new Dictionary<string, int>
        { { "stolen", 8 }, { "revive", 8 }, { "chain", 7 }, { "hp1", 10 }, { "hold", 8 }, { "card", 7 }, { "start", 9 }, { "hello", 9 }, { "again", 9 }, { "pinch", 8 }, { "finish", 8 }, { "bighit", 7 }, { "lost", 6 }, { "attack", 4 }, { "magic", 4 }, { "equip", 4 }, { "guard", 4 }, { "summon", 3 }, { "buff", 3 }, { "myturn", 2 }, { "end", 1 } };
        string Speaker(int pi) { if (tStMe == null) return null; var c = pi == 0 ? tStMe : tStOp; return TnStory.HasLines(c) ? c : null; }
        string Other(int pi) => tStMe == null ? null : pi == 0 ? tStOp : tStMe;
        bool LinesOn => tStMe != null && Options.Lines && tg != null && tg.phase != "mulligan";

        void Say(int pi, string key, bool force = false)
        {
            var cid = Speaker(pi); if (cid == null || !LinesOn) return;
            var text = TnStory.Line(cid, key, Other(pi), out var ex, out var used); if (text == null) return;
            string k0 = key.Split('_')[0]; int pri = LinePri.TryGetValue(key, out var p1) ? p1 : LinePri.TryGetValue(k0, out var p2) ? p2 : 0;
            if (!force && tLineT.TryGetValue(used, out var t) && t == tg.turn) return;     // 同じ種類は1ターンに1回
            if (!force && tBub != null && Time.time < tBub.until && pri <= tBub.pri) return;   // 大事なセリフを上書きしない
            tLineT[used] = tg.turn;
            tBub = new Bub { who = pi, name = TnName(cid), text = text, img = TnImg(cid, ex), pri = pri, until = Time.time + 2.6f };
        }
        void SayRaw(string k, int pi, string cid, string text)
        {
            if (!LinesOn || tSaid.Contains(k) || string.IsNullOrEmpty(text)) return; tSaid.Add(k);
            tBub = new Bub { who = pi, name = TnName(cid), text = text, img = TnImg(cid), pri = 9, until = Time.time + 2.8f };
        }
        void Once(string k, int pi, string key) { if (tSaid.Contains(k)) return; tSaid.Add(k); Say(pi, key, true); }

        void LineHook(string type, int pi, string id)
        {
            if (!LinesOn || (Speaker(0) == null && Speaker(1) == null)) return;
            var g = tg; var sp = Speaker(pi); var d = id != null && !id.Contains(",") ? CardDef.Of(id) : null;
            if (sp != null && d != null && (type == "summon" || type == "play") && TnStory.Line(sp, "card_" + id, null, out _, out _) != null) { Say(pi, "card_" + id, true); return; }   // カード別
            if (type == "turn" && g.P(pi).hp == 1) { Say(pi, "hp1", true); return; }
            if (type == "turn" && g.turn > 1) Say(pi, "myturn");
            else if (type == "end") Say(pi, "end");
            else if (type == "summon" && d != null) Say(pi, d.job == "defender" ? "guard" : "summon");
            else if (type == "attack") Say(pi, "attack");
            else if (type == "play" && d != null) { if (d.type == "magic" || d.type == "item") Say(pi, "magic"); else if (d.type == "equip") Say(pi, "equip"); }
            else if (type == "lost") Say(pi, "lost");
            if (type == "revive") Say(1 - pi, "revive", true);
            if (type == "summon" && d != null && d.job == "supporter" && !tSaid.Contains("chain" + pi) && g.P(pi).chars.Count >= 3) { tSaid.Add("chain" + pi); Say(1 - pi, "chain", true); }
        }

        /// <summary>毎フレーム：あいさつ・ピンチなど。吹き出しも描く</summary>
        void LinesGUI(float fx, float fw)
        {
            var g = tg; if (!LinesOn) return;
            if (g.turn >= 1 && g.status == "playing")
            {
                string VsKey(int pi, string other) => TnStory.Line(Speaker(pi), "vs", other, out _, out var u) != null && u != "vs" ? "vs" : null;
                if (Speaker(1) != null) Once("start", 1, VsKey(1, tStMe) ?? (tStAttempt > 1 ? "again" : tStRound == 0 ? "hello" : "start"));
                else if (Speaker(0) != null) Once("start", 0, VsKey(0, tStOp) ?? (tStAttempt > 1 && tStRound == 0 ? "again" : tStRound == 0 ? "hello" : "start"));
                else SayRaw("start", 1, tStOp, TnStory.ToneLine(tStOp, "start"));
                for (int pi = 0; pi < 2; pi++)
                {
                    var sp = Speaker(pi);
                    if (sp != null && g.P(pi).hp <= 5) Once("pinch" + pi, pi, "pinch");
                    if (sp != null && g.P(1 - pi).hp <= 5) Once("finish" + pi, pi, "finish");
                    if (sp != null && g.P(pi).hp <= tHpSeen[pi] - 5) Say(pi, "bighit", true);
                    if (g.P(pi).hp != tHpSeen[pi] && (g.P(pi).hp < tHpSeen[pi] - 4 || g.P(pi).hp > tHpSeen[pi])) tHpSeen[pi] = g.P(pi).hp;
                }
                if (Speaker(1) == null && g.P(1).hp <= 8) SayRaw("opinch", 1, tStOp, TnStory.ToneLine(tStOp, "pinch"));
                if (Speaker(0) == null && g.P(0).hp <= 8) SayRaw("mpinch", 0, tStMe, TnStory.ToneLine(tStMe, "pinch"));
            }
            var b = tBub; if (b == null || Time.time > b.until) return;
            float bw = Mathf.Min(460, fw - 20), bh = 74;
            var r = b.who == 0 ? new Rect(fx + 10, Ui.H * 0.5f - bh / 2 + 40, bw, bh) : new Rect(fx + fw - bw - 10, Ui.H * 0.5f - bh / 2 - 60, bw, bh);
            float a = Mathf.Clamp01((b.until - Time.time) * 3);
            var o = GUI.color; GUI.color = new Color(1, 1, 1, a);
            Ui.Box(r, new Color(1f, 0.98f, 0.93f, 0.95f), b.who == 0 ? new Color(0.35f, 0.6f, 1f) : new Color(1f, 0.45f, 0.5f), 2);
            float ix = r.x + 6;
            if (b.img != null) { var ir = new Rect(r.x + 5, r.y + 5, bh - 10, bh - 10); Ui.TopCrop(ir, b.img); ix = ir.xMax + 8; }
            Ui.Text(new Rect(ix, r.y + 4, r.xMax - ix - 8, 18), b.name, 11, new Color(0.45f, 0.25f, 0.55f), TextAnchor.MiddleLeft, false);
            Ui.Text(new Rect(ix, r.y + 22, r.xMax - ix - 8, bh - 26), b.text, 13, new Color(0.15f, 0.1f, 0.2f), TextAnchor.UpperLeft, false);
            GUI.color = o;
        }

        /// <summary>対戦後のひとこと（ストーリー）。描いたら true</summary>
        bool AfterLineGUI(Rect r)
        {
            if (tStMe == null || !Options.Lines) return false;
            var g = tg; int pi = Speaker(0) != null ? 0 : Speaker(1) != null ? 1 : -1; if (pi < 0) return false;
            var cid = Speaker(pi); var other = Other(pi);
            bool mine = pi == 0 ? g.winner == 0 : g.winner == 1; int hp = g.P(pi).hp; bool close = hp <= 5;
            string ex = null, u, a;
            if (mine) a = (hp == 1 ? TnStory.Line(cid, "hp1win", null, out ex, out u) : null) ?? (TnStory.Line(cid, "win_" + other, null, out ex, out u)) ?? TnStory.Line(cid, close ? "close" : "win", null, out ex, out u);
            else a = (g.reason.Contains("デッキ") ? TnStory.Line(cid, "deckout", null, out ex, out u) : null) ?? TnStory.Line(cid, "lose", other, out ex, out u);
            var bye = TnStory.Line(cid, "bye", null, out _, out _);
            if (a == null) return false;
            Ui.Box(r, new Color(0.08f, 0.05f, 0.15f, 0.95f), Ui.Gold, 1.5f);
            var ir = new Rect(r.x + 6, r.y + 6, r.height - 12, r.height - 12); Ui.TopCrop(ir, TnImg(cid, ex));
            Ui.Text(new Rect(ir.xMax + 10, r.y + 6, r.width - ir.width - 24, 20), TnName(cid), 13, Ui.Gold2, TextAnchor.MiddleLeft, false);
            Ui.Text(new Rect(ir.xMax + 10, r.y + 28, r.width - ir.width - 24, r.height - 34), $"「{a}」" + (bye != null ? $"\n<color=#c8c0e0>「{bye}」</color>" : ""), 13, Color.white);
            return true;
        }
    }
}

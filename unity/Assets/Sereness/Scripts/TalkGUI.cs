// 会話イベントの画面（キャラの立ち絵＋下のセリフ枠。押すと次へ）
using System.Collections.Generic;
using UnityEngine;

namespace Sereness
{
    public partial class App
    {
        List<Talk.Line> talk; int talkI;
        bool TalkOn => talk != null;
        void TalkStart(List<Talk.Line> L) { if (L == null || L.Count == 0) return; talk = L; talkI = 0; }

        /// <summary>会話を上に重ねて描く。会話中は true（うしろの画面は Ui.Block で止める）</summary>
        bool TalkGUI()
        {
            if (talk == null) return false;
            float W = Ui.W, H = Ui.H; var l = talk[Mathf.Clamp(talkI, 0, talk.Count - 1)];
            Ui.Fill(new Rect(0, 0, W, H), new Color(0, 0, 0, 0.45f));
            if (l.who != "sys" && Db.Chars.TryGetValue(l.who, out var d))
            {
                var tex = Img.Get(d.FullImg(l.ex)) ?? Img.Get(d.BustImg(l.ex));
                Ui.Fit(new Rect(W * 0.04f, 30, W * 0.34f, H - 60), tex);
            }
            var box = new Rect(W * 0.08f, H - 170, W * 0.84f, 150);
            Ui.Box(box, new Color(0.08f, 0.05f, 0.14f, 0.95f), l.who == "sys" ? new Color(1, 1, 1, 0.5f) : Ui.Gold2, 2);
            float ty = box.y + 12;
            if (l.who != "sys" && Db.Chars.TryGetValue(l.who, out var d2)) { Ui.Text(new Rect(box.x + 20, ty, box.width - 40, 26), d2.name, 17, Ui.Gold2, TextAnchor.MiddleLeft); ty += 30; }
            Ui.Text(new Rect(box.x + 20, ty, box.width - 40, box.yMax - ty - 24), l.text, 16, l.who == "sys" ? new Color(0.85f, 0.95f, 1f) : Color.white);
            Ui.Text(new Rect(box.x, box.yMax - 24, box.width - 16, 20), $"▼ 押して次へ（{talkI + 1}/{talk.Count}）", 11, new Color(1, 1, 1, 0.6f), TextAnchor.MiddleRight, false);
            if (GUI.Button(new Rect(0, 0, W, H), GUIContent.none, GUIStyle.none)) { Sfx.Play("click"); talkI++; if (talkI >= talk.Count) talk = null; }
            return true;
        }
    }
}

// 起動と画面の切りかえ
// シーンに何も置かなくても、▶ を押すと自動で起動する。
using UnityEngine;

namespace Sereness
{
    public partial class App : MonoBehaviour
    {
        public static App I;
        public string screen = "title";
        string selChar = "eri";
        Vector2 scroll;
        AudioSource bgm;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (FindObjectOfType<App>() != null) return;
            var go = new GameObject("Sereness");
            DontDestroyOnLoad(go);
            go.AddComponent<App>();
        }

        void Awake()
        {
            I = this;
            Application.targetFrameRate = 60;
            Screen.orientation = ScreenOrientation.Portrait;
            if (Camera.main == null)
            {
                var cam = new GameObject("Camera").AddComponent<Camera>();
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.07f, 0.05f, 0.13f);
                cam.orthographic = true;
                DontDestroyOnLoad(cam.gameObject);
            }
            bgm = gameObject.AddComponent<AudioSource>();
            bgm.loop = true; bgm.volume = 0.5f;
            Db.Load();
        }

        void Start() => PlayBgm("title");

        public void PlayBgm(string name)
        {
            var c = Img.Bgm(name);
            if (c == null || bgm.clip == c) return;
            bgm.clip = c; bgm.Play();
        }

        public void Go(string s) { screen = s; scroll = Vector2.zero; }

        void OnGUI()
        {
            Ui.Begin();
            Ui.Fill(new Rect(0, 0, Ui.W, Ui.H), new Color(0.12f, 0.07f, 0.17f));
            switch (screen)
            {
                case "title": TitleGUI(); break;
                case "chars": CharsGUI(); break;
                case "char": CharGUI(); break;
                case "areas": AreasGUI(); break;
                case "battle": BattleGUI(); break;
                default: TitleGUI(); break;
            }
        }

        // ---- タイトル ----
        void TitleGUI()
        {
            Ui.Cover(new Rect(0, 0, Ui.W, Ui.H), Img.Get("ex/title_p3.webp"), 0.6f);
            Ui.Fill(new Rect(0, Ui.H * 0.55f, Ui.W, Ui.H * 0.45f), new Color(0.07f, 0.04f, 0.12f, 0.6f));
            Ui.Text(new Rect(0, Ui.H * 0.12f, Ui.W, 60), "Sereness", 46, Ui.Gold2, TextAnchor.MiddleCenter);
            Ui.Text(new Rect(0, Ui.H * 0.12f + 54, Ui.W, 24), "Card Game RPG", 16, Color.white, TextAnchor.MiddleCenter);
            float y = Ui.H * 0.62f;
            if (Ui.Button(new Rect(40, y, Ui.W - 80, 52), "カードバトルRPG", 17)) { PlayBgm("select"); Go("areas"); }
            if (Ui.Button(new Rect(40, y + 64, Ui.W - 80, 52), "キャラクターとデータ", 17)) Go("chars");
            var info = $"キャラ {Db.Chars.Count}人・ダンジョン {Db.Areas.Count}か所・カード {(Db.Cards?.Count ?? 0)}枚 を読みこみました";
            Ui.Text(new Rect(16, Ui.H - 40, Ui.W - 32, 30), info, 11, new Color(1, 1, 1, 0.8f), TextAnchor.MiddleCenter);
        }

        // ---- キャラクター一覧 ----
        void CharsGUI()
        {
            TopBar("キャラクターとデータ", "title");
            float cw = (Ui.W - 16 * 2 - 10 * 2) / 3f, ch = cw * 1.45f;
            int n = 0;
            foreach (var id in Db.CharOrder)
            {
                if (!Db.Chars.TryGetValue(id, out var c)) continue;
                float x = 16 + (n % 3) * (cw + 10), y = 64 + (n / 3) * (ch + 12);
                var r = new Rect(x, y, cw, ch);
                Ui.Box(r, Ui.Panel, Ui.Gold);
                var img = new Rect(x + 3, y + 3, cw - 6, ch - 46);
                Ui.TopCrop(img, Img.Get(c.BustImg()));
                Ui.Text(new Rect(x, y + ch - 42, cw, 22), c.name, 15, Color.white, TextAnchor.MiddleCenter);
                Ui.Text(new Rect(x, y + ch - 22, cw, 18), $"技 {c.skills.Count}・パッシブ {c.passives.Count}", 10, Ui.Gold2, TextAnchor.MiddleCenter);
                if (GUI.Button(r, GUIContent.none, GUIStyle.none)) { selChar = id; Go("char"); }
                n++;
            }
            float by = 64 + 2 * (ch + 12) + 8;
            Ui.Text(new Rect(16, by, Ui.W - 32, 80),
                $"ダンジョン：{Db.Areas.Count}か所\nカード：{(Db.Cards?.Count ?? 0)}枚\nキャラをタップすると、技とパッシブの一覧が見られます。", 12, new Color(1, 1, 1, 0.85f));
        }

        // ---- キャラクター詳細 ----
        void CharGUI()
        {
            if (!Db.Chars.TryGetValue(selChar, out var c)) { Go("chars"); return; }
            TopBar(c.name, "chars");
            var full = Img.Get(c.FullImg());
            Ui.Fit(new Rect(0, 56, Ui.W * 0.42f, Ui.H * 0.42f), full);
            float x = Ui.W * 0.44f, w = Ui.W - x - 14;
            Ui.Text(new Rect(x, 64, w, 34), c.name, 26, Color.white);
            if (c.titles.Count > 0) Ui.Text(new Rect(x, 98, w, 20), c.titles[0], 12, Ui.Gold2);
            var aptNm = c.apt == "hp" ? "HP" : c.apt == "atk" ? "攻撃力" : c.apt == "def" ? "防御力" : "-";
            Ui.Text(new Rect(x, 122, w, 120),
                $"HP {c.baseHp}（+{c.growHp}/Lv）\n攻撃 {c.baseAtk}（+{c.growAtk}/Lv）\n防御 {c.baseDef}（+{c.growDef}/Lv）\n得意：{aptNm}", 13);

            float ly = 56 + Ui.H * 0.42f + 8;
            var area = new Rect(12, ly, Ui.W - 24, Ui.H - ly - 12);
            Ui.Box(area, Ui.Panel, Ui.Gold);
            float rowH = 44, total = (c.skills.Count + c.passives.Count + 2) * rowH;
            scroll = GUI.BeginScrollView(new Rect(area.x + 4, area.y + 4, area.width - 8, area.height - 8), scroll, new Rect(0, 0, area.width - 24, total));
            float y = 0, iw = area.width - 24;
            Ui.Text(new Rect(6, y, iw, rowH), $"固有（技） {c.skills.Count}種類", 15, Ui.Gold2, TextAnchor.MiddleLeft); y += rowH;
            foreach (var s in c.skills)
            {
                Ui.Text(new Rect(6, y, iw * 0.62f, 22), $"<b>{s.nm}</b>", 13, Color.white, TextAnchor.UpperLeft, false);
                Ui.Text(new Rect(6 + iw * 0.62f, y, iw * 0.38f - 6, 22), $"{s.kind}・Lv{s.lv}・気力{s.ki}", 11, Ui.Gold2, TextAnchor.UpperRight, false);
                Ui.Text(new Rect(6, y + 20, iw - 12, 22), s.d, 11, new Color(1, 1, 1, 0.8f), TextAnchor.UpperLeft, false);
                y += rowH;
            }
            Ui.Text(new Rect(6, y, iw, rowH), $"パッシブ {c.passives.Count}個", 15, Ui.Gold2, TextAnchor.MiddleLeft); y += rowH;
            for (int i = 0; i < c.passives.Count; i++)
            {
                var k = c.passives[i];
                var desc = J.L(J.G(Db.PassiveDef, k));
                Ui.Text(new Rect(6, y, iw, 22), $"<b>{Db.PassiveName(c.id, k)}</b>　Lv.{(i < c.passiveLv.Count ? c.passiveLv[i] : 0)}", 13, Color.white, TextAnchor.UpperLeft, false);
                Ui.Text(new Rect(6, y + 20, iw - 12, 22), desc.Count > 1 ? J.Str(desc[1]) : "", 11, new Color(1, 1, 1, 0.8f), TextAnchor.UpperLeft, false);
                y += rowH;
            }
            GUI.EndScrollView();
        }

        void TopBar(string title, string back)
        {
            if (Ui.Button(new Rect(12, 12, 76, 32), "◀ 戻る", 13)) Go(back);
            Ui.Text(new Rect(96, 10, Ui.W - 110, 36), title, 20, Ui.Gold2, TextAnchor.MiddleLeft);
        }
    }
}

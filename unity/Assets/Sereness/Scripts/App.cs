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
            if (I != null) return;   // もう起動している
            var go = new GameObject("Sereness");
            DontDestroyOnLoad(go);
            go.AddComponent<App>();
        }

        void Awake()
        {
            I = this;
            Application.targetFrameRate = 60;
            // 横画面だけ（左右どちら向きでも回る）
            Screen.autorotateToPortrait = false; Screen.autorotateToPortraitUpsideDown = false;
            Screen.autorotateToLandscapeLeft = true; Screen.autorotateToLandscapeRight = true;
            Screen.orientation = ScreenOrientation.AutoRotation;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;   // 遊んでいる間は画面を暗くしない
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
            Sfx.Src = gameObject.AddComponent<AudioSource>();
            Db.Load();
            Daily.Wire();
        }

        void Start() { ApplyVolume(); PlayBgm("title"); }
        // ---- RPG の自動セーブ（変わっていたら2秒ごと・画面を変えたとき・アプリを閉じる／裏に回すとき） ----
        float saveT;
        void AutoSave(float dt) { saveT -= dt; if (saveT <= 0) { saveT = 2; Save.Write(dg); } }
        void OnApplicationPause(bool p) { if (p) Save.Write(dg); }
        void OnApplicationQuit() { Save.Write(dg); }

        public void PlayBgm(string name)
        {
            var c = Img.Bgm(name);
            if (c == null || bgm.clip == c) return;
            bgm.clip = c; bgm.Play();
        }

        public void Go(string s) { screen = s; scroll = Vector2.zero; talkCheck = true; Save.Write(dg); }
        bool talkCheck;   // 画面に入ったら1回だけ会話イベントを探す

        void OnGUI()
        {
            Ui.Begin();
            Ui.Fill(new Rect(0, 0, Ui.W, Ui.H), new Color(0.12f, 0.07f, 0.17f));
            bool calm = screen != "tcg" && screen != "story_vs" && screen != "battle";
            bool lvUp = Profile.LvUps.Count > 0 && calm, newChar = !lvUp && TnUnlock.NewQueue.Count > 0 && calm;
            GUI.enabled = !newChar && !lvUp;
            switch (screen)
            {
                case "title": TitleGUI(); break;
                case "chars": CharsGUI(); break;
                case "char": CharGUI(); break;
                case "areas": WorldGUI(); break;
                case "town": TownGUI(); break;
                case "rpgchar": RpgCharGUI(); break;
                case "rpgparty": RpgPartyGUI(); break;
                case "dungeon": DungeonGUI(); break;
                case "dgclear": DgClearGUI(); break;
                case "battle": BattleGUI(); break;
                case "tcg": TcgGUI(); break;
                case "story_sel": StorySelGUI(); break;
                case "story": StoryGUI(); break;
                case "story_vs": StoryVsGUI(); break;
                case "story_champ": StoryChampGUI(); break;
                case "decks": DeckEditGUI(); break;
                case "shop": ShopGUI(); break;
                case "fcsel": FreeSelGUI(); break;
                case "setup": SetupGUI(); break;
                case "tower": TowerGUI(); break;
                case "options": OptionsGUI(); break;
                case "theme": ThemeGUI(); break;
                case "packedit": PackEditGUI(); break;
                case "help": HelpGUI(); break;
                case "stev": StoryEvGUI(); break;
                case "gallery": GalleryGUI(); break;
                case "twvs": TowerVsGUI(); break;
                case "twover": TowerOverGUI(); break;
                case "profile": ProfileGUI(); break;
                case "lvroad": LvRoadGUI(); break;
                case "setupover": SetupOverGUI(); break;
                case "zukan": ZukanGUI(); break;
                case "fcover": FreeOverGUI(); break;
                case "packopen": PackOpenGUI(); break;
                case "pon": PonGUI(); break;
                case "ponbook": PonBookGUI(); break;
                case "pbhome": PbHomeGUI(); break;
                case "pbgame": PbGameGUI(); break;
                case "missions": MissionsGUI(); break;
                case "draft": DraftGUI(); break;
                case "drover": DraftOverGUI(); break;
                default: TitleGUI(); break;
            }
            GUI.enabled = true;
            if (lvUp) LvUpGUI();
            else if (newChar) NewCharGUI();
        }

        // 新しいキャラクターが使えるようになった（押すと閉じる）
        void NewCharGUI()
        {
            var id = TnUnlock.NewQueue[0];
            Ui.Fill(new Rect(0, 0, Ui.W, Ui.H), new Color(0.03f, 0.01f, 0.08f, 0.88f));
            Ui.Text(new Rect(0, 20, Ui.W, 44), "NEW CHARACTER", 34, Ui.Gold2, TextAnchor.MiddleCenter);
            float ph = Ui.H - 200, pw = ph * 0.75f;
            Portrait(new Rect((Ui.W - pw) / 2, 72, pw, ph), id, "smile");
            Ui.Text(new Rect(0, Ui.H - 124, Ui.W, 34), TnName(id), 24, Color.white, TextAnchor.MiddleCenter);
            Ui.Text(new Rect(Ui.W * 0.2f, Ui.H - 88, Ui.W * 0.6f, 44), TnDesc(id), 12, new Color(1, 1, 1, 0.85f), TextAnchor.MiddleCenter);
            Ui.Text(new Rect(0, Ui.H - 36, Ui.W, 24), "キャラクター選択に追加されました（押して閉じる）", 11, Ui.Gold2, TextAnchor.MiddleCenter, false);
            if (Ui.Hit(new Rect(0, 0, Ui.W, Ui.H))) TnUnlock.NewQueue.RemoveAt(0);
        }

        // ---- タイトル ----
        // タイトルの絵に描いてあるボタンの場所（絵の大きさに対する %）。ブラウザ版の TITLE_HOT_P と同じ
        // 横画面のタイトル絵（ブラウザ版の TITLE_IMG）。絵に描いてあるボタンの場所（％）
        static readonly (string go, float x1, float y1, float x2, float y2, string label)[] TitleHot = {
            ("setup", 37.0f, 44.4f, 64.9f, 52.6f, "対戦を始める"), ("decks", 38.9f, 54.7f, 63.1f, 60.8f, "デッキ編集"), ("zukan", 38.9f, 62.7f, 63.1f, 68.8f, "カード図鑑"),
            ("options", 38.9f, 70.5f, 63.1f, 76.5f, "オプション"), ("help", 38.9f, 78.3f, 63.1f, 84.4f, "ヘルプ"), ("quit", 38.9f, 86.2f, 63.1f, 92.2f, "ゲーム終了"),
        };
        // 上に並ぶボタン（ブラウザ版の横画面と同じ）
        static readonly (string go, string label)[] TitleChips = {
            ("story", "ストーリー"), ("fcsel", "フリーマッチ"), ("tower", "カードタワー"), ("rpg", "カードバトルRPG"), ("shop", "パックショップ"), ("pon", "カードでポン！"), ("zukan", "カード一覧"),
        };
        string soonMsg;
        static string verText;

        void TitleGo(string go, string label)
        {
            if (go == "rpg")
            {
                PlayBgm("select");
                if (!Save.Loaded) { dg = Save.Read(); if (dg != null) { Go("dungeon"); DgToast($"{J.S(dg.A, "name")} {dg.f + 1}階から続ける"); return; } }
                Go(dg != null ? "dungeon" : "areas");
            }
            else if (go == "story") { PlayBgm("select"); StoryStart(); }
            else if (go == "decks") { PlayBgm("select"); DecksStart(); }
            else if (go == "shop") { PlayBgm("select"); ShopStart(); }
            else if (go == "fcsel") { PlayBgm("select"); FreeStart(); }
            else if (go == "setup") { PlayBgm("select"); SetupStart(); }
            else if (go == "tower") { PlayBgm("select"); TowerStart(); }
            else if (go == "zukan") { PlayBgm("select"); ZukanStart(); }
            else if (go == "pon") { PlayBgm("select"); PonStart(); }
            else if (go == "missions") { PlayBgm("select"); msGot = null; Go("missions"); }
            else if (go == "draft") DraftStart();
            else if (go == "options") Go("options");
            else if (go == "help") Go("help");
            else if (go == "quit") Application.Quit();
            else soonMsg = label;
        }

        // ---- タイトル（ブラウザ版の横画面と同じ絵。絵に描いてあるボタンを押せる） ----
        void TitleGUI()
        {
            var t = Img.Get("st/title_l");
            // 画面いっぱいに（はみ出す分は切る）。ボタンの場所は絵に合わせて計算する
            Rect r = new Rect(0, 0, Ui.W, Ui.H);
            if (t != null)
            {
                float s = Mathf.Max(Ui.W / t.width, Ui.H / t.height);
                r = new Rect((Ui.W - t.width * s) / 2, (Ui.H - t.height * s) / 2, t.width * s, t.height * s);
                GUI.DrawTexture(r, t);
            }
#if UNITY_EDITOR
            if (verText == null) { try { verText = "版 " + System.IO.File.ReadAllText(System.IO.Path.Combine(Application.dataPath, "Sereness", "version.txt")).Trim(); } catch { verText = ""; } }
            Ui.Text(new Rect(Ui.W - 110, Ui.H - 20, 104, 18), verText, 10, new Color(1, 1, 1, 0.7f), TextAnchor.MiddleRight, false);
#endif
            LoginCheck();
            Ui.Block = soonMsg != null || loginDay > 0;
            // 上のボタン（右寄せ）
            float x = Ui.W - 8, y = 8;
            for (int i = TitleChips.Length - 1; i >= 0; i--)
            {
                var c = TitleChips[i]; float w = c.label.Length * 13 + 22; x -= w;
                if (Ui.Button(new Rect(x, y, w, 28), c.label, 12, new Color(0.12f, 0.08f, 0.2f, 0.85f))) TitleGo(c.go, c.label);
                x -= 6;
            }
            // 2段目の左：レベル（押すとプロフィール）・ジェム・コイン
            var lr = new Rect(8, y + 34, 96, 30); LvChip(lr);
            if (!Ui.Block && Ui.Hit(lr)) { PlayBgm("select"); ProfileStart(); }
            GemChip(new Rect(110, y + 34, 140, 30));
            Ui.Box(new Rect(256, y + 34, 130, 30), new Color(0.12f, 0.08f, 0.2f, 0.85f), Ui.Gold, 1);
            Ui.Text(new Rect(256, y + 34, 130, 30), $"{Party.Coins:N0} コイン", 12, Ui.Gold2, TextAnchor.MiddleCenter, false);
            // 2段目：ミッション（受け取れる数のしるし）・ドラフト戦
            var mr = new Rect(392, y + 34, 110, 30);
            if (Ui.Button(mr, "ミッション", 12, new Color(0.12f, 0.08f, 0.2f, 0.85f))) TitleGo("missions", "ミッション");
            int badge = Daily.Claimable();
            if (badge > 0) { var br = new Rect(mr.xMax - 14, mr.y - 6, 20, 20); Ui.Box(br, new Color(0.9f, 0.2f, 0.3f), Color.white, 1); Ui.Text(br, badge.ToString(), 11, Color.white, TextAnchor.MiddleCenter, false); }
            if (Ui.Button(new Rect(508, y + 34, 110, 30), "ドラフト戦", 12, new Color(0.12f, 0.08f, 0.2f, 0.85f))) TitleGo("draft", "ドラフト戦");
            if (soonMsg == null && loginDay == 0)
            {
                foreach (var h in TitleHot)
                {
                    var hr = new Rect(r.x + r.width * h.x1 / 100, r.y + r.height * h.y1 / 100, r.width * (h.x2 - h.x1) / 100, r.height * (h.y2 - h.y1) / 100);
                    if (hr.Contains(Event.current.mousePosition)) Ui.Fill(hr, new Color(1, 1, 1, 0.08f));
                    if (Ui.Hit(hr)) TitleGo(h.go, h.label);
                }
            }
            Ui.Block = false;
            if (loginDay > 0) LoginGUI();
            else if (soonMsg != null)
            {
                Dialog(out var inner, soonMsg);
                Ui.Text(new Rect(inner.x, inner.y, inner.width, 80), "このモードは、Unity版ではまだ準備中です。", 14);
                if (Ui.Button(new Rect(inner.x, inner.yMax - 46, inner.width, 42), "タイトルに戻る", 14)) soonMsg = null;
            }
        }

        // ---- キャラクター一覧 ----
        void CharsGUI()
        {
            TopBar("キャラクターとデータ", "title");
            int cols = 6; float cw = (Ui.W - 32 - 10 * (cols - 1)) / cols, ch = Mathf.Min(cw * 1.45f, (Ui.H - 140) / 1f);
            int n = 0;
            foreach (var id in Db.CharOrder)
            {
                if (!Db.Chars.TryGetValue(id, out var c)) continue;
                float x = 16 + (n % cols) * (cw + 10), y = 60 + (n / cols) * (ch + 12);
                var r = new Rect(x, y, cw, ch);
                Ui.Box(r, Ui.Panel, Ui.Gold);
                Ui.TopCrop(new Rect(x + 3, y + 3, cw - 6, ch - 46), Img.Get(c.BustImg()));
                Ui.Text(new Rect(x, y + ch - 42, cw, 22), c.name, 15, Color.white, TextAnchor.MiddleCenter);
                Ui.Text(new Rect(x, y + ch - 22, cw, 18), $"技 {c.skills.Count}・パッシブ {c.passives.Count}", 10, Ui.Gold2, TextAnchor.MiddleCenter);
                if (Ui.Hit(r)) { selChar = id; Go("char"); }
                n++;
            }
            Ui.Text(new Rect(16, Ui.H - 56, Ui.W - 32, 50),
                $"ダンジョン：{Db.Areas.Count}か所　カード：{(Db.Cards?.Count ?? 0)}枚\nキャラをタップすると、技とパッシブの一覧が見られます。", 12, new Color(1, 1, 1, 0.85f));
        }

        // ---- キャラクター詳細（左：絵と能力、右：技とパッシブ） ----
        void CharGUI()
        {
            if (!Db.Chars.TryGetValue(selChar, out var c)) { Go("chars"); return; }
            TopBar(c.name, "chars");
            float lw = Ui.W * 0.34f;
            Ui.Fit(new Rect(8, 52, lw, Ui.H - 190), Img.Get(c.FullImg()));
            float x = 16, w = lw - 8, ty = Ui.H - 134;
            Ui.Text(new Rect(x, ty, w, 30), c.name + (c.titles.Count > 0 ? $"　<size=12><color=#f7dd9e>{c.titles[0]}</color></size>" : ""), 22, Color.white);
            var aptNm = c.apt == "hp" ? "HP" : c.apt == "atk" ? "攻撃力" : c.apt == "def" ? "防御力" : "-";
            Ui.Text(new Rect(x, ty + 34, w, 100),
                $"HP {c.baseHp}（+{c.growHp}/Lv）　攻撃 {c.baseAtk}（+{c.growAtk}/Lv）\n防御 {c.baseDef}（+{c.growDef}/Lv）　得意：{aptNm}", 12);

            var area = new Rect(lw + 16, 52, Ui.W - lw - 28, Ui.H - 64);
            Ui.Box(area, Ui.Panel, Ui.Gold);
            float rowH = 44, total = (c.skills.Count + c.passives.Count + 2) * rowH;
            scroll = Ui.Scroll(new Rect(area.x + 4, area.y + 4, area.width - 8, area.height - 8), scroll, new Rect(0, 0, area.width - 24, total));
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

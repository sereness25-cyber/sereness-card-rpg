# Sereness Card Game（セレネス カードゲーム）

ブラウザ版のカードゲーム＋カードバトルRPGと、その Unity 版を入れるリポジトリ。

## いちばん大事なこと
- **ユーザーへの報告・説明はすべて日本語**（英語で報告すると「何をしたかわからない」と言われた）。
- 専門用語は少なめに。何を変えたか・どう確かめたかを短く伝える。
- 変更したら、実際に動かして確かめてから報告する（Web版は Playwright、Unity版は C# のコンパイル）。

## フォルダ
| 場所 | 中身 |
| --- | --- |
| `web/` | ブラウザ版（いま遊べる完成版）。`web/index.html` 1ファイル（JavaScript 約9000行）＋画像・音 |
| `web/art/` | カード絵 S001〜S234（元画像）。`web/artpack/` は公開用に8つにまとめた base64（公開ファイル数の上限対策） |
| `web/ex/` `web/ex/rb/` | キャラの立ち絵・バストアップ（rb は戦闘用の軽い版） |
| `web/rpg/` | ワールドマップ（world2＝セレネス王国、world3＝物語の世界）、`rpg/door/` 扉カード |
| `data/` | ゲームのデータを JSON に書き出したもの（Unity 版はこれを読む） |
| `unity/` | Unity 版（作成中）。`unity/Assets/Sereness/` にプログラム |

- ブラウザ版の公開ページ：https://claude.ai/artifact/RZVGfUTcq5HvPWym6P97Fq
  （claude.ai の Artifact。`web/index.html` を file_path にして、変えたファイルを `files` に入れて公開する。公開できるのは1版につき511ファイルまで）
- アプリ版（ホーム画面に追加できる形）：GitHub Pages https://sereness25-cyber.github.io/sereness-card-rpg/ （`web/` を main に push すると `.github/workflows/pages.yml` が自動で公開）。
  `web/manifest.webmanifest`（名前・アイコン・全画面・横向き）、`web/sw.js`（画像・音を端末に残す。github.io のときだけ動く）。
  `index.html` の先頭の `<meta charset="utf-8">` は消さない（ないと claude.ai 以外で文字化けして動かない）。スマホでは `web/play.html`（アプリの入り口）がゲーム（`index.html?inner=1`）を枠に入れ、縦に持っているときは90度回して横向きで表示する（スマホで index.html を直接ひらくと play.html へ移る）。claude.ai 版で縦にすると `#rotateMsg`（横向きにしてね）が出る。
  スマホの横画面（`@media (orientation: landscape) and (max-height: 560px)`）では、キャラ選択（`.tnL`/`.tnR` の左右2列）・対戦の準備・タワー・RPGトップ・ショップ・自販機・ポン対戦・ギャラリー・手札の交換・RPG（ワールドマップ・ダンジョン・戦闘・勝利画面・キャラクター・アイテム・技リスト）をスクロールなしで見られる配置にしている（CSS の「よく使う画面を横に並べて」のところ）。 RPGトップの指定は `.ovin.rpg:has(> .rpgmenu)` に限定（アイテム画面も `.ovin.rpg` なので）。
- ブラウザ版の追加機能：ログインボーナス・毎日ミッション（`dlLogin`/`msAdd`/`missionsHTML`、`SAVE.daily`）、ドラフト戦（`draftHTML`、`SAVE.draft`）、RPGの鍛冶屋（`forgeHTML`、町のタブ forge）、無限の回廊（エリアid 18、`SAVE.rpg.inf`）。claude.ai の公開版へは `edit_version` で差分だけ送る（手元の index.html 全体を送らない）。
- `data/` は `web/index.html` から書き出す（`tools/export-data.js`）。Web 版のデータを変えたら書き出しなおす。

## 進め方（Unity 版）
- ユーザーのパソコン（Windows）の Unity で遊ぶ。`unity/` フォルダがそのまま Unity プロジェクト。
  ユーザーは GitHub Desktop で Pull → Unity で ▶ を押して確かめる（手順は `unity/README.md`）。
- Claude はクラウドで C# を書き、**`dotnet build tools/unity-check` が通ること**を確かめてから push する
  （Unity の参照DLL＝NuGet の UnityEngine.Modules を使う。dotnet がなければ `apt-get install -y dotnet-sdk-8.0`）。
- 画面は IMGUI（`Ui.cs` の道具）で描く。シーン・プレハブは使わない（クラウドで作れて、確かめやすいため）。
  **横画面**（ユーザーの希望）。横 960×縦 540 以上の座標で描く（`Ui.W`/`Ui.H` は端末に合わせて広がる）。
  レイアウトはブラウザ版の横画面に合わせる（タイトルは `st/title_l.jpg`＝ブラウザ版の TITLE_IMG）。
- 画像・音・データは `python3 tools/sync-unity-assets.py` で `web/` と `data/` から `unity/Assets/Resources/Sereness/` へ写す
  （Unity は webp を読めないので PNG/JPG に変換）。読むときは `Img.Get("ex/rb/....webp")` のようにブラウザ版の場所のままでよい。
- カードバトル（`Tcg.cs` `TcgCpu.cs` `Effects.cs`）を変えたら `dotnet run --project tools/tcg-sim`（CPU同士で200回対戦）で確かめる。
  カードの効果は `EffectsCards.cs` に1枚ずつ書く（`On("S012", summon: ...)` など）。共通の道具・攻撃や軽減のフックは `Effects.cs`。
  登録したカードだけ「効果つき」（いまは234枚すべて）。進化デッキは `Decks.EvoFor` がデッキから自動で作る。
  デッキ編集の画面は `DeckEditGUI.cs`（ブラウザ版と同じ作り）。持っているカード・未開封パックは `Collection.cs`、ショップは `ShopGUI.cs`。コインは `Party.Coins`（PlayerPrefs）。
  フリーマッチは `FreeGUI.cs`（自分と相手のキャラ・むずかしさ・デッキを選ぶ。EASY/NORMAL の手かげんは `Cpu.SkipPlay`/`SkipAtk`。戦績は PlayerPrefs）。
  カード図鑑は `ZukanGUI.cs`（全カード／持っているカード、絞り込み、未入手を隠す）。
  大会キャラの解放は `TnUnlock.cs`（条件はブラウザ版と同じ。ストーリーとフリーマッチは解放したキャラだけ選べる。ストーリーにもむずかしさ4段階）。
  対戦の始め方：`StartTcg(..., done(勝った方 0/1/-1), first, cpuMull)`。最初は必ずマリガン（`Game.New(..., mull:true)` → `Mulligan` → `Begin`）。両者同時にHP0で引き分け（`Check()` でまとめて判定）。「対戦を始める」は `SetupGUI.cs`。
  プレイヤーのレベル・経験値・ジェム・アイコン・称号は `Profile.cs`（ブラウザ版と同じ決まり。対戦の結果で `Profile.BattleExp`）、画面は `ProfileGUI.cs`（プロフィール・レベル報酬ロード・LEVEL UP!）。
  カードタワーは `Tower.cs`（100階のデータ・ボス能力 `Tower.Apply`（`Game.OnTurnStart`/`AtkBonus`）・チャレンジ・報酬・記録）と `TowerGUI.cs`。
  ストーリーの会話・優勝の報酬と称号・実績は `TnStory.cs`（セリフは `data/story_text.json`＝ブラウザ版の CX_LINES など）、会話の画面とギャラリーは `StoryEvGUI.cs`。オプションは `Options`。
  オプション（CPUの速さ・BGM・音量・ストーリーの会話）とヘルプは `OptionsGUI.cs`（設定の値は `Options`、`StoryEvGUI.cs` の下）。
  対戦のできごとは `Game.OnEvent`（`Ev("summon"/"draw"/"fx"...)`）で画面に届く。セリフ・効果発動／ドローの演出は `TcgFxGUI.cs`、効果音は `Sfx.cs`（プログラムで音を作る）。
  対戦画面のテーマ（9種類）は `ThemeGUI.cs`（画像は `Resources/Sereness/th/`＝ブラウザ版の TH2 から取り出したもの）。パック収録の編集は `PackEditGUI.cs`（`CardDef.SetPack`、PlayerPrefs `sereness.packMap`）。
  RPGのダンジョンは `Dungeon.cs`（部屋選び・扉・宝箱8ランク・ランダム装備 `Gear`・難易度・クリア記録 PlayerPrefs `sereness.dg.<エリアid>`）と `DungeonGUI.cs`。戦闘は `Battle.Start(..., dg)`、持ち物は `Party.Eq`/`Party.Gear`/`HHerb`/`Esc`。
  RPGのワールドマップ（画面名 "areas"）と町（"town"：宿屋・道具屋・武具屋の装備箱 `Dungeon.BuyBox`・買取）は `WorldGUI.cs`。
  RPGのキャラ画面（"rpgchar"：能力・装備3部位・技一覧・パッシブの付けはずし）とパーティ編成（"rpgparty"）は `RpgCharGUI.cs`。装備・パッシブの決まりは `Party.cs`（`Equip`/`EqChoices`/`Pas`/`PasFix`/`PasLearned`、熟練度 `pm`、コスト上限 `pcap`）。戦闘中のパッシブの効果は `Battle.cs` の `P(id, k)`。
  RPGの会話イベントは `Talk.cs`（`data/talks.json`・`banter.json`。条件 when は `Talk.When` に id ごとに書く。見た会話は PlayerPrefs `sereness.talk`）、画面は `TalkGUI.cs`（`TalkStart`/`TalkGUI()`）。仲間の加入（リゼット・ルミナの一時加入 `Dungeon.TempJoin`/`Leave`、クリアで正式加入、ステラ `JoinLv`）は `Dungeon.cs`。
  RPGのセーブは `Save.cs`（PlayerPrefs `sereness.rpg` に JSON。`JsonW.Write` で書く。仲間・装備・持ち物・パーティ・ダンジョンの途中。2秒ごと・画面を変えたとき・終了時に変わっていたら書く。読みこみは最初に RPG を開いたとき `Save.Read()`。`Save.Reset()` はパーティ編成画面の「RPGのデータを消す」）。
  RPG戦闘の交代は `Battle.Swap`/`Bench`（1ターンに1回 `swapUsed`）、表情は `BattleGUI.BFace`（`data/battle_faces.json`）。
  スマホ向け：スクロールは必ず `Ui.Scroll`（指でなぞれる）、見えないボタンは `Ui.Hit`（なぞったあとは押さない）を使う。`Ui.Begin` がセーフエリア（ノッチ）をよける。スマホ用の PlayerSettings は `Editor/MobileSettings.cs`。
  カードでポン！は `Pon.cs`（カード8種・抽選・保存 PlayerPrefs `sereness.pon`・対戦の決まり）と `PonGUI.cs`（画面 "pon" 自販機・"ponbook" 図鑑・"pbhome" デッキ・"pbgame" 対戦）。battle-sim の最後で購入と対戦を試す。
  対戦画面の「メニュー」「場の効果」と、墓地・コストゾーンの一覧（マスターのバーを押す）は `TcgGUI.cs`（`TcgMenuGUI`/`TcgFxListGUI`/`TcgPileGUI`。「最初から」は `tRestart`、タワーは `TowerFight`）。オプションの「デバッグ」「セーブデータを全部消す」（`Save.Wiped`）は `OptionsGUI.cs`。設定資料の絵（ex/*_sheet）は sync で高さ1400にして入れる。
  ログインボーナス・毎日ミッションは `Daily.cs`（PlayerPrefs `sereness.daily`。日ごとの3つはブラウザ版と同じ計算。進みは `Daily.Add`：対戦は `StartTcg` の中、RPGの勝ち `Battle.OnWin`、ポン `Pon.OnEvent`、パック `Collection.OnOpen`、タワー。つなぐのは `Daily.Wire()`）。画面 "missions"、ログインボーナスはタイトルで出る。
  ドラフト戦は `Draft.cs`（PlayerPrefs `sereness.draft`・`sereness.drBest`。相手もドラフトで組む `Draft.OppDeck`。画面 "draft"/"drover"）。ブラウザ版は `drStart`/`drCpuDeck`/`draftHTML`。
  鍛冶屋は `Dungeon.cs` の `Forge`（強化 `Enhance`・合成 `Mix`。装備の `pl`＝強化値、`ba/bd/bh`＝強化前の能力）と `ForgeGUI.cs`（町のタブ "forge"）。ブラウザ版は `fgEnhance`/`fgMix`/`forgeHTML`。
  無限の回廊（エリアid 18）は `Dungeon.cs` の `Inf`（PlayerPrefs `sereness.inf`＝いまの層|最高。`Inf.Apply` がエリア18のデータを層に合わせて書きかえる）。ブラウザ版は `infInit`/`infLv`/`infSrc`・`SAVE.rpg.inf`。
  デッキは `DeckGUI.cs`（`DeckStore` が PlayerPrefs に保存）。自分の進化デッキは `Game.MyEvo` で渡す。
  `tools/tcg-sim` は最初に「場面テスト」（進化・リュシエル・ルッカなど）をして、そのあと400試合まわす。
- 戦闘のロジックを変えたら `dotnet run --project tools/battle-sim`（Unity なしで戦闘を300回回す）でエラーが出ないか確かめる。
- **ユーザーの Unity は自動更新する**（`unity/Assets/Sereness/Editor/Updater.cs`）。Unity を開くと GitHub の
  `unity/update-manifest.json` を見て、変わったファイルだけ raw.githubusercontent.com からダウンロードして入れかえる。
  メニュー「Sereness → 最新に 更新する」でも更新できる。**push する前に毎回**：
  1. `unity/Assets/Sereness/version.txt` を上げる
  2. `python3 tools/make-manifest.py "ひとこと説明（日本語）"` で目録を作りなおす
  （zip を送る必要はない。最初の1回だけ、ユーザーは Updater.cs 入りのセットを Assets にコピー済み）
- 1段階できたら `unity/Assets/Sereness/version.txt` を上げ、`unity/README.md` の「できているところ」を更新する。
- 2D で作る。今のイラストをそのまま使い、動き（揺れ・前に出る・被ダメで揺れて赤く光る）とエフェクトをコードで付ける。
- **カットイン・ズーム演出はなし**（ユーザーの希望）。ダメージ時の揺れは残す。
- あとで Mac で iOS 版も出す予定 → Windows 専用の機能は使わない。
- 順番：①データ読み込み ②RPG戦闘 ③ダンジョン ④ワールドマップ・町 ⑤会話 ⑥セーブ ⑦パーティ・キャラ・装備 ⑧音 ⑨タイトル ⑩スマホ ⑪カードゲーム側

## カードバトルRPG の仕様（要点）
### キャラクター（6人）
| id | 名前 | 得意 | 加入 |
| --- | --- | --- | --- |
| eri | エリ | HP | 最初から |
| ana | アナ | 防御 | 最初から |
| p01 | レイン | 攻撃 | 最初から |
| liz | リゼット | 攻撃 | 隠し扉で出会い→そのダンジョンをクリアで正式加入 |
| lum | ルミナ | HP | 時計塔の上層階「静かな部屋」→クリアで加入 |
| stella | ステラ | 攻撃 | 星降りの天文台（推奨Lv25）をクリアで加入。パーティ最高Lvで加わる |

- 最大Lv 999。Lvアップの上昇はランダム、得意ステータスはよく伸びる。
- 技：全員50種類（`data/rpg_skills.json`、ki は ×10 して使う）。上位技＝基本技を指定回数使う＋Lv で入れ替え。
- パッシブ：通常10個（Lv1/5/15/30/60/100/200/400/700/999）、ステラは20個。コスト制（上限内なら何個でも）。
  上限は Lv アップ時 10% で +1〜10。装備のパッシブは熟練度100で習得。
- ステラは Lv で称号が変わる（星詠みの魔導士→…→創星の女神）。

### 戦闘（コマンド式）
- たたかう／固有（技）／気力をためる／防御／道具／にげる。気力 0〜100、毎ターン+10、ためる≒+35。
- 状態異常：毒・麻痺・眠り・混乱・封印・呪い・弱体・暗闇。バフ：攻↑・防↑・継続回復・素早さ↑・致死耐性/自動復活。
- 技の効果 fx：one, multi, all, rand, heal, healall, regenall, atkup/defup(self), upall, haste, guts, kiall,
  stat, statall, steal, revive, reviveall, balance, mirage, illusion, genesis。
- 倍速・オートあり。経験値は参加パーティのみ。

### ダンジョン（部屋選び式）
- 1階4部屋。扉カード2〜3枚から選ぶ → 階段（上の階へ上がる）／最上階でボス。
- 扉：戦闘（5種の絵）、強敵、宝箱、休憩所、？？？、隠し扉、階段、ボス、隠しボス（専用カード）。
- 宝箱8ランク（`data/chest_ranks.json`）。絵が豪華なほどレア度が高い。最高は天翼の宝箱。
- 隠し扉は普通の戦闘・宝箱カードにまぎれる。リゼットがいると光る。中は専用セリフ＋紅玉の宝箱。
- 隠しボス：ハード以上・一度クリア後に30%。
- 難易度：通常／ハード／エキスパート＝敵×1／×2／×3.5、報酬×1／×1.8／×3。推奨Lv＝ボスLv×倍率。

### ワールド
- セレネス王国（world2）：はじまりの街道（チュートリアル）、迷いの森、時計塔、鬼ヶ島の洞窟、氷牙の雪原、
  陽炎の砂漠、黒の塔、星降りの天文台、セレネス王都（宿屋・道具屋・武具屋・買取）。
- 物語の世界（world3、黒の塔クリアで解放）：図書館（宿屋・道具屋）、セレネス学園（武具屋・買取）、9ダンジョン。
- ストーリーは順番ではなく、場所・パーティ・できごとに合わせた会話（`data/talks.json`）。

### 装備
- N／R／SR／SSR／UR のランダム装備（URはエキスパートのみ）。王都で装備箱・買取。

## カードゲーム側
- 40枚デッキのカードバトル。パック、デッキ編集、カード一覧、フリーマッチ（CPU）、トーナメント、ストーリー。
- キャラ選択の並び：1エリ 2アナ 3セレネ 4レイン 5カノン 6ミレイ 7タクミ 8リゼット 9ルミナ 10ステラ …
- オンライン対戦は廃止。

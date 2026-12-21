# Sereness Card Game for Unity（作成中）

ブラウザ版のゲームを、Unity で作りなおしているところです。
このフォルダ（`unity`）が、そのまま Unity のプロジェクトです。

## はじめて開くとき（Windows）

1. **GitHub Desktop** をインストールして、GitHub にサインインする
2. GitHub Desktop の「File → Clone repository」で `sereness-card-rpg` をえらんで、パソコンに保存する
   - 例：`C:\Users\user\Documents\GitHub\sereness-card-rpg`
3. **Unity Hub** の「プロジェクト」→「追加」→「ディスクから追加」で、保存した中の **`unity` フォルダ** をえらぶ
   - Unity のバージョンを聞かれたら、入っているもの（Unity 6）をえらぶ
4. プロジェクトを開く（はじめは 画像の読みこみで 数分かかります）
5. 上の **▶（Play）** を押す。シーンに何も置かなくても 自動で起動します
   - Game の画面の上で「Free Aspect」を **縦長（例：1080x1920 Portrait）** にすると スマホと同じ見た目になります

## 新しい版にするとき（自動更新）

Unity を開くと、新しい版が出ていないか **自動で調べます**。
出ていたら「新しい版があります！」と出るので **「更新する」** を押すだけです。

- 自分で調べるとき：上のメニュー **Sereness → 最新に 更新する**
- いまの版を見る：**Sereness → いまの版を見る**
- 更新で書きかわるのは `Assets/Sereness/` と `Assets/Resources/Sereness/` の中だけです

## 中身

| 場所 | 中身 |
| --- | --- |
| `Assets/Sereness/Scripts/` | プログラム |
| `Assets/Resources/Sereness/` | 画像・音・データ（ブラウザ版から変換したもの） |

- 画面は IMGUI で描いています（シーンやプレハブを作らなくても動く）
- データは `Assets/Resources/Sereness/data/*.json`（ブラウザ版と同じ中身）

## できているところ

- 起動・タイトル画面・BGM
- キャラクターとデータの確認画面（6人の技50種類・パッシブを一覧で見られる）
- カードバトルRPGの戦闘（コマンド式）：たたかう・固有・気力をためる・防御・道具・にげる、敵をタップで狙う、
  技50種類・状態異常・倍速・オート・履歴、勝つと経験値・レベルアップ・技の習得
- エリアを選んで戦う画面（17か所。ふつう・強敵・ボス）

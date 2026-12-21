# Sereness Card Game

カードゲームと、カードバトルRPGが遊べるゲームです。

- **ブラウザ版**（完成版）：`web/` — 公開ページ https://claude.ai/artifact/RZVGfUTcq5HvPWym6P97Fq
- **Unity 版**（作成中）：`unity/`

## ブラウザ版をパソコンで開く

`web/index.html` をブラウザで直接開くと、カードの絵が読みこめません。
`web` フォルダで かんたんなサーバーを動かして開きます。

```bash
cd web
python -m http.server 8000
```

ブラウザで http://localhost:8000 を開きます。

## Unity 版

`unity/README.md` を見てください。

## データ

`data/` に、キャラ・技・パッシブ・ダンジョン・会話などのデータが JSON で入っています。
ブラウザ版を変えたら `node tools/export-data.js` で書き出しなおします（Playwright が必要）。

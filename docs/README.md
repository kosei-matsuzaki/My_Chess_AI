# docs — Chess AI

作品としての説明（概要・見どころ・技術解説）はリポジトリ直下の [README.md](../README.md) にあります。
README の `<!-- portfolio:begin -->` 〜 `<!-- portfolio:end -->` の内側はポートフォリオサイト
（`portfolio-site/src/data/projects.ts`）から生成しているので、直接編集しないでください。

ここは開発者向けの入口です。

| ファイル | 内容 |
| --- | --- |
| [setup.md](setup.md) | Unity のバージョン・Stockfish の準備・シーンの組み立て・実行方法・操作とボタンの説明 |
| [source-map.md](source-map.md) | `My project/Assets/Scripts/` の構成（探索・盤面・描画・検証） |

## 構成

```text
My project/            Unity プロジェクト本体（Unity 2022.3.53f1）
  Assets/Scripts/
    AI/                探索・評価・Stockfish 連携
    Chess/             盤面表現・合法手生成
    Render/            盤・駒・UI・効果音
    Utility/           補助
    AISetting.cs       探索時間と各機能の ON/OFF
    GameSetting.cs     対戦相手・開始局面（FEN）
    testcase.txt       perft（総手数）検証に使う局面
  README.md            セットアップ手順の原本（画面写真を同じ階層に置いているため、ここに残している）
docs/                  このディレクトリ
```

# My Chess AI

Unity (C#) 上で動作する、ゼロから自作したチェス AI と対局アプリケーションです。
ルール実装・指し手生成・評価関数・α-β 探索・置換表・Zobrist ハッシュ・GUI までを単独で設計・実装した個人制作プロジェクトです。

![プレイ画面](docs/images/image-10.png)

---

## 1. 概要

本プロジェクトは「チェスのルールを正確に再現したエンジン」と「対局可能な GUI」、そしてその中核となる「自作 AI」の 3 つを Unity 上で統合したものです。
ライブラリに頼らず、盤面表現・合法手生成・評価関数・探索アルゴリズムをすべて自分で実装し、最終的に世界最強クラスのオープンソースエンジン **Stockfish** とも同条件で対局できるようにしています。

**主な目的**
- AI / アルゴリズムの学習成果として、探索・評価・ハッシュ等の古典的かつ実用的な手法を実装すること
- Unity を用いた GUI アプリケーションとして、操作可能な形で完成させること
- 「動くもの」として就活時のポートフォリオに使えるレベルの完成度にすること

---

## 2. デモ / 機能ハイライト

| 項目 | 内容 |
| --- | --- |
| 対戦モード | Human vs Human / Human vs Self-AI / Human vs Stockfish / AI vs AI |
| 任意局面開始 | FEN 文字列を指定して任意の局面から対局可能 |
| GUI 操作 | 駒のドラッグ移動、合法手のハイライト、右クリックでのマス強調・矢印描画 |
| 効果音 | 通常移動 / 駒取り / キャスリング / 王手 / 昇格 を効果音で区別 |
| 局面情報出力 | 任意のタイミングで FEN / Zobrist Key をログにエクスポート |
| 自動テスト | Perft 風のテストケースを Stockfish の手数と突き合わせて検証 |

操作例：

| Inspector 設定 | プレイ画面 |
| :---: | :---: |
| ![](docs/images/image-2.png) | ![](docs/images/image-10.png) |

---

## 3. 技術スタック

- **Game Engine**: Unity 2022.3.53f1 (LTS) / Unity Hub 3.10.0
- **言語**: C# (.NET / Mono)
- **外部エンジン (任意連携)**: [Stockfish](https://stockfishchess.org/) — `System.Diagnostics.Process` 経由で UCI プロトコルにより通信
- **テキスト描画**: TextMesh Pro
- **対応プラットフォーム**: Windows / macOS (Unity Editor 上での動作を確認)

---

## 4. アーキテクチャ

`Assets/Scripts/` 配下を役割ごとに分割しています。`Chess` がドメインロジック、`AI` が探索エンジン、`Render` が表示層、`Utility` が補助モジュール、ルートが Unity 側のエントリポイントとなります。

```
My project/
├── Assets/
│   ├── Audio/                       # 効果音 (move / capture / check / castle / promote)
│   ├── Image/                       # 駒スプライト
│   ├── Prehabs/                     # マス・駒・UI 用 Prefab
│   ├── Scenes/                      # Unity シーン
│   └── Scripts/
│       ├── AI/
│       │   ├── AIExecutor.cs        # 探索の起動・タイムアウト管理・コルーチン制御
│       │   ├── MyAI.cs              # α-β 探索（反復深化 + Quiescence + 延長）
│       │   ├── Evaluate.cs          # 駒得 + Piece-Square Table + 終盤評価
│       │   ├── MoveOrderer.cs       # 指し手順序付け (PV / 駒取り / 昇格 / 履歴)
│       │   ├── Transposition.cs     # 置換表 (64MB, Zobrist key)
│       │   └── Stockfish.cs         # Stockfish への UCI 接続
│       ├── Chess/
│       │   ├── Board.cs             # 盤面状態・差分更新 (Make / Unmake)
│       │   ├── Move.cs              # 指し手生成 (合法手) + Move 構造体 16bit パッキング
│       │   ├── MoveHelper.cs        # 方向・距離テーブル等の前計算
│       │   ├── GameState.cs         # 履歴管理用ステート
│       │   ├── Piece.cs / PieceList.cs # 駒種・配置リスト
│       │   └── Opponent.cs          # 相手の利きマス計算
│       ├── Render/
│       │   ├── BoardRenderer.cs     # 盤の描画とマウス入力
│       │   ├── PieceRenderer.cs     # 駒スプライト管理
│       │   ├── Sound.cs             # 効果音
│       │   └── UIManager.cs / UIHelper.cs  # ボタン・ダイアログ
│       ├── Utility/
│       │   ├── Fen.cs               # FEN パース／生成
│       │   ├── Zobrist.cs           # Zobrist ハッシュ
│       │   ├── Converter.cs         # 座標変換等
│       │   └── Logger.cs
│       ├── GameSetting.cs           # 対局設定 (相手・FEN・色)
│       ├── AISetting.cs             # AI のオプション設定
│       ├── Test.cs                  # 合法手生成テスト
│       └── testcase.txt             # Perft 用テストケース
│   └── test.unity
├── Packages/
└── ProjectSettings/
docs/
├── SETUP.md                         # セットアップ手順 (画像付き)
└── images/                          # README / SETUP 用の画像
README.md                            # 本ファイル
```

---

## 5. AI の実装ポイント

ゼロから書いた探索・評価エンジンの中で、特に工夫した点を以下にまとめます。

### 5.1 盤面表現と Make / Unmake
- `Board.Square` を `int[64]` の **mailbox 配列**として保持し、駒種は 5bit (色 + 3bit 種) でエンコード。
- 差分更新型の `MakeMove` / `UnmakeMove` を実装し、探索中は `Stack<GameState>` に **キャスリング権・en passant・50 手ルールカウンタ・Zobrist Key** を退避して O(1) で巻き戻し可能。

### 5.2 合法手生成
- ピン・チェック・スライダーの利きを `MoveHelper` の前計算テーブル（方向・端までの距離）で高速化。
- キャスリング、アンパッサン、プロモーションを含む合法手を 1 関数で網羅。`Move` は **16bit (start 6 / target 6 / flag 4)** にパックして探索コストを削減。

### 5.3 探索 — α-β + 反復深化 + Quiescence + 探索延長
- **反復深化 (Iterative Deepening)** で `MaxSearchTime` 内に到達可能な最大深さまで探索し、途中打ち切りに対応。
- **Quiescence Search**（`SearchTrade`）で駒交換まで展開し、地平線効果を抑制。
- **Search Extension**: 王手中・ポーン昇格直前は深さを +1 し、最大 5 段まで延長。
- 主要なオプション（評価・置換表・順序付け・延長）は `AISetting` で個別に ON/OFF でき、それぞれの寄与を比較可能。

### 5.4 評価関数
- 駒の素点 (P=100, N=320, B=330, R=500, Q=900) に、Piece-Square Table を加算。
- 中盤と終盤で別々の PST を用意し、王のテーブル等は **EndgameTransitionEval** で重み補間。
- **Mop-Up Eval**: 終盤の駒数差が大きい時、相手キングを盤の端に追い込むボーナスを追加してチェックメイト難しさを軽減。

### 5.5 順序付け (Move Ordering)
- PV 手（前回反復で最善だった手）→ 駒取り → 昇格 → その他 の順に並べ、α-β カットを最大化。
- 駒取りは MVV-LVA に近い形で「取る駒の価値 − 取られる駒の価値」で優先度を付与。

### 5.6 置換表 (Transposition Table)
- 64MB の固定長配列にして `Zobrist Key % count` をインデックスに採用。
- `ExactFlag / LowerBoundFlag / UpperBoundFlag` の 3 種で α-β の境界情報も格納。
- Zobrist Hashing 用の乱数テーブルは **`Utility/Zobrist.cs`** で初期化し、3 手反復・50 手ルールの判定にも流用。

### 5.7 Stockfish との比較
- `Stockfish.cs` で UCI プロトコルを実装し、`go movetime ...` で同時間条件の対戦を可能に。
- ELO レーティング指定にも対応。
- Perft テスト（`Test.cs`）で **「自作生成器の合計手数 == Stockfish の合計手数」** を確認することで、合法手生成の正しさを担保。

---

## 6. セットアップ・起動方法

セットアップは画像付きで [`docs/SETUP.md`](docs/SETUP.md) にまとめています。簡略版は以下の通りです。

1. リポジトリをクローン
   ```bash
   git clone https://github.com/kosei-matsuzaki/My_Chess_AI.git
   ```
2. Unity Hub から `My project/` を Unity **2022.3.53f1** で開く。
3. `Assets/test.unity` シーンを開き、空の GameObject を作成して各 `*.cs` をアタッチ。
4. （Stockfish と対戦する場合のみ）Stockfish をダウンロードし `Scripts/AI/Stockfish.cs` の `PathToStockfish` を書き換える。
5. Play ボタンで起動。

詳細な Inspector 設定や対局時の操作は [`docs/SETUP.md`](docs/SETUP.md) を参照してください。

---

## 7. 今後の課題 / Known Issues

- AI 戦中の `Undo` ボタンが探索状態を破壊するため未対応（プレイヤー戦のみ動作）。
- Bitboard ではなく mailbox を採用しているため、合法手生成の絶対速度では Stockfish に劣る。
- AI の評価関数は手調整（古典的 PST ベース）であり、ニューラル評価 (NNUE) は未実装。

---

## 8. ライセンス / クレジット

- 本リポジトリのコードは個人制作物です。商用利用や再配布をご検討の場合はご連絡ください。
- Stockfish は GPLv3 に従い公式サイトから取得して利用しています。本リポジトリには Stockfish のバイナリ・ソースコードは含まれません。
- 駒スプライト・効果音は `Assets/Image`, `Assets/Audio` に同梱されています。


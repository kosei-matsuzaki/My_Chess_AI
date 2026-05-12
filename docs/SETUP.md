# セットアップ手順

このドキュメントでは、Unity プロジェクトを開いて AI 対局を起動するまでの具体的な手順を説明します。プロジェクトの概要は [../README.md](../README.md) を参照してください。

## 動作環境
- Unity Hub: 3.10.0
- Unity Editor: 2022.3.53f1（LTS）
- 対応 OS: Windows / macOS（Unity Editor が動作する環境）

## 1. プロジェクトを開く
1. このリポジトリをクローンする。
   ```bash
   git clone https://github.com/kosei-matsuzaki/My_Chess_AI.git
   ```
2. Unity Hub から `My project/` フォルダを「Add project from disk」で追加し、Unity 2022.3.53f1 で開く。
3. `Assets/test.unity` シーンを開く。

## 2. （任意）Stockfish の準備
Stockfish との対局・性能比較を行いたい場合のみ必要です。
1. [Stockfish 公式サイト](https://stockfishchess.org/download) からバイナリをダウンロード。
2. `Assets/Scripts/AI/Stockfish.cs` の `PathToStockfish` をローカルパスに書き換える。
    ```csharp
    public class Stockfish
    {
        // ここを編集
        const string PathToStockfish = "path to your stockfish";
        ...
    }
    ```

## 3. シーンの設定
1. **GameObject の作成**
   - Hierarchy で `Create Empty` を実行し、空の GameObject を作成。

2. **Inspector の設定**
   - **Scripts/GameSetting.cs**
     - 特定の盤面から開始する場合は `Use Custom Fen` にチェックを入れ、`Custom Fen` に FEN 文字列を入力。
     - 対戦相手として「AI」を選択するとオリジナル AI が動作する。

       ![GameSetting Inspector](images/image-1.png)

   - **Scripts/AISetting.cs**
     - `Max Search Time` は探索時間 [ms]。
     - その他のチェックボックスは AI の高速化・評価機能の ON/OFF。

       ![AISetting Inspector](images/image-2.png)

   - **Scripts/Render/UIManager.cs**
     - 添付画像のように Prefab を設定。
     - `Parent Transform` には Canvas を指定。

       ![UIManager Inspector](images/image-3.png)

   - **Scripts/Render/BoardRenderer.cs**
     - Prefab とボードの色を自由に選択。

       ![BoardRenderer Inspector](images/image-4.png)

   - **Scripts/Render/PieceRenderer.cs**
     - `Assets/Image` より適切な駒の画像を設定。

       ![PieceRenderer Inspector](images/image-5.png)

   - **Scripts/Render/Sound.cs**
     - `Assets/Audio` より効果音を設定。

       ![Sound Inspector](images/image-6.png)

   - `Add Component` から `Audio/AudioSource` を追加する。

     ![AudioSource](images/image-7.png)

3. **プロジェクト設定**
   - `Edit/Project Settings/Script Execution Order` を添付画像のように設定。

     ![Script Execution Order](images/image-8.png)

   - `Edit/Project Settings/Tags And Layers` で `Board` レイヤーと `Piece` レイヤーを追加。

     ![Tags And Layers](images/image-9.png)

## 4. 実行
Unity Editor の Play ボタンで起動すると、以下のような画面で対局できます。

![Play View](images/image-10.png)

### 操作方法（マウス）
- 左クリック＆ドラッグ：駒の移動
- 左クリック＆長押し：移動可能マスの表示
- 右クリック：マスのハイライト
- 右クリック＆ドラッグ：矢印の作成

### UI ボタン
- **Game Start** — ゲーム開始。プレイヤー先手であれば、駒を動かすことで自動的に開始する。
- **Undo** — プレイヤー同士の対局時のみ有効（AI 戦では未対応）。
- **Reset** — 盤面を初期化。AI の設定変更や対戦相手の変更後は必ず押す。
- **Export** — その時点での FEN と Zobrist Key をログ出力。
- **Run Test** — デバッグ用。`Assets/Scripts/testcase.txt` の盤面について Stockfish が出した総手数と一致するかを検証してログ出力する（Stockfish が必要）。

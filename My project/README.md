# バージョン
Unity Hub: 3.10.0

Unity: 2022.3.53f1

# 準備(Stockfishを利用する場合)
1. https://stockfishchess.org/download よりダウンロード
2. Scripts/AI/Stockfish.csのStockfishのパスを編集
    ```c#
    using System.Collections.Generic;
    using System.Diagnostics;
    using System.Text.RegularExpressions;

    public class Stockfish
    {
        // ここを編集
        const string PathToStockfish = "path to your stockfish";

        ...
    }
    ```

# 実行方法
1. GameObjectの作成
    - HierarchyよりCreate Empty
2. Inspectorの設定
    - Scripts/GameSetting.cs
        - 特定の盤面から開始する場合はUse Cutsom Fenにチェックを入れ, Custom FenにFENを入力する
        - 「AI」が今回作成したもの
      
          ![alt text](image-1.png)
    - Scripts/AISetting.cs
        - Max Search Timeは探索時間[ms]
        - その他はAIの機能

          ![alt text](image-2.png)
    - Scripts/Render/UIManager.cs
        - 添付画像のようにPrehabを設定
        - Parent TransformにはCanvasを指定

           ![alt text](image-3.png)
    - Scripts/Render/BoardRenderer.cs
        - Prehabとボードの色を自由に選択

          ![alt text](image-4.png)
    - Scripts/Render/PieceRenderer.cs
        - Assets/Imageより適切な駒の画像を設定
     
          ![alt text](image-5.png)
    - Scripts/Render/Sound.cs
        - Assets/Audioより適切な音声を設定
     
          ![alt text](image-6.png)
    - Add ComponentよりAudio/AudioSourceを追加
      
        ![alt text](image-7.png)

3. その他設定
    - Edit/Project Settings/Script Execution Orderを添付画像のように設定
      
        ![alt text](image-8.png)
    - Edit/Project Settings/Tags And LayersからBoardレイヤーとPieceレイヤーを追加
      
        ![alt text](image-9.png)

4. 実行
![alt text](image-10.png)

- マウス操作
    - 左クリック＆ドラッグ：駒の移動
    - 左クリック＆長押し：移動可能マスの表示
    - 右クリック：マスのハイライト
    - 右クリック＆ドラッグ：矢印の作成
- ボタン
    - Game Start
        - ゲームを開始する
        - プレイヤーの手番で開始する場合は, このボタンを押さなくても駒を動かすことで自動的にゲームが開始する
    - Undo
        - プレイヤー同士の試合時のみ利用可能
        - AI戦ではバグる(未修正)
    - Reset
        - リセットボタン
        - AIの設定を変更したり, 対戦相手の変更時は必ず押す必要がある
    - Export
        - その時点でのFENとZobrist Keyをログに出力する
    - Run Test
        - デバッグ用
        - Scripts/testcase.txtに書かれた盤面について総手数が一致するかのチェックを行い, 結果をログに出力する
        - Stockfishのダウンロードが必要

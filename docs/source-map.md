# ソース構成 — Chess AI

`My project/Assets/Scripts/` の中身。作品としての説明は [../README.md](../README.md) にあります。

| パス | 内容 |
| --- | --- |
| `AI/` | 反復深化 αβ 探索・置換表（Zobrist）・move ordering・探索延長・評価関数・Stockfish 連携 |
| `Chess/` | 盤面表現と合法手生成（キャスリング・アンパッサン・成り・50 手ルール） |
| `Render/` | 盤・駒の描画、UI、効果音 |
| `Utility/` | 補助クラス |
| `AISetting.cs` | 探索時間（`Max Search Time` [ms]）と、比較したい探索・評価機能の ON/OFF |
| `GameSetting.cs` | 対戦相手の選択と、開始局面の指定（`Use Custom Fen` + FEN） |
| `Test.cs` / `testcase.txt` | perft（総手数）の一致テスト。`Run Test` ボタンから実行し、Stockfish の出力と突き合わせる |

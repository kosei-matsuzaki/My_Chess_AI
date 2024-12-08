using System.Collections.Generic;
using System;
using UnityEngine;

public static class Board
{    
    // ボード・ピース管理配列
    public static int[] Square = new int[64];
    public static List<PieceList> PieceLists = new List<PieceList>();
    
    // ゲームの進行状況
    public static int Status = GameStatus.BeforeGame;
    public static int Result = GameResult.None;
    public static bool PlayerInCheck = false;
    public static List<Move> MoveHistory = new List<Move> ();

    // 手番
    public static int ColorToMove = Piece.White;
    public static bool IsWhiteToMove = true;

    // 選択状況の記録変数
    public static int PreviousStartSquare = -1;
    public static int StartSquare = -1;
    public static int TargetSquare = -1;

    // ルール上の変数
    // アンパサン対象のマス
    public static int EnPassantTargetSquare = -1;

    // キャスリング状況
    public static bool WhiteQueenSideCastleAvailable = false;
    public static bool WhiteKingSideCastleAvailable = false;
    
    public static bool BlackQueenSideCastleAvailable = false;
    public static bool BlackKingSideCastleAvailable = false;

    // 相手の状況
    public static HashSet<int> OpponentAttackingSquares;
    public static HashSet<int> OpponentAttackingSquaresByPawns;
    public static int OpponentCheckingPiecesCount;
    public static HashSet<int> OpponentCheckRelatedSquares;
    public static List<HashSet<int>> OpponentPinningSquaresLists;
    public static int OpponentEnpassantExceptionTargetSquare;



    // 初期化のコールバック変数
    public static event Action InitCallback;

    // 描画のコールバック変数
    public static event Action RenderPieceCallback;
    public static event Action RenderBoardCallback;

    // ゲーム結果のコールバック変数
    public static event Action ResultCallback;

    // 初期化コールバック
    public static void Reset() {
        InitCallback.Invoke();
    }

    // 初期化
    public static void Initialize(string fen) {
        // fenから変数等更新
        LoadPosition(fen);

        // ゲームステータスの初期化
        Status = GameStatus.BeforeGame;

        // 履歴の初期化
        MoveHistory.Clear();

        // その他変数の初期化
        PreviousStartSquare = -1;
        StartSquare = -1;
        TargetSquare = -1;
        PlayerInCheck = false;

        // 候補手の予測
        MoveGenerator.GenerateMoves();

        // 再描画
        RenderAll();
    }

    public static void LoadPosition (string fen) {
        // ボード・ピース管理配列の初期化
        Square = new int[64];
        PieceLists.Clear();
        for (int i = 0; i < 32; i++)
        {
            PieceLists.Add(new PieceList());
        }

        // FENの読み込み
        FenUtility.PostitionInfo posInfo = FenUtility.PostionFromFen(fen);

        // 変数設定
        for (int squareIndex = 0; squareIndex < 64; squareIndex++) {
            int piece = posInfo.Squares[squareIndex];

            if (piece != Piece.None) {
                Square[squareIndex] = piece;
                PieceLists[piece].AddPieceAtSquare(squareIndex);
            }
        }

        ColorToMove = posInfo.WhiteToMove ? Piece.White : Piece.Black;
        IsWhiteToMove = posInfo.WhiteToMove;

        WhiteKingSideCastleAvailable = posInfo.WhiteKingSideCastleAvailable;
        WhiteQueenSideCastleAvailable = posInfo.WhiteQueenSideCastleAvailable;
        BlackKingSideCastleAvailable = posInfo.BlackKingSideCastleAvailable;
        BlackQueenSideCastleAvailable = posInfo.BlackQueenSideCastleAvailable;

        EnPassantTargetSquare = posInfo.EnPassantTargetSquare;
    }

    public static void ExportPosition () {
        FenUtility.PostitionInfo position = new FenUtility.PostitionInfo(
            Square,
            IsWhiteToMove,
            EnPassantTargetSquare,
            WhiteKingSideCastleAvailable,
            WhiteQueenSideCastleAvailable,
            BlackKingSideCastleAvailable,
            BlackQueenSideCastleAvailable
        );
        string fen = FenUtility.PositionToFen(position);
        Logger.Log($"Exported FEN: {fen}");

        ulong hash = ZobristHashing.ComputeHash(0);
        Logger.Log($"Zobrist Hashing: {hash}");
    }

    // レンダリング
    public static void RenderAll() {
        RenderBoardCallback.Invoke();
        RenderPieceCallback.Invoke();
    }

    // ボードの再描画
    public static void RenderBoard(int target, int prevStart, int start) {
        TargetSquare = target;
        PreviousStartSquare = prevStart;
        StartSquare = start;
        RenderBoardCallback.Invoke();
    }

    // 手の実行
    public static void MakeMoveAndRenderPieces(Move move) {
        // ゲームが始まっていなかったら開始する
        Status = GameStatus.InGame;
        
        // 盤面の更新
        MakeMove(move);

        // 履歴への追加
        MoveHistory.Add(move);
        
        // 候補手の更新
        MoveGenerator.GenerateMoves();

        // ゲームの終了
        if (MoveGenerator.moves.Count == 0) {
            Status = GameStatus.AfterGame;
            if (PlayerInCheck) {
                Result = IsWhiteToMove ? GameResult.WinnerBlack : GameResult.WinnerWhite;
            } else {
                Result = GameResult.Stalemate;
            }
            ResultCallback.Invoke();
        }

        // ボードの再描画
        RenderPieceCallback.Invoke();
    }

    // 手のやり直し
    public static void UnmakeMoveAndRenderPieces() {
        Status = GameStatus.InGame;

        int undoIndex = MoveHistory.Count - 1;
        if (undoIndex >= 0) {
            // 盤面の更新
            UnmakeMove(MoveHistory[undoIndex]);

            // 履歴の削除
            MoveHistory.RemoveAt(undoIndex);
            
            // 候補手の更新
            MoveGenerator.GenerateMoves();

            // 選択情報の更新
            TargetSquare = undoIndex > 0 ? MoveHistory[undoIndex - 1].TargetSquare : -1;
            PreviousStartSquare = undoIndex > 0 ? MoveHistory[undoIndex - 1].StartSquare : -1;
            StartSquare = -1;

            // 再描画
            RenderBoardCallback.Invoke();
            RenderPieceCallback.Invoke();
        }
    }


    // 駒を動かす
    public static void MakeMove(Move move) {
        int startSquare = move.StartSquare;
        int targetSquare = move.TargetSquare;

        int pieceToMove = Square[startSquare];
        int pieceToCapture = move.TargetPiece;
        int pieceToPromote = move.PromotePieceType | BoardHelper.FriendlyColor();

        // アンパサン
        if (EnPassantTargetSquare != -1) {
            EnPassantTargetSquare = -1;
        }

        switch(move.Type) {
            case MoveType.Enpassant: // ポーンの移動 & 相手のダブルポーンを削除

                int direction = IsWhiteToMove ? -1 : 1;

                // 相手のダブルポーンの削除
                BoardHelper.UpdateSquare(targetSquare + 8 * direction, Piece.None);
                PieceLists[Piece.Pawn | BoardHelper.OpponentColor()].RemovePieceAtSquare(targetSquare + 8 * direction);

                // ポーンの移動元
                BoardHelper.UpdateSquare(startSquare, Piece.None);
                PieceLists[pieceToMove].RemovePieceAtSquare(startSquare);

                // ポーンの移動先
                BoardHelper.UpdateSquare(targetSquare, pieceToMove);
                PieceLists[pieceToMove].AddPieceAtSquare(targetSquare);

                break;

            case MoveType.DoublePawn: // ポーンの移動 & アンパサン対象の更新

                // ポーンの移動元
                BoardHelper.UpdateSquare(startSquare, Piece.None);
                PieceLists[pieceToMove].RemovePieceAtSquare(startSquare);

                // ポーンの移動先
                BoardHelper.UpdateSquare(targetSquare, pieceToMove);
                PieceLists[pieceToMove].AddPieceAtSquare(targetSquare);

                // アンパサン対象の更新
                EnPassantTargetSquare = (startSquare + targetSquare) / 2;

                break;
            
            case MoveType.Promote: // 移動元の削除 & プロモーションした駒の追加

                // 移動元の削除
                BoardHelper.UpdateSquare(startSquare, Piece.None);
                PieceLists[pieceToMove].RemovePieceAtSquare(startSquare);

                // プロモーションした駒の追加
                BoardHelper.UpdateSquare(targetSquare, pieceToPromote | ColorToMove);
                PieceLists[pieceToPromote].AddPieceAtSquare(targetSquare);
                break;

            case MoveType.CaptureAndPromote: // 移動元の削除 & キャプチャした駒の削除 & プロモーションした駒の追加

                // 移動元の削除
                BoardHelper.UpdateSquare(startSquare, Piece.None);
                PieceLists[pieceToMove].RemovePieceAtSquare(startSquare);

                // キャプチャした駒の削除
                PieceLists[pieceToCapture].RemovePieceAtSquare(targetSquare);

                // プロモーションした駒の追加
                BoardHelper.UpdateSquare(targetSquare, pieceToPromote | ColorToMove);
                PieceLists[pieceToPromote].AddPieceAtSquare(targetSquare);

                break;

            case MoveType.Castle: // キングの移動 & ルークの移動 & キャスリング状況の更新

                // キングの移動元
                BoardHelper.UpdateSquare(startSquare, Piece.None);
                PieceLists[pieceToMove].RemovePieceAtSquare(startSquare);

                // キングの移動先
                BoardHelper.UpdateSquare(targetSquare, pieceToMove);
                PieceLists[pieceToMove].AddPieceAtSquare(targetSquare);


                if (BoardHelper.File(targetSquare) == 6) { // King Side Castle

                    // ルークの移動元
                    BoardHelper.UpdateSquare(targetSquare + 1, Piece.None);
                    PieceLists[Piece.Rook | BoardHelper.FriendlyColor()].RemovePieceAtSquare(targetSquare + 1);

                    // ルークの移動先
                    BoardHelper.UpdateSquare(targetSquare - 1, Piece.Rook | ColorToMove);
                    PieceLists[Piece.Rook | BoardHelper.FriendlyColor()].AddPieceAtSquare(targetSquare - 1);

                } else { // Queen Side castle

                    // ルークの移動元
                    BoardHelper.UpdateSquare(targetSquare - 2, Piece.None);
                    PieceLists[Piece.Rook | BoardHelper.FriendlyColor()].RemovePieceAtSquare(targetSquare -2);
                    
                    // ルークの移動先
                    BoardHelper.UpdateSquare(targetSquare + 1, Piece.Rook | ColorToMove);
                    PieceLists[Piece.Rook | BoardHelper.FriendlyColor()].AddPieceAtSquare(targetSquare + 1);

                }

                // キャスリング状況の更新
                if (IsWhiteToMove) {
                    WhiteQueenSideCastleAvailable = false;
                    WhiteKingSideCastleAvailable = false;
                } else {
                    BlackQueenSideCastleAvailable = false;
                    BlackKingSideCastleAvailable = false;
                }
                break;

            case MoveType.Capture: // 駒の移動 & キャプチャした駒の削除 & キャスリング状況の更新
                
                // キャスリング状況の更新
                if (Piece.IsType(pieceToCapture, Piece.Rook)) {
                    if (IsWhiteToMove) {
                        if (BoardHelper.File(targetSquare) == 7 & BlackKingSideCastleAvailable) {
                            BlackKingSideCastleAvailable = false;
                        } else if (BoardHelper.File(targetSquare) == 0 & BlackQueenSideCastleAvailable) {
                            BlackQueenSideCastleAvailable = false;
                        }
                    } else {
                        if (BoardHelper.File(targetSquare) == 7 & WhiteKingSideCastleAvailable) {
                            WhiteKingSideCastleAvailable = false;
                        } else if (BoardHelper.File(targetSquare) == 0 & WhiteQueenSideCastleAvailable) {
                            WhiteQueenSideCastleAvailable = false;
                        }
                    }
                }
                UpdateCastlingAvailable(startSquare);

                // 移動元の削除
                BoardHelper.UpdateSquare(startSquare, Piece.None);
                PieceLists[pieceToMove].RemovePieceAtSquare(startSquare);

                // キャプチャした駒の削除
                PieceLists[pieceToCapture].RemovePieceAtSquare(targetSquare);

                // プロモーションした駒の追加
                BoardHelper.UpdateSquare(targetSquare, pieceToMove);
                PieceLists[pieceToMove].AddPieceAtSquare(targetSquare);

                break;

            default: // 駒の移動 & キャスリング状況の更新

                // キャスリング状況の更新
                UpdateCastlingAvailable(startSquare);

                // 移動元
                BoardHelper.UpdateSquare(startSquare, Piece.None);
                PieceLists[pieceToMove].RemovePieceAtSquare(startSquare);

                // 移動先
                BoardHelper.UpdateSquare(targetSquare, pieceToMove);
                PieceLists[pieceToMove].AddPieceAtSquare(targetSquare);
                break;
        }

        // 手番の更新
        BoardHelper.ChangeColorToMove();
    }

    // キャスリング状況の更新
    public static void UpdateCastlingAvailable(int startSquare) {
        if (Piece.IsType(Square[startSquare], Piece.King)) {
            if (IsWhiteToMove & (WhiteQueenSideCastleAvailable || WhiteKingSideCastleAvailable)) {
                WhiteQueenSideCastleAvailable = false;
                WhiteKingSideCastleAvailable = false;
            } else if (!IsWhiteToMove & (BlackQueenSideCastleAvailable || BlackKingSideCastleAvailable)) {
                BlackQueenSideCastleAvailable = false;
                BlackKingSideCastleAvailable = false;
            }
        } else if (Piece.IsType(Square[startSquare], Piece.Rook)) {
            if (IsWhiteToMove) {
                if (BoardHelper.File(startSquare) == 7 & WhiteKingSideCastleAvailable) {
                    WhiteKingSideCastleAvailable = false;
                } else if (BoardHelper.File(startSquare) == 0 & WhiteQueenSideCastleAvailable) {
                    WhiteQueenSideCastleAvailable = false;
                }
            } else {
                if (BoardHelper.File(startSquare) == 7 & BlackKingSideCastleAvailable) {
                    BlackKingSideCastleAvailable = false;
                } else if (BoardHelper.File(startSquare) == 0 & BlackQueenSideCastleAvailable) {
                    BlackQueenSideCastleAvailable = false;
                }
            }
        }
    }

    // 駒を戻す
    public static void UnmakeMove(Move move) {
        // 手番の更新
        BoardHelper.ChangeColorToMove();

        int startSquare = move.StartSquare;
        int targetSquare = move.TargetSquare;
        int pieceToUnmake = Square[targetSquare];
        int pieceToRevive = move.TargetPiece;
        int pieceToPromote = move.PromotePieceType | BoardHelper.FriendlyColor();

        switch (move.Type) {
            case MoveType.Enpassant: // ポーンの復元 & 相手のダブルポーンを復元
                int direction = IsWhiteToMove ? -1 : 1;

                // ポーンの移動先の削除
                BoardHelper.UpdateSquare(targetSquare, pieceToRevive);
                PieceLists[pieceToUnmake].RemovePieceAtSquare(targetSquare);

                // ポーンの移動元の復元
                BoardHelper.UpdateSquare(startSquare, pieceToUnmake);
                PieceLists[pieceToUnmake].AddPieceAtSquare(startSquare);

                // ダブルポーンを復元
                BoardHelper.UpdateSquare(targetSquare + 8 * direction, Piece.Pawn | BoardHelper.OpponentColor());
                PieceLists[Piece.Pawn | BoardHelper.OpponentColor()].AddPieceAtSquare(targetSquare + 8 * direction);

                break;

            case MoveType.Promote: // ポーンの移動元の復元 & プロモーションした駒の削除

                // プロモーションした駒の削除
                BoardHelper.UpdateSquare(targetSquare, pieceToRevive);
                PieceLists[pieceToPromote].RemovePieceAtSquare(targetSquare);

                // ポーンの移動元の復元
                BoardHelper.UpdateSquare(startSquare, Piece.Pawn | BoardHelper.FriendlyColor());
                PieceLists[Piece.Pawn | BoardHelper.FriendlyColor()].AddPieceAtSquare(startSquare);

                break;

            case MoveType.CaptureAndPromote: // ポーンの移動元の復元 & プロモーションした駒の削除 & キャプチャした駒の復元

                // プロモーションした駒の削除
                PieceLists[pieceToPromote].RemovePieceAtSquare(targetSquare);

                // ポーンの移動元の復元
                BoardHelper.UpdateSquare(startSquare, Piece.Pawn | BoardHelper.FriendlyColor());
                PieceLists[Piece.Pawn | BoardHelper.FriendlyColor()].AddPieceAtSquare(startSquare);

                // キャプチャした駒の復元
                BoardHelper.UpdateSquare(targetSquare, pieceToRevive);
                PieceLists[pieceToRevive].AddPieceAtSquare(targetSquare);

                break;

            case MoveType.Castle: // キングの復元 & ルークの復元

                // キングの移動先の削除
                BoardHelper.UpdateSquare(targetSquare, pieceToRevive);
                PieceLists[pieceToUnmake].RemovePieceAtSquare(targetSquare);

                // キングの移動元の復元
                BoardHelper.UpdateSquare(startSquare, pieceToUnmake);
                PieceLists[pieceToUnmake].AddPieceAtSquare(startSquare);

                if (BoardHelper.File(targetSquare) == 6) { // short castle

                    // ルークの移動先の削除
                    BoardHelper.UpdateSquare(targetSquare - 1, Piece.None);
                    PieceLists[Piece.Rook | BoardHelper.FriendlyColor()].RemovePieceAtSquare(targetSquare - 1);
                    
                    // ルークの移動元の復元
                    BoardHelper.UpdateSquare(targetSquare + 1, Piece.Rook | BoardHelper.FriendlyColor());
                    PieceLists[Piece.Rook | BoardHelper.FriendlyColor()].AddPieceAtSquare(targetSquare + 1);

                } else { // long castle

                    // ルークの移動先の削除
                    BoardHelper.UpdateSquare(targetSquare + 1, Piece.None);
                    PieceLists[Piece.Rook | BoardHelper.FriendlyColor()].RemovePieceAtSquare(targetSquare + 1);

                    // ルークの移動元の復元
                    BoardHelper.UpdateSquare(targetSquare - 2, Piece.Rook | BoardHelper.FriendlyColor());
                    PieceLists[Piece.Rook | BoardHelper.FriendlyColor()].AddPieceAtSquare(targetSquare - 2);

                }
                break;

            case MoveType.Capture: // 駒の復元 & キャプチャされた駒の復元

                // 駒の移動先の削除
                PieceLists[pieceToUnmake].RemovePieceAtSquare(targetSquare);

                // キャプチャされた駒の復元
                BoardHelper.UpdateSquare(targetSquare, pieceToRevive);
                PieceLists[pieceToRevive].AddPieceAtSquare(targetSquare);

                // 駒の移動元の復元
                BoardHelper.UpdateSquare(startSquare, pieceToUnmake);
                PieceLists[pieceToUnmake].AddPieceAtSquare(startSquare);
                break;
                
            default: // 駒の移動

                // 駒の移動先の削除
                BoardHelper.UpdateSquare(targetSquare, pieceToRevive);
                PieceLists[pieceToUnmake].RemovePieceAtSquare(targetSquare);

                // 駒の移動元の復元
                BoardHelper.UpdateSquare(startSquare, pieceToUnmake);
                PieceLists[pieceToUnmake].AddPieceAtSquare(startSquare);
                break;
        }

        // パラメータの復元
        EnPassantTargetSquare = move.CacheEnPassantTargetSquare;
        WhiteQueenSideCastleAvailable = move.CacheWhiteQueenSideCastleAvailable;
        WhiteKingSideCastleAvailable = move.CacheWhiteKingSideCastleAvailable;
        BlackQueenSideCastleAvailable = move.CacheBlackQueenSideCastleAvailable;
        BlackKingSideCastleAvailable = move.CacheBlackKingSideCastleAvailable;
    }

}

public static class BoardHelper {

    public const int WhiteIndex = 0;
    public const int BlackIndex = 1;

    public static void UpdateSquare(int square, int piece) {
        Board.Square[square] = piece;
    }
    
    public static int ColorIndexFromColor(int color) {
        if (Piece.IsColor(color, Piece.White)) {
            return WhiteIndex;
        } else if (Piece.IsColor(color, Piece.Black)) {
            return BlackIndex;
        }
        return -1;
    }

    public static void ChangeColorToMove() {
        Board.ColorToMove ^= Piece.White ^ Piece.Black;
        Board.IsWhiteToMove = !Board.IsWhiteToMove;
    }
    public static int FriendlyColor() {
        return Board.ColorToMove;
    }

    public static int OpponentColor() {
        return Board.IsWhiteToMove ? Piece.Black : Piece.White;
    }

    public static int OppositeColor(int color) {
        return color == Piece.White ? Piece.Black : Piece.White;
    }

    public static bool IsLightSquare (int index) {
        return (File(index) + Rank(index)) % 2 != 0;
    }

    public static int Rank (int index) {
        return index / 8;
    }

    public static int File (int index) {
        return index % 8;
    }

    public static int SquareIndex(int rank, int file) {
        return rank * 8 + file;
    }
    
    public static bool IllegalSquare(int square) {
        return 0 > square || square > 63;
    }
}

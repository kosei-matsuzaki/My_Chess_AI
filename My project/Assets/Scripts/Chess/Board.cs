using System.Collections.Generic;
using System;
using UnityEngine;

public static class Board
{    
    // ボード・ピース管理配列
    public static int[] Square = new int[64];
    public static List<PieceList> PieceLists = new List<PieceList>();
    public static int RemainingPieceCount = 0;
    public static ulong ZobristKey;

    // 評価値
    public static int[] EvaluationValue = new int[2];
    
    // ゲームの進行状況
    public static int Status = GameStatus.BeforeGame;
    public static int Result = GameResult.None;
    public static bool PlayerInCheck = false;
    public static Stack<Move> MoveHistory = new Stack<Move> ();
    public static Stack<ulong> ZobristKeyHistory = new Stack<ulong> ();

    // 手番
    public static int ColorToMove = Piece.White;
    public static bool IsWhiteToMove = true;

    // 選択状況の記録変数
    public static int PreviousStartSquare = -1;
    public static int StartSquare = -1;
    public static int TargetSquare = -1;

    // ルール上の変数
    // アンパサン対象のマス
    public static int EnPassantTargetSquare = 0;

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
    public static void Reset() 
    {
        InitCallback.Invoke();
    }

    // 初期化
    public static void Initialize(string fen) 
    {
        // ゲームステータスの初期化
        Status = GameStatus.BeforeGame;

        // 履歴の初期化
        MoveHistory.Clear();
        ZobristKeyHistory.Clear();

        // fenから変数等更新
        LoadPosition(fen);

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

    public static void LoadPosition (string fen) 
    {
        // ボード・ピース管理配列の初期化
        Square = new int[64];
        PieceLists.Clear();
        for (int i = 0; i < 32; i++)
        {
            PieceLists.Add(new PieceList());
        }

        RemainingPieceCount = 0;
        EvaluationValue = new int[2];

        // FENの読み込み
        FenUtility.PostitionInfo posInfo = FenUtility.PostionFromFen(fen);

        // 変数設定
        for (int squareIndex = 0; squareIndex < 64; squareIndex++) 
        {
            int piece = posInfo.Squares[squareIndex];

            if (piece != Piece.None) 
            {
                Square[squareIndex] = piece;
                RemainingPieceCount ++;
                PieceLists[piece].AddPieceAtSquare(squareIndex);
            }
        }


        // 評価値の初期設定
        for (int index = 0; index < 64; index ++) 
        {
            if (Square[index] != Piece.None) 
            {
                Evaluation.UpdateEvaluationValue(index, Piece.Type(Square[index]), Piece.Color(Board.Square[index]), Evaluation.Add);
            }
        }

        ColorToMove = posInfo.WhiteToMove ? Piece.White : Piece.Black;
        IsWhiteToMove = posInfo.WhiteToMove;

        WhiteKingSideCastleAvailable = posInfo.WhiteKingSideCastleAvailable;
        WhiteQueenSideCastleAvailable = posInfo.WhiteQueenSideCastleAvailable;
        BlackKingSideCastleAvailable = posInfo.BlackKingSideCastleAvailable;
        BlackQueenSideCastleAvailable = posInfo.BlackQueenSideCastleAvailable;

        EnPassantTargetSquare = posInfo.EnPassantTargetSquare;

        // ハッシュ値
        ZobristKey = ZobristHashing.ComputeHash();
        ZobristKeyHistory.Push(ZobristKey);
    }

    public static void ExportPosition () 
    {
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

        Logger.Log($"Zobrist Key: {ZobristKey}");
    }

    // レンダリング
    public static void RenderAll() 
    {
        RenderBoardCallback.Invoke();
        RenderPieceCallback.Invoke();
    }

    // ボードの再描画
    public static void RenderBoard(int target, int prevStart, int start) 
    {
        TargetSquare = target;
        PreviousStartSquare = prevStart;
        StartSquare = start;
        RenderBoardCallback.Invoke();
    }

    // 手の実行
    public static void MakeMoveAndRenderPieces(Move move) 
    {
        // ゲームが始まっていなかったら開始する
        Status = GameStatus.InGame;
        
        // 盤面の更新
        MakeMove(move);
        
        // 候補手の更新
        MoveGenerator.GenerateMoves();

        // ゲームの終了
        if (MoveGenerator.moves.Count == 0) 
        {
            Status = GameStatus.AfterGame;
            if (PlayerInCheck) 
            {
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
    public static void UnmakeMoveAndRenderPieces() 
    {
        Status = GameStatus.InGame;

        if (MoveHistory.Count >= 0) 
        {
            // 盤面の更新
            UnmakeMove(MoveHistory.Peek());
            
            // 候補手の更新
            MoveGenerator.GenerateMoves();

            // 選択情報の更新
            TargetSquare = MoveHistory.Count > 0 ? MoveHistory.Peek().TargetSquare : -1;
            PreviousStartSquare = MoveHistory.Count > 0 ? MoveHistory.Peek().StartSquare : -1;
            StartSquare = -1;

            // 再描画
            RenderBoardCallback.Invoke();
            RenderPieceCallback.Invoke();
        }
    }


    // 駒を動かす
    public static void MakeMove(Move move) 
    {
        int startSquare = move.StartSquare;
        int targetSquare = move.TargetSquare;

        int startPiece = Square[startSquare];
        int targetPiece = move.TargetPiece;

        int promotePieceType = MoveHelper.PromotePieceTypeByFlag(move.MoveFlag);

        switch (move.MoveFlag) 
        {
            case Move.NoFlag:
                // 移動元の削除
                Square[startSquare] = Piece.None;
                PieceLists[startPiece].RemovePieceAtSquare(startSquare);
                Evaluation.UpdateEvaluationValue(startSquare, startPiece, BoardHelper.FriendlyColor(), Evaluation.Delete);

                // 移動先の追加
                Square[targetSquare] = startPiece;
                PieceLists[startPiece].AddPieceAtSquare(targetSquare);
                Evaluation.UpdateEvaluationValue(targetSquare, startPiece, BoardHelper.FriendlyColor(), Evaluation.Add);

                // アンパサン対象の更新
                EnPassantTargetSquare = 0;

                // ルークまたはキングの移動によるキャスリングの更新
                UpdateCastlingAvailableBySelfMove(startSquare, startPiece);
                break;
            
            case Move.CaptureFlag:
                // 移動元の削除
                Square[startSquare] = Piece.None;
                PieceLists[startPiece].RemovePieceAtSquare(startSquare);
                Evaluation.UpdateEvaluationValue(startSquare, startPiece, BoardHelper.FriendlyColor(), Evaluation.Delete);

                // 移動先の追加
                Square[targetSquare] = startPiece;
                PieceLists[startPiece].AddPieceAtSquare(targetSquare);
                Evaluation.UpdateEvaluationValue(targetSquare, startPiece, BoardHelper.FriendlyColor(), Evaluation.Add);

                // キャプチャによる更新
                PieceLists[targetPiece].RemovePieceAtSquare(targetSquare);
                Evaluation.UpdateEvaluationValue(targetSquare, targetPiece, BoardHelper.OpponentColor(), Evaluation.Delete);

                if (Piece.IsType(targetPiece, Piece.Rook)) 
                {
                    UpdateCastlingAvailableByRookCapture(targetSquare);
                }

                RemainingPieceCount --;

                // アンパサン対象の更新
                EnPassantTargetSquare = 0;

                // ルークまたはキングの移動によるキャスリングの更新
                UpdateCastlingAvailableBySelfMove(startSquare, startPiece);
                break;
            
            case Move.EnPassantCaptureFlag:
                // 移動元の削除
                Square[startSquare] = Piece.None;
                PieceLists[startPiece].RemovePieceAtSquare(startSquare);
                Evaluation.UpdateEvaluationValue(startSquare, startPiece, BoardHelper.FriendlyColor(), Evaluation.Delete);

                // 移動先の追加
                Square[targetSquare] = startPiece;
                PieceLists[startPiece].AddPieceAtSquare(targetSquare);
                Evaluation.UpdateEvaluationValue(targetSquare, startPiece, BoardHelper.FriendlyColor(), Evaluation.Add);

                // キャプチャによる更新
                int direction = IsWhiteToMove ? -1 : 1;
                Square[targetSquare + 8 * direction] = Piece.None;
                PieceLists[Piece.Pawn | BoardHelper.OpponentColor()].RemovePieceAtSquare(targetSquare + 8 * direction);
                Evaluation.UpdateEvaluationValue(targetSquare + 8 * direction, Piece.Pawn, BoardHelper.OpponentColor(), Evaluation.Delete);

                RemainingPieceCount --;

                // アンパサン対象の更新
                EnPassantTargetSquare = 0;
                break;

            case Move.DoublePawnFlag:
                // 移動元の削除
                Square[startSquare] = Piece.None;
                PieceLists[startPiece].RemovePieceAtSquare(startSquare);
                Evaluation.UpdateEvaluationValue(startSquare, startPiece, BoardHelper.FriendlyColor(), Evaluation.Delete);

                // 移動先の追加
                Square[targetSquare] = startPiece;
                PieceLists[startPiece].AddPieceAtSquare(targetSquare);
                Evaluation.UpdateEvaluationValue(targetSquare, startPiece, BoardHelper.FriendlyColor(), Evaluation.Add);

                // アンパサン対象の更新
                EnPassantTargetSquare = (startSquare + targetSquare) / 2;
                break;

            case Move.PromoteToBishopFlag:
            case Move.PromoteToKnightFlag:
            case Move.PromoteToRookFlag:
            case Move.PromoteToQueenFlag:
                // 移動元の削除
                Square[startSquare] = Piece.None;
                PieceLists[startPiece].RemovePieceAtSquare(startSquare);
                Evaluation.UpdateEvaluationValue(startSquare, startPiece, BoardHelper.FriendlyColor(), Evaluation.Delete);

                // 移動先の追加
                Square[targetSquare] = promotePieceType | ColorToMove;
                PieceLists[promotePieceType | ColorToMove].AddPieceAtSquare(targetSquare);
                Evaluation.UpdateEvaluationValue(targetSquare, promotePieceType, BoardHelper.FriendlyColor(), Evaluation.Add);
                
                // アンパサン対象の更新
                EnPassantTargetSquare = 0;
                break;
            
            case Move.PromoteToBishopFlag | Move.CaptureFlag:
            case Move.PromoteToKnightFlag | Move.CaptureFlag:
            case Move.PromoteToRookFlag | Move.CaptureFlag:
            case Move.PromoteToQueenFlag | Move.CaptureFlag:
                // 移動元の削除
                Square[startSquare] = Piece.None;
                PieceLists[startPiece].RemovePieceAtSquare(startSquare);
                Evaluation.UpdateEvaluationValue(startSquare, startPiece, BoardHelper.FriendlyColor(), Evaluation.Delete);

                // 移動先の追加
                Square[targetSquare] = promotePieceType | ColorToMove;
                PieceLists[promotePieceType | ColorToMove].AddPieceAtSquare(targetSquare);
                Evaluation.UpdateEvaluationValue(targetSquare, promotePieceType, BoardHelper.FriendlyColor(), Evaluation.Add);

                // キャプチャによる更新
                PieceLists[targetPiece].RemovePieceAtSquare(targetSquare);
                Evaluation.UpdateEvaluationValue(targetSquare, targetPiece, BoardHelper.OpponentColor(), Evaluation.Delete);

                if (Piece.IsType(targetPiece, Piece.Rook)) 
                {
                    UpdateCastlingAvailableByRookCapture(targetSquare);
                }

                RemainingPieceCount --;
                
                // アンパサン対象の更新
                EnPassantTargetSquare = 0;
                break;

            case Move.CastleFlag:
                // 移動元の削除
                Square[startSquare] = Piece.None;
                PieceLists[startPiece].RemovePieceAtSquare(startSquare);
                Evaluation.UpdateEvaluationValue(startSquare, startPiece, BoardHelper.FriendlyColor(), Evaluation.Delete);

                // 移動先の追加
                Square[targetSquare] = startPiece;
                PieceLists[startPiece].AddPieceAtSquare(targetSquare);
                Evaluation.UpdateEvaluationValue(targetSquare, startPiece, BoardHelper.FriendlyColor(), Evaluation.Add);

                // アンパサン対象の更新
                EnPassantTargetSquare = 0;

                // キャスリング
                if (BoardHelper.File(targetSquare) == 6) 
                {
                    // ルークの移動元
                    Square[targetSquare + 1] = Piece.None;
                    PieceLists[Piece.Rook | BoardHelper.FriendlyColor()].RemovePieceAtSquare(targetSquare + 1);
                    Evaluation.UpdateEvaluationValue(targetSquare + 1, Piece.Rook, BoardHelper.FriendlyColor(), Evaluation.Delete);

                    // ルークの移動先
                    Square[targetSquare - 1] = Piece.Rook | ColorToMove;
                    PieceLists[Piece.Rook | BoardHelper.FriendlyColor()].AddPieceAtSquare(targetSquare - 1);
                    Evaluation.UpdateEvaluationValue(targetSquare - 1, Piece.Rook, BoardHelper.FriendlyColor(), Evaluation.Add);
                } else 
                {
                    // ルークの移動元
                    Square[targetSquare - 2] = Piece.None;
                    PieceLists[Piece.Rook | BoardHelper.FriendlyColor()].RemovePieceAtSquare(targetSquare - 2);
                    Evaluation.UpdateEvaluationValue(targetSquare - 2, Piece.Rook, BoardHelper.FriendlyColor(), Evaluation.Delete);
                    
                    // ルークの移動先
                    Square[targetSquare + 1] = Piece.Rook | ColorToMove;
                    PieceLists[Piece.Rook | BoardHelper.FriendlyColor()].AddPieceAtSquare(targetSquare + 1);
                    Evaluation.UpdateEvaluationValue(targetSquare + 1, Piece.Rook, BoardHelper.FriendlyColor(), Evaluation.Add);
                }

                // キャスリング状況の更新
                if (IsWhiteToMove) 
                {
                    WhiteQueenSideCastleAvailable = false;
                    WhiteKingSideCastleAvailable = false;
                } else 
                {
                    BlackQueenSideCastleAvailable = false;
                    BlackKingSideCastleAvailable = false;
                }
                break;
        }

        // 履歴の追加
        MoveHistory.Push(move);
        ZobristKey = ZobristHashing.UpdateHash(ZobristKey, startPiece, move);
        ZobristKeyHistory.Push(ZobristKey);

        // 手番の更新
        BoardHelper.ChangeColorToMove();
    }

    // ルークまたはキングの移動によるキャスリングの更新のヘルパー関数
    public static void UpdateCastlingAvailableBySelfMove(int startSquare, int startPiece) 
    {
        if (Piece.IsType(startPiece, Piece.King)) 
        {
            if (IsWhiteToMove && (WhiteQueenSideCastleAvailable || WhiteKingSideCastleAvailable)) 
            {
                WhiteQueenSideCastleAvailable = false;
                WhiteKingSideCastleAvailable = false;
            } else if (!IsWhiteToMove && (BlackQueenSideCastleAvailable || BlackKingSideCastleAvailable)) 
            {
                BlackQueenSideCastleAvailable = false;
                BlackKingSideCastleAvailable = false;
            }
        } else if (Piece.IsType(startPiece, Piece.Rook)) 
        {
            if (IsWhiteToMove) 
            {
                if (BoardHelper.File(startSquare) == 7 && WhiteKingSideCastleAvailable) 
                {
                    WhiteKingSideCastleAvailable = false;
                } else if (BoardHelper.File(startSquare) == 0 && WhiteQueenSideCastleAvailable) 
                {
                    WhiteQueenSideCastleAvailable = false;
                }
            } else {
                if (BoardHelper.File(startSquare) == 7 && BlackKingSideCastleAvailable) 
                {
                    BlackKingSideCastleAvailable = false;
                } else if (BoardHelper.File(startSquare) == 0 && BlackQueenSideCastleAvailable) 
                {
                    BlackQueenSideCastleAvailable = false;
                }
            }
        }
    }
    
    // ルークのキャプチャによるキャスリングの更新のヘルパー関数
    public static void UpdateCastlingAvailableByRookCapture(int targetSquare) 
    {
        if (IsWhiteToMove) 
        {
            if (BoardHelper.File(targetSquare) == 7 && BlackKingSideCastleAvailable) 
            {
                BlackKingSideCastleAvailable = false;
            } else if (BoardHelper.File(targetSquare) == 0 && BlackQueenSideCastleAvailable) 
            {
                BlackQueenSideCastleAvailable = false;
            }
        } else {
            if (BoardHelper.File(targetSquare) == 7 && WhiteKingSideCastleAvailable) 
            {
                WhiteKingSideCastleAvailable = false;
            } else if (BoardHelper.File(targetSquare) == 0 && WhiteQueenSideCastleAvailable) 
            {
                WhiteQueenSideCastleAvailable = false;
            }
        }
    }



    // 駒を戻す
    public static void UnmakeMove(Move move) 
    {
        // 履歴の更新
        MoveHistory.Pop();
        ZobristKeyHistory.Pop();
        ZobristKey = ZobristKeyHistory.Peek();

        // 手番の更新
        BoardHelper.ChangeColorToMove();

        int startSquare = move.StartSquare;
        int targetSquare = move.TargetSquare;

        int startPiece = Square[targetSquare];
        int targetPiece = move.TargetPiece;

        int promotePieceType = MoveHelper.PromotePieceTypeByFlag(move.MoveFlag);


        switch (move.MoveFlag) 
        {
            case Move.NoFlag:
            case Move.DoublePawnFlag:    
                // 移動元
                Square[startSquare] = startPiece;
                PieceLists[startPiece].AddPieceAtSquare(startSquare);
                Evaluation.UpdateEvaluationValue(startSquare, startPiece, BoardHelper.FriendlyColor(), Evaluation.Add);

                // 移動先
                Square[targetSquare] = targetPiece;
                PieceLists[startPiece].RemovePieceAtSquare(targetSquare);
                Evaluation.UpdateEvaluationValue(targetSquare, startPiece, BoardHelper.FriendlyColor(), Evaluation.Delete);

                break;

            case Move.CaptureFlag:
                // 移動元
                Square[startSquare] = startPiece;
                PieceLists[startPiece].AddPieceAtSquare(startSquare);
                Evaluation.UpdateEvaluationValue(startSquare, startPiece, BoardHelper.FriendlyColor(), Evaluation.Add);

                // 移動先
                Square[targetSquare] = targetPiece;
                PieceLists[startPiece].RemovePieceAtSquare(targetSquare);
                Evaluation.UpdateEvaluationValue(targetSquare, startPiece, BoardHelper.FriendlyColor(), Evaluation.Delete);

                // キャプチャによる更新
                PieceLists[targetPiece].AddPieceAtSquare(targetSquare);
                Evaluation.UpdateEvaluationValue(targetSquare, targetPiece, BoardHelper.OpponentColor(), Evaluation.Add);

                RemainingPieceCount ++;

                break;

            case Move.EnPassantCaptureFlag:
                // 移動元
                Square[startSquare] = startPiece;
                PieceLists[startPiece].AddPieceAtSquare(startSquare);
                Evaluation.UpdateEvaluationValue(startSquare, startPiece, BoardHelper.FriendlyColor(), Evaluation.Add);

                // 移動先
                Square[targetSquare] = targetPiece;
                PieceLists[startPiece].RemovePieceAtSquare(targetSquare);
                Evaluation.UpdateEvaluationValue(targetSquare, startPiece, BoardHelper.FriendlyColor(), Evaluation.Delete);
                
                // キャプチャによる更新
                int direction = IsWhiteToMove ? -1 : 1;
                Square[targetSquare + 8 * direction]  = Piece.Pawn | BoardHelper.OpponentColor();
                PieceLists[Piece.Pawn | BoardHelper.OpponentColor()].AddPieceAtSquare(targetSquare + 8 * direction);
                Evaluation.UpdateEvaluationValue(targetSquare + 8 * direction, Piece.Pawn, BoardHelper.OpponentColor(), Evaluation.Add);

                RemainingPieceCount ++;
                
                break;

            case Move.PromoteToBishopFlag:
            case Move.PromoteToKnightFlag:
            case Move.PromoteToRookFlag:
            case Move.PromoteToQueenFlag:
                // 移動元
                Square[startSquare] = Piece.Pawn | BoardHelper.FriendlyColor();
                PieceLists[Piece.Pawn | BoardHelper.FriendlyColor()].AddPieceAtSquare(startSquare);
                Evaluation.UpdateEvaluationValue(startSquare, Piece.Pawn, BoardHelper.FriendlyColor(), Evaluation.Add);

                // 移動先
                Square[targetSquare] = targetPiece;
                PieceLists[promotePieceType | ColorToMove].RemovePieceAtSquare(targetSquare);
                Evaluation.UpdateEvaluationValue(targetSquare, promotePieceType, BoardHelper.FriendlyColor(), Evaluation.Delete);

                break;

            case Move.PromoteToBishopFlag | Move.CaptureFlag:
            case Move.PromoteToKnightFlag | Move.CaptureFlag:
            case Move.PromoteToRookFlag | Move.CaptureFlag:
            case Move.PromoteToQueenFlag | Move.CaptureFlag:
                // 移動元
                Square[startSquare] = Piece.Pawn | BoardHelper.FriendlyColor();
                PieceLists[Piece.Pawn | BoardHelper.FriendlyColor()].AddPieceAtSquare(startSquare);
                Evaluation.UpdateEvaluationValue(startSquare, Piece.Pawn, BoardHelper.FriendlyColor(), Evaluation.Add);

                // 移動先
                Square[targetSquare] = targetPiece;
                PieceLists[promotePieceType | ColorToMove].RemovePieceAtSquare(targetSquare);
                Evaluation.UpdateEvaluationValue(targetSquare, promotePieceType, BoardHelper.FriendlyColor(), Evaluation.Delete);

                // キャプチャによる更新
                PieceLists[targetPiece].AddPieceAtSquare(targetSquare);
                Evaluation.UpdateEvaluationValue(targetSquare, targetPiece, BoardHelper.OpponentColor(), Evaluation.Add);

                RemainingPieceCount ++;

                break;

            case Move.CastleFlag:
                // 移動元
                Square[startSquare] = startPiece;
                PieceLists[startPiece].AddPieceAtSquare(startSquare);
                Evaluation.UpdateEvaluationValue(startSquare, startPiece, BoardHelper.FriendlyColor(), Evaluation.Add);

                // 移動先
                Square[targetSquare] = targetPiece;
                PieceLists[startPiece].RemovePieceAtSquare(targetSquare);
                Evaluation.UpdateEvaluationValue(targetSquare, startPiece, BoardHelper.FriendlyColor(), Evaluation.Delete);

                // キャスリング
                if (BoardHelper.File(targetSquare) == 6) 
                {
                    // ルークの移動先の削除
                    Square[targetSquare - 1] = Piece.None;
                    PieceLists[Piece.Rook | BoardHelper.FriendlyColor()].RemovePieceAtSquare(targetSquare - 1);
                    Evaluation.UpdateEvaluationValue(targetSquare - 1, Piece.Rook, BoardHelper.FriendlyColor(), Evaluation.Delete);
                    
                    // ルークの移動元の復元
                    Square[targetSquare + 1] = Piece.Rook | BoardHelper.FriendlyColor();
                    PieceLists[Piece.Rook | BoardHelper.FriendlyColor()].AddPieceAtSquare(targetSquare + 1);
                    Evaluation.UpdateEvaluationValue(targetSquare + 1, Piece.Rook, BoardHelper.FriendlyColor(), Evaluation.Add);
                } 
                else 
                { 
                    // ルークの移動先の削除
                    Square[targetSquare + 1] = Piece.None;
                    PieceLists[Piece.Rook | BoardHelper.FriendlyColor()].RemovePieceAtSquare(targetSquare + 1);
                    Evaluation.UpdateEvaluationValue(targetSquare + 1, Piece.Rook, BoardHelper.FriendlyColor(), Evaluation.Delete);

                    // ルークの移動元の復元
                    Square[targetSquare - 2] = Piece.Rook | BoardHelper.FriendlyColor();
                    PieceLists[Piece.Rook | BoardHelper.FriendlyColor()].AddPieceAtSquare(targetSquare - 2);
                    Evaluation.UpdateEvaluationValue(targetSquare - 2, Piece.Rook, BoardHelper.FriendlyColor(), Evaluation.Add);
                }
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

    
    public static int ColorIndexFromColor(int color) 
    {
        if (Piece.IsColor(color, Piece.White)) 
        {
            return WhiteIndex;
        } else if (Piece.IsColor(color, Piece.Black)) 
        {
            return BlackIndex;
        }
        return -1;
    }

    public static void ChangeColorToMove() 
    {
        Board.ColorToMove ^= Piece.White ^ Piece.Black;
        Board.IsWhiteToMove = !Board.IsWhiteToMove;
    }
    public static int FriendlyColor() 
    {
        return Board.ColorToMove;
    }

    public static int OpponentColor() 
    {
        return Board.IsWhiteToMove ? Piece.Black : Piece.White;
    }

    public static int OppositeColor(int color) 
    {
        return color == Piece.White ? Piece.Black : Piece.White;
    }

    public static bool IsLightSquare (int index) 
    {
        return (File(index) + Rank(index)) % 2 != 0;
    }

    public static int Rank (int index) 
    {
        return index / 8;
    }

    public static int File (int index) 
    {
        return index % 8;
    }

    public static int SquareIndex(int rank, int file) 
    {
        return rank * 8 + file;
    }
    
    public static bool IllegalSquare(int square) 
    {
        return 0 > square || square > 63;
    }

    public static bool IsEndGame() 
    {
        return Board.RemainingPieceCount < 10;
    }

    public static int EndGameWeight() 
    {
        return 30 - Board.RemainingPieceCount;
    }
}

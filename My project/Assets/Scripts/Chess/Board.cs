using System.Collections.Generic;
using System;
public static class Board
{    
    public const int WhiteIndex = 0;
    public const int BlackIndex = 1;

    // ボード・ピース管理配列
    public static int[] Square;
    public static List<PieceList> PieceLists;
    public static int RemainingPieceCount;

    // 評価値
    public static int[] EvaluationValue;
    
    // ゲームの進行状況
    public static int Status;
    public static int Result;
    public static bool PlayerInCheck;
    public static Stack<Move> MoveHistory;
    public static Stack<GameState> GameStateHistory = new Stack<GameState> ();

    public static GameState CurrentGameState;
    public static ulong ZobristKey => CurrentGameState.zobristKey;


    // 手番
    public static bool IsWhiteToMove = true;
    public static int ColorToMove => IsWhiteToMove ? Piece.White : Piece.Black;
    public static int OpponentColor => IsWhiteToMove ? Piece.Black : Piece.White;
    public static int MoveColorIndex => IsWhiteToMove ? WhiteIndex : BlackIndex;
    public static int OpponentColorIndex => IsWhiteToMove ? BlackIndex : WhiteIndex;

    // 選択状況の記録変数
    public static int PreviousStartSquare;
    public static int StartSquare;
    public static int TargetSquare;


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
    public static void Initialize() 
    {
        // ゲームステータスの初期化
        Status = GameStatus.BeforeGame;
        Result = GameResult.None;

        // 履歴の初期化
        MoveHistory = new Stack<Move> ();
        CurrentGameState = new GameState();
        GameStateHistory = new Stack<GameState>();

        // 配列の初期化
        Square = new int[64];
        PieceLists = new List<PieceList>(32);
        for (int i = 0; i < 32; i++) {
            PieceLists.Add(new PieceList());
        }

        EvaluationValue = new int[2];
        RemainingPieceCount = 0;

        // その他変数の初期化
        PreviousStartSquare = -1;
        StartSquare = -1;
        TargetSquare = -1;
        PlayerInCheck = false;
    }

    public static void LoadPosition (string fen) 
    {
        // FENの読み込み
        FenUtility.PostitionInfo posInfo = FenUtility.PostionFromFen(fen);
        Initialize();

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
                Evaluation.UpdateEvaluationValue(index, Piece.Type(Square[index]), Piece.Color(Square[index]), Evaluation.Add);
            }
        }

        IsWhiteToMove = posInfo.WhiteToMove;

        int whiteCastle = (posInfo.WhiteKingSideCastleRight ? 1 << 0 : 0) | (posInfo.WhiteQueenSideCastleRight ? 1 << 1 : 0);
        int blackCastle = (posInfo.BlackKingSideCastleRight ? 1 << 2 : 0) | (posInfo.BlackQueenSideCastleRight ? 1 << 3 : 0);
        int castlingRights = whiteCastle | blackCastle;

        // ハッシュ値
        CurrentGameState = new GameState(Piece.None, posInfo.EnPassantTargetSquare, castlingRights, 0);
        ulong zobristKey = Zobrist.ComputeHash();
        CurrentGameState = new GameState(Piece.None, posInfo.EnPassantTargetSquare, castlingRights, zobristKey);

        GameStateHistory.Push(CurrentGameState);

        // 候補手の予測
        MoveGenerator.GenerateMoves();

        // 再描画
        RenderAll();
    }

    public static void ExportPosition () 
    {
        FenUtility.PostitionInfo position = new FenUtility.PostitionInfo(
            Square,
            IsWhiteToMove,
            CurrentGameState.enPassantSquare,
            CurrentGameState.HasKingsideCastleRight(true),
            CurrentGameState.HasQueensideCastleRight(true),
            CurrentGameState.HasKingsideCastleRight(false),
            CurrentGameState.HasQueensideCastleRight(false)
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

    // 手のやり直し
    public static void UnmakeMoveAndRenderPieces() 
    {
        Status = GameStatus.InGame;

        if (MoveHistory.Count >= 0) 
        {
            // 盤面の更新
            UnmakeMove(MoveHistory.Peek(), inSearch: false);
            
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
    public static void MakeMove(Move move, bool inSearch = false) 
    {   
        int moveFlag = move.MoveFlag;

        int startSquare = move.StartSquare;
        int targetSquare = move.TargetSquare;

        int movedPiece = Square[startSquare];
        int movedPieceType = Piece.Type(movedPiece);
        int movedPieceZobristTableIndex = Zobrist.PieceToZobristKey[movedPiece];

        int capturedPiece = moveFlag is Move.EnPassantCaptureFlag ? Piece.Pawn | OpponentColor : Square[targetSquare];
        int capturedPieceType = Piece.Type(capturedPiece);

        int promotePieceType = move.PromotionPieceType;
        
        int prevEnPassantSquare = CurrentGameState.enPassantSquare;
        int newEnPassantSquare = 0;

        int prevCastlingRights = CurrentGameState.castlingRights;
        int newCastlingRights = CurrentGameState.castlingRights;

        ulong newZobristKey = CurrentGameState.zobristKey;

        switch (moveFlag) 
        {
            case Move.NoFlag:
                // 移動元の削除
                Square[startSquare] = Piece.None;
                PieceLists[movedPiece].RemovePieceAtSquare(startSquare);
                newZobristKey ^= Zobrist.squareTable[movedPieceZobristTableIndex, startSquare];
                Evaluation.UpdateEvaluationValue(startSquare, movedPieceType, ColorToMove, Evaluation.Delete);

                // 移動先の追加
                Square[targetSquare] = movedPiece;
                PieceLists[movedPiece].AddPieceAtSquare(targetSquare);
                newZobristKey ^= Zobrist.squareTable[movedPieceZobristTableIndex, targetSquare];
                Evaluation.UpdateEvaluationValue(targetSquare, movedPieceType, ColorToMove, Evaluation.Add);

                // キャスリングの更新
                newCastlingRights = UpdateCastlingRights(startSquare, targetSquare, newCastlingRights);
                break;
            
            case Move.CaptureFlag:
                // 移動元の削除
                Square[startSquare] = Piece.None;
                PieceLists[movedPiece].RemovePieceAtSquare(startSquare);
                newZobristKey ^= Zobrist.squareTable[movedPieceZobristTableIndex, startSquare];
                Evaluation.UpdateEvaluationValue(startSquare, movedPieceType, ColorToMove, Evaluation.Delete);

                // 移動先の追加
                Square[targetSquare] = movedPiece;
                PieceLists[movedPiece].AddPieceAtSquare(targetSquare);
                newZobristKey ^= Zobrist.squareTable[movedPieceZobristTableIndex, targetSquare];
                Evaluation.UpdateEvaluationValue(targetSquare, movedPieceType, ColorToMove, Evaluation.Add);

                // キャプチャによる更新
                PieceLists[capturedPiece].RemovePieceAtSquare(targetSquare);
                newZobristKey ^= Zobrist.squareTable[Zobrist.PieceToZobristKey[capturedPiece], targetSquare];
                Evaluation.UpdateEvaluationValue(targetSquare, capturedPieceType, OpponentColor, Evaluation.Delete);

                // キャスリングの更新
                newCastlingRights = UpdateCastlingRights(startSquare, targetSquare, newCastlingRights);

                RemainingPieceCount --;
                break;
            
            case Move.EnPassantCaptureFlag:
                // 移動元の削除
                Square[startSquare] = Piece.None;
                PieceLists[movedPiece].RemovePieceAtSquare(startSquare);
                newZobristKey ^= Zobrist.squareTable[movedPieceZobristTableIndex, startSquare];
                Evaluation.UpdateEvaluationValue(startSquare, movedPieceType, ColorToMove, Evaluation.Delete);

                // 移動先の追加
                Square[targetSquare] = movedPiece;
                PieceLists[movedPiece].AddPieceAtSquare(targetSquare);
                newZobristKey ^= Zobrist.squareTable[movedPieceZobristTableIndex, targetSquare];
                Evaluation.UpdateEvaluationValue(targetSquare, movedPieceType, ColorToMove, Evaluation.Add);

                // キャプチャによる更新
                int offset = IsWhiteToMove ? -8 : 8;
                Square[targetSquare + offset] = Piece.None;
                PieceLists[capturedPiece].RemovePieceAtSquare(targetSquare + offset);
                newZobristKey ^= Zobrist.squareTable[Zobrist.PieceToZobristKey[capturedPiece], targetSquare + offset];
                Evaluation.UpdateEvaluationValue(targetSquare + offset, capturedPieceType, OpponentColor, Evaluation.Delete);

                RemainingPieceCount --;
                break;

            case Move.DoublePawnFlag:
                // 移動元の削除
                Square[startSquare] = Piece.None;
                PieceLists[movedPiece].RemovePieceAtSquare(startSquare);
                newZobristKey ^= Zobrist.squareTable[movedPieceZobristTableIndex, startSquare];
                Evaluation.UpdateEvaluationValue(startSquare, movedPieceType, ColorToMove, Evaluation.Delete);

                // 移動先の追加
                Square[targetSquare] = movedPiece;
                PieceLists[movedPiece].AddPieceAtSquare(targetSquare);
                newZobristKey ^= Zobrist.squareTable[movedPieceZobristTableIndex, targetSquare];
                Evaluation.UpdateEvaluationValue(targetSquare, movedPieceType, ColorToMove, Evaluation.Add);

                // アンパサン対象の更新
                newEnPassantSquare = (startSquare + targetSquare) / 2;
                newZobristKey ^= Zobrist.enPassantSquareTable[newEnPassantSquare];
                break;

            case Move.PromoteToBishopFlag:
            case Move.PromoteToKnightFlag:
            case Move.PromoteToRookFlag:
            case Move.PromoteToQueenFlag:
                // 移動元の削除
                Square[startSquare] = Piece.None;
                PieceLists[movedPiece].RemovePieceAtSquare(startSquare);
                newZobristKey ^= Zobrist.squareTable[movedPieceZobristTableIndex, startSquare];
                Evaluation.UpdateEvaluationValue(startSquare, movedPieceType, ColorToMove, Evaluation.Delete);

                // 移動先の追加
                Square[targetSquare] = promotePieceType | ColorToMove;
                PieceLists[promotePieceType | ColorToMove].AddPieceAtSquare(targetSquare);
                newZobristKey ^= Zobrist.squareTable[movedPieceZobristTableIndex, targetSquare];
                Evaluation.UpdateEvaluationValue(targetSquare, promotePieceType, ColorToMove, Evaluation.Add);
                
                break;
            
            case Move.PromoteToBishopFlag | Move.CaptureFlag:
            case Move.PromoteToKnightFlag | Move.CaptureFlag:
            case Move.PromoteToRookFlag | Move.CaptureFlag:
            case Move.PromoteToQueenFlag | Move.CaptureFlag:
                // 移動元の削除
                Square[startSquare] = Piece.None;
                PieceLists[movedPiece].RemovePieceAtSquare(startSquare);
                newZobristKey ^= Zobrist.squareTable[movedPieceZobristTableIndex, startSquare];
                Evaluation.UpdateEvaluationValue(startSquare, movedPieceType, ColorToMove, Evaluation.Delete);

                // 移動先の追加
                Square[targetSquare] = promotePieceType | ColorToMove;
                PieceLists[promotePieceType | ColorToMove].AddPieceAtSquare(targetSquare);
                newZobristKey ^= Zobrist.squareTable[movedPieceZobristTableIndex, targetSquare];
                Evaluation.UpdateEvaluationValue(targetSquare, promotePieceType, ColorToMove, Evaluation.Add);

                // キャプチャによる更新
                PieceLists[capturedPiece].RemovePieceAtSquare(targetSquare);
                newZobristKey ^= Zobrist.squareTable[Zobrist.PieceToZobristKey[capturedPiece], targetSquare];
                Evaluation.UpdateEvaluationValue(targetSquare, capturedPieceType, OpponentColor, Evaluation.Delete);

                // キャスリングの更新
                newCastlingRights = UpdateCastlingRights(startSquare, targetSquare, newCastlingRights);

                RemainingPieceCount --;
                break;

            case Move.CastleFlag:
                // 移動元の削除
                Square[startSquare] = Piece.None;
                PieceLists[movedPiece].RemovePieceAtSquare(startSquare);
                newZobristKey ^= Zobrist.squareTable[movedPieceZobristTableIndex, startSquare];
                Evaluation.UpdateEvaluationValue(startSquare, movedPieceType, ColorToMove, Evaluation.Delete);

                // 移動先の追加
                Square[targetSquare] = movedPiece;
                PieceLists[movedPiece].AddPieceAtSquare(targetSquare);
                newZobristKey ^= Zobrist.squareTable[movedPieceZobristTableIndex, targetSquare];
                Evaluation.UpdateEvaluationValue(targetSquare, movedPieceType, ColorToMove, Evaluation.Add);

                // キャスリング
                bool kingside = targetSquare == BoardHelper.g1 || targetSquare == BoardHelper.g8;
                int castlingRookFromIndex = kingside ? targetSquare + 1 : targetSquare - 2;
                int castlingRookToIndex = kingside ? targetSquare - 1 : targetSquare + 1;
                int castlingRookZobristTableIndex = Zobrist.PieceToZobristKey[Piece.Rook | ColorToMove];

                // ルークの移動元
                Square[castlingRookFromIndex] = Piece.None;
                PieceLists[Piece.Rook | ColorToMove].RemovePieceAtSquare(castlingRookFromIndex);
                newZobristKey ^= Zobrist.squareTable[castlingRookZobristTableIndex, castlingRookFromIndex];
                Evaluation.UpdateEvaluationValue(castlingRookFromIndex, Piece.Rook, ColorToMove, Evaluation.Delete);

                // ルークの移動先
                Square[castlingRookToIndex] = Piece.Rook | ColorToMove;
                PieceLists[Piece.Rook | ColorToMove].AddPieceAtSquare(castlingRookToIndex);
                newZobristKey ^= Zobrist.squareTable[castlingRookZobristTableIndex, castlingRookToIndex];
                Evaluation.UpdateEvaluationValue(castlingRookToIndex, Piece.Rook, ColorToMove, Evaluation.Add);

                // キャスリング状況の更新
                newCastlingRights &= IsWhiteToMove ? 0b1100 : 0b0011;
                break;
        }
        
        if (prevEnPassantSquare != 0) 
        {
            newZobristKey ^= Zobrist.enPassantSquareTable[prevEnPassantSquare];
        }
        if (prevCastlingRights != newCastlingRights) 
        {
            newZobristKey ^= Zobrist.castlingRightsTable[prevCastlingRights];
            newZobristKey ^= Zobrist.castlingRightsTable[newCastlingRights];
        }
        newZobristKey ^= Zobrist.sideToMove;

        // 履歴の追加
        if (!inSearch)
        {
            Status = GameStatus.InGame;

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

        MoveHistory.Push(move);

        GameState newState = new(capturedPieceType, newEnPassantSquare, newCastlingRights, newZobristKey);
        GameStateHistory.Push(newState);
        CurrentGameState = newState;

        // 手番の更新
        IsWhiteToMove = !IsWhiteToMove;
    }

    // ルークまたはキングの移動によるキャスリングの更新のヘルパー関数
    public static int UpdateCastlingRights(int startSquare, int targetSquare, int castlingRights) {
        int newCastlingRights = castlingRights;

        if (targetSquare == BoardHelper.h1 || startSquare == BoardHelper.h1)
        {
            newCastlingRights &= GameState.ClearWhiteKingsideMask;
        }
        else if (targetSquare == BoardHelper.a1 || startSquare == BoardHelper.a1)
        {
            newCastlingRights &= GameState.ClearWhiteQueensideMask;
        }
        else if (startSquare == BoardHelper.e1)
        {
            newCastlingRights &= 0b1100;
        }
        if (targetSquare == BoardHelper.h8 || startSquare == BoardHelper.h8)
        {
            newCastlingRights &= GameState.ClearBlackKingsideMask;
        }
        else if (targetSquare == BoardHelper.a8 || startSquare == BoardHelper.a8)
        {
            newCastlingRights &= GameState.ClearBlackQueensideMask;
        }
        else if (startSquare == BoardHelper.e8)
        {
            newCastlingRights &= 0b0011;
        }

        return newCastlingRights;
    }


    // 駒を戻す
    public static void UnmakeMove(Move move, bool inSearch = false) 
    {
        // 手番の更新
        IsWhiteToMove = !IsWhiteToMove;

        int moveFlag = move.MoveFlag;

        int movedFrom = move.StartSquare;
        int movedTo = move.TargetSquare;

        int movedPiece = move.IsPromotion ? Piece.Pawn | ColorToMove : Square[movedTo];
        int movedPieceType = Piece.Type(movedPiece);
        
        int capturedPieceType = CurrentGameState.capturedPieceType;
        int capturedPiece = capturedPieceType != Piece.None ? capturedPieceType | OpponentColor : capturedPieceType;

        int promotePieceType = move.PromotionPieceType;


        switch (moveFlag) 
        {
            case Move.NoFlag:
            case Move.DoublePawnFlag:    
                // 移動元
                Square[movedFrom] = movedPiece;
                PieceLists[movedPiece].AddPieceAtSquare(movedFrom);
                Evaluation.UpdateEvaluationValue(movedFrom, movedPieceType, ColorToMove, Evaluation.Add);

                // 移動先
                Square[movedTo] = capturedPiece;
                PieceLists[movedPiece].RemovePieceAtSquare(movedTo);
                Evaluation.UpdateEvaluationValue(movedTo, movedPieceType, ColorToMove, Evaluation.Delete);

                break;

            case Move.CaptureFlag:
                // 移動元
                Square[movedFrom] = movedPiece;
                PieceLists[movedPiece].AddPieceAtSquare(movedFrom);
                Evaluation.UpdateEvaluationValue(movedFrom, movedPieceType, ColorToMove, Evaluation.Add);

                // 移動先
                Square[movedTo] = capturedPiece;
                PieceLists[movedPiece].RemovePieceAtSquare(movedTo);
                Evaluation.UpdateEvaluationValue(movedTo, movedPieceType, ColorToMove, Evaluation.Delete);

                // キャプチャによる更新
                PieceLists[capturedPiece].AddPieceAtSquare(movedTo);
                Evaluation.UpdateEvaluationValue(movedTo, capturedPieceType, OpponentColor, Evaluation.Add);

                RemainingPieceCount ++;

                break;

            case Move.EnPassantCaptureFlag:
                // 移動元
                Square[movedFrom] = movedPiece;
                PieceLists[movedPiece].AddPieceAtSquare(movedFrom);
                Evaluation.UpdateEvaluationValue(movedFrom, movedPieceType, ColorToMove, Evaluation.Add);

                // 移動先
                Square[movedTo] = Piece.None;
                PieceLists[movedPiece].RemovePieceAtSquare(movedTo);
                Evaluation.UpdateEvaluationValue(movedTo, movedPieceType, ColorToMove, Evaluation.Delete);
                
                // キャプチャによる更新
                int offset = IsWhiteToMove ? -8 : 8;
                Square[movedTo + offset]  = capturedPiece;
                PieceLists[capturedPiece].AddPieceAtSquare(movedTo + offset);
                Evaluation.UpdateEvaluationValue(movedTo + offset, capturedPieceType, OpponentColor, Evaluation.Add);

                RemainingPieceCount ++;
                
                break;

            case Move.PromoteToBishopFlag:
            case Move.PromoteToKnightFlag:
            case Move.PromoteToRookFlag:
            case Move.PromoteToQueenFlag:
                // 移動元
                Square[movedFrom] = movedPiece;
                PieceLists[movedPiece].AddPieceAtSquare(movedFrom);
                Evaluation.UpdateEvaluationValue(movedFrom, movedPieceType, ColorToMove, Evaluation.Add);

                // 移動先
                Square[movedTo] = capturedPiece;
                PieceLists[promotePieceType | ColorToMove].RemovePieceAtSquare(movedTo);
                Evaluation.UpdateEvaluationValue(movedTo, promotePieceType, ColorToMove, Evaluation.Delete);

                break;

            case Move.PromoteToBishopFlag | Move.CaptureFlag:
            case Move.PromoteToKnightFlag | Move.CaptureFlag:
            case Move.PromoteToRookFlag | Move.CaptureFlag:
            case Move.PromoteToQueenFlag | Move.CaptureFlag:
                // 移動元
                Square[movedFrom] = movedPiece;
                PieceLists[movedPiece].AddPieceAtSquare(movedFrom);
                Evaluation.UpdateEvaluationValue(movedFrom, movedPieceType, ColorToMove, Evaluation.Add);

                // 移動先
                Square[movedTo] = capturedPiece;
                PieceLists[promotePieceType | ColorToMove].RemovePieceAtSquare(movedTo);
                Evaluation.UpdateEvaluationValue(movedTo, promotePieceType, ColorToMove, Evaluation.Delete);

                // キャプチャによる更新
                PieceLists[capturedPiece].AddPieceAtSquare(movedTo);
                Evaluation.UpdateEvaluationValue(movedTo, capturedPieceType, OpponentColor, Evaluation.Add);

                RemainingPieceCount ++;

                break;

            case Move.CastleFlag:
                // 移動元
                Square[movedFrom] = movedPiece;
                PieceLists[movedPiece].AddPieceAtSquare(movedFrom);
                Evaluation.UpdateEvaluationValue(movedFrom, movedPieceType, ColorToMove, Evaluation.Add);

                // 移動先
                Square[movedTo] = capturedPiece;
                PieceLists[movedPiece].RemovePieceAtSquare(movedTo);
                Evaluation.UpdateEvaluationValue(movedTo, movedPieceType, ColorToMove, Evaluation.Delete);

                // キャスリング
                bool kingside = movedTo == BoardHelper.g1 || movedTo == BoardHelper.g8;
                int rookSquareBeforeCastling = kingside ? movedTo + 1 : movedTo - 2;
                int rookSquareAfterCastling = kingside ? movedTo - 1 : movedTo + 1;

                // ルークの移動元の復元
                Square[rookSquareBeforeCastling] = Piece.Rook | ColorToMove;
                PieceLists[Piece.Rook | ColorToMove].AddPieceAtSquare(rookSquareBeforeCastling);
                Evaluation.UpdateEvaluationValue(rookSquareBeforeCastling, Piece.Rook, ColorToMove, Evaluation.Add);

                // ルークの移動先の削除
                Square[rookSquareAfterCastling] = Piece.None;
                PieceLists[Piece.Rook | ColorToMove].RemovePieceAtSquare(rookSquareAfterCastling);
                Evaluation.UpdateEvaluationValue(rookSquareAfterCastling, Piece.Rook, ColorToMove, Evaluation.Delete);

                break;
        }



        if (!inSearch)
        {
            Status = GameStatus.InGame;

            if (MoveHistory.Count >= 0) 
            {   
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

        // 履歴の更新
        MoveHistory.Pop();
        GameStateHistory.Pop();
        CurrentGameState = GameStateHistory.Peek();
    }

}

public static class BoardHelper {

    public const int a1 = 0;
    public const int b1 = 1;
    public const int c1 = 2;
    public const int d1 = 3;
    public const int e1 = 4;
    public const int f1 = 5;
    public const int g1 = 6;
    public const int h1 = 7;

    public const int a8 = 56;
    public const int b8 = 57;
    public const int c8 = 58;
    public const int d8 = 59;
    public const int e8 = 60;
    public const int f8 = 61;
    public const int g8 = 62;
    public const int h8 = 63;

    public static int ColorIndexFromColor(int color) 
    {
        if (Piece.IsColor(color, Piece.White)) 
        {
            return Board.WhiteIndex;
        } else if (Piece.IsColor(color, Piece.Black)) 
        {
            return Board.BlackIndex;
        }
        return -1;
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

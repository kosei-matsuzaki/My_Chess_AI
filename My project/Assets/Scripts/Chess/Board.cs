using System.Collections.Generic;
using System;
using UnityEngine;
public static class Board
{    
    public const int WhiteIndex = 0;
    public const int BlackIndex = 1;
    
    // プレイヤー情報
    public static GameSetting.Player PlayerForWhite;
    public static GameSetting.Player PlayerForBlack;

    // ボード・ピース管理配列
    public static int[] Square;
    public static List<PieceList> PieceLists;
    public static int RemainingPieceCountWithoutKing;

    // 評価値
    public static int[] EvaluationValue;
    
    // ゲームの進行状況
    public static int Status;
    public static int Result;

    // 履歴
    public static Stack<Move> MoveHistory;
    public static Move PrevMove
    {
        get
        {
            if (MoveHistory.Count == 0) 
                return Move.NullMove;

            return MoveHistory.Peek();
        }
    }

    public static Stack<GameState> GameStateHistory;
    public static GameState CurrentGameState;
    public static ulong ZobristKey => CurrentGameState.zobristKey;
    public static int FiftyMoveRuleCount => CurrentGameState.fiftyMoveRuleCount;


    public static Stack<ulong> RepetitionPositionHistory; 


    // 手番
    public static bool IsWhiteToMove;
    public static int ColorToMove => IsWhiteToMove ? Piece.White : Piece.Black;
    public static int OpponentColor => IsWhiteToMove ? Piece.Black : Piece.White;
    public static int MoveColorIndex => IsWhiteToMove ? WhiteIndex : BlackIndex;
    public static int OpponentColorIndex => IsWhiteToMove ? BlackIndex : WhiteIndex;

    // 選択状況の記録変数
    public static int SelectedSquare;


    // 相手の状況
    public static HashSet<int> OpponentAttackingSquares;
    public static HashSet<int> OpponentAttackingSquaresByPawns;
    public static int OpponentCheckingPiecesCount;
    public static HashSet<int> OpponentCheckRelatedSquares;
    public static List<HashSet<int>> OpponentPinningSquaresLists;
    public static int OpponentEnpassantExceptionTargetSquare;
    public static bool PlayerInCheck => OpponentCheckingPiecesCount > 0;
    public static bool IsDraw => BoardHelper.IsDrawByImpossibleCheckmate();


    // コールバック変数
    public static event Action InitCallback;
    public static event Action RenderPieceCallback;
    public static event Action RenderBoardCallback;
    public static event Action MakeMoveCompleteCallback;
    public static event Action ResultCallback;
    public static event Action PlayerCallback;

    // 初期化コールバック
    public static void Reset() 
    {
        InitCallback?.Invoke();
    }

    public static void NextMoveAvailable() 
    {
        Status = GameStatus.InGame;
        MakeMoveCompleteCallback?.Invoke();
    }

    // 初期化
    public static void Initialize(string fen, GameSetting.Player whitePlayer, GameSetting.Player blackPlayer) 
    {   
        // プレイヤー情報の初期化
        PlayerForWhite = whitePlayer;
        PlayerForBlack = blackPlayer;
        PlayerCallback?.Invoke();

        // ゲームステータスの初期化
        Status = GameStatus.BeforeGame;
        Result = GameResult.None;

        // 履歴の初期化
        MoveHistory = new Stack<Move> ();
        GameStateHistory = new Stack<GameState>();
        CurrentGameState = new GameState();
        RepetitionPositionHistory = new Stack<ulong>();

        // 配列の初期化
        Square = new int[64];
        PieceLists = new List<PieceList>(32);
        for (int i = 0; i < 32; i++) {
            PieceLists.Add(new PieceList());
        }

        EvaluationValue = new int[2];
        RemainingPieceCountWithoutKing = 0;

        SelectedSquare = -1;

        LoadPosition(fen);
    }

    public static void LoadPosition (string fen) 
    {
        // FENの読み込み
        FenUtility.PostitionInfo posInfo = FenUtility.FenToPosition(fen);

        // 変数設定
        for (int squareIndex = 0; squareIndex < 64; squareIndex++) 
        {
            int piece = posInfo.squares[squareIndex];

            if (piece != Piece.None) 
            {
                Square[squareIndex] = piece;
                PieceLists[piece].AddPieceAtSquare(squareIndex);
                if (!Piece.IsType(piece, Piece.King))
                {
                    RemainingPieceCountWithoutKing ++;
                }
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

        IsWhiteToMove = posInfo.isWhiteToMove;

        int whiteCastle = (posInfo.whiteKingsideCastlingRight ? 1 << 0 : 0) | (posInfo.whiteQueensideCastlingRight ? 1 << 1 : 0);
        int blackCastle = (posInfo.blackKingsideCastlingRight ? 1 << 2 : 0) | (posInfo.blackQueensideCastlingRight ? 1 << 3 : 0);
        int castlingRights = whiteCastle | blackCastle;

        // ハッシュ値
        CurrentGameState = new GameState(Piece.None, posInfo.enPassantSquare, castlingRights, posInfo.fiftyMoveRuleCount, posInfo.plyCount, 0);
        ulong zobristKey = Zobrist.ComputeHash();
        CurrentGameState = new GameState(Piece.None, posInfo.enPassantSquare, castlingRights, posInfo.fiftyMoveRuleCount, posInfo.plyCount, zobristKey);

        GameStateHistory.Push(CurrentGameState);

        // 候補手の予測
        MoveGenerator.GenerateMoves();

        // 再描画
        Rerender();
    }

    public static string Fen () 
    {
        FenUtility.PostitionInfo position = new FenUtility.PostitionInfo(
            Square,
            IsWhiteToMove,
            CurrentGameState.enPassantSquare,
            CurrentGameState.fiftyMoveRuleCount,
            CurrentGameState.plyCount,
            CurrentGameState.HasKingsideCastleRight(true),
            CurrentGameState.HasQueensideCastleRight(true),
            CurrentGameState.HasKingsideCastleRight(false),
            CurrentGameState.HasQueensideCastleRight(false)
        );

        return FenUtility.PositionToFen(position);
    }

    // レンダリング
    public static void Rerender(bool onlyBoard = false) 
    {   
        RenderBoardCallback?.Invoke();
        if (!onlyBoard)
        {
            RenderPieceCallback?.Invoke();
        }
    }

    // 駒を動かす
    public static void MakeMove(Move move, bool inSearch = false) 
    {   
        int moveFlag = move.MoveFlag;

        int startSquare = move.StartSquare;
        int targetSquare = move.TargetSquare;

        int movedPiece = Square[startSquare];
        // MovedPieceがNoneになることがある(原因不明)
        if (movedPiece == Piece.None) 
        {
            return;
        }

        int movedPieceType = Piece.Type(movedPiece);
        int movedPieceZobristTableIndex = Zobrist.PieceToZobristKey[movedPiece];

        int capturedPiece = moveFlag is Move.EnPassantCaptureFlag ? Piece.Pawn | OpponentColor : Square[targetSquare];
        int capturedPieceType = Piece.Type(capturedPiece);

        int promotePieceType = move.PromotionPieceType;
        
        int prevEnPassantSquare = CurrentGameState.enPassantSquare;
        int newEnPassantSquare = 0;

        int newFiftyMoveRuleCount = CurrentGameState.fiftyMoveRuleCount + 1;
        int newPlyCount = CurrentGameState.plyCount;

        int prevCastlingRights = CurrentGameState.castlingRights;
        int newCastlingRights = CurrentGameState.castlingRights;

        ulong newZobristKey = ZobristKey;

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

                RemainingPieceCountWithoutKing --;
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

                RemainingPieceCountWithoutKing --;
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

                RemainingPieceCountWithoutKing --;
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

        // 手番の更新
        IsWhiteToMove = !IsWhiteToMove;

        if (movedPieceType == Piece.Pawn || capturedPieceType != Piece.None)
        {
            newFiftyMoveRuleCount = 0;
        }
        
        if (IsWhiteToMove)
        {
            newPlyCount ++;
        }

        // 履歴の追加
        MoveHistory.Push(move);

        GameState newState = new(capturedPieceType, newEnPassantSquare, newCastlingRights, newFiftyMoveRuleCount, newPlyCount, newZobristKey);
        GameStateHistory.Push(newState);
        CurrentGameState = newState;

        if (!inSearch)
        {
            // ボードの再描画
            SelectedSquare = -1;
            Rerender();

            // 音の再生
            SoundHelper.PlaySound(moveFlag);

            // 候補手の更新
            List<Move> moves = MoveGenerator.GenerateMoves();


            // ゲームの終了
            if (moves.Count == 0) 
            {
                Status = GameStatus.AfterGame;
                if (PlayerInCheck) 
                {
                    Result = IsWhiteToMove ? GameResult.WinnerBlack : GameResult.WinnerWhite;
                } else {
                    Result = GameResult.Stalemate;
                }
                ResultCallback?.Invoke();
            }
            else if (IsDraw)
            {
                Status = GameStatus.AfterGame;
                Result = GameResult.ImpossibleCheckmate;
                ResultCallback?.Invoke();
            }
            else if (newFiftyMoveRuleCount >= 100) 
            {
                Status = GameStatus.AfterGame;
                Result = GameResult.FiftyMoveRule;
                ResultCallback?.Invoke();
            }
            else 
            {
                NextMoveAvailable();
            }
        }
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
        if (!inSearch)
        {
            if (MoveHistory.Count == 0) 
                return;

            move = MoveHistory.Peek();
        }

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
                RemainingPieceCountWithoutKing ++;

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

                break;

            case Move.EnPassantCaptureFlag:
                RemainingPieceCountWithoutKing ++;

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
                RemainingPieceCountWithoutKing ++;
                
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

        // 履歴の更新
        MoveHistory.Pop();
        GameStateHistory.Pop();
        CurrentGameState = GameStateHistory.Peek();

        if (!inSearch)
        {   
            // 再描画
            Rerender();
 
            // 候補手の更新
            MoveGenerator.GenerateMoves();

            NextMoveAvailable();
        }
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

    public static int SquareIndex(float rank, float file) 
    {
        return Mathf.RoundToInt(rank * 8 + file);
    }
    
    public static bool IllegalSquare(int square) 
    {
        return 0 > square || square > 63;
    }

    public static int ManhatanDistanceBetweenSquares(int square1, int square2) 
    {
        return Mathf.Abs(Rank(square1) - Rank(square2)) + Mathf.Abs(File(square1) - File(square2));
    }

    public static int ManhatanDistanceFromCenter(int square)
    {
        int rank = Rank(square);
        int file = File(square);

        int dstToCenterFile = Math.Max(3 - file, file - 4);
        int dstToCenterRank = Math.Max(3 - rank, rank - 4);
        return dstToCenterFile + dstToCenterRank;
    }

    public static float EndGameTransitionRate => (float)(30 - Board.RemainingPieceCountWithoutKing) / 30;

    public static bool IsDrawByImpossibleCheckmate()
    {
        switch(Board.RemainingPieceCountWithoutKing)
        {
            case 0:
                return true;
            case 1:
                int whiteBishopCount = Board.PieceLists[Piece.Bishop | Piece.White].Count;
                int blackBishopCount = Board.PieceLists[Piece.Bishop | Piece.Black].Count;
                int whiteKnightCount = Board.PieceLists[Piece.Knight | Piece.White].Count;
                int blackKnightCount = Board.PieceLists[Piece.Knight | Piece.Black].Count;
                if (whiteBishopCount + blackBishopCount + whiteKnightCount + blackKnightCount == 1)
                {
                    return true;
                }
                break;
            case 2:
                whiteBishopCount = Board.PieceLists[Piece.Bishop | Piece.White].Count;
                blackBishopCount = Board.PieceLists[Piece.Bishop | Piece.Black].Count;
                if (whiteBishopCount == 1 && blackBishopCount == 1)
                {
                    bool isWhiteBishopInLightSquare = IsLightSquare(Board.PieceLists[Piece.Bishop | Piece.White][0]);
                    bool isBlackBishopInLightSquare = IsLightSquare(Board.PieceLists[Piece.Bishop | Piece.Black][0]);

                    if (isWhiteBishopInLightSquare == isBlackBishopInLightSquare)
                    {
                        return true;
                    }
                }
                break;
        }
        return false;
    }
}

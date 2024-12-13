using System;
using System.Collections.Generic;

public readonly struct Move 
{
    
    // format: FFFFTTTTTTSSSSSS;
    // KQkq = castle, F = move flag, T = target square, S = start square
    public readonly ushort moveValue;

    public const int NoFlag = 0b0000;
    public const int CaptureFlag = 0b1000;
    public const int EnPassantCaptureFlag = 0b1001;
    public const int CastleFlag = 0b0010;
    public const int DoublePawnFlag = 0b0011;

    public const int PromoteToQueenFlag = 0b0100;
    public const int PromoteToKnightFlag = 0b0101;
    public const int PromoteToRookFlag = 0b0110;
    public const int PromoteToBishopFlag = 0b0111;
    public static readonly int[] PromotingPiece = {Piece.Queen, Piece.Knight, Piece.Rook, Piece.Bishop};
    

    public Move(ushort moveValue)
    {
        this.moveValue = moveValue;
    }

    public Move(int startSquare, int targetSquare)
    {
        moveValue = (ushort)(startSquare | targetSquare << 6);
    }

    public Move(int startSquare, int targetSquare, int flag)
    {
        moveValue = (ushort)(startSquare | targetSquare << 6 | flag << 12);
    }

    public ushort Value => moveValue;
    public bool IsNull => moveValue == 0;

    // Masks
    const ushort startSquareMask = 0b0000000000111111;
    const ushort targetSquareMask = 0b0000111111000000;
    const ushort flagMask = 0b1111000000000000;

    const int promoteMask = 0b0100;
    const int promotePieceMask = 0b0111;

    public int StartSquare => moveValue & startSquareMask;
    public int TargetSquare => (moveValue & targetSquareMask) >> 6;
    public bool IsPromotion => (MoveFlag & promoteMask) != 0;
    public int MoveFlag => moveValue >> 12;


    public int PromotionPieceType
    {
        get
        {
            switch (MoveFlag & promotePieceMask)
            {
                case PromoteToRookFlag:
                    return Piece.Rook;
                case PromoteToKnightFlag:
                    return Piece.Knight;
                case PromoteToBishopFlag:
                    return Piece.Bishop;
                case PromoteToQueenFlag:
                    return Piece.Queen;
                default:
                    return Piece.None;
            }
        }
    }

    public static Move NullMove => new Move(0);
    public static bool SameMove(Move a, Move b) => a.moveValue == b.moveValue;
}

public class MoveGenerator {
    public static List<Move> moves = new List<Move>();

    public static Move FindMove(int startSquare, int targetSquare) 
    {
        int index = moves.FindIndex(move => move.StartSquare == startSquare && move.TargetSquare == targetSquare);
        if (index == -1) 
            return Move.NullMove;
        
        return moves[index];
    }

    public static List<Move> GenerateMoves (bool onlyGenerateCaptures = false) 
    {
        moves = new List<Move> ();
        Opponent.ResolveOpponentAttack();
        
        // チェック状況の更新
        Board.PlayerInCheck = Board.OpponentCheckingPiecesCount > 0;

        // ポーン
        for (int i = 0; i < Board.PieceLists[Piece.Pawn | Board.ColorToMove].Count; i++) 
        {
            GeneratePawnMoves(Board.PieceLists[Piece.Pawn | Board.ColorToMove][i], onlyGenerateCaptures);
        }
        // ナイト
        for (int i = 0; i < Board.PieceLists[Piece.Knight | Board.ColorToMove].Count; i++) 
        {
            GenerateKnightMoves(Board.PieceLists[Piece.Knight | Board.ColorToMove][i], onlyGenerateCaptures);
        }
        // ビショップ
        for (int i = 0; i < Board.PieceLists[Piece.Bishop | Board.ColorToMove].Count; i++) 
        {
            GenerateSlidingMoves(Board.PieceLists[Piece.Bishop | Board.ColorToMove][i], Piece.Bishop, onlyGenerateCaptures);
        }
        // クイーン
        for (int i = 0; i < Board.PieceLists[Piece.Queen | Board.ColorToMove].Count; i++) 
        {
            GenerateSlidingMoves(Board.PieceLists[Piece.Queen | Board.ColorToMove][i], Piece.Queen, onlyGenerateCaptures);
        }
        // ルーク
        for (int i = 0; i < Board.PieceLists[Piece.Rook | Board.ColorToMove].Count; i++) 
        {
            GenerateSlidingMoves(Board.PieceLists[Piece.Rook | Board.ColorToMove][i], Piece.Rook, onlyGenerateCaptures);
        }
        // キング
        GenerateKingMoves(Board.PieceLists[Piece.King | Board.ColorToMove][0], onlyGenerateCaptures);

        
        return moves;
    }

    public static void AddLegalMove(Move move) 
    {
        int startSquare = move.StartSquare;
        int targetSquare = move.TargetSquare;
        int startPiece = Board.Square[startSquare];

        // キングは非攻撃対象マスに移動しなければならない
        if (Piece.IsType(startPiece, Piece.King) && Board.OpponentAttackingSquares.Contains(targetSquare)) 
            return;

        // ダブルチェック以上の場合
        if (Board.OpponentCheckingPiecesCount > 1) 
        {
            // キングを非攻撃対象マスに移動しなければならない
            if (!Piece.IsType(startPiece, Piece.King)) 
                return;
        } 
        
        // 普通のチェックの場合
        else if (Board.OpponentCheckingPiecesCount == 1) 
        {
            // キングを非攻撃対象マスに移動していないのでキングでないピースでチェックを阻止しなければならない
            if (!Piece.IsType(startPiece, Piece.King) && !Board.OpponentCheckRelatedSquares.Contains(targetSquare))
                return;
        }

        // アンパサンによるピン解除の検知
        if (move.MoveFlag == Move.EnPassantCaptureFlag && move.TargetSquare == Board.OpponentEnpassantExceptionTargetSquare)
            return;

        // ピンされていたらそのライン上のみ移動可能
        foreach (HashSet<int> pinningSquare in Board.OpponentPinningSquaresLists) 
        {
            if (pinningSquare.Contains(startSquare) && !pinningSquare.Contains(targetSquare))
                return;
        }

        moves.Add(move);
    }

    static void GenerateSlidingMoves(int startSquare, int piece, bool onlyGenerateCaptures = false) 
    { 
        int startDirIndex = Piece.IsType (piece, Piece.Bishop) ? 4 : 0;
        int endDirIndex = Piece.IsType(piece, Piece.Rook) ? 4 : 8;

        for (int directionIndex = startDirIndex; directionIndex < endDirIndex; directionIndex++) 
        {
            for (int n = 0; n < PieceMove.NumSquaresToEdge[startSquare][directionIndex]; n++) 
            {
                int targetSquare = startSquare + PieceMove.DirectionOffsets[directionIndex] * (n + 1);
                int targetPiece = Board.Square[targetSquare];

                // 自分の駒があればその方向の探索終了
                if (Piece.IsColor(targetPiece, Board.ColorToMove))
                    break;

                // 相手の駒があった場合はcaptureするためその方向の探索終了
                if (Piece.IsColor(targetPiece, Board.OpponentColor)) 
                {
                    AddLegalMove(new Move(startSquare, targetSquare, Move.CaptureFlag));
                    break;
                } 
                else if (!onlyGenerateCaptures) 
                {
                    AddLegalMove(new Move(startSquare, targetSquare, Move.NoFlag));
                }
            }
        }
    }

    static void GenerateKingMoves(int startSquare, bool onlyGenerateCaptures = false) 
    {
        foreach (int targetSquare in PieceMove.SquaresToSearchForKing[startSquare]) 
        {
            // 自分の駒があればスキップ
            int targetPiece = Board.Square[targetSquare];
            if (Piece.IsColor(targetPiece, Board.ColorToMove))
                continue;
            
            // 相手の駒はcapture
            if (Piece.IsColor(targetPiece, Board.OpponentColor))
                AddLegalMove(new Move(startSquare, targetSquare, Move.CaptureFlag));
            
            else if (!onlyGenerateCaptures)
                AddLegalMove(new Move(startSquare, targetSquare, Move.NoFlag));
        }

        // キャスリング
        // チェックされているときはキャスリング不可
        if (Board.OpponentAttackingSquares.Contains(startSquare) || onlyGenerateCaptures)
            return;

        if (Board.CurrentGameState.HasKingsideCastleRight(Board.IsWhiteToMove)) 
        {
            for (int i = 0; i < 2; i++) 
            {
                int checkSquare = startSquare + i + 1;
                // ピースが存在するかキャスリング経路が攻撃されている場合も不可
                if (Board.Square[checkSquare] != Piece.None || Board.OpponentAttackingSquares.Contains(checkSquare))
                    break;

                // 確認終了
                if (i == 1)
                    AddLegalMove(new Move(startSquare, checkSquare, Move.CastleFlag));
            }
        }
        if (Board.CurrentGameState.HasQueensideCastleRight(Board.IsWhiteToMove)) 
        {
            for (int i = 0; i < 3; i++) 
            {
                int checkSquare = startSquare - i - 1;
                if (Board.Square[checkSquare] != Piece.None)
                    break;
                
                // キャスリング経路が攻撃されている場合も不可
                if (i < 2 && Board.OpponentAttackingSquares.Contains(checkSquare))
                    break;
            
                // 確認終了
                if (i == 2)
                    AddLegalMove(new Move(startSquare, checkSquare + 1, Move.CastleFlag));
            }
        }
    }

    static void GenerateKnightMoves(int startSquare, bool onlyGenerateCaptures = false) 
    {
        foreach (int targetSquare in PieceMove.SquaresToSearchForKnight[startSquare]) 
        {       
            // 自分の駒があればスキップ
            int targetPiece = Board.Square[targetSquare];
            if (Piece.IsColor(targetPiece, Board.ColorToMove)) 
                continue;

            // 相手の駒はキャプチャ
            if (Piece.IsColor(targetPiece, Board.OpponentColor)) 
                AddLegalMove(new Move(startSquare, targetSquare, Move.CaptureFlag));
            
            else if (!onlyGenerateCaptures)
                AddLegalMove(new Move(startSquare, targetSquare, Move.NoFlag));
        }
    }

    static void GeneratePawnMoves(int startSquare, bool onlyGenerateCaptures = false) 
    {
        // 黒なら下方向
        int direction = Board.IsWhiteToMove ? 1 : -1;
        int targetSquare = startSquare + 8 * direction;
        if (BoardHelper.IllegalSquare(targetSquare)) 
            return;
        
        int targetPiece = Board.Square[targetSquare];
        if (targetPiece == Piece.None && !onlyGenerateCaptures) 
        {
            // プロモーション
            int edgeRank = Board.IsWhiteToMove ? 7 : 0;
            if (BoardHelper.Rank(targetSquare) == edgeRank) 
            {
                AddLegalMove(new Move(startSquare, targetSquare, Move.PromoteToQueenFlag));
                AddLegalMove(new Move(startSquare, targetSquare, Move.PromoteToRookFlag));
                AddLegalMove(new Move(startSquare, targetSquare, Move.PromoteToBishopFlag));
                AddLegalMove(new Move(startSquare, targetSquare, Move.PromoteToKnightFlag));
            } 

            else 
            {
                AddLegalMove(new Move(startSquare, targetSquare, Move.NoFlag));

                // ダブルポーン
                int defaultRank = Board.IsWhiteToMove ? 1 : 6;
                if (BoardHelper.Rank(startSquare) == defaultRank) 
                {
                    targetSquare = startSquare + 16 * direction;
                    targetPiece = Board.Square[targetSquare];
                    if (targetPiece == Piece.None)
                        AddLegalMove(new Move(startSquare, targetSquare, Move.DoublePawnFlag));
                }
            }
        }
        
        // キャプチャ
        foreach (int targetSquareToCapture in PieceMove.SquaresToSearchForPawnCapture[startSquare][BoardHelper.ColorIndexFromColor(Board.ColorToMove)])
        {   
            targetPiece = Board.Square[targetSquareToCapture];
            if (Piece.IsColor(targetPiece, Board.OpponentColor))
            {
                int edgeRank = Board.IsWhiteToMove ? 7 : 0;
                if (BoardHelper.Rank(targetSquareToCapture) == edgeRank) 
                {
                    AddLegalMove(new Move(startSquare, targetSquareToCapture, Move.PromoteToQueenFlag | Move.CaptureFlag));
                    AddLegalMove(new Move(startSquare, targetSquareToCapture, Move.PromoteToRookFlag | Move.CaptureFlag));
                    AddLegalMove(new Move(startSquare, targetSquareToCapture, Move.PromoteToBishopFlag | Move.CaptureFlag));
                    AddLegalMove(new Move(startSquare, targetSquareToCapture, Move.PromoteToKnightFlag | Move.CaptureFlag));
                } 
                else 
                {
                    AddLegalMove(new Move(startSquare, targetSquareToCapture, Move.CaptureFlag));
                }
            } 
            else if (targetSquareToCapture == Board.CurrentGameState.enPassantSquare) 
            {
                AddLegalMove(new Move(startSquare, targetSquareToCapture, Move.EnPassantCaptureFlag));
            }
        }
    }
}
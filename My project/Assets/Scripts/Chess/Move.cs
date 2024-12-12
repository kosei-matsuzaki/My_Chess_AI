using System;
using System.Collections.Generic;

public readonly struct Move 
{
    
    // format: qkQKFFFFEEEEEEPPPPPPTTTTTTSSSSSS;
    // KQkq = castle, F = move flag, E = enpassantTargetSquare, P = targetPiece, T = target square, S = start square
    public readonly int moveValue;

    public const int NoFlag = 0b0000;
    public const int CaptureMask = 0b1000;
    public const int CaptureFlag = 0b1000;
    public const int EnPassantCaptureFlag = 0b1001;
    public const int CastleFlag = 0b0010;
    public const int DoublePawnFlag = 0b0011;

    public const int PromoteMask = 0b0100;
    public const int PromotePieceMask = 0b0011;
    public const int PromoteToQueenFlag = 0b0100;
    public const int PromoteToKnightFlag = 0b0101;
    public const int PromoteToRookFlag = 0b0110;
    public const int PromoteToBishopFlag = 0b0111;
    public static readonly int[] PromotingPiece = {Piece.Queen, Piece.Knight, Piece.Rook, Piece.Bishop};

    public Move(int startSquare, int targetSquare, int targetPiece, int flag) 
    {
        moveValue = (startSquare) |
                    (targetSquare << 6) |
                    (targetPiece << 12) |
                    (Board.EnPassantTargetSquare << 18) |
                    (flag << 24) |
                    (Board.WhiteKingSideCastleAvailable ? 1 << 28 : 0) |
                    (Board.WhiteQueenSideCastleAvailable ? 1 << 29 : 0) |
                    (Board.BlackKingSideCastleAvailable ? 1 << 30 : 0) |
                    (Board.BlackQueenSideCastleAvailable ? 1 << 31 : 0);
    }
    public readonly int StartSquare => moveValue & 0b00000000000000000000111111;
    public readonly int TargetSquare => (moveValue >> 6) & 0b111111;
    public readonly int TargetPiece => (moveValue >> 12) & 0b111111;
    public readonly int CacheEnPassantTargetSquare => (moveValue >> 18) & 0b111111;
    public readonly int MoveFlag => (moveValue >> 24) & 0b1111;

    public readonly bool CacheWhiteKingSideCastleAvailable => (moveValue & (1 << 28)) != 0;
    public readonly bool CacheWhiteQueenSideCastleAvailable => (moveValue & (1 << 29)) != 0;
    public readonly bool CacheBlackKingSideCastleAvailable => (moveValue & (1 << 30)) != 0;
    public readonly bool CacheBlackQueenSideCastleAvailable => (moveValue & (1 << 31)) != 0;

    public static Move NullMove => new Move(0, 0, 0, 0);
}

public class MoveHelper {
    public static bool IsPromote(int flag, out int promotingPiece) 
    {
        promotingPiece = Piece.None;
        if ((flag & Move.PromoteMask) != Move.PromoteMask) 
            return false;

        promotingPiece = Move.PromotingPiece[flag & Move.PromotePieceMask];
        return true;
    }

    public static int PromotePieceTypeByFlag(int flag) 
    {
        if ((flag & Move.PromoteMask) != Move.PromoteMask) 
            return Piece.None;
        return Move.PromotingPiece[flag & Move.PromotePieceMask];
    }

    public static bool IsMove(Move a, Move b) 
    {
        return a.moveValue == b.moveValue;
    }

    public static bool IsNull(Move move) 
    {
        return move.StartSquare == move.TargetSquare;
    }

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
        foreach(int pawnSquare in Board.PieceLists[Piece.Pawn | Board.ColorToMove]) 
        {
            GeneratePawnMoves(pawnSquare, onlyGenerateCaptures);
        }
        // ナイト
        foreach(int knightSquare in Board.PieceLists[Piece.Knight | Board.ColorToMove]) 
        {
            GenerateKnightMoves(knightSquare, onlyGenerateCaptures);
        }
        // ビショップ
        foreach (int bishopSquare in Board.PieceLists[Piece.Bishop | Board.ColorToMove]) 
        {
            GenerateSlidingMoves(bishopSquare, Piece.Bishop, onlyGenerateCaptures);
        }
        // クイーン
        foreach (int queenSquare in Board.PieceLists[Piece.Queen | Board.ColorToMove]) 
        {
            GenerateSlidingMoves(queenSquare, Piece.Queen, onlyGenerateCaptures);
        }
        // ルーク
        foreach (int rookSquare in Board.PieceLists[Piece.Rook | Board.ColorToMove]) 
        {
            GenerateSlidingMoves(rookSquare, Piece.Rook, onlyGenerateCaptures);
        }
        // キング
        foreach(int kingSquare in Board.PieceLists[Piece.King | Board.ColorToMove]) 
        {
            GenerateKingMoves(kingSquare, onlyGenerateCaptures);
        }
        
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
                if (Piece.IsColor(targetPiece, BoardHelper.FriendlyColor()))
                    break;

                // 相手の駒があった場合はcaptureするためその方向の探索終了
                if (Piece.IsColor(targetPiece, BoardHelper.OpponentColor())) 
                {
                    AddLegalMove(new Move(startSquare, targetSquare, targetPiece, Move.CaptureFlag));
                    break;
                } 
                else if (!onlyGenerateCaptures) 
                {
                    AddLegalMove(new Move(startSquare, targetSquare, targetPiece, Move.NoFlag));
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
            if (Piece.IsColor(targetPiece, BoardHelper.FriendlyColor()))
                continue;
            
            // 相手の駒はcapture
            if (Piece.IsColor(targetPiece, BoardHelper.OpponentColor()))
                AddLegalMove(new Move(startSquare, targetSquare, targetPiece, Move.CaptureFlag));
            
            else if (!onlyGenerateCaptures)
                AddLegalMove(new Move(startSquare, targetSquare, targetPiece, Move.NoFlag));
        }

        // キャスリング
        // チェックされているときはキャスリング不可
        if (Board.OpponentAttackingSquares.Contains(startSquare) || onlyGenerateCaptures)
            return;

        else if (Board.IsWhiteToMove) 
        {
            // Short castle
            if (Board.WhiteKingSideCastleAvailable) 
            {
                for (int i = 0; i < 2; i++) 
                {
                    int checkSquare = startSquare + i + 1;
                    // ピースが存在するかキャスリング経路が攻撃されている場合も不可
                    if (Board.Square[checkSquare] != Piece.None || Board.OpponentAttackingSquares.Contains(checkSquare))
                        break;

                    // 確認終了
                    if (i == 1)
                        AddLegalMove(new Move(startSquare, checkSquare, Piece.None, Move.CastleFlag));
                }
            }
            // long castle
            if (Board.WhiteQueenSideCastleAvailable) 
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
                        AddLegalMove(new Move(startSquare, checkSquare + 1, Piece.None, Move.CastleFlag));
                }
            }
        } 
        else 
        {    
            // Short castle
            if (Board.BlackKingSideCastleAvailable) 
            {
                for (int i = 0; i < 2; i++) 
                {
                    int checkSquare = startSquare + i + 1;
                    // ピースが存在するかキャスリング経路が攻撃されている場合も不可
                    if (Board.Square[checkSquare] != Piece.None || Board.OpponentAttackingSquares.Contains(checkSquare))
                        break;
                    
                    // 確認終了
                    if (i == 1)
                        AddLegalMove(new Move(startSquare, checkSquare, Piece.None, Move.CastleFlag));
                }
            }
            // long castle
            if (Board.BlackQueenSideCastleAvailable) 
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
                        AddLegalMove(new Move(startSquare, checkSquare + 1, Piece.None, Move.CastleFlag));
                }
            }
        }
    }

    static void GenerateKnightMoves(int startSquare, bool onlyGenerateCaptures = false) 
    {
        foreach (int targetSquare in PieceMove.SquaresToSearchForKnight[startSquare]) 
        {       
            // 自分の駒があればスキップ
            int targetPiece = Board.Square[targetSquare];
            if (Piece.IsColor(targetPiece, BoardHelper.FriendlyColor())) 
                continue;

            // 相手の駒はキャプチャ
            if (Piece.IsColor(targetPiece, BoardHelper.OpponentColor())) 
                AddLegalMove(new Move(startSquare, targetSquare, targetPiece, Move.CaptureFlag));
            
            else if (!onlyGenerateCaptures)
                AddLegalMove(new Move(startSquare, targetSquare, targetPiece, Move.NoFlag));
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
                AddLegalMove(new Move(startSquare, targetSquare, targetPiece, Move.PromoteToQueenFlag));
                AddLegalMove(new Move(startSquare, targetSquare, targetPiece, Move.PromoteToRookFlag));
                AddLegalMove(new Move(startSquare, targetSquare, targetPiece, Move.PromoteToBishopFlag));
                AddLegalMove(new Move(startSquare, targetSquare, targetPiece, Move.PromoteToKnightFlag));
            } 

            else 
            {
                AddLegalMove(new Move(startSquare, targetSquare, targetPiece, Move.NoFlag));

                // ダブルポーン
                int defaultRank = Board.IsWhiteToMove ? 1 : 6;
                if (BoardHelper.Rank(startSquare) == defaultRank) 
                {
                    targetSquare = startSquare + 16 * direction;
                    targetPiece = Board.Square[targetSquare];
                    if (targetPiece == Piece.None)
                        AddLegalMove(new Move(startSquare, targetSquare, targetPiece, Move.DoublePawnFlag));
                }
            }
        }
        
        // キャプチャ
        foreach (int targetSquareToCapture in PieceMove.SquaresToSearchForPawnCapture[startSquare][BoardHelper.ColorIndexFromColor(BoardHelper.FriendlyColor())])
        {   
            targetPiece = Board.Square[targetSquareToCapture];
            if (Piece.IsColor(targetPiece, BoardHelper.OpponentColor()))
            {
                int edgeRank = Board.IsWhiteToMove ? 7 : 0;
                if (BoardHelper.Rank(targetSquareToCapture) == edgeRank) 
                {
                    AddLegalMove(new Move(startSquare, targetSquareToCapture, targetPiece, Move.PromoteToQueenFlag | Move.CaptureFlag));
                    AddLegalMove(new Move(startSquare, targetSquareToCapture, targetPiece, Move.PromoteToRookFlag | Move.CaptureFlag));
                    AddLegalMove(new Move(startSquare, targetSquareToCapture, targetPiece, Move.PromoteToBishopFlag | Move.CaptureFlag));
                    AddLegalMove(new Move(startSquare, targetSquareToCapture, targetPiece, Move.PromoteToKnightFlag | Move.CaptureFlag));
                } 
                else 
                {
                    AddLegalMove(new Move(startSquare, targetSquareToCapture, targetPiece, Move.CaptureFlag));
                }
            } 
            else if (targetSquareToCapture == Board.EnPassantTargetSquare) 
            {
                AddLegalMove(new Move(startSquare, targetSquareToCapture, targetPiece, Move.EnPassantCaptureFlag));
            }
        }
    }
}
using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;

public struct Move {
    public readonly int StartSquare;
    public readonly int TargetSquare;
    public readonly int TargetPiece;
    public readonly int PromotePiece;

    public readonly int CacheEnPassantTargetSquare;
    public readonly bool CacheWhiteShortCastleAvailable;
    public readonly bool CacheWhiteLongCastleAvailable;
    public readonly bool CacheBlackShortCastleAvailable;
    public readonly bool CacheBlackLongCastleAvailable;
    
    public readonly int Type;

    public Move(int startSquare, int targetSquare, int moveType, int targetPiece, int promote)
    {
        StartSquare = startSquare;
        TargetSquare = targetSquare;
        Type = moveType;
        PromotePiece = promote;

        CacheEnPassantTargetSquare = Board.EnPassantTargetSquare;
        CacheWhiteShortCastleAvailable = Board.WhiteShortCastleAvailable;
        CacheWhiteLongCastleAvailable = Board.WhiteLongCastleAvailable;
        CacheBlackShortCastleAvailable = Board.BlackShortCastleAvailable;
        CacheBlackLongCastleAvailable = Board.BlackLongCastleAvailable;
        TargetPiece = targetPiece;
    }
}

public static class MoveType {
    public const int Invalid = 0;
    public const int SelfMove = 1;
    public const int Capture = 2;
    public const int Castle = 3;
    public const int Promote = 4;
    public const int DoublePawn = 5;
    public const int Enpassant = 6;
    public const int Check = 7;
    public const int Checkmate = 8;
}


public class MoveData {
    public static readonly int[][] NumSquaresToEdge = new int[64][]; // 各マスの方向別移動可能距離
    static MoveData() {
        for (int file = 0; file < 8; file++) {
            for (int rank = 0; rank < 8; rank++) {
                int numNorth = 7 - rank;
                int numSouth = rank;
                int numWest = file;
                int numEast = 7 - file;

                int square = Board.SquareIndex(rank, file);

                NumSquaresToEdge[square] = new int[] {
                    numNorth,
                    numSouth,
                    numWest,
                    numEast,
                    Math.Min(numNorth, numWest),
                    Math.Min(numSouth, numEast),
                    Math.Min(numNorth, numEast),
                    Math.Min(numSouth, numWest)
                };
            }
        }
    }

    public static List<Move> moves;
    public static List<Move> legalMoves;

    public static Move FindMove(int startSquare, int targetSquare) 
    {
        int index = legalMoves.FindIndex(move => move.StartSquare == startSquare && move.TargetSquare == targetSquare);
        if (index == -1) {
            return new Move(0, 0, MoveType.Invalid, Piece.None, Piece.None);
        }
        return legalMoves[index];
    }

    public static List<Move> GenerateMoves () {
        moves = new List<Move> ();

        // 手番側の移動可能の全パターン探索
        for (int startSquare = 0; startSquare < 64; startSquare ++) {
            int piece = Board.Square[startSquare];
            if (Piece.IsColor(piece, Board.ColorToMove)) {
                if (Piece.IsSlidingPiece(piece)) {
                    GenerateSlidingMoves(startSquare, piece);
                } else if (Piece.IsType(piece, Piece.Pawn)) {
                    GeneratePawnMoves(startSquare, piece);
                } else if (Piece.IsType(piece, Piece.King))  {
                    GenerateKingMoves(startSquare);
                } else if (Piece.IsType(piece, Piece.Knight))  {
                    GenerateKnightMoves(startSquare);
                }
            }
        }

        return moves;
    }

    public static void GenerateLegalMoves () {
        List<Move> pseudoLegalMoves = GenerateMoves();
        legalMoves = new List<Move> ();

        foreach (Move moveToVerify in pseudoLegalMoves) {
            Board.MakeMove(moveToVerify);
            List<Move> oppenentResponses = GenerateMoves();

            int myKingSquare = Board.FindSquareByPiece(Piece.King | Board.OpponentColor());
            if (!oppenentResponses.Any(response => response.TargetSquare == myKingSquare)) {
                legalMoves.Add(moveToVerify);
            }

            Board.UnmakeMove(moveToVerify);
        }
        return;
    }

    public static readonly int[] DirectionOffsets = { 8, -8, -1, 1, 7, -7, 9, -9 }; // 隣接マスのインデックス差分
    public static readonly int[] RightDirectionOffsets = {9, 1, -7};
    public static readonly int[] LeftDirectionOffsets = {7, -1, -9};

    static void GenerateSlidingMoves(int startSquare, int piece) { 
        int startDirIndex = Piece.IsType (piece, Piece.Bishop) ? 4 : 0;
        int endDirIndex = Piece.IsType(piece, Piece.Rook) ? 4 : 8;

        for (int directionIndex = startDirIndex; directionIndex < endDirIndex; directionIndex++) {
            for (int n = 0; n < NumSquaresToEdge[startSquare][directionIndex]; n++) {
                int targetSquare = startSquare + DirectionOffsets[directionIndex] * (n + 1);
                int pieceOnTargetSquare = Board.Square[targetSquare];

                // 自分の駒があればその方向の探索終了
                if (Piece.IsColor(pieceOnTargetSquare, Board.FreindlyColor())) {
                    break;
                }

                // 相手の駒があった場合はcaptureするためその方向の探索終了
                if (Piece.IsColor(pieceOnTargetSquare, Board.OpponentColor())) {
                    moves.Add(new Move(startSquare, targetSquare, MoveType.Capture, pieceOnTargetSquare, Piece.None));
                    break;
                }
                moves.Add(new Move(startSquare, targetSquare, MoveType.SelfMove, Piece.None, Piece.None));
            }
        }
    }

    static void GenerateKingMoves(int startSquare) {
        for (int directionIndex = 0; directionIndex < 8; directionIndex++) {
            // 盤面外の場合はスキップ
            int targetSquare = startSquare + DirectionOffsets[directionIndex];
            if (InvalidOffsetForKing(startSquare, targetSquare, DirectionOffsets[directionIndex])) {
                continue;
            }
            
            // 自分の駒があればスキップ
            int pieceOnTargetSquare = Board.Square[targetSquare];
            if (Piece.IsColor(pieceOnTargetSquare, Board.FreindlyColor())) {
                continue;
            }
            
            // 相手の駒はcapture
            if (Piece.IsColor(pieceOnTargetSquare, Board.OpponentColor())) {
                moves.Add(new Move(startSquare, targetSquare, MoveType.Capture, pieceOnTargetSquare, Piece.None));
            } else {
                moves.Add(new Move(startSquare, targetSquare, MoveType.SelfMove, Piece.None, Piece.None));
            }
        }

        // キャスリング
        if (Piece.IsColor(Board.ColorToMove, Piece.White)) {
            // Short castle
            if (Board.WhiteShortCastleAvailable) {
                for (int i = 0; i < 2; i++) {
                    int checkSquare = startSquare + i + 1;
                    if (Board.Square[checkSquare] != Piece.None) {
                        break;
                    }
                    // 確認終了
                    if (i == 1) {
                        moves.Add(new Move(startSquare, checkSquare, MoveType.Castle, Piece.None, Piece.None));
                    }
                }
            }
            // long castle
            if (Board.WhiteLongCastleAvailable) {
                for (int i = 0; i < 3; i++) {
                    int checkSquare = startSquare - i - 1;
                    if (Board.Square[checkSquare] != Piece.None) {
                        break;
                    }
                    // 確認終了
                    if (i == 2) {
                        moves.Add(new Move(startSquare, checkSquare, MoveType.Castle, Piece.None, Piece.None));
                    }
                }
            }
        } else {    
            // Short castle
            if (Board.BlackShortCastleAvailable) {
                for (int i = 0; i < 2; i++) {
                    int checkSquare = startSquare + i + 1;
                    if (Board.Square[checkSquare] != Piece.None) {
                        break;
                    }
                    // 確認終了
                    if (i == 1) {
                        moves.Add(new Move(startSquare, checkSquare, MoveType.Castle, Piece.None, Piece.None));
                    }
                }
            }
            // long castle
            if (Board.BlackLongCastleAvailable) {
                for (int i = 0; i < 3; i++) {
                    int checkSquare = startSquare - i - 1;
                    if (Board.Square[checkSquare] != Piece.None) {
                        break;
                    }
                    // 確認終了
                    if (i == 2) {
                        moves.Add(new Move(startSquare, checkSquare, MoveType.Castle, Piece.None, Piece.None));
                    }
                }
            }
        }
    }

    static bool InvalidOffsetForKing(int startSquare, int targetSquare, int offset) {
        return Board.IllegalSquare(targetSquare) || 
        (Board.File(startSquare) == 0 & LeftDirectionOffsets.Any(o => o == offset)) ||
        (Board.File(startSquare) == 7 & RightDirectionOffsets.Any(o => o == offset));
    }

    public static readonly int[] KnightOffsets = {-17, -15, -10, -6, 6, 10, 15, 17}; // ナイトの移動インデックス差分
    public static readonly int[] MostRightKnightOffsets = {10, -6};
    public static readonly int[] RightKnightOffsets = {17, 10, -6, -15};
    public static readonly int[] MostLeftKnightOffsets = {-10, 6};
    public static readonly int[] LeftKnightOffsets = {-17, -10, 6, 15};

    static void GenerateKnightMoves(int startSquare) {
        foreach (int offset in KnightOffsets) {        
            // 盤面外の場合はスキップ   
            int targetSquare = startSquare + offset;
            if (InvalidOffsetForKnight(startSquare, targetSquare, offset)) continue;

            // 自分の駒があればスキップ
            int pieceOnTargetSquare = Board.Square[targetSquare];
            if (Piece.IsColor(pieceOnTargetSquare, Board.FreindlyColor())) {
                continue;
            }

            // 相手の駒はキャプチャ
            if (Piece.IsColor(pieceOnTargetSquare, Board.OpponentColor())) {
                moves.Add(new Move(startSquare, targetSquare, MoveType.Capture, pieceOnTargetSquare, Piece.None));
            } else {
                moves.Add(new Move(startSquare, targetSquare, MoveType.SelfMove, Piece.None, Piece.None));
            }
        }
    }
    static bool InvalidOffsetForKnight(int startSquare, int targetSquare, int offset) {
        return Board.IllegalSquare(targetSquare) || 
        (Board.File(startSquare) == 0 & LeftKnightOffsets.Any(o => o == offset)) || 
        (Board.File(startSquare) == 1 & MostLeftKnightOffsets.Any(o => o == offset)) ||
        (Board.File(startSquare) == 6 & MostRightKnightOffsets.Any(o => o == offset)) ||
        (Board.File(startSquare) == 7 & RightKnightOffsets.Any(o => o == offset));
    }


    public static readonly int[] PawnCaptureOffsets = {-7, -9, 7, 9}; // ナイトの移動インデックス差分
    public static readonly int[] LeftPawnCaptureOffsets = {7, -9};
    public static readonly int[] RightPawnCaptureOffsets = {9, -7};

    static void GeneratePawnMoves(int startSquare, int piece) {
        // 黒なら下方向
        int direction = Piece.IsColor(piece, Piece.White) ? 1 : -1;

        int targetSquare = startSquare + 8 * direction;
        // 盤面外の場合はスキップ 
        if (!Board.IllegalSquare(targetSquare)) {
            int pieceOnTargetSquare = Board.Square[targetSquare];
            if (pieceOnTargetSquare == Piece.None) {
                // プロモーション
                int edgeRank = Piece.IsColor(piece, Piece.White) ? 7 : 0;
                if (Board.Rank(targetSquare) == edgeRank) {
                    moves.Add(new Move(startSquare, targetSquare, MoveType.Promote, Piece.None, Piece.Queen));
                    moves.Add(new Move(startSquare, targetSquare, MoveType.Promote, Piece.None, Piece.Bishop));
                    moves.Add(new Move(startSquare, targetSquare, MoveType.Promote, Piece.None, Piece.Rook));
                    moves.Add(new Move(startSquare, targetSquare, MoveType.Promote, Piece.None, Piece.Knight));
                } else {
                    moves.Add(new Move(startSquare, targetSquare, MoveType.SelfMove, Piece.None, Piece.None));
                    // ダブルポーン
                    targetSquare = startSquare + 16 * direction;
                    // 盤面外の場合はスキップ 
                    if (!Board.IllegalSquare(targetSquare)) {
                        pieceOnTargetSquare = Board.Square[targetSquare];
                        int defaultRank = Piece.IsColor(piece, Piece.White) ? 1 : 6;
                        if (pieceOnTargetSquare == Piece.None & Board.Rank(startSquare) == defaultRank) {
                            moves.Add(new Move(startSquare, targetSquare, MoveType.DoublePawn, Piece.None, Piece.None));
                        }
                    }
                }
            }
        }
        
        // キャプチャ
        foreach (int captureOffset in PawnCaptureOffsets)
        {   
            targetSquare = startSquare + captureOffset;
            if (InvalidOffsetForPawnCapture(startSquare, targetSquare, captureOffset)) continue;

            int pieceOnTargetSquare = Board.Square[targetSquare];
            if (Piece.IsColor(pieceOnTargetSquare, Board.OpponentColor()))
            {
                moves.Add(new Move(startSquare, targetSquare, MoveType.Capture, pieceOnTargetSquare, Piece.None));
            } else if (targetSquare == Board.EnPassantTargetSquare) {
                moves.Add(new Move(startSquare, targetSquare, MoveType.Enpassant, Piece.None, Piece.None));
            }
        }
    }

    static bool InvalidOffsetForPawnCapture(int startSquare, int targetSquare, int offset) {
        return Board.IllegalSquare(targetSquare) || 
        (Piece.IsColor(Board.ColorToMove, Piece.White) & offset < 0) ||  
        (Piece.IsColor(Board.ColorToMove, Piece.Black) & offset > 0) || 
        (Board.File(startSquare) == 0 & LeftPawnCaptureOffsets.Any(o => o == offset)) ||
        (Board.File(startSquare) == 7 & RightPawnCaptureOffsets.Any(o => o == offset));
    }
}
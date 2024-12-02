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
    public readonly bool CacheWhiteKingSideCastleAvailable;
    public readonly bool CacheWhiteQueenSideCastleAvailable;
    public readonly bool CacheBlackKingSideCastleAvailable;
    public readonly bool CacheBlackQueenSideCastleAvailable;
    
    public int Type;

    public Move(int startSquare, int targetSquare, int moveType, int targetPiece, int promote)
    {
        StartSquare = startSquare;
        TargetSquare = targetSquare;
        Type = moveType;
        PromotePiece = promote;

        CacheEnPassantTargetSquare = Board.EnPassantTargetSquare;
        CacheWhiteKingSideCastleAvailable = Board.WhiteKingSideCastleAvailable;
        CacheWhiteQueenSideCastleAvailable = Board.WhiteQueenSideCastleAvailable;
        CacheBlackKingSideCastleAvailable = Board.BlackKingSideCastleAvailable;
        CacheBlackQueenSideCastleAvailable = Board.BlackQueenSideCastleAvailable;
        TargetPiece = targetPiece;
    }
}


public static class MoveType {
    public const int Invalid = 0;
    public const int SelfMove = 1;
    public const int Capture = 2;
    public const int Castle = 3;
    public const int Promote = 4;
    public const int CaptureAndPromote = 5;
    public const int DoublePawn = 6;
    public const int Enpassant = 7;
    public const int Check = 8;
    public const int Checkmate = 9;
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

                int square = BoardHelper.SquareIndex(rank, file);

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

    public static readonly int[] DirectionOffsets = { 8, -8, -1, 1, 7, -7, 9, -9 }; // 隣接マスのインデックス差分
    public static readonly int[] RightDirectionOffsets = {9, 1, -7};
    public static readonly int[] LeftDirectionOffsets = {7, -1, -9};

    public static bool InvalidOffsetForKing(int startSquare, int targetSquare, int offset) {
        return BoardHelper.IllegalSquare(targetSquare) || 
        (BoardHelper.File(startSquare) == 0 & LeftDirectionOffsets.Any(o => o == offset)) ||
        (BoardHelper.File(startSquare) == 7 & RightDirectionOffsets.Any(o => o == offset));
    }

    public static readonly int[] KnightOffsets = {-17, -15, -10, -6, 6, 10, 15, 17}; // ナイトの移動インデックス差分
    public static readonly int[] MostRightKnightOffsets = {10, -6};
    public static readonly int[] RightKnightOffsets = {17, 10, -6, -15};
    public static readonly int[] MostLeftKnightOffsets = {-10, 6};
    public static readonly int[] LeftKnightOffsets = {-17, -10, 6, 15};

    public static bool InvalidOffsetForKnight(int startSquare, int targetSquare, int offset) {
        return BoardHelper.IllegalSquare(targetSquare) || 
        (BoardHelper.File(startSquare) == 0 & LeftKnightOffsets.Any(o => o == offset)) || 
        (BoardHelper.File(startSquare) == 1 & MostLeftKnightOffsets.Any(o => o == offset)) ||
        (BoardHelper.File(startSquare) == 6 & MostRightKnightOffsets.Any(o => o == offset)) ||
        (BoardHelper.File(startSquare) == 7 & RightKnightOffsets.Any(o => o == offset));
    }


    public static readonly int[] PawnCaptureOffsets = {-7, -9, 7, 9}; // ナイトの移動インデックス差分
    public static readonly int[] LeftPawnCaptureOffsets = {7, -9};
    public static readonly int[] RightPawnCaptureOffsets = {9, -7};

    public static bool InvalidOffsetForPawnCapture(int startSquare, int targetSquare, int offset, int piece) {
        return BoardHelper.IllegalSquare(targetSquare) || 
        (Piece.IsColor(piece, Piece.White) & offset < 0) ||  
        (Piece.IsColor(piece, Piece.Black) & offset > 0) || 
        (BoardHelper.File(startSquare) == 0 & LeftPawnCaptureOffsets.Any(o => o == offset)) ||
        (BoardHelper.File(startSquare) == 7 & RightPawnCaptureOffsets.Any(o => o == offset));
    }
}


public class MoveGenerator {
    public static List<Move> moves;

    public static Move FindMove(int startSquare, int targetSquare) 
    {
        int index = moves.FindIndex(move => move.StartSquare == startSquare && move.TargetSquare == targetSquare);
        if (index == -1) {
            return new Move(0, 0, MoveType.Invalid, Piece.None, Piece.None);
        }
        return moves[index];
    }

    public static void AddLegalMove(Move move, OpponentAttack opponentAttack) {
        int startSquare = move.StartSquare;
        int targetSquare = move.TargetSquare;
        int startPiece = Board.Square[startSquare];
        int targetPiece = Board.Square[targetSquare];

        int checkingPiecesCount = opponentAttack.CheckingPiecesSquares.Count;
        // ダブルチェック以上の場合
        if (checkingPiecesCount > 1) {
            // キングを非攻撃対象マスに移動しなければならない
            if (!Piece.IsType(startPiece, Piece.King) || opponentAttack.AttackingSquares.Any(s => s == targetSquare)) {
                return;
            }
        } 
        // 普通のチェックの場合
        else if (checkingPiecesCount == 1) {
            if (
                // キングを非攻撃対象マスに移動するか
                (Piece.IsType(startPiece, Piece.King) & opponentAttack.AttackingSquares.Any(s => s == targetSquare)) || 
                // キングでないピースでチェックを阻止しなければならない
                (!Piece.IsType(startPiece, Piece.King) & !opponentAttack.CheckingPiecesSquares.Any(s => s == targetSquare) & !opponentAttack.CheckingLineSquares.Any(s => s == targetSquare))
            ) {
                return;
            }
        }

        // 以下は全移動共通
        // キングは非攻撃対象マスに移動しなければならない
        if (Piece.IsType(startPiece, Piece.King) & opponentAttack.AttackingSquares.Any(s => s == targetSquare)) {
            return;
        }

        // ピンされていたらそのライン上のみ移動可能
        foreach (HashSet<int> line in opponentAttack.PinningLineSquares) {
            if (line.Any(s => s == startSquare) && !line.Any(s => s == targetSquare)) {
                return;
            }
        }

        // アンパサンによるピン解除の検知
        if (move.Type == MoveType.Enpassant & move.TargetSquare == opponentAttack.EnpassantExceptionTargetSquare) {
            return;
        }

        // チェックの場合のType変更
        if (Piece.IsType(targetPiece, Piece.King) & Piece.IsColor(targetPiece, BoardHelper.OpponentColor())) {
            move.Type = MoveType.Check;
        }
        moves.Add(move);
    }

    public static List<Move> GenerateMoves () {
        moves = new List<Move> ();
        OpponentAttack opponentAttack = OpponentData.ResolveOpponentAttack();

        // 手番側の移動可能の全パターン探索
        for (int startSquare = 0; startSquare < 64; startSquare ++) {
            int piece = Board.Square[startSquare];
            if (Piece.IsColor(piece, Board.ColorToMove)) {
                if (Piece.IsSlidingPiece(piece)) {
                    GenerateSlidingMoves(startSquare, piece, opponentAttack);
                } else if (Piece.IsType(piece, Piece.Pawn)) {
                    GeneratePawnMoves(startSquare, piece, opponentAttack);
                } else if (Piece.IsType(piece, Piece.King))  {
                    GenerateKingMoves(startSquare, opponentAttack);
                } else if (Piece.IsType(piece, Piece.Knight))  {
                    GenerateKnightMoves(startSquare, opponentAttack);
                }
            }
        }
        return moves;
    }


    static void GenerateSlidingMoves(int startSquare, int piece, OpponentAttack opponentAttack) { 
        int startDirIndex = Piece.IsType (piece, Piece.Bishop) ? 4 : 0;
        int endDirIndex = Piece.IsType(piece, Piece.Rook) ? 4 : 8;

        for (int directionIndex = startDirIndex; directionIndex < endDirIndex; directionIndex++) {
            for (int n = 0; n < MoveData.NumSquaresToEdge[startSquare][directionIndex]; n++) {
                int targetSquare = startSquare + MoveData.DirectionOffsets[directionIndex] * (n + 1);
                int pieceOnTargetSquare = Board.Square[targetSquare];

                // 自分の駒があればその方向の探索終了
                if (Piece.IsColor(pieceOnTargetSquare, BoardHelper.FriendlyColor())) {
                    break;
                }

                // 相手の駒があった場合はcaptureするためその方向の探索終了
                if (Piece.IsColor(pieceOnTargetSquare, BoardHelper.OpponentColor())) {
                    AddLegalMove(new Move(startSquare, targetSquare, MoveType.Capture, pieceOnTargetSquare, Piece.None), opponentAttack);
                    break;
                }
                AddLegalMove(new Move(startSquare, targetSquare, MoveType.SelfMove, Piece.None, Piece.None), opponentAttack);
            }
        }
    }

    static void GenerateKingMoves(int startSquare, OpponentAttack opponentAttack) {
        for (int directionIndex = 0; directionIndex < 8; directionIndex++) {
            // 盤面外の場合はスキップ
            int targetSquare = startSquare + MoveData.DirectionOffsets[directionIndex];
            if (MoveData.InvalidOffsetForKing(startSquare, targetSquare, MoveData.DirectionOffsets[directionIndex])) {
                continue;
            }
            
            // 自分の駒があればスキップ
            int pieceOnTargetSquare = Board.Square[targetSquare];
            if (Piece.IsColor(pieceOnTargetSquare, BoardHelper.FriendlyColor())) {
                continue;
            }
            
            // 相手の駒はcapture
            if (Piece.IsColor(pieceOnTargetSquare, BoardHelper.OpponentColor())) {
                AddLegalMove(new Move(startSquare, targetSquare, MoveType.Capture, pieceOnTargetSquare, Piece.None), opponentAttack);
            } else {
                AddLegalMove(new Move(startSquare, targetSquare, MoveType.SelfMove, Piece.None, Piece.None), opponentAttack);
            }
        }

        // キャスリング
        // チェックされているときはキャスリング不可
        if (opponentAttack.AttackingSquares.Any(s => s == startSquare)) {
            return;
        }
        else if (Piece.IsColor(Board.ColorToMove, Piece.White)) {
            // Short castle
            if (Board.WhiteKingSideCastleAvailable) {
                for (int i = 0; i < 2; i++) {
                    int checkSquare = startSquare + i + 1;
                    // ピースが存在するかキャスリング経路が攻撃されている場合も不可
                    if (Board.Square[checkSquare] != Piece.None || opponentAttack.AttackingSquares.Any(s => s == checkSquare)) {
                        break;
                    }
                    // 確認終了
                    if (i == 1) {
                        AddLegalMove(new Move(startSquare, checkSquare, MoveType.Castle, Piece.None, Piece.None), opponentAttack);
                    }
                }
            }
            // long castle
            if (Board.WhiteQueenSideCastleAvailable) {
                for (int i = 0; i < 3; i++) {
                    int checkSquare = startSquare - i - 1;
                    if (Board.Square[checkSquare] != Piece.None) {
                        break;
                    }
                    // キャスリング経路が攻撃されている場合も不可
                    if (i < 2 & opponentAttack.AttackingSquares.Any(s => s == checkSquare)) {
                        break;
                    }
                    // 確認終了
                    if (i == 2) {
                        AddLegalMove(new Move(startSquare, checkSquare + 1, MoveType.Castle, Piece.None, Piece.None), opponentAttack);
                    }
                }
            }
        } else {    
            // Short castle
            if (Board.BlackKingSideCastleAvailable) {
                for (int i = 0; i < 2; i++) {
                    int checkSquare = startSquare + i + 1;
                    // ピースが存在するかキャスリング経路が攻撃されている場合も不可
                    if (Board.Square[checkSquare] != Piece.None || opponentAttack.AttackingSquares.Any(s => s == checkSquare)) {
                        break;
                    }
                    // 確認終了
                    if (i == 1) {
                        AddLegalMove(new Move(startSquare, checkSquare, MoveType.Castle, Piece.None, Piece.None), opponentAttack);
                    }
                }
            }
            // long castle
            if (Board.BlackQueenSideCastleAvailable) {
                for (int i = 0; i < 3; i++) {
                    int checkSquare = startSquare - i - 1;
                    if (Board.Square[checkSquare] != Piece.None) {
                        break;
                    }
                    // キャスリング経路が攻撃されている場合も不可
                    if (i < 2 & opponentAttack.AttackingSquares.Any(s => s == checkSquare)) {
                        break;
                    }
                    // 確認終了
                    if (i == 2) {
                        AddLegalMove(new Move(startSquare, checkSquare + 1, MoveType.Castle, Piece.None, Piece.None), opponentAttack);
                    }
                }
            }
        }
    }

    static void GenerateKnightMoves(int startSquare, OpponentAttack opponentAttack) {
        foreach (int offset in MoveData.KnightOffsets) {        
            // 盤面外の場合はスキップ   
            int targetSquare = startSquare + offset;
            if (MoveData.InvalidOffsetForKnight(startSquare, targetSquare, offset)) continue;

            // 自分の駒があればスキップ
            int pieceOnTargetSquare = Board.Square[targetSquare];
            if (Piece.IsColor(pieceOnTargetSquare, BoardHelper.FriendlyColor())) {
                continue;
            }

            // 相手の駒はキャプチャ
            if (Piece.IsColor(pieceOnTargetSquare, BoardHelper.OpponentColor())) {
                AddLegalMove(new Move(startSquare, targetSquare, MoveType.Capture, pieceOnTargetSquare, Piece.None), opponentAttack);
            } else {
                AddLegalMove(new Move(startSquare, targetSquare, MoveType.SelfMove, Piece.None, Piece.None), opponentAttack);
            }
        }
    }

    static void GeneratePawnMoves(int startSquare, int piece, OpponentAttack opponentAttack) {
        // 黒なら下方向
        int direction = Piece.IsColor(piece, Piece.White) ? 1 : -1;

        int targetSquare = startSquare + 8 * direction;
        // 盤面外の場合はスキップ 
        if (!BoardHelper.IllegalSquare(targetSquare)) {
            int pieceOnTargetSquare = Board.Square[targetSquare];
            if (pieceOnTargetSquare == Piece.None) {
                // プロモーション
                int edgeRank = Piece.IsColor(piece, Piece.White) ? 7 : 0;
                if (BoardHelper.Rank(targetSquare) == edgeRank) {
                    AddLegalMove(new Move(startSquare, targetSquare, MoveType.Promote, Piece.None, Piece.Queen), opponentAttack);
                    AddLegalMove(new Move(startSquare, targetSquare, MoveType.Promote, Piece.None, Piece.Bishop), opponentAttack);
                    AddLegalMove(new Move(startSquare, targetSquare, MoveType.Promote, Piece.None, Piece.Rook), opponentAttack);
                    AddLegalMove(new Move(startSquare, targetSquare, MoveType.Promote, Piece.None, Piece.Knight), opponentAttack);
                } else {
                    AddLegalMove(new Move(startSquare, targetSquare, MoveType.SelfMove, Piece.None, Piece.None), opponentAttack);
                    // ダブルポーン
                    targetSquare = startSquare + 16 * direction;
                    // 盤面外の場合はスキップ 
                    if (!BoardHelper.IllegalSquare(targetSquare)) {
                        pieceOnTargetSquare = Board.Square[targetSquare];
                        int defaultRank = Piece.IsColor(piece, Piece.White) ? 1 : 6;
                        if (pieceOnTargetSquare == Piece.None & BoardHelper.Rank(startSquare) == defaultRank) {
                            AddLegalMove(new Move(startSquare, targetSquare, MoveType.DoublePawn, Piece.None, Piece.None), opponentAttack);
                        }
                    }
                }
            }
        }
        
        // キャプチャ
        foreach (int captureOffset in MoveData.PawnCaptureOffsets)
        {   
            targetSquare = startSquare + captureOffset;
            if (MoveData.InvalidOffsetForPawnCapture(startSquare, targetSquare, captureOffset, Board.ColorToMove)) continue;

            int pieceOnTargetSquare = Board.Square[targetSquare];
            if (Piece.IsColor(pieceOnTargetSquare, BoardHelper.OpponentColor()))
            {
                int edgeRank = Piece.IsColor(piece, Piece.White) ? 7 : 0;
                if (BoardHelper.Rank(targetSquare) == edgeRank) {
                    AddLegalMove(new Move(startSquare, targetSquare, MoveType.CaptureAndPromote, pieceOnTargetSquare, Piece.Queen), opponentAttack);
                    AddLegalMove(new Move(startSquare, targetSquare, MoveType.CaptureAndPromote, pieceOnTargetSquare, Piece.Bishop), opponentAttack);
                    AddLegalMove(new Move(startSquare, targetSquare, MoveType.CaptureAndPromote, pieceOnTargetSquare, Piece.Rook), opponentAttack);
                    AddLegalMove(new Move(startSquare, targetSquare, MoveType.CaptureAndPromote, pieceOnTargetSquare, Piece.Knight), opponentAttack);
                } else {
                    AddLegalMove(new Move(startSquare, targetSquare, MoveType.Capture, pieceOnTargetSquare, Piece.None), opponentAttack);
                }
            } else if (targetSquare == Board.EnPassantTargetSquare) {
                AddLegalMove(new Move(startSquare, targetSquare, MoveType.Enpassant, Piece.None, Piece.None), opponentAttack);
            }
        }
    }
}

// invalid castling moves
public class MoveGeneratorOld {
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

    public static List<Move> GenerateLegalMoves () {
        List<Move> pseudoLegalMoves = GenerateMoves();
        legalMoves = new List<Move> ();

        foreach (Move moveToVerify in pseudoLegalMoves) {
            Board.MakeMove(moveToVerify);
            List<Move> oppenentResponses = GenerateMoves();

            int myKingSquare = BoardHelper.FindSquareByPiece(Piece.King | BoardHelper.OpponentColor());
            if (!oppenentResponses.Any(response => response.TargetSquare == myKingSquare)) {
                legalMoves.Add(moveToVerify);
            }

            Board.UnmakeMove(moveToVerify);
        }
        return legalMoves;
    }

    static void GenerateSlidingMoves(int startSquare, int piece) { 
        int startDirIndex = Piece.IsType (piece, Piece.Bishop) ? 4 : 0;
        int endDirIndex = Piece.IsType(piece, Piece.Rook) ? 4 : 8;

        for (int directionIndex = startDirIndex; directionIndex < endDirIndex; directionIndex++) {
            for (int n = 0; n < MoveData.NumSquaresToEdge[startSquare][directionIndex]; n++) {
                int targetSquare = startSquare + MoveData.DirectionOffsets[directionIndex] * (n + 1);
                int pieceOnTargetSquare = Board.Square[targetSquare];

                // 自分の駒があればその方向の探索終了
                if (Piece.IsColor(pieceOnTargetSquare, BoardHelper.FriendlyColor())) {
                    break;
                }

                // 相手の駒があった場合はcaptureするためその方向の探索終了
                if (Piece.IsColor(pieceOnTargetSquare, BoardHelper.OpponentColor())) {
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
            int targetSquare = startSquare + MoveData.DirectionOffsets[directionIndex];
            if (MoveData.InvalidOffsetForKing(startSquare, targetSquare, MoveData.DirectionOffsets[directionIndex])) {
                continue;
            }
            
            // 自分の駒があればスキップ
            int pieceOnTargetSquare = Board.Square[targetSquare];
            if (Piece.IsColor(pieceOnTargetSquare, BoardHelper.FriendlyColor())) {
                continue;
            }
            
            // 相手の駒はcapture
            if (Piece.IsColor(pieceOnTargetSquare, BoardHelper.OpponentColor())) {
                moves.Add(new Move(startSquare, targetSquare, MoveType.Capture, pieceOnTargetSquare, Piece.None));
            } else {
                moves.Add(new Move(startSquare, targetSquare, MoveType.SelfMove, Piece.None, Piece.None));
            }
        }

        // キャスリング
        if (Piece.IsColor(Board.ColorToMove, Piece.White)) {
            // Short castle
            if (Board.WhiteKingSideCastleAvailable) {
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
            if (Board.WhiteQueenSideCastleAvailable) {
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
            if (Board.BlackKingSideCastleAvailable) {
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
            if (Board.BlackQueenSideCastleAvailable) {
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

    static void GenerateKnightMoves(int startSquare) {
        foreach (int offset in MoveData.KnightOffsets) {        
            // 盤面外の場合はスキップ   
            int targetSquare = startSquare + offset;
            if (MoveData.InvalidOffsetForKnight(startSquare, targetSquare, offset)) continue;

            // 自分の駒があればスキップ
            int pieceOnTargetSquare = Board.Square[targetSquare];
            if (Piece.IsColor(pieceOnTargetSquare, BoardHelper.FriendlyColor())) {
                continue;
            }

            // 相手の駒はキャプチャ
            if (Piece.IsColor(pieceOnTargetSquare, BoardHelper.OpponentColor())) {
                moves.Add(new Move(startSquare, targetSquare, MoveType.Capture, pieceOnTargetSquare, Piece.None));
            } else {
                moves.Add(new Move(startSquare, targetSquare, MoveType.SelfMove, Piece.None, Piece.None));
            }
        }
    }
    
    static void GeneratePawnMoves(int startSquare, int piece) {
        // 黒なら下方向
        int direction = Piece.IsColor(piece, Piece.White) ? 1 : -1;

        int targetSquare = startSquare + 8 * direction;
        // 盤面外の場合はスキップ 
        if (!BoardHelper.IllegalSquare(targetSquare)) {
            int pieceOnTargetSquare = Board.Square[targetSquare];
            if (pieceOnTargetSquare == Piece.None) {
                // プロモーション
                int edgeRank = Piece.IsColor(piece, Piece.White) ? 7 : 0;
                if (BoardHelper.Rank(targetSquare) == edgeRank) {
                    moves.Add(new Move(startSquare, targetSquare, MoveType.Promote, Piece.None, Piece.Queen));
                    moves.Add(new Move(startSquare, targetSquare, MoveType.Promote, Piece.None, Piece.Bishop));
                    moves.Add(new Move(startSquare, targetSquare, MoveType.Promote, Piece.None, Piece.Rook));
                    moves.Add(new Move(startSquare, targetSquare, MoveType.Promote, Piece.None, Piece.Knight));
                } else {
                    moves.Add(new Move(startSquare, targetSquare, MoveType.SelfMove, Piece.None, Piece.None));
                    // ダブルポーン
                    targetSquare = startSquare + 16 * direction;
                    // 盤面外の場合はスキップ 
                    if (!BoardHelper.IllegalSquare(targetSquare)) {
                        pieceOnTargetSquare = Board.Square[targetSquare];
                        int defaultRank = Piece.IsColor(piece, Piece.White) ? 1 : 6;
                        if (pieceOnTargetSquare == Piece.None & BoardHelper.Rank(startSquare) == defaultRank) {
                            moves.Add(new Move(startSquare, targetSquare, MoveType.DoublePawn, Piece.None, Piece.None));
                        }
                    }
                }
            }
        }
        
        // キャプチャ
        foreach (int captureOffset in MoveData.PawnCaptureOffsets)
        {   
            targetSquare = startSquare + captureOffset;
            if (MoveData.InvalidOffsetForPawnCapture(startSquare, targetSquare, captureOffset, Board.ColorToMove)) continue;

            int pieceOnTargetSquare = Board.Square[targetSquare];
            if (Piece.IsColor(pieceOnTargetSquare, BoardHelper.OpponentColor()))
            {
                int edgeRank = Piece.IsColor(piece, Piece.White) ? 7 : 0;
                if (BoardHelper.Rank(targetSquare) == edgeRank) {
                    moves.Add(new Move(startSquare, targetSquare, MoveType.CaptureAndPromote, pieceOnTargetSquare, Piece.Queen));
                    moves.Add(new Move(startSquare, targetSquare, MoveType.CaptureAndPromote, pieceOnTargetSquare, Piece.Bishop));
                    moves.Add(new Move(startSquare, targetSquare, MoveType.CaptureAndPromote, pieceOnTargetSquare, Piece.Rook));
                    moves.Add(new Move(startSquare, targetSquare, MoveType.CaptureAndPromote, pieceOnTargetSquare, Piece.Knight));
                } else {
                    moves.Add(new Move(startSquare, targetSquare, MoveType.Capture, pieceOnTargetSquare, Piece.None));
                }
            } else if (targetSquare == Board.EnPassantTargetSquare) {
                moves.Add(new Move(startSquare, targetSquare, MoveType.Enpassant, Piece.None, Piece.None));
            }
        }
    }

}


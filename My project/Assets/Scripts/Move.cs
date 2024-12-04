using System;
using System.Collections.Generic;

public class Move {
    public readonly int StartSquare;
    public readonly int TargetSquare;
    public readonly int TargetPiece;
    public readonly int PromotePieceType;

    public readonly int  CacheEnPassantTargetSquare;
    public readonly bool CacheWhiteKingSideCastleAvailable;
    public readonly bool CacheWhiteQueenSideCastleAvailable;
    public readonly bool CacheBlackKingSideCastleAvailable;
    public readonly bool CacheBlackQueenSideCastleAvailable;
    
    public int Type;

    public Move(int startSquare, int targetSquare, int moveType, int targetPiece, int promoteType)
    {
        StartSquare = startSquare;
        TargetSquare = targetSquare;
        Type = moveType;
        PromotePieceType = promoteType;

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
    public static readonly int[] DirectionOffsets = { 8, -8, -1, 1, 7, -7, 9, -9 }; // 隣接マスのインデックス差分
    public static readonly int[][] NumSquaresToEdge = new int[64][]; // ビショップ・ルーク・クイーンの方向別探索数
    public static List<int>[] SquaresToSearchForKnight = new List<int>[64]; // ナイトの探索マス
    public static List<int>[] SquaresToSearchForKing = new List<int>[64]; // キングの探索マス
    public static List<int>[][] SquaresToSearchForPawnCapture = new List<int>[64][]; // ポーンのキャプチャ対象マス
    static MoveData() {
        for (int file = 0; file < 8; file++) {
            for (int rank = 0; rank < 8; rank++) {
                int numNorth = 7 - rank;
                int numSouth = rank;
                int numWest = file;
                int numEast = 7 - file;

                int square = BoardHelper.SquareIndex(rank, file);

                // ビショップ・ルーク・クイーン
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

                // キング
                SquaresToSearchForKing[square] = new List<int>();
                for (int directionIndex = 0; directionIndex < 8; directionIndex++) {
                    // 盤面外の場合はスキップ
                    int targetSquare = square + DirectionOffsets[directionIndex];
                    if (ValidOffsetForKing(square, targetSquare, DirectionOffsets[directionIndex])) {
                        SquaresToSearchForKing[square].Add(targetSquare);
                    }
                }

                // ナイト
                SquaresToSearchForKnight[square] = new List<int> ();
                foreach (int offset in KnightOffsets) {        
                    // 盤面外の場合はスキップ   
                    int targetSquare = square + offset;
                    if (ValidOffsetForKnight(square, targetSquare, offset)) {
                        SquaresToSearchForKnight[square].Add(targetSquare);
                    }
                }

                // ポーンキャプチャ
                SquaresToSearchForPawnCapture[square] = new List<int> [2];
                SquaresToSearchForPawnCapture[square][Board.WhiteIndex] = new List<int> ();
                SquaresToSearchForPawnCapture[square][Board.BlackIndex] = new List<int> ();
                foreach (int captureOffset in PawnCaptureOffsets)
                {   
                    int targetSquare = square + captureOffset;
                    if (ValidOffsetForPawnCapture(square, targetSquare, captureOffset)) {
                        int colorIndex = captureOffset > 0 ? Board.WhiteIndex : Board.BlackIndex;
                        SquaresToSearchForPawnCapture[square][colorIndex].Add(targetSquare);
                    }
                }
            }
        }
    }

    private static readonly HashSet<int> RightDirectionOffsets = new HashSet<int> {9, 1, -7};
    private static readonly HashSet<int> LeftDirectionOffsets = new HashSet<int> {7, -1, -9};

    private static bool ValidOffsetForKing(int startSquare, int targetSquare, int offset) {
        if (BoardHelper.IllegalSquare(targetSquare)) return false;
        switch (BoardHelper.File(startSquare)) {
            case 0:
                if (LeftDirectionOffsets.Contains(offset)) return false;
                break;
            case 7:
                if (RightDirectionOffsets.Contains(offset)) return false;
                break;
            default: 
                return true;
        }
        return true;
    }

    private static readonly int[] KnightOffsets = {-17, -15, -10, -6, 6, 10, 15, 17}; // ナイトの移動インデックス差分
    private static readonly HashSet<int> MostRightKnightOffsets = new HashSet<int> {10, -6};
    private static readonly HashSet<int> RightKnightOffsets = new HashSet<int> {17, 10, -6, -15};
    private static readonly HashSet<int> MostLeftKnightOffsets = new HashSet<int> {-10, 6};
    private static readonly HashSet<int> LeftKnightOffsets = new HashSet<int> {-17, -10, 6, 15};

    private static bool ValidOffsetForKnight(int startSquare, int targetSquare, int offset) {
        if (BoardHelper.IllegalSquare(targetSquare)) return false;
        switch (BoardHelper.File(startSquare)) {
            case 0:
                if (LeftKnightOffsets.Contains(offset)) return false;
                break;
            case 1:
                if (MostLeftKnightOffsets.Contains(offset)) return false;
                break;
            case 6:
                if (MostRightKnightOffsets.Contains(offset)) return false;
                break;
            case 7:
                if (RightKnightOffsets.Contains(offset)) return false;
                break;
            default: 
                return true;
        }
        return true;
    }


    private static readonly int[] PawnCaptureOffsets = new int[] { 7, 9, -7, -9 };
    private static readonly HashSet<int> LeftPawnCaptureOffsets = new HashSet<int> {7, -9};
    private static readonly HashSet<int> RightPawnCaptureOffsets = new HashSet<int> {9, -7};

    private static bool ValidOffsetForPawnCapture(int startSquare, int targetSquare, int offset) {
        if (BoardHelper.IllegalSquare(targetSquare)) return false;
        switch (BoardHelper.File(startSquare)) {
            case 0:
                if (LeftPawnCaptureOffsets.Contains(offset)) return false;
                break;
            case 7:
                if (RightPawnCaptureOffsets.Contains(offset)) return false;
                break;
            default: 
                return true;
        }
        return true;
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

    public static List<Move> GenerateMoves () {
        moves = new List<Move> ();
        OpponentAttack opponentAttack = OpponentData.ResolveOpponentAttack();

        // ポーン
        foreach(int pawnSquare in Board.PieceLists[Piece.Pawn | Board.ColorToMove]) {
            GeneratePawnMoves(pawnSquare, opponentAttack);
        }
        // ルーク
        foreach (int rookSquare in Board.PieceLists[Piece.Rook | Board.ColorToMove]) {
            GenerateSlidingMoves(rookSquare, Piece.Rook, opponentAttack);
        }
        // ビショップ
        foreach (int bishopSquare in Board.PieceLists[Piece.Bishop | Board.ColorToMove]) {
            GenerateSlidingMoves(bishopSquare, Piece.Bishop, opponentAttack);
        }
        // クイーン
        foreach (int queenSquare in Board.PieceLists[Piece.Queen | Board.ColorToMove]) {
            GenerateSlidingMoves(queenSquare, Piece.Queen, opponentAttack);
        }
        // ナイト
        foreach(int knightSquare in Board.PieceLists[Piece.Knight | Board.ColorToMove]) {
            GenerateKnightMoves(knightSquare, opponentAttack);
        }
        // キング
        foreach(int kingSquare in Board.PieceLists[Piece.King | Board.ColorToMove]) {
            GenerateKingMoves(kingSquare, opponentAttack);
        }
        
        return moves;
    }

    public static void AddLegalMove(Move move, OpponentAttack opponentAttack) {
        int startSquare = move.StartSquare;
        int targetSquare = move.TargetSquare;
        int startPiece = Board.Square[startSquare];

        int checkingPiecesCount = opponentAttack.CheckingPiecesSquares.Count;
        // ダブルチェック以上の場合
        if (checkingPiecesCount > 1) {
            // キングを非攻撃対象マスに移動しなければならない
            if (!Piece.IsType(startPiece, Piece.King) || opponentAttack.AttackingSquares.Contains(targetSquare)) {
                return;
            }
        } 
        // 普通のチェックの場合
        else if (checkingPiecesCount == 1) {
            if (
                // キングを非攻撃対象マスに移動するか
                (Piece.IsType(startPiece, Piece.King) & opponentAttack.AttackingSquares.Contains(targetSquare)) || 
                // キングでないピースでチェックを阻止しなければならない
                (!Piece.IsType(startPiece, Piece.King) & !opponentAttack.CheckingPiecesSquares.Contains(targetSquare) & !opponentAttack.CheckingLineSquares.Contains(targetSquare))
            ) {
                return;
            }
        }

        // 以下は全移動共通
        // キングは非攻撃対象マスに移動しなければならない
        if (Piece.IsType(startPiece, Piece.King) & opponentAttack.AttackingSquares.Contains(targetSquare)) {
            return;
        }

        // ピンされていたらそのライン上のみ移動可能
        foreach (HashSet<int> line in opponentAttack.PinningLineSquares) {
            if (line.Contains(startSquare) && !line.Contains(targetSquare)) {
                return;
            }
        }

        // アンパサンによるピン解除の検知
        if (move.Type == MoveType.Enpassant & move.TargetSquare == opponentAttack.EnpassantExceptionTargetSquare) {
            return;
        }

        moves.Add(move);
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
        foreach (int targetSquare in MoveData.SquaresToSearchForKing[startSquare]) {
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
        if (opponentAttack.AttackingSquares.Contains(startSquare)) {
            return;
        }
        else if (Board.IsWhiteToMove) {
            // Short castle
            if (Board.WhiteKingSideCastleAvailable) {
                for (int i = 0; i < 2; i++) {
                    int checkSquare = startSquare + i + 1;
                    // ピースが存在するかキャスリング経路が攻撃されている場合も不可
                    if (Board.Square[checkSquare] != Piece.None || opponentAttack.AttackingSquares.Contains(checkSquare)) {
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
                    if (i < 2 & opponentAttack.AttackingSquares.Contains(checkSquare)) {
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
                    if (Board.Square[checkSquare] != Piece.None || opponentAttack.AttackingSquares.Contains(checkSquare)) {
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
                    if (i < 2 & opponentAttack.AttackingSquares.Contains(checkSquare)) {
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
        foreach (int targetSquare in MoveData.SquaresToSearchForKnight[startSquare]) {       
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

    static void GeneratePawnMoves(int startSquare, OpponentAttack opponentAttack) {
        // 黒なら下方向
        int direction = Board.IsWhiteToMove ? 1 : -1;
        int targetSquare = startSquare + 8 * direction;
        int pieceOnTargetSquare = Board.Square[targetSquare];
        if (pieceOnTargetSquare == Piece.None) {
            // プロモーション
            int edgeRank = Board.IsWhiteToMove ? 7 : 0;
            if (BoardHelper.Rank(targetSquare) == edgeRank) {
                AddLegalMove(new Move(startSquare, targetSquare, MoveType.Promote, Piece.None, Piece.Queen), opponentAttack);
                AddLegalMove(new Move(startSquare, targetSquare, MoveType.Promote, Piece.None, Piece.Bishop), opponentAttack);
                AddLegalMove(new Move(startSquare, targetSquare, MoveType.Promote, Piece.None, Piece.Rook), opponentAttack);
                AddLegalMove(new Move(startSquare, targetSquare, MoveType.Promote, Piece.None, Piece.Knight), opponentAttack);
            } else {
                AddLegalMove(new Move(startSquare, targetSquare, MoveType.SelfMove, Piece.None, Piece.None), opponentAttack);

                // ダブルポーン
                int defaultRank = Board.IsWhiteToMove ? 1 : 6;
                if (BoardHelper.Rank(startSquare) == defaultRank) {
                    targetSquare = startSquare + 16 * direction;
                    pieceOnTargetSquare = Board.Square[targetSquare];
                    if (pieceOnTargetSquare == Piece.None) {
                        AddLegalMove(new Move(startSquare, targetSquare, MoveType.DoublePawn, Piece.None, Piece.None), opponentAttack);
                    }
                }
            }
        }
        
        // キャプチャ
        foreach (int targetSquareToCapture in MoveData.SquaresToSearchForPawnCapture[startSquare][BoardHelper.ColorIndexFromColor(BoardHelper.FriendlyColor())])
        {   
            pieceOnTargetSquare = Board.Square[targetSquareToCapture];
            if (Piece.IsColor(pieceOnTargetSquare, BoardHelper.OpponentColor()))
            {
                int edgeRank = Board.IsWhiteToMove ? 7 : 0;
                if (BoardHelper.Rank(targetSquareToCapture) == edgeRank) {
                    AddLegalMove(new Move(startSquare, targetSquareToCapture, MoveType.CaptureAndPromote, pieceOnTargetSquare, Piece.Queen), opponentAttack);
                    AddLegalMove(new Move(startSquare, targetSquareToCapture, MoveType.CaptureAndPromote, pieceOnTargetSquare, Piece.Bishop), opponentAttack);
                    AddLegalMove(new Move(startSquare, targetSquareToCapture, MoveType.CaptureAndPromote, pieceOnTargetSquare, Piece.Rook), opponentAttack);
                    AddLegalMove(new Move(startSquare, targetSquareToCapture, MoveType.CaptureAndPromote, pieceOnTargetSquare, Piece.Knight), opponentAttack);
                } else {
                    AddLegalMove(new Move(startSquare, targetSquareToCapture, MoveType.Capture, pieceOnTargetSquare, Piece.None), opponentAttack);
                }
            } else if (targetSquareToCapture == Board.EnPassantTargetSquare) {
                AddLegalMove(new Move(startSquare, targetSquareToCapture, MoveType.Enpassant, Piece.None, Piece.None), opponentAttack);
            }
        }
    }
}
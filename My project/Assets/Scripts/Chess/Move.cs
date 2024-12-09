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
    
    public MoveType Type;

    public Move(MoveType moveType, int startSquare, int targetSquare, int targetPiece, int promoteType)
    {   
        Type = moveType;
        StartSquare = startSquare;
        TargetSquare = targetSquare;
        PromotePieceType = promoteType;

        CacheEnPassantTargetSquare = Board.EnPassantTargetSquare;
        CacheWhiteKingSideCastleAvailable = Board.WhiteKingSideCastleAvailable;
        CacheWhiteQueenSideCastleAvailable = Board.WhiteQueenSideCastleAvailable;
        CacheBlackKingSideCastleAvailable = Board.BlackKingSideCastleAvailable;
        CacheBlackQueenSideCastleAvailable = Board.BlackQueenSideCastleAvailable;
        TargetPiece = targetPiece;
    }
}


public enum MoveType {
    Invalid = 0,
    SelfMove = 1,
    Capture = 2,
    Castle = 3,
    Promote = 4,
    CaptureAndPromote = 5,
    DoublePawn = 6,
    Enpassant = 7,
    Check = 8,
    Checkmate = 9
}

public static class MoveTypeUtils {
    public static readonly HashSet<MoveType> PromoteType = new HashSet<MoveType> {
        MoveType.Promote,
        MoveType.CaptureAndPromote
    };

    public static readonly HashSet<MoveType> CaptureType = new HashSet<MoveType> {
        MoveType.Capture,
        MoveType.CaptureAndPromote,
    };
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
                SquaresToSearchForPawnCapture[square][BoardHelper.WhiteIndex] = new List<int> ();
                SquaresToSearchForPawnCapture[square][BoardHelper.BlackIndex] = new List<int> ();
                foreach (int captureOffset in PawnCaptureOffsets)
                {   
                    int targetSquare = square + captureOffset;
                    if (ValidOffsetForPawnCapture(square, targetSquare, captureOffset)) {
                        int colorIndex = captureOffset > 0 ? BoardHelper.WhiteIndex : BoardHelper.BlackIndex;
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
    public static List<Move> moves = new List<Move>();

    public static Move FindMove(int startSquare, int targetSquare) 
    {
        int index = moves.FindIndex(move => move.StartSquare == startSquare && move.TargetSquare == targetSquare);
        if (index == -1) {
            return new Move(MoveType.Invalid, 0, 0, Piece.None, Piece.None);
        }
        return moves[index];
    }

    public static List<Move> GenerateMoves (bool onlyGenerateCaptures = false) {
        moves = new List<Move> ();
        Opponent.ResolveOpponentAttack();
        
        // チェック状況の更新
        Board.PlayerInCheck = Board.OpponentCheckingPiecesCount > 0 ? true : false;

        // ポーン
        foreach(int pawnSquare in Board.PieceLists[Piece.Pawn | Board.ColorToMove]) {
            GeneratePawnMoves(pawnSquare, onlyGenerateCaptures);
        }
        // ルーク
        foreach (int rookSquare in Board.PieceLists[Piece.Rook | Board.ColorToMove]) {
            GenerateSlidingMoves(rookSquare, Piece.Rook, onlyGenerateCaptures);
        }
        // ビショップ
        foreach (int bishopSquare in Board.PieceLists[Piece.Bishop | Board.ColorToMove]) {
            GenerateSlidingMoves(bishopSquare, Piece.Bishop, onlyGenerateCaptures);
        }
        // クイーン
        foreach (int queenSquare in Board.PieceLists[Piece.Queen | Board.ColorToMove]) {
            GenerateSlidingMoves(queenSquare, Piece.Queen, onlyGenerateCaptures);
        }
        // ナイト
        foreach(int knightSquare in Board.PieceLists[Piece.Knight | Board.ColorToMove]) {
            GenerateKnightMoves(knightSquare, onlyGenerateCaptures);
        }
        // キング
        foreach(int kingSquare in Board.PieceLists[Piece.King | Board.ColorToMove]) {
            GenerateKingMoves(kingSquare, onlyGenerateCaptures);
        }
        
        return moves;
    }

    public static void AddLegalMove(Move move) {
        int startSquare = move.StartSquare;
        int targetSquare = move.TargetSquare;
        int startPiece = Board.Square[startSquare];

        // ダブルチェック以上の場合
        if (Board.OpponentCheckingPiecesCount > 1) {
            // キングを非攻撃対象マスに移動しなければならない
            if (!Piece.IsType(startPiece, Piece.King) || Board.OpponentAttackingSquares.Contains(targetSquare)) {
                return;
            }
        } 
        // 普通のチェックの場合
        else if (Board.OpponentCheckingPiecesCount == 1) {
            if (
                // キングを非攻撃対象マスに移動するか
                (Piece.IsType(startPiece, Piece.King) & Board.OpponentAttackingSquares.Contains(targetSquare)) || 
                // キングでないピースでチェックを阻止しなければならない
                (!Piece.IsType(startPiece, Piece.King) & !Board.OpponentCheckRelatedSquares.Contains(targetSquare))
            ) {
                return;
            }
        }

        // 以下は全移動共通
        // キングは非攻撃対象マスに移動しなければならない
        if (Piece.IsType(startPiece, Piece.King) & Board.OpponentAttackingSquares.Contains(targetSquare)) {
            return;
        }

        // ピンされていたらそのライン上のみ移動可能
        foreach (HashSet<int> pinningSquare in Board.OpponentPinningSquaresLists) {
            if (pinningSquare.Contains(startSquare) && !pinningSquare.Contains(targetSquare)) {
                return;
            }
        }

        // アンパサンによるピン解除の検知
        if (move.Type == MoveType.Enpassant & move.TargetSquare == Board.OpponentEnpassantExceptionTargetSquare) {
            return;
        }

        moves.Add(move);
    }

    static void GenerateSlidingMoves(int startSquare, int piece, bool onlyGenerateCaptures = false) { 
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
                    AddLegalMove(new Move(MoveType.Capture, startSquare, targetSquare, pieceOnTargetSquare, Piece.None));
                    break;
                } else if (!onlyGenerateCaptures) {
                    AddLegalMove(new Move(MoveType.SelfMove, startSquare, targetSquare, Piece.None, Piece.None));
                }
            }
        }
    }

    static void GenerateKingMoves(int startSquare, bool onlyGenerateCaptures = false) {
        foreach (int targetSquare in MoveData.SquaresToSearchForKing[startSquare]) {
            // 自分の駒があればスキップ
            int pieceOnTargetSquare = Board.Square[targetSquare];
            if (Piece.IsColor(pieceOnTargetSquare, BoardHelper.FriendlyColor())) {
                continue;
            }
            
            // 相手の駒はcapture
            if (Piece.IsColor(pieceOnTargetSquare, BoardHelper.OpponentColor())) {
                AddLegalMove(new Move(MoveType.Capture, startSquare, targetSquare, pieceOnTargetSquare, Piece.None));
            } else if (!onlyGenerateCaptures) {
                AddLegalMove(new Move(MoveType.SelfMove, startSquare, targetSquare, Piece.None, Piece.None));
            }
        }

        // キャスリング
        // チェックされているときはキャスリング不可
        if (Board.OpponentAttackingSquares.Contains(startSquare) || onlyGenerateCaptures) {
            return;
        }
        else if (Board.IsWhiteToMove) {
            // Short castle
            if (Board.WhiteKingSideCastleAvailable) {
                for (int i = 0; i < 2; i++) {
                    int checkSquare = startSquare + i + 1;
                    // ピースが存在するかキャスリング経路が攻撃されている場合も不可
                    if (Board.Square[checkSquare] != Piece.None || Board.OpponentAttackingSquares.Contains(checkSquare)) {
                        break;
                    }
                    // 確認終了
                    if (i == 1) {
                        AddLegalMove(new Move(MoveType.Castle, startSquare, checkSquare, Piece.None, Piece.None));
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
                    if (i < 2 & Board.OpponentAttackingSquares.Contains(checkSquare)) {
                        break;
                    }
                    // 確認終了
                    if (i == 2) {
                        AddLegalMove(new Move(MoveType.Castle, startSquare, checkSquare + 1, Piece.None, Piece.None));
                    }
                }
            }
        } else {    
            // Short castle
            if (Board.BlackKingSideCastleAvailable) {
                for (int i = 0; i < 2; i++) {
                    int checkSquare = startSquare + i + 1;
                    // ピースが存在するかキャスリング経路が攻撃されている場合も不可
                    if (Board.Square[checkSquare] != Piece.None || Board.OpponentAttackingSquares.Contains(checkSquare)) {
                        break;
                    }
                    // 確認終了
                    if (i == 1) {
                        AddLegalMove(new Move(MoveType.Castle, startSquare, checkSquare, Piece.None, Piece.None));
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
                    if (i < 2 & Board.OpponentAttackingSquares.Contains(checkSquare)) {
                        break;
                    }
                    // 確認終了
                    if (i == 2) {
                        AddLegalMove(new Move(MoveType.Castle, startSquare, checkSquare + 1, Piece.None, Piece.None));
                    }
                }
            }
        }
    }

    static void GenerateKnightMoves(int startSquare, bool onlyGenerateCaptures = false) {
        foreach (int targetSquare in MoveData.SquaresToSearchForKnight[startSquare]) {       
            // 自分の駒があればスキップ
            int pieceOnTargetSquare = Board.Square[targetSquare];
            if (Piece.IsColor(pieceOnTargetSquare, BoardHelper.FriendlyColor())) {
                continue;
            }

            // 相手の駒はキャプチャ
            if (Piece.IsColor(pieceOnTargetSquare, BoardHelper.OpponentColor())) {
                AddLegalMove(new Move(MoveType.Capture, startSquare, targetSquare, pieceOnTargetSquare, Piece.None));
            } else if (!onlyGenerateCaptures) {
                AddLegalMove(new Move(MoveType.SelfMove, startSquare, targetSquare, Piece.None, Piece.None));
            }
        }
    }

    static void GeneratePawnMoves(int startSquare, bool onlyGenerateCaptures = false) {
        // 黒なら下方向
        int direction = Board.IsWhiteToMove ? 1 : -1;
        int targetSquare = startSquare + 8 * direction;
        if (BoardHelper.IllegalSquare(targetSquare)) {
            return;
        }
        int pieceOnTargetSquare = Board.Square[targetSquare];
        if (pieceOnTargetSquare == Piece.None & !onlyGenerateCaptures) {
            // プロモーション
            int edgeRank = Board.IsWhiteToMove ? 7 : 0;
            if (BoardHelper.Rank(targetSquare) == edgeRank) {
                AddLegalMove(new Move(MoveType.Promote, startSquare, targetSquare, Piece.None, Piece.Queen));
                AddLegalMove(new Move(MoveType.Promote, startSquare, targetSquare, Piece.None, Piece.Bishop));
                AddLegalMove(new Move(MoveType.Promote, startSquare, targetSquare, Piece.None, Piece.Rook));
                AddLegalMove(new Move(MoveType.Promote, startSquare, targetSquare, Piece.None, Piece.Knight));
            } else {
                AddLegalMove(new Move(MoveType.SelfMove, startSquare, targetSquare, Piece.None, Piece.None));

                // ダブルポーン
                int defaultRank = Board.IsWhiteToMove ? 1 : 6;
                if (BoardHelper.Rank(startSquare) == defaultRank) {
                    targetSquare = startSquare + 16 * direction;
                    pieceOnTargetSquare = Board.Square[targetSquare];
                    if (pieceOnTargetSquare == Piece.None) {
                        AddLegalMove(new Move(MoveType.DoublePawn, startSquare, targetSquare, Piece.None, Piece.None));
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
                    AddLegalMove(new Move(MoveType.CaptureAndPromote, startSquare, targetSquareToCapture, pieceOnTargetSquare, Piece.Queen));
                    AddLegalMove(new Move(MoveType.CaptureAndPromote, startSquare, targetSquareToCapture, pieceOnTargetSquare, Piece.Bishop));
                    AddLegalMove(new Move(MoveType.CaptureAndPromote, startSquare, targetSquareToCapture, pieceOnTargetSquare, Piece.Rook));
                    AddLegalMove(new Move(MoveType.CaptureAndPromote, startSquare, targetSquareToCapture, pieceOnTargetSquare, Piece.Knight));
                } else {
                    AddLegalMove(new Move(MoveType.Capture, startSquare, targetSquareToCapture, pieceOnTargetSquare, Piece.None));
                }
            } else if (targetSquareToCapture == Board.EnPassantTargetSquare) {
                AddLegalMove(new Move(MoveType.Enpassant, startSquare, targetSquareToCapture, Piece.None, Piece.None));
            }
        }
    }
}
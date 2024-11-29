using System;
using System.Collections.Generic;
using UnityEngine.AI;

public static class Turn {
    public const int White = 8;
    public const int Black = 16;
}

public static class MoveType {
    public const int Invalid = 0;
    public const int SelfMove = 1;
    public const int Capture = 2;
    public const int Castle = 3;
    public const int Promote = 4;
    public const int Check = 5;
    public const int Checkmate = 6;
}


public static class PreComputedMoveData {
    public static readonly int[] DirectionOffsets = { 8, -8, -1, 1, 7, -7, 9, -9 };
    public static readonly int[][] NumSquaresToEdge = new int[64][];

    static PreComputedMoveData() {
        for (int file = 0; file < 8; file++) {
            for (int rank = 0; rank < 8; rank++) {
                int numNorth = 7 - rank;
                int numSouth = rank;
                int numWest = file;
                int numEast = 7 - file;

                int squareIndex = rank * 8 + file;

                // Initialize the array for this square
                NumSquaresToEdge[squareIndex] = new int[] {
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

    public struct Move {
        public readonly int StartSquare;
        public readonly int TargetSquare;
    }

    List<Move> moves;

    public List<Move> GenerateMoves () {
        moves = new List<Move> ();
        for (int startSquare = 0; startSquare < 64; startSquare ++) {
            int piece = Board.Square[startSquare];
        }
    }
}

public static class Rules {
    public static int turn;

    static Rules() {
        turn = Turn.White;
    }

    public static int DistinguishMove(int start, int target) {        
        // 移動するピースのチェック
        int piece = Board.Square[start];
        int pieceType = piece & Piece.Type;
        int pieceColor = piece & (Piece.White | Piece.Black);
        if (pieceColor != turn) {
            return MoveType.Invalid;
        }

        // ボード外の場合は移動不可
        if (target < 0 | target > 63) {
            return MoveType.Invalid;
        }

        // 移動先のピース
        int targetPiece = Board.Square[target];
        int targetColor = targetPiece & (Piece.White | Piece.Black);

        // 自分のピースを攻撃する場合は無効
        if (targetPiece != Piece.None && targetColor == pieceColor) {
            return MoveType.Invalid;
        }


        // 手番の更新
        turn ^= Turn.White ^ Turn.Black;

        if (targetPiece != Piece.None && targetColor != pieceColor) {
            return MoveType.Capture;
        }
        return MoveType.SelfMove;
    }
}
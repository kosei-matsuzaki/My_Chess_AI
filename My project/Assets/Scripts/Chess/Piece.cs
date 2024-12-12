using System.Collections.Generic;
using System.Collections;
using System;

public static class Piece 
{
    public const int None = 0;
    public const int King = 1;
    public const int Pawn = 2;
    public const int Knight = 3;
    public const int Bishop = 4;
    public const int Rook = 5;
    public const int Queen = 6;

    public const int TypeMask = 7;
    public const int White = 8;
    public const int Black = 16;
    public const int ColorMask = 24;

    public static int Type(int piece) 
    {
        return piece & TypeMask;
    } 

    public static int Color(int piece) 
    {
        return piece & ColorMask;
    }
    
    public static bool IsColor(int piece, int color) 
    {
        return (piece & ColorMask) == color;
    }

    public static bool IsType (int piece, int comparePiece) 
    {
        return (piece & TypeMask) == comparePiece;
    }

    public static bool IsWhite(int piece) 
    {
        return (piece & ColorMask) == White;
    }

    public static bool IsSlidingPiece(int piece) 
    {
        return IsType(piece, Bishop) || IsType(piece, Queen) || IsType(piece, Rook);
    }
}

public class PieceList : IEnumerable<int>
{
    private List<int> SquareIndices;
    public PieceList () 
    {
        SquareIndices = new List<int>();
    }

    public void AddPieceAtSquare(int square)
    { 
        SquareIndices.Add(square);
    }

    public void RemovePieceAtSquare(int square)
    {
        SquareIndices.Remove(square);
    }

    public int Get(int index) 
    {
        return SquareIndices[index];
    }

    public IEnumerator<int> GetEnumerator()
    {
        return SquareIndices.GetEnumerator();
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return GetEnumerator();
    }
}

public class PieceMove {
    public static readonly int[] DirectionOffsets = { 8, -8, -1, 1, 7, -7, 9, -9 }; // 隣接マスのインデックス差分
    public static readonly HashSet<int> HorizontalDirectionOffsets = new HashSet<int> {-1, 1}; // 横方向の移動
    public static readonly int[][] NumSquaresToEdge = new int[64][]; // ビショップ・ルーク・クイーンの方向別探索数
    public static readonly int[][] SquaresToSearchForKnight = new int[64][]; // ナイトの探索マス
    public static readonly int[][] SquaresToSearchForKing = new int[64][]; // キングの探索マス
    public static readonly int[][][] SquaresToSearchForPawnCapture = new int[64][][]; // ポーンのキャプチャ対象マス
    static PieceMove()
    {
        for (int file = 0; file < 8; file++)
        {
            for (int rank = 0; rank < 8; rank++)
            {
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
                var kingMoves = new List<int>();
                for (int directionIndex = 0; directionIndex < 8; directionIndex++)
                {
                    int targetSquare = square + DirectionOffsets[directionIndex];
                    if (ValidOffsetForKing(square, targetSquare, DirectionOffsets[directionIndex]))
                    {
                        kingMoves.Add(targetSquare);
                    }
                }
                SquaresToSearchForKing[square] = kingMoves.ToArray();

                // ナイト
                var knightMoves = new List<int>();
                foreach (int offset in KnightOffsets)
                {
                    int targetSquare = square + offset;
                    if (ValidOffsetForKnight(square, targetSquare, offset)) // Use ValidOffsetForKnight here as well. It was a bug.
                    {
                        knightMoves.Add(targetSquare);
                    }
                }
                SquaresToSearchForKnight[square] = knightMoves.ToArray();

                // ポーンキャプチャ
                SquaresToSearchForPawnCapture[square] = new int[2][];
                SquaresToSearchForPawnCapture[square][BoardHelper.WhiteIndex] = new int[0];
                SquaresToSearchForPawnCapture[square][BoardHelper.BlackIndex] = new int[0];

                var whitePawnCaptures = new List<int>();
                var blackPawnCaptures = new List<int>();

                foreach (int captureOffset in PawnCaptureOffsets)
                {
                    int targetSquare = square + captureOffset;
                    if (ValidOffsetForPawnCapture(square, targetSquare, captureOffset))
                    {
                        int colorIndex = captureOffset > 0 ? BoardHelper.WhiteIndex : BoardHelper.BlackIndex;
                        if (colorIndex == BoardHelper.WhiteIndex)
                        {
                            whitePawnCaptures.Add(targetSquare);
                        }
                        else
                        {
                            blackPawnCaptures.Add(targetSquare);
                        }
                    }
                }
                SquaresToSearchForPawnCapture[square][BoardHelper.WhiteIndex] = whitePawnCaptures.ToArray();
                SquaresToSearchForPawnCapture[square][BoardHelper.BlackIndex] = blackPawnCaptures.ToArray();
            }
        }
    }
    
    private static readonly HashSet<int> RightDirectionOffsets = new HashSet<int> {9, 1, -7};
    private static readonly HashSet<int> LeftDirectionOffsets = new HashSet<int> {7, -1, -9};

    private static bool ValidOffsetForKing(int startSquare, int targetSquare, int offset) 
    {
        if (BoardHelper.IllegalSquare(targetSquare)) return false;
        switch (BoardHelper.File(startSquare)) 
        {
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

    private static bool ValidOffsetForKnight(int startSquare, int targetSquare, int offset) 
    {
        if (BoardHelper.IllegalSquare(targetSquare)) return false;
        switch (BoardHelper.File(startSquare)) 
        {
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

    private static bool ValidOffsetForPawnCapture(int startSquare, int targetSquare, int offset) 
    {
        if (BoardHelper.IllegalSquare(targetSquare)) return false;
        switch (BoardHelper.File(startSquare)) 
        {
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


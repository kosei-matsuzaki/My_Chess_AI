using System.Collections.Generic;
using System.Text;
using System;


public class Zobrist
{
    public static readonly ulong[,] squareTable;

    public static readonly Dictionary<int, int> PieceToZobristKey = new Dictionary<int, int>() 
    {
        [Piece.King | Piece.White] = 0, 
        [Piece.Queen | Piece.White] = 1,
        [Piece.Bishop | Piece.White] = 2,
        [Piece.Rook | Piece.White] = 3, 
        [Piece.Knight | Piece.White] = 4, 
        [Piece.Pawn | Piece.White] = 5,
        [Piece.King | Piece.Black] = 6, 
        [Piece.Queen | Piece.Black] = 7,
        [Piece.Bishop | Piece.Black] = 8,
        [Piece.Rook | Piece.Black] = 9, 
        [Piece.Knight | Piece.Black] = 10, 
        [Piece.Pawn | Piece.Black] = 11,
    };

    public static readonly ulong[] enPassantSquareTable;
    public static readonly ulong[] castlingRightsTable;
    public static readonly ulong sideToMove;

    private static readonly Random Random = new Random(29426028);

    static Zobrist()
    {   
        squareTable = new ulong[12, 64];
        enPassantSquareTable = new ulong[64];
        castlingRightsTable = new ulong[16];

        for (int piece = 0; piece < 12; piece++)
        {
            for (int square = 0; square < 64; square++)
            {
                squareTable[piece, square] = GenerateRandomUlong();
            }
        }

        for (int square = 0; square < 64; square++)
        {
            enPassantSquareTable[square] = GenerateRandomUlong();
        }

        for (int index = 0; index < 16; index++) 
        {
            castlingRightsTable[index] = GenerateRandomUlong();
        }

        sideToMove = GenerateRandomUlong();
    }

    public static ulong ComputeHash()
    {
        ulong hash = 0;

        for (int squareIndex = 0; squareIndex < 64; squareIndex++)
        {
            if (Board.Square[squareIndex] != Piece.None)
            {   
                int piece = PieceToZobristKey[Board.Square[squareIndex]];
                hash ^= squareTable[piece, squareIndex];
            }

            if (squareIndex == Board.CurrentGameState.enPassantSquare) 
            {
                hash ^= enPassantSquareTable[squareIndex];
            }
        }

        if (Board.IsWhiteToMove) hash ^= sideToMove;
        hash ^= castlingRightsTable[Board.CurrentGameState.castlingRights];
        
        return hash;
    }

    private static ulong GenerateRandomUlong()
    {
        byte[] buffer = new byte[8];
        Random.NextBytes(buffer);
        return BitConverter.ToUInt64(buffer, 0);
    }
}
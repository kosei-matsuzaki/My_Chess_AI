using System.Collections.Generic;
using System.Collections;

public static class Piece {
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

    public static int Type(int piece) {
        return piece & TypeMask;
    } 

    public static int Color(int piece) {
        return piece & ColorMask;
    }
    
    public static bool IsColor(int piece, int color) {
        return (piece & ColorMask) == color;
    }

    public static bool IsType (int piece, int comparePiece) {
        return (piece & TypeMask) == comparePiece;
    }

    public static bool IsWhite(int piece) {
        return (piece & ColorMask) == White;
    }

    public static bool IsSlidingPiece(int piece) {
        return IsType(piece, Bishop) || IsType(piece, Queen) || IsType(piece, Rook);
    }
}
public class PieceList : IEnumerable<int>
{
    private List<int> SquareIndices;
    public PieceList () {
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

    public int Get(int index) {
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
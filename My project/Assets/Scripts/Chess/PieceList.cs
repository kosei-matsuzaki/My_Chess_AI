using System.Collections;
using System.Collections.Generic;

public class PieceList
{
    public int[] occupiedSquares;
    private int[] indexMap;
    private int numPieces;

    public PieceList (int maxPieceCount = 16) 
    {
        occupiedSquares = new int[maxPieceCount];
        indexMap = new int[64];
        numPieces = 0;
    }

    public int Count
    {
        get
        {
            return numPieces;
        }
    }

    public void AddPieceAtSquare(int square)
    {   
        occupiedSquares[numPieces] = square;
        indexMap[square] = numPieces;
        numPieces ++;
    }

    public void RemovePieceAtSquare(int square)
    {
        int pieceIndex = indexMap[square];
        occupiedSquares[pieceIndex] = occupiedSquares[numPieces - 1];
        indexMap[occupiedSquares[pieceIndex]] = pieceIndex;
        numPieces --;
    }

    public int this[int index] => occupiedSquares[index];
}
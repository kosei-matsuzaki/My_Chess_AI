using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ChessBoardGenerator : MonoBehaviour
{
    public Color lightCol = Color.white; // Light square color
    public Color darkCol = Color.black; // Dark square color
    public GameObject squarePrefab; // Prefab for each square
    public GameObject piecePrefab; // Prefab for the chess pieces

    public Sprite whitePawn, whiteKnight, whiteBishop, whiteRook, whiteQueen, whiteKing;
    public Sprite blackPawn, blackKnight, blackBishop, blackRook, blackQueen, blackKing;

    void Start()
    {
        CreateGraphicalBoard();
        RenderPieces();
    }

    void CreateGraphicalBoard()
    {
        for (int file = 0; file < 8; file++)
        {
            for (int rank = 0; rank < 8; rank++)
            {
                bool isLightSquare = (file + rank) % 2 != 0;

                var squareColor = (isLightSquare) ? lightCol : darkCol;
                var position = new Vector2(-3.5f + file, -3.5f + rank);

                DrawSquare(squareColor, position);
            }
        }
    }

    void DrawSquare(Color color, Vector2 position)
    {
        GameObject square = Instantiate(squarePrefab, position, Quaternion.identity);
        square.transform.parent = transform; // Parent it to the ChessBoardGenerator for better hierarchy organization

        var spriteRenderer = square.GetComponent<SpriteRenderer>();
        if (spriteRenderer != null)
        {
            spriteRenderer.color = color;
        }
    }

    void RenderPieces()
    {
        for (int i = 0; i < Board.Square.Length; i++)
        {
            int piece = Board.Square[i];
            if (piece == Piece.None) continue;

            int file = i % 8;
            int rank = i / 8;

            var position = new Vector2(-3.5f + file, -3.5f + rank);
            GameObject pieceObject = Instantiate(piecePrefab, position, Quaternion.identity);
            pieceObject.transform.parent = transform;

            float scaleFactor = 0.24f; // Adjust this value for desired piece size
            pieceObject.transform.localScale = new Vector3(scaleFactor, scaleFactor, scaleFactor);  

            var spriteRenderer = pieceObject.GetComponent<SpriteRenderer>();
            if (spriteRenderer != null)
            {
                spriteRenderer.sprite = GetPieceSprite(piece);
            }
        }
    }

    Sprite GetPieceSprite(int piece)
    {
        switch (piece)
        {
            case Piece.White | Piece.Pawn: return whitePawn;
            case Piece.White | Piece.Knight: return whiteKnight;
            case Piece.White | Piece.Bishop: return whiteBishop;
            case Piece.White | Piece.Rook: return whiteRook;
            case Piece.White | Piece.Queen: return whiteQueen;
            case Piece.White | Piece.King: return whiteKing;

            case Piece.Black | Piece.Pawn: return blackPawn;
            case Piece.Black | Piece.Knight: return blackKnight;
            case Piece.Black | Piece.Bishop: return blackBishop;
            case Piece.Black | Piece.Rook: return blackRook;
            case Piece.Black | Piece.Queen: return blackQueen;
            case Piece.Black | Piece.King: return blackKing;

            default: return null;
        }
    }
}
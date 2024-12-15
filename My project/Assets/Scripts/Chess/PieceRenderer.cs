using UnityEngine;
using System.Collections.Generic;

public class PieceRenderer : MonoBehaviour
{
    public Sprite whitePawn, whiteKnight, whiteBishop, whiteRook, whiteQueen, whiteKing; // White pieces
    public Sprite blackPawn, blackKnight, blackBishop, blackRook, blackQueen, blackKing; // Black pieces

    private List<GameObject> pieces = new List<GameObject>(); // List to manage pieces


    private GameObject selectedPiece = null;
    private Vector3 originalPosition;
    private bool pieceSelected = false;

    void Start()
    {
        Board.RenderPieceCallback += RenderPieces;
    }

    private void OnDestroy()
    {
        Board.RenderPieceCallback -= RenderPieces;
    }

    void Update()
    {
        if (Input.GetMouseButtonDown(0))
        {
            Vector3 mouseWorldPos = Mouse.GetMouseWorldPosition();
            Vector2 mousePosition2D = new Vector2(mouseWorldPos.x, mouseWorldPos.y);

            RaycastHit2D hit = Physics2D.Raycast(mousePosition2D, Vector2.zero);
            if (hit.collider != null)
            {
                selectedPiece = hit.collider.gameObject;
                originalPosition = selectedPiece.transform.position;
                pieceSelected = true;

                int square = Mouse.PositionToSquare(originalPosition);
                Board.RenderBoard(Board.TargetSquare, Board.PreviousStartSquare, square);
            }
        }

        if (pieceSelected && Input.GetMouseButton(0))
        {
            selectedPiece.transform.position = Mouse.GetMouseWorldPosition();
        }

        if (pieceSelected && Input.GetMouseButtonUp(0))
        {
            Vector3 targetPosition = Mouse.GetNearestSquarePosition(selectedPiece.transform.position, originalPosition.z);
            int startSquare = Mouse.PositionToSquare(originalPosition);
            int targetSquare = Mouse.PositionToSquare(targetPosition);

            Move move = MoveGenerator.FindMove(startSquare, targetSquare);

            if (move.IsNull)
            {
                selectedPiece.transform.position = originalPosition;
                if (pieceSelected)
                {
                    pieceSelected = false;
                    Board.RenderBoard(Board.TargetSquare, Board.PreviousStartSquare, -1);
                }
                else
                {
                    pieceSelected = true;
                }
            }
            else
            {
                pieceSelected = false;
                Board.RenderBoard(targetSquare, Board.StartSquare, -1);
                Board.MakeMove(move, inSearch: false);
                SoundHelper.PlaySound(move.MoveFlag);
            }

            selectedPiece = null;
        }
    }

    void RenderPieces()
    {
        if (pieces.Count != 0)
        {
            foreach (GameObject piece in pieces)
            {
                Destroy(piece);
            }
            pieces.Clear();
        }

        for (int i = 0; i < Board.Square.Length; i++)
        {
            int piece = Board.Square[i];
            if (piece == Piece.None) continue;

            int file = i % 8;
            int rank = i / 8;

            var position = new Vector2(-3.5f + file + UIManager.squareTransform, -3.5f + rank);
            DrawPiece(piece, position);
        }
    }

    void DrawPiece(int piece, Vector2 position)
    {
        GameObject pieceObject = new GameObject("Piece:" + piece);
        pieceObject.transform.position = new Vector3(position.x, position.y, -1f);
        pieceObject.transform.parent = transform;
        pieceObject.layer = LayerMask.NameToLayer("Piece");
        float scaleFactor = 0.24f;
        pieceObject.transform.localScale = new Vector3(scaleFactor, scaleFactor, scaleFactor);

        SpriteRenderer spriteRenderer = pieceObject.AddComponent<SpriteRenderer>();
        spriteRenderer.sprite = GetPieceSprite(piece);

        pieceObject.AddComponent<BoxCollider2D>();

        pieces.Add(pieceObject);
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

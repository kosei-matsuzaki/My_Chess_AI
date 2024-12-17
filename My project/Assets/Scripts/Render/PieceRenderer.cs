using UnityEngine;
using System.Collections.Generic;

public class PieceRenderer : MonoBehaviour
{
    public Sprite whitePawn, whiteKnight, whiteBishop, whiteRook, whiteQueen, whiteKing;
    public Sprite blackPawn, blackKnight, blackBishop, blackRook, blackQueen, blackKing;

    private List<GameObject> pieces;


    private GameObject selectedPiece;
    private Vector3 originalPosition;
    private bool isPieceSelected;

    void Start()
    {
        Board.RenderPieceCallback += RenderPieces;
        
        pieces = new List<GameObject>();
        selectedPiece = null;
        isPieceSelected = false;
    }

    private void OnDestroy()
    {
        Board.RenderPieceCallback -= RenderPieces;
    }

    void Update()
    {
        // 左クリック時にマウスに最も近いピースをホールドする
        if (Input.GetMouseButtonDown(0))
        {
            Vector3 mousePos = UIHelper.GetMousePosition();
            Vector2 mousePos2D = new Vector2(mousePos.x, mousePos.y);

            RaycastHit2D hit = Physics2D.Raycast(mousePos2D, Vector2.zero);
            if (hit.collider != null)
            {
                selectedPiece = hit.collider.gameObject;
                originalPosition = selectedPiece.transform.position;
                isPieceSelected = true;

                int square = UIHelper.PositionToSquare(originalPosition);

                Board.SelectedSquare = square;
                Board.Rerender(onlyBoard: true);
            }
        }
        // ドラッグ中はマウスの位置にピースを描画
        if (isPieceSelected && Input.GetMouseButton(0))
        {
            selectedPiece.transform.position = UIHelper.GetMousePosition();
        }
        // 有効な手なら実行
        if (isPieceSelected && Input.GetMouseButtonUp(0))
        {
            Vector3 targetPosition = UIHelper.GetNearestSquarePosition(selectedPiece.transform.position);
            int startSquare = UIHelper.PositionToSquare(originalPosition);
            int targetSquare = UIHelper.PositionToSquare(targetPosition);

            Move move = MoveGenerator.FindMove(startSquare, targetSquare);

            if (move.IsNull)
            {
                selectedPiece.transform.position = originalPosition;
                Board.SelectedSquare = -1;
                Board.Rerender(onlyBoard: true);
            }
            else
            {
                Board.MakeMove(move, inSearch: false);
            }

            isPieceSelected = false;
            selectedPiece = null;
        }
    }

    void RenderPieces()
    {
        foreach (GameObject piece in pieces)
        {
            Destroy(piece);
        }
        pieces.Clear();

        for (int i = 0; i < Board.Square.Length; i++)
        {
            int piece = Board.Square[i];
            if (piece == Piece.None) continue;

            int file = BoardHelper.File(i);
            int rank = BoardHelper.Rank(i);

            var position = new Vector2(-UIHelper.BoardSize + file + UIHelper.SquareTransformX, -UIHelper.BoardSize + rank);
            DrawPiece(piece, position);
        }
    }

    void DrawPiece(int piece, Vector2 position)
    {
        GameObject pieceObject = new GameObject("Piece:" + piece);
        pieceObject.layer = LayerMask.NameToLayer("Piece");

        pieceObject.transform.position = new Vector3(position.x, position.y, UIHelper.PieceZLayer);
        pieceObject.transform.parent = transform;
        pieceObject.transform.localScale = UIHelper.PieceScalingSize;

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

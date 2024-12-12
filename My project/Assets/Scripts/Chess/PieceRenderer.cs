using UnityEngine;
using System.Collections.Generic;

public class PieceRenderer: MonoBehaviour 
{
    public Sprite whitePawn, whiteKnight, whiteBishop, whiteRook, whiteQueen, whiteKing; // 白いピースの画像
    public Sprite blackPawn, blackKnight, blackBishop, blackRook, blackQueen, blackKing; // 黒いピースの画像

    private List<GameObject> pieces = new List<GameObject>(); // ピースの管理配列

    void Start()
    {   
        Board.RenderPieceCallback += RenderPieces;
    }

    private void OnDestroy()
    {
        Board.RenderPieceCallback -= RenderPieces;
    }

    // 駒の描画関数
    void RenderPieces()
    {      
        // 既存のピースを全削除
        if (pieces.Count != 0) 
        {
            foreach (GameObject piece in pieces)
            {
                Destroy(piece);
            }

            pieces.Clear();
        }

        // ピースオブジェクト新規作成
        for (int i = 0; i < Board.Square.Length; i++)
        {
            int piece = Board.Square[i];
            if (piece == Piece.None) continue;

            int file = i % 8;
            int rank = i / 8;

            var position = new Vector2(-3.5f + file + UIManager.boardTransform, -3.5f + rank); // マスの中央座標
            DrawPiece(piece, position);
        }
    }

    void DrawPiece(int piece, Vector2 position) 
    {
        GameObject pieceObject = new GameObject("Piece:" + piece);

        // ピースの位置設定
        pieceObject.transform.position = new Vector3(position.x, position.y, -1f);
        pieceObject.transform.parent = transform;
        pieceObject.layer = LayerMask.NameToLayer("Piece");

        // ピースのサイズ調整(縮小)
        float scaleFactor = 0.24f;
        pieceObject.transform.localScale = new Vector3(scaleFactor, scaleFactor, scaleFactor);

        // ピースの読み込み
        SpriteRenderer spriteRenderer = pieceObject.AddComponent<SpriteRenderer>();
        spriteRenderer.sprite = GetPieceSprite(piece);

        // ピースのホールド判定の追加
        pieceObject.AddComponent<BoxCollider2D>();

        // マウス処理
        pieceObject.AddComponent<PieceHandler>();

        pieces.Add(pieceObject);
    }

    // ピースの画像読み込み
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
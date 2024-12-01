using UnityEngine;
using System.Collections.Generic;
public class PromotionPopup : MonoBehaviour
{
    public Sprite whiteKnight, whiteBishop, whiteRook, whiteQueen; // 白いピースの画像
    public Sprite blackKnight, blackBishop, blackRook, blackQueen; // 黒いピースの画像
    private System.Action<int> onPieceSelected;

    private readonly int[] pieces = {Piece.Bishop, Piece.Knight, Piece.Queen, Piece.Rook};
    private readonly int[] colors = {Piece.White, Piece.Black};

    public List<GameObject> whitePromotionPieces = new List<GameObject>(); // ピースの管理配列

    public List<GameObject> blackPromotionPieces = new List<GameObject>(); // ピースの管理配列

    void Start()
    {      
        foreach(int piece in pieces) {
            foreach (int color in colors) {
                GameObject pieceObject = new GameObject("Piece:" + piece + color);
                pieceObject.layer = LayerMask.NameToLayer("Promotion");

                // ピースのサイズ調整(縮小)
                float scaleFactor = 0.24f;
                pieceObject.transform.localScale = new Vector3(scaleFactor, scaleFactor, scaleFactor);

                SpriteRenderer spriteRenderer = pieceObject.AddComponent<SpriteRenderer>();

                int promotionPiece = piece | color;
                spriteRenderer.sprite = GetPieceSprite(promotionPiece);

                AddClickListener(pieceObject, () => SelectPiece(promotionPiece));
                pieceObject.SetActive(false);
                
                if (Piece.IsColor(promotionPiece, Piece.White)) {
                    whitePromotionPieces.Add(pieceObject);
                } else {
                    blackPromotionPieces.Add(pieceObject);
                }
            }
        }
    }

    public void Show(System.Action<int> onPieceSelectedCallback)
    {   
        if (Piece.IsColor(Board.ColorToMove, Piece.White)) {
            foreach (GameObject gameObject in whitePromotionPieces) {
                gameObject.SetActive(true);
            }
        } else {
            foreach (GameObject gameObject in blackPromotionPieces) {
                gameObject.SetActive(true);
            }
        }
        onPieceSelected = onPieceSelectedCallback;
    }

    private void SelectPiece(int piece)
    {
        onPieceSelected?.Invoke(piece);
        if (Piece.IsColor(Board.ColorToMove, Piece.White)) {
            foreach (GameObject gameObject in whitePromotionPieces) {
                gameObject.SetActive(false);
            }
        } else {
            foreach (GameObject gameObject in blackPromotionPieces) {
                gameObject.SetActive(false);
            }
        }
    }

    private void AddClickListener(GameObject button, System.Action onClick)
    {
        button.AddComponent<BoxCollider2D>();
        var clickHandler = button.AddComponent<ClickHandler>();
        clickHandler.OnClick = onClick;
    }

    Sprite GetPieceSprite(int piece) 
    {
        // ピースの画像読み込み
        switch (piece)
        {
            case Piece.White | Piece.Knight: return whiteKnight;
            case Piece.White | Piece.Bishop: return whiteBishop;
            case Piece.White | Piece.Rook: return whiteRook;
            case Piece.White | Piece.Queen: return whiteQueen;

            case Piece.Black | Piece.Knight: return blackKnight;
            case Piece.Black | Piece.Bishop: return blackBishop;
            case Piece.Black | Piece.Rook: return blackRook;
            case Piece.Black | Piece.Queen: return blackQueen;

            default: return null;
        }
    }
}

public class ClickHandler : MonoBehaviour
{
    public System.Action OnClick;

    void OnMouseDown()
    {
        OnClick?.Invoke();
    }
}

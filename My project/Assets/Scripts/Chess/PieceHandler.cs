using UnityEngine;

public class PieceHandler : MonoBehaviour
{
    private Vector3 originalPosition; // 選択ピースの元の座標
    private bool selected;

    private void Start()
    {   
        originalPosition = transform.position;
        selected = false;
    }

    private void OnMouseDown()
    {   
        int square = Mouse.PositionToSquare(originalPosition);
        
        // カーソルの位置にピースを合わせる
        transform.position = Mouse.GetMouseWorldPosition();

        // 選択マスの更新
        Board.RenderBoard(Board.TargetSquare, Board.PreviousStartSquare, square);
    }

    private void OnMouseDrag()
    {
        transform.position = Mouse.GetMouseWorldPosition();
    }

    private void OnMouseUp()
    {
        Vector3 targetPosition = Mouse.GetNearestSquarePosition(transform.position, originalPosition.z);
        int startSquare = Mouse.PositionToSquare(originalPosition);
        int targetSquare = Mouse.PositionToSquare(targetPosition);

        Move move = MoveGenerator.FindMove(startSquare, targetSquare);
        
        // 移動先が有効かの判定
        if (MoveHelper.IsNull(move))
        {
            // 無効な手の場合、ピースを元に戻す
            transform.position = originalPosition;

            // 選択状況の更新
            if (selected) 
            {
                selected = false;
                Board.RenderBoard(Board.TargetSquare, Board.PreviousStartSquare, -1);
            } 
            else 
            {
                selected = true;
            }
        } 
        else 
        {
            // マスの更新
            selected = false;

            Board.RenderBoard(targetSquare, Board.StartSquare, -1);

            // 位置の更新
            Board.MakeMoveAndRenderPieces(move);

            // 音の再生
            SoundHelper.PlaySound(move.MoveFlag);
        }

        return;
    }
}

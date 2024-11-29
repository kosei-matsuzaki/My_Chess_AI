using System;
using System.IO;
using UnityEngine;

public class Dragger : MonoBehaviour
{
    private Vector3 originalPosition; // 選択ピースの元の座標

    private void Start()
    {   
        originalPosition = transform.position;
    }

    private void OnMouseDown()
    {   
        // カーソルの位置にピースを合わせる
        transform.position = GetMouseWorldPosition();

        //選択したマスの色の更新
        int pieceIndex = PositionToPieceIndex(originalPosition);
        Board.UpdateBoard(pieceIndex, Piece.Start, true);
    }

    private void OnMouseDrag()
    {
        transform.position = GetMouseWorldPosition();
    }

    private void OnMouseUp()
    {
        Vector3 targetPosition = GetNearestSquarePosition(transform.position);
        int startPieceIndex = PositionToPieceIndex(originalPosition);
        int targetPieceIndex = PositionToPieceIndex(targetPosition);

        int moveType = Rules.DistinguishMove(startPieceIndex, targetPieceIndex);
        
        // 音の再生
        Sound.PlaySound(moveType);
        
        // 移動先が有効かの判定
        if (moveType == MoveType.Invalid)
        {
            //無効な手の場合、ピースを元に戻す
            transform.position = originalPosition;
            Board.ResetBoard();
        } else {
            // マスの色の更新
            Board.UpdateBoard(targetPieceIndex, Piece.Target, false);

            // 位置の更新
            Board.UpdatePieces(PositionToPieceIndex(originalPosition), PositionToPieceIndex(targetPosition));
            originalPosition = targetPosition;
        }

        return;
    }

    private Vector3 GetMouseWorldPosition()
    {
        // カーソル座標の取得
        Vector3 mousePos = Input.mousePosition;
        mousePos.z =  Camera.main.WorldToScreenPoint(originalPosition).z - 1f;
        return Camera.main.ScreenToWorldPoint(mousePos);
    }

    private Vector3 GetNearestSquarePosition(Vector3 worldPosition)
    {
        // マウスに最も近いマスの中心座標を取得
        float file = Mathf.Floor(worldPosition.x) + 0.5f;
        float rank = Mathf.Floor(worldPosition.y) + 0.5f;

        return new Vector3(file, rank, originalPosition.z);
    }

    private int PositionToPieceIndex(Vector3 position) 
    {
        // 中心座標からマスのインデックスを取得
        float file = position.x + 3.5f;
        float rank = position.y + 3.5f;

        // ボード外の検知
        if (file > 7 | file < 0 | rank > 7 | rank < 0) {
            return -1;
        }
        return Mathf.RoundToInt(rank * 8 + file);
    }
}

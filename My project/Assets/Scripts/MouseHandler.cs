using System;
using System.IO;
using UnityEngine;

public class MouseHandler : MonoBehaviour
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
        int square = PositionToSquare(originalPosition);
        if (Piece.IsColor(Board.Square[square], Board.ColorToMove)) {
            // カーソルの位置にピースを合わせる
            transform.position = GetMouseWorldPosition();

            // 選択マスの更新
            Board.UpdateBoard(Board.TargetSquare, Board.PreviousStartSquare, square);
        }
    }

    private void OnMouseDrag()
    {
        int index = PositionToSquare(originalPosition);
        if (Piece.IsColor(Board.Square[index], Board.ColorToMove)) {
            transform.position = GetMouseWorldPosition();
        }
    }

    private void OnMouseUp()
    {
        Vector3 targetPosition = GetNearestSquarePosition(transform.position);
        int startSquare = PositionToSquare(originalPosition);
        int targetSquare = PositionToSquare(targetPosition);

        Move move = MoveGenerator.FindMove(startSquare, targetSquare);
        
        // 移動先が有効かの判定
        if (move.Type == MoveType.Invalid)
        {
            // 無効な手の場合、ピースを元に戻す
            transform.position = originalPosition;

            // 選択状況の更新
            if (selected) {
                selected = false;
                Board.UpdateBoard(Board.TargetSquare, Board.PreviousStartSquare, -1);
            } else {
                selected = true;
            }
        } else {
            // マスの更新
            selected = false;
            Board.UpdateBoard(targetSquare, Board.StartSquare, -1);

            // 位置の更新
            Board.UpdatePieces(move);

            // 音の再生
            Sound.PlaySound(move.Type);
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

    private int PositionToSquare(Vector3 position) 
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

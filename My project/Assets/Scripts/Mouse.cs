using UnityEngine;

public class Mouse
{
    public static Vector3 GetMouseWorldPosition()
    {
        // カーソル座標の取得
        Vector3 mousePos = Input.mousePosition;

        Vector3 dummy = new Vector3();
        dummy.z = -1;
        mousePos.z =  Camera.main.WorldToScreenPoint(dummy).z - 1f;
        return Camera.main.ScreenToWorldPoint(mousePos);
    }

    public static Vector3 GetNearestSquarePosition(Vector3 worldPosition, float z)
    {
        // マウスに最も近いマスの中心座標を取得
        float file = Mathf.Floor(worldPosition.x) + 0.5f;
        float rank = Mathf.Floor(worldPosition.y) + 0.5f;

        return new Vector3(file, rank, z);
    }

    public static int PositionToSquare(Vector3 position) 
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

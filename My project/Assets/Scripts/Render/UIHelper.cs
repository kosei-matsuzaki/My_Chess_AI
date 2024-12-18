using UnityEngine;

public class UIHelper
{
    public const float BoardSize = 3.5f;

    public const float BoardZLayer = 0f;
    public const float PieceZLayer = -1f;
    public const float ArrowZLayer = -2f;
    public const float ActionZLayer = -3f;

    public const int SquareTransformX = -2;

    public const int PlayerBlackY = 370;
    public const int EvalBlackY = 300;
    public const int PlayerWhiteY = -300;
    public const int EvalWhiteY = -370;
    
    public static Vector2 RankLabelOffset = new Vector2(-0.35f, 0.35f);
    public static Vector2 FileLabelOffset = new Vector2(0.35f, -0.35f);

    public static Vector3 PieceScalingSize = new Vector3(0.24f, 0.24f, 0.24f);
    public static Vector3 LabelScalingSize = new Vector3(0.025f, 0.025f, 0.025f);


    // カーソル座標の取得
    public static Vector3 GetMousePosition()
    {
        Vector3 mousePos = Input.mousePosition;
        mousePos.z =  Camera.main.WorldToScreenPoint(Vector3.zero).z + ActionZLayer;
        return Camera.main.ScreenToWorldPoint(mousePos);
    }

    // マウスに最も近いマスの中心座標を取得
    public static Vector3 GetNearestSquarePosition(Vector3 worldPosition, float zLayer = 0f)
    {
        float file = Mathf.Floor(worldPosition.x) + 0.5f;
        float rank = Mathf.Floor(worldPosition.y) + 0.5f;

        return new Vector3(file, rank, zLayer);
    }

    // 中心座標からマスのインデックスを取得
    public static int PositionToSquare(Vector3 position) 
    {
        float file = position.x - SquareTransformX + BoardSize;
        float rank = position.y + BoardSize;

        int squareIndex = BoardHelper.SquareIndex(rank, file);
        
        // ボード外の検知
        if (BoardHelper.IllegalSquare(squareIndex)) 
        {
            return -1;
        }

        return squareIndex;
    }

}
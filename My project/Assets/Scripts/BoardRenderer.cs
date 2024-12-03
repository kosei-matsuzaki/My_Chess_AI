using UnityEngine;
using System.Collections.Generic;
using System.Linq;

public class BoardRenderer: MonoBehaviour {
    public Color lightCol;
    public Color darkCol;
    public Color movableLightCol;
    public Color movableDarkCol;
    public Color historyLightCol;
    public Color historyDarkCol;
    public Color highlightLightCol;
    public Color highlightDarkCol;
    public Color arrowCol;
    public GameObject squarePrefab; // マスの画像

    private List<GameObject> board = new List<GameObject>(); // マスの管理配列
    
    void Start() {
        Board.BoardUpdateCallback += RenderBoard;
    }

    void OnDestroy() {
        Board.BoardUpdateCallback -= RenderBoard;
    }
    
    void RenderBoard()
    {   
         if (board.Count != 0) {
            foreach (GameObject square in board)
            {
                Destroy(square);
            }
            board.Clear();
        }
        // ボードの描画
        for (int file = 0; file < 8; file++)
        {
            for (int rank = 0; rank < 8; rank++)
            {   
                int square = BoardHelper.SquareIndex(rank, file);
                var squareColor = SquareColor(square);
                var position = new Vector2(-3.5f + file, -3.5f + rank); // マスの中央座標

                DrawSquare(squareColor, position);
            }
        }
    }

    Color SquareColor(int square) {
        // マスの色の決定
        bool isStartSquare = square == Board.StartSquare || square == Board.PreviousStartSquare;
        bool isTargetSquare = square == Board.TargetSquare;
        Move move = MoveGenerator.FindMove(Board.StartSquare, square);

        if (highlightSquares.Any(s => s == square)) { // ハイライトのマス
            if (BoardHelper.IsLightSquare(square)) {
                return highlightLightCol;
            } else {
                return highlightDarkCol;
            }
        } else if (move.Type != MoveType.Invalid) { // 移動候補地
            if (BoardHelper.IsLightSquare(square)) {
                return movableLightCol;
            } else {
                return movableDarkCol;
            }
        } else if (isStartSquare || isTargetSquare) { // 選択ピース
            if (BoardHelper.IsLightSquare(square)) {
                return historyLightCol;
            } else {
                return historyDarkCol;
            }
        } else {
            if (BoardHelper.IsLightSquare(square)) {
                return lightCol;
            } else {
                return darkCol;
            }
        }
    }

    void DrawSquare(Color color, Vector2 position)
    {
        // マス一つの描画
        GameObject square = Instantiate(squarePrefab, position, Quaternion.identity);
        square.transform.parent = transform;
        square.layer = LayerMask.NameToLayer("Board");

        var spriteRenderer = square.GetComponent<SpriteRenderer>();
        if (spriteRenderer != null)
        {
            spriteRenderer.color = color;
        }

        // マウス処理
        square.AddComponent<BoxCollider2D>();

        board.Add(square);
    }

    private Vector3 startMousePosition;
    private List<GameObject> arrows = new List<GameObject> ();
    private List<GameObject> arrowHeads = new List<GameObject> ();
    private List<int> highlightSquares = new List<int> ();

    private void Update() {
        if (Input.GetMouseButtonDown(0)) {
            foreach (GameObject arrow in arrows)
            {
                Destroy(arrow);
            }
            foreach (GameObject arrowHead in arrowHeads)
            {
                Destroy(arrowHead);
            }
            arrows.Clear();
            arrowHeads.Clear();
            highlightSquares.Clear();

            RenderBoard();
        }
        // 右クリック
        if (Input.GetMouseButtonDown(1))
        {
            startMousePosition = Mouse.GetNearestSquarePosition(Mouse.GetMouseWorldPosition(), -2f);
        }
        if (Input.GetMouseButtonUp(1))
        {   
            Vector3 endMousePosition = Mouse.GetNearestSquarePosition(Mouse.GetMouseWorldPosition(), -2f);
            int startSquare = Mouse.PositionToSquare(startMousePosition);
            int endSquare = Mouse.PositionToSquare(endMousePosition);
            if (BoardHelper.IllegalSquare(endSquare)) {
                // 盤面外の場合は矢印を作らない
            } else if (startSquare == endSquare) {
                // マスのクリックの場合はマスの色の変更
                int index;
                if ((index = highlightSquares.FindIndex(s => s == startSquare)) != -1) {
                    highlightSquares.RemoveAt(index);
                } else {
                    highlightSquares.Add(startSquare);
                }
                RenderBoard();
            } else {
                // 矢印の生成
                CreateArrow(startMousePosition, endMousePosition);
            }
        }
    }

    public void CreateArrow(Vector3 startMousePosition, Vector3 endMousePosition)
    {
        // 矢印の線部分を作成
        GameObject arrowObject = new GameObject("Arrow");
        arrows.Add(arrowObject);
        LineRenderer lineRenderer = arrowObject.AddComponent<LineRenderer>();
        lineRenderer.startWidth = 0.2f;
        lineRenderer.endWidth = 0.2f;
        lineRenderer.positionCount = 2;
        lineRenderer.material = new Material(Shader.Find("Sprites/Default"));
        lineRenderer.startColor = arrowCol;
        lineRenderer.endColor = arrowCol;

        // 矢印線の終点を調整して三角形と重ならないようにする
        float arrowHeadOffset = 0.35f; // 矢印先端のサイズ分オフセット
        Vector3 direction = (endMousePosition - startMousePosition).normalized; // 方向を計算
        Vector3 adjustedEndPosition = endMousePosition - direction * arrowHeadOffset; // 少し短くする

        lineRenderer.SetPosition(0, startMousePosition);
        lineRenderer.SetPosition(1, adjustedEndPosition);


        // 矢印の先端部分を作成
        GameObject arrowHead = new GameObject("ArrowHead");
        arrowHeads.Add(arrowHead);
        arrowHead.transform.parent = arrowObject.transform;
        MeshFilter meshFilter = arrowHead.AddComponent<MeshFilter>();
        MeshRenderer meshRenderer = arrowHead.AddComponent<MeshRenderer>();
        meshRenderer.material = new Material(Shader.Find("Sprites/Default")) { color = arrowCol };

        Mesh mesh = new Mesh();

        // 矢印先端の三角形を設定
        float arrowHeadSize = 0.06f; // 矢印先端のサイズ
        Vector3 basePosition = endMousePosition - direction * arrowHeadSize;
        Vector3 right = Quaternion.Euler(0, 0, 40) * -direction * arrowHeadSize * 7f;
        Vector3 left = Quaternion.Euler(0, 0, -40) * -direction * arrowHeadSize * 7f;

        mesh.vertices = new Vector3[]
        {
            endMousePosition,            // 先端
            basePosition + right,        // 右側
            basePosition + left          // 左側
        };

        mesh.triangles = new int[]
        {
            0, 1, 2 // 三角形を定義
        };

        mesh.RecalculateNormals();
        meshFilter.mesh = mesh;
    }
}

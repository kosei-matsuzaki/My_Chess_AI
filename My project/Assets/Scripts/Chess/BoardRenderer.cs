using UnityEngine;
using System.Collections.Generic;
using System.Linq;
using TMPro;

public class BoardRenderer: MonoBehaviour {
    // 色定義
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
    private List<GameObject> labels = new List<GameObject>();
    
    void Start() 
    {
        Board.RenderBoardCallback += RenderBoard;
    }

    void OnDestroy() 
    {
        Board.RenderBoardCallback -= RenderBoard;
    }
    
    // ボードの描画関数
    void RenderBoard()
    {   
        // 既存のオブジェクトの削除
        if (board.Count != 0) 
        {
            foreach (GameObject square in board)
            {
                Destroy(square);
            }
            board.Clear();
        }
        if (labels.Count != 0) 
        {
            foreach (GameObject label in labels)
            {
                Destroy(label);
            }
            labels.Clear();
        }

        // オブジェクト新規作成
        for (int file = 0; file < 8; file++)
        {
            for (int rank = 0; rank < 8; rank++)
            {   
                int square = BoardHelper.SquareIndex(rank, file);
                var squareColor = SquareColor(square);
                var position = new Vector2(-3.5f + file + UIManager.boardTransform, -3.5f + rank);

                DrawSquare(squareColor, position);

                if (file == 0)
                {
                    CreateLabel((rank + 1).ToString(), LabelColor(square), position, new Vector2(-0.35f, 0.35f));
                }

                // 最下段の行に文字を表示
                if (rank == 0)
                {
                    char fileLabel = Utility.SymbolFromFile[file];
                    CreateLabel(fileLabel.ToString(), LabelColor(square), position, new Vector2(0.35f, -0.35f));
                }
            }
        }
    }

    // マスの色の決定
    Color SquareColor(int square) 
    {
        bool isStartSquare = square == Board.StartSquare || square == Board.PreviousStartSquare;
        bool isTargetSquare = square == Board.TargetSquare;
        Move move = MoveGenerator.FindMove(Board.StartSquare, square);

        // ハイライトのマス
        if (highlightSquares.Any(s => s == square)) 
        {
            if (BoardHelper.IsLightSquare(square)) 
            {
                return highlightLightCol;
            } else {
                return highlightDarkCol;
            }
        } 
        // 移動候補地
        else if (!MoveHelper.IsNull(move)) 
        {
            if (BoardHelper.IsLightSquare(square)) 
            {
                return movableLightCol;
            } else {
                return movableDarkCol;
            }
        } 
        // 選択ピース
        else if (isStartSquare || isTargetSquare) 
        { 
            if (BoardHelper.IsLightSquare(square)) 
            {
                return historyLightCol;
            } else {
                return historyDarkCol;
            }
        } 
        else {
            if (BoardHelper.IsLightSquare(square)) 
            {
                return lightCol;
            } else {
                return darkCol;
            }
        }
    }

    Color LabelColor(int square) 
    {
        if (BoardHelper.IsLightSquare(square)) 
        {
            return darkCol;
        } else {
            return lightCol;
        }
    }
    void DrawSquare(Color color, Vector2 position)
    {   
        GameObject square = Instantiate(squarePrefab, position, Quaternion.identity);
        square.transform.parent = transform;
        square.layer = LayerMask.NameToLayer("Board");

        var spriteRenderer = square.GetComponent<SpriteRenderer>();
        if (spriteRenderer != null)
        {
            spriteRenderer.color = color;
        }

        board.Add(square);
    }

    void CreateLabel(string text, Color color, Vector2 position, Vector2 offset)
    {
        GameObject label = new GameObject("Label");
        label.transform.parent = transform;
        label.transform.position = position + offset;

        var textMeshPro = label.AddComponent<TextMeshPro>();
        textMeshPro.text = text;
        textMeshPro.color = color;
        textMeshPro.fontSize = 100; // Adjust size for TextMeshPro
        textMeshPro.alignment = TextAlignmentOptions.Center;
        textMeshPro.fontStyle = FontStyles.Bold;

        label.transform.localScale = new Vector3(0.025f, 0.025f, 0.025f);

        labels.Add(label);
    }

    private Vector3 startMousePosition;
    private List<GameObject> arrows = new List<GameObject> ();
    private List<GameObject> arrowHeads = new List<GameObject> ();
    private List<int> highlightSquares = new List<int> ();

    // 右クリックによる矢印・ハイライトの描画
    private void Update() 
    {
        // 右クリックしたら描画削除
        if (Input.GetMouseButtonDown(0)) 
        {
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
        // 右クリック解除
        if (Input.GetMouseButtonUp(1))
        {   
            Vector3 endMousePosition = Mouse.GetNearestSquarePosition(Mouse.GetMouseWorldPosition(), -2f);
            int startSquare = Mouse.PositionToSquare(startMousePosition);
            int endSquare = Mouse.PositionToSquare(endMousePosition);
            // 盤面外の場合は矢印を作らない
            if (BoardHelper.IllegalSquare(startSquare)||BoardHelper.IllegalSquare(endSquare)) 
            {
            } 
            // マスのクリックの場合はマスの色の変更
            else if (startSquare == endSquare) 
            {
                int index;
                if ((index = highlightSquares.FindIndex(s => s == startSquare)) != -1) 
                {
                    highlightSquares.RemoveAt(index);
                } else {
                    highlightSquares.Add(startSquare);
                }
                RenderBoard();
            } 
            // 矢印の生成
            else {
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
        float arrowHeadSize = 0.052f; // 矢印先端のサイズ
        Vector3 basePosition = endMousePosition - direction * arrowHeadSize;
        Vector3 right = Quaternion.Euler(0, 0, 40) * -direction * arrowHeadSize * 7.5f;
        Vector3 left = Quaternion.Euler(0, 0, -40) * -direction * arrowHeadSize * 7.5f;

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

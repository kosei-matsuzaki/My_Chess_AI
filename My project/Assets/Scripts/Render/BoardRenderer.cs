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

    private List<GameObject> board; // マスの管理配列
    private List<GameObject> labels;

    private Vector3 startMousePosition;


    struct ArrowObject
    {
        public GameObject lineObject;
        public GameObject headObject;

        public ArrowObject(GameObject lineObject, GameObject headObject)
        {
            this.lineObject = lineObject;
            this.headObject = headObject;
        }
    }

    private List<ArrowObject> arrows;
    private HashSet<int> highlightSquares;
    
    void Start() 
    {
        Board.RenderBoardCallback += RenderBoard;

        board = new List<GameObject>();
        labels = new List<GameObject>();

        arrows = new List<ArrowObject>();
        highlightSquares = new HashSet<int> ();
    }

    void OnDestroy() 
    {
        Board.RenderBoardCallback -= RenderBoard;
    }

    // 右クリックによる矢印・ハイライトの描画
    private void Update() 
    {
        // 左クリックしたら描画削除
        if (Input.GetMouseButtonDown(0)) 
        {
            foreach (ArrowObject arrow in arrows)
            {
                Destroy(arrow.lineObject);
                Destroy(arrow.headObject);
            }
            arrows.Clear();
            highlightSquares.Clear();

            RenderBoard();
        }
        // 右クリックで描画開始位置の取得
        if (Input.GetMouseButtonDown(1))
        {
            startMousePosition = UIHelper.GetNearestSquarePosition(UIHelper.GetMousePosition(), UIHelper.ArrowZLayer);
        }
        // 右クリック解除で描画終了位置の取得
        if (Input.GetMouseButtonUp(1))
        {   
            Vector3 endMousePosition = UIHelper.GetNearestSquarePosition(UIHelper.GetMousePosition(), UIHelper.ArrowZLayer);
            int startSquare = UIHelper.PositionToSquare(startMousePosition);
            int endSquare = UIHelper.PositionToSquare(endMousePosition);

            // 盤面外の場合は矢印を作らない
            if (BoardHelper.IllegalSquare(startSquare)||BoardHelper.IllegalSquare(endSquare)) 
                return;
            // マスのクリックの場合はマスの色の変更
            else if (startSquare == endSquare) 
            {
                highlightSquares.Add(startSquare);
                RenderBoard();
            } 
            // 矢印の生成
            else {
                DrawArrow(startMousePosition, endMousePosition);
            }
        }
    }
    
    // ボードの描画関数
    void RenderBoard()
    {   
        // 既存のオブジェクトの削除
        foreach (GameObject square in board)
        {
            Destroy(square);
        }
        board.Clear();

        foreach (GameObject label in labels)
        {
            Destroy(label);
        }
        labels.Clear();

        // オブジェクト新規作成
        for (int file = 0; file < 8; file++)
        {
            for (int rank = 0; rank < 8; rank++)
            {   
                int square = BoardHelper.SquareIndex(rank, file);
                var squareColor = SquareColor(square);
                var position = new Vector2(-UIHelper.BoardSize + file + UIHelper.SquareTransformX, -UIHelper.BoardSize + rank);

                DrawSquare(squareColor, position);

                if (file == 0)
                {   
                    int rankLabel = rank + 1;
                    WriteLabel(rankLabel.ToString(), LabelColor(square), position, UIHelper.RankLabelOffset);
                }
                if (rank == 0)
                {
                    char fileLabel = Converter.FileToSymbol[file];
                    WriteLabel(fileLabel.ToString(), LabelColor(square), position, UIHelper.FileLabelOffset);
                }
            }
        }
    }

    // マスの色の決定
    Color SquareColor(int square) 
    {
        bool isStartSquare = !Board.PrevMove.IsNull && square == Board.PrevMove.StartSquare;
        bool isTargetSquare = !Board.PrevMove.IsNull && square == Board.PrevMove.TargetSquare;
        bool isSelectedSquare = square == Board.SelectedSquare;
        Move move = MoveGenerator.FindMove(Board.SelectedSquare, square);

        // ハイライトのマス
        if (highlightSquares.Contains(square)) 
        {
            if (BoardHelper.IsLightSquare(square)) 
            {
                return highlightLightCol;
            } else {
                return highlightDarkCol;
            }
        } 
        // 移動候補地
        else if (!move.IsNull) 
        {
            if (BoardHelper.IsLightSquare(square)) 
            {
                return movableLightCol;
            } else {
                return movableDarkCol;
            }
        } 
        // 選択ピース
        else if (isStartSquare || isTargetSquare || isSelectedSquare) 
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
        square.layer = LayerMask.NameToLayer("Board");
        square.transform.parent = transform;

        var spriteRenderer = square.GetComponent<SpriteRenderer>();
        spriteRenderer.color = color;

        board.Add(square);
    }

    void WriteLabel(string text, Color color, Vector2 position, Vector2 offset)
    {
        GameObject label = new GameObject("Label");
        label.transform.parent = transform;
        label.transform.position = position + offset;

        var textMeshPro = label.AddComponent<TextMeshPro>();
        textMeshPro.text = text;
        textMeshPro.color = color;
        textMeshPro.fontSize = 100;
        textMeshPro.alignment = TextAlignmentOptions.Center;
        textMeshPro.fontStyle = FontStyles.Bold;

        label.transform.localScale = UIHelper.LabelScalingSize;

        labels.Add(label);
    }

    public void DrawArrow(Vector3 startMousePosition, Vector3 endMousePosition)
    {
        // 矢印の線部分を作成
        GameObject lineObject = new GameObject($"Arrow {arrows.Count}");
        LineRenderer lineRenderer = lineObject.AddComponent<LineRenderer>();
        lineRenderer.startWidth = 0.2f;
        lineRenderer.endWidth = 0.2f;
        lineRenderer.positionCount = 2;
        lineRenderer.material = new Material(Shader.Find("Sprites/Default"));
        lineRenderer.startColor = arrowCol;
        lineRenderer.endColor = arrowCol;

        // 矢印線の終点を調整して三角形と重ならないようにする
        float arrowHeadOffset = 0.35f;
        Vector3 direction = (endMousePosition - startMousePosition).normalized;
        Vector3 adjustedEndPosition = endMousePosition - direction * arrowHeadOffset;

        lineRenderer.SetPosition(0, startMousePosition);
        lineRenderer.SetPosition(1, adjustedEndPosition);


        // 矢印の先端部分を作成
        GameObject headObject = new GameObject("Head");
        headObject.transform.parent = lineObject.transform;
        MeshFilter meshFilter = headObject.AddComponent<MeshFilter>();
        MeshRenderer meshRenderer = headObject.AddComponent<MeshRenderer>();
        meshRenderer.material = new Material(Shader.Find("Sprites/Default")) { color = arrowCol };

        Mesh mesh = new Mesh();

        // 矢印先端の三角形を設定
        float arrowHeadSize = 0.052f;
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
            0, 1, 2
        };

        mesh.RecalculateNormals();
        meshFilter.mesh = mesh;

        ArrowObject arrowObject = new ArrowObject(lineObject, headObject);
        arrows.Add(arrowObject);
    }
}

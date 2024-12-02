using System.Linq;
using UnityEngine;
using System.Collections.Generic;
using System;

public class ChessGame : MonoBehaviour
{   
    //public string fen = "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1";
    //public string fen = "8/2p5/3p4/KP5r/1R3p1k/8/4P1P1/8 w KQkq - 0 1";
    public string fen = "rnbq1k1r/pp1Pbppp/2p5/8/2B5/8/PPP1NnPP/RNBQK2R w KQ - 1 8";
    public Color lightCol = Color.white;
    public Color darkCol = Color.black;
    public Color movableLightCol = Color.red;
    public Color movableDarkCol = Color.gray;
    public Color historyLightCol = Color.green;
    public Color historyDarkCol = Color.cyan;

    private AudioSource audioSource;
    public AudioClip invalidMoveSound, selfMoveSound, captureSound, castleSound, promoteSound, checkSound, checkmateSound;
    public GameObject squarePrefab; // マスの画像

    public Sprite whitePawn, whiteKnight, whiteBishop, whiteRook, whiteQueen, whiteKing; // 白いピースの画像
    public Sprite blackPawn, blackKnight, blackBishop, blackRook, blackQueen, blackKing; // 黒いピースの画像

    public List<GameObject> board = new List<GameObject>(); // マスの管理配列
    public List<GameObject> pieces = new List<GameObject>(); // ピースの管理配列

    void Start()
    {   
        Board.PieceUpdateCallback += RenderPieces;
        Board.BoardUpdateCallback += RenderBoard;

        Sound.InvalidMoveSoundCallback += PlayInvalidMoveSound;
        Sound.SelfMoveSoundCallback += PlaySelfMoveSound;
        Sound.CaptureSoundCallback += PlayCaptureSound;
        Sound.CastleSoundCallback += PlayCastleSound;
        Sound.PromoteSoundCallback += PlayPromoteSound;
        Sound.CheckSoundCallback += PlayCheckSound;
        Sound.CheckmateSoundCallback += PlayCheckmateSound;

        Board.Initialize(fen);
        RenderBoard();
        RenderPieces();

        audioSource = GetComponent<AudioSource>();
    }

    private void OnDestroy()
    {
        Board.PieceUpdateCallback -= RenderPieces;
        Board.BoardUpdateCallback -= RenderBoard;

        Sound.InvalidMoveSoundCallback -= PlayInvalidMoveSound;
        Sound.SelfMoveSoundCallback -= PlaySelfMoveSound;
        Sound.CaptureSoundCallback -= PlayCaptureSound;
        Sound.CastleSoundCallback -= PlayCastleSound;
        Sound.PromoteSoundCallback -= PlayPromoteSound;
        Sound.CheckSoundCallback -= PlayCheckSound;
        Sound.CheckmateSoundCallback -= PlayCheckmateSound;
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

        if (move.Type != MoveType.Invalid) { // 移動候補地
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
        square.AddComponent<BoxCollider2D>();
        square.layer = LayerMask.NameToLayer("Board");

        var spriteRenderer = square.GetComponent<SpriteRenderer>();
        if (spriteRenderer != null)
        {
            spriteRenderer.color = color;
        }
        board.Add(square);
    }

    void RenderPieces()
    {      
        // 既存のピースを全削除
        if (pieces.Count != 0) {
            foreach (GameObject piece in pieces)
            {
                Destroy(piece);
            }
            pieces.Clear();
        }

        for (int i = 0; i < Board.Square.Length; i++)
        {
            int piece = Board.Square[i];
            if (piece == Piece.None) continue;

            int file = i % 8;
            int rank = i / 8;

            var position = new Vector2(-3.5f + file, -3.5f + rank); // マスの中央座標
            DrawPiece(piece, position);
        }
    }

    void DrawPiece(int piece, Vector2 position) 
    {
        // 一つのピースの描画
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
        pieceObject.AddComponent<MouseHandler>();

        pieces.Add(pieceObject);
    }

    void PlayInvalidMoveSound() {
        audioSource.PlayOneShot(invalidMoveSound);
    }

    void PlaySelfMoveSound() {
        audioSource.PlayOneShot(selfMoveSound);
    }

    void PlayCaptureSound() {
        audioSource.PlayOneShot(captureSound);
    }

    void PlayCastleSound() {
        audioSource.PlayOneShot(castleSound);
    }

    void PlayPromoteSound() {
        audioSource.PlayOneShot(promoteSound);
    }

    void PlayCheckSound() {
        audioSource.PlayOneShot(checkSound);
    }

    void PlayCheckmateSound() {
        audioSource.PlayOneShot(checkmateSound);
    }

    Sprite GetPieceSprite(int piece) 
    {
        // ピースの画像読み込み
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

using UnityEngine;

public class GameSetting : MonoBehaviour
{   
    public bool isTest = false;
    
    public const string defaultFen = "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1";
    public bool useCustomFen = false;
    public string customFen = "";

    public int testDepth = 3;

    public bool playWhite = true;

    public bool useAI = false;

    private int colorToPlayForAI;

    void Start()
    {   
        string fen = useCustomFen ? customFen : defaultFen;
        Board.Initialize(fen);

        colorToPlayForAI = playWhite ? Piece.Black : Piece.White;
        
        if (isTest) Test.MoveCountTest(fen, testDepth);
    }

    void Update() {
        if (useAI & (Piece.IsColor(colorToPlayForAI, Board.ColorToMove))) {
            AI.MakeMove();
        }
    }
}

using UnityEngine;

public static class GameStatus 
{
    public const int BeforeGame = 0;
    public const int InGame = 1;
    public const int AfterGame = 2;
}

public static class GameResult 
{
    public const int None = 0;
    public const int WinnerWhite = 1;
    public const int WinnerBlack = 2;
    public const int Draw = 3;
    public const int Stalemate = 4;

    public static string String(int result)
    {
        switch (result) 
        {
            case WinnerWhite:
                return "Checkmate! White wins";
            case WinnerBlack:
                return "Checkmate! Black wins";
            case Draw:
                return "Draw";
            case Stalemate:
                return "Draw (stalemate)";
        }
        return "";
    }
}

public class GameSetting : MonoBehaviour
{   
    public const string defaultFen = "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1";
    public bool useCustomFen = false;
    public string customFen = "";

    public enum PlayColor 
    {
        White,
        Black
    }

    public enum GameMode 
    {
        Human_vs_Human,
        Human_vs_AI,
        AI_vs_AI,
    }

    public GameMode gameMode = GameMode.Human_vs_Human;
    public AIType opponentAI = AIType.V1;
    public PlayColor colorToPlayForHuman = PlayColor.White;
    
    public AIType AI_1 = AIType.V0;
    public AIType AI_2 = AIType.V1;
    public PlayColor colorToPlayForAI_1 = PlayColor.White;

    void Start()
    {   
        Board.InitCallback += Initialize;
        Board.ResultCallback += Result;

        Initialize();
    }

    void OnDestroy() 
    {
        Board.InitCallback -= Initialize;
        Board.ResultCallback -= Result;
    }

    void Update() 
    {
        // ゲーム外・AI未使用時は実行しない
        if (Board.Status != GameStatus.InGame || gameMode == GameMode.Human_vs_Human) 
        {
            return;
        }
        // 人対AIの場合
        if (gameMode == GameMode.Human_vs_AI && Piece.IsColor(BoardHelper.OppositeColor(PieceColor(colorToPlayForHuman)), Board.ColorToMove)) 
        {
            StartCoroutine(AI.FindMove(opponentAI));
        }

        // AI対AIの場合
        if (gameMode == GameMode.AI_vs_AI) 
        {
            if (Piece.IsColor(PieceColor(colorToPlayForAI_1), Board.ColorToMove)) 
            {
                StartCoroutine(AI.FindMove(AI_1));
            } else {
                StartCoroutine(AI.FindMove(AI_2));
            }
        }
    }

    public void Initialize() 
    {
        string fen = useCustomFen ? customFen : defaultFen;
        Board.LoadPosition(fen);
        
        AI.Initialize();
    }

    public void Result() 
    {
        if (Board.Status == GameStatus.AfterGame) 
        {
            Logger.Log(GameResult.String(Board.Result));
        } 
    }

    public int PieceColor(PlayColor playColor) 
    {
        if (playColor == PlayColor.White) 
        {
            return Piece.White;
        } else {
            return Piece.Black;
        }
    }
}

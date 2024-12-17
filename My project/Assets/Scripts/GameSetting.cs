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

    public enum Player
    {
        Human,
        MyAI,
        Stockfish
    }

    public Player PlayerForWhite = Player.Human;
    public Player PlayerForBlack = Player.MyAI;
    public int stockfishElo = 1500;
    public int stockfishSearchDepth = 15;

    void Start()
    {   
        Board.InitCallback += Initialize;
        Board.MakeMoveCompleteCallback += Next;
        Board.ResultCallback += Result;

        Initialize();
    }

    void OnDestroy() 
    {
        Board.InitCallback -= Initialize;
        Board.MakeMoveCompleteCallback -= Next;
        Board.ResultCallback -= Result;
    }

    void Next() 
    {
        // ゲーム外はスキップ
        if (Board.Status != GameStatus.InGame) 
            return;
            

        switch (CurrentPlayer()) 
        {
            case Player.Human:
                return;
            case Player.MyAI:
                StartCoroutine(AIExecutor.MakeMove());
                break;
            case Player.Stockfish:
                StartCoroutine(AIExecutor.MakeMoveByStockfish(stockfishElo, stockfishSearchDepth));
                break;
        }
    }

    public void Initialize() 
    {
        string fen = useCustomFen ? customFen : defaultFen;
        Board.LoadPosition(fen);
    }

    public void Result() 
    {
        if (Board.Status == GameStatus.AfterGame) 
        {
            Logger.Log(GameResult.String(Board.Result));
        } 
    }

    public Player CurrentPlayer() 
    {
        return Board.ColorToMove == Piece.White ? PlayerForWhite : PlayerForBlack;
    }
}

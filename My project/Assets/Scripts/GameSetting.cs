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
    public const int ImpossibleCheckmate = 3;
    public const int Stalemate = 4;
    public const int ThreefoldRepetition = 5;
    public const int FiftyMoveRule = 6;

    public static string String(int result)
    {
        switch (result) 
        {
            case WinnerWhite:
                return "White Wins";
            case WinnerBlack:
                return "Black Wins";
            case ImpossibleCheckmate:
                return "Draw by Impossible Checkmate";
            case Stalemate:
                return "Draw by Stalemate";
            case ThreefoldRepetition:
                return "Draw by Threefold Repetition";
            case FiftyMoveRule:
                return "Draw by Fifty Move Rule";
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
        None,
        Human,
        AI,
        Stockfish
    }

    public Player PlayerForWhite = Player.Human;
    public Player PlayerForBlack = Player.AI;
    public int stockfishElo = 2000;
    public int stockfishSearchTime = 1000;

    void Start()
    {   
        Board.InitCallback += Initialize;
        Board.MakeMoveCompleteCallback += Next;

        Initialize();
    }

    void OnDestroy() 
    {
        Board.InitCallback -= Initialize;
        Board.MakeMoveCompleteCallback -= Next;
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
            case Player.AI:
                StartCoroutine(AIExecutor.MakeMove());
                break;
            case Player.Stockfish:
                StartCoroutine(AIExecutor.MakeMoveByStockfish(stockfishElo, stockfishSearchTime));
                break;
        }
    }

    public void Initialize() 
    {
        string fen = useCustomFen ? customFen : defaultFen;
        Board.Initialize(fen, PlayerForWhite, PlayerForBlack);
    }

    public Player CurrentPlayer() 
    {
        return Board.ColorToMove == Piece.White ? PlayerForWhite : PlayerForBlack;
    }
}

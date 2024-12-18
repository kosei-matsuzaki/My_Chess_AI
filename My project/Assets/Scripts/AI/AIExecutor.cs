using System.Collections;
using System.Threading.Tasks;
using System.Threading;
using UnityEngine;

public enum AIType
{
    V0,
    V1,
    V2,
}

public static class AIExecutor
{   
    public const int WaitingTime = 100;
    public static bool SearchCancelled;

    public struct Settings
    {
        public int MaxSearchTime;
        public bool UseMopUpEval;
        public bool UseEndgameTransitionEval;

        public bool UseOrderingMoves;
        public bool UseTranspositionTable;
        public bool UseExternalSearch;

        public Settings(int maxSearchTime, bool useMopUpEval, bool useEndgameTransitionEval, bool useOrderingMoves, bool useTranspositionTable, bool useExternalSearch)
        {
            MaxSearchTime = maxSearchTime;
            UseMopUpEval = useMopUpEval;
            UseEndgameTransitionEval = useEndgameTransitionEval;
            UseOrderingMoves = useOrderingMoves;
            UseTranspositionTable = useTranspositionTable;
            UseExternalSearch = useExternalSearch;
        }
    }
    public static Settings Setting;


    public struct SearchInfo 
    {   
        public readonly Move bestMove;
        public readonly int searchedDepth;
        public readonly int positionSearched;
        public readonly int transpositionFound;
        public readonly int evaluation;

        public SearchInfo(Move bestMove, int searchedDepth, int positionSearched, int transpositionFound, int evaluation) 
        {
            this.bestMove = bestMove;
            this.searchedDepth = searchedDepth;
            this.positionSearched = positionSearched;
            this.transpositionFound = transpositionFound;
            this.evaluation = evaluation;
        }
    }
    private static SearchInfo searchInfo;

    public static void Initialize(Settings newSetting)
    {   
        Setting = newSetting;
        SearchCancelled = false;

        TranspositionTable.Initialize();
    }

    public static IEnumerator MakeMove()
    {   
        // 前の手の描画を待つ
        yield return null;

        SearchCancelled = false;

        Task.Run(() => {
            searchInfo = MyAI.StartSearch();
        });

        Thread.Sleep(Setting.MaxSearchTime);
        SearchCancelled = true;

        // タスクの完了まで待機
        yield return WaitingTime;

        Logger.Log($"Move: {Converter.MoveToString(searchInfo.bestMove)}, Searched depth: {searchInfo.searchedDepth}, Searched position: {searchInfo.positionSearched}, Transposition found: {searchInfo.transpositionFound}, Table occupancy rate: {TranspositionTable.GetOccupancyRate()}, Evaluation: {searchInfo.evaluation}");
        Board.MakeMove(searchInfo.bestMove, inSearch: false);
    }

    public static IEnumerator MakeMoveByStockfish(int elo, int searchTime)
    {
        // 前の手の描画を待つ
        yield return null;

        string fen = Board.Fen();
        (string bestMove, int eval) = Stockfish.GenerateNextMove(fen, elo, searchTime);

        Move move = Converter.StringToMove(bestMove);
        Board.MakeMove(move, inSearch: false);

        Logger.Log($"Move: {bestMove}, Flag: {move.MoveFlag}, Stockfish evaluation: {eval}");
    }
}
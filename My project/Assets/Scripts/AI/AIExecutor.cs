using System.Collections;
using System.Threading.Tasks;
using System.Threading;
using UnityEngine;
using System;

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
        public bool UseSearchExtension;

        public Settings(int maxSearchTime, bool useMopUpEval, bool useEndgameTransitionEval, bool useOrderingMoves, bool useTranspositionTable, bool useSearchExtension)
        {
            MaxSearchTime = maxSearchTime;
            UseMopUpEval = useMopUpEval;
            UseEndgameTransitionEval = useEndgameTransitionEval;
            UseOrderingMoves = useOrderingMoves;
            UseTranspositionTable = useTranspositionTable;
            UseSearchExtension = useSearchExtension;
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


    public static int WhiteEvaluationValue;
    public static int BlackEvaluationValue;
    public static event Action OnSearchFinished;


    public static void Initialize(Settings newSetting)
    {   
        Setting = newSetting;
        SearchCancelled = false;

        TranspositionTable.Initialize();
    }

    public static IEnumerator MakeMove()
    {   
        // 前の手の描画を待つ
        yield return WaitingTime;

        SearchCancelled = false;

        Task.Run(() => {
            searchInfo = MyAI.StartSearch();
        });

        Thread.Sleep(Setting.MaxSearchTime);
        SearchCancelled = true;

        // タスクの完了まで待機
        yield return WaitingTime;

        Logger.Log($"Move: {Converter.MoveToString(searchInfo.bestMove)}, Searched depth: {searchInfo.searchedDepth}, Searched position: {searchInfo.positionSearched}, Transposition found: {searchInfo.transpositionFound}, Table occupancy rate: {TranspositionTable.GetOccupancyRate()}, Evaluation: {searchInfo.evaluation}");
        if (Board.IsWhiteToMove)
        {
            WhiteEvaluationValue = searchInfo.evaluation;
        }
        else
        {
            BlackEvaluationValue = searchInfo.evaluation;
        }

        Board.MakeMove(searchInfo.bestMove, inSearch: false);

        OnSearchFinished?.Invoke();
    }

    public static IEnumerator MakeMoveByStockfish(int elo, int searchTime)
    {
        // 前の手の描画を待つ
        yield return WaitingTime;

        string fen = Board.Fen();
        (string bestMove, int eval) = Stockfish.GenerateNextMove(fen, elo, searchTime);

        Logger.Log($"Move: {bestMove}, Stockfish evaluation: {eval}");
        if (Board.IsWhiteToMove)
        {
            WhiteEvaluationValue = eval;
        }
        else
        {
            BlackEvaluationValue = eval;
        }

        yield return WaitingTime;

        Move move = Converter.StringToMove(bestMove);
        Board.MakeMove(move, inSearch: false);

        OnSearchFinished?.Invoke();
    }
}
using System.Collections;
using System.Threading.Tasks;
using System.Threading;

public enum AIType
{
    V0,
    V1,
    V2,
}

public static class AI
{   
    public const int MaxSearchTime = 3000;
    public static bool SearchCancelled;
    private static bool isExecutingMove;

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


    public static void Initialize() 
    {
        TranspositionTable.Initialize();

        SearchCancelled = false;
        isExecutingMove = false;
    }

    public static IEnumerator FindMove(AIType selectedAI)
    {   
        // 実行中に次の手を進めない
        if (isExecutingMove) yield break;
        
        isExecutingMove = true;
    
        // 前の手の描画を待つ
        yield return null;

        SearchCancelled = false;
        TranspositionTable.UpdateGeneration();

        switch (selectedAI)
        {
            case AIType.V0:
                Task.Run(() => {
                    searchInfo = V0.StartSearch();
                });
                break;
            case AIType.V1:
                Task.Run(() => {
                    searchInfo = V1.StartSearch();
                });
                break;
            case AIType.V2:
                Task.Run(() => {
                    searchInfo = V2.StartSearch();
                });
                break;
            default:
                isExecutingMove = false;
                yield break;
        } 

        Thread.Sleep(MaxSearchTime);
        SearchCancelled = true;

        yield return null;

        Logger.Log($"Move: {Utility.MoveToString(searchInfo.bestMove)}, Searched depth: {searchInfo.searchedDepth}, Searched position: {searchInfo.positionSearched}, Transposition found: {searchInfo.transpositionFound}, Table occupancy rate: {TranspositionTable.GetOccupancyRate()}, Evaluation: {searchInfo.evaluation}");

        yield return null;

        Board.MakeMove(searchInfo.bestMove, inSearch: false);
        isExecutingMove = false;
    }
}
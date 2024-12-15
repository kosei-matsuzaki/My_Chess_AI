using System.Collections;
using System.Threading.Tasks;
using System.Threading;

public enum AIType
{
    V0,
    V1,
    V2,
}

public struct SearchInfo 
{
    public readonly int SearchedDepth;
    public readonly int PositionSearched;
    public readonly int TranspositionFound;
    public readonly int Evaluation;
    public readonly Move BestMove;

    public SearchInfo(int searchedDepth, int positionSearched, int transpositionFound, int evaluation, Move bestMove) 
    {
        SearchedDepth = searchedDepth;
        PositionSearched = positionSearched;
        TranspositionFound = transpositionFound;
        Evaluation = evaluation;
        BestMove = bestMove;
    }
}


public static class AIExecutor
{   
    public const int MaxSearchTime = 3000;
    public static bool SearchCancelled = false;
    private static SearchInfo searchInfo;

    private static bool isExecutingMove = false;


    public static void Initialize() 
    {
        TranspositionTable.Init();
    }

    public static IEnumerator FindMove(AIType selectedAI)
    {   
        // 実行中に次の手を進めない
        if (isExecutingMove) yield break;
        
        isExecutingMove = true;
    
        // 前の手の描画を待つ
        yield return null;

        SearchCancelled = false;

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
        
        Logger.Log($"Move: {Utility.FromMoveToString(searchInfo.BestMove)}, Searched depth: {searchInfo.SearchedDepth}, Searched position: {searchInfo.PositionSearched}, Transposition found: {searchInfo.TranspositionFound}, Table occupancy rate: {TranspositionTable.GetOccupancyRate()}, Evaluation: {searchInfo.Evaluation}");
        MakeMoveForAI(searchInfo.BestMove);

        isExecutingMove = false;
    }

    public static void MakeMoveForAI(Move move)
    {
        Board.RenderBoard(move.TargetSquare, move.StartSquare, -1);

        Board.MakeMove(move, inSearch: false);

        SoundHelper.PlaySound(move.MoveFlag);
    }
}
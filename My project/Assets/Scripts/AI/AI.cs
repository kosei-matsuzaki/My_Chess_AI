using System.Diagnostics;
using System.Collections;
using UnityEngine.UIElements;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Threading;

public enum AIType
{
    V1,
}

public struct SearchInfo {
    public readonly int SearchedDepth;
    public readonly int PositionSearched;
    public readonly int TranspositionFound;
    public readonly int Evaluation;
    public readonly Move BestMove;

    public SearchInfo(int searchedDepth, int positionSearched, int transpositionFound, int evaluation, Move bestMove) {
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
            case AIType.V1:
                Task.Run(() => {
                    searchInfo = V1.StartSearch();
                });
                break;
            default:
                isExecutingMove = false;
                yield break;
        } 

        Thread.Sleep(MaxSearchTime);
        SearchCancelled = true;

        yield return null;
        
        Logger.Log($"Searched depth: {searchInfo.SearchedDepth}, Searched position: {searchInfo.PositionSearched}, TranspositionFound: {searchInfo.TranspositionFound}, Evaluation: {searchInfo.Evaluation}");
        MakeMoveForAI(searchInfo.BestMove);

        isExecutingMove = false;
    }

    public static void MakeMoveForAI(Move move)
    {
        Board.RenderBoard(move.TargetSquare, move.StartSquare, -1);

        Board.MakeMoveAndRenderPieces(move);

        SoundHelper.PlaySound(move.MoveFlag);
    }
}
using System.Diagnostics;
using System.Collections;
using UnityEngine.UIElements;

public enum AIType
{
    RandomAI,
    AlphaBetaPruningAI,
    CaptureSearchAI,
    EndGameAI,
    TranspositionAI,
    PositionValueAI,
}

public static class AIExecutor
{   
    public static int SearchTime = 3000;

    private static bool isExecutingMove = false;
    public static Move TentativeBestMove;

    public static IEnumerator ExecuteSelectedAI(AIType selectedAI)
    {   
        // 実行中に次の手を進めない
        if (isExecutingMove) yield break;
        
        isExecutingMove = true;
        TentativeBestMove = null;

        // 前の手の描画を待つ
        yield return null;

        Stopwatch stopwatch = Stopwatch.StartNew();

        for (int depth = 1; depth < 50; depth++) {
            switch (selectedAI)
            {
                case AIType.RandomAI:
                    RandomAI.SearchMove();
                    break;
                case AIType.AlphaBetaPruningAI:
                    AlphaBetaPruningAI.SearchMove(depth, stopwatch);
                    break;
                case AIType.CaptureSearchAI:
                    CaptureSearchAI.SearchMove(depth, stopwatch);
                    break;
                case AIType.EndGameAI:
                    EndGameAI.SearchMove(depth, stopwatch);
                    break;
                case AIType.TranspositionAI:
                    TranspositionAI.SearchMove(depth, stopwatch);
                    break;
                case AIType.PositionValueAI:
                    PositionValueAI.SearchMove(depth, stopwatch);
                    break;
                default:
                    isExecutingMove = false;
                    yield break;
            }
            if (stopwatch.ElapsedMilliseconds > SearchTime) {
                Logger.Log($"Searched depth: {depth - 1}");
                break;
            }
        }

        stopwatch.Stop();

        MakeMoveForAI(TentativeBestMove);

        isExecutingMove = false;
    }

    public static void MakeMoveForAI(Move move)
    {
        Board.RenderBoard(move.TargetSquare, move.StartSquare, -1);

        Board.MakeMoveAndRenderPieces(move);

        SoundHelper.PlaySound(move.Type);
    }
}
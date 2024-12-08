using System.Diagnostics;
using System.Collections;

public enum AIType
{
    RandomAI,
    AlphaBetaPruningAI,
    CaptureSearchAI,
    EndGameAI,
    TranspositionAI
}

public static class AIExecutor
{
    private static bool isExecutingMove = false;

    public static IEnumerator ExecuteSelectedAI(AIType selectedAI)
    {   
        // 実行中に次の手を進めない
        if (isExecutingMove) yield break;
        
        isExecutingMove = true;

        // 前の手の描画を待つ
        yield return null;

        Move move = null;
        Stopwatch stopwatch = Stopwatch.StartNew();

        for (int depth = 4; depth < 100; depth++) {
            switch (selectedAI)
            {
                case AIType.RandomAI:
                    move = RandomAI.SearchMove();
                    break;
                case AIType.AlphaBetaPruningAI:
                    move = AlphaBetaPruningAI.SearchMove(depth);
                    break;
                case AIType.CaptureSearchAI:
                    move = CaptureSearchAI.SearchMove(depth);
                    break;
                case AIType.EndGameAI:
                    move = EndGameAI.SearchMove(depth);
                    break;
                case AIType.TranspositionAI:
                    move = TranspositionAI.SearchMove(depth);
                    break;
                default:
                    isExecutingMove = false;
                    yield break;
            }
            if (stopwatch.ElapsedMilliseconds > 1000) {
                Logger.Log($"Searched depth: {depth}");
                break;
            }
        }

        stopwatch.Stop();

        MakeMoveForAI(move);

        isExecutingMove = false;
    }

    public static void MakeMoveForAI(Move move)
    {
        Board.RenderBoard(move.TargetSquare, move.StartSquare, -1);

        Board.MakeMoveAndRenderPieces(move);

        SoundHelper.PlaySound(move.Type);
    }
}
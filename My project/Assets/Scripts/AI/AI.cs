using System.Diagnostics;

public enum AIType
{
    RandomAI,
    CountMaterialAI
}

public static class AIExecutor {
    public static void ExecuteSelectedAI(AIType selectedAI) {
        Move move;
        Stopwatch stopwatch = Stopwatch.StartNew();

        switch (selectedAI) {
            case AIType.RandomAI:
                move = RandomAI.SearchMove();
                break;
            case AIType.CountMaterialAI:
                move = CountMaterialAI.SearchMove();
                break;
            default:
                return;
        }

        stopwatch.Stop();
        UnityEngine.Debug.Log($"Time: {stopwatch.ElapsedMilliseconds} [ms]");

        MakeMoveForAI(move);
    }

    public static void MakeMoveForAI(Move move) {
        Board.RenderBoard(move.TargetSquare, move.StartSquare, -1);

        Board.MakeMoveAndRenderPieces(move);

        SoundHelper.PlaySound(move.Type);
    }
}
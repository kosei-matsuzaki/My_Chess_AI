using UnityEngine;

public static class RandomAI
{   
    public static void SearchMove()
    {   
        int randomIndex = Random.Range(0, MoveGenerator.moves.Count);
        AIExecutor.TentativeBestMove = MoveGenerator.moves[randomIndex];
    }
}


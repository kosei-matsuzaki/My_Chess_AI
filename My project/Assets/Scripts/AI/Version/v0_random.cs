using UnityEngine;

public static class RandomAI
{   
    public static Move SearchMove()
    {   
        int randomIndex = Random.Range(0, MoveGenerator.moves.Count);
        return MoveGenerator.moves[randomIndex];
    }
}


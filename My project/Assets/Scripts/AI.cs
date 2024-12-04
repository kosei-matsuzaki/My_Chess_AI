using UnityEngine;
using System.Collections;

public static class AI
{   
    public static void MakeMove()
    {   
        int randomIndex = Random.Range(0, MoveGenerator.moves.Count);
        Move move = MoveGenerator.moves[randomIndex];

        Board.UpdateBoard(move.TargetSquare, move.StartSquare, -1);

        Board.UpdatePieces(move);

        SoundHelper.PlaySound(move.Type);
        
    }
}
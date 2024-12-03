using UnityEngine;
using System.Collections;

public class AI : MonoBehaviour
{   
    public float gameSpeed = 0.3f; // 処理速度
    void Start()
    {   
        StartCoroutine(MakeMove());
    }

    IEnumerator MakeMove()
    {   
        while(true) {
            int randomIndex = Random.Range(0, MoveGenerator.moves.Count);
            Move move = MoveGenerator.moves[randomIndex];

            Board.UpdateBoard(move.TargetSquare, move.StartSquare, -1);

            Board.UpdatePieces(move);

            SoundHelper.PlaySound(move.Type);
            yield return new WaitForSeconds(gameSpeed);
        }
    }
}
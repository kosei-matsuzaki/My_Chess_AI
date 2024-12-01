using UnityEngine;
using UnityEngine.UI;
using System.Collections;

public class AI : MonoBehaviour
{   
    public float gameSpeed = 0.3f;
    void Start()
    {   
        StartCoroutine(MakeMove());
    }

    IEnumerator MakeMove()
    {   
        yield return new WaitForSeconds(3);
        while(true) {
            int randomIndex = Random.Range(0, MoveData.legalMoves.Count);
            Move move = MoveData.legalMoves[randomIndex];

            Board.UpdateBoard(move.TargetSquare, move.StartSquare, -1);

            Board.UpdatePieces(move);

            Sound.PlaySound(move.Type);
            yield return new WaitForSeconds(gameSpeed);
        }
    }

    // Update is called once per frame
    void Update()
    {
    }
}
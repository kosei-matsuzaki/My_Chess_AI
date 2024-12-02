using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;

public class AI : MonoBehaviour
{   
    public float gameSpeed = 0.3f;
    public int testDepth = 4;
    public bool displayLog = false;
    void Start()
    {   
        // StartCoroutine(MakeMove());
        StartCoroutine(MakeMoveTest());
    }

    IEnumerator MakeMove()
    {   
        while(true) {
            int randomIndex = Random.Range(0, MoveGenerator.moves.Count);
            Move move = MoveGenerator.moves[randomIndex];

            Board.UpdateBoard(move.TargetSquare, move.StartSquare, -1);

            Board.UpdatePieces(move);

            Sound.PlaySound(move.Type);
            yield return new WaitForSeconds(gameSpeed);
        }
    }

    IEnumerator MakeMoveTest()
    {   
        yield return new WaitForSeconds(3);
        for (int depth = 1; depth < testDepth + 1; depth++) {
            Stopwatch stopwatch = Stopwatch.StartNew();
            int moveCount = MoveGenerationTest(depth);
            stopwatch.Stop();

            UnityEngine.Debug.Log("depth: " + depth + "| avaliable move: " + moveCount + "| time: " + stopwatch.ElapsedMilliseconds + " [ms]");
        }
    }

    int MoveGenerationTest(int depth) {
        if (depth == 0) {
            return 1;
        }

        List<Move> moves = MoveGenerator.GenerateMoves();
        int numPositions = 0;

        foreach (Move move in moves) {
            Board.MakeMove(move);
            int count = MoveGenerationTest(depth - 1);
            Board.UnmakeMove(move);

            if (depth == testDepth && displayLog) {
                UnityEngine.Debug.Log(BoardHelper.FromSquareIndexToString(move.StartSquare) + BoardHelper.FromSquareIndexToString(move.TargetSquare) + ": " + count);
            }

            numPositions += count;
        }
        return numPositions;
    }

    // Update is called once per frame
    void Update()
    {
    }
}
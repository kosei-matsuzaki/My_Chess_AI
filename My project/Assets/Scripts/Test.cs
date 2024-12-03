using UnityEngine;
using System;
using System.Collections.Generic;
using System.Collections;
using System.Diagnostics;
using System.Text.RegularExpressions;

public class Test : MonoBehaviour
{   
    public string testFen = "";
    public int testDepth = 3;
    public bool displayLog = false;
    void Start()
    {   
        StartCoroutine(MakeMoveTest());
    }

    IEnumerator MakeMoveTest()
    {   
        yield return new WaitForEndOfFrame();
        Board.Initialize(testFen);

        for (int depth = 1; depth < testDepth + 1; depth++) {
            Dictionary<string, int> dict = Stockfish(testFen, depth);

            Stopwatch stopwatch = Stopwatch.StartNew();
            int moveCount = MoveGenerationTest(depth, depth, dict);
            stopwatch.Stop();

            if (moveCount == -1) UnityEngine.Debug.Log($"Failed | depth {depth}");
            else UnityEngine.Debug.Log($"Succeeded | depth: {depth} | count: {moveCount} | time: {stopwatch.ElapsedMilliseconds} [ms]");
        }
    }

    int MoveGenerationTest(int depth, int testingDepth, Dictionary<string, int> dict) {
        if (depth == 0) {
            return 1;
        }

        List<Move> moves = MoveGenerator.GenerateMoves();
        int numPositions = 0;

        foreach (Move move in moves) {
            Board.MakeMove(move);
            int count = MoveGenerationTest(depth - 1, testingDepth, dict);
            Board.UnmakeMove(move);

            if (depth == testingDepth) {
                string startSquare = BoardHelper.FromSquareIndexToString(move.StartSquare, Piece.None);
                string targetSquare = BoardHelper.FromSquareIndexToString(move.TargetSquare, move.PromotePiece);
                string squareString =  startSquare + targetSquare;
                if (!dict.TryGetValue(squareString, out int expectedCount) && expectedCount == count) {
                    if (displayLog) UnityEngine.Debug.Log($"Wrong: {squareString}: expected {expectedCount}, got {count}");
                    return -1;
                }
            }

            numPositions += count;
        }
        return numPositions;
    }

    static Dictionary<string, int> Stockfish(string fen, int depth) {
        var process = new Process
        {
            StartInfo = new ProcessStartInfo
            {
                FileName = "C:\\Users\\81704\\Downloads\\stockfish-windows-x86-64-avx2\\stockfish\\stockfish-windows-x86-64-avx2.exe",
                RedirectStandardInput = true,
                RedirectStandardOutput = true,
                UseShellExecute = false,
                CreateNoWindow = true
            }
        };
        UnityEngine.Debug.Log("Stockfish");
        process.Start();

        // Stockfishにコマンドを送る
        using (var writer = process.StandardInput)
        {
            if (writer.BaseStream.CanWrite)
            {
                writer.WriteLine($"position fen {fen}");
                writer.WriteLine("d");
                writer.WriteLine($"go perft {depth}");
            }
        }

        // 出力の読み取り
        string output;
        var dict = new Dictionary<string, int>();
        var regex = new Regex(@"([a-h][1-8][a-h][1-8][qrbn]?): (\d+)");

        while ((output = process.StandardOutput.ReadLine()) != null)
        {
            // 出力からDictionaryデータを抽出
            var match = regex.Match(output);
            if (match.Success)
            {
                string key = match.Groups[1].Value;
                int value = int.Parse(match.Groups[2].Value);
                dict[key] = value;
            }
        }

        process.WaitForExit();
        process.Close();

        return dict;
    }
}
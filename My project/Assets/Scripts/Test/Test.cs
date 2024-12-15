using UnityEngine;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text.RegularExpressions;
using System.IO;
using System.Text;

public static class TestStatus 
{
    public const int Timeout = -1;
    public const int Failed = 0;
    public const int Succeeded = 1;
    public const int EndOfDepth = 2;
}

public struct TestInfo 
{
    public int Status;
    public string LastMove;
    public KeyValuePair<int, int> CountForLog;
    public int TotalCount;
    public TestInfo(int status, int totalCount, KeyValuePair<int, int> countForLog, string lastMove) 
    {
        Status = status;
        TotalCount = totalCount;
        CountForLog = countForLog;
        LastMove = lastMove;
    }
}

public class Test
{   
    // タイムアウトミリ時間
    private static int timeoutMilliseconds = 60000; // 1min

    public static List<KeyValuePair<string, int>> TestCaseReader() 
    {
        List<KeyValuePair<string, int>> testcases = new List<KeyValuePair<string, int>> ();

        string filePath = @"Assets\Scripts\Test\testcase.txt";
        if (!File.Exists(filePath)) 
        {
            Logger.Log("Testcase file not found");
            return null;
        }

        StreamReader sr = new StreamReader(filePath, Encoding.GetEncoding("Shift_JIS"));
        while (sr.Peek() != -1)
        {
            string testcase = sr.ReadLine();
            string fenString = testcase.Split(':')[1];
            int depth = int.Parse(testcase.Split(':')[0]);

            testcases.Add(new KeyValuePair<string, int> (fenString, depth));
        }
        return testcases;
    }
    
    // テスト実行関数
    public static void MoveCountTest(string fen, int depth)
    {   
        Board.LoadPosition(fen);
        Board.RenderAll();

        Dictionary<string, int> dict = Stockfish(fen, depth);

        Stopwatch stopwatch = Stopwatch.StartNew();
        TestInfo info = CountMove(depth, depth, dict, stopwatch);
        stopwatch.Stop();

        // ログ出力
        switch (info.Status) 
        {
            case TestStatus.Failed:
                Logger.Log($"Test position: {fen}");
                Logger.Warn($"Test Failed | depth: {depth} | move: {info.LastMove} | expected: {info.CountForLog.Key} | got: {info.CountForLog.Value}");
                break;
            case TestStatus.Timeout:
                Logger.Log($"Test position: {fen}");
                Logger.Warn($"Test Timeout | depth: {depth} | move: {info.LastMove}");
                break;
            case TestStatus.Succeeded:
                Logger.Log($"Test Succeeded | depth: {depth} | totalCount: {info.TotalCount} | time: {stopwatch.ElapsedMilliseconds} [ms]");
                break;
        }
    }

    // 特定のテストケース実行再帰関数
    static TestInfo CountMove(int depth, int testingDepth, Dictionary<string, int> dict, Stopwatch stopwatch) 
    {
        if (depth == 0) 
        {
            return new TestInfo(TestStatus.EndOfDepth, 1, new KeyValuePair<int, int>(0, 0), "");
        }

        List<Move> moves = MoveGenerator.GenerateMoves();
        int numPositions = 0;

        foreach (Move move in moves) 
        {
            Board.MakeMove(move, inSearch: true);
            TestInfo i = CountMove(depth - 1, testingDepth, dict, stopwatch);
            Board.UnmakeMove(move, inSearch: true);

            if (depth == testingDepth) 
            {
                string moveString = Utility.FromMoveToString(move);
                
                // 間違っていた場合は強制終了
                if (!dict.TryGetValue(moveString, out int expectedCount) || expectedCount != i.TotalCount) 
                {
                    return new TestInfo(TestStatus.Failed, numPositions, new KeyValuePair<int, int>(expectedCount, i.TotalCount), moveString);
                }

                // タイムアウトチェック
                if (stopwatch.ElapsedMilliseconds > timeoutMilliseconds)
                {
                    return new TestInfo(TestStatus.Timeout, numPositions, new KeyValuePair<int, int>(0, 0), moveString); // タイムアウト時にエラーを示す値を返す
                }
            }

            numPositions += i.TotalCount;
        }
        return new TestInfo(TestStatus.Succeeded, numPositions, new KeyValuePair<int, int>(0, 0), "");
    }

    // Stockfishを実行し、手数データを取得する
    static Dictionary<string, int> Stockfish(string fen, int depth) 
    {
        var process = new Process
        {
            StartInfo = new ProcessStartInfo
            {
                //FileName = "C:\\Users\\PC_User\\Downloads\\stockfish-windows-x86-64-avx2\\stockfish\\stockfish-windows-x86-64-avx2.exe",
                FileName = "C:\\Users\\81704\\Downloads\\stockfish-windows-x86-64-avx2\\stockfish\\stockfish-windows-x86-64-avx2.exe",
                RedirectStandardInput = true,
                RedirectStandardOutput = true,
                UseShellExecute = false,
                CreateNoWindow = true
            }
        };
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
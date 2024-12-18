using System.Collections.Generic;
using System.Diagnostics;
using System.Text.RegularExpressions;

public class Stockfish
{
    const string PathToStockfish = "C:\\Users\\81704\\Downloads\\stockfish-windows-x86-64-avx2\\stockfish\\stockfish-windows-x86-64-avx2.exe";
    //const string PathToStockfish = "C:\\Users\\PC_User\\Downloads\\stockfish-windows-x86-64-avx2\\stockfish\\stockfish-windows-x86-64-avx2.exe";
    
    
    // Stockfishを実行し、手数データを取得する
    public static Dictionary<string, int> CountData(string fen, int depth) 
    {
        var process = new Process
        {
            StartInfo = new ProcessStartInfo
            {
                FileName = PathToStockfish,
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

    public static (string bestMove, int evaluation) GenerateNextMove(string fen, int elo, int searchTime)
    {
        var process = new Process
        {
            StartInfo = new ProcessStartInfo
            {
                FileName = PathToStockfish,
                RedirectStandardInput = true,
                RedirectStandardOutput = true,
                UseShellExecute = false,
                CreateNoWindow = true
            }
        };

        process.Start();

        string bestMove = null;
        int evaluation = 0;

        using (var writer = process.StandardInput)
        using (var reader = process.StandardOutput)
        {
            if (writer.BaseStream.CanWrite)
            {
                writer.WriteLine("setoption name UCI_LimitStrength value true");
                writer.WriteLine($"setoption name UCI_Elo value {elo}");
                writer.WriteLine($"position fen {fen}");
                writer.WriteLine($"go movetime {searchTime}");
            }

            var bestMoveRegex = new Regex(@"bestmove\s([a-h][1-8][a-h][1-8][qrbn]?)");
            var evaluationRegex = new Regex(@"score (cp|mate) (-?\d+)");

            string output;
            while ((output = reader.ReadLine()) != null)
            {   
                var evaluationMatch = evaluationRegex.Match(output);
                if (evaluationMatch.Success)
                {
                    var type = evaluationMatch.Groups[1].Value;
                    var value = int.Parse(evaluationMatch.Groups[2].Value);

                    evaluation = type == "cp" ? value : (value > 0 ? 100000 - value : -100000 - value);
                }

                var bestMoveMatch = bestMoveRegex.Match(output);
                if (bestMoveMatch.Success)
                {
                    bestMove = bestMoveMatch.Groups[1].Value;
                    break;
                }
            }
        }

        process.WaitForExit();
        process.Close();

        return (bestMove, evaluation);
    }
}
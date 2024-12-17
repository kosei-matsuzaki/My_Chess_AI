using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEditor.Experimental.GraphView;

public static class TranspositionTable
{
    private static Entry[] transPositionTable;
    private static HashSet<ulong> entryKeys;
    private readonly static ulong count;
    private static ulong Key
    {
        get
        {
            return Board.CurrentGameState.zobristKey % count;
        }
    }

    public const int ExactFlag = 0;
    public const int UpperBoundFlag = 1;
    public const int LowerBoundFlag = 2;

    public struct Entry
    {
        public ulong ZobristKey;
        public int Depth;
        public int Value;
        public int Flag;
        public Move BestMove;
    }

    static TranspositionTable()
    {
        const int sizeMB = 64;
        int sizeBytes = sizeMB * 1024 * 1024;
        int ttEntrySizeBytes = Marshal.SizeOf<Entry>();
        int numEntries = sizeBytes / ttEntrySizeBytes;
        
        transPositionTable = new Entry[numEntries];
        count = (ulong)numEntries;

        entryKeys = new HashSet<ulong> ();
    }

    public static void Initialize() 
    {
        for (int i = 0; i < transPositionTable.Length; i++)
        {
            transPositionTable[i] = new Entry();
        }
        entryKeys.Clear();
    }
    
    static int CorrectMateScoreForStorage(int score, int plyFromRoot)
    {
        if (Evaluation.IsMateScore(score))
        {
            int sign = System.Math.Sign(score);
            return (score * sign + plyFromRoot) * sign;
        }
        return score;
    }

    static int CorrectRetrievedMateScore(int score, int plyFromRoot)
    {
        if (Evaluation.IsMateScore(score))
        {
            int sign = System.Math.Sign(score);
            return (score * sign - plyFromRoot) * sign;
        }
        return score;
    }

    public static void StoreEvaluation(int depth, int plyFromRoot, int value, int flag, Move move)
    {
        entryKeys.Add(Key);

        // 新規登録または置き換えの実行
        transPositionTable[Key] = new Entry
        {
            ZobristKey = Board.ZobristKey,
            Depth = depth,
            Value = CorrectMateScoreForStorage(value, plyFromRoot),
            Flag = flag,
            BestMove = move
        };
    }

    public static bool TryLookUpEvaluation(int depth, int plyFromRoot, int alpha, int beta, out int eval)
    {
        eval = 0;
        Entry entry = transPositionTable[Key];

        if (depth > entry.Depth || entry.ZobristKey != Board.ZobristKey)
        {
            return false;
        }

        switch (entry.Flag)
        {
            case ExactFlag:
                eval = CorrectRetrievedMateScore(entry.Value, plyFromRoot);
                return true;
            case UpperBoundFlag:
                if (entry.Value <= alpha)
                {
                    eval = CorrectRetrievedMateScore(entry.Value, plyFromRoot);
                    return true;
                }
                break;
            case LowerBoundFlag:
                if (entry.Value >= beta)
                {
                    eval = CorrectRetrievedMateScore(entry.Value, plyFromRoot);
                    return true;
                }
                break;
        }

        return false;
    }

    public static double GetOccupancyRate()
    {
        return (double)entryKeys.Count / count;
    }
}
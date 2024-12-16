using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEditor.Experimental.GraphView;

public static class TranspositionTable
{
    private static Entry[] transPositionTable;
    private static HashSet<int> entryKeys;

    public const int ExactFlag = 0;
    public const int UpperBoundFlag = 1;
    public const int LowerBoundFlag = 2;
    public const int CheckmateFlag = 3;

    public struct Entry
    {
        public ulong ZobristKey;
        public int Depth;
        public int PlyFromRoot;
        public int Value;
        public int Flag;
        public Move BestMove;
    }

    public static void Initialize() 
    {
        const int sizeMB = 64;
        int sizeBytes = sizeMB * 1024 * 1024;
        int ttEntrySizeBytes = Marshal.SizeOf<Entry>();
        int numEntries = sizeBytes / ttEntrySizeBytes;
        
        transPositionTable = new Entry[numEntries];

        entryKeys = new HashSet<int> ();
    }

    public static void UpdateGeneration()
    {
        foreach(int key in entryKeys)
        {
            transPositionTable[key].Depth -= 3;
        }
    }

    public static void StoreEvaluation(int depth, int plyFromRoot, int value, int flag, Move move)
    {
        int entryKey = (int)(Board.ZobristKey % (ulong)transPositionTable.Length);

        // チェックメイトフラグの更新
        if (flag == ExactFlag && value >= Evaluation.CheckmateValueThreshold - plyFromRoot)
        {
            flag = CheckmateFlag;
        }

        // 既に存在する局面
        if (transPositionTable[entryKey].ZobristKey == Board.ZobristKey)
        {   
            if (depth < transPositionTable[entryKey].Depth)
                return;
            
            if (transPositionTable[entryKey].Flag == CheckmateFlag && value <= transPositionTable[entryKey].Value)
                return;
        }
        else
            entryKeys.Add(entryKey);

        // 新規登録または置き換えの実行
        transPositionTable[entryKey] = new Entry
        {
            ZobristKey = Board.ZobristKey,
            Depth = depth,
            PlyFromRoot = plyFromRoot,
            Value = value,
            Flag = flag,
            BestMove = move
        };
    }

    public static bool TryLookUpEvaluation(int depth, int plyFromRoot, int alpha, int beta, out int eval)
    {
        eval = 0;
        int entryKey = (int)(Board.ZobristKey % (ulong)transPositionTable.Length);

        if (transPositionTable[entryKey].ZobristKey != Board.ZobristKey)
        {
            return false;
        }

        Entry storedEntry = transPositionTable[entryKey];

        if (depth > storedEntry.Depth)
        {
            return false;
        }

        if (storedEntry.Flag == ExactFlag)
        {
            eval = storedEntry.Value;
            return true;
        }
        else if (storedEntry.Flag == UpperBoundFlag)
        {
            if (storedEntry.Value <= alpha)
            {
                eval = storedEntry.Value;
                return true;
            }
        }
        else if (storedEntry.Flag == LowerBoundFlag)
        {
            if (storedEntry.Value >= beta)
            {
                eval = storedEntry.Value;
                return true;
            }
        }

        return false;
    }

    public static double GetOccupancyRate()
    {
        return (double)entryKeys.Count / transPositionTable.Length;
    }
}
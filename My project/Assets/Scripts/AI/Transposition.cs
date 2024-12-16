using System.Runtime.InteropServices;

public static class TranspositionTable
{
    private static Entry[] transPositionTable;
    private static int uniqueEntriesCount = 0;

    static TranspositionTable()
    {   
        const int sizeMB = 64;
        int sizeBytes = sizeMB * 1024 * 1024;
        int ttEntrySizeBytes = Marshal.SizeOf<Entry>();
        int numEntries = sizeBytes / ttEntrySizeBytes;
        
        transPositionTable = new Entry[numEntries];
    }

    public static void Initialize() 
    {
        const int sizeMB = 64;
        int sizeBytes = sizeMB * 1024 * 1024;
        int ttEntrySizeBytes = Marshal.SizeOf<Entry>();
        int numEntries = sizeBytes / ttEntrySizeBytes;
        
        transPositionTable = new Entry[numEntries];
    }


    public const int ExactFlag = 0;
    public const int UpperBoundFlag = 1;
    public const int LowerBoundFlag = 2;

    public struct Entry
    {
        public ulong ZobristKey;
        public int Depth;
        public int PlyFromRoot;
        public int Value;
        public int Flag;
        public Move BestMove;
    }

    public static void StoreEvaluation(int depth, int plyFromRoot, int value, int flag, Move move)
    {
        int entryKey = (int)(Board.ZobristKey % (ulong)transPositionTable.Length);
        if (transPositionTable[entryKey].ZobristKey != Board.ZobristKey)
        {
            uniqueEntriesCount++; // Increment if storing a unique entry
        }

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
        return (double)uniqueEntriesCount / transPositionTable.Length;
    }
}
using System;
using System.Collections.Generic;
using System.Linq;

public static class TranspositionAI
{   
    private static int DepthToSearch;
    private static Dictionary<ulong, int> TranspositionTable;
    private static Dictionary<ulong, int> TranspositionTableForCapture;

    public static Move SearchMove(int depth)
    {   
        DepthToSearch = depth;
        if (TranspositionTable == null)
        {
            TranspositionTable = new Dictionary<ulong, int>();
        }
        
        if (TranspositionTableForCapture == null)
        {
            TranspositionTableForCapture = new Dictionary<ulong, int>();
        }
        
        Move moveToMake;
        Search(DepthToSearch, int.MinValue, int.MaxValue, out moveToMake);
        return moveToMake;
        
    }

    static int Search(int depth, int alpha, int beta, out Move bestMove)
    {   
        bestMove = null;

        if (depth == 0) {
            int friendlyKingSquare = Board.PieceLists[Piece.King | BoardHelper.FriendlyColor()].Get(0);
            int opponentKingSquare = Board.PieceLists[Piece.King | BoardHelper.OpponentColor()].Get(0);
            int endgameWeight = 32 - Board.Square.Count(square => square != Piece.None);

            int eval1 = SearchAllCaptures(int.MinValue, int.MaxValue);
            int eval2 = ForchKingToCornerEndgameEval(friendlyKingSquare, opponentKingSquare, endgameWeight);
            return eval1 + eval2;
        }

        List<Move> moves = MoveGenerator.GenerateMoves();
        if (moves.Count == 0) {
            if (Board.PlayerInCheck) {
                return Evaluation.negativeInfinity + DepthToSearch - depth; // 最短のチェックメイトを目指す
            } else {
                return 0;
            }
        }

        ulong position = ZobristHashing.ComputeHash(depth);
        if (TranspositionTable.TryGetValue(position, out int value)) {
            return value;
        }

        Evaluation.OrderMoves(moves); 
        bestMove = moves[0];

        foreach (Move move in moves)
        {
            Board.MakeMove(move);
            int evaluation = -Search(depth - 1, -beta, -alpha, out _);
            Board.UnmakeMove(move);

            if (evaluation > alpha) {
                bestMove = move;
                alpha = evaluation;
            }

            if (alpha >= beta) {
                break;
            }
        }

        TranspositionTable[position] = alpha;
        return alpha;
    }

    static int SearchAllCaptures (int alpha, int beta) {
        int evaluation = Evaluation.Evaluate();

        alpha = Math.Max(alpha, evaluation);
        if (alpha >= beta) 
            return alpha;

        ulong position = ZobristHashing.ComputeHash(0);
        if (TranspositionTableForCapture.TryGetValue(position, out int value)) {
            return value;
        }

        List<Move> captureMoves = MoveGenerator.GenerateMoves(onlyGenerateCaptures : true);
        Evaluation.OrderMoves(captureMoves);

        foreach(Move captureMove in captureMoves) {
            Board.MakeMove(captureMove);
            evaluation = -SearchAllCaptures(-beta, -alpha);
            Board.UnmakeMove(captureMove);

            alpha = Math.Max(alpha, evaluation);

            if (alpha >= beta) 
                break;
        }
 
        TranspositionTableForCapture[position] = alpha;

        return alpha;
    }

    static int ForchKingToCornerEndgameEval (int friendlyKingSquare, int opponentKingSquare, float endgameWeight) {
        int evaluation = 0;

        // 相手のキングが端に行くほど良い
        int opponentKingRank = BoardHelper.Rank(opponentKingSquare);
        int opponentKingFile = BoardHelper.File(opponentKingSquare);

        int opponentKingDstToCenterFile = Math.Max(3 - opponentKingFile, opponentKingFile - 4);
        int opponentKingDstToCenterRank = Math.Max(3 - opponentKingRank, opponentKingRank - 4);
        int opponentKingDstFromCenter = opponentKingDstToCenterFile + opponentKingDstToCenterRank;
        evaluation += opponentKingDstFromCenter;

        // 自分のキングを相手のキングに近づけチェックメイト
        int friendlyKingRank = BoardHelper.Rank(friendlyKingSquare);
        int friendlyKingFile = BoardHelper.File(friendlyKingSquare);

        int dstBetweenKingsFile = Math.Abs(friendlyKingFile - opponentKingFile);
        int dstBetweenKingsRank = Math.Abs(friendlyKingRank - opponentKingRank);
        int dstBetweenKings = dstBetweenKingsFile + dstBetweenKingsRank;
        evaluation += 14 - dstBetweenKings;

        return  (int)(evaluation * 10 * endgameWeight);

    }
    
}
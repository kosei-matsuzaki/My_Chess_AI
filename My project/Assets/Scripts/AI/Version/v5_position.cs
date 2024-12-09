using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;

public static class PositionValueAI
{   
    private static int DepthToSearch;
    private static bool stopSearch;
    private static Dictionary<ulong, int> TranspositionTable;
    private static Dictionary<ulong, int> TranspositionTableForCapture;

    
    public static void SearchMove(int depth, Stopwatch stopwatch)
    {   
        DepthToSearch = depth;
        stopSearch = false;
        
        TranspositionTable = new Dictionary<ulong, int>();
        TranspositionTableForCapture = new Dictionary<ulong, int>();
        
        Move move;
        Search(stopwatch, DepthToSearch, int.MinValue + 1, int.MaxValue, out move);

        if (move != null) {
            AIExecutor.TentativeBestMove = move;
        }
    }

    static int Search(Stopwatch stopwatch, int depth, int alpha, int beta, out Move bestMove)
    {   
        if (stopSearch) {
            bestMove = null;
            return 0;
        }

        if (stopwatch.ElapsedMilliseconds > AIExecutor.SearchTime) {
            stopSearch = true;
        }

        bestMove = null;

        if (depth == 0) {
            int friendlyKingSquare = Board.PieceLists[Piece.King | BoardHelper.FriendlyColor()].Get(0);
            int opponentKingSquare = Board.PieceLists[Piece.King | BoardHelper.OpponentColor()].Get(0);
            
            int evaluation = SearchAllCaptures(int.MinValue + 1, int.MaxValue);
            if (BoardHelper.IsEndGame()) {
                evaluation += ForchKingToCornerEndgameEval(friendlyKingSquare, opponentKingSquare, BoardHelper.EndGameWeight());
            }
            return evaluation;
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
        if (TranspositionTable.TryGetValue(position, out int value) & depth != DepthToSearch) {
            return value;
        }

        Evaluation.OrderMoves(moves); 
        bestMove = moves[0];

        foreach (Move move in moves)
        {
            Board.MakeMove(move);
            int evaluation = -Search(stopwatch, depth - 1, -beta, -alpha, out _);
            Board.UnmakeMove(move);

            if (stopSearch) {
                bestMove = null;
                return 0;
            }

            if (evaluation > alpha) {
                bestMove = move;
                alpha = evaluation;
            }

            if (alpha >= beta) {
                return beta;
            }
        }

        TranspositionTable[position] = alpha;
        return alpha;
    }

    static int SearchAllCaptures (int alpha, int beta) {
        ulong position = ZobristHashing.ComputeHash(0);
        if (TranspositionTableForCapture.TryGetValue(position, out int value)) {
            return value;
        }

        int evaluation = Evaluation.EvaluateWithPosition();
        if (evaluation >= beta)
            return beta;

        alpha = Math.Max(alpha, evaluation);

        List<Move> captureMoves = MoveGenerator.GenerateMoves(onlyGenerateCaptures : true);
        Evaluation.OrderMoves(captureMoves);

        foreach(Move captureMove in captureMoves) {
            Board.MakeMove(captureMove);
            evaluation = -SearchAllCaptures(-beta, -alpha);
            Board.UnmakeMove(captureMove);
            
            if (evaluation >= beta)
                return beta;

            alpha = Math.Max(alpha, evaluation);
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
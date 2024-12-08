using System;
using System.Collections.Generic;

public static class AlphaBetaPruningAI
{
    private static int DepthToSearch;

    public static Move SearchMove(int depth)
    {   
        DepthToSearch = depth;

        Move moveToMake;
        Search(DepthToSearch, int.MinValue, int.MaxValue, out moveToMake);
        return moveToMake;
        
    }

    static int Search(int depth, int alpha, int beta, out Move bestMove)
    {   
        bestMove = null;

        if (depth == 0) {
            return Evaluation.Evaluate();
        }

        List<Move> moves = MoveGenerator.GenerateMoves();
        if (moves.Count == 0) {
            if (Board.PlayerInCheck) {
                return Evaluation.negativeInfinity + DepthToSearch - depth; // 最短のチェックメイトを目指す
            } else {
                return 0;
            }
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

        return alpha;
    }
}
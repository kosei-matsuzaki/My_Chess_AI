using System;
using System.Collections.Generic;

public static class V0
{   
    private static int searchedDepth;
    private static int searchedPosition;
    private static int transpositionFound;
    private static int bestEvaluationThisIteration;
    private static Move bestMoveThisIteration;

    public static AI.SearchInfo StartSearch()
    {   
        searchedDepth = 0;
        searchedPosition = 0;
        transpositionFound = 0;
        bestEvaluationThisIteration = 0;
        bestMoveThisIteration = Move.NullMove;

        for (int depth = 1; depth < int.MaxValue; depth++) 
        {
            int evaluation = Search(depth, 0, int.MinValue + 1, int.MaxValue);
            searchedDepth = depth;

            if (AI.SearchCancelled || evaluation >= Evaluation.CheckmateValueThreshold - depth)
                break;
        }

        return new AI.SearchInfo(bestMoveThisIteration, searchedDepth, searchedPosition, transpositionFound, bestEvaluationThisIteration);
    }

    static int Search(int depth, int plyFromRoot, int alpha, int beta)
    {   
        if (AI.SearchCancelled) 
            return 0;

        searchedPosition ++;

        if (depth == 0) 
        {
            int evaluation = SearchAllCaptures(int.MinValue + 1, int.MaxValue);
            return evaluation;
        }

        List<Move> moves = MoveGenerator.GenerateMoves();
        if (moves.Count == 0) 
        {
            if (Board.PlayerInCheck) 
                return Evaluation.CheckmatedValue + plyFromRoot; // 最短のチェックメイトを目指す

            else return 0;
        }

        Evaluation.OrderMoves(moves, Move.NullMove); 

        for (int i = 0; i < moves.Count; i++)
        {
            Board.MakeMove(moves[i], inSearch: true);
            int evaluation = -Search(depth - 1, plyFromRoot + 1, -beta, -alpha);
            Board.UnmakeMove(moves[i], inSearch: true);

            if (AI.SearchCancelled) 
                return 0;

            if (evaluation >= beta) 
                return beta;

            if (evaluation > alpha) 
            {
                alpha = evaluation;
                if (plyFromRoot == 0) 
                {
                    bestMoveThisIteration = moves[i];
                    bestEvaluationThisIteration = evaluation;
                }
            }
        }

        return alpha;
    }

    static int SearchAllCaptures (int alpha, int beta) 
    {
        int evaluation = Evaluation.EvaluateWithPosition();
        if (evaluation >= beta)
            return beta;

        alpha = Math.Max(alpha, evaluation);

        List<Move> captureMoves = MoveGenerator.GenerateMoves(onlyGenerateCaptures : true);
        Evaluation.OrderMoves(captureMoves, Move.NullMove);

        foreach(Move captureMove in captureMoves) 
        {
            Board.MakeMove(captureMove, inSearch: true);
            evaluation = -SearchAllCaptures(-beta, -alpha);
            Board.UnmakeMove(captureMove, inSearch: true);
            
            if (evaluation >= beta)
                return beta;

            alpha = Math.Max(alpha, evaluation);
        }

        return alpha;
    }

}
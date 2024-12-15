using System;
using System.Collections.Generic;

public static class V0
{   
    private static int searchedDepth = 0;
    private static int searchedPosition = 0;
    private static int transpositionFound = 0;
    private static int bestEvaluationThisIteration = 0;
    private static Move bestMoveThisIteration;

    public static SearchInfo StartSearch()
    {   
        searchedDepth = 0;
        searchedPosition = 0;
        transpositionFound = 0;
        bestEvaluationThisIteration = 0;
        bestMoveThisIteration = Move.NullMove;

        for (int depth = 1; depth < int.MaxValue; depth++) 
        {
            Search(depth, 0, int.MinValue + 1, int.MaxValue);
            searchedDepth = depth;
            if (AIExecutor.SearchCancelled) 
                break;
        }

        return new SearchInfo(searchedDepth, searchedPosition, transpositionFound, bestEvaluationThisIteration, bestMoveThisIteration);
    }

    static int Search(int depth, int plyFromRoot, int alpha, int beta)
    {   
        if (AIExecutor.SearchCancelled) 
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
                return Evaluation.negativeInfinity + plyFromRoot; // 最短のチェックメイトを目指す

            else return 0;
        }

        Evaluation.OrderMoves(moves, Move.NullMove); 

        for (int i = 0; i < moves.Count; i++)
        {
            Board.MakeMove(moves[i], inSearch: true);
            int evaluation = -Search(depth - 1, plyFromRoot + 1, -beta, -alpha);
            Board.UnmakeMove(moves[i], inSearch: true);

            if (AIExecutor.SearchCancelled) 
                return 0;

            if (evaluation > alpha) 
            {
                alpha = evaluation;
                if (plyFromRoot == 0) 
                {
                    bestMoveThisIteration = moves[i];
                    bestEvaluationThisIteration = evaluation;
                }
            }

            if (alpha >= beta) 
                return beta;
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
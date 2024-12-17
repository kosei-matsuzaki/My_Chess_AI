using System;
using System.Collections.Generic;

public static class MyAI
{   
    private const int MaxExtensions = 5;

    private static int searchedDepth;
    private static int searchedPosition;
    private static int transpositionFound;
    private static int bestEvaluationThisIteration;
    private static Move bestMoveThisIteration;

    public static AIExecutor.SearchInfo StartSearch()
    {   
        searchedDepth = 0;
        searchedPosition = 0;
        transpositionFound = 0;
        bestEvaluationThisIteration = 0;
        bestMoveThisIteration = Move.NullMove;

        for (int depth = 1; depth < int.MaxValue; depth++) 
        {
            int evaluation = Search(depth, 0, int.MinValue + 1, int.MaxValue, 0);
            searchedDepth = depth;

            if (AIExecutor.SearchCancelled || -(Evaluation.CheckmatedValue + depth - 1) < evaluation)
                break;
        }

        return new AIExecutor.SearchInfo(bestMoveThisIteration, searchedDepth, searchedPosition, transpositionFound, bestEvaluationThisIteration);
    }

    static int Search(int depth, int plyFromRoot, int alpha, int beta, int numExtensions)
    {   
        if (AIExecutor.SearchCancelled) 
        {
            return 0;
        }

        searchedPosition ++;

        if (AIExecutor.Setting.UseTranspositionTable && plyFromRoot > 0) 
        {
            if (TranspositionTable.TryLookUpEvaluation(depth, plyFromRoot, alpha, beta, out int eval)) 
            {
                transpositionFound ++;
                return eval;
            }
        }
        if (depth == 0) 
        {        
            int evaluation = SearchTrade(int.MinValue + 1, int.MaxValue);

            if (BoardHelper.IsEndGame() && AIExecutor.Setting.UseMopUpEval)
            {
                int friendlyKingSquare = Board.PieceLists[Piece.King | Board.ColorToMove][0];
                int opponentKingSquare = Board.PieceLists[Piece.King | Board.OpponentColor][0];
                evaluation += ForchKingToCornerEndgameEval(friendlyKingSquare, opponentKingSquare, BoardHelper.EndGameWeight());
            }

            return evaluation;
        }

        List<Move> moves = MoveGenerator.GenerateMoves();
        if (moves.Count == 0) 
        {
            if (Board.PlayerInCheck) 
                return Evaluation.CheckmatedValue + plyFromRoot;
            else 
                return 0;
        }

        if (AIExecutor.Setting.UseOrderingMoves)
        {   
            Move searchThisMoveFirst = plyFromRoot == 0 ? bestMoveThisIteration : Move.NullMove;
            Evaluation.OrderMoves(moves, searchThisMoveFirst);
        }

        int evalFlag = TranspositionTable.UpperBoundFlag;
        Move bestMoveInCurrentSearch = Move.NullMove;

        for (int i = 0; i < moves.Count; i++)
        {
            Board.MakeMove(moves[i], inSearch: true);

            int extension = AIExecutor.Setting.UseExternalSearch ? CalculateExtensionDepth(moves[i], numExtensions) : 0;
            int evaluation = -Search(depth - 1 + extension, plyFromRoot + 1, -beta, -alpha, numExtensions + extension);
            
            Board.UnmakeMove(moves[i], inSearch: true);

            if (AIExecutor.SearchCancelled) 
                return 0;

            if (evaluation >= beta) 
            {
                if (AIExecutor.Setting.UseTranspositionTable)
                {
                    TranspositionTable.StoreEvaluation(depth, plyFromRoot, beta, TranspositionTable.LowerBoundFlag, moves[i]);
                }
                return beta;
            }

            if (evaluation > alpha) 
            {
                alpha = evaluation;
                evalFlag = TranspositionTable.ExactFlag;
                bestMoveInCurrentSearch = moves[i];
                if (plyFromRoot == 0) 
                {
                    bestMoveThisIteration = moves[i];
                    bestEvaluationThisIteration = evaluation;
                }
            }
        }

        if (AIExecutor.Setting.UseTranspositionTable)
        {
            TranspositionTable.StoreEvaluation(depth, plyFromRoot, alpha, evalFlag, bestMoveInCurrentSearch);
        }
        return alpha;
    }

    static int CalculateExtensionDepth(Move movePlayed, int numExtensions) 
    {
        int extensions = 0;

        int movePieceType = Piece.Type(Board.Square[movePlayed.TargetSquare]);
        int targetRank = BoardHelper.Rank(movePlayed.TargetSquare);

        if (numExtensions < MaxExtensions) 
        {
            if (Board.PlayerInCheck) 
            {
                extensions = 1;
            }
            else if (movePieceType == Piece.Pawn && (targetRank == 6 || targetRank == 1))
            {
                extensions = 1;
            }
        }
        return extensions;
    }

    static int SearchTrade (int alpha, int beta) 
    {
        if (AIExecutor.SearchCancelled) 
        {
            return 0;
        }

        int evaluation = Evaluation.EvaluateWithPosition();
        if (evaluation >= beta)
            return beta;

        alpha = Math.Max(alpha, evaluation);

        List<Move> captureMoves = MoveGenerator.GenerateMoves(capturesOnly : true);

        if (AIExecutor.Setting.UseOrderingMoves)
        {
            Evaluation.OrderMoves(captureMoves, Move.NullMove);
        }

        foreach(Move captureMove in captureMoves) 
        {
            Board.MakeMove(captureMove, inSearch: true);
            evaluation = -SearchTrade(-beta, -alpha);
            Board.UnmakeMove(captureMove, inSearch: true);
            
            if (AIExecutor.SearchCancelled) 
                return 0;

            if (evaluation >= beta)
                return beta;

            alpha = Math.Max(alpha, evaluation);
        }

        return alpha;
    }

    static int ForchKingToCornerEndgameEval (int friendlyKingSquare, int opponentKingSquare, float endgameWeight) 
    {
        int evaluation = 0;

        // 相手のキングが端に行くほど良い
        int opponentKingRank = BoardHelper.Rank(opponentKingSquare);
        int opponentKingFile = BoardHelper.File(opponentKingSquare);

        int opponentKingDstToCenterFile = Math.Max(3 - opponentKingFile, opponentKingFile - 4);
        int opponentKingDstToCenterRank = Math.Max(3 - opponentKingRank, opponentKingRank - 4);
        int opponentKingDstFromCenter = opponentKingDstToCenterFile + opponentKingDstToCenterRank;
        evaluation += opponentKingDstFromCenter;

        // 自分のキングを相手のキングに近づけチェックメイト
        int dstBetweenKings = BoardHelper.ManhatanSquareDistance(friendlyKingSquare, opponentKingSquare);
        evaluation += 14 - dstBetweenKings;

        return  (int)(evaluation * 10 * endgameWeight);
    }
}
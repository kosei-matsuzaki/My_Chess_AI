using System;
using System.Collections.Generic;

public static class V2
{   
    private const int MaxExtensions = 16;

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
            Search(depth, 0, int.MinValue + 1, int.MaxValue, 0);
            searchedDepth = depth;
            if (AIExecutor.SearchCancelled) 
            {
                break;
            }
        }

        return new SearchInfo(searchedDepth, searchedPosition, transpositionFound, bestEvaluationThisIteration, bestMoveThisIteration);
    }

    static int Search(int depth, int plyFromRoot, int alpha, int beta, int numExtensions)
    {   
        if (AIExecutor.SearchCancelled) 
        {
            return 0;
        }

        searchedPosition ++;

        if (plyFromRoot > 0) 
        {
            if (TranspositionTable.TryLookUpEvaluation(depth, plyFromRoot, alpha, beta, out int eval)) 
            {
                transpositionFound ++;
                return eval;
            }
        }
        if (depth == 0) 
        {
            int friendlyKingSquare = Board.PieceLists[Piece.King | Board.ColorToMove][0];
            int opponentKingSquare = Board.PieceLists[Piece.King | Board.OpponentColor][0];
            
            int evaluation = SearchAllCaptures(int.MinValue + 1, int.MaxValue);
            if (BoardHelper.IsEndGame())
                evaluation += ForchKingToCornerEndgameEval(friendlyKingSquare, opponentKingSquare, BoardHelper.EndGameWeight());

            return evaluation;
        }

        List<Move> moves = MoveGenerator.GenerateMoves();
        if (moves.Count == 0) 
        {
            if (Board.PlayerInCheck) 
            {
                return Evaluation.negativeInfinity + plyFromRoot; // 最短のチェックメイトを目指す
            } 
            else 
                return 0;
        }


        Move searchThisMoveFirst = plyFromRoot == 0 ? bestMoveThisIteration : Move.NullMove;
        Evaluation.OrderMoves(moves, searchThisMoveFirst); 

        int evalFlag = TranspositionTable.UpperBoundFlag;
        Move bestMoveInCurrentSearch = Move.NullMove;

        for (int i = 0; i < moves.Count; i++)
        {
            Board.MakeMove(moves[i], inSearch: true);
            int extension = CalculateExtensionDepth(moves[i], numExtensions);
            int evaluation = -Search(depth - 1 + extension, plyFromRoot + 1, -beta, -alpha, numExtensions + extension);
            Board.UnmakeMove(moves[i], inSearch: true);

            if (AIExecutor.SearchCancelled) 
            {
                return 0;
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

            if (alpha >= beta) 
            {
                TranspositionTable.StoreEvaluation(depth, plyFromRoot, beta, TranspositionTable.LowerBoundFlag, moves[i]);
                return beta;
            }
        }

        TranspositionTable.StoreEvaluation(depth, plyFromRoot, alpha, evalFlag, bestMoveInCurrentSearch);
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
        int friendlyKingRank = BoardHelper.Rank(friendlyKingSquare);
        int friendlyKingFile = BoardHelper.File(friendlyKingSquare);

        int dstBetweenKingsFile = Math.Abs(friendlyKingFile - opponentKingFile);
        int dstBetweenKingsRank = Math.Abs(friendlyKingRank - opponentKingRank);
        int dstBetweenKings = dstBetweenKingsFile + dstBetweenKingsRank;
        evaluation += 14 - dstBetweenKings;

        return  (int)(evaluation * 10 * endgameWeight);

    }
    
}
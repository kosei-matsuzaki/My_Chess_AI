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
        
        // 探索時間終了まで探索
        for (int depth = 1; depth < int.MaxValue; depth++) 
        {
            Search(depth, 0, Evaluation.NegativeInfinity, Evaluation.PositiveInfinity, 0);
            searchedDepth = depth;

            if (AIExecutor.SearchCancelled)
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

        if (plyFromRoot > 0)
        {
            // 引き分け
            if (Board.IsDraw || Board.FiftyMoveRuleCount >= 100) 
            {
                return 0;
            }

            // チェックメイトの手順が既知であるため探索不要
            alpha = Math.Max(alpha, -Evaluation.CheckmateValue + plyFromRoot);
            beta = Math.Min(beta, Evaluation.CheckmateValue - plyFromRoot);
            if (alpha >= beta)
            {
                return alpha;
            }

            // 置換表への登録
            if (AIExecutor.Setting.UseTranspositionTable) 
            {
                if (TranspositionTable.TryLookUpEvaluation(depth, plyFromRoot, alpha, beta, out int eval)) 
                {
                    transpositionFound ++;
                    return eval;
                }
            }
        }


        if (depth == 0) 
        {   
            // 駒交換による評価
            int evaluation = SearchTrade(Evaluation.NegativeInfinity, Evaluation.PositiveInfinity);

            if (AIExecutor.Setting.UseMopUpEval)
            {
                evaluation += Evaluation.MopUpEval();
            }

            return evaluation;
        }

        List<Move> moves = MoveGenerator.GenerateMoves();

        // チェックメイトまたはステイルメイト
        if (moves.Count == 0) 
        {
            if (Board.PlayerInCheck) 
            {
                int mateScore = Evaluation.CheckmateValue - plyFromRoot;
                return -mateScore;
            }
            else {
                return 0;
            }
        }

        if (AIExecutor.Setting.UseOrderingMoves)
        {   
            Move searchThisMoveFirst = plyFromRoot == 0 ? bestMoveThisIteration : Move.NullMove;
            MoveOrderer.OrderMoves(moves, searchThisMoveFirst);
        }

        int evalFlag = TranspositionTable.UpperBoundFlag;
        Move bestMoveInCurrentSearch = Move.NullMove;

        for (int i = 0; i < moves.Count; i++)
        {
            Board.MakeMove(moves[i], inSearch: true);

            int extension = AIExecutor.Setting.UseSearchExtension ? CalculateExtensionDepth(moves[i], numExtensions) : 0;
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

        int evaluation = Evaluation.PosistionEval();
        if (evaluation >= beta)
            return beta;

        alpha = Math.Max(alpha, evaluation);

        List<Move> captureMoves = MoveGenerator.GenerateMoves(capturesOnly : true);

        if (AIExecutor.Setting.UseOrderingMoves)
        {
            MoveOrderer.OrderMoves(captureMoves, Move.NullMove);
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
}
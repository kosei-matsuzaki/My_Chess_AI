using System;
using System.Collections.Generic;

public static class Evaluation 
{
    public const int PawnValue = 100;
    public const int KnightValue = 320;
    public const int BishopValue = 330;
    public const int RookValue = 500;
    public const int QueenValue = 900;
    public const int KingValue = 20000;

    public static readonly int[,] PawnMiddleGamePositionScoreTable = 
    {
        {  0,  0,  0,  0,  0,  0,  0,  0 },
        { 50, 50, 50, 50, 50, 50, 50, 50 },
        { 10, 10, 20, 30, 30, 20, 10, 10 },
        {  5,  5, 10, 25, 25, 10,  5,  5 },
        {  0,  0,  0, 20, 20,  0,  0,  0 },
        {  5, -5, -10,  0,  0, -10, -5,  5 },
        {  5, 10, 10, -20, -20, 10, 10,  5 },
        {  0,  0,  0,  0,  0,  0,  0,  0 }
    };

    public static readonly int[,] PawnEndGamePositionScoreTable =
    {
        {  0,  0,  0,  0,  0,  0,  0,  0 },
        { 80, 80, 80, 80, 80, 80, 80, 80 },
        { 50, 50, 50, 50, 50, 50, 50, 50 },
        { 30, 30, 30, 30, 30, 30, 30, 30 },
        { 20, 20, 20, 20, 20, 20, 20, 20 },
        { 10, 10, 10, 10, 10, 10, 10, 10 },
        {  5,  5,  5,  5,  5,  5,  5,  5 },
        {  0,  0,  0,  0,  0,  0,  0,  0 }
    };

    public static readonly int[,] KnightPositionScoreTable = 
    {
        { -50, -40, -30, -30, -30, -30, -40, -50 },
        { -40, -20,   0,   0,   0,   0, -20, -40 },
        { -30,   0,  10,  15,  15,  10,   0, -30 },
        { -30,   5,  15,  20,  20,  15,   5, -30 },
        { -30,   0,  15,  20,  20,  15,   0, -30 },
        { -30,   5,  10,  15,  15,  10,   5, -30 },
        { -40, -20,   0,   5,   5,   0, -20, -40 },
        { -50, -40, -30, -30, -30, -30, -40, -50 }
    };

    public static readonly int[,] BishopPositionScoreTable = 
    {
        { -20, -10, -10, -10, -10, -10, -10, -20 },
        { -10,   0,   0,   0,   0,   0,   0, -10 },
        { -10,   0,   5,  10,  10,   5,   0, -10 },
        { -10,   5,   5,  10,  10,   5,   5, -10 },
        { -10,   0,  10,  10,  10,  10,   0, -10 },
        { -10,  10,  10,  10,  10,  10,  10, -10 },
        { -10,   5,   0,   0,   0,   0,   5, -10 },
        { -20, -10, -10, -10, -10, -10, -10, -20 }
    };

    public static readonly int[,] RookPositionScoreTable = 
    {
        {  0,  0,  0,  0,  0,  0,  0,  0 },
        {  5, 10, 10, 10, 10, 10, 10,  5 },
        { -5,  0,  0,  0,  0,  0,  0, -5 },
        { -5,  0,  0,  0,  0,  0,  0, -5 },
        { -5,  0,  0,  0,  0,  0,  0, -5 },
        { -5,  0,  0,  0,  0,  0,  0, -5 },
        { -5,  0,  0,  0,  0,  0,  0, -5 },
        {  0,  0,  0,  5,  5,  0,  0,  0 }
    };

    public static readonly int[,] QueenPositionScoreTable = 
    {
        { -20, -10, -10,  -5,  -5, -10, -10, -20 },
        { -10,   0,   0,   0,   0,   0,   0, -10 },
        { -10,   0,   5,   5,   5,   5,   0, -10 },
        {  -5,   0,   5,   5,   5,   5,   0,  -5 },
        {   0,   0,   5,   5,   5,   5,   0,  -5 },
        { -10,   5,   5,   5,   5,   5,   0, -10 },
        { -10,   0,   5,   0,   0,   0,   0, -10 },
        { -20, -10, -10,  -5,  -5, -10, -10, -20 }
    };

    public static readonly int[,] KingMiddleGamePositionScoreTable = 
    {
        { -30, -40, -40, -50, -50, -40, -40, -30 },
        { -30, -40, -40, -50, -50, -40, -40, -30 },
        { -30, -40, -40, -50, -50, -40, -40, -30 },
        { -30, -40, -40, -50, -50, -40, -40, -30 },
        { -20, -30, -30, -40, -40, -30, -30, -20 },
        { -10, -20, -20, -20, -20, -20, -20, -10 },
        {  20,  20,   0,   0,   0,   0,  20,  20 },
        {  20,  30,  10,   0,   0,  10,  30,  20 }
    };

    public static readonly int[,] KingEndGamePositionScoreTable = 
    {
        { -50, -40, -30, -20, -20, -30, -40, -50 },
        { -30, -20, -10,   0,   0, -10, -20, -30 },
        { -30, -10,  20,  30,  30,  20, -10, -30 },
        { -30, -10,  30,  40,  40,  30, -10, -30 },
        { -30, -10,  30,  40,  40,  30, -10, -30 },
        { -30, -10,  20,  30,  30,  20, -10, -30 },
        { -30, -30,   0,   0,   0,   0, -30, -30 },
        { -50, -30, -30, -30, -30, -30, -30, -50 }
    };


    public const int Add = 1;
    public const int Delete = -1;
    public const int CheckmateValue = 100000;
    public const int PositiveInfinity = 9999999;
    public const int NegativeInfinity = -PositiveInfinity;

    public static bool IsMateScore(int score)
    {
        if (score == int.MinValue)
        {
            return false;
        }
        const int maxMateDepth = 1000;
        return Math.Abs(score) > CheckmateValue - maxMateDepth;
    }

    public static int PosistionEval() 
    {
        int evaluation = Board.EvaluationValue[Board.WhiteIndex] - Board.EvaluationValue[Board.BlackIndex];

        int perspective = Board.IsWhiteToMove ? 1 : -1;
        return evaluation * perspective;
    }

    public static int MopUpEval () 
    {
        int evaluation = 0;
        if (BoardHelper.EndGameTransitionRate < 0.7)
        {
            return evaluation;
        }

        int friendlyKingSquare = Board.PieceLists[Piece.King | Board.ColorToMove][0];
        int opponentKingSquare = Board.PieceLists[Piece.King | Board.OpponentColor][0];

        // 相手のキングが端に行くほど良い
        evaluation += BoardHelper.ManhatanDistanceFromCenter(opponentKingSquare) * 2;

        // 自分のキングを相手のキングに近づけチェックメイト
        int dstBetweenKings = BoardHelper.ManhatanDistanceBetweenSquares(friendlyKingSquare, opponentKingSquare);
        evaluation += 14 - dstBetweenKings;

        return  (int)(evaluation * 300 * BoardHelper.EndGameTransitionRate);
    }

    public static void UpdateEvaluationValue(int square, int pieceType, int color, int changeType) 
    {
        int colorIndex = Piece.IsColor(color, Piece.White) ? Board.WhiteIndex : Board.BlackIndex;
        int file = BoardHelper.File(square);
        int rank = BoardHelper.Rank(square);
        int tableRank = Piece.IsColor(color, Piece.White) ? 7 - rank : rank;

        switch(Piece.Type(pieceType)) 
        {
            case Piece.Pawn:
                if (AIExecutor.Setting.UseEndgameTransitionEval)
                {
                    int pawnPositionScore = (int)(PawnMiddleGamePositionScoreTable[tableRank, file] * (1 - BoardHelper.EndGameTransitionRate) + PawnEndGamePositionScoreTable[tableRank, file] * BoardHelper.EndGameTransitionRate);
                    Board.EvaluationValue[colorIndex] += (PawnValue + pawnPositionScore) * changeType;
                }
                else 
                {
                    if (BoardHelper.EndGameTransitionRate > 0.7)
                        Board.EvaluationValue[colorIndex] += (PawnValue + PawnEndGamePositionScoreTable[tableRank, file]) * changeType;
                    else
                        Board.EvaluationValue[colorIndex] += (PawnValue + PawnMiddleGamePositionScoreTable[tableRank, file]) * changeType;
                }
                break;
            case Piece.Knight:
                Board.EvaluationValue[colorIndex] += (KnightValue + KnightPositionScoreTable[tableRank, file]) * changeType;
                break;
            case Piece.Bishop:
                Board.EvaluationValue[colorIndex] += (BishopValue + BishopPositionScoreTable[tableRank, file]) * changeType;
                break;
            case Piece.Rook:
                Board.EvaluationValue[colorIndex] += (RookValue + RookPositionScoreTable[tableRank, file]) * changeType;
                break;
            case Piece.Queen:
                Board.EvaluationValue[colorIndex] += (QueenValue + QueenPositionScoreTable[tableRank, file]) * changeType;
                break;
            case Piece.King:
                if (AIExecutor.Setting.UseEndgameTransitionEval)
                {
                    int kingPositionScore = (int)(KingMiddleGamePositionScoreTable[tableRank, file] * (1 - BoardHelper.EndGameTransitionRate) + KingEndGamePositionScoreTable[tableRank, file] * BoardHelper.EndGameTransitionRate);
                    Board.EvaluationValue[colorIndex] += (KingValue + kingPositionScore) * changeType;
                }
                else 
                {
                    if (BoardHelper.EndGameTransitionRate > 0.7)
                        Board.EvaluationValue[colorIndex] += (KingValue + KingEndGamePositionScoreTable[tableRank, file]) * changeType;
                    else 
                        Board.EvaluationValue[colorIndex] += (KingValue + KingMiddleGamePositionScoreTable[tableRank, file]) * changeType;
                }
                break;
            default:
                break;
        }
    }

}
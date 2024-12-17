using System.Collections.Generic;

public static class Evaluation 
{
    const int pawnValue = 100;
    const int knightValue = 320;
    const int bishopValue = 330;
    const int rookValue = 500;
    const int queenValue = 900;
    const int kingValue = 20000;

    static readonly int[,] pawnMiddleGamePositionScoreTable = 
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

    static readonly int[,] pawnEndGamePositionScoreTable =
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

    static readonly int[,] knightPositionScoreTable = 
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

    static readonly int[,] bishopPositionScoreTable = 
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

    static readonly int[,] rookPositionScoreTable = 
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

    static readonly int[,] queenPositionScoreTable = 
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

    static readonly int[,] kingMiddleGamePositionScoreTable = 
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

    static readonly int[,] kingEndGamePositionScoreTable = 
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
    public const int CheckmatedValue = int.MinValue + 1;

    public static int EvaluateWithPosition() 
    {
        int evaluation = Board.EvaluationValue[Board.WhiteIndex] - Board.EvaluationValue[Board.BlackIndex];

        int perspective = Board.IsWhiteToMove ? 1 : -1;
        return evaluation * perspective;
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
                    int pawnPositionScore = (int)(pawnMiddleGamePositionScoreTable[tableRank, file] * (1 - BoardHelper.EndGameTransitionRate) + pawnEndGamePositionScoreTable[tableRank, file] * BoardHelper.EndGameTransitionRate);
                    Board.EvaluationValue[colorIndex] += (pawnValue + pawnPositionScore) * changeType;
                }
                else 
                {
                    Board.EvaluationValue[colorIndex] += (pawnValue + pawnMiddleGamePositionScoreTable[tableRank, file]) * changeType;
                }
                break;
            case Piece.Knight:
                Board.EvaluationValue[colorIndex] += (knightValue + knightPositionScoreTable[tableRank, file]) * changeType;
                break;
            case Piece.Bishop:
                Board.EvaluationValue[colorIndex] += (bishopValue + bishopPositionScoreTable[tableRank, file]) * changeType;
                break;
            case Piece.Rook:
                Board.EvaluationValue[colorIndex] += (rookValue + rookPositionScoreTable[tableRank, file]) * changeType;
                break;
            case Piece.Queen:
                Board.EvaluationValue[colorIndex] += (queenValue + queenPositionScoreTable[tableRank, file]) * changeType;
                break;
            case Piece.King:
                if (AIExecutor.Setting.UseEndgameTransitionEval)
                {
                    int kingPositionScore = (int)(kingMiddleGamePositionScoreTable[tableRank, file] * (1 - BoardHelper.EndGameTransitionRate) + kingEndGamePositionScoreTable[tableRank, file] * BoardHelper.EndGameTransitionRate);
                    Board.EvaluationValue[colorIndex] += (kingValue + kingPositionScore) * changeType;
                }
                else 
                {
                    if (BoardHelper.IsEndGame())
                        Board.EvaluationValue[colorIndex] += (kingValue + kingEndGamePositionScoreTable[tableRank, file]) * changeType;
                    else 
                        Board.EvaluationValue[colorIndex] += (kingValue + kingMiddleGamePositionScoreTable[tableRank, file]) * changeType;
                }
                break;
            default:
                break;
        }
    }

    static int GetPieceValue(int pieceType) 
    {
        switch(pieceType){
            case Piece.Pawn: return pawnValue;
            case Piece.Knight: return knightValue;
            case Piece.Bishop: return bishopValue;
            case Piece.Rook: return rookValue;
            case Piece.Queen: return queenValue;
            case Piece.King: return kingValue;
            default: return 0;
        }
    }

    static int GetPositionScoreDiff(int color, int pieceType, int startSquare, int targetSquare) 
    {
        int startFile = BoardHelper.File(startSquare);
        int startRank = BoardHelper.Rank(startSquare);
        int startTableRank = Piece.IsColor(color, Piece.White) ? 7 - startRank : startRank;

        int targetFile = BoardHelper.File(targetSquare);
        int targetRank = BoardHelper.Rank(targetSquare);
        int targetTableRank = Piece.IsColor(color, Piece.White) ? 7 - targetRank : targetRank;

        switch(Piece.Type(pieceType)) 
        {
            case Piece.Pawn:
                return pawnMiddleGamePositionScoreTable[targetTableRank, targetFile] - pawnMiddleGamePositionScoreTable[startTableRank, startFile];
            case Piece.Knight:
                return knightPositionScoreTable[targetTableRank, targetFile] - knightPositionScoreTable[startTableRank, startFile];
            case Piece.Bishop:
                return bishopPositionScoreTable[targetTableRank, targetFile] - bishopPositionScoreTable[startTableRank, startFile];
            case Piece.Rook:
                return rookPositionScoreTable[targetTableRank, targetFile] - rookPositionScoreTable[startTableRank, startFile];
            case Piece.Queen:
                return queenPositionScoreTable[targetTableRank, targetFile] - queenPositionScoreTable[startTableRank, startFile];
            case Piece.King:
                if (BoardHelper.IsEndGame())
                    return kingEndGamePositionScoreTable[targetTableRank, targetFile] - kingEndGamePositionScoreTable[startTableRank, startFile];
                else 
                    return kingMiddleGamePositionScoreTable[targetTableRank, targetFile] - kingMiddleGamePositionScoreTable[startTableRank, startFile];
            default:
                break;
        }
        
        return 0;
    }

    public static void OrderMoves(List<Move> moves, Move firstMoveToSearch)
    {
        List<(Move move, int score)> scoredMoves = new List<(Move move, int score)>(moves.Count);

        foreach (Move move in moves)
        {
            int moveScoreGuess = 0;
            int movePieceType = Piece.Type(Board.Square[move.StartSquare]);
            int capturePieceType = Piece.Type(Board.Square[move.TargetSquare]);

            if (Move.SameMove(move, firstMoveToSearch))
            {
                scoredMoves.Add((move, int.MaxValue));
                continue;
            }

            if (capturePieceType != Piece.None)
            {
                moveScoreGuess = 10 * GetPieceValue(capturePieceType) - GetPieceValue(movePieceType);
            }

            if (move.IsPromotion)
            {
                moveScoreGuess += GetPieceValue(move.PromotionPieceType);
            }

            if (Board.OpponentAttackingSquaresByPawns.Contains(move.TargetSquare))
            {
                moveScoreGuess -= GetPieceValue(movePieceType);
            }

            moveScoreGuess += GetPositionScoreDiff(Board.ColorToMove, movePieceType, move.StartSquare, move.TargetSquare);

            scoredMoves.Add((move, moveScoreGuess));
        }

        scoredMoves.Sort((a, b) => b.score.CompareTo(a.score));

        for (int i = 0; i < moves.Count; i++)
        {
            moves[i] = scoredMoves[i].move;
        }
    }

}
using System.Collections.Generic;

public static class MoveOrderer
{
    static int GetPieceValue(int pieceType) 
    {
        switch(pieceType){
            case Piece.Pawn: return Evaluation.PawnValue;
            case Piece.Knight: return Evaluation.KnightValue;
            case Piece.Bishop: return Evaluation.BishopValue;
            case Piece.Rook: return Evaluation.RookValue;
            case Piece.Queen: return Evaluation.QueenValue;
            case Piece.King: return Evaluation.KingValue;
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
                if (BoardHelper.EndGameTransitionRate > 0.7)
                    return Evaluation.PawnEndGamePositionScoreTable[targetTableRank, targetFile] - Evaluation.PawnEndGamePositionScoreTable[startTableRank, startFile];
                else
                    return Evaluation.PawnMiddleGamePositionScoreTable[targetTableRank, targetFile] - Evaluation.PawnMiddleGamePositionScoreTable[startTableRank, startFile];
            case Piece.Knight:
                return Evaluation.KnightPositionScoreTable[targetTableRank, targetFile] - Evaluation.KnightPositionScoreTable[startTableRank, startFile];
            case Piece.Bishop:
                return Evaluation.BishopPositionScoreTable[targetTableRank, targetFile] - Evaluation.BishopPositionScoreTable[startTableRank, startFile];
            case Piece.Rook:
                return Evaluation.RookPositionScoreTable[targetTableRank, targetFile] - Evaluation.RookPositionScoreTable[startTableRank, startFile];
            case Piece.Queen:
                return Evaluation.QueenPositionScoreTable[targetTableRank, targetFile] - Evaluation.QueenPositionScoreTable[startTableRank, startFile];
            case Piece.King:
                if (BoardHelper.EndGameTransitionRate > 0.7)
                    return Evaluation.KingEndGamePositionScoreTable[targetTableRank, targetFile] - Evaluation.KingEndGamePositionScoreTable[startTableRank, startFile];
                else 
                    return Evaluation.KingMiddleGamePositionScoreTable[targetTableRank, targetFile] - Evaluation.KingMiddleGamePositionScoreTable[startTableRank, startFile];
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
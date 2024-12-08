using System.Collections.Generic;
using System.Linq;

public static class Evaluation {
    const int pawnValue = 100;
    const int knightValue = 300;
    const int bishopValue = 300;
    const int rookValue = 500;
    const int queenValue = 900;
    const int kingValue = 30000;

    public const int negativeInfinity = int.MinValue;
    
    public static int Evaluate() {
        int whiteEval = CountMaterial (Piece.White);
        int blackEval = CountMaterial (Piece.Black);

        int evaluation = whiteEval - blackEval;

        int perspective = Board.IsWhiteToMove ? 1 : -1;
        return evaluation * perspective;
    }

    static int CountMaterial (int color) {
        int material = 0;
        material += Board.PieceLists[Piece.Pawn | color].Count() * pawnValue;
        material += Board.PieceLists[Piece.Knight | color].Count() * knightValue;
        material += Board.PieceLists[Piece.Bishop | color].Count() * bishopValue;
        material += Board.PieceLists[Piece.Rook | color].Count() * rookValue;
        material += Board.PieceLists[Piece.Queen | color].Count() * queenValue;

        return material;
    }

    static int GetPieceValue(int pieceType) {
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

    public static void OrderMoves(List<Move> moves)
    {
        Dictionary<Move, int> moveScores = new Dictionary<Move, int>();

        foreach (Move move in moves)
        {
            int moveScoreGuess = 0;
            int movePieceType = Piece.Type(Board.Square[move.StartSquare]);
            int capturePieceType = Piece.Type(Board.Square[move.TargetSquare]);

            if (capturePieceType != Piece.None)
            {
                moveScoreGuess = 10 * GetPieceValue(capturePieceType) - GetPieceValue(movePieceType);
            }

            if (move.Type == MoveType.Promote || move.Type == MoveType.CaptureAndPromote)
            {
                moveScoreGuess += GetPieceValue(move.PromotePieceType);
            }

            if (Board.OpponentAttackingSquaresByPawns.Contains(move.TargetSquare))
            {
                moveScoreGuess -= GetPieceValue(movePieceType);
            }

            moveScores[move] = moveScoreGuess;
        }

        moves.Sort((move1, move2) => moveScores[move2].CompareTo(moveScores[move1]));
    }
}
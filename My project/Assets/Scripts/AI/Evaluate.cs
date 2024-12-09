using System.Collections.Generic;
using System.Linq;
using Unity.VisualScripting;

public static class Evaluation {
    const int pawnValue = 100;
    const int knightValue = 320;
    const int bishopValue = 330;
    const int rookValue = 500;
    const int queenValue = 900;
    const int kingValue = 20000;

    static readonly int[,] pawnValueTable = {
        {  0,  0,  0,  0,  0,  0,  0,  0 },
        { 50, 50, 50, 50, 50, 50, 50, 50 },
        { 10, 10, 20, 30, 30, 20, 10, 10 },
        {  5,  5, 10, 25, 25, 10,  5,  5 },
        {  0,  0,  0, 20, 20,  0,  0,  0 },
        {  5, -5, -10,  0,  0, -10, -5,  5 },
        {  5, 10, 10, -20, -20, 10, 10,  5 },
        {  0,  0,  0,  0,  0,  0,  0,  0 }
    };

    static readonly int[,] knightValueTable = {
        { -50, -40, -30, -30, -30, -30, -40, -50 },
        { -40, -20,   0,   0,   0,   0, -20, -40 },
        { -30,   0,  10,  15,  15,  10,   0, -30 },
        { -30,   5,  15,  20,  20,  15,   5, -30 },
        { -30,   0,  15,  20,  20,  15,   0, -30 },
        { -30,   5,  10,  15,  15,  10,   5, -30 },
        { -40, -20,   0,   5,   5,   0, -20, -40 },
        { -50, -40, -30, -30, -30, -30, -40, -50 }
    };

    static readonly int[,] bishopValueTable = {
        { -20, -10, -10, -10, -10, -10, -10, -20 },
        { -10,   0,   0,   0,   0,   0,   0, -10 },
        { -10,   0,   5,  10,  10,   5,   0, -10 },
        { -10,   5,   5,  10,  10,   5,   5, -10 },
        { -10,   0,  10,  10,  10,  10,   0, -10 },
        { -10,  10,  10,  10,  10,  10,  10, -10 },
        { -10,   5,   0,   0,   0,   0,   5, -10 },
        { -20, -10, -10, -10, -10, -10, -10, -20 }
    };

    static readonly int[,] rookValueTable = {
        {  0,  0,  0,  0,  0,  0,  0,  0 },
        {  5, 10, 10, 10, 10, 10, 10,  5 },
        { -5,  0,  0,  0,  0,  0,  0, -5 },
        { -5,  0,  0,  0,  0,  0,  0, -5 },
        { -5,  0,  0,  0,  0,  0,  0, -5 },
        { -5,  0,  0,  0,  0,  0,  0, -5 },
        { -5,  0,  0,  0,  0,  0,  0, -5 },
        {  0,  0,  0,  5,  5,  0,  0,  0 }
    };

    static readonly int[,] queenValueTable = {
        { -20, -10, -10,  -5,  -5, -10, -10, -20 },
        { -10,   0,   0,   0,   0,   0,   0, -10 },
        { -10,   0,   5,   5,   5,   5,   0, -10 },
        {  -5,   0,   5,   5,   5,   5,   0,  -5 },
        {   0,   0,   5,   5,   5,   5,   0,  -5 },
        { -10,   5,   5,   5,   5,   5,   0, -10 },
        { -10,   0,   5,   0,   0,   0,   0, -10 },
        { -20, -10, -10,  -5,  -5, -10, -10, -20 }
    };

    static readonly int[,] kingMiddleGameValueTable = {
        { -30, -40, -40, -50, -50, -40, -40, -30 },
        { -30, -40, -40, -50, -50, -40, -40, -30 },
        { -30, -40, -40, -50, -50, -40, -40, -30 },
        { -30, -40, -40, -50, -50, -40, -40, -30 },
        { -20, -30, -30, -40, -40, -30, -30, -20 },
        { -10, -20, -20, -20, -20, -20, -20, -10 },
        {  20,  20,   0,   0,   0,   0,  20,  20 },
        {  20,  30,  10,   0,   0,  10,  30,  20 }
    };

    static readonly int[,] kingEndGameValueTable = {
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

    public static int EvaluateWithPosition() {
        int evaluation = Board.EvaluationValue[BoardHelper.WhiteIndex] - Board.EvaluationValue[BoardHelper.BlackIndex];

        int perspective = Board.IsWhiteToMove ? 1 : -1;
        return evaluation * perspective;
    }

    public static void UpdateEvaluationValue(int square, int pieceType, int color, int changeType) {
        int colorIndex = BoardHelper.ColorIndexFromColor(color);
        int file = BoardHelper.File(square);
        int rank = BoardHelper.Rank(square);
        int tableRank = Piece.IsColor(color, Piece.White) ? 7 - rank : rank;

        switch(Piece.Type(pieceType)) {
            case Piece.Pawn:
                Board.EvaluationValue[colorIndex] += (pawnValue + pawnValueTable[tableRank, file]) * changeType;
                break;
            case Piece.Knight:
                Board.EvaluationValue[colorIndex] += (knightValue + knightValueTable[tableRank, file]) * changeType;
                break;
            case Piece.Bishop:
                Board.EvaluationValue[colorIndex] += (bishopValue + bishopValueTable[tableRank, file]) * changeType;
                break;
            case Piece.Rook:
                Board.EvaluationValue[colorIndex] += (rookValue + rookValueTable[tableRank, file]) * changeType;
                break;
            case Piece.Queen:
                Board.EvaluationValue[colorIndex] += (queenValue + queenValueTable[tableRank, file]) * changeType;
                break;
            case Piece.King:
                if (BoardHelper.IsEndGame())
                    Board.EvaluationValue[colorIndex] += (kingValue + kingEndGameValueTable[tableRank, file]) * changeType;
                else 
                    Board.EvaluationValue[colorIndex] += (kingValue + kingMiddleGameValueTable[tableRank, file]) * changeType;
                break;
            default:
                break;
        }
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

            // トレード
            if (capturePieceType != Piece.None)
            {
                moveScoreGuess = 10 * GetPieceValue(capturePieceType) - GetPieceValue(movePieceType);
            }

            // プロモーション
            if (move.Type == MoveType.Promote || move.Type == MoveType.CaptureAndPromote)
            {
                moveScoreGuess += GetPieceValue(move.PromotePieceType);
            }

            // 相手のポーンキャプチャによるペナルティ
            if (Board.OpponentAttackingSquaresByPawns.Contains(move.TargetSquare))
            {
                moveScoreGuess -= GetPieceValue(movePieceType);
            }

            moveScores[move] = moveScoreGuess;
        }

        moves.Sort((move1, move2) => moveScores[move2].CompareTo(moveScores[move1]));
    }

}
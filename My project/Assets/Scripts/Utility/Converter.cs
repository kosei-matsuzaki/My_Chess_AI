using System;
using System.Collections.Generic;

public static class Converter
{
    public static readonly Dictionary<char, int> SymbolToPieceType = new Dictionary<char, int> () 
    {
        ['k'] = Piece.King, 
        ['p'] = Piece.Pawn, 
        ['n'] = Piece.Knight,
        ['b'] = Piece.Bishop, 
        ['r'] = Piece.Rook, 
        ['q'] = Piece.Queen
    };

    public static readonly Dictionary<int, char> PieceTypeToSymbol = new Dictionary<int, char>
    {
        [Piece.King] = 'k',
        [Piece.Pawn] = 'p',
        [Piece.Knight] = 'n',
        [Piece.Bishop] = 'b',
        [Piece.Rook] = 'r',
        [Piece.Queen] = 'q'
    };

    public static readonly Dictionary<char, int> SymbolToFile = new Dictionary<char, int> () 
    {
        ['a'] = 0, ['b'] = 1, ['c'] = 2,
        ['d'] = 3, ['e'] = 4, ['f'] = 5, ['g'] = 6, ['h'] = 7
    };

    public static readonly Dictionary<int, char> FileToSymbol = new Dictionary<int, char> () 
    {
        [0] = 'a', [1] = 'b', [2] = 'c',
        [3] = 'd', [4] = 'e', [5] = 'f', [6] = 'g', [7] = 'h'
    };

    // マスの文字列(ex: c8)からマスのインデックスを取得
    public static int StringToIndex(string squareString) 
    {
        int file = SymbolToFile[char.ToLower(squareString[0])];
        int rank = (int) char.GetNumericValue(squareString[1]) - 1;

        return rank * 8 + file;
    }

    // インデックスからマスの文字列(ex: c8)を取得
    public static string IndexToString(int square, int promotionPieceType) 
    {
        string fileSymbol = FileToSymbol[BoardHelper.File(square)].ToString();
        string rankSymbol = (BoardHelper.Rank(square) + 1).ToString();
        string promotionSymbol = promotionPieceType == Piece.None ? "" : PieceTypeToSymbol[promotionPieceType].ToString();

        return fileSymbol + rankSymbol + promotionSymbol;
    }

    public static string MoveToString(Move move) 
    {
        string startSquare = IndexToString(move.StartSquare, Piece.None);
        string endSquare = IndexToString(move.TargetSquare, move.PromotionPieceType);
        
        return startSquare + endSquare;
    }

    public static Move StringToMove(string moveString)
    {
        int startSquare = StringToIndex(moveString.Substring(0, 2));
        int targetSquare = StringToIndex(moveString.Substring(2, 2));
        int flag = Move.NoFlag;

        int movingPiece = Board.Square[startSquare];
        int targetPiece = Board.Square[targetSquare];

        if (moveString.Length == 5)
        {
            char promotionSymbol = moveString[4];
            flag = promotionSymbol switch
            {
                'q' => Move.PromoteToQueenFlag,
                'r' => Move.PromoteToRookFlag,
                'b' => Move.PromoteToBishopFlag,
                'n' => Move.PromoteToKnightFlag,
                _ => Move.NoFlag
            };

            if (targetPiece != Piece.None)
            {
                flag |= Move.CaptureFlag;
            }
        }
        else if (Piece.IsType(movingPiece, Piece.King) && Math.Abs(targetSquare - startSquare) == 2)
        {
            flag = Move.CastleFlag;
        }
        else if (movingPiece == Piece.Pawn)
        {
            if (targetSquare == Board.CurrentGameState.enPassantSquare)
            {
                flag = Move.EnPassantCaptureFlag;
            }
            else if (Math.Abs(targetSquare - startSquare) == 16)
            {
                flag = Move.DoublePawnFlag;
            }
        }
        else if (targetPiece != Piece.None)
        {
            flag = Move.CaptureFlag;
        }

        return new Move(startSquare, targetSquare, flag);
    }
}

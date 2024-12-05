using System.Collections.Generic;

public static class Utility {
    public static readonly Dictionary<char, int> PieceTypeFromSymbol = new Dictionary<char, int> () {
        ['k'] = Piece.King, 
        ['p'] = Piece.Pawn, 
        ['n'] = Piece.Knight,
        ['b'] = Piece.Bishop, 
        ['r'] = Piece.Rook, 
        ['q'] = Piece.Queen
    };

    public static readonly Dictionary<int, char> SymbolFromPieceType = new Dictionary<int, char>
    {
        [Piece.King] = 'k',
        [Piece.Pawn] = 'p',
        [Piece.Knight] = 'n',
        [Piece.Bishop] = 'b',
        [Piece.Rook] = 'r',
        [Piece.Queen] = 'q'
    };


    public static readonly Dictionary<char, int> FileFromSymbol = new Dictionary<char, int> () {
        ['a'] = 0, ['b'] = 1, ['c'] = 2,
        ['d'] = 3, ['e'] = 4, ['f'] = 5, ['g'] = 6, ['h'] = 7
    };

    public static readonly Dictionary<int, char> SymbolFromFile = new Dictionary<int, char> () {
        [0] = 'a', [1] = 'b', [2] = 'c',
        [3] = 'd', [4] = 'e', [5] = 'f', [6] = 'g', [7] = 'h'
    };

    // マスの文字列(ex: c8)からマスのインデックスを取得
    public static int FromStringToSquareIndex(string square) {
        int file = 0, rank = 0;
        foreach (char symbol in square) {
            if (char.IsDigit(symbol)) {
                rank = (int) char.GetNumericValue(symbol) - 1;
            } else {
                file = FileFromSymbol[char.ToLower(symbol)];
            }
        }
        return rank * 8 + file;
    }

    // インデックスからマスの文字列(ex: c8)を取得
    public static string FromSquareIndexToString(int square, int promotionPiece) {
        char fileSymbol = SymbolFromFile[BoardHelper.File(square)];
        string rankSymbol = (BoardHelper.Rank(square) + 1).ToString();
        string promotionSymbol = "";
        if (Piece.IsType(promotionPiece, Piece.Queen)) {
            promotionSymbol = "q";
        } else if (Piece.IsType(promotionPiece, Piece.Rook)) {
            promotionSymbol = "r";
        } else if (Piece.IsType(promotionPiece, Piece.Knight)) {
            promotionSymbol = "n";
        } else if (Piece.IsType(promotionPiece, Piece.Bishop)) {
            promotionSymbol = "b";
        }
        return fileSymbol + rankSymbol + promotionSymbol;
    }

    public static string FromMoveToString(Move move) {
        string startSquare = FromSquareIndexToString(move.StartSquare, Piece.None);
        string endSquare = FromSquareIndexToString(move.TargetSquare, move.PromotePieceType);
        return startSquare + endSquare;
    }
}
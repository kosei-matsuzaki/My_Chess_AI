using System.Collections.Generic;

public static class FenUtility {
    public struct PostitionInfo {
        public readonly int[] Squares;
        public readonly bool WhiteToMove;
        public readonly int EnPassantTargetSquare;
        public readonly bool WhiteQueenSideCastleAvailable;
        public readonly bool WhiteKingSideCastleAvailable;
    
        public readonly bool BlackQueenSideCastleAvailable;
        public readonly bool BlackKingSideCastleAvailable;    

        public PostitionInfo(int[] squares, bool whiteToMove, int enPassantTargetSquare, bool whiteKing, bool whiteQueen, bool blackKing, bool blackQueen) {
            Squares = squares;
            WhiteToMove = whiteToMove;
            EnPassantTargetSquare = enPassantTargetSquare;
            WhiteKingSideCastleAvailable = whiteKing;
            WhiteQueenSideCastleAvailable = whiteQueen;
            BlackKingSideCastleAvailable = blackKing;
            BlackQueenSideCastleAvailable = blackQueen;
        }
    }

    public static PostitionInfo PostionFromFen(string fen) {
        int[] squares = new int[64];

        bool whiteToMove;

        bool whiteKing = false;
        bool whiteQueen = false;
        bool blackKing = false;
        bool blackQueen = false;

        int enPassantTargetSquare;
        
        // 盤面
        string fenBoard = fen.Split(' ')[0];
        int file = 0, rank = 7;
        foreach (char symbol in fenBoard) {
            if (symbol == '/') {
                file = 0;
                rank --;
            } else {
                if (char.IsDigit(symbol)) {
                    file += (int) char.GetNumericValue(symbol);
                } else {
                    int pieceColor = char.IsUpper(symbol) ? Piece.White : Piece.Black;
                    int pieceType = pieceTypeFromSymbol[char.ToLower(symbol)];
                    int piece = pieceType | pieceColor;
                    int square = BoardHelper.SquareIndex(rank, file);
                    squares[square] = piece;
                    file ++;
                }
            }
        }

        // 手番
        string colorToMove = fen.Split(' ')[1];
        whiteToMove = colorToMove == "w";

        // キャスリング状況
        string castling = fen.Split(' ')[2];
        foreach (char symbol in castling) {
            switch(symbol) {
                case 'K':
                    whiteKing = true;
                    break;
                case 'Q':
                    whiteQueen = true;
                    break;
                case 'k':
                    blackKing = true;
                    break;
                case 'q':
                    blackQueen = true;
                    break;
                default:
                    break;
            }
        }

        // アンパサン対象
        string enPassant = fen.Split(' ')[3];
        if (enPassant == "-") {
            enPassantTargetSquare = -1;
        } else {
            enPassantTargetSquare = FromStringToSquareIndex(enPassant);
        }

        return new PostitionInfo(squares, whiteToMove, enPassantTargetSquare, whiteKing, whiteQueen, blackKing, blackQueen);
    }


    public static readonly Dictionary<char, int> pieceTypeFromSymbol = new Dictionary<char, int> () {
            ['k'] = Piece.King, ['p'] = Piece.Pawn, ['n'] = Piece.Knight,
            ['b'] = Piece.Bishop, ['r'] = Piece.Rook, ['q'] = Piece.Queen
        }; 

    public static readonly Dictionary<char, int> fileFromSymbol = new Dictionary<char, int> () {
        ['a'] = 0, ['b'] = 1, ['c'] = 2,
        ['d'] = 3, ['e'] = 4, ['f'] = 5, ['g'] = 6, ['h'] = 7
    };

    public static readonly Dictionary<int, char> symbolFromFile = new Dictionary<int, char> () {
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
                file = fileFromSymbol[char.ToLower(symbol)];
            }
        }
        return rank * 8 + file;
    }

    // インデックスからマスの文字列(ex: c8)を取得
    public static string FromSquareIndexToString(int square, int promotionPiece) {
        char fileSymbol = symbolFromFile[BoardHelper.File(square)];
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
}
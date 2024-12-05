using System.Text;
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
                    int pieceType = Utility.PieceTypeFromSymbol[char.ToLower(symbol)];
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
            enPassantTargetSquare = Utility.FromStringToSquareIndex(enPassant);
        }

        return new PostitionInfo(squares, whiteToMove, enPassantTargetSquare, whiteKing, whiteQueen, blackKing, blackQueen);
    }

    public static string PositionToFen(PostitionInfo position) {
        StringBuilder fen = new StringBuilder();

        // Board position
        for (int rank = 7; rank >= 0; rank--) {
            int emptyCount = 0;
            for (int file = 0; file < 8; file++) {
                int square = BoardHelper.SquareIndex(rank, file);
                int piece = position.Squares[square];

                if (piece == 0) {
                    emptyCount++;
                } else {
                    if (emptyCount > 0) {
                        fen.Append(emptyCount);
                        emptyCount = 0;
                    }

                    char pieceSymbol = Utility.SymbolFromPieceType[piece & Piece.TypeMask];
                    fen.Append((piece & Piece.ColorMask) == Piece.White ? char.ToUpper(pieceSymbol) : pieceSymbol);
                }
            }

            if (emptyCount > 0) {
                fen.Append(emptyCount);
            }

            if (rank > 0) {
                fen.Append('/');
            }
        }

        // Side to move
        fen.Append(' ');
        fen.Append(position.WhiteToMove ? 'w' : 'b');

        // Castling availability
        fen.Append(' ');
        if (!position.WhiteKingSideCastleAvailable && !position.WhiteQueenSideCastleAvailable && !position.BlackKingSideCastleAvailable && !position.BlackQueenSideCastleAvailable) {
            fen.Append('-');
        } else {
            if (position.WhiteKingSideCastleAvailable) fen.Append('K');
            if (position.WhiteQueenSideCastleAvailable) fen.Append('Q');
            if (position.BlackKingSideCastleAvailable) fen.Append('k');
            if (position.BlackQueenSideCastleAvailable) fen.Append('q');
        }

        // En passant target square
        fen.Append(' ');
        fen.Append(position.EnPassantTargetSquare == -1 
            ? "-" 
            : Utility.FromSquareIndexToString(position.EnPassantTargetSquare, Piece.None));

        // Halfmove clock and fullmove number
        fen.Append(" 0 1"); // These fields are placeholders; you can modify them as needed.

        return fen.ToString();
    }

}
using System.Text;

public static class FenUtility 
{
    public struct PostitionInfo 
    {
        public readonly int[] squares;
        public readonly bool isWhiteToMove;
        public readonly int enPassantSquare;
        public readonly int fiftyMoveRuleCount;
        public readonly int plyCount;

        public readonly bool whiteKingsideCastlingRight;
        public readonly bool whiteQueensideCastlingRight;
        public readonly bool blackKingsideCastlingRight;
        public readonly bool blackQueensideCastlingRight;
    

        public PostitionInfo(int[] squares, bool isWhiteToMove, int enPassantSquare, int fiftyMoveRuleCount, int plyCount, bool whiteKing, bool whiteQueen, bool blackKing, bool blackQueen) 
        {
            this.squares = squares;
            this.isWhiteToMove = isWhiteToMove;
            this.enPassantSquare = enPassantSquare;
            this.fiftyMoveRuleCount = fiftyMoveRuleCount;
            this.plyCount = plyCount;
            whiteKingsideCastlingRight = whiteKing;
            whiteQueensideCastlingRight = whiteQueen;
            blackKingsideCastlingRight = blackKing;
            blackQueensideCastlingRight = blackQueen;
        }
    }

    public static PostitionInfo FenToPosition(string fen) 
    {
        int[] squares = new int[64];

        bool isWhiteToMove;

        bool whiteKing = false;
        bool whiteQueen = false;
        bool blackKing = false;
        bool blackQueen = false;

        int enPassantSquare;
        
        // 盤面
        string fenBoard = fen.Split(' ')[0];
        int file = 0, rank = 7;
        foreach (char symbol in fenBoard) 
        {
            if (symbol == '/') 
            {
                file = 0;
                rank --;
            } 
            else 
            {
                if (char.IsDigit(symbol)) 
                {
                    file += (int) char.GetNumericValue(symbol);
                } 
                else 
                {
                    int pieceColor = char.IsUpper(symbol) ? Piece.White : Piece.Black;
                    int pieceType = Converter.SymbolToPieceType[char.ToLower(symbol)];
                    int piece = pieceType | pieceColor;
                    int square = BoardHelper.SquareIndex(rank, file);
                    squares[square] = piece;
                    file ++;
                }
            }
        }

        // 手番
        string colorToMove = fen.Split(' ')[1];
        isWhiteToMove = colorToMove == "w";

        // キャスリング状況
        string castling = fen.Split(' ')[2];
        foreach (char symbol in castling) 
        {
            switch(symbol) 
            {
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
        if (enPassant == "-") 
        {
            enPassantSquare = 0;
        } 
        else 
        {
            enPassantSquare = Converter.StringToIndex(enPassant);
        }

        int fiftyMoveRuleCount = int.Parse(fen.Split(' ')[4]);
        int plyCount = int.Parse(fen.Split(' ')[5]);

        return new PostitionInfo(squares, isWhiteToMove, enPassantSquare, fiftyMoveRuleCount, plyCount, whiteKing, whiteQueen, blackKing, blackQueen);
    }

    public static string PositionToFen(PostitionInfo position) 
    {
        StringBuilder fen = new StringBuilder();

        // 盤面
        for (int rank = 7; rank >= 0; rank--) 
        {
            int emptyCount = 0;
            for (int file = 0; file < 8; file++) 
            {
                int square = BoardHelper.SquareIndex(rank, file);
                int piece = position.squares[square];

                if (piece == 0) 
                {
                    emptyCount++;
                } 
                else 
                {
                    if (emptyCount > 0) 
                    {
                        fen.Append(emptyCount);
                        emptyCount = 0;
                    }
                    char pieceSymbol = Converter.PieceTypeToSymbol[piece & Piece.TypeMask];
                    fen.Append((piece & Piece.ColorMask) == Piece.White ? char.ToUpper(pieceSymbol) : pieceSymbol);
                }
            }

            if (emptyCount > 0) 
            {
                fen.Append(emptyCount);
            }

            if (rank > 0) 
            {
                fen.Append('/');
            }
        }

        // 手番
        fen.Append(' ');
        fen.Append(position.isWhiteToMove ? 'w' : 'b');

        // キャスリング状況
        fen.Append(' ');
        if (!position.whiteKingsideCastlingRight && !position.whiteQueensideCastlingRight && !position.blackKingsideCastlingRight && !position.blackQueensideCastlingRight) 
        {
            fen.Append('-');
        } 
        else 
        {
            if (position.whiteKingsideCastlingRight) fen.Append('K');
            if (position.whiteQueensideCastlingRight) fen.Append('Q');
            if (position.blackKingsideCastlingRight) fen.Append('k');
            if (position.blackQueensideCastlingRight) fen.Append('q');
        }

        // アンパサン
        fen.Append(' ');
        fen.Append(position.enPassantSquare == 0
            ? "-" 
            : Converter.IndexToString(position.enPassantSquare, Piece.None));

        // 50手ルール
        fen.Append(' ');
        fen.Append(position.fiftyMoveRuleCount);

        // 手数
        fen.Append(' ');
        fen.Append(position.plyCount);

        return fen.ToString();
    }
}

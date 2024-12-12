using System.Collections.Generic;
using System.Text;
using System;

public static class Utility 
{
    public static readonly Dictionary<char, int> PieceTypeFromSymbol = new Dictionary<char, int> () 
    {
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

    public static readonly Dictionary<char, int> FileFromSymbol = new Dictionary<char, int> () 
    {
        ['a'] = 0, ['b'] = 1, ['c'] = 2,
        ['d'] = 3, ['e'] = 4, ['f'] = 5, ['g'] = 6, ['h'] = 7
    };

    public static readonly Dictionary<int, char> SymbolFromFile = new Dictionary<int, char> () 
    {
        [0] = 'a', [1] = 'b', [2] = 'c',
        [3] = 'd', [4] = 'e', [5] = 'f', [6] = 'g', [7] = 'h'
    };

    // マスの文字列(ex: c8)からマスのインデックスを取得
    public static int FromStringToSquareIndex(string square) 
    {
        int file = 0, rank = 0;
        foreach (char symbol in square) 
        {
            if (char.IsDigit(symbol)) 
            {
                rank = (int) char.GetNumericValue(symbol) - 1;
            } else 
            {
                file = FileFromSymbol[char.ToLower(symbol)];
            }
        }
        return rank * 8 + file;
    }

    // インデックスからマスの文字列(ex: c8)を取得
    public static string FromSquareIndexToString(int square, int promotionPiece) 
    {
        char fileSymbol = SymbolFromFile[BoardHelper.File(square)];
        string rankSymbol = (BoardHelper.Rank(square) + 1).ToString();
        string promotionSymbol = "";
        if (Piece.IsType(promotionPiece, Piece.Queen)) 
        {
            promotionSymbol = "q";
        } 
        else if (Piece.IsType(promotionPiece, Piece.Rook)) 
        {
            promotionSymbol = "r";
        } 
        else if (Piece.IsType(promotionPiece, Piece.Knight)) 
        {
            promotionSymbol = "n";
        } 
        else if (Piece.IsType(promotionPiece, Piece.Bishop)) 
        {
            promotionSymbol = "b";
        }
        return fileSymbol + rankSymbol + promotionSymbol;
    }

    public static string FromMoveToString(Move move) 
    {
        MoveHelper.IsPromote(move.MoveFlag, out int PromotePieceType);
        string startSquare = FromSquareIndexToString(move.StartSquare, Piece.None);
        string endSquare = FromSquareIndexToString(move.TargetSquare, PromotePieceType);
        return startSquare + endSquare;
    }
}

public static class FenUtility 
{
    public struct PostitionInfo 
    {
        public readonly int[] Squares;
        public readonly bool WhiteToMove;
        public readonly int EnPassantTargetSquare;
        public readonly bool WhiteQueenSideCastleAvailable;
        public readonly bool WhiteKingSideCastleAvailable;
    
        public readonly bool BlackQueenSideCastleAvailable;
        public readonly bool BlackKingSideCastleAvailable;    

        public PostitionInfo(int[] squares, bool whiteToMove, int enPassantTargetSquare, bool whiteKing, bool whiteQueen, bool blackKing, bool blackQueen) 
        {
            Squares = squares;
            WhiteToMove = whiteToMove;
            EnPassantTargetSquare = enPassantTargetSquare;
            WhiteKingSideCastleAvailable = whiteKing;
            WhiteQueenSideCastleAvailable = whiteQueen;
            BlackKingSideCastleAvailable = blackKing;
            BlackQueenSideCastleAvailable = blackQueen;
        }
    }

    public static PostitionInfo PostionFromFen(string fen) 
    {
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
            enPassantTargetSquare = 0;
        } 
        else 
        {
            enPassantTargetSquare = Utility.FromStringToSquareIndex(enPassant);
        }

        return new PostitionInfo(squares, whiteToMove, enPassantTargetSquare, whiteKing, whiteQueen, blackKing, blackQueen);
    }

    public static string PositionToFen(PostitionInfo position) 
    {
        StringBuilder fen = new StringBuilder();

        // Board position
        for (int rank = 7; rank >= 0; rank--) 
        {
            int emptyCount = 0;
            for (int file = 0; file < 8; file++) 
            {
                int square = BoardHelper.SquareIndex(rank, file);
                int piece = position.Squares[square];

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

                    char pieceSymbol = Utility.SymbolFromPieceType[piece & Piece.TypeMask];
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

        // Side to move
        fen.Append(' ');
        fen.Append(position.WhiteToMove ? 'w' : 'b');

        // Castling availability
        fen.Append(' ');
        if (!position.WhiteKingSideCastleAvailable && !position.WhiteQueenSideCastleAvailable && !position.BlackKingSideCastleAvailable && !position.BlackQueenSideCastleAvailable) 
        {
            fen.Append('-');
        } 
        else 
        {
            if (position.WhiteKingSideCastleAvailable) fen.Append('K');
            if (position.WhiteQueenSideCastleAvailable) fen.Append('Q');
            if (position.BlackKingSideCastleAvailable) fen.Append('k');
            if (position.BlackQueenSideCastleAvailable) fen.Append('q');
        }

        // En passant target square
        fen.Append(' ');
        fen.Append(position.EnPassantTargetSquare == 0
            ? "-" 
            : Utility.FromSquareIndexToString(position.EnPassantTargetSquare, Piece.None));

        // Halfmove clock and fullmove number
        fen.Append(" 0 1"); // These fields are placeholders; you can modify them as needed.

        return fen.ToString();
    }
}

public class ZobristHashing
{
    private static readonly ulong[,] ZobristSquareTable = new ulong[13, 64];

    private static readonly Dictionary<int, int> PieceToZobristKey = new Dictionary<int, int> () 
    {
        [Piece.King | Piece.White] = 0, 
        [Piece.Queen | Piece.White] = 1,
        [Piece.Bishop | Piece.White] = 2,
        [Piece.Rook | Piece.White] = 3, 
        [Piece.Knight | Piece.White] = 4, 
        [Piece.Pawn | Piece.White] = 5,
        [Piece.King | Piece.Black] = 6, 
        [Piece.Queen | Piece.Black] = 7,
        [Piece.Bishop | Piece.Black] = 8,
        [Piece.Rook | Piece.Black] = 9, 
        [Piece.Knight | Piece.Black] = 10, 
        [Piece.Pawn | Piece.Black] = 11,
    };

    private static readonly int enPassantZobristKey = 12;


    private static readonly ulong[] ZobristInfoTable = new ulong[5];
    private static readonly int isWhiteToMoveKey = 0;
    private static readonly int whiteKingSideCastleKey = 1;
    private static readonly int whiteQueenSideCastleKey = 2;
    private static readonly int blackKingSideCastleKey = 3;
    private static readonly int blackQueenSideCastleKey = 4;

    private static readonly Random Random = new Random();

    static ZobristHashing()
    {
        for (int piece = 0; piece < 13; piece++)
        {
            for (int square = 0; square < 64; square++)
            {
                ZobristSquareTable[piece, square] = GenerateRandomUlong();
            }
        }

        for (int index = 0; index < 5; index++) 
        {
            ZobristInfoTable[index] = GenerateRandomUlong();
        }
    }

    public static ulong ComputeHash()
    {
        ulong hash = 0;

        for (int squareIndex = 0; squareIndex < 64; squareIndex++)
        {
            if (Board.Square[squareIndex] != Piece.None)
            {   
                int piece = PieceToZobristKey[Board.Square[squareIndex]];
                hash ^= ZobristSquareTable[piece, squareIndex];
            }

            if (squareIndex == Board.EnPassantTargetSquare) 
            {
                hash ^= ZobristSquareTable[enPassantZobristKey, squareIndex];
            }
        }

        if (Board.IsWhiteToMove) hash ^= ZobristInfoTable[isWhiteToMoveKey];
        if (Board.WhiteKingSideCastleAvailable) hash ^= ZobristInfoTable[whiteKingSideCastleKey];
        if (Board.WhiteQueenSideCastleAvailable) hash ^= ZobristInfoTable[whiteQueenSideCastleKey];
        if (Board.BlackKingSideCastleAvailable) hash ^= ZobristInfoTable[blackKingSideCastleKey];
        if (Board.BlackQueenSideCastleAvailable) hash ^= ZobristInfoTable[blackQueenSideCastleKey];
        
        return hash;
    }

    // ハッシュの更新はボード更新後に行う
    public static ulong UpdateHash(ulong currentHash, int startPiece, Move move)
    {   
        if (startPiece == Piece.None)
        {
            Logger.Log($"start Square: {move.StartSquare}, target Square: {move.TargetSquare}, type: {move.MoveFlag}");
            return currentHash;
        }
        int pieceMoved = PieceToZobristKey[startPiece];

        switch (move.MoveFlag) 
        {
            case Move.NoFlag:
                // 移動元
                currentHash ^= ZobristSquareTable[pieceMoved, move.StartSquare];

                // 移動先
                currentHash ^= ZobristSquareTable[pieceMoved, move.TargetSquare];

                // アンパサン対象
                if (Board.EnPassantTargetSquare != move.CacheEnPassantTargetSquare) 
                {
                    currentHash ^= ZobristSquareTable[enPassantZobristKey, move.CacheEnPassantTargetSquare];
                }
                break;

            case Move.CaptureFlag:
                // 移動元
                currentHash ^= ZobristSquareTable[pieceMoved, move.StartSquare];

                // 移動先
                currentHash ^= ZobristSquareTable[pieceMoved, move.TargetSquare];

                // キャプチャ
                int pieceCaptured = PieceToZobristKey[move.TargetPiece];
                currentHash ^= ZobristSquareTable[pieceCaptured, move.TargetSquare];

                // アンパサン対象
                if (Board.EnPassantTargetSquare != move.CacheEnPassantTargetSquare) 
                {
                    currentHash ^= ZobristSquareTable[enPassantZobristKey, move.CacheEnPassantTargetSquare];
                }
                break;
            
            case Move.EnPassantCaptureFlag:
                // 移動元
                currentHash ^= ZobristSquareTable[pieceMoved, move.StartSquare];

                // 移動先
                currentHash ^= ZobristSquareTable[pieceMoved, move.TargetSquare];

                // キャプチャ
                int pieceEnpassantCaptured = PieceToZobristKey[Piece.Pawn | BoardHelper.OpponentColor()];
                currentHash ^= ZobristSquareTable[pieceEnpassantCaptured, move.CacheEnPassantTargetSquare];

                // アンパサン対象
                if (Board.EnPassantTargetSquare != move.CacheEnPassantTargetSquare) 
                {
                    currentHash ^= ZobristSquareTable[enPassantZobristKey, move.CacheEnPassantTargetSquare];
                }
                break;
            
            case Move.DoublePawnFlag:
                // 移動元
                currentHash ^= ZobristSquareTable[pieceMoved, move.StartSquare];

                // 移動先
                currentHash ^= ZobristSquareTable[pieceMoved, move.TargetSquare];

                // アンパサン対象
                if (Board.EnPassantTargetSquare != move.CacheEnPassantTargetSquare) 
                {
                    currentHash ^= ZobristSquareTable[enPassantZobristKey, move.CacheEnPassantTargetSquare];
                }
                currentHash ^= ZobristSquareTable[enPassantZobristKey, Board.EnPassantTargetSquare];
                break;

            case Move.PromoteToBishopFlag:
            case Move.PromoteToKnightFlag:
            case Move.PromoteToRookFlag:
            case Move.PromoteToQueenFlag:
                // 移動元
                currentHash ^= ZobristSquareTable[pieceMoved, move.StartSquare];

                // 移動先
                int piecePromoted = PieceToZobristKey[MoveHelper.PromotePieceTypeByFlag(move.MoveFlag) | Board.ColorToMove];
                currentHash ^= ZobristSquareTable[piecePromoted, move.TargetSquare];

                // アンパサン対象
                if (Board.EnPassantTargetSquare != move.CacheEnPassantTargetSquare) 
                {
                    currentHash ^= ZobristSquareTable[enPassantZobristKey, move.CacheEnPassantTargetSquare];
                }
                break;

            case Move.PromoteToBishopFlag | Move.CaptureFlag:
            case Move.PromoteToKnightFlag | Move.CaptureFlag:
            case Move.PromoteToRookFlag | Move.CaptureFlag:
            case Move.PromoteToQueenFlag | Move.CaptureFlag:
                // 移動元
                currentHash ^= ZobristSquareTable[pieceMoved, move.StartSquare];

                // 移動先
                piecePromoted = PieceToZobristKey[MoveHelper.PromotePieceTypeByFlag(move.MoveFlag) | Board.ColorToMove];
                currentHash ^= ZobristSquareTable[piecePromoted, move.TargetSquare];

                // キャプチャ
                pieceCaptured = PieceToZobristKey[move.TargetPiece];
                currentHash ^= ZobristSquareTable[pieceCaptured, move.TargetSquare];

                // アンパサン対象
                if (Board.EnPassantTargetSquare != move.CacheEnPassantTargetSquare) 
                {
                    currentHash ^= ZobristSquareTable[enPassantZobristKey, move.CacheEnPassantTargetSquare];
                }
                break;

            case Move.CastleFlag:
                // 移動元
                currentHash ^= ZobristSquareTable[pieceMoved, move.StartSquare];

                // 移動先
                currentHash ^= ZobristSquareTable[pieceMoved, move.TargetSquare];

                // キャスリング
                int pieceCastled = PieceToZobristKey[Piece.Rook | BoardHelper.FriendlyColor()];
                if (BoardHelper.File(move.TargetSquare) == 6) 
                {
                    // ルークの移動元
                    currentHash ^= ZobristSquareTable[pieceCastled, move.TargetSquare + 1];
                    // ルークの移動先
                    currentHash ^= ZobristSquareTable[pieceCastled, move.TargetSquare - 1];
                } else 
                {
                    // ルークの移動元
                    currentHash ^= ZobristSquareTable[pieceCastled, move.TargetSquare - 2];
                    // ルークの移動先
                    currentHash ^= ZobristSquareTable[pieceCastled, move.TargetSquare + 1];
                }

                // アンパサン対象
                if (Board.EnPassantTargetSquare != move.CacheEnPassantTargetSquare) 
                {
                    currentHash ^= ZobristSquareTable[enPassantZobristKey, move.CacheEnPassantTargetSquare];
                }
                break;
        }

        // キャスリング条件の更新
        if (Board.WhiteKingSideCastleAvailable != move.CacheWhiteKingSideCastleAvailable)
        {
            currentHash ^= ZobristInfoTable[whiteKingSideCastleKey];
        }
        if (Board.WhiteQueenSideCastleAvailable != move.CacheWhiteQueenSideCastleAvailable)
        {
            currentHash ^= ZobristInfoTable[whiteQueenSideCastleKey];
        }
        if (Board.BlackKingSideCastleAvailable != move.CacheBlackKingSideCastleAvailable)
        {
            currentHash ^= ZobristInfoTable[blackKingSideCastleKey];
        }
        if (Board.BlackQueenSideCastleAvailable != move.CacheBlackQueenSideCastleAvailable)
        {
            currentHash ^= ZobristInfoTable[blackQueenSideCastleKey];
        }

        // 手番の更新
        currentHash ^= ZobristInfoTable[isWhiteToMoveKey];

        return currentHash;
    }

    private static ulong GenerateRandomUlong()
    {
        byte[] buffer = new byte[8];
        Random.NextBytes(buffer);
        return BitConverter.ToUInt64(buffer, 0);
    }
}
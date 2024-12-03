using System.Collections.Generic;
using System;

public static class Board
{   
    public const int WhiteIndex = 0;
    public const int BlackIndex = 1;
    public static int[] Square;
    public static List<int>[] Pawns;

    public static List<int>[] Knights;
    public static List<int>[] Bishops;
    public static List<int>[] Queens;
    public static List<int>[] Rooks;
    public static List<int>[] Kings;

    public static int ColorToMove = Piece.White;
    public static bool WhiteToMove = true;

    public static event Action PieceUpdateCallback;
    public static event Action BoardUpdateCallback;

    public static int PreviousStartSquare = -1;
    public static int StartSquare = -1;
    public static int TargetSquare = -1;


    public static int EnPassantTargetSquare = -1;
    public static bool WhiteQueenSideCastleAvailable = false;
    public static bool WhiteKingSideCastleAvailable = false;
    
    public static bool BlackQueenSideCastleAvailable = false;
    public static bool BlackKingSideCastleAvailable = false;

    static Board()
    {
        Square = new int[64];
        Pawns = new List<int>[2];
        Knights = new List<int>[2];
        Bishops = new List<int>[2];
        Queens = new List<int>[2];
        Rooks = new List<int>[2];
        Kings = new List<int>[2];
    }

    public static void Initialize(string fen) {
        InitializePiecesFromFen(fen);
        MoveGenerator.GenerateMoves();

        BoardUpdateCallback.Invoke();
        PieceUpdateCallback.Invoke();
    }

    public static void InitializePiecesFromFen (string fen) {
        Square = new int[64];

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
                    int pieceType = BoardHelper.pieceTypeFromSymbol[char.ToLower(symbol)];
                    Square[BoardHelper.SquareIndex(rank, file)] = pieceType | pieceColor;
                    BoardHelper.AddPiece(pieceType, BoardHelper.ColorIndexFromPiece(pieceColor), BoardHelper.SquareIndex(rank, file));
                    file ++;
                }
            }
        }

        string colorToMove = fen.Split(' ')[1];
        ColorToMove = colorToMove == "w" ? Piece.White : Piece.Black;
        WhiteToMove = colorToMove == "w" ? true : false;

        string castling = fen.Split(' ')[2];
        foreach (char symbol in castling) {
            switch(symbol) {
                case 'K':
                    WhiteKingSideCastleAvailable = true;
                    break;
                case 'Q':
                    WhiteQueenSideCastleAvailable = true;
                    break;
                case 'k':
                    BlackKingSideCastleAvailable = true;
                    break;
                case 'q':
                    BlackQueenSideCastleAvailable = true;
                    break;
                default:
                    break;
            }
        }

        string enPassant = fen.Split(' ')[3];
        if (enPassant == "-") {
            EnPassantTargetSquare = -1;
        } else {
            EnPassantTargetSquare = BoardHelper.FromStringToSquareIndex(enPassant);
        }
    }


     public static void UpdateBoard(int target, int prevStart, int start) {
        TargetSquare = target;
        PreviousStartSquare = prevStart;
        StartSquare = start;
        BoardUpdateCallback.Invoke();
    }

    public static void UpdatePieces(Move move) {
        // 盤面の更新
        MakeMove(move);
        
        // 候補手の更新
        MoveGenerator.GenerateMoves();

        // ボードの再描画
        PieceUpdateCallback.Invoke();
    }

    public static void MakeMove(Move move) {
        int type = move.Type;
        int updateIndex = move.IndexToUpdate;

        int startSquare = move.StartSquare;
        int startPiece = Square[StartSquare];
        int targetSquare = move.TargetSquare;
        int targetPiece = move.TargetPiece;
        int promotePiece = move.PromotePiece;

        int friendlyColorIndex = BoardHelper.ColorIndexFromPiece(BoardHelper.FriendlyColor());
        int opponentColorIndex = BoardHelper.ColorIndexFromPiece(BoardHelper.OpponentColor());

        // アンパサン
        if (EnPassantTargetSquare != -1) {
            EnPassantTargetSquare = -1;
        }

        switch(type) {
            case MoveType.Enpassant:
                int direction = WhiteToMove ? -1 : 1;
                BoardHelper.UpdateSquare(targetSquare + 8 * direction, Piece.None);
                BoardHelper.UpdateSquare(targetSquare, startPiece);
                BoardHelper.UpdateSquare(startSquare, Piece.None);

                BoardHelper.startPiece(startPiece, friendlyColorIndex, updateIndex, targetSquare);
                BoardHelper.RemovePiece(targetPiece, opponentColorIndex, targetSquare + 8 * direction);
                break;
            case MoveType.DoublePawn:
                BoardHelper.UpdateSquare(targetSquare, startPiece);
                BoardHelper.UpdateSquare(startSquare, Piece.None);

                BoardHelper.startPiece(startPiece, friendlyColorIndex, updateIndex, targetSquare);
                EnPassantTargetSquare = (startSquare + targetSquare) / 2;
                break;
            case MoveType.Promote:
                BoardHelper.UpdateSquare(targetSquare, promotePiece | ColorToMove);
                BoardHelper.UpdateSquare(startSquare, Piece.None);

                BoardHelper.AddPiece(promotePiece, friendlyColorIndex, targetSquare);
                BoardHelper.RemovePiece(Piece.Pawn, friendlyColorIndex, startSquare);
                break;
            case MoveType.CaptureAndPromote:
                BoardHelper.UpdateSquare(targetSquare, promotePiece | ColorToMove);
                BoardHelper.UpdateSquare(startSquare, Piece.None);

                BoardHelper.AddPiece(promotePiece, friendlyColorIndex, targetSquare);
                BoardHelper.RemovePiece(Piece.Pawn, friendlyColorIndex, startSquare);
                BoardHelper.RemovePiece(targetPiece, opponentColorIndex, targetSquare);
                break;
            case MoveType.Castle:
                BoardHelper.UpdateSquare(targetSquare, startPiece);
                BoardHelper.UpdateSquare(startSquare, Piece.None);

                BoardHelper.startPiece(startPiece, friendlyColorIndex, updateIndex, targetSquare);
                if (BoardHelper.File(targetSquare) == 6) { 
                    // King Side Castle
                    BoardHelper.UpdateSquare(targetSquare + 1, Piece.None);
                    BoardHelper.UpdateSquare(targetSquare - 1, Piece.Rook | ColorToMove);
                    
                    BoardHelper.RemovePiece(Piece.Rook, friendlyColorIndex, targetSquare + 1);
                    BoardHelper.AddPiece(Piece.Rook, friendlyColorIndex, targetSquare - 1);
                } else { 
                    // Queen Side castle
                    BoardHelper.UpdateSquare(targetSquare - 2, Piece.None);
                    BoardHelper.UpdateSquare(targetSquare + 1, Piece.Rook | ColorToMove);
                    
                    BoardHelper.RemovePiece(Piece.Rook, friendlyColorIndex, targetSquare - 2);
                    BoardHelper.AddPiece(Piece.Rook, friendlyColorIndex, targetSquare + 1);
                }

                if (WhiteToMove) {
                    WhiteQueenSideCastleAvailable = false;
                    WhiteKingSideCastleAvailable = false;
                } else {
                    BlackQueenSideCastleAvailable = false;
                    BlackKingSideCastleAvailable = false;
                }
                break;
            case MoveType.Capture:
                if (Piece.IsType(targetPiece, Piece.Rook)) {
                    if (WhiteToMove) {
                        if (BoardHelper.File(targetSquare) == 7 & BlackKingSideCastleAvailable) {
                            BlackKingSideCastleAvailable = false;
                        } else if (BoardHelper.File(targetSquare) == 0 & BlackQueenSideCastleAvailable) {
                            BlackQueenSideCastleAvailable = false;
                        }
                    } else {
                        if (BoardHelper.File(targetSquare) == 7 & WhiteKingSideCastleAvailable) {
                            WhiteKingSideCastleAvailable = false;
                        } else if (BoardHelper.File(targetSquare) == 0 & WhiteQueenSideCastleAvailable) {
                            WhiteQueenSideCastleAvailable = false;
                        }
                    }
                }
                BoardHelper.UpdateSquare(targetSquare, startPiece);
                BoardHelper.UpdateSquare(startSquare, Piece.None);

                BoardHelper.startPiece(startPiece, friendlyColorIndex, updateIndex, targetSquare);
                BoardHelper.RemovePiece(targetPiece, opponentColorIndex, targetSquare);
                break;
            default:
                // キャスリング解除
                if (Piece.IsType(Square[startSquare], Piece.King)) {
                    if (WhiteToMove & (WhiteQueenSideCastleAvailable || WhiteKingSideCastleAvailable)) {
                        WhiteQueenSideCastleAvailable = false;
                        WhiteKingSideCastleAvailable = false;
                    } else if (!WhiteToMove & (BlackQueenSideCastleAvailable || BlackKingSideCastleAvailable)) {
                        BlackQueenSideCastleAvailable = false;
                        BlackKingSideCastleAvailable = false;
                    }
                } else if (Piece.IsType(Square[startSquare], Piece.Rook)) {
                    if (WhiteToMove) {
                        if (BoardHelper.File(startSquare) == 7 & WhiteKingSideCastleAvailable) {
                            WhiteKingSideCastleAvailable = false;
                        } else if (BoardHelper.File(startSquare) == 0 & WhiteQueenSideCastleAvailable) {
                            WhiteQueenSideCastleAvailable = false;
                        }
                    } else {
                        if (BoardHelper.File(startSquare) == 7 & BlackKingSideCastleAvailable) {
                            BlackKingSideCastleAvailable = false;
                        } else if (BoardHelper.File(startSquare) == 0 & BlackQueenSideCastleAvailable) {
                            BlackQueenSideCastleAvailable = false;
                        }
                    }
                }
                BoardHelper.UpdateSquare(targetSquare, startPiece);
                BoardHelper.UpdateSquare(startSquare, Piece.None);

                BoardHelper.startPiece(startPiece, friendlyColorIndex, updateIndex, targetSquare);
                break;
        }

        // 手番の更新
        ColorToMove ^= Piece.White ^ Piece.Black;
    }

    public static void UnmakeMove(Move move) {
        // 手番の更新
        ColorToMove ^= Piece.White ^ Piece.Black;

        int type = move.Type;
        
        int startSquare = move.StartSquare;
        int startPiece = Square[StartSquare];
        int targetSquare = move.TargetSquare;
        int targetPiece = move.TargetPiece;

        switch (type) {
            case MoveType.Enpassant:
                int direction = WhiteToMove ? -1 : 1;
                Square[startSquare] = Square[targetSquare];
                Square[targetSquare + 8 * direction] = Piece.Pawn | BoardHelper.OpponentColor();
                Square[targetSquare] = targetPiece;
                break;
            case MoveType.Promote:
            case MoveType.CaptureAndPromote:
                Square[startSquare] = Piece.Pawn | ColorToMove;
                Square[targetSquare] = targetPiece; 
                break;
            case MoveType.Castle:
                Square[startSquare] = Square[targetSquare];
                Square[targetSquare] = targetPiece;
                if (BoardHelper.File(targetSquare) == 6) {
                    // short castle
                    Square[targetSquare + 1] = Piece.Rook | ColorToMove;
                    Square[targetSquare - 1] = Piece.None;
                } else { 
                    // long castle
                    Square[targetSquare - 2] = Piece.Rook | ColorToMove;
                    Square[targetSquare + 1] = Piece.None;
                }
                break;
            default:
                Square[startSquare] = Square[targetSquare];
                Square[targetSquare] = targetPiece;
                break;
        }

        EnPassantTargetSquare = move.CacheEnPassantTargetSquare;
        WhiteQueenSideCastleAvailable = move.CacheWhiteQueenSideCastleAvailable;
        WhiteKingSideCastleAvailable = move.CacheWhiteKingSideCastleAvailable;
        BlackQueenSideCastleAvailable = move.CacheBlackQueenSideCastleAvailable;
        BlackKingSideCastleAvailable = move.CacheBlackKingSideCastleAvailable;
    }

}

public static class BoardHelper {
    public static void UpdateSquare(int square, int piece) {
        Board.Square[square] = piece;
    }

    public static void AddPiece(int piece, int colorIndex, int squareToAdd) {
        switch (Piece.Type(piece)) {
            case Piece.Pawn:
                Board.Pawns[colorIndex].Add(squareToAdd);
                break;
            case Piece.Bishop:
                Board.Bishops[colorIndex].Add(squareToAdd);
                break;
            case Piece.Rook:
                Board.Rooks[colorIndex].Add(squareToAdd);
                break;
            case Piece.Knight:
                Board.Knights[colorIndex].Add(squareToAdd);
                break;
            case Piece.Queen:
                Board.Queens[colorIndex].Add(squareToAdd);
                break;
            case Piece.King:
                Board.Kings[colorIndex].Add(squareToAdd);
                break;
        }
    }

    public static void RemovePiece(int piece, int colorIndex, int squareToRemove) {
        switch (Piece.Type(piece)) {
            case Piece.Pawn:
                Board.Pawns[colorIndex].Remove(squareToRemove);
                break;
            case Piece.Bishop:
                Board.Bishops[colorIndex].Remove(squareToRemove);
                break;
            case Piece.Rook:
                Board.Rooks[colorIndex].Remove(squareToRemove);
                break;
            case Piece.Knight:
                Board.Knights[colorIndex].Remove(squareToRemove);
                break;
            case Piece.Queen:
                Board.Queens[colorIndex].Remove(squareToRemove);
                break;
            case Piece.King:
                Board.Kings[colorIndex].Remove(squareToRemove);
                break;
        }
    }

    public static void startPiece(int piece, int colorIndex, int index, int newSquare) {
        switch (Piece.Type(piece)) {
            case Piece.Pawn:
                Board.Pawns[colorIndex][index] = newSquare;
                break;
            case Piece.Bishop:
                Board.Bishops[colorIndex][index] = newSquare;
                break;
            case Piece.Rook:
                Board.Rooks[colorIndex][index] = newSquare;
                break;
            case Piece.Knight:
                Board.Knights[colorIndex][index] = newSquare;
                break;
            case Piece.Queen:
                Board.Queens[colorIndex][index] = newSquare;
                break;
            case Piece.King:
                Board.Kings[colorIndex][index] = newSquare;
                break;
        }
    }

    public static int ColorIndexFromPiece(int piece) {
        if (Piece.IsColor(piece, Piece.White)) {
            return Board.WhiteIndex;
        } else if (Piece.IsColor(piece, Piece.Black)) {
            return Board.BlackIndex;
        }
        return -1;
    }

    public static int FriendlyColor() {
        return Board.ColorToMove;
    }

    public static int OpponentColor() {
        return Board.WhiteToMove ? Piece.Black : Piece.White;
    }

    public static int OppositeColor(int color) {
        return color == Piece.White ? Piece.Black : Piece.White;
    }

    public static bool IsLightSquare (int index) {
        return (File(index) + Rank(index)) % 2 != 0;
    }

    public static int Rank (int index) {
        return index / 8;
    }

    public static int File (int index) {
        return index % 8;
    }

    public static int SquareIndex(int rank, int file) {
        return rank * 8 + file;
    }
    
    public static bool IllegalSquare(int square) {
        return 0 > square || square > 63;
    }

    public static int FindSquareByPiece(int piece) {
        return Array.FindIndex(Board.Square, p => p == piece);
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

    public static string FromSquareIndexToString(int square, int promotionPiece) {
        char fileSymbol = symbolFromFile[File(square)];
        string rankSymbol = (Rank(square) + 1).ToString();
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

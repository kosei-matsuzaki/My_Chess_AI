using System.Collections.Generic;
using UnityEngine;
using System;
using System.Linq;

public static class Board
{
    public static int[] Square;
    public const string startFEN = "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1";
    //public const string startFEN = "8/2p5/3p4/KP5r/1R3p1k/8/4P1P1/8 w KQkq - 0 1";
    public const string testFEN = "rnbq1k1r/pp1Pbppp/2p5/8/2B5/8/PPP1NnPP/RNBQK2R w KQ - 1 8";
    public static int ColorToMove = Piece.White;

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

        InitializePiecesFromFen(testFEN);
        MoveGenerator.GenerateMoves();
    }

    public static void InitializePiecesFromFen (string fen) {
        var pieceTypeFromSymbol = new Dictionary<char, int> () {
            ['k'] = Piece.King, ['p'] = Piece.Pawn, ['n'] = Piece.Knight,
            ['b'] = Piece.Bishop, ['r'] = Piece.Rook, ['q'] = Piece.Queen
        }; 
        var rankFromSymbol = new Dictionary<char, int> () {
            ['a'] = 0, ['b'] = 1, ['c'] = 2,
            ['d'] = 3, ['e'] = 4, ['f'] = 5, ['g'] = 6, ['h'] = 7
        };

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
                    Square[SquareIndex(rank, file)] = pieceType | pieceColor;
                    file ++;
                }
            }
        }

        string colorToMove = fen.Split(' ')[1];
        ColorToMove = colorToMove == "w" ? Piece.White : Piece.Black;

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
        file = 0; rank = 0;
        foreach (char symbol in enPassant) {
            if (symbol == '-') {
                EnPassantTargetSquare = -1;
                break;
            } else {
                if (char.IsDigit(symbol)) {
                    file = (int) char.GetNumericValue(symbol) - 1;
                } else {
                    rank = rankFromSymbol[char.ToLower(symbol)];
                }
            }
            EnPassantTargetSquare = rank * 8 + file;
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
        int startSquare = move.StartSquare;
        int targetSquare = move.TargetSquare;
        int targetPiece = move.TargetPiece;
        int promotePiece = move.PromotePiece;

        // アンパサン
        if (EnPassantTargetSquare != -1) {
            EnPassantTargetSquare = -1;
        }
        
        if (type == MoveType.Enpassant) {
            int direction = Piece.IsColor(ColorToMove, Piece.White) ? -1 : 1;
            Square[targetSquare + 8 * direction] = Piece.None;
            Square[targetSquare] = Square[startSquare];
            Square[startSquare] = Piece.None;
            EnPassantTargetSquare = -1;
        } 
        // ダブルポーン
        else if (type == MoveType.DoublePawn) {
            Square[targetSquare] = Square[startSquare];
            Square[startSquare] = Piece.None;
            EnPassantTargetSquare = (startSquare + targetSquare) / 2;
        }
        // プロモーション
        else if (type == MoveType.Promote || type == MoveType.CaptureAndPromote) {
            Square[targetSquare] = promotePiece | ColorToMove;
            Square[startSquare] = Piece.None;
        }
        // キャスリング
        else if (type == MoveType.Castle) {
            Square[targetSquare] = Square[startSquare];
            Square[startSquare] = Piece.None;
            if (File(targetSquare) == 6) { 
                // short castle
                Square[targetSquare + 1] = Piece.None;
                Square[targetSquare - 1] = Piece.Rook | ColorToMove;
            } else { 
                // long castle
                Square[targetSquare - 2] = Piece.None;
                Square[targetSquare + 1] = Piece.Rook | ColorToMove;
            }

            if (Piece.IsColor(ColorToMove, Piece.White)) {
                WhiteQueenSideCastleAvailable = false;
                WhiteKingSideCastleAvailable = false;
            } else {
                BlackQueenSideCastleAvailable = false;
                BlackKingSideCastleAvailable = false;
            }
        } 
        // キャプチャ
        else if (type == MoveType.Capture) {
            if (Piece.IsType(targetPiece, Piece.Rook)) {
                if (Piece.IsColor(ColorToMove, Piece.White)) {
                    if (File(targetSquare) == 7 & BlackKingSideCastleAvailable) {
                        BlackKingSideCastleAvailable = false;
                    } else if (File(targetSquare) == 0 & BlackQueenSideCastleAvailable) {
                        BlackQueenSideCastleAvailable = false;
                    }
                } else {
                    if (File(targetSquare) == 7 & WhiteKingSideCastleAvailable) {
                        WhiteKingSideCastleAvailable = false;
                    } else if (File(targetSquare) == 0 & WhiteQueenSideCastleAvailable) {
                        WhiteQueenSideCastleAvailable = false;
                    }
                }
            }
            Square[targetSquare] = Square[startSquare];
            Square[startSquare] = Piece.None;
        }
        // その他の動き
        else {
            // キャスリング解除
            if (Piece.IsType(Square[startSquare], Piece.King)) {
                if (Piece.IsColor(ColorToMove, Piece.White) & (WhiteQueenSideCastleAvailable || WhiteKingSideCastleAvailable)) {
                    WhiteQueenSideCastleAvailable = false;
                    WhiteKingSideCastleAvailable = false;
                } else if (Piece.IsColor(ColorToMove, Piece.Black) & (BlackQueenSideCastleAvailable || BlackKingSideCastleAvailable)) {
                    BlackQueenSideCastleAvailable = false;
                    BlackKingSideCastleAvailable = false;
                }
            } else if (Piece.IsType(Square[startSquare], Piece.Rook)) {
                if (Piece.IsColor(ColorToMove, Piece.White)) {
                    if (File(startSquare) == 7 & WhiteKingSideCastleAvailable) {
                        WhiteKingSideCastleAvailable = false;
                    } else if (File(startSquare) == 0 & WhiteQueenSideCastleAvailable) {
                        WhiteQueenSideCastleAvailable = false;
                    }
                } else {
                    if (File(startSquare) == 7 & BlackKingSideCastleAvailable) {
                        BlackKingSideCastleAvailable = false;
                    } else if (File(startSquare) == 0 & BlackQueenSideCastleAvailable) {
                        BlackQueenSideCastleAvailable = false;
                    }
                }
            }
            Square[targetSquare] = Square[startSquare];
            Square[startSquare] = Piece.None;
        }

        // 手番の更新
        ColorToMove ^= Piece.White ^ Piece.Black;
    }

    public static void UnmakeMove(Move move) {
        // 手番の更新
        ColorToMove ^= Piece.White ^ Piece.Black;

        int type = move.Type;
        int startSquare = move.StartSquare;
        int targetSquare = move.TargetSquare;
        int targetPiece = move.TargetPiece;
        // アンパサン
        if (type == MoveType.Enpassant) {
            int direction = Piece.IsColor(ColorToMove, Piece.White) ? -1 : 1;
            Square[startSquare] = Square[targetSquare];
            Square[targetSquare + 8 * direction] = Piece.Pawn | OpponentColor();
            Square[targetSquare] = targetPiece;
        }
        // プロモーション
        else if (type == MoveType.Promote) {
            Square[startSquare] = Piece.Pawn | ColorToMove;
            Square[targetSquare] = targetPiece;
        } 
        else if (type == MoveType.CaptureAndPromote) {
            Square[startSquare] = Piece.Pawn | ColorToMove;
            Square[targetSquare] = targetPiece;
        }
        // キャスリング
        else if (type == MoveType.Castle) {
            Square[startSquare] = Square[targetSquare];
            Square[targetSquare] = targetPiece;
            if (File(targetSquare) == 6) {
                // short castle
                Square[targetSquare + 1] = Piece.Rook | ColorToMove;
                Square[targetSquare - 1] = Piece.None;
            } else { 
                // long castle
                Square[targetSquare - 2] = Piece.Rook | ColorToMove;
                Square[targetSquare + 1] = Piece.None;
            }
        } 
        // その他の動き
        else {
            Square[startSquare] = Square[targetSquare];
            Square[targetSquare] = targetPiece;
        }
        EnPassantTargetSquare = move.CacheEnPassantTargetSquare;
        WhiteQueenSideCastleAvailable = move.CacheWhiteQueenSideCastleAvailable;
        WhiteKingSideCastleAvailable = move.CacheWhiteKingSideCastleAvailable;
        BlackQueenSideCastleAvailable = move.CacheBlackQueenSideCastleAvailable;
        BlackKingSideCastleAvailable = move.CacheBlackKingSideCastleAvailable;
    }

    public static int FriendlyColor() {
        return ColorToMove;
    }

    public static int OpponentColor() {
        return ColorToMove == Piece.White ? Piece.Black : Piece.White;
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
        if (0 > square || square > 63) {
            return true;
        }
        return false;
    }

    public static int FindSquareByPiece(int piece) {
        return Array.FindIndex(Square, p => p == piece);
    }
}
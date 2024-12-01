using System.Collections.Generic;
using UnityEngine;
using System;
using System.Linq;

public static class Board
{
    public static int[] Square;
    public const string startFEN = "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1";

    public static int ColorToMove;

    public static event Action PieceUpdateCallback;
    public static event Action BoardUpdateCallback;

    public static int PreviousStartSquare;
    public static int StartSquare;
    public static int TargetSquare;


    public static int EnPassantTargetSquare = -1;
    public static bool WhiteLongCastleAvailable = true;
    public static bool WhiteShortCastleAvailable = true;
    public static bool BlackShortCastleAvailable = true;
    public static bool BlackLongCastleAvailable = true;

    static Board()
    {
        Square = new int[64];

        ColorToMove = Piece.White;
        PreviousStartSquare = -1;
        StartSquare = -1;
        TargetSquare = -1;

        InitializePiecesFromFen(startFEN);
        MoveData.GenerateLegalMoves();
    }

    public static void InitializePiecesFromFen (string fen) {
        var pieceTypeFromSymbol = new Dictionary<char, int> () {
            ['k'] = Piece.King, ['p'] = Piece.Pawn, ['n'] = Piece.Knight,
            ['b'] = Piece.Bishop, ['r'] = Piece.Rook, ['q'] = Piece.Queen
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
        MoveData.GenerateLegalMoves();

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
        else if (type == MoveType.Promote) {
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
                Square[targetSquare - 1] = Piece.None;
                Square[targetSquare + 1] = Piece.Rook | ColorToMove;
            }

            if (Piece.IsColor(ColorToMove, Piece.White)) {
                WhiteLongCastleAvailable = false;
                WhiteShortCastleAvailable = false;
            } else {
                BlackLongCastleAvailable = false;
                BlackShortCastleAvailable = false;
            }
        } 
        // キャプチャ
        else if (type == MoveType.Capture) {
            if (Piece.IsType(targetPiece, Piece.Rook)) {
                if (Piece.IsColor(ColorToMove, Piece.White)) {
                    if (File(targetSquare) == 7 & BlackShortCastleAvailable) {
                        BlackShortCastleAvailable = false;
                    } else if (File(targetSquare) == 0 & BlackLongCastleAvailable) {
                        BlackLongCastleAvailable = false;
                    }
                } else {
                    if (File(targetSquare) == 7 & WhiteShortCastleAvailable) {
                        WhiteShortCastleAvailable = false;
                    } else if (File(targetSquare) == 0 & WhiteLongCastleAvailable) {
                        WhiteLongCastleAvailable = false;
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
                if (Piece.IsColor(ColorToMove, Piece.White) & (WhiteLongCastleAvailable || WhiteShortCastleAvailable)) {
                    WhiteLongCastleAvailable = false;
                    WhiteShortCastleAvailable = false;
                } else if (Piece.IsColor(ColorToMove, Piece.Black) & (BlackLongCastleAvailable || BlackShortCastleAvailable)) {
                    BlackLongCastleAvailable = false;
                    BlackShortCastleAvailable = false;
                }
            } else if (Piece.IsType(Square[startSquare], Piece.Rook)) {
                if (Piece.IsColor(ColorToMove, Piece.White)) {
                    if (File(startSquare) == 7 & WhiteShortCastleAvailable) {
                        WhiteShortCastleAvailable = false;
                    } else if (File(startSquare) == 0 & WhiteLongCastleAvailable) {
                        WhiteLongCastleAvailable = false;
                    }
                } else {
                    if (File(startSquare) == 7 & BlackShortCastleAvailable) {
                        BlackShortCastleAvailable = false;
                    } else if (File(startSquare) == 0 & BlackLongCastleAvailable) {
                        BlackLongCastleAvailable = false;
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
                Square[targetSquare - 1] = Piece.Rook | ColorToMove;
                Square[targetSquare + 1] = Piece.None;
            }
        } 
        // その他の動き
        else {
            Square[startSquare] = Square[targetSquare];
            Square[targetSquare] = targetPiece;
        }
        EnPassantTargetSquare = move.CacheEnPassantTargetSquare;
        WhiteLongCastleAvailable = move.CacheWhiteLongCastleAvailable;
        WhiteShortCastleAvailable = move.CacheWhiteShortCastleAvailable;
        BlackLongCastleAvailable = move.CacheBlackLongCastleAvailable;
        BlackShortCastleAvailable = move.CacheBlackShortCastleAvailable;
    }

    public static int FreindlyColor() {
        return ColorToMove;
    }

    public static int OpponentColor() {
        return ColorToMove == Piece.White ? Piece.Black : Piece.White;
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
using System.Collections.Generic;
using UnityEngine;
using System;

public static class Piece {
    public const int None = 0;
    public const int King = 1;
    public const int Pawn = 2;
    public const int Knight = 3;
    public const int Bishop = 4;
    public const int Rook = 5;
    public const int Queen = 6;

    public const int Type = 7;
    public const int White = 8;
    public const int Black = 16;

    public const int Start = 256;
    public const int Target = 512;
}
public static class Board
{
    public static int[] Square;
    public const string startFEN = "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1";
    public static string FEN;

    public static event Action PieceUpdateCallback;
    public static event Action BoardUpdateCallback;

    static Board()
    {
        Square = new int[64];
        FEN = startFEN;
        LoadPositionFromFen(FEN);
    }

    public static void LoadPositionFromFen (string fen) {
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
                    Square[rank * 8 + file] = pieceType | pieceColor;
                    file ++;
                }
            }
        }
    }

    public static void ResetBoard() {
        // マスの色のリセット
        for (int i = 0; i < Square.Length; i++) {
            Square[i] &= ~(Piece.Start | Piece.Target);
        }
        BoardUpdateCallback.Invoke();
    }

    public static void UpdateBoard(int index, int piece, bool needReset) {
        // マスの色の更新
        if (needReset) {
            for (int i = 0; i < Square.Length; i++) {
                Square[i] &= ~(Piece.Start | Piece.Target);
            }
        }
        Square[index] |= piece;

        BoardUpdateCallback.Invoke();
    }

    public static void UpdatePieces(int start, int target) {
        // ボードの更新
        Square[target] = Square[start];
        Square[start] = Piece.None;
        
        // ボードの再描画
        PieceUpdateCallback.Invoke();
    }
}
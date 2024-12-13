public readonly struct GameState
{
    public readonly int capturedPieceType;
    public readonly int enPassantSquare;
    public readonly int castlingRights;
    public readonly ulong zobristKey;

    public const int ClearWhiteKingsideMask = 0b1110;
    public const int ClearWhiteQueensideMask = 0b1101;
    public const int ClearBlackKingsideMask = 0b1011;
    public const int ClearBlackQueensideMask = 0b0111;

    public GameState(int capturedPieceType, int enPassantSquare, int castlingRights, ulong zobristKey)
    {
        this.capturedPieceType = capturedPieceType;
        this.enPassantSquare = enPassantSquare;
        this.castlingRights = castlingRights;
        this.zobristKey = zobristKey;
    }

    public bool HasKingsideCastleRight(bool white)
    {
        int mask = white ? 1 : 4;
        return (castlingRights & mask) != 0;
    }

    public bool HasQueensideCastleRight(bool white)
    {
        int mask = white ? 2 : 8;
        return (castlingRights & mask) != 0;
    }

}
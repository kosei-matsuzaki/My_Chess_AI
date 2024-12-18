public readonly struct GameState
{
    public readonly int capturedPieceType;
    public readonly int enPassantSquare;
    public readonly int castlingRights;
    public readonly ulong zobristKey;
    public readonly int fiftyMoveRuleCount;
    public readonly int plyCount;
    
    public const int WhiteKingsideMask = 0b0001;
    public const int WhiteQueensideMask = 0b0010;
    public const int BlackKingsideMask = 0b0100;
    public const int BlackQueensideMask = 0b1000;
    public const int ClearWhiteKingsideMask = 0b1110;
    public const int ClearWhiteQueensideMask = 0b1101;
    public const int ClearBlackKingsideMask = 0b1011;
    public const int ClearBlackQueensideMask = 0b0111;

    public GameState(int capturedPieceType, int enPassantSquare, int castlingRights, int fiftyMoveRuleCount, int plyCount, ulong zobristKey)
    {
        this.capturedPieceType = capturedPieceType;
        this.enPassantSquare = enPassantSquare;
        this.castlingRights = castlingRights;
        this.fiftyMoveRuleCount = fiftyMoveRuleCount;
        this.plyCount = plyCount;
        this.zobristKey = zobristKey;
    }

    public bool HasKingsideCastleRight(bool isWhite)
    {
        int mask = isWhite ? WhiteKingsideMask : BlackKingsideMask;
        return (castlingRights & mask) != 0;
    }

    public bool HasQueensideCastleRight(bool isWhite)
    {
        int mask = isWhite ? WhiteQueensideMask : BlackQueensideMask;
        return (castlingRights & mask) != 0;
    }

}
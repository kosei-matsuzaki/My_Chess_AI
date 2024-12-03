public static class Evaluator {
    const int pawnValue = 100;
    const int knightValue = 300;
    const int bishopValue = 300;
    const int rookValue = 500;
    const int queenValue = 900;

    public static int Evaluate() {
        int whiteEval = CountMaterial (Board.WhiteIndex);
        int blackEval = CountMaterial (Board.BlackIndex);

        int evaluation = whiteEval - blackEval;

        int perspective = Board.IsWhiteToMove ? 1 : -1;
        return evaluation * perspective;
    }

    static int CountMaterial (int colorIndex) {
        return 0;
    }
}
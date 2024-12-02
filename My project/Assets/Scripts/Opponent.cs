using System.Collections.Generic;

public struct OpponentAttack {
    public readonly HashSet<int> AttackingSquares;
    public readonly HashSet<int> CheckingPiecesSquares;
    public readonly HashSet<int> CheckingLineSquares;
    public readonly List<HashSet<int>> PinningLineSquares;
    public readonly int EnpassantExceptionTargetSquare; // 例外となる場合のアンパサンのTargetSquareを保持

    public OpponentAttack(HashSet<int> attackingSquares, HashSet<int> checkingPiecesSquares, HashSet<int> checkingLineSquares, List<HashSet<int>> pinningLineSquares, int enPassantException)
    {
        AttackingSquares = attackingSquares;
        CheckingPiecesSquares = checkingPiecesSquares;
        CheckingLineSquares = checkingLineSquares;
        PinningLineSquares = pinningLineSquares;
        EnpassantExceptionTargetSquare = enPassantException;
    }
}

public class OpponentData {
    private static HashSet<int> attackingSquares;
    private static HashSet<int> checkingPiecesSquares;
    private static HashSet<int> checkingLineSquares;
    private static List<HashSet<int>> pinningLineSquares;
    private static int enpassantExceptionTargetSquare;
    public static OpponentAttack ResolveOpponentAttack() {
        attackingSquares = new HashSet<int> ();
        checkingPiecesSquares = new HashSet<int> ();
        checkingLineSquares = new HashSet<int> ();
        pinningLineSquares = new List<HashSet<int>> ();
        

        for (int startSquare = 0; startSquare < 64; startSquare ++) {
            int piece = Board.Square[startSquare];
            if (Piece.IsColor(piece, Board.OpponentColor())) {
                if (Piece.IsSlidingPiece(piece)) {
                    ResolveSlidingMoves(startSquare, piece);
                } else if (Piece.IsType(piece, Piece.Pawn)) {
                    ResolvePawnMoves(startSquare);
                } else if (Piece.IsType(piece, Piece.King))  {
                    ResolveKingMoves(startSquare);
                } else if (Piece.IsType(piece, Piece.Knight))  {
                    ResolveKnightMoves(startSquare);
                }
            }
        }
        return new OpponentAttack(attackingSquares, checkingPiecesSquares, checkingLineSquares, pinningLineSquares, enpassantExceptionTargetSquare);
    }

    static void ResolveSlidingMoves(int startSquare, int piece) {
        int startDirIndex = Piece.IsType (piece, Piece.Bishop) ? 4 : 0;
        int endDirIndex = Piece.IsType(piece, Piece.Rook) ? 4 : 8;

        for (int directionIndex = startDirIndex; directionIndex < endDirIndex; directionIndex++) {
            // キャッシュの初期化
            HashSet<int> cacheSquares = new HashSet<int>
            {
                startSquare
            };
            bool pinned = false;
            bool needSearchOverKing = false;
            bool needSearchEnPassantExecption = false;
            int enPassantExceptionSquare = 0;
            int enPassantExceptionColor = 0;

            int enPassantRank = Piece.IsColor(Board.OpponentColor(), Piece.White) ? 3 : 4;
            int direction = MoveData.DirectionOffsets[directionIndex];

            for (int n = 0; n < MoveData.NumSquaresToEdge[startSquare][directionIndex]; n++) {
                int targetSquare = startSquare + MoveData.DirectionOffsets[directionIndex] * (n + 1);
                int pieceOnTargetSquare = Board.Square[targetSquare];

                // アンパサンによる例外調査
                if (needSearchEnPassantExecption) {
                    // 例外条件に該当
                    if (Piece.IsType(pieceOnTargetSquare, Piece.Pawn) & Piece.IsColor(pieceOnTargetSquare, Board.OppositeColor(enPassantExceptionColor))) {
                        for (int i = n + 1; i < MoveData.NumSquaresToEdge[startSquare][directionIndex]; i++) {
                            int target = startSquare + MoveData.DirectionOffsets[directionIndex] * (i + 1);
                            int pieceOnTarget = Board.Square[target];
                            // 自分のキングに到達したらアンパサン例外対象に追加し、探索終了
                            if (Piece.IsType(pieceOnTarget, Piece.King) & Piece.IsColor(pieceOnTarget, Board.FriendlyColor())) {
                                int dir = Piece.IsColor(Board.OpponentColor(), Piece.White) ? -1 : 1;
                                enpassantExceptionTargetSquare = enPassantExceptionSquare + 8 * dir;
                                break;
                            } 
                            // その他のピースに当たったら対象外により、探索終了
                            else if (pieceOnTarget != Piece.None) {
                                break;
                            }
                        }
                    } 
                    // ピンの探索を行う
                    if (pinned) {
                        needSearchEnPassantExecption = false;
                    } else {
                        break;
                    }
                }

                // キングの先の探索中
                if (needSearchOverKing) {
                    if (pieceOnTargetSquare != Piece.None) {
                        break;
                    } else {
                        // 攻撃対象マスに追加し、以降の処理をスキップ
                        attackingSquares.Add(targetSquare);
                        continue;
                    }
                }

                // ピン状態でない場合
                if (!pinned) {
                    // ピンの探索中でなければ攻撃対象マスに追加
                    attackingSquares.Add(targetSquare);

                    // 相手自身の駒があればその方向の探索終了
                    if (Piece.IsColor(pieceOnTargetSquare, Board.OpponentColor())) {
                        // 例外としてアンパサンによるピン解除のチェック
                        if (Piece.IsType(pieceOnTargetSquare, Piece.Pawn) & Board.Rank(targetSquare) == enPassantRank & (direction == 1 || direction == -1)) {
                            needSearchEnPassantExecption = true;
                            enPassantExceptionColor = Board.OpponentColor();
                            enPassantExceptionSquare = targetSquare;
                            continue;
                        }
                        break;
                    }

                    // 自分の駒があった場合
                    if (Piece.IsColor(pieceOnTargetSquare, Board.FriendlyColor())) {
                        // チェックの場合
                        // チェックラインとチェックピースを更新し、キングの先の探索を行う
                        if (Piece.IsType(pieceOnTargetSquare, Piece.King)) {
                            checkingPiecesSquares.Add(startSquare);
                            foreach(int target in cacheSquares) {
                                checkingLineSquares.Add(target);
                            }
                            needSearchOverKing = true;
                            continue;
                        } else {
                            // ピン状態とする
                            pinned = true;

                            // 例外としてアンパサンによるピン解除のチェック
                            if (Piece.IsType(pieceOnTargetSquare, Piece.Pawn) & Board.Rank(targetSquare) == enPassantRank & (direction == 1 || direction == -1)) {
                                needSearchEnPassantExecption = true;
                                enPassantExceptionColor = Board.FriendlyColor();
                                enPassantExceptionSquare = targetSquare + direction;
                            }
                        }
                    }
                    // 探索継続の場合はキャッシュの追加
                    cacheSquares.Add(targetSquare);
                }
                // ピン状態の場合
                else {
                    // ピースがあった場合
                    if (pieceOnTargetSquare != Piece.None) {
                        // ピン列に自分のキングがあった場合
                        if (Piece.IsType(pieceOnTargetSquare, Piece.King) & Piece.IsColor(pieceOnTargetSquare, Board.FriendlyColor())) {
                            // ピン列に追加
                            pinningLineSquares.Add(cacheSquares);
                            break;
                        } else {
                            // ピンにはなっていないので探索終了
                            break;
                        }
                    }
                    // 探索継続の場合はキャッシュの追加
                    cacheSquares.Add(targetSquare);
                }
            }
        }
    }

    static void ResolveKnightMoves(int startSquare) {
        foreach (int offset in MoveData.KnightOffsets) {        
            // 盤面外の場合はスキップ   
            int targetSquare = startSquare + offset;
            if (MoveData.InvalidOffsetForKnight(startSquare, targetSquare, offset)) continue;

            // 相手自身の駒があればスキップ
            int pieceOnTargetSquare = Board.Square[targetSquare];
            if (Piece.IsColor(pieceOnTargetSquare, Board.OpponentColor())) {
                continue;
            }

            // そうでなければ攻撃対象マスに追加
            attackingSquares.Add(targetSquare);

            // チェック状態ならチェックピースの更新をする
            if (Piece.IsColor(pieceOnTargetSquare, Board.FriendlyColor()) & Piece.IsType(pieceOnTargetSquare, Piece.King)) {
                checkingPiecesSquares.Add(startSquare);
            }
        }
    }

    static void ResolveKingMoves(int startSquare) {
        for (int directionIndex = 0; directionIndex < 8; directionIndex++) {
            // 盤面外の場合はスキップ
            int targetSquare = startSquare + MoveData.DirectionOffsets[directionIndex];
            if (MoveData.InvalidOffsetForKing(startSquare, targetSquare, MoveData.DirectionOffsets[directionIndex])) {
                continue;
            }
            
            // 相手自身の駒があればスキップ
            int pieceOnTargetSquare = Board.Square[targetSquare];
            if (Piece.IsColor(pieceOnTargetSquare, Board.OpponentColor())) {
                continue;
            }
            
            // そうでなければ攻撃対象マスに追加
            attackingSquares.Add(targetSquare);

            // チェック状態ならチェックピースの更新をする
            if (Piece.IsColor(pieceOnTargetSquare, Board.FriendlyColor()) & Piece.IsType(pieceOnTargetSquare, Piece.King)) {
                checkingPiecesSquares.Add(startSquare);
            }
        }
    }

    static void ResolvePawnMoves(int startSquare) { 
        foreach (int captureOffset in MoveData.PawnCaptureOffsets)
        {   
            // 不当なオフセットはスキップ
            int targetSquare = startSquare + captureOffset;
            if (MoveData.InvalidOffsetForPawnCapture(startSquare, targetSquare, captureOffset, Board.OpponentColor())) continue;

            //　相手自身の駒があればスキップ
            int pieceOnTargetSquare = Board.Square[targetSquare];
            if (Piece.IsColor(pieceOnTargetSquare, Board.OpponentColor())) {
                continue;
            }
            // そうでなければ攻撃対象マスに追加
            attackingSquares.Add(targetSquare);

            // チェック状態ならチェックピースの更新をする
            if (Piece.IsColor(pieceOnTargetSquare, Board.FriendlyColor()) & Piece.IsType(pieceOnTargetSquare, Piece.King)) {
                checkingPiecesSquares.Add(startSquare);
            }
        }
    }
}
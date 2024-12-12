using System.Collections.Generic;

public class Opponent {
    public static void ResolveOpponentAttack() 
    {
        Board.OpponentAttackingSquares = new HashSet<int> ();
        Board.OpponentAttackingSquaresByPawns = new HashSet<int> ();
        Board.OpponentCheckingPiecesCount = 0;
        Board.OpponentCheckRelatedSquares = new HashSet<int> ();
        Board.OpponentPinningSquaresLists = new List<HashSet<int>> ();
        
        // 相手側の次の手番での攻撃対象の検索
        // ポーン
        foreach (int pawnSquare in Board.PieceLists[Piece.Pawn | BoardHelper.OpponentColor()]) 
        {
            ResolvePawnMoves(pawnSquare);
        }
        // ルーク
        foreach (int rookSquare in Board.PieceLists[Piece.Rook | BoardHelper.OpponentColor()]) 
        {
            ResolveSlidingMoves(rookSquare, Piece.Rook);
        }
        // ビショップ
        foreach (int bishopSquare in Board.PieceLists[Piece.Bishop | BoardHelper.OpponentColor()]) 
        {
            ResolveSlidingMoves(bishopSquare, Piece.Bishop);
        }
        // クイーン
        foreach (int queenSquare in Board.PieceLists[Piece.Queen | BoardHelper.OpponentColor()]) 
        {
            ResolveSlidingMoves(queenSquare, Piece.Queen);
        }
        // ナイト
        foreach (int knightSquare in Board.PieceLists[Piece.Knight | BoardHelper.OpponentColor()]) 
        {
            ResolveKnightMoves(knightSquare);
        }
        // キング
        foreach (int kingSquare in Board.PieceLists[Piece.King | BoardHelper.OpponentColor()]) 
        {
            ResolveKingMoves(kingSquare);
        }
    }

    static void ResolveSlidingMoves(int startSquare, int piece) 
    {
        int startDirIndex = Piece.IsType (piece, Piece.Bishop) ? 4 : 0;
        int endDirIndex = Piece.IsType(piece, Piece.Rook) ? 4 : 8;

        int enPassantRank = Piece.IsColor(BoardHelper.OpponentColor(), Piece.White) ? 3 : 4;

        for (int directionIndex = startDirIndex; directionIndex < endDirIndex; directionIndex++) 
        {
            // キャッシュの初期化
            HashSet<int> cacheSquares = new HashSet<int>
            {
                startSquare
            };
            bool pinned = false;
            bool isChecking = false;
            bool needSearchEnPassantExecption = false;
            int enPassantExceptionSquare = 0;
            int enPassantExceptionColor = 0;

            int direction = PieceMove.DirectionOffsets[directionIndex];

            for (int n = 0; n < PieceMove.NumSquaresToEdge[startSquare][directionIndex]; n++) 
            {
                int targetSquare = startSquare + PieceMove.DirectionOffsets[directionIndex] * (n + 1);
                int pieceOnTargetSquare = Board.Square[targetSquare];

                // アンパサンによる例外調査
                if (needSearchEnPassantExecption) 
                {
                    // 例外条件に該当
                    if (Piece.IsType(pieceOnTargetSquare, Piece.Pawn) && Piece.IsColor(pieceOnTargetSquare, BoardHelper.OppositeColor(enPassantExceptionColor))) 
                    {
                        for (int i = n + 1; i < PieceMove.NumSquaresToEdge[startSquare][directionIndex]; i++) 
                        {
                            int target = startSquare + PieceMove.DirectionOffsets[directionIndex] * (i + 1);
                            int pieceOnTarget = Board.Square[target];
                            // 自分のキングに到達したらアンパサン例外対象に追加し、探索終了
                            if (Piece.IsType(pieceOnTarget, Piece.King) && Piece.IsColor(pieceOnTarget, BoardHelper.FriendlyColor())) 
                            {
                                int dir = Piece.IsColor(BoardHelper.OpponentColor(), Piece.White) ? -1 : 1;
                                Board.OpponentEnpassantExceptionTargetSquare = enPassantExceptionSquare + 8 * dir;
                                break;
                            } 
                            // その他のピースに当たったら対象外により、探索終了
                            else if (pieceOnTarget != Piece.None) 
                                break;
                        }
                    } 
                    // ピンの探索を行う
                    if (pinned) 
                        needSearchEnPassantExecption = false;

                    else break;
                }

                // ピン状態でない場合
                if (!pinned) 
                {
                    // 攻撃対象マスとキャッシュの追加
                    Board.OpponentAttackingSquares.Add(targetSquare);
                    cacheSquares.Add(targetSquare);

                    // 相手自身の駒があればその方向の探索終了
                    if (Piece.IsColor(pieceOnTargetSquare, BoardHelper.OpponentColor())) 
                    {
                        // 例外としてアンパサンによるピン解除のチェック
                        if (Piece.IsType(pieceOnTargetSquare, Piece.Pawn) && BoardHelper.Rank(targetSquare) == enPassantRank & PieceMove.HorizontalDirectionOffsets.Contains(direction)) 
                        {
                            needSearchEnPassantExecption = true;
                            enPassantExceptionColor = BoardHelper.OpponentColor();
                            enPassantExceptionSquare = targetSquare;
                            continue;
                        }
                        break;
                    }

                    // 自分の駒があった場合
                    if (Piece.IsColor(pieceOnTargetSquare, BoardHelper.FriendlyColor())) 
                    {
                        // キングの場合、チェック阻止マスを設定し、探索は継続
                        if (Piece.IsType(pieceOnTargetSquare, Piece.King)) 
                        {
                            foreach(int target in cacheSquares) 
                            {
                                Board.OpponentCheckRelatedSquares.Add(target);
                            }
                            Board.OpponentCheckingPiecesCount ++;
                            isChecking = true;
                            continue;
                        } 

                        else if (isChecking)
                            // キングの先の探索終了
                            break;

                        else 
                        {
                            // ピン状態とする
                            pinned = true;

                            // 例外としてアンパサンによるピン解除のチェック
                            if (Piece.IsType(pieceOnTargetSquare, Piece.Pawn) && BoardHelper.Rank(targetSquare) == enPassantRank & (direction == 1 || direction == -1)) 
                            {
                                needSearchEnPassantExecption = true;
                                enPassantExceptionColor = BoardHelper.FriendlyColor();
                                enPassantExceptionSquare = targetSquare + direction;
                            }
                        }
                    }
                }
                // ピン状態の場合
                else 
                {
                    // ピースがあった場合
                    if (pieceOnTargetSquare != Piece.None) 
                    {
                        // ピン列に自分のキングがあった場合
                        if (Piece.IsType(pieceOnTargetSquare, Piece.King) && Piece.IsColor(pieceOnTargetSquare, BoardHelper.FriendlyColor()))
                        {
                            // ピン列に追加
                            Board.OpponentPinningSquaresLists.Add(cacheSquares);
                            break;
                        } 
                        // ピンにはなっていないので探索終了
                        else
                            break;
                    }
                    // 探索継続の場合はキャッシュの追加
                    cacheSquares.Add(targetSquare);
                }
            }
        }
    }

    static void ResolveKnightMoves(int startSquare) 
    {
        foreach (int targetSquare in PieceMove.SquaresToSearchForKnight[startSquare]) 
        {        
            // 攻撃対象マスに追加
            int pieceOnTargetSquare = Board.Square[targetSquare];
            Board.OpponentAttackingSquares.Add(targetSquare);

            // チェック状態ならチェックピースの更新をする
            if (Piece.IsColor(pieceOnTargetSquare, BoardHelper.FriendlyColor()) && Piece.IsType(pieceOnTargetSquare, Piece.King)) 
            {
                Board.OpponentCheckRelatedSquares.Add(startSquare);
                Board.OpponentCheckingPiecesCount ++;
            }
        }
    }

    static void ResolveKingMoves(int startSquare) 
    {
        foreach (int targetSquare in PieceMove.SquaresToSearchForKing[startSquare]) 
        {
            // 攻撃対象マスに追加
            Board.OpponentAttackingSquares.Add(targetSquare);

            // キングがチェックすることはない
        }
    }

    static void ResolvePawnMoves(int startSquare) 
    {
        int colorIndex = BoardHelper.ColorIndexFromColor(BoardHelper.OpponentColor());
        foreach (int targetSquare in PieceMove.SquaresToSearchForPawnCapture[startSquare][colorIndex])
        {   
            //　攻撃対象マスに追加
            int pieceOnTargetSquare = Board.Square[targetSquare];
            Board.OpponentAttackingSquares.Add(targetSquare);
            Board.OpponentAttackingSquaresByPawns.Add(targetSquare);

            // チェック状態ならチェックピースの更新をする
            if (Piece.IsColor(pieceOnTargetSquare, BoardHelper.FriendlyColor()) && Piece.IsType(pieceOnTargetSquare, Piece.King)) 
            {
                Board.OpponentCheckRelatedSquares.Add(startSquare);
                Board.OpponentCheckingPiecesCount ++;
            }
        }
    }
}
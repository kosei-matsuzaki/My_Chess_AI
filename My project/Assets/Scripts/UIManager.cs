using UnityEngine;
using UnityEngine.UI;

public class UIManager : MonoBehaviour
{
    public Button undoButton;
    
    void Start()
    {
        undoButton.onClick.AddListener(Undo);
    }

    // ゲームオブジェクトをアクティブにするメソッド
    void Undo()
    {   
        Board.UnmakePieces(Board.LastMove);
    }

    void OnDestroy()
    {
        // オブジェクトが破棄された時にリスナーを削除する（重要）
        undoButton.onClick.RemoveListener(Undo);
    }
}
using UnityEngine;

public class Gameset : MonoBehaviour
{   
    public bool useCustomFen = false;
    public const string defaultFen = "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1";
    public string customFen = "";

    void Start()
    {   
        if (useCustomFen) {
            Board.Initialize(customFen);
        } else {
            Board.Initialize(defaultFen);
        }
    }
}

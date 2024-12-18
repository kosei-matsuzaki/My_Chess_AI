using UnityEngine;

public class AISetting : MonoBehaviour
{
    public int maxSearchTime = 1000;
    public bool useMopUpEval = true;
    public bool useEndgameTransitionEval = true;
    public bool useOrderingMoves = true;
    public bool useTranspositionTable = true;
    public bool useSearchExtension = true;
    
    void Start()
    {   
        Board.InitCallback += Initialize;

        Initialize();
    }

    void OnDestroy()
    {
        Board.InitCallback -= Initialize;
    }

    void Initialize()
    {   
        AIExecutor.Initialize(new AIExecutor.Settings(
            maxSearchTime: maxSearchTime,
            useMopUpEval: useMopUpEval,
            useEndgameTransitionEval: useEndgameTransitionEval,
            useOrderingMoves: useOrderingMoves,
            useTranspositionTable: useTranspositionTable,
            useSearchExtension: useSearchExtension
        ));
    }
}
using UnityEngine;

public class AISetting : MonoBehaviour
{
    public bool useMopUpEval = true;
    public bool useEndgameTransitionEval = true;
    public bool useOrderingMoves = true;
    public bool useTranspositionTable = true;
    public bool useExternalSearch = true;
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
            useMopUpEval: useMopUpEval,
            useEndgameTransitionEval: useEndgameTransitionEval,
            useOrderingMoves: useOrderingMoves,
            useTranspositionTable: useTranspositionTable,
            useExternalSearch: useExternalSearch
        ));
    }
}
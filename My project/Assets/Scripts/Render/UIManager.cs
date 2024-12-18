using TMPro; // Required for TextMeshPro
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System.Collections;
using System.Collections.Generic;

public class UIManager : MonoBehaviour
{
    public GameObject buttonPrefab;
    public GameObject textPrefab;

    public Transform parentTransform;

    public Color gameStartButtonColor;
    public Color undoButtonColor;
    public Color exportFENButtonColor;
    public Color resetButtonColor;
    public Color testButtonColor;


    private Button gameStartButton;
    private Button undoButton;
    private Button exportFENButton;
    private Button resetButton;
    private Button testButton;
    void Start()
    {   
        gameStartButton = CreateButton("Game Start", new Vector2(450, 350), gameStartButtonColor, GameStart);
        undoButton = CreateButton("Undo", new Vector2(450, 250), undoButtonColor, Undo);
        resetButton = CreateButton("Reset", new Vector2(450, 150), resetButtonColor, Reset);
        exportFENButton = CreateButton("Export", new Vector2(450, 50), exportFENButtonColor, Export);
        testButton = CreateButton("Run Test", new Vector2(450, -100), testButtonColor, RunTest);

        Board.ResultCallback += Result;
    }

    void OnDestroy()
    {   
        if (gameStartButton != null) 
        {
            gameStartButton.onClick.RemoveListener(GameStart);
        }
        if (undoButton != null)
        {
            undoButton.onClick.RemoveListener(Undo);
        }
        if (exportFENButton != null)
        {
            exportFENButton.onClick.RemoveListener(Export);
        }
        if (resetButton != null) 
        {
            resetButton.onClick.RemoveListener(Reset);
        }
        if (testButton != null)
        {
            testButton.onClick.RemoveListener(RunTest);
        }

        Board.ResultCallback -= Result;
    }

    void GameStart() 
    {
        Board.NextMoveAvailable();
    }
    
    void Undo()
    {
        if (Board.Status == GameStatus.InGame)
        {
            Board.UnmakeMove(Move.NullMove, inSearch: false);
        }
    }

    void Export()
    {
        Logger.Log($"FEN: {Board.Fen()}");
    }

    void Reset()
    {
        Board.Reset();

        DeleteText();
    }

    void RunTest()
    {
        StartCoroutine(TestByEach());
    }

    public void Result() 
    {
        if (Board.Status == GameStatus.AfterGame) 
        {
            CreateText(GameResult.String(Board.Result));
        }
    }

    IEnumerator TestByEach() 
    {
        List<KeyValuePair<string, int>> testcases = Test.TestCaseReader();
        if (testcases != null) 
        {
            foreach(KeyValuePair<string, int> testcase in testcases) 
            {
                Test.MoveCountTest(testcase.Key, testcase.Value);
                yield return null;
            }
            Logger.Log("Test completed");
        }
        
        Reset();
    }


    private Button CreateButton(string buttonText, Vector2 position, Color buttonColor, UnityEngine.Events.UnityAction onClickAction)
    {
        GameObject buttonObj = Instantiate(buttonPrefab, parentTransform);

        TMP_Text buttonTextComponent = buttonObj.GetComponentInChildren<TMP_Text>();
        if (buttonTextComponent != null)
        {
            buttonTextComponent.text = buttonText;
        }

        RectTransform rectTransform = buttonObj.GetComponent<RectTransform>();
        if (rectTransform != null)
        {
            rectTransform.anchoredPosition = position;
        }

        Button buttonComponent = buttonObj.GetComponent<Button>();
        if (buttonComponent != null)
        {   
            ColorBlock colorBlock = buttonComponent.colors;
            colorBlock.normalColor = buttonColor;
            colorBlock.highlightedColor = buttonColor * 1.2f;
            colorBlock.pressedColor = buttonColor * 0.8f;
            colorBlock.disabledColor = Color.gray;
            colorBlock.selectedColor = buttonColor * 0.4f;
            buttonComponent.colors = colorBlock;

            buttonComponent.onClick.AddListener(onClickAction);

            buttonComponent.onClick.AddListener(() =>
            {
                EventSystem.current.SetSelectedGameObject(null);
            });
        }

        return buttonComponent;
    }

    private void CreateText(string text)
    {
        GameObject textObj = Instantiate(textPrefab, parentTransform);

        TMP_Text textComponent = textObj.GetComponent<TMP_Text>();
        if (textComponent != null)
        {
            textComponent.text = text;
        }
    }

    private void DeleteText()
    {
        foreach (Transform child in parentTransform)
        {
            if (child.gameObject.GetComponent<TMP_Text>() != null)
            {
                Destroy(child.gameObject);
            }
        }
    }
}

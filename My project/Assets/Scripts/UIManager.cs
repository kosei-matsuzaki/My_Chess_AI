using TMPro; // Required for TextMeshPro
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class UIManager : MonoBehaviour
{
    public static int squareTransform = -2;
    public GameObject buttonPrefab;
    public Transform parentTransform;

    public Color gameStartButtonColor;
    public Color undoButtonColor;
    public Color exportFENButtonColor;
    public Color resetButtonColor;


    private Button gameStartButton;
    private Button undoButton;
    private Button exportFENButton;
    private Button resetButton;

    void Start()
    {   
        gameStartButton = CreateButton("Game Start", new Vector2(450, 350), gameStartButtonColor, GameStart);
        undoButton = CreateButton("Undo", new Vector2(450, 250), undoButtonColor, Undo);
        resetButton = CreateButton("Reset", new Vector2(450, 150), resetButtonColor, Reset);
        exportFENButton = CreateButton("Export", new Vector2(450, 50), exportFENButtonColor, Export);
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
    }
    void GameStart() 
    {
        Board.Status = GameStatus.InGame;
    }
    
    void Undo()
    {
        Board.UnmakeMove(Move.NullMove, inSearch: false);
    }

    void Export()
    {
        Board.ExportPosition();
    }

    void Reset()
    {
        Board.Reset();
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
}

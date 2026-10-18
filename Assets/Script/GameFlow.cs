using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class GameFlow : MonoBehaviour
{
    public const string MainMenuScene = "MainMenu";
    public const string TutorialScene = "TutorialScene";
    public const string GameplayScene = "SampleScene";

    public bool IsGameOver { get; private set; }

    private Player player;
    private Health health;
    private Font font;
    private float previousTimeScale;
    private bool previousCursorVisible;
    private CursorLockMode previousCursorLock;
    private bool ownsPause;
    private bool changingScene;
    private bool menuCreated;

    private void Start()
    {
        player = GetComponent<Player>();
        if (player == null)
        {
            if (SceneManager.GetActiveScene().name != MainMenuScene)
            {
                Debug.LogError("GameFlow requires a Player outside the MainMenu scene.", this);
                enabled = false;
                return;
            }

            CreateMenu("MISATO", "Ready for another adventure?", false);
            return;
        }

        health = GetComponent<Health>();
        if (health == null)
        {
            Debug.LogError("GameFlow requires the player's Health component.", this);
            enabled = false;
            return;
        }

        health.OnDeath += ShowGameOver;
    }

    private void OnDestroy()
    {
        if (health != null)
            health.OnDeath -= ShowGameOver;
        if (ownsPause)
            Time.timeScale = previousTimeScale;
        if (menuCreated)
        {
            Cursor.visible = previousCursorVisible;
            Cursor.lockState = previousCursorLock;
        }
    }

    public void ShowGameOver()
    {
        if (IsGameOver || changingScene)
            return;
        if (player == null)
        {
            Debug.LogError("Cannot show Game Over without a player.", this);
            return;
        }

        IsGameOver = true;
        previousTimeScale = Time.timeScale;
        ownsPause = true;
        player.ChangeState(player.gameOverState);
        Time.timeScale = 0f;
        CreateMenu("GAME OVER", "Would you like to try again?", true);
    }

    public void Retry()
    {
        if (!IsGameOver)
            return;
        LoadScene(SceneManager.GetActiveScene().name);
    }

    public void MainMenu() => LoadScene(MainMenuScene);

    /// <summary>
    /// Starts a new game. New games open the placeholder first level that
    /// introduces the controls, which then hands off to the gameplay scene.
    /// </summary>
    public void Play() => LoadScene(Application.CanStreamedLevelBeLoaded(TutorialScene) ? TutorialScene : GameplayScene);

    public void Quit()
    {
        if (ownsPause)
        {
            Time.timeScale = previousTimeScale;
            ownsPause = false;
        }
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void LoadScene(string sceneName)
    {
        if (changingScene)
            return;
        if (!Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogError($"Cannot load '{sceneName}': add it to the enabled build scenes.", this);
            return;
        }

        changingScene = true;
        if (ownsPause)
        {
            Time.timeScale = previousTimeScale;
            ownsPause = false;
        }
        SceneManager.LoadScene(sceneName);
    }

    private void CreateMenu(string title, string prompt, bool gameOver)
    {
        previousCursorVisible = Cursor.visible;
        previousCursorLock = Cursor.lockState;
        menuCreated = true;
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        if (EventSystem.current == null)
        {
            GameObject events = new GameObject("Menu EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            events.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
        }

        GameObject canvasObject = new GameObject("Misato Menu", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280f, 720f);
        scaler.matchWidthOrHeight = 0.5f;

        RectTransform backdrop = CreateRect("Backdrop", canvasObject.transform);
        backdrop.anchorMin = Vector2.zero;
        backdrop.anchorMax = Vector2.one;
        backdrop.sizeDelta = Vector2.zero;
        Image shade = backdrop.gameObject.AddComponent<Image>();
        shade.color = new Color(0.035f, 0.045f, 0.07f, gameOver ? 0.94f : 1f);

        RectTransform panel = CreateRect("Choices", backdrop);
        panel.sizeDelta = new Vector2(460f, 420f);
        CreateText(title, panel, new Vector2(0f, 155f), new Vector2(460f, 70f), 48);
        CreateText(prompt, panel, new Vector2(0f, 90f), new Vector2(460f, 50f), 22);

        Button first = CreateButton(gameOver ? "Retry" : "Play", panel, 20f, gameOver ? Retry : Play);
        Button middle = gameOver ? CreateButton("Main Menu", panel, -55f, MainMenu) : null;
        Button last = CreateButton("Quit", panel, gameOver ? -130f : -55f, Quit);
        LinkNavigation(first, last, middle != null ? middle : last);
        if (middle != null)
            LinkNavigation(middle, first, last);
        LinkNavigation(last, middle != null ? middle : first, first);
        EventSystem.current.SetSelectedGameObject(first.gameObject);
    }

    private static RectTransform CreateRect(string name, Transform parent)
    {
        RectTransform rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        return rect;
    }

    private void CreateText(string content, Transform parent, Vector2 position, Vector2 size, int fontSize)
    {
        RectTransform rect = CreateRect(content, parent);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        Text text = rect.gameObject.AddComponent<Text>();
        text.text = content;
        text.font = font;
        text.fontSize = fontSize;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = Color.white;
        text.raycastTarget = false;
    }

    private Button CreateButton(string label, Transform parent, float y, UnityAction action)
    {
        RectTransform rect = CreateRect(label, parent);
        rect.anchoredPosition = new Vector2(0f, y);
        rect.sizeDelta = new Vector2(340f, 60f);
        Image image = rect.gameObject.AddComponent<Image>();
        image.color = Color.white;
        Button button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        ColorBlock colors = button.colors;
        colors.normalColor = new Color(0.12f, 0.19f, 0.28f);
        colors.highlightedColor = colors.selectedColor = new Color(0.18f, 0.48f, 0.65f);
        colors.pressedColor = new Color(0.1f, 0.3f, 0.45f);
        button.colors = colors;
        button.onClick.AddListener(action);
        CreateText(label, rect, Vector2.zero, rect.sizeDelta, 24);
        return button;
    }

    private static void LinkNavigation(Button button, Button up, Button down)
    {
        button.navigation = new Navigation
        {
            mode = Navigation.Mode.Explicit,
            selectOnUp = up,
            selectOnDown = down
        };
    }
}

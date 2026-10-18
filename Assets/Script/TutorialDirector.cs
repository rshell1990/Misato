using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Drives the placeholder tutorial level. It walks the player through one
/// control at a time, showing a prompt for each step and advancing only once
/// the player actually performs that action. When every step is done it
/// announces completion and can hand off to the next scene.
///
/// The director never consumes the player's input itself: it only observes
/// the <see cref="Player"/>'s public state (move axis, state machine, slide)
/// so the controls keep working exactly as they do in the real game.
/// </summary>
[RequireComponent(typeof(Player))]
public sealed class TutorialDirector : MonoBehaviour
{
    /// <summary>The kind of action a step waits for before it advances.</summary>
    public enum TutorialAction
    {
        Move,
        Jump,
        Attack,
        Sprint,
        Slide
    }

    [Serializable]
    public sealed class TutorialStep
    {
        public string title;
        [TextArea] public string description;
        public string keyboardHint;
        public string gamepadHint;
        public TutorialAction action;

        /// <summary>Optional extra gate: movement must reach this |x| speed.</summary>
        public float requiredSpeed;
    }

    [Header("Steps")]
    public TutorialStep[] steps = Array.Empty<TutorialStep>();

    [Header("Flow")]
    [Tooltip("Scene loaded after the last step. Leave empty to just show the completion message.")]
    public string nextScene = "";
    [Tooltip("Seconds the completion message stays up before loading the next scene.")]
    public float completionDelay = 2.5f;

    [Header("Detection Tuning")]
    [Tooltip("Horizontal speed (|x|) that counts as a sprint for the Sprint step.")]
    public float sprintSpeedThreshold = 7f;

    /// <summary>True once every control has been demonstrated.</summary>
    public bool IsComplete => completed;

    /// <summary>Zero-based index of the step currently being presented.</summary>
    public int CurrentStepIndex => stepIndex;

    /// <summary>Number of steps the player has finished so far.</summary>
    public int CompletedSteps => Mathf.Clamp(stepIndex, 0, steps.Length);

    private Player player;

    private int stepIndex = -1;
    private bool completed;
    private bool waitingForLanding;
    private float completionTimer;

    // Runtime UI.
    private Font font;
    private Text stepCounter;
    private Text titleText;
    private Text descriptionText;
    private Text keyboardHint;
    private Text gamepadHint;
    private Text completionText;

    private void Awake()
    {
        player = GetComponent<Player>();
        if (steps == null || steps.Length == 0)
            steps = CreateDefaultSteps();
    }

    private void Start()
    {
        BuildUi();
        BeginStep(0);
    }

    private void Update()
    {
        if (completed)
        {
            TickCompletion();
            return;
        }

        if (stepIndex < 0 || stepIndex >= steps.Length)
            return;

        if (StepSatisfied(steps[stepIndex]))
            AdvanceStep();
    }

    // ------------------------- Step progression -------------------------

    private bool StepSatisfied(TutorialStep step)
    {
        switch (step.action)
        {
            case TutorialAction.Move:
                return PlayerMoved(step);

            case TutorialAction.Jump:
                // Require a full jump arc: leave the ground, then land again.
                // Detection deliberately ignores the state machine: a cut-short
                // jump can rest in PlayerJumpState while already grounded.
                if (!player.isGrounded)
                    waitingForLanding = true;
                if (waitingForLanding && player.isGrounded)
                {
                    waitingForLanding = false;
                    return true;
                }
                return false;

            case TutorialAction.Attack:
                return player.currentState == player.attackState;

            case TutorialAction.Sprint:
                return player.runPressed && PlayerMoved(step);

            case TutorialAction.Slide:
                return player.IsSliding;

            default:
                return false;
        }
    }

    private bool PlayerMoved(TutorialStep step)
    {
        float minSpeed = step.requiredSpeed > 0f ? step.requiredSpeed : Player.InputDeadzone;
        return Mathf.Abs(player.moveInput.x) > Player.InputDeadzone
            && Mathf.Abs(player.rb.linearVelocity.x) > minSpeed;
    }

    private void AdvanceStep()
    {
        waitingForLanding = false;
        BeginStep(stepIndex + 1);
    }

    private void BeginStep(int index)
    {
        stepIndex = index;

        if (stepIndex >= steps.Length)
        {
            Complete();
            return;
        }

        TutorialStep step = steps[stepIndex];
        stepCounter.text = $"CONTROLS  {stepIndex + 1} / {steps.Length}";
        titleText.text = step.title;
        descriptionText.text = step.description;
        keyboardHint.text = $"Keyboard:  {step.keyboardHint}";
        gamepadHint.text = $"Gamepad:   {step.gamepadHint}";
    }

    private void Complete()
    {
        completed = true;
        completionTimer = 0f;
        titleText.text = "TRAINING COMPLETE";
        descriptionText.text = "You're ready to go. Good luck out there!";
        keyboardHint.text = string.Empty;
        gamepadHint.text = string.Empty;
        stepCounter.text = "CONTROLS  " + steps.Length + " / " + steps.Length;
        completionText.gameObject.SetActive(true);
        Debug.Log("Tutorial complete: player has been introduced to every control.", this);
    }

    private void TickCompletion()
    {
        if (string.IsNullOrEmpty(nextScene))
            return;

        completionTimer += Time.deltaTime;
        if (completionTimer < completionDelay)
            return;

        if (Application.CanStreamedLevelBeLoaded(nextScene))
            SceneManager.LoadScene(nextScene);
        else
            Debug.LogError($"Cannot load '{nextScene}': add it to the enabled build scenes.", this);
    }

    // ------------------------- UI construction -------------------------

    private void BuildUi()
    {
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        if (EventSystem.current == null)
        {
            GameObject events = new GameObject(
                "Tutorial EventSystem",
                typeof(EventSystem),
                typeof(InputSystemUIInputModule));
            events.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
        }

        GameObject canvasObject = new GameObject(
            "Tutorial HUD",
            typeof(Canvas),
            typeof(CanvasScaler),
            typeof(GraphicRaycaster));
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 50;
        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280f, 720f);
        scaler.matchWidthOrHeight = 0.5f;

        // Bottom prompt card.
        RectTransform panel = CreateRect("Prompt", canvasObject.transform);
        panel.anchorMin = panel.anchorMax = new Vector2(0.5f, 0f);
        panel.pivot = new Vector2(0.5f, 0f);
        panel.anchoredPosition = new Vector2(0f, 32f);
        panel.sizeDelta = new Vector2(760f, 190f);
        Image panelImage = panel.gameObject.AddComponent<Image>();
        panelImage.color = new Color(0.035f, 0.045f, 0.07f, 0.82f);
        panelImage.raycastTarget = false;

        stepCounter = CreateText("StepCounter", panel, new Vector2(0f, 70f), new Vector2(720f, 26f), 20);
        stepCounter.color = new Color(0.55f, 0.78f, 0.92f);

        titleText = CreateText("Title", panel, new Vector2(0f, 38f), new Vector2(720f, 34f), 28);

        descriptionText = CreateText("Description", panel, new Vector2(0f, 6f), new Vector2(720f, 30f), 20);
        descriptionText.color = new Color(0.88f, 0.9f, 0.94f);

        keyboardHint = CreateText("KeyboardHint", panel, new Vector2(-180f, -40f), new Vector2(340f, 28f), 18);
        keyboardHint.color = new Color(0.78f, 0.84f, 0.9f);

        gamepadHint = CreateText("GamepadHint", panel, new Vector2(180f, -40f), new Vector2(340f, 28f), 18);
        gamepadHint.color = new Color(0.78f, 0.84f, 0.9f);

        // Completion banner (hidden until the end).
        completionText = CreateText("Completion", canvasObject.transform, new Vector2(0f, 120f), new Vector2(720f, 40f), 26);
        completionText.text = "Press on to the next area when you're ready.";
        completionText.color = new Color(0.6f, 0.9f, 0.7f);
        completionText.gameObject.SetActive(false);
    }

    private static RectTransform CreateRect(string name, Transform parent)
    {
        RectTransform rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        return rect;
    }

    private Text CreateText(string name, Transform parent, Vector2 position, Vector2 size, int fontSize)
    {
        RectTransform rect = CreateRect(name, parent);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        Text text = rect.gameObject.AddComponent<Text>();
        text.font = font;
        text.fontSize = fontSize;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = Color.white;
        text.raycastTarget = false;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        return text;
    }

    /// <summary>
    /// The placeholder control tour, in the order the README documents them.
    /// Kept here so an empty Inspector array still produces a working level.
    /// </summary>
    public static TutorialStep[] CreateDefaultSteps()
    {
        return new[]
        {
            new TutorialStep
            {
                title = "Move",
                description = "Hold left or right to walk. Release to stop.",
                keyboardHint = "A / D  or  Left / Right arrows",
                gamepadHint = "Left stick",
                action = TutorialAction.Move
            },
            new TutorialStep
            {
                title = "Sprint",
                description = "Hold the sprint control while moving to run faster.",
                keyboardHint = "Hold Left Shift while moving",
                gamepadHint = "Hold left stick click (L3) while moving",
                action = TutorialAction.Sprint,
                requiredSpeed = 7f
            },
            new TutorialStep
            {
                title = "Jump",
                description = "Press jump to hop. Release early to shorten the jump.",
                keyboardHint = "Space",
                gamepadHint = "A  /  Cross",
                action = TutorialAction.Jump
            },
            new TutorialStep
            {
                title = "Attack",
                description = "Press attack to swing at anything in front of you.",
                keyboardHint = "K  or  Left mouse button",
                gamepadHint = "X  /  Square",
                action = TutorialAction.Attack
            },
            new TutorialStep
            {
                title = "Slide",
                description = "While sprinting, hold down to slide under trouble.",
                keyboardHint = "Hold Left Shift + press Down while grounded",
                gamepadHint = "Hold L3 + pull the left stick down while grounded",
                action = TutorialAction.Slide
            }
        };
    }
}

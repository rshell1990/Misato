#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;

/// <summary>
/// Verifies the placeholder first level actually introduces each control:
/// opens <c>TutorialScene</c>, plays it with a virtual gamepad, and checks that
/// the <see cref="TutorialDirector"/> advances only once the matching action is
/// performed. Run from <b>Tools &gt; Misato &gt; Run Tutorial Smoke Test</b>, or in
/// batch mode with <c>-executeMethod TutorialSmokeTest.RunBatch</c>.
/// </summary>
public static class TutorialSmokeTest
{
    private static Player player;
    private static PlayerFallGuard guard;
    private static TutorialDirector director;
    private static Gamepad gamepad;
    private static Keyboard keyboard;
    private static int step;
    private static double nextStep;
    private static double deadline;
    private static bool batch;
    private static InputSettings.BackgroundBehavior backgroundBehavior;
    private static InputSettings.EditorInputBehaviorInPlayMode editorInputBehavior;
    private static bool changedSettings;

    [InitializeOnLoadMethod]
    private static void ResumeAfterReload()
    {
        if (!SessionState.GetBool("Misato.TutorialSmokeTest", false))
            return;

        batch = Application.isBatchMode;
        deadline = EditorApplication.timeSinceStartup + 60;
        EditorApplication.update -= Tick;
        EditorApplication.update += Tick;
    }

    [MenuItem("Tools/Misato/Run Tutorial Smoke Test")]
    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Stop Play Mode before running the tutorial smoke test.");
        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            if (SceneManager.GetSceneAt(i).isDirty)
                throw new InvalidOperationException("Save scene changes before running the tutorial smoke test.");
        }

        batch = Application.isBatchMode;
        step = 0;
        nextStep = 0;
        deadline = EditorApplication.timeSinceStartup + 60;
        EditorSceneManager.OpenScene(TutorialSceneBuilder.TutorialScenePath);
        SessionState.SetBool("Misato.TutorialSmokeTest", true);
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

    public static void RunBatch() => Run();

    private static void Tick()
    {
        try
        {
            Require(EditorApplication.timeSinceStartup < deadline, "Tutorial smoke test timed out.");
            if (!EditorApplication.isPlaying || EditorApplication.isCompiling)
                return;
            if (EditorApplication.timeSinceStartup < nextStep)
                return;

            switch (step)
            {
                case 0:
                    player = UnityEngine.Object.FindFirstObjectByType<Player>();
                    Require(player != null && player.currentState != null, "TutorialScene must contain a running Player.");
                    director = player.GetComponent<TutorialDirector>();
                    Require(director != null, "TutorialScene Player must have a TutorialDirector.");
                    Require(director.steps.Length >= 5, "The tutorial must define a step for every control.");

                    backgroundBehavior = InputSystem.settings.backgroundBehavior;
                    editorInputBehavior = InputSystem.settings.editorInputBehaviorInPlayMode;
                    InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                    InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                    changedSettings = true;

                    gamepad = InputSystem.AddDevice<Gamepad>();
                    keyboard = InputSystem.AddDevice<Keyboard>();
                    Require(CurrentStepTitle() == "Move", "The tutorial must start by teaching movement.");
                    break;

                // --- Step 1: Move ---
                case 1:
                    SetGamepad(new GamepadState { leftStick = Vector2.right });
                    break;
                case 2:
                    Require(AdvancedPast("Move"), "Walking right must complete the Move step.");
                    SetGamepad(new GamepadState());
                    break;
                case 3:
                    Require(CurrentStepTitle() == "Sprint", "Sprint must follow Move.");
                    break;

                // --- Step 2: Sprint ---
                case 4:
                    SetGamepad(Sprinting());
                    break;
                case 5:
                    Require(AdvancedPast("Sprint"), "Holding the sprint control while moving must complete the Sprint step.");
                    SetGamepad(new GamepadState());
                    break;
                case 6:
                    Require(CurrentStepTitle() == "Jump", "Jump must follow Sprint.");
                    break;

                // --- Step 3: Jump ---
                case 7:
                    SetGamepad(new GamepadState().WithButton(GamepadButton.South));
                    break;
                case 8:
                    SetGamepad(new GamepadState());
                    break;
                case 9:
                    Require(AdvancedPast("Jump"), "A full jump arc must complete the Jump step.");
                    break;
                case 10:
                    Require(CurrentStepTitle() == "Attack", "Attack must follow Jump.");
                    break;

                // --- Step 4: Attack ---
                case 11:
                    SetGamepad(new GamepadState().WithButton(GamepadButton.West));
                    break;
                case 12:
                    Require(AdvancedPast("Attack"), "Pressing attack must complete the Attack step.");
                    break;
                // --- Fall guard: a missed jump must not drop the player forever ---
                // Checked while the tutorial is still running, before the director
                // hands off to the next scene and destroys this Player.
                case 13:
                    guard = player.GetComponent<PlayerFallGuard>();
                    Require(guard != null, "The tutorial Player must carry a PlayerFallGuard so falls are caught.");
                    Require(!guard.HasRecovered, "The fall guard must not have fired before the player fell.");
                    // Teleport well below the level to imitate running off the end.
                    player.transform.position = new Vector3(player.transform.position.x, guard.fallLimitY - 5f, player.transform.position.z);
                    break;
                case 14:
                    Require(guard.HasRecovered, "Dropping below the fall limit must trigger the fall guard.");
                    Require(player.transform.position.y > guard.fallLimitY, "The fall guard must return the player to solid ground.");
                    Require(CurrentStepTitle() == "Slide", "Catching a fall must not skip the Slide step.");
                    break;

                // --- Step 5: Slide ---
                case 15:
                    SetGamepad(new GamepadState { leftStick = new Vector2(1f, -1f) }.WithButton(GamepadButton.LeftStick));
                    break;
                case 16:
                    Require(director.IsComplete, "Sprinting and holding down must complete the Slide step and the tutorial.");
                    SetGamepad(new GamepadState());
                    break;
                case 17:
                    Require(player != null && player.enabled && player.GetComponent<Health>().health > 0, "The tutorial must leave the player alive and in control.");
                    Debug.Log("Tutorial smoke test PASSED: Move, Sprint, Jump, Attack and Slide all introduced in order, and falls are caught.");
                    Finish(0);
                    return;
            }

            step++;
            nextStep = EditorApplication.timeSinceStartup + HoldDuration(step);
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
            Finish(1);
        }
    }

    private static void SetGamepad(GamepadState state)
    {
        InputSystem.QueueStateEvent(gamepad, state);
    }

    /// <summary>How long to let each driven input take effect before the next check.</summary>
    private static double HoldDuration(int step)
    {
        // Jumps, slides and the fall-guard drop need a full physics beat; the rest just need input to register.
        return step == 8 || step == 9 || step == 13 || step == 15 ? 1.8 : 0.4;
    }

    /// <summary>A gamepad holding the sprint control while pushing the stick right.</summary>
    private static GamepadState Sprinting()
    {
        return new GamepadState { leftStick = new Vector2(1f, 0f) }.WithButton(GamepadButton.LeftStick);
    }

    /// <summary>The title of the step the director is currently presenting.</summary>
    private static string CurrentStepTitle()
    {
        TutorialDirector.TutorialStep[] steps = director.steps;
        return steps[Mathf.Clamp(director.CurrentStepIndex, 0, steps.Length - 1)].title;
    }

    /// <summary>True once the named step has been completed and the director moved on.</summary>
    private static bool AdvancedPast(string title)
    {
        for (int i = 0; i < director.steps.Length; i++)
        {
            if (director.steps[i].title != title)
                continue;
            return director.IsComplete || director.CompletedSteps > i;
        }
        throw new InvalidOperationException($"The tutorial has no '{title}' step.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }

    private static void Finish(int exitCode)
    {
        SessionState.SetBool("Misato.TutorialSmokeTest", false);
        EditorApplication.update -= Tick;
        if (gamepad != null && gamepad.added)
            InputSystem.RemoveDevice(gamepad);
        if (keyboard != null && keyboard.added)
            InputSystem.RemoveDevice(keyboard);
        if (changedSettings)
        {
            InputSystem.settings.backgroundBehavior = backgroundBehavior;
            InputSystem.settings.editorInputBehaviorInPlayMode = editorInputBehavior;
            changedSettings = false;
        }
        EditorApplication.isPlaying = false;
        if (batch)
            EditorApplication.Exit(exitCode);
    }
}
#endif

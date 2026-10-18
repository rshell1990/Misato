#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class GameFlowSmokeTest
{
    private static int step;
    private static double nextStep;
    private static double deadline;
    private static Gamepad gamepad;
    private static GameFlow flow;
    private static int originalPlayerId;
    private static InputSettings.BackgroundBehavior backgroundBehavior;
    private static InputSettings.EditorInputBehaviorInPlayMode editorInputBehavior;
    private static bool changedSettings;

    [InitializeOnLoadMethod]
    private static void ResumeAfterReload()
    {
        if (!SessionState.GetBool("Misato.GameFlowSmokeTest", false))
            return;
        deadline = EditorApplication.timeSinceStartup + 60;
        EditorApplication.update -= Tick;
        EditorApplication.update += Tick;
    }

    [MenuItem("Tools/Misato/Run Game Flow Smoke Test")]
    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Stop Play Mode before running the game flow smoke test.");
        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            if (SceneManager.GetSceneAt(i).isDirty)
                throw new InvalidOperationException("Save scene changes before running the game flow smoke test.");
        }

        step = 0;
        nextStep = 0;
        deadline = EditorApplication.timeSinceStartup + 60;
        EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
        SessionState.SetBool("Misato.GameFlowSmokeTest", true);
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

    private static void Tick()
    {
        try
        {
            Require(EditorApplication.timeSinceStartup < deadline, "Game flow smoke test timed out.");
            if (step == 11 && !EditorApplication.isPlaying)
            {
                Require(Time.timeScale == 1f, "Quit must restore time scale.");
                Debug.Log("Game flow smoke test PASSED: death, pause, controller navigation, retry, main menu, play, quit.");
                Finish(0);
                return;
            }
            if (!EditorApplication.isPlaying || EditorApplication.isCompiling || EditorApplication.timeSinceStartup < nextStep)
                return;

            switch (step)
            {
                case 0:
                    Player player = UnityEngine.Object.FindFirstObjectByType<Player>();
                    if (player == null || player.currentState == null)
                        return;
                    flow = player.GetComponent<GameFlow>();
                    Require(flow != null, "Player must have GameFlow.");
                    originalPlayerId = player.GetInstanceID();
                    backgroundBehavior = InputSystem.settings.backgroundBehavior;
                    editorInputBehavior = InputSystem.settings.editorInputBehaviorInPlayMode;
                    changedSettings = true;
                    InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                    InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                    gamepad = InputSystem.AddDevice<Gamepad>();
                    player.GetComponent<Health>().ChangeHealth(-100);
                    Require(flow.IsGameOver && Time.timeScale == 0f, "Death must show Game Over and pause.");
                    Require(player.currentState == player.gameOverState && !player.enabled && !player.playerInput.inputIsActive, "Game Over must stop gameplay input.");
                    flow.ShowGameOver();
                    Require(UnityEngine.Object.FindObjectsByType<Button>(FindObjectsSortMode.None).Length == 3, "Game Over must show exactly three choices, even after repeated death.");
                    break;
                case 1:
                    Require(EventSystem.current.currentSelectedGameObject.name == "Retry", "Retry must be selected by default.");
                    InputSystem.QueueStateEvent(gamepad, new GamepadState().WithButton(GamepadButton.DpadDown));
                    break;
                case 2:
                    Require(EventSystem.current.currentSelectedGameObject.name == "Main Menu", "Controller must navigate while paused.");
                    InputSystem.QueueStateEvent(gamepad, new GamepadState());
                    break;
                case 3:
                    InputSystem.QueueStateEvent(gamepad, new GamepadState().WithButton(GamepadButton.DpadUp));
                    break;
                case 4:
                    Require(EventSystem.current.currentSelectedGameObject.name == "Retry", "Controller must navigate back to Retry.");
                    InputSystem.QueueStateEvent(gamepad, new GamepadState().WithButton(GamepadButton.South));
                    break;
                case 5:
                    InputSystem.QueueStateEvent(gamepad, new GamepadState());
                    Player retried = UnityEngine.Object.FindFirstObjectByType<Player>();
                    Require(retried != null && retried.GetInstanceID() != originalPlayerId, "Controller submit must reload the gameplay scene.");
                    Require(Time.timeScale == 1f && retried.enabled && retried.GetComponent<Health>().health == 10, "Retry must restore gameplay and full health.");
                    flow = retried.GetComponent<GameFlow>();
                    retried.GetComponent<Health>().ChangeHealth(-100);
                    break;
                case 6:
                    Click("Main Menu");
                    break;
                case 7:
                    Require(SceneManager.GetActiveScene().name == GameFlow.MainMenuScene && Time.timeScale == 1f, "Main Menu must load unpaused.");
                    Require(UnityEngine.Object.FindObjectsByType<Button>(FindObjectsSortMode.None).Length == 2, "Main menu must offer Play and Quit.");
                    Click("Play");
                    break;
                case 8:
                    Require(SceneManager.GetActiveScene().name == GameFlow.TutorialScene, "Play must load the tutorial first.");
                    Player tutorialPlayer = UnityEngine.Object.FindFirstObjectByType<Player>();
                    Require(tutorialPlayer != null && tutorialPlayer.enabled, "Play must create a playable character in the tutorial.");
                    TutorialDirector director = tutorialPlayer.GetComponent<TutorialDirector>();
                    Require(director != null && director.steps.Length > 0, "The tutorial must introduce the controls.");
                    Require(director.nextScene == GameFlow.GameplayScene, "The tutorial must hand off to gameplay.");
                    SceneManager.LoadScene(GameFlow.GameplayScene);
                    break;
                case 9:
                    Require(SceneManager.GetActiveScene().name == GameFlow.GameplayScene, "Gameplay must follow the tutorial.");
                    Player restarted = UnityEngine.Object.FindFirstObjectByType<Player>();
                    Require(restarted != null && restarted.enabled, "Gameplay must create a playable character.");
                    restarted.GetComponent<Health>().ChangeHealth(-100);
                    break;
                case 10:
                    Click("Quit");
                    break;
            }
            step++;
            nextStep = EditorApplication.timeSinceStartup + 0.4;
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
            Finish(1);
        }
    }

    private static void Click(string name)
    {
        foreach (Button button in UnityEngine.Object.FindObjectsByType<Button>(FindObjectsSortMode.None))
        {
            if (button.name != name)
                continue;
            button.onClick.Invoke();
            return;
        }
        throw new InvalidOperationException($"Menu button '{name}' not found.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }

    private static void Finish(int exitCode)
    {
        SessionState.SetBool("Misato.GameFlowSmokeTest", false);
        EditorApplication.update -= Tick;
        if (gamepad != null && gamepad.added)
            InputSystem.RemoveDevice(gamepad);
        if (changedSettings)
        {
            InputSystem.settings.backgroundBehavior = backgroundBehavior;
            InputSystem.settings.editorInputBehaviorInPlayMode = editorInputBehavior;
            changedSettings = false;
        }
        EditorApplication.isPlaying = false;
        if (Application.isBatchMode)
            EditorApplication.Exit(exitCode);
    }
}
#endif

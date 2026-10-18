#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

public static class ControllerSmokeTest
{
    private static Player player;
    private static Gamepad gamepad;
    private static Keyboard keyboard;
    private static Mouse mouse;
    private static int step;
    private static double nextStep;
    private static float startX;
    private static bool batch;
    private static double deadline;
    private static InputSettings.BackgroundBehavior backgroundBehavior;
    private static InputSettings.EditorInputBehaviorInPlayMode editorInputBehavior;
    private static bool changedBackgroundBehavior;

    [InitializeOnLoadMethod]
    private static void ResumeAfterReload()
    {
        if (!SessionState.GetBool("Misato.ControllerSmokeTest", false))
            return;

        batch = Application.isBatchMode;
        deadline = EditorApplication.timeSinceStartup + 60;
        EditorApplication.update -= Tick;
        EditorApplication.update += Tick;
    }

    [MenuItem("Tools/Misato/Run Controller Smoke Test")]
    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Stop Play Mode before running the controller smoke test.");
        for (int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++)
        {
            if (UnityEngine.SceneManagement.SceneManager.GetSceneAt(i).isDirty)
                throw new InvalidOperationException("Save scene changes before running the controller smoke test.");
        }

        batch = Application.isBatchMode;
        step = 0;
        nextStep = 0;
        deadline = EditorApplication.timeSinceStartup + 60;
        EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
        SessionState.SetBool("Misato.ControllerSmokeTest", true);
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

    private static void Tick()
    {
        try
        {
            if (EditorApplication.timeSinceStartup > deadline)
                throw new InvalidOperationException("Controller smoke test timed out.");
            if (!EditorApplication.isPlaying || EditorApplication.isCompiling)
                return;
            if (EditorApplication.timeSinceStartup < nextStep)
                return;

            switch (step)
            {
                case 0:
                    player = UnityEngine.Object.FindFirstObjectByType<Player>();
                    Require(player != null, "SampleScene must contain Misato's Player component.");
                    if (player.currentState == null)
                        return;
                    backgroundBehavior = InputSystem.settings.backgroundBehavior;
                    editorInputBehavior = InputSystem.settings.editorInputBehaviorInPlayMode;
                    InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                    InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                    changedBackgroundBehavior = true;
                    gamepad = InputSystem.AddDevice<Gamepad>();
                    keyboard = InputSystem.AddDevice<Keyboard>();
                    mouse = InputSystem.AddDevice<Mouse>();
                    startX = player.transform.position.x;
                    SetGamepad(new GamepadState { leftStick = Vector2.right });
                    break;
                case 1:
                    Require(player.playerInput.currentControlScheme == "Gamepad", "Gamepad input must automatically select the Gamepad control scheme.");
                    Require(player.transform.position.x > startX + 0.1f, "Gamepad must move Misato right.");
                    startX = player.transform.position.x;
                    SetGamepad(new GamepadState { leftStick = Vector2.left });
                    break;
                case 2:
                    Require(player.transform.position.x < startX - 0.1f, "Gamepad must move Misato left.");
                    SetGamepad(new GamepadState { leftStick = Vector2.right }.WithButton(GamepadButton.LeftStick));
                    break;
                case 3:
                    Require(player.runPressed, "Left stick click must reach OnSprint.");
                    Require(Mathf.Abs(player.rb.linearVelocity.x - player.runSpeed) < 0.1f, "Gamepad sprint must use runSpeed.");
                    SetGamepad(new GamepadState());
                    break;
                case 4:
                    Require(!player.runPressed && player.moveInput == Vector2.zero, $"Gamepad release must clear movement and sprint (move={player.moveInput}, sprint={player.runPressed}, scheme={player.playerInput.currentControlScheme}).");
                    Require(Mathf.Abs(player.rb.linearVelocity.x) < 0.1f, "Neutral gamepad must stop horizontal motion.");
                    Require(player.isGrounded, "Misato must be grounded before the jump test.");
                    SetGamepad(new GamepadState().WithButton(GamepadButton.South));
                    break;
                case 5:
                    Require(player.currentState == player.jumpState && player.rb.linearVelocity.y > 0f, "South button must jump.");
                    Require(Mathf.Abs(player.rb.linearVelocity.x) < 0.1f, "Neutral stick must not drift horizontally during a jump.");
                    SetGamepad(new GamepadState());
                    break;
                case 6:
                    Require(player.isGrounded, "Misato must land after releasing jump.");
                    SetGamepad(new GamepadState().WithButton(GamepadButton.West));
                    break;
                case 7:
                    Require(player.currentState == player.attackState, "West button must enter the attack state.");
                    SetGamepad(new GamepadState());
                    break;
                case 8:
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.D, Key.LeftShift));
                    break;
                case 9:
                    Require(player.playerInput.currentControlScheme == "Keyboard&Mouse", "Keyboard input must automatically restore the Keyboard&Mouse control scheme.");
                    Require(player.moveInput.x > Player.InputDeadzone && player.runPressed, "Keyboard movement and sprint must still work.");
                    Require(Mathf.Abs(player.rb.linearVelocity.x - player.runSpeed) < 0.1f, "Keyboard sprint must use runSpeed.");
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                    break;
                case 10:
                    Require(!player.runPressed && player.moveInput == Vector2.zero, "Keyboard release must clear movement and sprint.");
                    Debug.Log("Controller smoke test PASSED: gamepad right/left, sprint, neutral, jump, attack; keyboard movement/sprint/release.");
                    Finish(0);
                    return;
            }

            step++;
            // Horizontal movement steps get a longer window: momentum is now preserved through
            // direction changes (deceleration ramps to zero before reversing), so a reversal needs
            // time to settle before the displacement assertion is meaningful.
            double interval = step == 6 || step == 8 ? 1.5
                : step == 2 || step == 3 ? 0.6
                : 0.2;
            nextStep = EditorApplication.timeSinceStartup + interval;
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

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }

    private static void Finish(int exitCode)
    {
        SessionState.SetBool("Misato.ControllerSmokeTest", false);
        EditorApplication.update -= Tick;
        if (gamepad != null && gamepad.added)
            InputSystem.RemoveDevice(gamepad);
        if (keyboard != null && keyboard.added)
            InputSystem.RemoveDevice(keyboard);
        if (mouse != null && mouse.added)
            InputSystem.RemoveDevice(mouse);
        if (changedBackgroundBehavior)
        {
            InputSystem.settings.backgroundBehavior = backgroundBehavior;
            InputSystem.settings.editorInputBehaviorInPlayMode = editorInputBehavior;
            changedBackgroundBehavior = false;
        }
        EditorApplication.isPlaying = false;
        if (batch)
            EditorApplication.Exit(exitCode);
    }
}
#endif

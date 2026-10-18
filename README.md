# Misato
AdultSpaceAdventure

## Controls

Play starts in the placeholder first level, `Assets/Scenes/TutorialScene.unity`, which
introduces each control one at a time. A banner in the top-left names the current
action and its keyboard and controller buttons; the level waits until you actually
perform it, then advances to the next control. Clear all five prompts and the run
continues into `Assets/Scenes/SampleScene.unity`.

You can also open `Assets/Scenes/SampleScene.unity` directly and enter Play Mode.
Focus the Game view before playing. Unity's Input System switches automatically
between keyboard/mouse and a supported gamepad, including Xbox and PlayStation
controllers.

| Action | Keyboard / mouse | Xbox | PlayStation |
| --- | --- | --- | --- |
| Move | A/D or left/right arrows | Left stick | Left stick |
| Jump | Space | A | Cross |
| Attack | K or left mouse button | X | Square |
| Sprint (hold while moving) | Left Shift | Left stick click | L3 |

Releasing horizontal input stops horizontal movement, including during a jump.
Connect the controller before or during play; press a gameplay button or move the
left stick to switch to it.

### Tutorial smoke test

In Unity, choose **Tools > Misato > Run Tutorial Smoke Test** with Play Mode off and
no unsaved scene changes. The test opens `TutorialScene`, enters Play Mode, and uses
a virtual gamepad to confirm the director teaches move, sprint, jump, attack and
slide in order and only advances once each action is performed. Results appear in
the Console; Play Mode stops afterward.

### Controller smoke test

In Unity, choose **Tools > Misato > Run Controller Smoke Test** with Play Mode off
and no unsaved scene changes. The test opens SampleScene, enters Play Mode, and
uses a virtual gamepad to verify right/left movement, sprint, jump, release, and
attack through the scene's actual PlayerInput component. It then checks keyboard
movement and sprint. Results appear in the Console; Play Mode stops afterward.
This is automated input verification, not a substitute for testing a physical controller.

## Game Over and main menu

Builds start in `Assets/Scenes/MainMenu.unity`, with Play and Quit options.
Play loads the tutorial first level, which hands off to SampleScene once every
control has been introduced. Misato starts with 10 health; when her `Health`
component reaches zero, she enters the Game Over state and the level pauses.

- **Retry** reloads the current level with full health.
- **Main Menu** returns to the menu.
- **Quit** closes the built game (or stops Play Mode in the Unity editor).

Use the mouse, keyboard arrows and Enter, or controller stick/D-pad and A/Cross
to choose a menu option. Retry is selected initially. UI navigation continues
while gameplay is paused.

Existing damage systems can call `Health.ChangeHealth(-damage)` on the Player.
This adds the death response, not new enemy attacks or collision damage.

To verify the complete flow, stop Play Mode, save scene changes, and choose
**Tools > Misato > Run Game Flow Smoke Test**. The test applies lethal damage,
checks the paused menu and controller navigation, retries, visits the main menu,
starts a new game, and checks Quit. It ends Play Mode and reports results in the Console.

## C# lint

With the Unity project open at least once to generate `Assembly-CSharp.csproj`, run:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\lint.ps1
```

The check requires the .NET SDK and checks formatting and analyzer diagnostics for C# scripts under `Assets/Script`.

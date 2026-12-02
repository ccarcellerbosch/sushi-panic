# Tutorial Kit

Step-based first-time tutorials for Unity games with a uGUI canvas. The kit knows nothing about any game. The game
supplies three things:

- what to point at (targets);
- when a step is done (conditions and triggers);
- where progress is saved.

The kit plays the steps, gates input and draws the overlay.

Sushi Panic uses it in `Assets/_Project/Scripts/Game/Tutorial/SushiTutorial.cs`.

## Install in another project

The kit is a Unity package with no dependency beyond uGUI (`com.unity.ugui` 2.0, which includes TextMeshPro).

- **Copy:** put the folder in the project's `Packages/` folder.
- **Git URL:** add it from the Package Manager:

```
https://github.com/ccarcellerbosch/sushi-panic.git?path=Packages/com.criscarceller.tutorial-kit
```

The runtime assembly is `TutorialKit` and is not auto-referenced, so add it to the game's asmdef.

To run the kit's tests in a project, list the package under `testables` in `Packages/manifest.json`.

## How a tutorial is made

A **script** is a list of **chapters**. Each chapter is a list of **steps**.

```csharp
var script = new TutorialScript();

script.Chapter("cook")
    .Dialogue("Welcome to the restaurant!", chef)
    .Point(counter, HasTwoDishes, "Tap the counter to cook", chef);

script.Chapter("merge")
    .Drag(firstDish, secondDish, merged, "Drag a dish onto its twin");

script.Chapter("upgrade", startsWhen: CanAffordAnUpgrade)
    .Reveal("upgrades")
    .Point(upgradeButton, upgraded, "Buy an upgrade");

director.Play(script, progress);
```

- **Chapters run in order.** A chapter with `startsWhen` waits until that condition is true; the game stays free to
  play meanwhile.
- **A chapter is saved as done when its last step ends.** If the player quits halfway through, the chapter starts again
  from its first step next time. So write each chapter to make sense from the top.
- **Chapter ids are saved.** Keep them stable from one version to the next. A chapter added in an update runs for
  players who have finished the others.

## Steps

| Step | Builder | What it does | Input |
|---|---|---|---|
| `DialogueStep` | `Dialogue(text)` | A line the player taps through | None reaches the game |
| `DialogueStep` with a speaker | `Dialogue(text, speaker)` | The same, with the character's portrait and name | None reaches the game |
| `PointerStep` | `Point(target, until)` | A pointer presses on the target until the goal is met | Only on the target |
| `PointerStep` with a caption | `Point(target, until, caption, speaker)` | Pointer and dialogue together | Only on the target |
| `PointerStep` as a drag | `Drag(from, to, until, caption)` | The pointer slides from one target to another | Only on the first target |
| `WaitStep` | `WaitFor(until, caption)` | Waits for a game state or event | All of it, by default |
| `RevealStep` | `Reveal(features)` | Pops in objects hidden until now, and saves that they show | Unchanged |
| `DelayStep` | `Delay(seconds)` | A pause, so an animation can finish | None reaches the game |
| `ActionStep` | `Do(action)` | Runs game code, such as closing a panel | Unchanged |

Every step can also be built directly and added with `Add(step)`; its properties (caption, speaker, input policy,
placement) are then set with an object initializer.

A step's goal is one of two things:

- a `Func<bool>` the step checks every frame;
- a `TutorialTrigger` that the game fires from its own events, such as
  `board.OnItemsMerged += (a, b, item) => merged.Fire();`. A step resets its trigger when it starts, so a fire from
  earlier doesn't count.

### A new kind of step

Subclass `TutorialStep`:

- `Enter` sets the stage up;
- `Tick` returns true once the step is over;
- `Exit` takes down what `Enter` put up.

The stage (`ITutorialStage`) offers dialogue, the pointer, the input policy and reveals.

```csharp
public sealed class FocusCameraStep : TutorialStep
{
    private readonly CameraRig _rig;
    private readonly Vector3 _point;

    public FocusCameraStep(CameraRig rig, Vector3 point) { _rig = rig; _point = point; }

    public override void Enter(TutorialContext context)
    {
        context.Stage.SetInput(InputPolicy.BlockAll);
        _rig.FocusOn(_point);
    }

    public override bool Tick(TutorialContext context, float deltaTime) => _rig.IsSettled;

    public override void Exit(TutorialContext context) => context.Stage.SetInput(InputPolicy.Free);
}
```

## Targets

A target says where something is on screen, every frame:

| Target | For |
|---|---|
| `RectTransformTarget` | A UI element; unavailable while it is inactive |
| `WorldTarget` | A transform, or a world point the game works out every frame, seen through a camera, with a radius in world units |
| `CustomTarget` | Anything else the game can measure, such as "whichever upgrade button is cheapest right now" |

## Input gating, and why nobody gets stuck

`TutorialOverlay` lies over the whole screen. Its `TutorialBlocker` is an invisible graphic that takes the touches the
tutorial holds back. Over the target there is a hole, where touches fall through to whatever lies below.

The overlay blocks:

- **UI**, because it is drawn above every panel;
- **world input**, as long as that input ignores touches that start on UI (an `EventSystem` raycast, as most games do).

**If a target can't be shown, nothing is blocked.** That covers a target that is hidden, off screen or gone. It means a
player can never be locked behind a pointer at nothing: they can pan back, or make the target appear again.

## The overlay

Build it under the canvas root, as its last child:

```
Tutorial (TutorialOverlay, TutorialDirector)
├── Blocker (TutorialBlocker), stretched to the screen
├── Shades, stretched: four Images, anchored and pivoted at their bottom left, raycast target off
└── Content: the safe area
    ├── Dialogue (TutorialDialogueBox)
    │   └── Box: text, speaker (portrait and name), "tap to continue" hint
    └── Pointer (TutorialPointer): an Image, raycast target off
```

Then:

- add a `TutorialRevealable` to every object a `RevealStep` may reveal;
- list those revealables on the overlay.

Each revealable switches its own GameObject on and off, so give it one that nothing else switches.

## Tests

`Tests/Editor` covers:

- the runner: chapter order, start conditions, saving, instant steps, triggers, no allocation per tick;
- each built-in step's effect on the stage;
- the blocker's hole;
- the saved form of the progress.

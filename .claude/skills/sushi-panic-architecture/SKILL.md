---
name: sushi-panic-architecture
description: What is specific to the Sushi Panic codebase. Covers assemblies and folders, how a touch becomes a merge, the bootstrap and when services arrive, where new code goes, project recipes, the reference device and its budgets, and the verification commands. Use it together with the general unity-mobile-engineering skill before changing or reviewing code in this repository.
---

# Sushi Panic codebase

General practice comes from the `unity-mobile-engineering` skill. This skill only adds what is particular to this repository. The game itself is described in `docs/slice-spec.md`.

## Assemblies and folders

| Layer | Assembly | Folder (`Assets/_Project/`) |
|---|---|---|
| Rules | `SushiPanic.Domain` (`noEngineReferences`) | `Scripts/Domain/`. `Core/` holds `IRandom`, `IClock` and `Pcg32Random` |
| Feel | `SushiPanic.Feel` | `Scripts/Feel/`. `Spring` today; tweens, shake and pools in M4 |
| Game | `SushiPanic.Game` | `Scripts/Game/`: `Interaction/`, `CameraControl/`, `Board/`, `Feedback/`, `UI/`, `Platform/`, `Debugging/`, `Greybox/` |
| Tools | `SushiPanic.Editor` | `Scripts/Editor/` |
| Tests | `SushiPanic.Tests.EditMode` | `Tests/EditMode/` |

- The project is small, so it has one assembly per layer, and features are folders inside them. A feature gets its own assembly only if it grows big enough, as the general skill describes.
- `ArchitectureTests` enforces the direction of references:
  - Domain references no Unity and no other `SushiPanic.*` assembly;
  - Feel references no `SushiPanic.*` assembly;
  - no runtime assembly references the Editor.
- Settings assets live in `Assets/_Project/Settings/`.
- The `Interactable` physics layer is layer 6, exposed in code as `GameLayers`. `ProjectSetup.EnsureInteractableLayer()` creates it.

## From a finger to a merge

Steps 6 and 7 arrive with M3 and later.

1. **`PointerInput`** polls EnhancedTouch, or the mouse in the editor. It drops pointers that start over UI, using the `EventSystem` it was given.
2. **`GestureDispatcher`** asks `PhysicsWorldPicker` what is under a new pointer, then drives `GestureRecognizer`.
3. **`GestureRecognizer`** steps through `Idle → Pressed → Dragging | Panning | Pinching → WaitingForRelease`.
   - Thresholds come from `GestureSettings`, in millimetres.
   - `ScreenDensity` converts them to pixels.
4. **The dispatcher calls `ITappable`, `IDraggable` or `ICameraController`.** `CameraRig` is the camera implementation.
5. **`BoardDragConfinement` keeps a dragged item on the board (spec §4).**
   - While the finger is outside the board, the item waits at the point where the finger crossed the edge.
   - It follows again when the finger comes back.
6. *(M3)* **On release, the view asks the domain board to resolve the drop.** The domain decides the result: move, merge, swap, gate prompt or bounce.
7. *(M3+)* **Views and feedback react to the domain event,** following the feedback matrix in spec §12.

## Bootstrap and services

`GameBootstrap` is the entry point of `Main.unity`.

- If a scene reference is missing, it fails with "Rebuild the scene: Sushi Panic/Scene/Rebuild Main Scene".
- It sets the target frame rate (60, with `vSyncCount = 0`).
- It creates the debug HUD only when `Debug.isDebugBuild` is true.
- **Today (M2)** there are no services yet. `GameBootstrap` wires the camera rig, picker, dispatcher and input by hand.
- **From M3,** the service registry from the general skill arrives together with the first domain services: board, wallet, spawning.
  - `GameBootstrap` registers the services and initialises them.
  - Input routing becomes a service.
  - Views reach services through `LazyService<T>`.

`MainSceneBuilder` generates `Scenes/Main.unity`: change the builder and rebuild, and never edit the scene by hand. Greybox colours and primitives live in `GreyboxPalette` and `GreyboxPrimitives`.

## Recipes for this repo

- **New rule.**
  - Put it in `Scripts/Domain/<Feature>/` and its tests in `Tests/EditMode/`, using a seeded `Pcg32Random`.
  - The rule's numbers come from the spec: chains, gates, spawn tables, economy.
  - When code needs a number the spec doesn't give, update the spec first.
- **Something the player can touch.**
  - A MonoBehaviour in `Game/<Feature>/` implementing `ITappable` or `IDraggable`.
  - Its collider goes on `GameLayers.Interactable`.
  - `MainSceneBuilder` creates it, and `GameBootstrap` calls its `Initialize`.
  - Routing changes get a case in `GestureDispatcherTests`, using its fakes.
- **New tunable.** Add a field to an existing settings asset (`GestureSettings`), or create a new asset that `MainSceneBuilder` writes to `Settings/`.
- **Juice.**
  - Use `Feel.Spring`, and wake and sleep the component like `SquashOnTap` does.
  - Look up the action's row in spec §12 first.
- **Camera changes.**
  - The framing is fixed: 3/4 view, pitch 45°, yaw 25°, size 5.75 (spec §10).
  - `CameraRig` maps screen to ground analytically, and `CameraRigTests` checks that mapping against Unity's own projection.

## Reference device and budgets

- **Device: Xiaomi 13T Pro,** 1220×2712 at 446 dpi.
- **Budgets (spec §14):**
  - 60 fps;
  - main thread ≤ 8 ms;
  - 0 B GC per gameplay frame;
  - ≤ 100 batches and ≤ 25 SetPass calls;
  - ≤ 150k triangles;
  - APK < 150 MB.
- **Board readability:** a cell must be at least 8 mm on screen at default zoom.
  - `FramingCapture` measures it without a phone.
  - The debug HUD measures it on the device.
- **Profiler captures** go in `docs/perf/`, named after the milestone.

## Verifying and shipping a milestone

- **The batch commands are in `CLAUDE.md`:** tests, scene rebuild, framing capture, development APK.
  - The Unity Editor must be closed for this project while they run.
  - Logs go to `Logs/`, the APK to `Builds/Android/`.
- **Each milestone (spec §16) has its own branch,** `m<N>-<topic>`, and one PR to `main`.
  - The PR lists the evidence and a device checklist.
  - The user plays the APK on the 13T Pro before merging.
- **GitHub account details** live in `CLAUDE.local.md` (git-ignored). Read them before any `gh` or push command.

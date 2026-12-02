---
name: sushi-panic-architecture
description: What is specific to the Sushi Panic codebase. Covers assemblies and folders, how a touch becomes a merge, the bootstrap and when services arrive, where new code goes, project recipes, the reference device and its budgets, and the verification commands. Use it together with the general unity-mobile-engineering skill before changing or reviewing code in this repository.
---

# Sushi Panic codebase

General practice comes from the `unity-mobile-engineering` skill. This skill only adds what is particular to this repository. The game itself is described in `docs/slice-spec.md`.

## Assemblies and folders

| Layer | Assembly | Folder (`Assets/_Project/`) |
|---|---|---|
| Rules | `SushiPanic.Domain` (`noEngineReferences`) | `Scripts/Domain/`: `Core/` (`IRandom`, `IClock`, `Pcg32Random`), `Services/` (registry), `Catalogue/`, `Economy/`, `Board/`, `Gates/`, `Stations/`, `Floor/` (furniture, placement rules, shop, grid and A*), `Orders/`, `Save/` (save data and its checks) |
| Feel | `SushiPanic.Feel` | `Scripts/Feel/`: `Spring`, `Tween` and `Ease`, `Shake`, `Arc`, `Damp`, `SquashStretch`, `Pool<T>`, and the `*Tuning` structs that config assets use |
| Game | `SushiPanic.Game` | `Scripts/Game/`: `Rules/`, `Interaction/`, `CameraControl/`, `Board/`, `Stations/`, `Dining/`, `Furniture/`, `Dishes/`, `Feedback/`, `UI/`, `Save/` (file and autosave), `Platform/`, `Debugging/`, `Tutorial/` |
| Tools | `SushiPanic.Editor` | `Scripts/Editor/` |
| Tests | `SushiPanic.Tests.EditMode` | `Tests/EditMode/` |
| Tutorial package | `TutorialKit`, with tests in `TutorialKit.Tests` | `Packages/com.criscarceller.tutorial-kit/` (embedded; listed in `testables`) |

- The project is small, so it has one assembly per layer, and features are folders inside them.
- Namespaces follow the folders. Keep the dependencies between feature folders one way: `Board` uses `UI` (the gate prompt) and `Dining` (where served dishes fly), and all of them use `Dishes`. A feature gets its own assembly only if it grows big enough, as the general skill describes.
- `ArchitectureTests` enforces the direction of references:
  - Domain references no Unity and no other `SushiPanic.*` assembly;
  - Feel references no `SushiPanic.*` assembly;
  - no runtime assembly references the Editor.
- Settings assets live in `Assets/_Project/Settings/`.
- The `Interactable` physics layer is layer 6, exposed in code as `GameLayers`. `ProjectSetup.EnsureInteractableLayer()` creates it.

## From a finger to a merge

1. **`PointerInput`** polls EnhancedTouch, or the mouse in the editor. It drops pointers that start over UI, using the `EventSystem` it was given.
2. **`GestureDispatcher`** asks `PhysicsWorldPicker` what is under a new pointer, then drives `GestureRecognizer`.
3. **`GestureRecognizer`** steps through `Idle → Pressed → Dragging | Panning | Pinching → WaitingForRelease`.
   - Thresholds come from `GestureSettings`, in millimetres.
   - `ScreenDensity` converts them to pixels.
4. **The dispatcher calls `ITappable`, `IDraggable` or `ICameraController`.** `CameraRig` is the camera implementation.
5. **`BoardDragConfinement` keeps a dragged item on the board (spec §4).**
   - While the finger is outside the board, the item waits at the point where the finger crossed the edge.
   - It follows again when the finger comes back.
6. **Each `ItemView` forwards its drag to `ItemDragHandler`.**
   - While the finger moves, it asks `IBoardService.PreviewDrop` what a drop would do. Items that would merge pulse when one is picked, and the item under the dragged one wobbles.
   - On release it calls `IBoardService.Drop`. The finger decides a sale (it's over the `SellBinView`); otherwise the item decides the cell. `MergeRules` holds the decision as a pure function.
   - It animates only the refusals itself: the elastic return, and the "no" shake plus the `GatePromptView` for a locked gate.
7. **`BoardView` mirrors the domain events.** It keeps one pooled `ItemView` per occupied cell and animates moves, merges, swaps, sales, undone sales and spawns.
   - Motion lives in `ItemMotion`, a plain class the view applies to its transform.
   - The rest of the feedback matrix (spec §12: particles, audio, haptics) arrives in M9, listening to the same events.

## From a customer to coins

1. **`RulesTicker` calls `IOrderService.Tick()`.** An empty table gets customers once its arrival time has passed, and a VIP whose time ran out leaves (`OnCustomerLeft`). The first order is scripted, and the rest roll around the best dish discovered (spec §7).
2. **`DiningView` seats one pooled `CustomerView` per dish.** Dish `n` takes seat `n` of the table, read from `IFloorService.TryGetTable`: tables are furniture, so their seats move with them. It asks `IFloorService` for an A* path from the entrance to the seat (spec §9). `CatMotion` walks it with hops, the second cat a moment after the first. Each cat keeps its seat cell, so its way out starts there.
3. **The table's `OrderBubble` shows the order** once the whole group sits. There is one bubble per table slot, and `DiningView` moves it above its table when customers come (`CustomerView` reports `onSeated`). The order belongs to the table; the cats only eat.
   - On every board or order change, `DiningView` asks `IOrderService.IsDishReady` (a tick per dish) and `CanServe` (the bubble's ready colour).
   - `BoardView` badges the wanted items.
4. **Tapping the bubble calls `IOrderService.Serve`.** It takes the dishes off the board (`IBoardService.TakeForOrder`, lowest cells first) and pays.
   - `MissingItems` shows the `MessageToastView`.
   - Each dish carries a `ServeDestination` (table and dish), so `BoardView` flies it to the right cat through `DiningView.ServeTarget`.
   - The cats eat and cheer, then walk out. `CoinCounterView` rolls the balance up.
5. **Tapping a cat does nothing.** Only VIPs ever leave unserved, when the bar in their table's bubble runs out.

## From the shop to the floor

1. **Tables are order slots.** `IOrderService.TableCount` is `IFloorService.TableSlotCount`: the starting tables plus every table the shop sells. A slot gets customers only while a table stands in it; a placed table gets its first ones after the usual wait.
2. **`ShopPanelView` buys through `IFloorService.Buy`** (refusals shake the button). A bought piece goes to storage, then `EditModeView.TryPlaceFromInventory` puts it on the free spot nearest the middle of the dining area on screen (`TryFindSpot`) and selects it. When the floor is full it stays in storage, and its shop row offers to place it later.
3. **`FurnitureLayoutView` mirrors `OnFurniturePlaced`, `OnFurnitureMoved` and `OnFurnitureStored`** with one pooled `FurnitureView` per piece. The root snaps to its cells; the model glides after it and drops in with a squash.
4. **In edit mode, a `FurnitureView` reports taps and drags to `EditModeView`.** Its collider is on only in edit mode, so furniture never gets in the way of play.
   - While dragging, `CheckMove` runs once per new cell (it allocates nothing) and the footprint turns green or red.
   - On release it calls `Move`. A refusal sends the piece back and shows the reason from `PlacementMessages`.
   - Rotate turns a piece about its middle; Store puts it back in storage.
5. **`FloorLayout` holds the placement rules,** checked in this order: inside the floor, no overlap, no reserved cell and no other table's seat, the piece's own seats free, then a BFS flood from the entrance that must reach every seat. The floor service writes the same layout into the A* grid after each change.
6. **A table with customers stays put.** `OrderService` implements `ITableOccupancy`, so the floor refuses a table with an order. `DiningView.HasCustomersAt` also covers cats still eating or walking out. The last table can't be stored.

## Feedback and the tutorial

- **`FeedbackDirector`** plays the sound and vibration columns of spec §12. It listens to the domain events itself, and the board view tells it about picks, hovers and refused drops (`IItemFeedback`).
  - `SoundPlayer` plays the clips of `SoundBank`, which `SoundSynth` synthesises in the editor.
  - `AndroidHaptics` makes its `VibrationEffect`s once and plays them with raw JNI calls, so a vibration allocates nothing. `AndroidVibratePermission` adds the permission at build time.
- **`VfxPlayer`** has one world-space particle system per `VfxCue` (built by `VfxBuilder`) and emits bursts where it is asked. The views that know where things happen call it: stations, board, dining, banner, furniture.
- **The juice toggle** (debug HUD) mutes sounds, vibrations and particles, and puts `FeelConfig` in calm mode.
  - Every feel group derives from `FeelGroup`. Calm, it returns flat values: no lift, squash, overshoot, shake or hop, and straight arcs of the same duration.
  - Views keep references to the groups, so the switch reaches them all. A new decorative number needs its calm value too.
- **The tutorial runs on the Tutorial Kit package,** which knows nothing about the game. Its README explains the steps, targets and overlay.
  - `SushiTutorial` (`Game/Tutorial/`) writes the chapters, gives the kit its targets (`WorldTarget`, `RectTransformTarget`, `CustomTarget`), its conditions and its `TutorialTrigger`s, and keeps the progress in the save through `TutorialProgressAdapter`.
  - `ITutorialService` (domain) saves the chapters done and the features revealed, and answers the chapters' questions: a merge pair, a servable table, the cheapest affordable upgrade or decoration. Its board searches are cached until the board or the orders change.
  - `TutorialUiBuilder` builds the overlay as the canvas root's last child, so it covers every panel, and tags the station signs, shop and edit buttons with `TutorialRevealable` (ids in `TutorialFeatures`).
  - The overlay's blocker is a UI graphic. `PointerInput` ignores touches that start on UI, so the blocker gates world input too.
  - Chapter and feature ids are saved: never rename them. Save version 3 holds them; older saves skip the tutorial (`SaveData.FirstVersionWithTutorial`).
- **Earned coins fly to the counter.** `CoinFlightView` launches pooled icons from where the coins were earned; `CoinCounterView.Hold` keeps them out of the shown balance until each `Land`s.

## Bootstrap and services

`GameBootstrap` is the entry point of `Main.unity`.

- If a scene reference is missing, it fails with "Rebuild the scene: Sushi Panic/Scene/Rebuild Main Scene".
- It sets the target frame rate (60, with `vSyncCount = 0`).
- It creates the debug HUD only when `Debug.isDebugBuild` is true.
- **Services.** `GameBootstrap` turns `RulesSettings` into a `GameCatalogue`, validates it, then registers `IWalletService`, `IGateService`, `IBoardService`, `IStationService`, `IFloorService`, `IOrderService`, `ITutorialService` and `ISaveService` and calls `ServiceLocator.InitializeAll()`.
- **The save loads right after,** before any view wakes, so views show the restored game from their first frame.
  - `SaveStore` reads `save.json` in `Application.persistentDataPath`, and `ISaveService.Restore` hands each service its part.
  - A save that can't be read (`SaveDataException`) is set aside as `save.json.bad`. The services are replaced by new ones, and a new game starts.
  - `AutosaveDriver` writes 1.5 s after the last change, and at once when the app goes to the background. The debug HUD's **New game** deletes the save and reloads the scene.
  - `ServiceLocator` lives in `Domain/Services/`. While a service initialises, it refuses lookups the service didn't declare in `Dependencies`.
  - The bootstrap clears the registry in `OnDestroy` and in a `SubsystemRegistration` load hook.
- **Still wired by hand:** the camera rig, picker, dispatcher and input. Nothing else needs them, so they don't need to be services.
- **Views** (`BoardView`, `StationView`, `SellBinView`, `DiningView`, the UI views) get their scene references from `MainSceneBuilder` and their services through `LazyService<T>`.
- **Time-based rules** (station recharge, customer arrivals) move on through `RulesTicker`, which ticks them every frame.
  - The bootstrap runs first (`DefaultExecutionOrder(-1000)`), so views can resolve services in `Awake`.
  - Views that sleep by disabling themselves subscribe in `Awake` and unsubscribe in `OnDestroy`: `OnDisable` would drop their subscriptions every time they go to sleep.
- **Checks at start-up:** the rules (the starting furniture goes through the same placement rules as the player's), the dish and furniture catalogues against the rules, and the scene's board, floor and order bubbles against the rules. Any mismatch throws with the list of problems.

`MainSceneBuilder` generates `Scenes/Main.unity`: change the builder and rebuild, and never edit the scene by hand.
- `GameplayBuilder` builds the board, stations and sell bin from the rules, and wires the views. `DiningBuilder` builds the floor grid and one order bubble per table slot.
- `FurnitureBuilder` builds a greybox prefab per piece (a table's stools stand on its seats), the `FurnitureCatalogue` and the layout view; `FurnitureUiBuilder` builds the Shop and Edit buttons, the edit bar and the shop panel.
- `UiBuilder` builds the canvas, the undo and message toasts and the gate prompt; `HudBuilder` the coin counter with its paw coin.
- `ItemPrefabBuilder` and `CatPrefabBuilder` build the pooled prefabs; `OrderBubbleBuilder` builds the order bubble.
- Greybox colours, meshes and primitives live in `GreyboxPalette`, `GreyboxMeshes` and `GreyboxPrimitives`.
- **Art (M8), all from code:**
  - `RoomBuilder`: the room (floor, walls, timber, lanterns, scroll, shelf, window, noren, garden).
  - `AtmosphereBuilder`: post-processing and the navy backdrop.
  - `DishMeshBuilder` and `CatMeshBuilder`: the dish models and cat coats.
  - `IconPainter` and `GreyboxTextures`: the HUD icons and the plank texture.
- **Models and their colours.** `MeshComposer` builds a model from low-poly shapes with each part's colour in the vertex colours, drawn by `Shaders/VertexColourLit.shader` (`GreyboxPalette.VertexColour`).
  - `MeshBaker` bakes a group of primitives into one such mesh: lit parts in one, glowing parts in another (`VertexGlow`).
  - Use it for anything static; keep apart what a view moves (badges, signs, the maneki-neko's paw).
- `SerializedFields` sets private serialized fields the way the inspector would, so runtime classes need no editor-only setters.
- `SceneWiringTests` fails if any project component in the scene, the item prefab or a furniture prefab has an unassigned reference.

## Recipes for this repo

- **New rule.**
  - Put it in `Scripts/Domain/<Feature>/` and its tests in `Tests/EditMode/Domain/`.
  - Tests build the real services with `DomainHarness`, which uses the spec numbers, a `FakeClock`, and a seeded `Pcg32Random` or a `ScriptedRandom`. Clear the `ServiceLocator` in `SetUp` and `TearDown`.
  - The rule's numbers come from the spec: chains, gates, spawn tables, economy.
  - When code needs a number the spec doesn't give, update the spec first.
- **Something the player can touch.**
  - A MonoBehaviour in `Game/<Feature>/` implementing `ITappable` or `IDraggable`.
  - Its collider goes on `GameLayers.Interactable`.
  - A builder creates it and sets its references with `SerializedFields`; it reaches services through `LazyService<T>`.
  - Routing changes get a case in `GestureDispatcherTests`, using its fakes.
- **New service.**
  - Add an interface `I<Name>Service : IService` and a sealed implementation in `Domain/<Feature>/`, or in `Game/` if it needs Unity.
  - List every service it resolves in `Dependencies`, then register it in `GameBootstrap.RegisterServices`.
  - Add it to `DomainHarness` too, so its declared dependencies are checked by every test that uses the harness.
- **New state that must survive a restart.**
  - Add its fields to `SaveData` (or one of its parts), with plain types: UTC ticks for times, flat arrays.
  - The service that owns the state writes it in `WriteTo` and checks and reads it in `ReadFrom`, with a readable `SaveDataException` for anything off.
  - If an old save can't be read as it is, bump `SaveData.CurrentVersion` and convert in `SaveService.Restore` or in the owner's `ReadFrom`. Decide by the version (`SaveData.FirstVersionWithFurniture`), never by a null: `JsonUtility` fills in missing objects.
  - `SaveStoreTests` loads a real old JSON file through `SaveStore`, where a null check would have been fooled.
  - Cover it in `SaveServiceTests`: a round trip, and a damaged value.
- **New tunable.**
  - Gameplay numbers go in `RulesSettings`, with the spec value as the default.
  - Feel numbers go in `FeelConfig` and input numbers in `GestureSettings`. Anything else gets a new asset that `MainSceneBuilder` writes to `Settings/`.
  - `RulesSettingsDataTests` checks the shipped asset against the spec.
- **Juice.**
  - Look up the action's row in spec §12 first.
  - Use the `Feel` primitives. Every number goes in `FeelConfig`, grouped by actor (`ItemFeel`, `StationFeel`, `SellBinFeel`, `UiFeel`, `CatFeel`, `FurnitureFeel`).
  - Wake the component when the effect starts and let it disable itself once settled, like `StationView` does.
- **New dish or ingredient name.** Edit `DishCatalogue` (presentation only). Its `Validate` runs at start-up and in `DishCatalogueDataTests`, against the rules.
- **New or changed dish model.** Add a recipe to `DishMeshBuilder` (eight per chain; later levels reuse the last one and show their number).
  - Every dish gets a baked contact shadow and must stay under 2k triangles; the builder throws otherwise.
- **Colours in code.**
  - Vertex colours reach the shader as they are, so `MeshComposer` converts them with `.linear` (the project is linear).
  - For glow, use an unlit material with an HDR colour (`GreyboxPalette.Glowing`), not a Lit emission keyword set from code: here, the keyword did not survive a reload.
- **Checking the look.** The framing capture renders through a full camera render, so it includes post-processing. `Logs/reference/` (git-ignored) holds the M8 mockup for side-by-side checks.
- **New piece of furniture.** Add it to `RulesSettings` (size, price, shop limit, and seats for a table), its name to `FurnitureCatalogue` in the same order, and its look to `FurnitureBuilder` by id. A table needs a seat per dish an order can hold and a shop limit, since each one opens an order slot.
- **Changing the starting furniture, the entrance, a reserved area or an obstacle.** Edit the floor in `RulesSettings` (cells of 0.5 m) and rebuild the scene. Validation runs the starting furniture through the player's placement rules.
  - Obstacles are authored to cover the board, stations and sell bin. If those move in the scene, update the obstacles too.
  - At the default zoom, the 25° yaw pushes the back-left of the room off screen, so the dining area stays to the right.
- **Code that runs every frame or on every finger move.** Add a case with `NoAllocation.Assert`, which warms the code up once and then fails on any GC allocation.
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

- **The commands are in `CLAUDE.md`:** tests, scene rebuild, framing capture, development APK.
  - The framing capture also renders a board full of sample dishes and a seated customer at every table (`full_board.png`), to check that levels and orders stay readable. Every capture shows the starting furniture and one of each decoration.
  - On the device, the debug HUD shows the worst GC bytes per frame: it must stay at 0 while dragging and merging.
  - They run in the Unity Editor the user keeps open, through the Unity CLI. Never ask the user to close it; the batch versions are only for when no Editor has the project open.
  - Logs go to `Logs/`, the APK to `Builds/Android/`.
- **Each milestone (spec §16) has its own branch,** `m<N>-<topic>`, and one PR to `main`.
  - The PR lists the evidence and a device checklist.
  - The user plays the APK on the 13T Pro before merging.
- **GitHub account details** live in `CLAUDE.local.md` (git-ignored). Read them before any `gh` or push command.

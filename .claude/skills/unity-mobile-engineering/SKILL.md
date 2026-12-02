---
name: unity-mobile-engineering
description: How to write Unity code for mobile games at a senior level. Covers architecture (engine-free rules, features and assemblies, services resolved through a registry), SOLID, DRY and design patterns in game code, touch input, game feel, phone performance, async, Unity conventions, testing, editor tooling, and how to finish a change. Not tied to any one game. Load it before writing, refactoring or reviewing Unity C# code, together with the project's own skill or CLAUDE.md for names, budgets and commands.
---

# Unity mobile engineering

This is a way of writing game code for phones. It doesn't belong to any one game. The project supplies the specifics: assembly names, budgets, folders, commands and the target device, through its own skill, `CLAUDE.md` or spec. When the two disagree, the project wins.

What good looks like:

- A reviewer can follow any feature from the finger to the pixels by reading the code, without running it.
- Game rules run, and are tested, without Unity.
- The phone does no work while the screen is still, and allocates nothing while the player plays.
- Every action gets feedback, and no feedback can change the rules.
- Every change arrives with proof.

## Shape of the codebase

Three runtime layers and one tooling layer. Dependencies point one way:

```
Tools (editor only) ──► Game (Unity) ──► Rules (plain C#)
                              └────────► Feel  (generic motion and feedback)
Tests ──► any layer
```

- **Rules.** The game's decisions and the state they act on: economy, progression, inventory, resolving merges, matches or fights, timers, the save model. Plain C#, with no Unity API calls. Randomness and time come in through interfaces (`IRandom`, `IClock`), so the same seed always plays the same game.
- **Feel.** Motion and feedback building blocks: springs, tweens, shakes, pools. They know no game types, so they move from project to project unchanged.
- **Game.** Everything that calls Unity:
  - input adapters, the camera, views and UI;
  - audio, haptics, file I/O;
  - ScriptableObject configs;
  - the bootstrap.
- **Tools.** Editor-only code: scene and content builders, validators, build and capture scripts.

Why: the rules are where the bugs are, and where tests on a device cost the most. Kept engine-free, they test in milliseconds and cannot get tangled with rendering.

### Features and assemblies

- **Code is grouped by feature:** one folder per feature (`Board/`, `Shop/`, `Customers/`), inside the layer it belongs to.
- **Small features don't get an assembly of their own.** A small project, or the small features of a big one, share a few assemblies:
  - one engine-free assembly for rules (`noEngineReferences: true`);
  - one for the Unity side;
  - one for editor tools;
  - one for tests.
- **A big feature gets its own assembly,** named `<Product>.<Feature>`, with `.Editor` and `.Tests` beside it when it needs them.
  - Signs that it's time: the feature has grown past roughly 20 files, another game could reuse it, or recompiling it slows everyone down.
  - If the feature has real rules, split it in two: the engine-free core, and a Unity assembly next to it for its views and adapters. The compiler then keeps the rules clean.
- **Namespaces** follow the assembly and the folder: `<Product>.<Feature>`.
- **Asmdefs reference each other by GUID,** so renaming an assembly doesn't break the ones that use it.
- **An architecture test** reads each assembly's references and fails when an arrow points the wrong way.

### Where new code goes

Ask these questions in order:

1. Is it a system that many parts of the game use: the wallet, the board, saving, audio? It's a **service** (next section).
2. Does it *decide* something: a number, whether an action is allowed, what happens next? It goes in **Rules**.
3. Is it motion or feedback that any game could use? It goes in **Feel**.
4. Does it call a Unity API? It goes in **Game**, in the folder of the feature it serves.
5. Does it only run in the editor or in batch mode? It goes in **Tools**.

### File size

Production files stay under about **400 lines**. When one grows past that, split it: pull out a controller for one part of the job, or a helper for a calculation. Test files can be longer, but keep one test class per class under test.

## Services and dependencies

Every system the whole game shares is a **service**: the wallet, the board, saving, audio, haptics, input routing. A service is a plain C# class with one instance for the whole game, registered under its interface.

```csharp
public interface IWalletService : IService
{
    int Coins { get; }
    event Action<int> OnCoinsChanged;
    bool TrySpend(int amount);
}
```

Services that hold game rules are plain C# and live with the rules. Services that wrap Unity, such as audio or saving to disk, live in the Game layer. The registry is plain C# too, so both kinds can use it.

### The registry

- **One registry holds every service:** `ServiceLocator.GetService<T>()`. It is the only static entry point in the runtime code.
- **The bootstrap of the entry scene registers the services in code,** then initialises them all.
  - There is no assembly scanning, so there's no reflection for IL2CPP to strip.
  - The list of services reads from top to bottom in one file.
  - Which implementation backs each interface is decided here, and only here. A debug wallet is a second implementation of `IWalletService`, chosen by the bootstrap; it never subclasses the real one.

```csharp
[DefaultExecutionOrder(-1000)]
public sealed class Bootstrap : MonoBehaviour
{
    private void Awake()
    {
        ServiceLocator.Register<IWalletService>(new WalletService(_economySettings.ToRules()));
        ServiceLocator.Register<IShopService>(new ShopService(_shopSettings.ToRules()));
        ServiceLocator.InitializeAll(); // dependencies first; throws on a cycle or a missing service
    }
}
```

- **Each service lists the services it uses,** and the registry initialises those first.
  - The list includes every service it resolves, even one it only passes on to a controller.
  - A missing entry is an ordering bug that stays hidden until the order happens to change.
  - An EditMode test can catch it: register only a service's declared dependencies, as fakes, and initialise it.

```csharp
public sealed class ShopService : IShopService
{
    private static readonly Type[] DependsOn = { typeof(IWalletService), typeof(IInventoryService) };

    private IWalletService _wallet;
    private IInventoryService _inventory;

    public IReadOnlyList<Type> Dependencies => DependsOn;

    public void Initialize()
    {
        _wallet = ServiceLocator.GetService<IWalletService>();
        _inventory = ServiceLocator.GetService<IInventoryService>();
    }
}
```

- **Plain values go in through the constructor:** settings, a seed, a file path. Other services come from the registry in `Initialize`.
- **A service that must load something first,** such as a save file, initialises asynchronously. The bootstrap awaits the services in order before the game starts.

### Who gets a service, and how

| Code | How it gets what it needs |
|---|---|
| A **service** | `ServiceLocator.GetService<T>()` in `Initialize`, only for the services it lists |
| A **controller**: a short-lived object a service creates for one run, one order or one fight | Through its constructor, from the service that owns it. Never from the registry |
| **Rules models and plain helpers** (`Board`, `MergeRules`) | Through the constructor |
| A **view** (MonoBehaviour) | `LazyService<T>`: resolved the first time it's used, then cached |
| **Editor tools** | Whatever they need; they run once |

- **Why controllers never touch the registry:** the owning service's list stays complete, and a test builds the controller with a plain `new`.
- **Why views resolve lazily:**
  - Scenes and prefabs create views, so views can't take constructor arguments.
  - Resolving on first use means a prefab spawned at any moment finds its services.
  - Caching means no lookup per frame.

```csharp
public sealed class CoinCounterView : MonoBehaviour
{
    [SerializeField] private TMP_Text _label;

    private readonly LazyService<IWalletService> _wallet = new LazyService<IWalletService>();

    private void OnEnable()
    {
        _wallet.Value.OnCoinsChanged += Redraw;
        Redraw(_wallet.Value.Coins);
    }

    private void OnDisable()
    {
        // Only what was already resolved: during shutdown the registry may be empty.
        if (_wallet.IsResolved)
        {
            _wallet.Value.OnCoinsChanged -= Redraw;
        }
    }

    private void Redraw(int coins) => _label.SetText("{0}", coins);
}
```

### Rules around the registry

- **Only services live in it.** A system reached through any other static (`Instance`, `Current`, a static `*Provider`) is a hidden service: make it a real one. Stateless static helpers, such as maths or constants, are fine.
- **Not at runtime:** singleton MonoBehaviours, `Find*`, `Camera.main`, `EventSystem.current`, `SendMessage`.
  - When a service needs a scene object, the bootstrap hands it over, or the object registers itself with the service when it's enabled.
  - Editor tools are the exception, because they run once.
- **Clear the registry when the game starts,** from a `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]` hook. With domain reload turned off, the services from the last play session would otherwise survive.
- **Restart by throwing the services away.** Services implement `IDisposable`. To restart without quitting the app (a language change, a debug reset), dispose every service, clear the registry, reload the scene and register new instances.
  - No service needs to know how to reset itself.
  - An object that survives the reload (`DontDestroyOnLoad`) must drop its cached services and resolve them again.
- **Tests** register fakes in `SetUp` and clear the registry in `TearDown`. Rules and controllers don't need the registry at all.
- **Why a registry:**
  - Any view, prefab or popup reaches the systems it needs without a chain of hand-offs.
  - The start-up order is explicit and checked.
  - Tests and debug builds can swap in other implementations.
  - The cost is that dependencies are less visible than constructor parameters. That's why services list them, and why everything below the services still uses constructors.

## How the parts talk

- **Services own their state.** When a service grows, the controllers it creates own their part of the state and raise the events for it.
- **Events are named `On` plus what happened:** `OnItemsMerged`, `OnOrderCompleted`, `OnCoinsChanged`.
  - Avoid vague names such as `OnChanged` or `OnUpdate`: they don't tell the reader what happened.
  - Unity messages like `OnEnable` aren't events and don't follow this rule.
- **Views render state and forward intent.**
  - They subscribe to service events and redraw. To act, they call a method on a service.
  - They never decide: "can these two merge?" is a question for the rules.
  - They never create services or controllers, seed randomness, or load and parse config. They ask a service for the result.
- **Feedback** (particles, sound, haptics, camera shake) listens to the same events and never writes state. Switching juice off therefore cannot change an outcome.
- **References are direct.** With an event field, "Find Usages" tells you who reacts to a merge. With a global message bus, you would search text instead, and the reaction order would be hidden.
- **Outcomes and errors use different channels.**
  - An expected outcome, such as "not enough coins" or "slot occupied", returns a value: `bool TryX(…, out result)`, or a small result type with a success flag and a reason.
  - `null` or a magic value such as `-1` is never the failure signal.
  - A programmer error, such as broken config or a missing dependency, throws where it enters.
  - Nothing is swallowed. Log the exception object, not only its message: the type and the inner exception are usually where the cause is.

## SOLID and DRY in game code

- **Single responsibility.**
  - Reading touch devices, recognising gestures and routing them change for different reasons: new hardware, a new gesture, a new kind of target. They are three classes.
  - A shop that prices items, animates its panel and writes the wallet is also three classes.
  - Quick check: if the summary needs "and", split the class.
- **Open/closed.** A new thing the player can touch implements a small interface (`ITappable`, `IDraggable`), and the router doesn't change. New content is data, such as a config row or an asset, not a new subclass.
- **Liskov substitution.**
  - Write the contract on the interface: call order, cancellation, threading. Implementations honour it.
  - Example contract: after `OnPressed` comes exactly one of `OnReleased` or `OnDragBegin`, and a drag always ends with `OnDragEnd(…, cancelled)`.
  - Classes are `sealed` unless they were designed to be extended.
- **Interface segregation.** The consumer owns the interface and keeps it small. A gesture router needs pan and zoom verbs, so its camera interface has those and nothing else from the camera class.
- **Dependency inversion.** Services are registered and resolved by interface. Rules depend on `IRandom`, `IClock` and `ISaveStore` through their constructors. Tests plug in fakes.
- **Don't repeat yourself.**
  - Inside a class: when two methods share a lookup, a check or an error path, move it into one private method that both call. Overloads call the one full version.
  - Across classes: when the same piece of logic or UI shows up in a second place (a popup's open and close, a counter that animates to a value), turn it into a shared component instead of copying it.

## Patterns, by the problem they solve

| Problem | Pattern |
|---|---|
| Many parts of the game need the same systems (wallet, save, audio) | **Service locator**: one registry, services by interface, views resolve lazily |
| Unity APIs (touch, physics, files) shouldn't leak into logic | **Adapter** behind a small interface |
| A gesture, a customer or an enemy goes through stages | **State machine** with explicit states and transitions, tested state by state |
| Rules mustn't know who is watching | **Observer** with plain C# events |
| Designers tune numbers without recompiling | **Settings ScriptableObjects**, turned into immutable runtime values at start-up |
| Many items share one definition | **Flyweight**: an instance stores an id and its state; the definition asset is shared |
| Objects spawn and die constantly | **Object pool**, sized at load and warmed up before play |
| Odds, AI and generators will be rebalanced | **Strategy** behind an interface, fed an `IRandom` |
| Actions need undo, replay or a queue | **Command** objects that can apply and revert |
| Scenes and content should be reviewable and reproducible | **Builder**: editor code generates them |

Left out on purpose until a project proves it needs them:

- **DI container.** The registry above and constructors below cover a mobile game.
- **Event bus.** It hides who listens and in what order.
- **Singletons and static managers.** Each one is a hidden dependency with its own start-up order. The registry replaces them all.
- **Deep inheritance for content.** Content is data.
- **ECS/DOTS.** Worth it for thousands of moving entities; for a board, a menu or a few dozen agents, plain objects read better.

## Touch input

- **Three stages:**
  1. An adapter turns touch, or mouse in the editor, into press, move and release events with pointer ids.
  2. A recogniser (a state machine) turns those events into tap, drag, pan and pinch.
  3. A router sends each gesture to its target or to the camera.
- **Pick the target once, on press,** with a single raycast masked to an "interactable" layer. Not on every frame.
- **Measure thresholds in millimetres** and convert them with the screen DPI, with a fallback for when `Screen.dpi` reports 0. Pixel density differs by 2–3× between phones.
- **Make conflicts explicit, and test them:**
  - a press on something draggable never pans;
  - a second finger turns a pan into a pinch;
  - extra fingers are ignored until they lift.
- **Ignore pointers that start on UI.**
- **Every gesture has an ending:** touch cancel, app pause and focus loss all end held objects with a cancelled callback.
- **Size touch targets at about 7 mm or more on the real device.** Keep interactive content out of the OS edge-swipe zones, or test those edges on the device.

## Game feel

- **Every action responds in the next frame.**
  - Layer the response: motion first, then particles, sound and haptics.
  - Keep a feedback matrix (actions × channels) in the spec, and add the row before the effect.
- **Springs for reactive motion.**
  - Set them by frequency (Hz) and damping ratio.
  - Integrate them so they stay stable on long frames: implicit or semi-implicit Euler, or a closed-form solution.
  - Springs take a new target smoothly in mid-motion; tweens restart.
- **Tweens for authored motion** with a fixed duration, such as UI transitions.
- **Camera and UI run on unscaled time,** so hit-stop and slow motion never freeze them.
- **Feedback components wake up when triggered** and switch themselves off once they settle.
- **Camera.** Pan with inertia, soft bounds that pull back, and zoom anchored under the fingers. On an orthographic camera, solve the screen ↔ ground mapping analytically instead of raycasting.
- **Juice is decoration.** A toggle that removes it all must leave the game working and the same.

## Performance on phones

Each project writes its budgets down for its reference device: frame rate, main-thread milliseconds, GC per frame, batches and SetPass calls, triangles, memory, download size. These habits keep them:

- **A still screen is free.**
  - Components that only animate disable themselves when settled.
  - Systems return early when nothing changed.
  - There are no empty `Update` methods.
- **Code that runs every frame or on every finger move allocates nothing.** That rules out:
  - LINQ;
  - capturing lambdas;
  - string building or formatting;
  - boxing (an enum in an interpolated string boxes);
  - `foreach` over interfaces that allocate an enumerator;
  - `new` on classes.
- **Allocate up front.** Pre-size collections, reuse buffers and pool spawned objects.
- **Small immutable values are structs:** a grid coordinate, a price, a range.
- **Draw calls follow renderers, not looks.**
  - A model built from primitives costs one draw call per part, twice if it casts a shadow.
  - Bake static parts into one mesh, with the colours in the vertex colours and one shared material.
  - Keep real shadows for what needs them. A small object can carry a baked contact shadow instead.
  - Measure with a full screen: the worst case, such as a full board, sets the budget, not the opening scene.
- **Every collection that grows has a way to shrink.** A queue, history or cache that only ever gets added to is a leak. Give it a cap, an eviction rule, or a moment when it's cleared.
- **Compute instead of querying** when the maths is simple.
- **Look things up once.**
  - Cache components and resolved services.
  - Keep `Shader.PropertyToID` and `Animator.StringToHash` results in `static readonly` fields.
  - Never call `GetComponent` in a loop.
- **Physics.**
  - Raycasts use layer masks, and the `NonAlloc` variants when they need several hits.
  - Only interactive objects have colliders.
- **Rendering.**
  - Use shared, SRP Batcher-compatible materials; never call `.material` at runtime, because it clones the material.
  - One light casts shadows. Bake what never moves.
  - Compress textures with ASTC. Atlas the UI.
  - Pick post-processing effects one by one, knowing what each costs.
- **Frame pacing.**
  - Set `Application.targetFrameRate` explicitly and use `vSyncCount = 0`.
  - On Android, turn on optimized frame pacing.
  - Test sessions of 10 minutes or more: the budgets must still hold once the phone heats up and throttles.
- **Development-only code stays out of release.** Use `[Conditional]` helpers, or a check on `Debug.isDebugBuild` in the bootstrap.
- **Measure on a real device.**
  - Keep an in-app overlay with fps and the worst frame.
  - Run the Profiler over USB on a development build, and save the captures.
  - Track the build size every milestone. Use managed stripping, and remove unused packages and engine modules.

## Saving

- **Each system saves its own state** into one versioned save object, and checks it on the way back in. A central saver that knows every system's fields breaks each time one of them changes.
- **The save holds plain data:** numbers, strings, flat arrays, times as UTC ticks. It never stores engine objects, and it never stores what can be computed from the rules.
- **Time-based rules work from timestamps,** not from counters ticked every frame. Offline progress then needs no special case: the next tick catches up.
- **Write to a temporary file, then replace the save.** A kill mid-write then leaves the old save, not half a file. On load, a leftover temporary file means the kill came between the two steps.
- **A save that can't be loaded never blocks the game.** Set it aside for a bug report, start a new game, and log the reason.
- **Old saves are recognised by their version number, never by a missing field.** `JsonUtility` fills in an empty object for every serializable field absent from the file, so "null means old save" never fires. Keep a test that loads a real old file, not one built in code.
- **Save after changes settle, and when the app goes to the background.** Mobile operating systems kill background apps without warning. Writing allocates, so don't write while the player is in the middle of an action.

## Async

- **Async is for I/O:** saving, loading, network. Gameplay stays synchronous and frame-driven.
- **`async void` only for event handlers** that Unity or .NET call. Everything else returns a `Task`, so the caller can await it and a failure reaches someone.
- **A task that is started and not awaited gets a fault observer,** a continuation that logs its exception. Otherwise a failure disappears without a trace.
- **State changes only after the awaited work succeeds,** or is rolled back in `catch`. State set before the `await` is a lie once the work fails.
- **Long-running work takes a `CancellationToken`.** Its owner cancels it on `Dispose`, and starting the work again cancels the previous run first, so two never overlap.
- **An async action the player can trigger twice runs one call at a time,** in order: opening a popup, changing screen, starting a run.
  - Use one semaphore per resource (the popup stack, the screen navigation), released in `finally`.
  - Blocking input is not enough: it stops new touches, not a second call that's already on its way.

## Unity conventions

- **Fields.** Serialized fields are `[SerializeField] private`, with the unit in the name or tooltip: `_durationSeconds`, `_thresholdMillimetres`, `_frequencyHz`.
- **No `OnValidate`.** It runs during asset import and on every inspector edit. Validation belongs in tests, explicit editor validators, or a button in the inspector.
- **Execution order.** Only the bootstrap sets `[DefaultExecutionOrder]`. Everything else relies on services being ready by the time views enable.
- **Statics hold constants and immutable tables.** The service registry is the one mutable static, and a load hook clears it. With "Enter Play Mode" options (no domain reload), any other static state would survive between play sessions.
- **Subscriptions.**
  - Unsubscribe in the callback that mirrors the one that subscribed: `OnEnable`/`OnDisable`, `Initialize`/`Dispose`.
  - A component that sleeps by disabling itself uses `Awake`/`OnDestroy` instead: with `OnDisable`, going to sleep would also stop it listening.
  - Never subscribe with a lambda you can't remove.
  - Never subscribe inside a teardown method.
- **Teardown is `Dispose`.** Plain C# objects that own resources, subscriptions or async work implement `IDisposable`, not a method of their own called `Shutdown` or `Cleanup`.
- **Locks.** Input locks and modal states are released in `finally`, or by a `using` scope, so an exception never leaves the game frozen.
- **Machine-readable text.**
  - Save data, ids, keys, and logs that scripts read use invariant culture and ordinal comparison.
  - Change case with `ToLowerInvariant`/`ToUpperInvariant`. With Turkish as the phone language, `"ID".ToLower()` gives `ıd`.
  - Persisted or tracked enums map to explicit ids, not `ToString()`.
  - Culture-aware formatting is for text the player sees.
- **No dead code.** Production code that only tests use is deleted; test helpers live in the test assembly.
- **Deleting assets.** Unity links assets by GUID, so a folder that looks unused can still be referenced by a scene, prefab or material.
  - Before deleting, search the project's text assets for the GUIDs in the folder's `.meta` files.
  - Move assets together with their `.meta`, so their GUID and every reference survive. Never copy and delete.
- **Style.**
  - PascalCase types and members; `_camelCase` private fields; `I` prefix for interfaces.
  - Classes `sealed` and fields `readonly` where possible.
  - One public type per file.
  - No magic numbers in logic: use a named constant or a tunable.
- **Comments** say why: the rule, the trade-off, the trap. The code already says what.
  - They describe the code as it is now. How it got there belongs in the commit message.
  - A summary that needs more than a few lines usually means the code should be simpler, unless it documents a public contract.

## Testing

- **What gets tests:**
  - every rule and every service;
  - every piece of Unity-side logic that can be pulled out into plain C# (state machines, routers, geometry, validators);
  - maths that needs a real `Camera` or `Transform` (create it in `SetUp`, destroy it in `TearDown`);
  - the layering itself (architecture tests).
- **Each feature is tested three ways:**
  - the normal path;
  - the edges: an empty board, the last free slot, a maximum value;
  - the failures: a corrupted save, a missing config, an action that isn't allowed.
- **What doesn't get tests:** how it feels. That goes in a device checklist that a person plays through.
- **Determinism.**
  - Use a seeded RNG with a known algorithm (PCG, xorshift), checked against its reference output.
  - Use a fake clock.
  - No sleeps and no wall-clock time.
- **Allocations are testable.** Unity Test Framework's `Is.Not.AllocatingGCMemory()` measures a delegate.
  - Run the code once before measuring, so JIT compilation and static initialisation don't count.
  - Keep one test that feeds the check code that allocates, to prove it can fail.
- **Fakes** are small hand-written classes in the test assembly that stand in for a dependency and record what was called. A test that needs a big mocking setup is pointing at a design problem.
- **Names state behaviour:** `DraggingAnItem_DoesNotPanTheCamera`.
- **Design for tests.** Keep the interesting part of a feature in plain C#, so a tricky behaviour becomes a short EditMode file rather than a play-mode scene.

## Editor tooling

- **Generate what can be generated** from editor code: scene layout, placeholder art, settings assets. Changes become reviewable diffs, and a broken scene is one command away from fixed.
- **Every tool has two entry points:** a menu item for people, and a batch method for scripts that exits non-zero on failure.
- **Logs that scripts read are culture-invariant.** On a Spanish or French machine, `1.5` prints as `1,5`.
  - `FormattableString.Invariant` needs one interpolated string: `$"a" + $"b"` is already a plain `string`.
- **Capture screenshots at the target device's resolution and DPI** to review framing and sizes without a phone.
- **Document every command** where the project keeps them (`CLAUDE.md`, README).

## Finishing a change

1. **Prove it** with the project's commands. When the Editor is open on the project, run them in that Editor (for example through the Unity CLI and the `com.unity.pipeline` package), and never ask the user to close it. Batch mode cannot open a project that is already open, so keep it for when no Editor has the project open.
   - Run the tests every time.
   - Rebuild generated content if a builder changed.
   - Capture screenshots if visuals changed.
   - Build if runtime code changed.
2. **Read your own diff with these questions:**
   - Would the rules still compile without Unity?
   - Does every service list the services it resolves? Does everything below the services get its dependencies through the constructor?
   - Does anything new run while the screen is still, or allocate while a finger moves?
   - Is any logic now written twice? Is anything new used only by tests? Is any file over 400 lines?
   - Is every lock, subscription and async call released or observed on every path?
   - Would a test fail if the new behaviour broke?
   - Did a convention get bent? If so, fix the code, or change the convention on purpose and say so.
3. **Write it up:**
   - what changed and why;
   - the evidence: tests passed, build size, screenshots, measurements;
   - what to try on the device.
4. **Commits:** a conventional prefix (`feat:`, `fix:`, `refactor:`, `test:`, `docs:`, `chore:`), an imperative subject, and a body that explains why.

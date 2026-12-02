# Sushi Panic — Vertical Slice Spec

> **Status:** v1.0, approved 2026-11-27 · Milestone M0
> Source brief: *SUSHI PANIC — Game Design & Development Brief*. This document turns it into numbers, rules and checks.

## 1. Purpose

Portfolio piece to present the author as a **Senior Game Developer**. Within a few minutes, a reviewer should clearly see four things:

| Pillar | What a reviewer should see |
|---|---|
| Architecture | Clean, modular, data-driven code. Gameplay rules live in a pure C# domain layer with no Unity dependency, covered by tests. |
| Gameplay programming | A complete merge → order → upgrade → decorate loop with solid edge cases (full board, locked levels, invalid drops, save/restore). |
| Mobile optimisation | Locked 60 fps, measured budgets, zero per-frame GC during gameplay, profiler evidence in the repo. |
| Game feel | Every player action has layered, tunable feedback (motion, particles, sound, haptics), plus a **juice toggle** to show before/after. |

Art is stylized and simple but cohesive. It supports the pillars; it is not one of them.

## 2. Scope

**In the slice**
- One diorama restaurant (one room), portrait, fixed 3/4 orthographic camera with pan and pinch zoom.
- One 6×6 merge board as a physical 3D object.
- Two stations: **Sushi** (unlocked from the start) and **Noodle** (unlocked with coins).
- Both chains defined with 15 levels in data; levels 1–8 have models and are reachable in the slice.
- Ingredient gates (some levels unlock with coins).
- Customer cats with orders, coins and four station upgrades.
- Edit mode with five shop items and placement validation.
- Save/load, offline recharge, short tutorial.

**Out (later)**
Steam and Tempura stations, extra rooms, waiter cats, wall/floor customisation, special customers, monetisation, cloud save, iOS.

## 3. Core loop

Tap a station → item lands on the board → drag and merge up the chain → serve the customer cat → earn coins → upgrade stations, unlock ingredients, buy furniture → better orders.

## 4. Merge board

- 6×6 grid on a 3D counter. Cell size is tuned in M2 so that a cell is **≥ 8 mm** on the Xiaomi 13T Pro at default zoom.
- Items keep their cell; the board model is the source of truth, views only mirror it.
- **A dragged item never leaves the board.** It follows the finger while the finger is over the board. If the finger leaves, the item stays at the edge where the finger crossed it, and follows again when the finger comes back. Releasing outside the board drops the item on the cell under it.

**Drop rules**

| Drop target | Result |
|---|---|
| Empty cell | Move |
| Same chain and level; next level available | Merge into the target cell |
| Same chain and level; next level is a gate not yet bought | Gate prompt (§6). If bought, the merge completes; otherwise both items return |
| Same chain and level, both at level 15 | Swap |
| Different item | Swap |
| Sell bin (3D object next to the board) | Sell for its sell value; 3 s **Undo** toast |
| Anywhere else | Return to origin |

**New dish:** the first time a level is created, a "New dish!" banner shows and gives a bonus of 5 × its sell value.

## 5. Stations (generators)

- A tap uses 1 charge and spawns 1 item into the **empty cell closest to the station's output** (ties go to the lowest cell index). The item flies there in an arc.
- **Board full:** the tap is rejected, no charge is used, and "board full" feedback plays.
- Charges recharge over time, including while the app is closed (UTC timestamps, clamped to capacity).
- Sushi is unlocked from the start; Noodle unlocks for **150 coins**.
- **Chef at work.** Each station has a chef cat who works while the station recharges and rests once it is full. A ring beside the charges fills once per charge.
- **Station panel.** Tapping the "+" sign on a station's roof opens it; tapping a locked station opens it too.
  - It unlocks the station, buys its four upgrades and the chain's next ingredient, and shows the chain's menu.
  - Discovered dishes show in colour, the rest as "?", and levels 9–15 as silhouettes (§6).

**Upgrades** (per station; levels 1–5 in the slice; level 1 is the base)

| Upgrade | Effect at L1 / L2 / L3 / L4 / L5 | Cost to reach L2 / L3 / L4 / L5 |
|---|---|---|
| Speed | 4.0 / 3.4 / 2.9 / 2.5 / 2.1 s per charge | 40 / 90 / 200 / 450 |
| Capacity | 15 / 20 / 25 / 30 / 40 max charges | 30 / 70 / 160 / 360 |
| Quantity | 0 / 10 / 20 / 30 / 40 % chance of a bonus item per tap | 60 / 140 / 320 / 700 |
| Quality | Spawn table Q1 / Q2 / Q3 / Q4 / Q5 | 100 / 250 / 600 / 1,400 |

**Spawn tables** (authored, % per item level)

| Quality | L1 | L2 | L3 | L4 | L5 |
|---|---|---|---|---|---|
| Q1 | 85 | 15 | 0 | 0 | 0 |
| Q2 | 70 | 25 | 5 | 0 | 0 |
| Q3 | 55 | 32 | 10 | 3 | 0 |
| Q4 | 42 | 35 | 15 | 6 | 2 |
| Q5 | 30 | 38 | 20 | 9 | 3 |

**Spawn rules**
- Each authored row must sum to 100 and have no negative values. This is checked in the editor and by tests.
- **Locked levels spawn at 0 %.** At runtime, every level at or above the first gate not yet bought is set to 0. Its probability folds into the highest allowed level below it, so the effective table always sums to 100.
  *Example:* Q3 without Nori → L1 55 %, L2 45 %.
- Randomness goes through an injected `IRandom`, so tests are deterministic.

## 6. Chains and ingredient gates

Each chain has **15 levels**. Levels **3, 6, 9 and 12 are gates**. To reach a gate level, the player buys an ingredient once, because the dishes from that level onward use it. The purchase is permanent for that chain.

| Gate level | 3 | 6 | 9 | 12 |
|---|---|---|---|---|
| Cost (coins) | 60 | 400 | 2,500 | 15,000 |

The gate prompt appears when the player drops two items whose merge would reach a gate that has not been bought. It can also be opened from the station panel. It shows the ingredient, the dish it unlocks and the price.

| L | Sushi Station | Sushi gate | Noodle Station | Noodle gate |
|---|---|---|---|---|
| 1 | Salmon Sashimi | | Fresh Noodles | |
| 2 | Sashimi Trio | | Zaru Soba | |
| 3 | Salmon Maki | **Nori** | Kake Udon | **Dashi** |
| 4 | Maki Set | | Kitsune Udon | |
| 5 | Futomaki | | Yakisoba | |
| 6 | Tuna Nigiri | **Tuna** | Shoyu Ramen | **Ramen Egg** |
| 7 | Nigiri Pair | | Miso Ramen | |
| 8 | Uramaki | | Tonkotsu Ramen | |
| 9 | Dragon Roll | **Unagi** | Chashu Ramen | **Chashu** |
| 10 | Rainbow Roll | | Tantanmen | |
| 11 | Temaki Trio | | Tsukemen | |
| 12 | Chirashi Bowl | **Ikura** | Seafood Ramen | **Shrimp** |
| 13 | Sushi Bento | | Ramen Set | |
| 14 | Sushi Boat | | Noodle Feast | |
| 15 | Grand Omakase Platter | | Golden Ramen Pot | |

Levels 9–15 exist in data and show as silhouettes in the station panel, but they have no models in the slice.

## 7. Customers and orders

- One group of customers per table, **one cat per dish**. The restaurant starts with **2 tables** of 2 seats each (one in front, one behind); the shop sells up to 2 more tables.
- An empty table gets new customers after about 4 s. They walk on the floor grid (§9) and sit down. The order belongs to the table: once the whole group is seated, a bubble above the table shows every dish of it.
- An order asks for 1 dish. After 5 completed orders, 25 % of orders ask for 2 dishes (×1.2 reward), so two cats come in.
- The requested level depends on the best level discovered in that chain:
  - best − 1: 40 %
  - best: 45 %
  - best + 1: 15 %

  The result is clamped to [2, highest level reachable without buying a new gate].
- **Serving happens at the table, not in a HUD.**
  - The table's bubble shows a tick on each dish once it is on the board, and wanted dishes get a badge on the board.
  - Once every dish is on the board, the bubble changes colour.
  - Tapping it then serves the table: each dish flies to its cat, and the cats eat, pay and leave.
  - Tapping it earlier shows the toast "Some dishes are missing!".
- **Cozy rules:** no failure, and ordinary customers wait forever. Tapping a cat does nothing.
- **VIP customers:** after 3 completed orders, a customer has a 15 % chance to be a VIP.
  - A VIP wears sunglasses, sits facing the player, orders one dish and pays **×3**.
  - A VIP only waits 45 s, shown as a bar in the table's bubble. If the time runs out it leaves, with no penalty.
- The first order is scripted for the tutorial: a Sashimi Trio (Sushi level 2), the first merge the player makes.

**Values**

| Level | 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 |
|---|---|---|---|---|---|---|---|---|
| Order reward `round(8 × 2.1^(L−1))` | 8 | 17 | 35 | 74 | 156 | 327 | 686 | 1,441 |
| Sell value `2^(L−1)` | 1 | 2 | 4 | 8 | 16 | 32 | 64 | 128 |

Selling is deliberately poor value: it exists to free cells, not to make money.

## 8. Economy and pacing targets

Coins are the only currency. Pacing targets for a first session, checked in playtests and tuned in data:

| Time | Beat |
|---|---|
| 0:00–0:45 | Tutorial: tap, merge, serve the first order |
| ~1:30 | First gate: buy Nori |
| ~3:00 | Unlock the Noodle Station |
| ~4:00 | First upgrade |
| ~6:00 | First decoration placed |
| ~12–15:00 | Level 6–7 reached, second gate |

**Tutorial.** Mochi, the chef, teaches five chapters in order: cook, merge, serve, upgrade, decorate.
- Each step says what to do in a dialogue box, and a paw points at what to touch. The rest of the screen dims and ignores touches until the step is done.
- The upgrade chapter starts once the player can pay for the Sushi Station's cheapest upgrade, and has them buy it. The decorate chapter does the same with the cheapest decoration, then has them place it.
- The station signs, the shop and the edit button stay hidden until their chapter reveals them.
- Finished chapters are saved; one interrupted by closing the app starts again. Saves from before the tutorial skip it.
- A step whose target can't be shown lets every touch through, so the player is never stuck.

*Stretch:* an editor "economy bot" that simulates sessions to check these targets automatically.

## 9. Restaurant, edit mode and shop

- The floor uses a placement grid with 0.5 m cells. The same grid drives placement validation **and** cat pathfinding (A*). There is one source of truth and no runtime NavMesh rebakes.
- **Fixed in the slice:** board, stations, entrance. **Movable:** tables and decorations.
- **Edit mode** (button):
  - Tap an object to select it and drag it to move it.
  - A button rotates it 90°; another stores it back in the inventory.
  - A ghost preview shows green or red.
- **Placement is rejected** if it overlaps another object, covers a reserved cell (board, station front, entrance), or **cuts the path** from the entrance to any table seat (checked with BFS). The rejection message says why.
  - Reserved: the kitchen side of the floor, the 2 × 2 cells inside the doorway, and the row in front of the stations. A table's seats count as reserved for every other piece.
  - A table with customers (ordering, eating or walking out) can't be moved or stored, and the last table can't be stored.
  - Customers keep coming while the player edits.
- **Buying** puts the piece on the free spot nearest the middle of the dining area on screen and selects it in edit mode, ready to be moved. When the floor is full it waits in the inventory, and the shop offers to place it later.
- Each table is a customer slot: with the shop's two extra tables, up to four groups eat at once.

**Shop (slice)**

| Item | Price | Effect |
|---|---|---|
| Extra Table (max 2) | 250 | +1 customer slot |
| Potted Bamboo | 40 | Decor |
| Paper Lantern | 60 | Decor, glows |
| Bench | 80 | Decor |
| Maneki-neko | 150 | Decor, waves at customers |

## 10. Camera and input

- Orthographic 3/4 view with no rotation. Pinch zoom has limits; one-finger pan has bounds and inertia.
- **Default framing:** board in the lower half of the screen (thumb zone), dining area above it, HUD and orders at the top.
- **Framing (decided on device in M2): 3/4 view, pitch 45°, yaw 25°, default orthographic size 5.75.**

  Three options were rendered at the 13T Pro resolution and tried on the phone:

  | Framing | Cell | Board width | Verdict |
  |---|---|---|---|
  | Iso 45° | 10.9 × 6.3 mm | 94 % | Diamond board, dining area off-screen |
  | **3/4 25°** | 10.7 × 7.6 mm | 92 % | **Chosen:** diorama feel and the biggest cells |
  | Front 0° | 8.4 × 6.5 mm | 73 % | Most readable, but flat |
- **Gesture routing:**

  | Touch starts on… | Result |
  |---|---|
  | An item | Drag the item |
  | A station | Tap |
  | Empty space | Pan |
  | Two fingers | Pinch zoom |
  | Furniture, in edit mode | Move it |

  Dragging an item never pans the camera.

## 11. Art direction

- **Primary reference:** the M8 mockup, a cosy restaurant at night drawn on this game's own layout (approved 2026-12-02, decision 12). It is kept outside the public repository.
- **Secondary reference:** 2D chibi cats, for proportions and charm only.

**Look**
- **Setting:** a miniature diorama on a base floating over a dark navy gradient, with cut-away walls and an open front.
- **Shapes:** chunky, rounded and bevelled, with slightly exaggerated proportions and no thin details.
- **Palette:** honey plank floor, cream walls in a vermilion timber frame, red and green counters, green cushions and noren, celadon and cream plates.
- **Night mood:** warm and bright inside, navy night outside; glowing cream paper lanterns with a red paw print and bloom; a lit lattice window; a warm grade and a navy vignette.
- **Cats:** chibi: a head wider than the body, pink inner ears, a white muzzle, blush and happy closed eyes. The chef wears a tall hat. Customers vary by coat (black, ginger, white, calico, grey). They are animated **procedurally** (hop walk, squash and stretch, idle breathing, eating, happy bounce), so no skeletal rig is needed.
- **Dishes:** eight models per chain, recognisable from their names; levels past the eighth reuse the eighth with their number.
- **UI:** warm wood and paper, rounded shapes, chunky numbers; icon buttons (a shop, a chair) and a paw-print coin. Each station shows a paper bubble with its dish and a charge bar.

**Asset source:** a procedural stylized kit generated by editor code, cats included (§17). Any piece can later be replaced by a hand-made or AI-generated model, as long as it fits the budgets below.

**Budgets** apply either way:

| Asset | Max triangles |
|---|---|
| Food item | 2k |
| Furniture | 4k |
| Cat | 8k |
| Environment | 40k |

Textures are ≤ 1024² with ASTC compression.

## 12. Game feel: feedback matrix

All values live in a `FeelConfig` ScriptableObject. Feedback reacts to domain events and is decoupled from the logic, so a debug **juice toggle** can switch it off for the before/after video.

- **Juice off:** sounds, vibrations and particles stop. Motion goes calm: things still travel where they must, but in straight lines, without lift, squash, overshoot, shake or hops.
- **Sounds** are synthesised by editor code, like the art; quick merges climb a semitone each, up to seven steps.

| Event | Motion | Particles / VFX | Audio | Haptics |
|---|---|---|---|---|
| Tap station | Station squashes; item arcs to its cell and lands with a squash | Puff at the station | Pop with varied pitch | Light |
| No charges / board full | Horizontal shake | Red flash on the station | "Nope" | Warning |
| Pick item | Lifts and scales up, shadow grows; matching items pulse | — | Soft tick | Selection |
| Drag | Follows the finger with smoothing, tilts toward movement | — | — | — |
| Hover over valid merge | Target wobbles, magnet preview | Highlight ring | — | Selection |
| Invalid drop | Elastic return | — | Soft thud | — |
| Merge | Items pull together; new item pops with overshoot | Flash and sparkle ring | Pitch rises on quick merge combos | Medium |
| New dish | Banner and item showcase | Confetti | Fanfare | Success |
| Gate locked | Lock icon pops, items shake "no" | — | Lock click | Warning |
| Gate bought | Ingredient card flips, merge completes | Burst | Fanfare | Success |
| Serve | Item arcs to the cat; cat does a happy hop | Hearts | Chime | Light |
| Pay | Coins burst where they were earned (table, sell bin, new-dish banner) and fly to the HUD one by one; the counter counts each in with a punch | Coin trail | Coin ticks | Light ticks |
| Upgrade | Station glows and bounces; stat number bumps | Level-up rings | Power-up | Medium |
| Not enough coins | Button shakes, counter flashes red | — | Buzz | Warning |
| Place furniture | Drops in with a squash | Dust puff | Thump | Light |

## 13. Technical direction

**Stack**
- **Engine:** Unity **6000.0.63f1** (the Android module is already installed), with the URP mobile renderer.
- **Build:** Android ARM64, IL2CPP, Vulkan, portrait locked.
- **Input and UI:** Input System (enhanced touch), uGUI + TextMeshPro.
- **No third-party runtime dependencies.** An in-house **Feel** module (springs, tweens, shake, pools) with zero allocations replaces DOTween. It keeps GC at zero and puts the game-feel code on show.
- **Haptics:** a thin Android wrapper using `VibrationEffect` with amplitude, instead of `Handheld.Vibrate`.
- **Version control:** Git with Git LFS for binary assets, hosted on GitHub. Code, UI and docs are in English.

**Assemblies**

| Assembly | Contents | Depends on |
|---|---|---|
| `SushiPanic.Domain` | Service registry, board, merge rules, spawn tables, stations, gates, wallet, orders, upgrades, floor grid and pathfinding. Pure C# (`noEngineReferences: true`). | — |
| `SushiPanic.Feel` | Springs, tweens, shake, pools. Reusable; knows nothing about the game. | UnityEngine |
| `SushiPanic.Game` | ScriptableObject definitions, bootstrap, views, input, UI, feedback, save, audio, haptics. | Domain, Feel |
| `SushiPanic.Editor` | Procedural mesh kit, data validation, debug tools. | Game |
| `SushiPanic.Tests` | EditMode tests. | Domain, Game |
| `TutorialKit` | Embedded package (`Packages/com.criscarceller.tutorial-kit`): chapters of steps, a runner and a uGUI overlay. Knows nothing about the game, so other games can use it. | uGUI, TextMeshPro |

**Principles**
- The domain is deterministic: `IRandom` and `IClock` are injected, and tests use fakes.
- The domain raises events and presentation listens. Logic never calls feedback directly.
- Game systems are services. `GameBootstrap` registers each one by interface in `ServiceLocator` and initialises them in dependency order.
  - Services resolve the services they declare.
  - Views reach services through `LazyService<T>`.
  - Controllers and rules get their dependencies through their constructors.
  - There is no DI framework.
- All tunables live in ScriptableObjects. All data is validated in the editor and by tests.
- **Save:** versioned JSON DTOs. Autosave on pause/quit and, debounced, after changes.
- Items, particles, coin flyers and popups are pooled, for 0 B of GC per frame during gameplay.

## 14. Mobile budgets (Xiaomi 13T Pro)

| Metric | Budget |
|---|---|
| Frame rate | Locked 60 fps over a 10-min session (never below 55 from thermal throttling) |
| CPU main thread | ≤ 8 ms |
| Batches / SetPass calls | ≤ 100 / ≤ 25 |
| Triangles on screen | ≤ 150k |
| GC alloc during gameplay | 0 B per frame |
| Shadows | 1 directional light, 1 cascade; no other shadow casters |
| Additional lights | ≤ 4 small point lights without shadows; otherwise lanterns are emissive + bloom |
| Post-processing | Bloom, colour grading, vignette; MSAA 4×; no SSAO or DoF |
| Memory / APK size | < 400 MB / < 150 MB |

Measurements use the Unity Profiler on device (development build). Captures go into `docs/perf/`. The 13T Pro is a high-end phone, so the budgets are set to also hold on mid-range devices.

## 15. Definition of Done (slice)

1. A first-time player, without help and in under 5 minutes:
   - taps a station,
   - merges,
   - serves an order,
   - unlocks Nori,
   - buys an upgrade,
   - and places a decoration.
2. A 15-minute session reaches level 6–7 and unlocks the Noodle Station.
3. `SushiPanic.Domain` has no Unity references. Every rule in §4–§9 has EditMode tests, and all are green.
4. Data tests pass:
   - every chain has 15 levels,
   - gates are defined,
   - every spawn table sums to 100,
   - locked levels are at 0 after folding.
5. Closing and reopening the app restores everything, checked by an automated round-trip test and a manual test:
   - board,
   - coins,
   - upgrades,
   - gates,
   - stations,
   - furniture,
   - charges.
6. Every budget in §14 is met on the 13T Pro, with captures in the repo.
7. Every row of the feedback matrix is implemented, and the juice toggle works.
8. The repo has:
   - a README with GIFs, a 60–90 s video, an architecture diagram and a "what to look at" guide for reviewers;
   - an APK attached to a GitHub release.

## 16. Milestones

**Workflow for each milestone**
1. The work goes on its own branch and PR.
2. Claude implements it with tests and checks it in the open Unity Editor through the Unity CLI (batchmode only when the Editor is closed): compile, tests, screenshots.
3. You play the APK on the 13T Pro with the milestone checklist.
4. Merge.

| # | Milestone | Done when |
|---|---|---|
| M0 | This spec | Approved |
| M1 | Project setup: URP mobile, Android, assemblies, tests, git/LFS, GitHub, README skeleton | An empty-scene APK runs on the 13T Pro; tests run in batchmode |
| M2 | Greybox diorama, camera A/B, gesture routing | Framing chosen; tap, drag, pan and pinch never conflict on device |
| M3 | Domain core: service registry, board, merge rules, spawn tables, stations, gates, wallet | All rules tested and green |
| M4 | Merge loop in 3D, Feel module v1, pooling | Full loop on device; 0 B GC while dragging and merging |
| M5 | Cats (procedural animation, A*), orders, serving, HUD, coins | 3 orders served in a row; order-generation tests green |
| M6 | Upgrades, Noodle unlock, new-dish banner, save with offline recharge | Kill-and-restore works; save tests green |
| M7 | Edit mode, shop, placement validation | Paths and reserved cells can't be blocked; layout persists |
| M8 | Art pass: kit, 16 dishes, cat, lighting, post-processing, VFX | Side-by-side with the reference approved |
| M9 | Full feedback matrix, juice toggle, audio, haptics, tutorial | 1–2 fresh players meet DoD #1 |
| M10 | Perf pass, release APK, README, video | All of §15 green |

Art can start in parallel from M2.

## 17. Decisions

Approved on 2026-11-27:

1. **Asset source:** a procedural stylized kit generated by editor code for environment, furniture, stations, food **and cats**. It gives a consistent look, low poly counts, one shared material and no licensing issues. The cat may later be replaced by a hand-made model.
2. The second station is **Noodle**, unlocked for 150 coins.
3. Gates at levels 3, 6, 9 and 12, with the costs in §6.
4. Night diorama look (§11).
5. No failure. Ordinary customers have no timer and orders are never skipped; only VIPs leave when their time runs out (decided 2026-12-01, see 9).
6. In-house Feel module instead of DOTween.
7. Cats move on the floor grid with A*, not NavMesh.
8. Unity 6000.0.63f1.

Decided on 2026-12-01, after playing M5 on device:

9. Orders live in a bubble above their table, not on HUD cards: the order belongs to the table, not to each cat. Tapping a ready bubble serves the table. Tapping a cat no longer skips its order.
10. One cat per dish: a two-dish order brings two customers to the table.
11. VIP customers with sunglasses and a timer pay ×3; letting one leave costs nothing.

Decided on 2026-12-02, during M8:

12. The M8 mockup replaces the night yatai as the primary art reference. There are no floating embers, since the mockup has none.
13. Dishes and cats are single low-poly meshes with their colours in the vertex colours, drawn with one shared shader; static decoration is baked into a few meshes the same way. Board dishes carry a baked contact shadow instead of casting real ones, which halves their draw calls.

Decided on 2026-12-02, after playing M9 on device:

14. The tutorial is a separate package with its own step types (dialogue, pointer, wait, reveal, delay, action), so other games can use it and new steps can be added.
15. While a step waits for an action, only its target takes touches, and features the tutorial hasn't reached yet stay hidden.
16. Earned coins fly to the HUD counter, which counts them in as they land.

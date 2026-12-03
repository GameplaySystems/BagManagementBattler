# Progress — shared handoff for Claude and Codex

**Every session starts here and ends here.** This file says *where we are*; `docs/Design.md` says *what and how*. Git is the ground truth for code: if this file and `git status` / `git log` disagree, trust git and fix this file.

## Rules for every agent

**Start of session**
1. Read this file top to bottom, then the `docs/Design.md` sections the current task names.
2. Run `git status` and `git log --oneline -5`. Uncommitted changes may be a previous agent's unfinished work — read the handoff notes before touching them. Never reset or discard them.
3. Set `Owner` below to yourself and `Status` to `in progress` before editing code.

**During the task**
- Stay inside the current task's scope. Anything else you notice goes under *Found, not fixed*.
- After each meaningful step, update *Handoff notes* (one line is enough). Usage can run out at any moment; the next agent must be able to continue from here.

**End of session (finished or not)**
1. Update *Current task* status and *Handoff notes*: what is done, what is not, exact test results (counts, which suite), files touched, anything half-done.
2. Never write "tests pass" unless they were run in this session; write "not run" instead.
3. When a task is fully done and the user has confirmed the scene check: move it to *Done log* with the commit hash, update status columns in `docs/Design.md` §3.4 in the same commit, and promote the next task from *Queue*.
4. Do not commit unless the user asked. If uncommitted, say so in the handoff notes.

---

## Now

- **Milestone:** M2 Loop (planned Nov 29 – Dec 4; started early on Nov 24)
- **Current task:** M2-7 — full rough run (Queue #1)
- **Status:** not started
- **Owner:** Claude
- **Last updated:** 2026-12-03 by Claude

## Handoff notes

- 2026-12-03 Claude: M2-6 closed after the user's scene check (moved to Done log), committed, **not pushed**. M2-7 promoted, not started. Last results: EditMode 99/99, PlayMode 54 passed + 1 ignored (background coverage).
- 2026-12-03 Claude: `be011a0` "Normalize line endings" pushed (`.gitattributes` only; the index was already all LF, so the renormalize changed nothing). M2-6 implemented, **uncommitted** (waiting for the user's scene check). Results after the user closed the Editor: EditMode 99/99; PlayMode 54 passed + 1 ignored (background coverage). Price formula decided by the user: per cell, (4 + 2 × expansions bought) × cells. New: `Economy/BagExpansionShop.cs`, `Presentation/BagExpansionView.cs`, `Tests/EditMode/BagExpansionShopTests.cs` (+ hand-written metas). Changed: `BagGrid` (runtime unlocked cells, `CanUnlock`/`TryUnlock`, internal `ResetUnlockedCells`), `BagManager` (`CanUnlockCells`/`TryUnlockCells`, `Clear` re-locks), `ShopDefinition` + `PlaceholderShop.asset` (`expansionCellPrice` 4, `expansionCellPriceStep` 2, `Validate`), `GameFlowController` (`Expansions`: open on Preparation, close at battle start, reset prices on new run), `BagBoardView.ShowExpansionPreview` (gold tint), `GameSceneBootstrap` (expansion row 72 px between shop row and Battle row; canvas +88 px), `GameScene` (preparation camera y −5.722, size 3.896; grid share ≈66%), `GameFlowSceneTests` (expansion buy/preview/retry/new run), `GameSceneLayoutTests` (expansion row placement + framed). Next: user scene check (expansion offer tinted on the bag, buy it, bag grows; retry offers a new piece; new run shrinks the bag; new row framed), then commit, push and close.
- 2026-12-03 Claude: M2-5 closed after the user's scene check (moved to Done log), committed and pushed. M2-6 promoted, not started. Last results: EditMode 91/91, PlayMode 52 passed + 1 ignored (background coverage).
- 2026-12-03 Claude: `e53c693` pushed. M2-5 implemented, **uncommitted** (user asked to wait for the scene check). New: `Economy/ShopDefinition.cs`, `Economy/Shop.cs`, `Presentation/ShopView.cs` (+ hand-written metas), `Configs/PlaceholderShop.asset` (band from wave 1: soldier/crowbar/rifle; band from wave 4 adds `CrowbarLevel2`; rerolls 1–5), `Tests/EditMode/ShopTests.cs`. Changed: `GameFlowController` (owns `Shop`: `Open` on Preparation enter, `Close` at battle start after the lock, `ResetRerollCost` on win and new run), `GameSceneBootstrap` (serialized `shopDefinition`, `ShopView`, container view refreshes on `Shop.Changed`, preparation canvas 900×576), `GameFlowView` (Battle button + gold moved down to −180 px under the shop row), `GameScene` (`shopDefinition` reference; preparation camera pose y −5.199, size 3.38 so the taller canvas fits; grid share 76%), `GameFlowSceneTests` (shop row test; reroll reset on win, kept on retry), `GameSceneLayoutTests` (shop row placement + framed).
  - User follow-up (same session): shop offers must look exactly like container/bag items. New `Bag/ItemVisuals.cs` is the one item look (footprint size, footprint background, art parts; UI builder). `ItemContainerView` (slots + drag ghost), `ShopView` (56 px cells, footprint proportions, price below, dimmed when not buyable) and `BagBoardView` (background + parts; part sorting now 22 + index) all use it; the separate shop icon path is gone. `BagBoardView`/`ItemContainerView.Initialize` take `ItemVisuals` instead of three sprites. New tests: `ItemVisualsTests` (EditMode, real assets), `GameFlowSceneTests.ShopOffers_LookLikeTheirContainerItems_InFootprintProportions`. Results: EditMode 89/89; PlayMode full 52 passed + 1 ignored (background coverage, unchanged). Superseded by the redesign below.
  - User follow-up 2 (shop row redesign): no slot backgrounds; offers drawn at the bag's cell size (145 canvas px), all scaled by one factor only when three would not fit the 900 px row (`ShopView.CellPixelsFor`); a price tag as wide as the footprint above each (red price when unaffordable, item dimmed when not buyable); clicking the item or its tag buys. `ShopView` now builds the Reroll button right of the Battle button. Row height = tag + 2 bag cells, so the user chose to zoom out: bootstrap computes the canvas rows (now 900×758), `preparationCanvasPosition` y −6.12, preparation camera y −5.546 size 3.72, grid share ~69%; Design §1.3a rule 1 relaxed to 65–80% (user's decision), rule 4 updated. `GameFlowView.Initialize`/`ShopView.Initialize` take the button row top. Tests: new `ShopViewLayoutTests` (EditMode); `GameFlowSceneTests` clicks the item and the price tag through the event hierarchy and checks offers against the bag's world cell size; `GameSceneLayoutTests` checks all three offers framed and reroll beside Battle. Results: EditMode 91/91; PlayMode full 52 passed + 1 ignored (background coverage). Next: user scene check (buy, reroll, run out of money, offers look like bag items), then commit, push and close.
- 2026-12-03 Claude: M2-4 closed after the user's scene check (moved to Done log). M2-5 promoted, not started. Notes for M2-5: buy price is `BagItemDefinition.BuyPrice` and the sell percent is on `RunDefinition` (Design §3.4), so `ShopDefinition` holds neither; `Wallet` is `GameFlowController.Wallet`, and `Spend` has no game caller yet. Last results: EditMode 79/79, PlayMode 49 passed + 1 ignored (background coverage).

## Found, not fixed

- Background (rule 6, Design §1.3a): both camera views reach below the battlefield image (bottom y −5.12), so empty camera background shows under the bag. The user is providing taller battlefield art; then remove the `[Ignore]` on `GameSceneLayoutTests.BothViews_AreCoveredByBackground`.
- Balance: the starting bag **lost** `PlaceholderWave` unassisted in M2-2 PlayMode (time scale 1 and 4; base fell after ~31 s) with the rifle at 6 s; the user has since retuned it to 2 s, not re-checked by a test. The full-wave win test is therefore scripted (the test kills each enemy). Wave 1 should be winnable with the starting bag; tune in M2-7 or with the first wave assets.
- `CrowbarLevel2` is still 3.4 s / range 0.7, but L1 is now 2 s / 0.15. L2 is slower and longer-ranged than L1, which breaks the 1.9 level rule (×0.85 → 1.7 s). Re-derive it when L2 matters (M3 content).
- Separation can nudge a stopped unit just out of range (seen in the scene test: gap 0.152 vs range 0.15), so it steps back in on the next fixed step. Addressed by 3A.4 hysteresis (margin 0.05); recheck it in the 3A.4 scene check.
- The soldier art exists twice: the separate `Assets/Game/Art/Soldier_Sprites/PNG/` files and `soldier_atlas_512.png`. The configs only use `PNG/`; decide whether to delete the atlas or switch to it (e.g. before the M3 content pass).
- `CombatUnit` (~800 lines) should later split into `UnitTargeting`, `UnitMovement` and `UnitVisuals`, with `CombatUnit` coordinating. Do this after M2, when combat behavior is stable.

## Queue

Every M2 task ends in something the user can play or see. UI in M2 is plain but built as the real view scripts (`Design.md` §3.4), so M4 restyles instead of replacing. Rules: `Design.md` §1.2, §1.3, §1.3a, §1.4, §1.10, §1.11, §3.5.

1. **M2-7 — full rough run**
   - **Scope:** 10 rough wave assets with existing enemies; bosses on waves 5 and 10 as 2× scaled default enemies; `BattleStats` (units produced per weapon, enemies defeated, base damage taken, gold earned) as plain text on the result; a run-won screen after wave 10.
   - **Tests:** stats counters; run won after wave 10; best wave updates.
   - **Check:** **an ugly but complete 10-wave run, start to finish, in the WebGL build.** That closes M2.

## Later (not scheduled; cut first if a milestone slips)

- **3A.5 — attack slots and retarget.** Scope unchanged (6–8 melee slots per target, claim the nearest free slot, retarget when full, ranged units never take slots, release-once). The user saw no queueing in real fights on 2026-11-24, so it is not scheduled; revisit only if queueing shows up in real waves.
- **Death poof:** pooled smoke particle on the Effects layer, triggered from the Death state through `UnitFeedback` (M1-2 has a placeholder squash + fade).
- **`CombatUnit` split** (see Found, not fixed): after M2.

## Done log

| Task | Summary | Commit |
|---|---|---|
| 1A–1C | grid, drag/rollback, merge/replace | (in history) |
| 2A–2D | adjacency production, pooled spawning, fills, hand-anchored weapons | (in history) |
| 3A | shared `CombatUnit`, `UnitCatalog`, targeting and chase | `15c7028`, `2886553` |
| 3A.1 | field-scale `Visual` root, enemy mirroring, edge-to-edge X range, spawn lanes + separation, tuned rifle/crowbar configs, bag head sorting | commit "Task 3A.1: combat visual and movement fixes" |
| 3A.2 | 2D edge-to-edge range (`EdgeGapTo`), diagonal chase, battlefield Y band on both spawners (−1.2…1.6 in `GameScene`), enemy spawn moved to y 1.112 | `237cb29` |
| 3A.3 | collider-distance range, 2D throttled same-team separation, band Gizmos, sorting layers + `SortingGroup` + custom sort axis | `95e86fc` |
| 3A.4 | crowd stability: engagement hysteresis, velocity smoothing, separation dead zone, opponent non-overlap (push + per-step guard), waiting behind resting teammates | commit "Task 3A.4: crowd stability" |
| M1-1 | `SoldierSpawner` → `UnitSpawner` (GUID kept), one instance per team with a team check in `Spawn(CombatUnitLoadout)`, test enemy spawned through the enemy `UnitSpawner`, `BagProductionController.unitSpawner` (`FormerlySerializedAs`) | commit "M1-1: UnitSpawner per team" |
| M1-2 | `Health`, unit state machine (forwarder states, see M1-2b), direct melee/ranged damage, death + 0.5 s pooled release with squash/fade, knockback/area hit, `SpriteFlash` material + MPB hit flash, `TestEnemySpawner` count/interval/band spread | commit "M1-2: health, states, direct attacks, death, hit flash" |
| M1-2b | real State pattern: Walk/Waiting/Attack/Death own behavior and transitions; one config-driven Attack state; Idle removed | commit "M1-2b: real unit state pattern" |
| M1-3 | release-once + `RecycleAll`; shared unit/base targeting and base health bar; bounded nearest-target reacquisition with sticky attack targets; portrait 540×960 WebGL build verified in browser | `349d09f`, `84199db`, commit "M1-3: fix target reacquisition and close M1" |
| M1 | Combat milestone complete through M1-3; automated suites, fresh WebGL build and browser acceptance passed | commit "M1-3: fix target reacquisition and close M1" |
| M2-1 | `WaveDefinition`/`WaveSpawnEntry` with `Validate()`, `WaveRunner` (schedule, outcome once via `BattleEnded`, loss first), `PlaceholderWave` with a quiet gap, `TestEnemySpawner` removed | commit "M2-1: waves and outcome" |
| M2-2 | `GameFlowController` phase states, `BattleOutcome` (wave cleared + base depleted, once, loss wins ties), `RunDefinition`/`PlaceholderRun`, `RunState`, bag lock/clear, `GameSceneBootstrap` as the single root, placeholder `GameFlowView`, full-wave win/loss PlayMode tests | commit "M2-2: game flow and battle outcome" |
| M2-3 | `CameraDirector` (prep/battle poses, production and wave start after arrival), world-space preparation canvas (Battle button + container), 5×7 bag with centred 3×3 start and dark locked cells, layout as Inspector values checked by `GameSceneLayoutTests`, weapon hand scale ×1.8 | `c9ed29c` |
| M2-4 | `Wallet` (never negative), `BagItemDefinition` buy price, gold numbers on `RunDefinition` (starting gold, wave reward + boss bonus, loss consolation, sell percent), container sold at battle start, placeholder gold text in the HUD line and beside the Battle button | commit "M2-4: gold" |
| M2-5 | `ShopDefinition` (wave bands, weights, reroll costs), `Shop` (buy to the container end, rising reroll cost reset on win/new run), `ShopView` (offers at bag cell size with price tags, reroll beside Battle), shared `ItemVisuals` for bag/container/ghost/shop, preparation view zoomed out (grid share 65–80%) | commit "M2-5: shop" |
| M2-6 | `BagGrid` atomic unlock (re-locked on a new run), `BagExpansionShop` (one random 1×1\/1×2\/2×1\/1×3\/3×1 piece per preparation touching the unlocked area, per-cell price 4 + 2 per expansion bought), gold cell preview, `BagExpansionView` row between the shop row and Battle, preparation camera zoomed out (grid share ≈66%) | commit "M2-6: bag expansion" |

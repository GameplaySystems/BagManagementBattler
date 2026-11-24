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
- **Current task:** M2-3 — camera (Queue #1)
- **Status:** not started
- **Owner:** unassigned
- **Last updated:** 2026-11-24 by Claude

## Handoff notes

- 2026-11-24 Claude (M2-2): **Design decision (user):** `WaveRunner` only raises `WaveCleared` and no longer knows base health; new plain C# `Flow/BattleOutcome` (+ `BattleResult` enum, replaces the old `Combat.BattleOutcome` enum) combines wave cleared and `PlayerBase.Depleted`, resolves once in `GameFlowController.LateUpdate`, loss wins a same-frame tie (Design §3.4/§3.5 updated). Added `Flow/`: `RunDefinition` (+ `Configs/PlaceholderRun.asset`: PlaceholderWave ×3, lives 3, the old hard-coded starting bag/container), `RunState`, `GameFlowController` (nested phase states Preparation/Battle/Result/RunEnd), `GameSceneBootstrap` (= `BagInteractionBootstrap` moved with its .meta, GUID kept; now the only composition root; initializes production and wave runner, builds the flow before the views). `Presentation/GameFlowView`: placeholder screen-space panel with one Battle/Continue/New run button. `BagManager.Lock/Unlock/Clear`, `Health.Restore`, `WaveRunner.Stop`, `BagDragController.RefreshViews` (public; bootstrap calls it on every phase change so a cancelled drag's ghost hides and a new run redraws). Removed: `WaveRunner` serialized fields + `beginOnStart`, production `autoBeginForDebug`. `GameScene`: bootstrap fields rewired by hand in YAML (runDefinition, friendly/enemy spawner, wave runner, player base); stale WaveRunner/production fields removed. Base HP is restored after a loss as well (retry needs it). Starting gold deferred to M2-4 (no `Wallet` to read it). Tests: new `BattleOutcomeTests` (5), `RunStateTests` (6), `RunDefinitionTests` (3, incl. real `PlaceholderRun` on `DefaultBagGrid`), `BagManagerTests` +3 lock/clear, `HealthTests` +1, `WaveRunnerTests` reworked (clear/stop); PlayMode `GameFlowSceneTests` (5: start state, lock + drag restore + duplicate start + ghost hidden, scripted full-wave win, natural full-wave loss with an emptied bag, three losses → RunEnd → new run). Results this session: EditMode 72/72, PlayMode 41/41. User asked to commit after the scene check; committed as "M2-2: game flow and battle outcome" together with the user's `BasicRifle` production retune (6 s → 2 s, not re-run against the unassisted win).
- 2026-11-24 Claude (M2-1): added `WaveDefinition` + `WaveSpawnEntry` (`Scripts/Combat/WaveDefinition.cs`), `WaveRunner` (`Scripts/Combat/WaveRunner.cs`, also defines `BattleOutcome`), `Configs/PlaceholderWave.asset` (2 × 4 rifle grunts at 1.5 s, second entry at 14 s = quiet gap). `GameScene`: object "Test Enemy Spawner" renamed "Enemy Wave"; its `TestEnemySpawner` component swapped for `WaveRunner` (enemy `UnitSpawner`, tent `PlayerBase`, placeholder wave, `beginOnStart` on; remove `beginOnStart` in M2-2). `TestEnemySpawner` deleted; `SpreadY` moved to `WaveRunner`. Design decision: `WaveRunner` resolves the outcome once (`BattleEnded`), `GameFlowController` will react to it (Design.md §3.4 updated). Win waits for the last dying enemy to be released (0.5 s death delay) since it counts active spawner units. New `WaveRunnerTests` (9, EditMode). Results this session: EditMode 55/55, PlayMode 36/36. User scene check passed; committed as "M2-1: waves and outcome" (code + both doc changes).
- 2026-11-24 Claude: M1 closed (see Done log). M2 broken into M2-1 … M2-7 with the user. Decisions: buying is click-to-buy into the container; preparation UI (shop row, reroll, expansion, Battle button, container) lives in a **world-space** Canvas under the bag so the battle camera move hides it naturally; the battle HUD is screen-space (`Design.md` §1.3a). 3A.5 moved to Later (the user saw no queueing in real fights). Last full results: EditMode 46/46, PlayMode 36/36.

## Found, not fixed

- Balance: the starting bag **lost** `PlaceholderWave` unassisted in M2-2 PlayMode (time scale 1 and 4; base fell after ~31 s) with the rifle at 6 s; the user has since retuned it to 2 s, not re-checked by a test. The full-wave win test is therefore scripted (the test kills each enemy). Wave 1 should be winnable with the starting bag; tune in M2-7 or with the first wave assets.
- `CrowbarLevel2` is still 3.4 s / range 0.7, but L1 is now 2 s / 0.15. L2 is slower and longer-ranged than L1, which breaks the 1.9 level rule (×0.85 → 1.7 s). Re-derive it when L2 matters (M3 content).
- Separation can nudge a stopped unit just out of range (seen in the scene test: gap 0.152 vs range 0.15), so it steps back in on the next fixed step. Addressed by 3A.4 hysteresis (margin 0.05); recheck it in the 3A.4 scene check.
- The soldier art exists twice: the separate `Assets/Game/Art/Soldier_Sprites/PNG/` files and `soldier_atlas_512.png`. The configs only use `PNG/`; decide whether to delete the atlas or switch to it (e.g. before the M3 content pass).
- `CombatUnit` (~800 lines) should later split into `UnitTargeting`, `UnitMovement` and `UnitVisuals`, with `CombatUnit` coordinating. Do this after M2, when combat behavior is stable.

## Queue

Every M2 task ends in something the user can play or see. UI in M2 is plain but built as the real view scripts (`Design.md` §3.4), so M4 restyles instead of replacing. Rules: `Design.md` §1.2, §1.3, §1.3a, §1.4, §1.10, §1.11, §3.5.

1. **M2-3 — camera**
   - **Scope:** `CameraDirector`, DOTween position + orthographic size, per `Design.md` §1.3a. Preparation view: lower and closer, framing bag, preparation UI and container. Battle view: the camera moves up until its bottom edge sits slightly below the bag. Preparation UI and container go in a **world-space** Canvas under the bag (move the container there if it is screen-space; mouse/touch dragging between container and bag must keep working). Battle HUD is screen-space. Production and the wave start only after the camera move completes. Both views must fit the 540×960 portrait canvas.
   - **Tests:** phase change triggers the right view; battle start waits for the move; bag input is blocked during the move.
   - **Check:** smooth moves both ways in the Editor and the WebGL build; container dragging still works.
2. **M2-4 — gold**
   - **Scope:** `Wallet` (balance, `CanAfford`, `Spend`, `Grant`, `Changed`); starting gold; wave reward and loss consolation (§1.9 targets); loose container items sold at battle start for their sell value. Needs a buy price on item definitions (sell = ratio of it). Placeholder gold text in the preparation UI and the battle HUD.
   - **Tests:** spend never goes negative; rewards and consolation; container sell-off amount, and the container ends empty.
   - **Check:** the gold number changes correctly through a run.
3. **M2-5 — shop**
   - **Scope:** `ShopDefinition` (offer pools per wave band with weights, reroll cost list, offers per row) and `Shop` (current offers, `Buy` → item to the end of the container, `Reroll` at a rising cost that resets each wave; never touches the container otherwise). Click-to-buy. `ShopView` row with price and an unaffordable state. New offers every preparation.
   - **Tests:** buy deducts and appends to the container; can't buy unaffordable; reroll cost sequence and per-wave reset; offers only from the current wave band's pool.
   - **Check:** buy, reroll, run out of money.
4. **M2-6 — bag expansion**
   - **Scope:** `BagGrid` unlock (atomic, validated); one expansion piece offered per preparation (1×1, 1×2, 2×1, 1×3, 3×1), only placements that touch unlocked cells and fit the max grid; preview of the cells it unlocks; rising price; `BagExpansionShop` goes through `BagManager`.
   - **Tests:** only valid adjacent pieces are offered; unlock is atomic; price sequence; no offer when the grid is full.
   - **Check:** the bag grows during a run.
5. **M2-7 — full rough run**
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

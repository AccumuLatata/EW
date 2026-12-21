# Implementation plan

PR-01 through PR-14 in this file are complete. Count quality is [quality-plan.md](quality-plan.md). Chart drawing is [drawing-plan.md](drawing-plan.md). Learner use is [learner-plan.md](learner-plan.md). The next contract is [readability-plan.md](readability-plan.md). Do not reopen a finished section here to do that work.

This file is the contract for the Quantower Elliott Wave plugin. Implement the pull requests in order. A pull request may do only what its section allows. If a section is wrong, edit this file in that pull request before changing code, and say why in the pull request body.

The rule-by-rule catalog, weights, search limits, degree glyphs, and invalidation table are in [rules.md](rules.md). That catalog is the list of rules. The orthodox Elliott Wave rulebook is the professional standard: hard rules and position rules invalidate a count, and guidelines score it. The optional Strict profile promotes S-1, S-2, S-3, and S-5, and S-4 drops a truncation the orthodox rules allow. Each switch ships off. NEoWave is a different, copyrighted method and is not part of this plugin.

PR-01 is already open: [Elliott Wave impulse engine](https://github.com/AccumuLatata/EW/pull/1). It is the monowave foundation and the first step of this plan. Do not reopen its design inside a later pull request. The amendments below change later pull requests. They do not add work to PR-01.

## What finished means

A day trader adds **Elliott Wave** to a chart, including a one-minute chart, and gets:

- A primary count and one structurally different alternate, including a count that is still in progress. Switching them does not rescan.
- Every orthodox pattern family: impulse, leading diagonal, ending diagonal, zigzag, double and triple zigzag, regular, expanded, and running flat, contracting, barrier, expanding, and running triangle, double three, and triple three.
- Subdivision down to the depth cap, with the degree names and glyphs in `docs/rules.md`, and an anchor on the top-level pattern.
- Fibs, channels, the written reasoning, the invalidation price, and target zones, each able to be shown or hidden.
- Swings confirmed on a closed bar that keep their bar time and price when the chart grows. The developing extreme is a hollow marker. Its label text has no question mark.
- At most one drawn invalidation price, rounded outward to the tick. A directional cap is named in the reasoning and is not that line.
- Optional regular-session window, optional higher-timeframe bias that reorders and never deletes the opposite count, and pins keyed by bar time.
- A reasoning panel that shows the same count as the chart, because both read the same result for the same bars.
- An invalidation alert evaluated on each tick against the cached price, and a wave-complete alert when a pivot is confirmed. Each fires once per event key.

The engine stays a .NET 10 library with no Quantower reference. Quantower 1.146.1 or later hosts the indicator and the panel.

## Invariants

These hold for every pull request after PR-01.

1. `ElliottWave.Core` does not reference Quantower or `System.Drawing`.
2. A hard rule or a position rule sets validity. A guideline only changes the score, unless its Strict switch is on.
3. Position rules live in one table, `Rules/PatternPositions.cs`. They are not copied into scanners.
4. The chart and the panel paint a scene. They do not decide whether a count is valid.
5. The same bars and the same settings return the same primary and the same alternate.
6. A confirmed swing does not move. Only the developing extreme can. ATR and the zigzag are not reseeded on a sliding window.
7. A pull request flips a rule's status in `docs/rules.md` only for the IDs its section names, and only when that ID's test passes.
8. Search limits and guideline weights change only by editing `docs/rules.md` first, in the same pull request.
9. The LuxAlgo Pine script is not ported. The code stays original.
10. From PR-03 on, families are ranked by the normalized score in `docs/rules.md`. Penalties are applied after normalization.

## Decisions locked by the review

- Partial hypotheses are added in PR-08, after every completed family exists. PR-03 through PR-07 count completed patterns only.
- ATR and zigzag state run on the full series passed to the analyzer. The window filters hypotheses. The PR-08 test appends bars past `WindowBars`.
- PR-02 may rename types in the PR-01 tests. Assertions on validity, prices, and which pivots win stay. PR-02 also adds the impulse fixtures PR-01 does not isolate, and it flips those catalog rows.
- TRI-7 and TRI-8 belong to PR-07. DAY-2 belongs to PR-08. DAY-9 belongs to PR-09.
- DEG-4 allows B and X beyond the parent origin where the parent pattern allows it.
- DIA-3 overlap is the wave-4 pivot inside wave 1's pivot span. IMP-4 stays wick-based. The contracting-diagonal proof is a new fixture, pivots 100, 130, 115, 135, 122, 132.
- A flat requires B at or beyond 90% of A. Regular, expanded, and running bands do not overlap. C does not decide the regular class.
- The drawn invalidation is the one adverse price in the invalidation table. `LimitPrice` is the directional cap.
- Higher-timeframe bias uses `ImpliedTrend`: an impulse implies its own direction, a zigzag or flat implies the opposite direction, and a triangle or combination is neutral. The opposite count remains the alternate.
- The Intraday preset anchors Minute and shows Subminuette, Minuette, and Minute. Depth 3 produces those three. Minor is not required for the preset to be useful.
- Pins are stored as UTC bar times.
- `AnalysisRequest` is introduced in PR-02. `AnalysisCache` is introduced in PR-08.

## How to open each pull request

- Branch from the previous pull request's head until that pull request merges, then retarget to `main`. The branch name follows `cursor/<pr-id>-<short-name>-db6d`.
- The pull request title is the heading below, without the number of this plan's section.
- The body starts with the PR id, for example `PR-02`, then copies this section's goal, in-scope list, and out-of-scope list.
- The body ends with the done-when checks, marked pass or fail.
- No extra pattern, setting, or drawing is added because it seems small.

## PR-01 — Monowave impulse foundation

Status: open, [pull request #1](https://github.com/AccumuLatata/EW/pull/1).

Already delivered:

- ATR zigzag, with the last extreme marked developing. The analyzer currently slices the last `WindowBars` and reseeds ATR there. PR-08 removes that reseed. PR-01 does not.
- Impulse hard checks on six pivots: IMP-1, IMP-2, IMP-3, IMP-4, IMP-5, IMP-12, and IMP-14. The existing tests do not isolate a wave-3 tie, a wave 3 that fails to exceed wave 1, a broken pivot alternation, or a wave-2 wick. PR-02 adds those fixtures.
- Grouping of up to five swing steps so an extended wave 3 can be one leg. The swing cap in code is 48.
- Guideline evidence for GDE-5, GDE-6, GDE-7, GDE-9, and GDE-10, plus the depth-alternation term that GDE-2 names. Wave 5 is scored only against wave 1. Wave 4 is scored against the 0–2 line. PR-07 changes those two measurements.
- Primary and alternate selection among completed impulses, on the raw score.
- A scene of labels, impulse lines, invalidation, and optional fibs, channels, and reasoning. Labels use Intermediate glyphs because there is no degree yet.
- A Quantower indicator that ignores a tick and paints the scene. Switching the count slot, or a display toggle, still rebuilds. DAY-9 and DAY-10 are fixed in PR-09.
- `ImpulseCount` is a flat six-pivot record. There is no pattern tree and no second family.
- None of the catalog test names exist yet, so every PR-01 row in `docs/rules.md` stays Partial until the pull request named on that row adds the test.

Leave this pull request inside that boundary. PR-02 replaces the flat record. Later pull requests do not add families on top of `ImpulseCount`.

## PR-02 — Pattern tree

Depends on PR-01 merged.

Goal: give every later pattern one model, without changing which impulses PR-01 accepts.

In scope:

- Rename `AnalyzerSettings` to `AnalysisRequest`, keeping ATR length, ATR multiple, window bars, and max swing step. Clamp max swing step to 1..11 inside the analyzer.
- Replace `ImpulseCount` with `Pattern`: family, direction, degree placeholder, pivots, child patterns, phase (`Complete` until PR-08), status (`Developing` or `Confirmed`), raw score, normalized score (equal to the raw score until PR-03), rules, fibs, channels, invalidation.
- `CountSet` holds primary and alternate as `Pattern`.
- Move the impulse checks behind `Rules/Impulse.cs`. Behavior of IMP-1, IMP-2, IMP-3, IMP-4, IMP-5, IMP-12, and IMP-14 stays the same, including wick checks. IMP-2 and IMP-3 use `PriceMath.Epsilon` for ties.
- `SceneBuilder` reads `Pattern` and still draws one impulse the way PR-01 draws it.
- The indicator still offers Count, Show fibs, Show channels, Show reasoning, ATR length, ATR multiple, Window bars, and Max swing step.
- PR-01 tests may change type names and the rule-method name. Assertions on validity, prices, truncation, and which pivots win stay.
- Add catalog tests for IMP-1, IMP-2, IMP-3, IMP-4, IMP-5, IMP-12, and IMP-14. IMP-2 uses a tie within epsilon. IMP-5 uses a wave 3 that does not exceed wave 1. IMP-14 uses a pivot pair that does not alternate. IMP-1 uses a wick through the origin that the pivot itself does not touch. Flip those seven rows from Partial to Implemented.
- New tests assert a tree with one impulse node and empty children.

Out of scope: any family other than impulse, subdivision, diagonals, degree names, new settings, the panel, pins, alerts, partial phases.

Files: `src/ElliottWave.Core/Patterns/`, `src/ElliottWave.Core/Rules/Impulse.cs`, `src/ElliottWave.Core/Search/ImpulseScanner.cs`, `src/ElliottWave.Core/Chart/SceneBuilder.cs`, `src/ElliottWave.Core/ElliottWaveAnalyzer.cs`, `src/ElliottWave.Core/Counts/CountSelection.cs`, the indicator, and `tests/ElliottWave.Core.Tests/EngineTests.cs`. Delete `ImpulseCount` in this pull request rather than keeping a second type.

Done when:

- `dotnet test` passes. The renamed PR-01 assertions still expect the same valid and invalid impulses.
- A valid impulse is a `Pattern` whose family is Impulse and whose children are empty.
- The seven impulse rows read Implemented. No other status cell changes.

Drift lock: do not add a zigzag while the type is open.

## PR-03 — Zigzags and flats

Depends on PR-02 merged.

Goal: count completed corrective families, and rank them against impulses on the normalized score.

In scope:

- Zigzag shape on three legs: ZIG-4 and ZIG-5. A touch of A's origin is still a zigzag. A trade beyond it is not.
- Double zigzag ZIG-6 and triple zigzag ZIG-7, with ZIG-8. Y ends beyond W. Each later actionary wave of a triple zigzag ends beyond the previous one.
- Flat classifier FLT-2, FLT-3, FLT-4, FLT-5, using the disjoint bands in `docs/rules.md`.
- GDE-11, GDE-17, and GDE-18, at the weights in the catalog.
- Normalized score, as `docs/rules.md` defines it. A completed impulse's denominator is the PR-01 evidence it already evaluates: 30 + 25 + 20 + 15 + 10 + 15 + 15. A zigzag's denominator is ZIG-5 + GDE-17 + GDE-11. A flat's denominator is GDE-18 + GDE-11. A double or triple zigzag's earned points and denominator are the sums of its component zigzags.
- Monowave legs are enough. Child patterns stay empty. The 5-3-5 and 3-3-5 requirements are PR-06.
- Completed patterns only. A phase that has not printed its last pivot is ignored.
- The scanner can return a corrective as the primary when it ends on the latest swing and its normalized score beats the impulse. Order is latest end, then normalized score, then earlier origin, then the family order in COUNT-1.
- Scene labels stay on the Intermediate glyphs: `(A) (B) (C)`, `(W) (X) (Y)`, and the flat kind in the reasoning text.

Out of scope: triangles, combinations, diagonals, subdivision, partial phases, new chart settings.

Tests named in `docs/rules.md` for ZIG-4, ZIG-5, ZIG-6, ZIG-7, ZIG-8, FLT-2, FLT-3, FLT-4, FLT-5, GDE-11, GDE-17, and GDE-18. Plus one test that a PR-01 impulse is unchanged when no corrective ends on a later swing, and one test that a textbook zigzag ending on the same swing as a weakly scored impulse becomes primary.

Done when those tests pass and the matching rows read Implemented. ZIG-1, ZIG-2, ZIG-3, FLT-1, and FLT-6 stay Planned.

Drift lock: do not enforce 5-3-5 yet. A pull request that rejects a zigzag because its A-leg is not subdivided is PR-06 work.

## PR-04 — Triangles and combinations

Depends on PR-03 merged.

Goal: add the sideways patterns and the one position table every later pull request must use.

In scope:

- TRI-2, TRI-3, TRI-4, TRI-5, TRI-6 on five monowave legs. Boundaries run through A–C and B–D. Running is a flag on top of the boundary class.
- COM-1, COM-2, COM-4, COM-5, using the sideways measurement in the catalog.
- `Rules/PatternPositions.cs` is the only place that says where a triangle, and later a diagonal, may sit. The table lists: triangle in wave 4, wave B, the last actionary component of a combination, or the final X; never in wave 2; at most one triangle in a combination; ending diagonal only in 5 or C; leading diagonal only in 1 or A.
- PR-04 enforces the table when the triangle is the whole count or a component of a combination, and the unit tests supply a parent slot for the wave-4, wave-B, wave-2, and final-X cases. The live nested search enforces IMP-11 in PR-06 by calling this table.
- A directional pair of zigzags is the double zigzag from PR-03, not a double three.
- Scene draws the two triangle boundaries when channels are on.
- Completed patterns only.

Out of scope: diagonal patterns, subdivision of the five legs, thrust targets, E as a triangle (TRI-1).

Tests: the IDs above, as named in `docs/rules.md`.

Done when those rows read Implemented and a PR-03 zigzag fixture still produces a zigzag.

Drift lock: do not special-case "no triangle in wave 2" inside the impulse scanner. Call the position table.

## PR-05 — Diagonals

Depends on PR-04 merged.

Goal: pivot overlap becomes legal only as a diagonal, in the positions the table allows.

In scope:

- DIA-1, DIA-2, DIA-3, DIA-4, DIA-5, DIA-8, DIA-9.
- DIA-3 overlap is the wave-4 pivot inside the price span of the wave-1 pivots. A wick overlap without that pivot overlap stays an invalid impulse and is not a diagonal.
- An overlapping five that meets the diagonal rules is a diagonal. The same five with no pivot overlap remains an impulse when the impulse rules hold. A five that overlaps on the pivot and is not a diagonal is rejected.
- When the diagonal is the whole count, record contracting or expanding and leave ending versus leading as `Unassigned`. The tests for DIA-1 and DIA-2 pass a parent slot. PR-06 assigns the top-level label as DEG and the diagonal rows describe.
- The contracting proof fixture is pivots 100, 130, 115, 135, 122, 132. Wave lengths are 30, 20, and 10. Wave 4 ends at 122, inside 100–130. The 2–4 slope is steeper than the 1–3 slope.
- Scene labels use Intermediate motive glyphs, and the reasoning says contracting or expanding diagonal.
- Completed patterns only.

Out of scope: requiring zigzag legs, the live nested search, throw-over scoring, assigning Ending or Leading without a parent slot.

Tests: the DIA ids in scope. IMP-4 still rejects wick overlap when the family is Impulse.

Done when the new contracting fixture is invalid as an impulse and valid as a contracting diagonal, and the PR-01 wick-overlap fixture is invalid as an impulse and is not returned as a diagonal.

Drift lock: do not loosen IMP-4.

## PR-06 — Nested degrees

Depends on PR-05 merged.

Goal: a wave is valid only when its required internal pattern exists, down to the depth cap.

In scope:

- Recursive search. A span parses to a pattern whose children parse to the families the parent leg allows.
- IMP-6, IMP-7, IMP-8, IMP-9, IMP-10, IMP-11.
- ZIG-1, ZIG-2, ZIG-3, FLT-1, FLT-6, TRI-1, DIA-6, DIA-7, COM-3.
- DEG-1, DEG-2, DEG-4, DEG-5. Glyphs are assigned from the table in `docs/rules.md`. The anchor is the top-level degree.
- A top-level diagonal with zigzag legs is Ending. One with a 5-3-5-3-5 internal form is Leading. One whose legs are monowaves at the bottom degree is Ending.
- At the bottom degree, a leg may be a monowave. Above that, the structure rules apply. Depth default 3, max 4. Depth counts the top pattern.
- Max swing step still groups zigzag pivots inside one monowave leg.
- Beam width 8 per span. Swing cap rises from 48 to 64. `Search_keeps_the_last_64_swings` covers the new cap. If a PR-01 fixture changes winner, name it in the pull request body.
- DAY-11 runs here and must pass. The row stays Planned until this pull request's test passes, then it reads Implemented. PR-14 runs the same test again and does not flip the row a second time.
- The user anchor is a setting, `Anchor degree`, default Minute.
- Position table is consulted for every child role.
- Completed patterns only. The bottom degree does not invent a partial phase.

Out of scope: painting controls for which degrees are visible (PR-09), guideline retuning, the panel, partial phases.

Tests: every ID in this section's in-scope list, plus a fixture where wave 3 of an impulse is itself an impulse, a fixture where a triangle in wave 2 is rejected by the live search, a fixture where an expanded-flat B beyond the parent origin survives DEG-4, and DAY-11.

Done when a PR-01 monowave impulse still counts at depth 1, the same bars at depth 2 require the children, and DAY-11 passes.

Drift lock: do not raise the depth cap. Do not invent an extra degree name.

## PR-07 — Guideline catalog

Depends on PR-06 merged.

Goal: every remaining guideline is stored on the pattern and can be drawn.

In scope:

- `Guidelines/Weights.cs` with every weight in `docs/rules.md`, including the penalties. The numbers do not change.
- IMP-13, DIA-10, TRI-7, TRI-8, COM-6, COM-7.
- GDE-1, GDE-3, GDE-4, GDE-8, GDE-12, GDE-13, GDE-14, GDE-15, GDE-16, GDE-19, GDE-20, GDE-21, GDE-22, GDE-23.
- GDE-2, GDE-5, GDE-6, GDE-7, GDE-9, and GDE-10 move from Partial to Implemented. GDE-5 gains the 38.2% ideal on the same weight. GDE-8 gains the net-travel ideal on the same weight. GDE-9 stops scoring wave 4 against the 0–2 line and uses the 1–3 line with a parallel through wave 2. GDE-10 adds the steep-wave-3 alternate parallel. Any PR-01 fixture whose primary changes is named in the pull request body.
- `AnalysisRequest` gains `TickSize`. The indicator passes the symbol tick. GDE-12 and TRI-8 use it.
- Volume scoring runs only when bars carry volume greater than zero.
- The momentum proxy is the close-to-close slope inside the core.
- Scene can draw every evidence item. Toggles still behave as in PR-01 until PR-09 splits rescan from paint.
- Completed patterns only.

Out of scope: Strict switches, alerts, higher timeframe, pins, partial phases.

Tests: the IDs above. One test proves a deep wave 4 remains valid and scores lower. `Right_look_penalty_has_a_cap` proves both the penalty and the cap.

Done when no guideline row that this pull request owns is still Planned or Partial, and no hard rule changed its pass or fail on the existing fixtures.

Drift lock: do not make a guideline into a hard rule.

## PR-08 — Live hypothesis

Depends on PR-07 merged.

Goal: the count a trader acts on has a stable past, a phase in progress, one invalidation, and a target zone.

In scope:

- DAY-1, DAY-2, DAY-3, DAY-4, DAY-5, COUNT-1, COUNT-2, COUNT-3.
- `AnalysisCache` holds the last `CountSet`, the confirmed pivots by bar time, the drawn invalidation, and the last price. `Analyze` runs when a bar closes or an analysis setting changes. A tick writes the last price and does not call `Analyze`.
- ATR and the zigzag run on the full series. The window filters hypotheses. The DAY-1 test appends bars until the series is longer than `WindowBars` and asserts the first confirmed pivot's bar time and price.
- The indicator confirms a pivot on the bar that closed. The new bar is only the developing extreme. A tick never confirms a pivot.
- Phases for each family, as the catalog's count-selection section describes. The last pivot of an incomplete phase is `Developing`.
- Invalidation and `LimitPrice` follow the table in `docs/rules.md`.
- Targets are the fib-cluster zones from PR-07, plus the thrust zone from TRI-8, that lie in the direction of the next expected leg. If none exist, the scene shows no target.
- The developing pivot is a hollow marker. The label text is the degree glyph with no question mark. The reasoning says the last pivot is unconfirmed.
- Alert flags are data on the result. The indicator fires the Quantower alert from those flags, once per event key. The installed API has no alert method on Indicator. The indicator calls `Core.Instance.Alert(string text, string symbolName = "", string connectionName = "", Action onConfirm = null)`.
- COUNT-1 replaces the PR-01 sort. The golden test states the new order, including a phase whose last pivot is the latest swing.

Out of scope: session hours, degree visibility, the panel, pins, higher timeframe.

Tests: the IDs in scope, plus the sliding-window case in DAY-1.

Done when those rows read Implemented, the hollow marker is present for a developing pivot, and a confirmed pivot survives an append past the window.

Drift lock: do not repaint a confirmed pivot to make the count nicer.

## PR-09 — Chart for a trading session

Depends on PR-08 merged.

Goal: a one-minute chart stays readable, and display choices do not change the count.

In scope:

- DEG-3, DAY-6, DAY-9, DAY-10.
- Presets: Intraday (anchor Minute, visible Subminuette, Minuette, Minute), Swing (anchor Minor, visible Minuette, Minute, Minor), All (every degree the search produced), Custom.
- Choosing a preset sets anchor, depth, and visible degrees. Changing `Anchor degree` or `Depth` after that sets the preset to Custom.
- Settings that rescan: ATR length, ATR multiple, window, max swing step, anchor degree, depth, preset, window mode, session start, session end, session time zone, profile, and the Strict switches once they exist.
- Settings that read the cache and do not call `Analyze`: count slot, show fibs, show channels, show reasoning, show invalidation, show targets, visible degrees.
- DAY-6: window mode Chart, Last N bars, or Regular session. Chart uses the loaded bars, capped at 5,000, and the reasoning says when the cap is hit. Regular session defaults are 09:30 to 16:00, America/New_York. The core receives the filtered bars.
- Colors by degree, from a fixed palette in the indicator. Glyphs come from the catalog table.
- Price labels use the symbol's price format.
- Drawings are clipped to the chart window.

Out of scope: the panel, pins, higher-timeframe requests, Strict switches.

Tests: DEG-3, DAY-6, DAY-9, and DAY-10. The scene test hides a degree, removes its labels, and keeps the pattern. DAY-9 and DAY-10 fail if `Analyze` is called again.

Done when toggling fibs does not call `ElliottWaveAnalyzer.Analyze` again.

Drift lock: do not add a trading signal, arrow, or entry marker.

## PR-10 — Reasoning panel

Depends on PR-09 merged.

Goal: the checklist a professional uses sits beside the chart and matches the chart exactly.

In scope:

- A Quantower plugin project `ElliottWave.Quantower.Panel`, referencing `TradingPlatform.PresentationLayer.Plugins` from `QuantowerBin`, `Private` false.
- The panel and the indicator share one result for one bar series. The preferred mechanism is a process-wide slot keyed by symbol and period, written by the indicator after each close. The panel reads that slot and does not analyze a second history request. If the API forbids the slot, the panel asks the chart for the same bars the indicator used and both call `Analyze`. Verify which mechanism the API allows before coding, and write the chosen mechanism into this section in the same pull request.
- Chosen mechanism: `SharedCounts` in `ElliottWave.Core`, a process-wide slot keyed by symbol and period. The indicator writes the cached `CountSet` and the count slot. The panel reads that slot and does not request history. The Quantower host does not have to expose a sharing API: both plugins reference this core assembly in one terminal process. This machine has no Quantower binary. The panel types were taken from the public GDI panel example (`Plugin`, `Window.CreateRenderingControl`, `Renderer`, `BufferedGraphic`, and `NativeMouseEventArgs`) and were not compiled here. The panel project references `TradingPlatform.PresentationLayer.Plugins` and `TradingPlatform.BusinessLayer`, each with `Private` false, matching the public GDI panel example. Quantower 1.147.14 does not ship `TradingPlatform.PresentationLayer.Renderers.dll`; `Renderer` and `BufferedGraphic` come from the Plugins assembly. `Plugin.Settings` is `IList<SettingItem>`. The panel source is excluded unless `QuantowerBin` contains `TradingPlatform.PresentationLayer.Plugins.dll`.
- The panel lists, for the selected count: family, phase, degree, normalized score, each hard rule with pass or fail, each guideline with the measured ratio and the ideal, the invalidation rule and price, `LimitPrice` when it exists, and the target zones.
- Selecting a row tells the indicator, through `EvidenceSelection` on the shared result, which fib or channel to emphasize.
- The test feeds the same bars to both paths and asserts the same invalidation price, the same score, and the same rule ids.

Out of scope: editing pivots, higher timeframe, alerts beyond PR-08.

Done when that same-bars test passes and the pull request body names the Quantower sharing mechanism that was verified.

Drift lock: do not reimplement a rule in the panel. Format the rule detail the core already stored.

## PR-11 — Pins and forced pivots

Depends on PR-10 merged.

Goal: the trader can anchor the count to a swing they accept, which is normal on an intraday chart.

In scope:

- DAY-8.
- `AnalysisRequest` carries an optional pinned origin bar time, UTC, and a set of forced pivot bar times, UTC.
- The search discards hypotheses that do not use the pinned origin. A forced pivot is inserted at that bar even when the reversal is short of the threshold, and marked `Forced`. Its kind is the extreme that restores alternation with the previous pivot: a previous high forces the bar's low, and a previous low forces the bar's high. If the next pivot then breaks alternation, that force is rejected and the reasoning says so.
- The indicator stores the times in its settings so a reload keeps them.
- Gestures, verified against the public chart mouse example before they were coded. `CurrentChart.MouseDown` gives `ChartMouseNativeEventArgs` with `Button`, `Location`, and `Handled`. The example uses the left button and `CoordinatesConverter.GetPrice` for Y. This pull request uses the same converter's `GetTime` for X and then the nearest bar time. The example does not show a modifier or a right-click contract, and a bare left click is the chart's own gesture, so the indicator does not take it unless Pointer is armed. Pointer Off ignores the mouse. Pin origin and Force pivot each take the next left click, store that bar's UTC time, and return to Off. Unpin clears the stored origin. Clear forced pivots clears the stored times. The times stay in settings, so a reload keeps them.
- The reasoning says when the origin is pinned.

Out of scope: dragging a wave to an arbitrary price, deleting a hard rule, a freehand count that ignores the catalog.

Tests: DAY-8, plus a test that a forced pivot creates a swing the ATR threshold would not have created, and a test that a pin which makes every hypothesis fail returns an empty count with the reason "Pinned origin admits no valid count."

Done when an unpinned run of the PR-01 fixtures is unchanged.

Drift lock: a pin is an input to the search, not a label painted on an illegal count.

## PR-12 — Higher-timeframe bias

Depends on PR-11 merged.

Goal: a one-minute count can be preferred in the direction implied by a higher-timeframe count, without hiding the other count.

In scope:

- DAY-7.
- The indicator requests the higher timeframe through the Quantower historical-data API and drops the forming higher-timeframe bar. The multiple is a setting, default 15, meaning a 15-times-higher aggregation of the chart period. The core never requests data. The public history example is `Symbol.GetHistory(Period, fromTime)`. This pull request multiplies the chart's `HistoryAggregationTime` period by the setting, calls that method, and passes every bar except the last into the analyzer. This machine has no Quantower binary, so that call was not compiled here.
- The higher-timeframe bars are analyzed with the same analyzer, depth 2. `ImpliedTrend` is the impulse's own direction, the opposite of a zigzag or flat's direction, and neutral for a triangle, a combination, or a missing count.
- Bias setting: Off, With higher timeframe, Against higher timeframe. Off is the default.
- With the bias on, the primary is the best hypothesis whose `ImpliedTrend` matches the preferred direction and whose last pivot is the latest swing, using the COUNT-1 fallback when needed. The best hypothesis in the other non-neutral direction becomes the alternate when it exists. A neutral hypothesis becomes primary only when no directional hypothesis exists. Turning bias off restores COUNT-1.
- The reasoning names the bias, the higher-timeframe family, and the implied trend.

Out of scope: a third count, automatic order entry, more than one higher timeframe.

Tests: DAY-7, a test that bias On swaps which result is primary when both directions exist, and a test that a downward zigzag inside an upward implied trend keeps `ImpliedTrend` up.

Done when bias Off matches the PR-08 golden selection test.

Drift lock: do not delete the opposite count from the result. It remains available as the alternate.

## PR-13 — Strict profile and catalog audit

Depends on PR-12 merged.

Goal: lock the catalog. After this pull request, a rule is either Implemented or the pull request is not done.

In scope:

- S-1, S-2, S-3, S-4, S-5, each a separate switch, default off. Profile Orthodox forces the switches off. Profile Strict honors the switches the user turned on. Strict with every switch off matches Orthodox.
- COUNT-4 and COUNT-5.
- A fixture that Orthodox accepts and that each Strict switch rejects, one test per switch.
- `Catalog_ids_have_a_unique_test_name` parses `docs/rules.md`, including the Strict table's columns. It fails if two rows share a test name, a test name is empty, or a status cell is not Implemented.
- No weight and no search limit changes.

Out of scope: new patterns, new guidelines, NEoWave, UI beyond the five switches and the profile selector.

Done when `Catalog_ids_have_a_unique_test_name` passes and every status cell is Implemented.

Drift lock: a new rule idea does not land here. It requires an edit to `docs/rules.md` in a later pull request of its own, before any code.

## PR-14 — Release hardening

Depends on PR-13 merged.

Goal: the plugin is fit to run on a live intraday chart.

In scope:

- Re-run DAY-11. It already passed in PR-06. A failure here is a regression.
- Indicator and panel projects build with `-p:QuantowerBin` pointing at a real terminal, and the pull request body records that path's Quantower version.
- Manual script, executed on a chart and written up in the pull request body with the symbol, period, and what appeared:
  1. Add the indicator to a one-minute chart. A primary count shows within one bar close.
  2. Switch to Alternate. Either a different count shows, or the chart says there is no diverse alternate.
  3. Turn on fibs and channels. The lines match a row in the panel.
  4. Turn them off. The count's pivots do not change.
  5. Price trades through the invalidation. The alert fires once, without waiting for the next close if the tick path is live.
  6. Pin the origin on a swing. The count uses that swing after a reload.
  7. Enable Intraday preset. Only Subminuette, Minuette, and Minute labels remain.
  8. Enable Strict S-4. A truncated fifth disappears and returns when S-4 is turned off.
- Clip, tick-size formatting, and an empty-chart path that draws nothing and does not throw.
- README updated to the finished settings list and the build command.

Out of scope: new rules, broker orders, a backtester, optimization of weights against price history.

Done when DAY-11 passes and the manual script is in the pull request body with each step marked done.

Drift lock: a failure in the manual script is fixed inside the owning pull request's rules, or the bug is fixed without adding a pattern. It is not papered over with a new guideline.

## Settings the finished indicator exposes

Names are fixed so later pull requests do not rename them.

| Setting | PR | Default |
| --- | --- | --- |
| Count | PR-01 | Primary |
| Show fibs | PR-01 | Off |
| Show channels | PR-01 | Off |
| Show reasoning | PR-01 | Off |
| ATR length | PR-01 | 14 |
| ATR multiple | PR-01 | 1.5 |
| Window bars | PR-01 | 400 |
| Max swing step | PR-01 | 5 |
| Anchor degree | PR-06 | Minute |
| Depth | PR-06 | 3 |
| Show invalidation | PR-08 | On |
| Show targets | PR-08 | Off |
| Alert on invalidation | PR-08 | Off |
| Alert on wave complete | PR-08 | Off |
| Preset | PR-09 | Intraday |
| Window mode | PR-09 | Last N bars |
| Session start | PR-09 | 09:30 |
| Session end | PR-09 | 16:00 |
| Session time zone | PR-09 | America/New_York |
| Visible degrees | PR-09 | Subminuette, Minuette, Minute |
| Profile | PR-13 | Orthodox |
| Strict S-1 through S-5 | PR-13 | Off |
| Higher-timeframe multiple | PR-12 | 15 |
| Bias | PR-12 | Off |

Window mode is one of Chart, Last N bars, or Regular session. Chart is capped at 5,000 bars. Preset is one of Intraday, Swing, All, or Custom.

## Order

PR-01, then PR-02, PR-03, PR-04, PR-05, PR-06, PR-07, PR-08, PR-09, PR-10, PR-11, PR-12, PR-13, PR-14. Do not start a pull request before its dependency is merged. Do not combine two of these pull requests to save a review.

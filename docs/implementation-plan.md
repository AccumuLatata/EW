# Implementation plan

This file is the contract for the Quantower Elliott Wave plugin. Implement the pull requests in order. A pull request may do only what its section allows. If a section is wrong, edit this file in that pull request before changing code, and say why in the pull request body.

The rule-by-rule catalog, weights, and search limits are in [rules.md](rules.md). That catalog is the list of "all the rules." The orthodox Elliott Wave rulebook is the professional standard: hard rules and position rules invalidate a count, and guidelines score it. The optional Strict profile promotes five named guidelines to filters, each switch off by default. NEoWave is a different, copyrighted method and is not part of this plugin.

PR-01 is already open: [Elliott Wave impulse engine](https://github.com/AccumuLatata/EW/pull/1). It is the monowave foundation. Do not reopen its design inside a later pull request.

## What finished means

A day trader adds **Elliott Wave** to a chart, including a one-minute chart, and gets:

- A primary count and one structurally different alternate, switched without a rescan.
- Every orthodox pattern family: impulse, leading diagonal, ending diagonal, zigzag, double and triple zigzag, regular, expanded, and running flat, contracting, barrier, expanding, and running triangle, double three, and triple three.
- Subdivision down to the depth cap, with orthodox degree names and an anchor the user sets.
- Fibs, channels, the written reasoning, the invalidation price, and target zones, each able to be shown or hidden.
- Confirmed swings that do not move after the bar closes. The developing extreme is marked.
- One invalidation price, rounded to the tick, usable as the line that kills the hypothesis.
- Optional regular-session window, optional higher-timeframe bias, and pins for the origin and forced pivots.
- A reasoning panel that shows the same count as the chart, because both call `ElliottWaveAnalyzer`.
- Alerts that fire once when price trades the invalidation, and once when a wave completes.

The engine stays a .NET 10 library with no Quantower reference. Quantower 1.146.1 or later hosts the indicator and the panel.

## Invariants

These hold for every pull request after PR-01.

1. `ElliottWave.Core` does not reference Quantower or `System.Drawing`.
2. A hard rule or a position rule sets validity. A guideline only changes the score, unless its Strict switch is on.
3. Position rules live in one table, `Rules/PatternPositions.cs`. They are not copied into scanners.
4. The chart and the panel paint a scene. They do not decide whether a count is valid.
5. The same bars and the same settings return the same primary and the same alternate.
6. A confirmed swing does not move. Only the developing extreme can.
7. A pull request flips a rule's status in `docs/rules.md` only for the IDs its section names, and only when that ID's test passes.
8. Search limits and guideline weights change only by editing `docs/rules.md` first, in the same pull request.
9. The LuxAlgo Pine script is not ported. The code stays original.

## How to open each pull request

- Branch from the previous pull request's head until that pull request merges, then retarget to `main`. The branch name follows `cursor/<pr-id>-<short-name>-db6d`.
- The pull request title is the heading below, without the number of this plan's section.
- The body starts with the PR id, for example `PR-02`, then copies this section's goal, in-scope list, and out-of-scope list.
- The body ends with the done-when checks, marked pass or fail.
- No extra pattern, setting, or drawing is added because it seems small.

## PR-01 — Monowave impulse foundation

Status: open, [pull request #1](https://github.com/AccumuLatata/EW/pull/1).

Already delivered:

- ATR zigzag, with the last extreme marked developing.
- Impulse hard checks on six pivots: IMP-1 through IMP-5, IMP-12, IMP-14.
- Grouping of up to five swing steps so an extended wave 3 can be one leg.
- Guideline evidence for GDE-5, GDE-6, GDE-7, GDE-9, and GDE-10.
- Primary and alternate selection among impulses.
- A scene of labels, impulse lines, invalidation, and optional fibs, channels, and reasoning.
- A Quantower indicator that recalculates on bar close and paints the scene. Switching the count slot still rebuilds; DAY-9 is fixed in PR-09.
- `ImpulseCount` is a flat six-pivot record. There is no pattern tree and no second family.
- None of the catalog test names exist yet, so every PR-01 row in `docs/rules.md` is Partial until PR-02 adds those names.

Leave this pull request inside that boundary. PR-02 replaces the flat record. Later pull requests do not add families on top of `ImpulseCount`.

## PR-02 — Pattern tree

Depends on PR-01 merged.

Goal: give every later pattern one model, without changing which impulses PR-01 accepts.

In scope:

- Replace `ImpulseCount` with `Pattern`: family, direction, degree placeholder, pivots, child patterns, status (`Developing` or `Confirmed`), score, rules, fibs, channels, invalidation.
- `CountSet` holds primary and alternate as `Pattern`.
- Move the impulse checks behind `Rules/Impulse.cs`. Behavior of IMP-1, IMP-2, IMP-3, IMP-4, IMP-5, IMP-12, and IMP-14 stays the same, including wick checks.
- `SceneBuilder` reads `Pattern` and still draws one impulse the way PR-01 draws it.
- The indicator still offers Count, Show fibs, Show channels, Show reasoning, ATR length, ATR multiple, Window bars, and Max swing step.
- Existing tests pass without changed expectations. New tests assert a tree with one impulse node and empty children.
- Add the catalog test names for IMP-1, IMP-2, IMP-3, IMP-4, IMP-5, IMP-12, and IMP-14. They call the same cases the PR-01 tests already cover. Flip those rows from Partial to Implemented.

Out of scope: any family other than impulse, subdivision, diagonals, degree names, new settings, the panel, pins, alerts.

Files: `src/ElliottWave.Core/Patterns/`, `src/ElliottWave.Core/Rules/Impulse.cs`, `src/ElliottWave.Core/Search/ImpulseScanner.cs`, `src/ElliottWave.Core/Chart/SceneBuilder.cs`, the indicator's use of `CountSelection`. Delete `ImpulseCount` in this pull request rather than keeping a second type.

Done when:

- `dotnet test` passes, including the PR-01 tests unchanged.
- A valid impulse is a `Pattern` whose family is Impulse and whose children are empty.
- `docs/rules.md` is unchanged except a note that the impulse IDs now live on `Pattern`.

Drift lock: do not add a zigzag "while the type is open."

## PR-03 — Zigzags and flats

Depends on PR-02 merged.

Goal: count the corrective families a day trader sees as an ABC, and keep them distinct.

In scope:

- Zigzag shape on three legs: ZIG-4 and ZIG-5. B beyond the origin of A is not a zigzag.
- Double zigzag ZIG-6 and triple zigzag ZIG-7, with ZIG-8.
- Flat classifier FLT-2, FLT-3, FLT-4, FLT-5. Between 80% and 90% retracement of A by B, a zigzag candidate and a flat candidate may both exist and the score ranks them.
- Monowave legs are enough in this pull request. Child patterns stay empty. The 5-3-5 and 3-3-5 requirements are PR-06.
- The scanner can return a corrective pattern as the primary when it ends on the latest swing and outscores an impulse, using the same selection rule as PR-01 (latest end, then score).
- Scene labels: `(A) (B) (C)`, `(W) (X) (Y)`, and the flat kind in the reasoning text.

Out of scope: triangles, combinations, diagonals, subdivision, new chart settings.

Tests named in `docs/rules.md` for ZIG-4, ZIG-5, ZIG-6, ZIG-7, ZIG-8, FLT-2, FLT-3, FLT-4, FLT-5. Plus one test that an impulse from PR-01 is unchanged when no corrective ends later.

Done when those tests pass and the matching rows in `docs/rules.md` read Implemented. ZIG-1, ZIG-2, ZIG-3, FLT-1, and FLT-6 stay Planned.

Drift lock: do not enforce 5-3-5 yet. A pull request that rejects a zigzag because its A-leg is not subdivided is PR-06 work.

## PR-04 — Triangles and combinations

Depends on PR-03 merged.

Goal: add the sideways patterns and the one position table every later pull request must use.

In scope:

- TRI-2, TRI-3, TRI-4, TRI-5, TRI-6 on five monowave legs.
- COM-1, COM-2, COM-4, COM-5.
- `Rules/PatternPositions.cs` is the only place that says where a triangle, and later a diagonal, may sit. PR-04 enforces triangle position when the triangle is the whole count or the last component of a combination. Positions inside an impulse wait for PR-06, but the table already lists them: triangle never in wave 2; ending diagonal only in 5 or C; leading diagonal only in 1 or A.
- A directional pair of zigzags is the double zigzag from PR-03, not a double three.
- Scene draws the two triangle boundaries when channels are on.

Out of scope: diagonal patterns, subdivision of the five legs, thrust targets.

Tests: the IDs above, as named in `docs/rules.md`.

Done when those rows read Implemented and a PR-03 zigzag fixture still produces a zigzag.

Drift lock: do not special-case "no triangle in wave 2" inside the impulse scanner. Call the position table.

## PR-05 — Diagonals

Depends on PR-04 merged.

Goal: overlap becomes legal only as a diagonal, in the positions the table allows.

In scope:

- DIA-1, DIA-2, DIA-3, DIA-4, DIA-5, DIA-8, DIA-9.
- An overlapping five that meets the diagonal rules is a diagonal. The same five with no overlap remains an impulse. A five that overlaps and is not a diagonal is rejected.
- When the diagonal is the whole count, ending versus leading is not yet chosen by a parent. Label it Diagonal, record contracting or expanding, and leave the ending/leading assignment to PR-06 when it has a parent. DIA-1 and DIA-2 are tested with a parent slot supplied by the test, through the position table, even though the live search does not nest yet.
- Scene labels `(1)` through `(5)` and the reasoning says contracting or expanding diagonal.

Out of scope: requiring zigzag legs, the live nested search, throw-over scoring.

Tests: the DIA ids in scope. IMP-4 still rejects overlap when the family is Impulse.

Done when an overlapped impulse fixture from PR-01 is still invalid as an impulse and valid as a contracting diagonal.

Drift lock: do not loosen IMP-4.

## PR-06 — Nested degrees

Depends on PR-05 merged.

Goal: a wave is valid only when its required internal pattern exists, down to the depth cap.

In scope:

- Recursive search. A span parses to a pattern whose children parse to the families the parent leg allows.
- IMP-6, IMP-7, IMP-8, IMP-9, IMP-10, IMP-11.
- ZIG-1, ZIG-2, ZIG-3, FLT-1, FLT-6, TRI-1, DIA-6, DIA-7, COM-3.
- DEG-1, DEG-2, DEG-4, DEG-5.
- At the bottom degree, a leg may be a monowave. Above that, the structure rules apply. Depth default 3, max 4.
- Beam width 8 per span. Swing cap 64. These limits are already in `docs/rules.md`.
- The user anchor is a setting, `Anchor degree`, default Minute. Children and parents are named from that anchor using the orthodox list: Submicro, Micro, Subminuette, Minuette, Minute, Minor, Intermediate, Primary, Cycle, Supercycle, Grand Supercycle.
- Position table is consulted for every child role.

Out of scope: painting controls for which degrees are visible (PR-09), guideline retuning, the panel.

Tests: every ID in this section's in-scope list, plus a fixture where wave 3 of an impulse is itself an impulse, and a fixture where a triangle in wave 2 is rejected.

Done when a PR-01 monowave impulse still counts at depth 1, and the same bars at depth 2 require the children.

Drift lock: do not raise the depth cap. Do not invent an extra degree name.

## PR-07 — Guideline catalog

Depends on PR-06 merged.

Goal: every guideline in `docs/rules.md` is stored on the pattern and can be drawn.

In scope:

- `Guidelines/Weights.cs` with the weights in `docs/rules.md`. Move PR-01's numbers into that file without changing them.
- IMP-13, DIA-10, GDE-1 through GDE-4, GDE-8, GDE-11 through GDE-18, COM-6.
- GDE-5, GDE-6, GDE-7, GDE-9, and GDE-10 move from Partial to Implemented, with the tests named in the catalog.
- A fib cluster (GDE-12) is one zone when two ratios land within the tolerance. Tolerance is one ATR, or the symbol tick when ATR is smaller than a tick. The core uses price distance; the indicator passes the tick.
- Volume scoring (GDE-14) runs only when bars carry volume greater than zero.
- The momentum proxy (GDE-15) is the swing-to-swing change in close, computed inside the core. It is not a Quantower indicator.
- Scene can draw every evidence item. Toggles still behave as in PR-01 until PR-09 splits rescan from paint.

Out of scope: Strict switches, alerts, higher timeframe, pins.

Tests: the IDs above. One test proves a deep wave 4 remains valid and scores lower.

Done when no guideline row that this pull request owns is still Planned, and no hard rule changed its pass/fail on the existing fixtures.

Drift lock: do not "fix" a guideline by making it a hard rule.

## PR-08 — Live hypothesis

Depends on PR-07 merged.

Goal: the count a trader acts on has a stable past, one invalidation, and a target zone.

In scope:

- DAY-1, DAY-3, DAY-4, DAY-5, COUNT-1, COUNT-2, COUNT-3.
- Status `Confirmed` once the swing's reversal has printed and that bar has closed. Status `Developing` only on the last extreme.
- Invalidation is the single price that violates the active pattern's nearest hard rule. For an impulse in progress that is wave 4, it is the wave-1 extreme. For a completed pattern, it is the origin of that pattern. The reasoning names the rule.
- Targets are the fib-cluster zones from PR-07 that lie in the direction of the next expected leg. If no cluster exists, the scene shows no target rather than a made-up price.
- Alert flags are data on the result: `InvalidationTouched` and `WaveCompleted`. The indicator fires the Quantower alert from those flags, once, using the alert method the installed API documents. Verify the method against the API before writing the call. If the API differs from an assumption, record the real method in this section and then use it.
- COUNT-1 replaces the PR-01 sort. The golden test states the new order.

Out of scope: session hours, degree visibility, the panel, pins, higher timeframe.

Tests: the IDs in scope, plus a bar series where a closed pivot stays on the same bar after later bars print.

Done when those rows read Implemented and a developing last label is visually distinct in the scene (`(5)` versus `(5)?` is not allowed; the label stays `(5)` and the reasoning says the last pivot is unconfirmed, which PR-01 already does).

Drift lock: do not repaint a confirmed pivot to "make the count nicer."

## PR-09 — Chart for a trading session

Depends on PR-08 merged.

Goal: a one-minute chart stays readable, and display choices do not change the count.

In scope:

- DEG-3, DAY-6, DAY-10.
- Presets: Intraday (anchor Minute, degrees Minuette, Minute, Minor), Swing (anchor Minor, degrees Minute, Minor, Intermediate), All (every degree the search produced).
- Settings that change the count: ATR length, ATR multiple, window, max swing step, anchor degree, depth, preset. Changing one of these rescans.
- Settings that do not rescan: count slot, show fibs, show channels, show reasoning, show invalidation, show targets, which degrees are visible.
- DAY-6: window mode Chart, Last N bars, or Regular session. Regular session is a clock filter passed in as bar inclusion. The core receives the filtered bars and does not know the exchange. The default remains Last N bars, 400.
- Colors by degree, from a fixed palette in the indicator, not from the core.
- Price labels use the symbol's price format.
- Drawings are clipped to the chart window.

Out of scope: the panel, pins, higher-timeframe requests, Strict switches.

Tests: DEG-3 and DAY-6 and DAY-10 in the core, with a scene test that hiding a degree removes its labels and keeps the pattern. The indicator change is covered by the core test plus a manual note in the pull request body.

Done when toggling fibs does not call `ElliottWaveAnalyzer.Analyze` again. A unit-level seam, `AnalysisCache`, exposes that.

Drift lock: do not add a trading signal, arrow, or entry marker.

## PR-10 — Reasoning panel

Depends on PR-09 merged.

Goal: the checklist a professional uses sits beside the chart and matches the chart exactly.

In scope:

- A Quantower plugin project `ElliottWave.Quantower.Panel`, referencing `TradingPlatform.PresentationLayer.Plugins` from `QuantowerBin`, `Private` false.
- The panel calls `ElliottWaveAnalyzer` with the same settings record as the indicator. It does not contain rule logic.
- The panel lists, for the selected count: family, degree, score, each hard rule with pass or fail, each guideline with the measured ratio and the ideal, the invalidation rule and price, and the target zones.
- Selecting a row tells the indicator, through a small in-memory `EvidenceSelection` the core defines, which fib or channel to emphasize. The indicator reads that selection when it paints. If Quantower cannot share memory between plugin and indicator, both recompute from the same settings and the panel's selection is a setting key. Verify which mechanism the API allows before coding, and write the chosen mechanism into this section in the same pull request.
- No second count is allowed. A test builds a scene from a result and a panel model from the same result and asserts the same invalidation price, the same score, and the same rule ids.

Out of scope: editing pivots, higher timeframe, alerts beyond PR-08.

Done when the core test passes and the pull request body names the Quantower sharing mechanism that was verified.

Drift lock: do not reimplement a rule in the panel so the text can be friendlier. Format the rule detail the core already stored.

## PR-11 — Pins and forced pivots

Depends on PR-10 merged.

Goal: the trader can anchor the count to a swing they accept, which is normal on an intraday chart.

In scope:

- DAY-8.
- `AnalysisRequest` carries optional pinned origin bar index and a set of forced pivot bar indexes.
- The search discards hypotheses that do not use the pinned origin. Forced pivots must appear in the swing list; the zigzag inserts a pivot at that bar even when the reversal is short of the threshold, and marks it `Forced`.
- Gestures, verified against the Quantower chart mouse API in this pull request before they are coded: pin origin, unpin, force a pivot, clear forced pivots. If the API cannot support the gesture first assumed, update this paragraph with the real gesture and then implement that.
- The reasoning says when the origin is pinned.

Out of scope: dragging a wave to an arbitrary price, deleting a hard rule, a freehand count that ignores the catalog.

Tests: DAY-8, plus a test that a forced pivot creates a swing the ATR threshold would not have created, and a test that a pin which makes every hypothesis fail returns an empty count with the reason "Pinned origin admits no valid count."

Done when an unpinned run of the PR-01 fixtures is unchanged.

Drift lock: a pin is an input to the search, not a label painted on an illegal count.

## PR-12 — Higher-timeframe bias

Depends on PR-11 merged.

Goal: a one-minute count can be preferred in the direction of a higher-timeframe count, without hiding the other count.

In scope:

- DAY-7.
- The indicator requests the higher timeframe through the Quantower historical-data API. The multiple is a setting, default 15, meaning a 15-times-higher aggregation of the chart period. The core never requests data.
- The higher-timeframe bars are analyzed with the same analyzer, depth 2, and produce a direction: up, down, or neutral when the higher count is corrective or missing.
- Bias setting: Off, With higher timeframe, Against higher timeframe. Off is the default and is DAY-7.
- With the bias on, the primary is the best hypothesis in the preferred direction that ends on the latest swing. The best hypothesis in the other direction becomes the alternate when it exists. Turning bias off restores COUNT-1.
- The reasoning names the bias and the higher-timeframe family.

Out of scope: a third count, automatic order entry, more than one higher timeframe.

Tests: DAY-7, and a test that bias On swaps which result is primary when both directions exist.

Done when bias Off matches the PR-08 golden selection test.

Drift lock: do not delete the opposite count from the result. It remains available as the alternate.

## PR-13 — Strict profile and catalog audit

Depends on PR-12 merged.

Goal: lock the catalog. After this pull request, a rule is either Implemented or the pull request is not done.

In scope:

- S-1, S-2, S-3, S-4, S-5, each a separate switch, default off.
- COUNT-4 and COUNT-5.
- A fixture that Orthodox accepts and that each Strict switch rejects, one test per switch.
- Audit: every row in `docs/rules.md` has status Implemented and a test whose name matches the table. The audit is a test that reads the catalog is not required; the pull request body contains a checklist with every ID, and a unit test `Catalog_ids_have_a_unique_test_name` fails if two rows share a test name or a test name is empty.
- No weight and no search limit changes.

Out of scope: new patterns, new guidelines, NEoWave, UI beyond the five switches and the profile selector.

Done when `Catalog_ids_have_a_unique_test_name` passes and every status cell is Implemented.

Drift lock: a new rule idea does not land here. It requires an edit to `docs/rules.md` in a later pull request of its own, before any code.

## PR-14 — Release hardening

Depends on PR-13 merged.

Goal: the plugin is fit to run on a live intraday chart.

In scope:

- DAY-11, the 2,000-bar synthetic window, depth 3, under 250 ms in the unit test.
- Indicator and panel projects build with `-p:QuantowerBin` pointing at a real terminal, and the pull request body records that path's Quantower version.
- Manual script, executed on a chart and written up in the pull request body with the symbol, period, and what appeared:
  1. Add the indicator to a one-minute chart. A primary count shows within one bar close.
  2. Switch to Alternate. Either a different count shows, or the chart says there is no diverse alternate.
  3. Turn on fibs and channels. The lines match a row in the panel.
  4. Turn them off. The count's pivots do not change.
  5. Price trades through the invalidation. The alert fires once.
  6. Pin the origin on a swing. The count uses that swing.
  7. Enable Intraday preset. Only Minuette, Minute, and Minor labels remain.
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
| Profile | PR-13 | Orthodox |
| Strict S-1 through S-5 | PR-13 | Off |
| Higher-timeframe multiple | PR-12 | 15 |
| Bias | PR-12 | Off |

## Order

PR-01, then PR-02, PR-03, PR-04, PR-05, PR-06, PR-07, PR-08, PR-09, PR-10, PR-11, PR-12, PR-13, PR-14. Do not start a pull request before its dependency is merged. Do not combine two of these pull requests to save a review.

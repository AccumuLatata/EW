# Learner plan

L-01 through L-08 in this file are complete. The next contract is [readability-plan.md](readability-plan.md). Do not reopen a finished section here to do that work.

This file is the contract for making the Elliott Wave indicator usable by a trader who is not an Elliott Wave analyst, and for teaching the count while that trader uses the chart. Implement the pull requests in order. A pull request may do only what its section allows. If a section is wrong, edit this file in that pull request before changing code, and say why in the pull request body.

PR-01 through PR-14 in [implementation-plan.md](implementation-plan.md) are complete. Q-01 through Q-10 in [quality-plan.md](quality-plan.md) are complete. D-01 through D-09 in [drawing-plan.md](drawing-plan.md) are complete. This plan starts from `main` at `20aa54a`, where `dotnet test ElliottWave.sln` passes 221 tests. `Session_sized_window_meets_the_time_budget` is a time budget. A single failure under load is re-run once. A second failure is a defect.

The rule catalog stays [rules.md](rules.md). A pull request that adds or amends a product rule copies that rule's row into `rules.md` in the same change, with status Planned until the named test passes, then Implemented. Guideline weights, search limits, ranking, glyph strings, fib ratios, channel endpoints, and target prices do not change in this plan.

## What finished means

A trader adds **Elliott Wave** to a chart and can use the count without already knowing the catalog:

- The chart always shows three of the four narrative sentences: the selected reading, the invalidation price and rule, and the next expected wave. The alternate reading stays in the panel, and on the chart when Show reasoning is on.
- The panel still starts with the four sentences and the Series row. After the Series row it adds one plain row for the current phase, one for the invalidation, and one for the next wave. The existing Summary, Hard, Guideline, Channel, Invalidation, Limit, and Target rows keep their current text.
- The Series row already names the bound symbol and period. When more than one chart is published and the panel fields are blank, the panel lists the published keys.
- Hovering a painted wave label or wave line shows the stored fib for that wave. Hovering the shown count's developing end also shows the DAY-4 target zone. Hovering a channel or the context wave shows a short explanation. Moving off the hit clears those extra drawings.
- Hover does not call `Analyze`, does not pin an origin, and does not take the chart's click. Pointer pin and force keep the current MouseDown behavior.
- Show fibs, Show targets, and Show reasoning keep their current defaults. Hover may paint a fib or a target that those settings leave out of the default scene. The default scene itself stays the scene `main` builds.

The count does not change. Primary, alternate, pivots, prices, scores, invalidation, channel measurements, fib ratios, and target prices stay the values `main` returns.

## Findings

The engine already stores the reading a learner needs. The default chart and the panel do not put that reading next to the wave being judged.

- `CountNarrative` already writes four sentences. For the primary slot the first sentence starts with `Preferred reading:`. The third is the invalidation price and rule, or `Invalidation: none stored.` The fourth starts with `Next:`. The panel shows them. The chart shows them only when Show reasoning is on, and that setting defaults to Off.
- The default chart draws the count, nested labels, the shown count's channels, the context wave, and the invalidation price. Show fibs and Show targets default to Off, so the ratio and the target zone are absent until the trader turns them on.
- Show fibs draws fibs of the shown pattern only. Child patterns are walked for wave lines, labels, and channels. Their fibs are not drawn, even when Show fibs is on.
- The status names degree, family, and whether fibs, channels, and targets are on. It does not say what wave is next or why the count fails.
- The panel checklist is the analyst form: rule id and pass or fail, guideline name with measured and ideal ratios, channel name and deviation. `Panel_matches_the_indicator_result` locks the Hard row text to the rule id plus ` pass` or ` fail`. `PanelChecklist.Rows(SharedCount)` puts the four narrative sentences first, then the Series row, then that checklist. `Panel_matches_the_chart_narrative` requires the Narrative rows to stay those four sentences.
- `SharedCounts` already binds a panel with blank symbol and period when exactly one chart is published. The Series row then names that symbol and period. With more than one chart, `Missing` returns `Set the symbol and period. More than one chart is published.` It does not list the published keys.
- A panel row click already emphasizes one stored fib or channel. That path stays.
- Quantower `IChart` documents `MouseMove`, `MouseEnter`, `MouseLeave`, and `RedrawBuffer`. `PaintChartEventArgs` includes `MousePosition`. The public mouse example reads that position during paint and converts chart coordinates with `GetTime` and `GetPrice`. This indicator already subscribes to `MouseDown` for pin and force, and already converts a stored bar index to the bar time before `GetChartX`. This machine has no Quantower terminal, so that hover path is taken from the public API and the current mouse code. L-08 records the live check or the absence of a terminal.
- Wave lines and labels already carry degree, bar index, and context. Fib lines already store the ratio text. Targets are already built from the chosen count by the DAY-4 rules.
- Nested waves share pivots. A hover hit has to choose one painted label or one painted line. The shown count wins over the context wave. At a shared pivot the higher degree wins, then the lower stack.
- Channels are already on by default. Hover is for the fib, the target, and the explanation. This plan does not hide channels until hover.
- A completed impulse stores `Wave 2 of wave 1`, `Wave 4 of wave 3`, `Wave 3 extension of wave 1`, `Wave 5 versus wave 1`, and `Wave 5 net travel`. It stores `Equality of wave 1 and wave 5` or `Equality of wave 3 and wave 5` only when wave 1 or wave 3 is extended. A developing impulse stores the impulse fibs its printed pivots can measure. CleanImpulse stores `Wave 2 of wave 1` and `Wave 3 extension of wave 1` only.
- A diagonal with fewer than 6 pivots stores the impulse fib names its printed pivots can measure, through `PhaseScore`. A 6-pivot diagonal, including one whose last pivot is still developing, stores `Throw-over`, which is not a price-level fib.
- A 2-pivot zigzag stores no fib. A 3-pivot zigzag stores `B of A`. A completed zigzag stores `C of A` and `Time of A and C`. It does not store `B of A`. A completed regular flat or running flat stores `C of A`. A completed expanded flat also stores `B of A`.
- A completed double zigzag or triple zigzag stores `Y of W`, and also stores its children's fibs. A developing double zigzag or triple zigzag stores the fibs `PhaseScore` writes for its printed pivots, which can be `B of A` and `C of A` before `Y of W` exists. A double three stores `Combination X` and the `C of A` and `Time of A and C` fibs of a zigzag or flat child. A triple three stores those child fibs and does not store `Y of W`.
- A completed triangle stores `Triangle E`, and `GuidelinePass` adds `Triangle thrust`. A developing triangle stores `B of A` and `C of A`, and `GuidelinePass` adds `Triangle thrust`.
- `GuidelinePass.IsPriceLevel` is true for the impulse fib names, `B of A`, `C of A`, and `Y of W`. `Time of A and C`, `Throw-over`, `Triangle E`, `Triangle thrust`, and `Combination X` are not price-level fibs. Hover draws a mapped price-level fib only when the owning pattern stores that name.

## How a learner uses the finished chart

These are the reading steps the finished indicator supports. They do not change a setting default except Hover evidence, which L-06 adds and defaults to On.

- Leave the Intraday preset. Read the three sentences on the chart: the selected reading, the invalidation, and the next wave.
- Treat the invalidation price as the end of the idea. When price trades through it, the count is finished.
- Switch to Alternate only when the primary no longer fits the bars. The alternate sentence stays in the panel, and on the chart when Show reasoning is on.
- Hover the wave being judged to see its stored ratio. Hover the developing end to see the target zone. Leave Show fibs and Show targets off until a ratio or a zone needs to stay on the chart after the pointer leaves.
- Leave Pointer off unless the origin is known. A pin is a chart click, and hover does not pin.
- Open the panel for the alternate sentence and the rule checklist. Match the panel symbol and period to the chart, or leave both blank when only one chart is published.

## Invariants

The invariants in `docs/implementation-plan.md`, `docs/quality-plan.md`, and `docs/drawing-plan.md` still hold. These also hold for every pull request in this plan.

1. `dotnet test ElliottWave.sln` passes before the pull request is opened. The pull request body records the test count.
2. A test named in `docs/rules.md` keeps its current assertions unless this plan names that test as one the pull request may change. The pull request body lists every test whose assertions changed, and the old and new expectation.
3. `QualityLockTests` and `DrawingLockTests` keep their current assertions. A learner pull request does not edit those tests.
4. The same bars and the same settings still return the same primary and the same alternate.
5. A display change does not call `Analyze`. DAY-10 grows only by the toggles a section adds.
6. The chart and the panel paint a scene or a stored count. They do not decide validity or rank. A fib or target drawn only for hover stays out of the default scene.
7. Glyph strings, channel endpoint prices, channel bar indexes, fib prices, invalidation prices, and target prices stay the values the current tests lock.
8. `ElliottWave.Core` does not reference Quantower or `System.Drawing`. A hover hit that needs pixel distance takes those pixels as arguments.
9. No new pattern family, no weight retune, no depth change, no glyph change, and no new fib ratio.
10. L-01 lands first and changes no counting, drawing, panel, or hover behavior. Later pull requests may change an L-01 lock only when their section says so.
11. Primary and Alternate stay a switch. This plan does not draw both full counts at once.
12. `CountNarrative` keeps its current four sentences. A later pull request may choose which of those sentences the chart paints. It does not rewrite them.
13. Hover paint uses the same fib filter and the same target rule the scene already uses. The filter keeps a fib whose deviation is at most 0.12, or the nearest fib of that name. It does not invent a level the pattern does not store.
14. A label or line that paint omitted under DAY-15 or DAY-19 is not a hover hit. The scene still contains it.

## Fixtures

The quality-plan and drawing-plan fixtures stay. Learner locks use the same bars and the same analysis settings: ATR length 3, ATR multiple 0.05, unless a section says otherwise.

**NestedImpulse**, **CleanImpulse**, **DeclineThenCorrection**, and **GapImpulse** are the series named in `docs/quality-plan.md`. The quality-plan sentence that CleanImpulse depth 1 is a zigzag is the result before Q-02. Drawing locks already record the result this plan uses:

- CleanImpulse at depth 1: the primary is the impulse from bar 2 to bar 5. Labels are `((i))`, `((ii))`, `((iii))`. With Show fibs on, the fib labels are `Wave 2 of wave 1 0.382` and `Wave 3 extension of wave 1 0.618`.
- NestedImpulse at depth 3, anchor Minute, Intraday scene with Channel degree omitted: 13 impulse lines, 4 channel lines, 9 labels, no invalidation line. The primary is a Minuette double zigzag from bar 0 to bar 21.
- DeclineThenCorrection at depth 1: the primary is a BarrierTriangle from bar 3 to bar 8. Invalidation is 262.5.

An Intraday scene in this plan means the same scene the drawing plan names: Subminuette, Minuette, and Minute visible, Show context on, Show channels on, Show fibs off, Show invalidation on, Show targets off, Channel degree omitted.

## Order

L-01, then L-02, L-03, L-04, L-05, L-06, L-07, L-08. Do not start a pull request before its dependency is merged. Do not combine two of these pull requests to save a review.

Branch name: `cursor/l-0N-short-name-7b96`. The pull request title is the heading below, without the section number. The body starts with the pull request id, then copies that section's goal, in-scope list, and out-of-scope list, and ends with the done-when checks marked pass or fail.

---

## L-01 — Learner locks

Depends on `main` at `20aa54a` or later.

Goal: record the current chart reading, panel rows, and published-chart binding, so a later pull request cannot change the count or the default scene by accident.

In scope:

- Add `tests/ElliottWave.Core.Tests/LearnerLockTests.cs`.
- `Default_scene_omits_fibs_and_targets` analyzes CleanImpulse at depth 1 and builds the analyzer primary with Show fibs off and Show targets off. It asserts the scene has no fib line and no target line. The same test builds that primary with Show fibs on and asserts the two fib labels `Fib_lines_carry_ratio_text` already locks.
- `Narrative_sentences_are_locked` analyzes DeclineThenCorrection at depth 1 and asserts `CountNarrative.Sentences` returns these four sentences, in order: `Preferred reading: Minute barrier triangle, bullish, phase Complete.` `Alternate reading: Minute barrier triangle, bullish, phase Complete.` `Invalidation 262.5: B-D boundary.` `Next: the pattern is complete, and the next structure is a bearish motive wave in the direction of the larger trend.` The pull request body prints those four sentences.
- `Panel_rows_keep_the_checklist` publishes that DeclineThenCorrection primary and builds `PanelChecklist.Rows(SharedCount)`. It asserts the first four rows are the four narrative sentences, the fifth row is the Series row, each Hard row equals the required `RuleCheck.Rule` plus ` pass` or ` fail`, and the checklist Invalidation row still contains 262.5. On this fixture the Hard row is `BarrierTriangle pass`.
- `Blank_panel_reads_the_only_published_chart` publishes one count and asserts `SharedCounts.Read("", "")` returns that count. It then publishes a second symbol and asserts `SharedCounts.Missing("", "")` is `Set the symbol and period. More than one chart is published.`
- `Nested_impulse_default_scene_stays_locked` repeats the NestedImpulse Intraday counts already locked by `Nested_impulse_scene_is_locked`: 13 impulse lines, 4 channel lines, 9 labels, no invalidation line.
- Each lock test's name and the assertion a later pull request is allowed to change are listed in a comment on that test.
- No production code changes. No `rules.md` change. No README change.

Out of scope: any change to ranking, degree, swings, scene, panel, paint, settings, or mouse handling.

Done when:

- `dotnet test` passes, and the new tests pass on the current result.
- The pull request body prints the four DeclineThenCorrection sentences, the CleanImpulse default-scene fib and target counts, and the NestedImpulse line and label counts.
- `git diff main -- src` is empty.

Drift lock: these tests record `main`. They do not choose a friendlier count.

---

## L-02 — Chart reading

Depends on L-01 merged.

Goal: the default chart says what the count is, what price cancels it, and what wave is next.

In scope:

- Add DAY-21 to `docs/rules.md`:

  DAY-21. The chart always draws three narrative sentences under the legend, on the same kind of plate: the selected reading, the invalidation price and rule, and the next expected wave. Those are the first, third, and fourth sentences `CountNarrative` already returns. The alternate reading stays in the panel. When Show reasoning is on, the chart also draws the alternate reading, so the chart then shows the same four sentences the panel starts with. The chart still does not draw the describe line, the rule lines, or the limit line. `ChartScene.Reasoning` keeps those lines and the four sentences. Show reasoning stays Off. Drawing these sentences does not call `Analyze`.

- Amend DAY-20 so the Show reasoning sentence matches DAY-21. The status, the legend, the omitted-label notice, and the rule that the chart does not paint `scene.Reasoning` stay.
- The indicator paints those sentences from `CountNarrative.Sentences`. It does not paint `scene.Reasoning`. When Show reasoning is off, it paints the first, third, and fourth sentences. When Show reasoning is on, it paints all four.
- `Chart_always_shows_reading_invalidation_and_next` reads the indicator source and asserts it paints `CountNarrative.Sentences`, that it does not paint `scene.Reasoning`, and that the always-on path uses the selected reading, the invalidation sentence, and the next-wave sentence.
- `Narrative_sentences_are_locked` keeps its assertions. The sentence text does not change.
- `Chart_reasoning_stays_in_the_scene` keeps its assertions. Show reasoning on still leaves the four sentences in `ChartScene.Reasoning`, and the indicator still does not paint `scene.Reasoning`.
- `Narrative_names_primary_alternate_invalidation_and_next_wave` keeps its assertions.
- README says the chart always shows the selected reading, the invalidation, and the next wave, and that Show reasoning stays Off.

Out of scope: narrative wording, panel rows, hover, fib paint, target paint, moving the status.

Done when DAY-21 reads Implemented, DAY-20 matches it, and the narrative lock still passes.

Drift lock: choosing which stored sentence the chart paints does not change the sentence and does not change the count.

---

## L-03 — Panel learner rows

Depends on L-02 merged.

Goal: the panel says the current phase, the invalidation, and the next wave in plain rows, without changing the analyst checklist.

In scope:

- Add DAY-22 to `docs/rules.md`:

  DAY-22. After the Series row, the panel adds three learner rows, in this order: the current phase, the invalidation, and the next wave. The phase row names the family, the degree, and the phase. The invalidation row uses the same price format as the narrative and names the stored rule, or says that no invalidation is stored. The next-wave row is the fourth narrative sentence. These rows use kinds other than Narrative. The Narrative, Series, Summary, Hard, Guideline, Channel, Invalidation, Limit, and Target rows keep their current text. The panel does not recompute a score or a rule.

- `PanelChecklist.Rows(SharedCount)` adds those three rows after the Series row. `PanelChecklist.Rows(Pattern)` stays the analyst checklist and does not gain the learner rows.
- `Panel_learner_rows_follow_the_narrative` builds the DeclineThenCorrection primary panel and asserts the three learner rows follow the Series row, the phase row names the stored family and phase, the invalidation row contains 262.5, and the next-wave row equals the fourth narrative sentence.
- `Panel_rows_keep_the_checklist` may change only to allow the three new rows after the Series row. The Hard-row assertion stays. The first four rows stay the narrative sentences.
- `Panel_matches_the_indicator_result` keeps its assertions.
- `Panel_matches_the_chart_narrative` keeps its assertions. The Narrative rows stay the four sentences.
- The panel renderer may wrap the longer text. It does not add a second analysis.

Out of scope: rewriting Hard or Guideline text, hover, chart paint, a lesson library.

Done when DAY-22 reads Implemented, the new panel test passes, and `Panel_matches_the_indicator_result` passes.

Drift lock: a plain row formats a value the count already stores. It does not replace the checklist row that locks the rule id.

---

## L-04 — Panel series

Depends on L-03 merged.

Goal: a blank panel with several charts names the published choices. The Series row keeps naming the chart that is bound.

In scope:

- Add DAY-23 to `docs/rules.md`:

  DAY-23. When the panel is bound to a published count, the Series row names that symbol and period. When the symbol and period fields are blank and more than one chart is published, the panel lists each published symbol and period. Binding still does not call `Analyze`. A blank panel with exactly one published chart still reads that chart.

- `SharedCounts` exposes the published keys. It does not change `Read`, `Select`, or the `Missing` text L-01 locked.
- The panel appends that list to the empty message. The Series row stays the bound symbol and period.
- `Blank_panel_reads_the_only_published_chart` keeps its assertions.
- `Blank_panel_does_not_guess_among_charts` keeps its assertions.
- `Blank_panel_lists_published_charts` publishes two counts and asserts the listed keys contain both symbol and period pairs.
- README says the panel reads the chart whose symbol and period match its settings, and that one published chart needs no typing.

Out of scope: a Quantower chart-link API, hover, changing how the indicator publishes, changing the `Missing` sentence L-01 locked.

Done when DAY-23 reads Implemented and the panel-series tests pass.

Drift lock: listing published keys does not pick a count and does not analyze.

---

## L-05 — Hover hit

Depends on L-04 merged.

Goal: a pixel position can name the painted label or line under the pointer, without Quantower types.

In scope:

- Add `LabelHitPixels` and `LineHitPixels` beside the other paint constants in `docs/rules.md`. `LabelHitPixels` is 8. `LineHitPixels` is 6.
- Add a helper in `ElliottWave.Core` that takes the pointer pixel, the painted label boxes, the painted line segments, and those two distances. Each label and each line carries degree, context, and, for a label, stack. The helper returns one hit or none. A label within `LabelHitPixels` of its box wins over a line. When two label boxes contain the pointer, the shown count wins over context, then the higher degree, then the lower stack. Otherwise the nearest line within `LineHitPixels` wins, and a shown-count line wins over a context line at the same distance. The helper does not reference `System.Drawing` and does not call `Analyze`.
- The boxes and segments are the ones paint would draw. A label or segment omitted under DAY-15 or DAY-19 is not passed in.
- `Hover_prefers_the_label_over_the_line` places a label box and a line under the same pointer and asserts the label wins.
- `Hover_miss_returns_none` places the pointer farther than both distances and asserts no hit.
- `Hover_prefers_the_shown_count_over_context` places a shown-count line and a context line at the same distance and asserts the shown-count line wins.
- `Hover_prefers_the_higher_degree_label` places two label boxes on the same pointer, different degrees, and asserts the higher degree wins.
- No indicator mouse change in this pull request. No paint change.

Out of scope: drawing fibs, drawing targets, explanation text, changing Pointer MouseDown.

Done when the four hit tests pass and the constants are in `docs/rules.md`.

Drift lock: the helper names a painted object. It does not add a line to the scene.

---

## L-06 — Hover evidence

Depends on L-05 merged.

Goal: hovering a wave shows the stored fib for that wave, and hovering the developing end shows the stored target zone.

In scope:

- Add DAY-24 to `docs/rules.md`:

  DAY-24. `Hover evidence` defaults to On. When it is on, the chart hit-tests the pointer against the labels and lines it painted. A hit on a wave label, or on the impulse segment that ends at that label's pivot and degree, draws the stored fib lines that measure that wave. The owning pattern is the shown count or a descendant with the hit degree and a pivot on the hit bar. When more than one pattern matches, the shown count wins, then the higher degree. The fib filter is the filter `SceneBuilder` uses when Show fibs is on. A hit on the shown count's developing end also draws the target zone DAY-4 would draw when Show targets is on. A hit on a channel draws no extra fib. A context hit draws no fib and no target. A miss draws no hover fib and no hover target. Hover drawings are paint. They do not change the default scene, and they do not call `Analyze`. Show fibs and Show targets keep their defaults. A fib or target line already painted is not drawn a second time.

- Add `Hover evidence` to DAY-10. Toggling it does not call `Analyze`.
- Add the setting to the indicator, default On. Include it in the display signature. It is not part of `AnalysisSignature`.
- The indicator subscribes to `MouseMove` and `MouseLeave` beside the current `MouseDown` hook. Move stores the pointer and asks the chart to redraw, using `RedrawBuffer` when that is the chart method. Leave clears the hit. Hover does not set `Handled`. Pointer pin and force keep the current MouseDown behavior. Mouse move does not rebuild the scene and does not call `Analyze`.
- The indicator converts painted labels and lines to pixels with the same bar-index path it uses to draw them, then calls the L-05 helper.
- The hover fib lines come from the owning pattern's stored fibs. The hover target comes from `SceneBuilder.Targets` for the shown count. The published scene stays the scene built from the trader's settings.
- The wave is the pivot index of the hit bar in the owning pattern. Mapped names, drawn only when that pattern stores a fib of that name:
  - Impulse, pivot 2: `Wave 2 of wave 1`
  - Impulse, pivot 3: `Wave 3 extension of wave 1`
  - Impulse, pivot 4: `Wave 4 of wave 3`
  - Impulse, pivot 5: `Wave 5 versus wave 1`, `Wave 5 net travel`, `Equality of wave 1 and wave 5`, `Equality of wave 3 and wave 5`
  - Diagonal with fewer than 6 pivots, pivot 2, 3, or 4: the same impulse name as that pivot
  - Zigzag, flat, triangle, or a developing combination scored by `PhaseScore.Partial`, pivot 2: `B of A`
  - Zigzag, flat, triangle, or a developing combination scored by `PhaseScore.Partial`, pivot 3: `C of A`
  - Completed double zigzag or triple zigzag, the Y pivot: `Y of W`
  - Any other pivot, including every pivot of a 6-pivot diagonal, a triangle pivot other than 2 or 3, a double three pivot, and a triple three pivot: no mapped fib
  A mapped name is drawn only when the owning pattern stores that name and `GuidelinePass.IsPriceLevel` is true for it. A completed zigzag pivot 2 maps to `B of A` and draws nothing, because that pattern does not store `B of A`.
- `Hover_wave_two_selects_the_wave_two_fib` builds the CleanImpulse primary and asserts the hover selection for the `((ii))` label is the fib `Wave 2 of wave 1` with expected ratio 0.382.
- `Hover_miss_selects_no_fib` asserts a miss selects no fib.
- `Hover_child_wave_selects_the_child_fib` analyzes NestedImpulse at depth 3 and selects the hover fibs for the Subminuette `c` label on bar 5. That child is a completed zigzag and stores `C of A`. The test asserts the selection is the `C of A` fibs that pass the fib filter, and that the selection is not empty. The pull request body prints the child family and the selected fib names and ratios.
- `Default_scene_omits_fibs_and_targets` keeps its assertions. The default scene still has no fib line and no target line.
- `Evidence_toggle_does_not_rescan` may add an assertion that changing Hover evidence does not call `Analyze`. Its current assertions stay.
- README adds Hover evidence On.

Out of scope: explanation text, hiding channels, changing the fib filter, drawing context fibs, adding child fibs to the Show fibs scene.

Done when DAY-24 reads Implemented and the hover-selection tests pass.

Drift lock: a hover fib is a fib the owning pattern already stores. Hover does not add that line to the default scene, and Show fibs still draws only the shown pattern's fibs.

---

## L-07 — Hover explanation

Depends on L-06 merged.

Goal: the hover hit also says, in one or two sentences, what that wave, channel, or developing end means.

In scope:

- Amend DAY-24 in `docs/rules.md` to this text:

  DAY-24. `Hover evidence` defaults to On. When it is on, the chart hit-tests the pointer against the labels and lines it painted. A hit on a wave label, or on the impulse segment that ends at that label's pivot and degree, draws the stored fib lines that measure that wave, and draws one explanation plate. The owning pattern is the shown count or a descendant with the hit degree and a pivot on the hit bar. When more than one pattern matches, the shown count wins, then the higher degree. The fib filter is the filter `SceneBuilder` uses when Show fibs is on. A hit on the shown count's developing end also draws the target zone DAY-4 would draw when Show targets is on, and the explanation includes the next-wave sentence and the invalidation sentence. A hit on a channel draws an explanation that names the stored channel. A hit on the context wave says it is the completed wave before the current count, and draws no context fib, channel, or target. A miss draws no hover fib, no hover target, and no explanation. Hover drawings are paint. They do not change the default scene, and they do not call `Analyze`. Show fibs and Show targets keep their defaults. A fib or target line already painted is not drawn a second time.

- Add a helper in `ElliottWave.Core` that takes the hit kind, the stored fib name, measured ratio, and ideal ratio, the stored channel name, and the two narrative sentences used on the developing end. It returns the explanation text. It does not call `Analyze` and does not invent a ratio the count does not store.
- The fib sentence is the stored name, the measured ratio, and the ideal ratio. When the hit has no mapped fib, the explanation names the wave label and stops there. The channel sentence names the stored channel and stops there. This plan does not add a new channel forecast.
- The indicator draws the explanation on the same kind of contrast plate as the status, near the pointer, and keeps it inside the chart window.
- `Hover_explanation_names_the_stored_ratio` asks for the wave-2 explanation with measured and ideal values and asserts the text contains the fib name and both ratios.
- `Hover_developing_explanation_uses_the_narrative` asserts the developing-end explanation contains the next-wave sentence and the invalidation sentence passed in.
- `Narrative_sentences_are_locked` keeps its assertions.

Out of scope: rewriting `CountNarrative`, a lesson library, channel forecasts, panel layout.

Done when DAY-24 reads with the amended text and the two explanation tests pass.

Drift lock: the explanation repeats stored names, ratios, and narrative sentences. It does not score the count again.

---

## L-08 — Live chart check

Depends on L-07 merged.

Goal: the finished learner chart is checked on a real chart, and any paint or hover defect is fixed without changing the count or the scene geometry.

In scope:

- Re-run `Session_sized_window_meets_the_time_budget`.
- Build the indicator and the panel with `-p:QuantowerBin` when a terminal is present. Record the Quantower version.
- Run this script on one liquid symbol, once on a one-minute chart and once on a daily chart. Write the symbol, the period, and what appeared into the pull request body:
  1. Add the indicator. A primary count shows within one bar close. The chart shows the selected reading, the invalidation, and the next wave. Show reasoning stays off.
  2. The default chart shows no fib line and no target zone.
  3. Hover the wave-2 label. The wave-2 fib appears with its ratio. Move off the label. The fib leaves.
  4. Hover the developing end. The target zone appears when DAY-4 has a zone, and the explanation includes the next wave and the invalidation.
  5. Hover a drawn channel. The explanation names that channel. Child channels stay absent while Channel degree is Top.
  6. Turn Show fibs on. The shown count's fibs stay drawn after the pointer leaves. Turn fibs off.
  7. Turn Hover evidence off. Hover draws no fib and no explanation. Turn it back on.
  8. Open the panel. The four sentences match the chart count. The three learner rows are present. The Hard rows still show the rule ids.
  9. With two charts published and the panel fields blank, the panel lists both symbol and period keys.
  10. Arm Pointer, pin an origin, and confirm hover did not pin a bar by itself.
- If no Quantower terminal is available, the pull request body says so, and the script stays unmarked. The pull request does not claim the live chart passed.
- A paint or hover defect found on the chart is fixed in this pull request only when the fix does not change primary, alternate, pivots, scores, or the D-01 and L-01 locks. A counting defect returns to the quality plan. This pull request does not add a pattern or a guideline.
- README states the finished defaults: Show channels On, Channel degree Top, Show wave lines On, Minimum wave pixels 28, Show context On, Show fibs Off, Show reasoning Off, Show targets Off, Hover evidence On. The chart always shows the selected reading, the invalidation, and the next wave. README also states the reading steps in How a learner uses the finished chart.

Out of scope: new rules, weight changes, a backtester, broker orders.

Done when DAY-11 passes and the pull request body records either the completed script or the absence of a Quantower terminal.

Drift lock: a live-chart surprise is not fixed by moving a pivot, by changing a glyph, or by adding a hover line to the default scene.

---

## Settings this plan adds or changes

| Setting | Pull request | Default |
| --- | --- | --- |
| Hover evidence | L-06 | On |

Show fibs stays Off. Show targets stays Off. Show reasoning stays Off. Show channels stays On. Every other setting keeps its current default.

## Tests this plan may change

Only these existing tests may change assertions, and only in the pull request named:

| Test | Pull request | Allowed change |
| --- | --- | --- |
| `Panel_rows_keep_the_checklist` | L-03 | Allows the three learner rows after the Series row. The Hard-row assertion stays |
| `Evidence_toggle_does_not_rescan` | L-06 | May add that Hover evidence does not call `Analyze`. Current assertions stay |
| `Chart_reasoning_stays_in_the_scene` | none | No assertion change. The indicator still paints `CountNarrative.Sentences` and still does not paint `scene.Reasoning` |
| `Panel_matches_the_indicator_result` | none | No assertion change. Hard row text stays |
| `Panel_matches_the_chart_narrative` | none | No assertion change. Narrative rows stay the four sentences |
| `Blank_panel_does_not_guess_among_charts` | none | No assertion change. The Missing sentence stays |
| `Fib_lines_carry_ratio_text` | none | No assertion change |
| `Nested_impulse_scene_is_locked` | none | No assertion change |

Every other test keeps its current assertions. L-01 locks may change only where a later section says so. No later section in this plan allows an L-01 count, fib-label, or invalidation assertion to change. `Default_scene_omits_fibs_and_targets` keeps its default-scene assertion after hover lands. `Narrative_sentences_are_locked` keeps its sentence assertions.

## Left out

- Drawing Primary and Alternate on the same chart.
- Hiding channels until hover. Channels stay the default confirmation layer.
- Rewriting the Hard and Guideline checklist into a course. The learner rows sit in front of that checklist.
- Drawing child fibs when Show fibs is on. Hover may paint a child fib for the hovered child wave. The Show fibs scene stays the shown pattern's fibs.
- A Quantower chart-link API that this repository has not verified.
- Changing swing detection, ranking, guideline weights, or narrative wording.
- Treating a hover measurement as a new rule or a new target.
- Inventing a fib the owning pattern does not store. A completed zigzag does not store `B of A`. A completed diagonal does not store the impulse fib names. Hover draws the mapped name only when that pattern stores it.

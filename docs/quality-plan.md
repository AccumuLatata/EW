# Quality plan

Q-01 through Q-10 in this file are complete. Chart drawing is [drawing-plan.md](drawing-plan.md). Learner use is [learner-plan.md](learner-plan.md). The next contract is [readability-plan.md](readability-plan.md). Do not reopen a finished section here to do that work.

This file is the contract for the count-quality change to the Elliott Wave indicator. Implement the pull requests in order. A pull request may do only what its section allows. If a section is wrong, edit this file in that pull request before changing code, and say why in the pull request body.

PR-01 through PR-14 in [implementation-plan.md](implementation-plan.md) are complete. The count-fallback change on `main` is complete: DAY-12, pin snapping, and the notices for a swing cap and a count that ends before the latest swing. Do not reopen those designs. This plan starts from `main` at `fb2b824`, where `dotnet test ElliottWave.sln` passes 160 tests.

The rule catalog stays [rules.md](rules.md). A pull request that adds a product rule copies that rule's row into `rules.md` in the same change, with status Planned until the named test passes, then Implemented. Guideline weights do not change in this plan. Search limits change only where a section names the new limit, and only by editing `rules.md` first.

## What finished means

A trader adds **Elliott Wave** to a chart and gets a count a professional Elliott Wave analyst can read:

- The primary count is the valid structure that covers the move. A shorter corrective that is only the tail of that structure does not replace it because its guideline score is higher.
- The alternate is the best structurally different count, and the reasoning says why the primary was preferred.
- Completed waves that lead into the current count stay labeled. The current count and the waves before it can be read together, at the degrees the search actually built.
- Channels pass through the pivots they were measured from, including across a session gap. Labels of different degrees do not sit on the same point.
- The panel states the preferred reading, the alternate reading, the invalidation, the next expected wave, and the measurements that changed the score.
- Hard rules, position rules, pins, alerts, the Strict profile, and higher-timeframe bias keep the behavior the current tests lock.

The attached reference is a multi-degree chart: a larger structure, intermediate waves, smaller labels inside those waves, and channel lines through the pivots. The fixtures in this plan are the checkable form of that reference. A live Quantower chart is the final check, in Q-10.

## Invariants

The invariants in `docs/implementation-plan.md` still hold. These also hold for every pull request in this plan.

1. `dotnet test ElliottWave.sln` passes before the pull request is opened. The pull request body records the test count.
2. A test named in `docs/rules.md` keeps its current assertions unless this plan names that test as one the pull request may change. The pull request body lists every test whose assertions changed, and the old and new expectation.
3. Hard-rule and position-rule fixtures keep the same valid or invalid result. A quality pull request does not make a failed impulse, diagonal, zigzag, flat, triangle, or combination valid.
4. `COUNT-3`, `COUNT-4`, `COUNT-5`, `DAY-1`, `DAY-2`, `DAY-5`, `DAY-8`, `DAY-9`, `DAY-11`, and `DAY-12` keep their current tests and their current results.
5. The same bars and the same settings still return the same primary and the same alternate.
6. A display change does not call `Analyze`. `DAY-10` grows only by the toggles a section adds.
7. The chart and the panel still paint a scene. They do not decide validity or rank.
8. No new pattern family, no NEoWave, no weight retune, no depth cap above 4, and no LuxAlgo port.
9. A lower degree is never relabeled as the requested anchor. The notice names the degree that was built.
10. Q-01 lands first and changes no counting or drawing behavior. Later pull requests may change a Q-01 lock only when their section says so.

## Selection constant

`CoverageScoreFloor` is 40. It is a product constant, not a guideline weight. It lives in `docs/rules.md` from Q-02. A later pull request changes it only by editing `rules.md` first, and only with a fixture that shows the current floor picks the wrong count.

## Fixtures

These series are point bars: each price is one bar, open high low and close equal, one minute apart, starting at `2026-06-01T14:00:00Z`. ATR length 3 and ATR multiple 0.05 are the analysis settings unless a section says otherwise. Depth and anchor are named by the test.

**NestedImpulse** is the existing series in `NestedDegreeTests`:

`100, 130, 110, 170, 140, 190, 170, 180, 150, 180, 160, 250, 200, 300, 270, 285, 240, 280, 250, 360, 310, 400`

On current `main`, depth 3, anchor Minute, the primary is a Minuette zigzag from bar 8 to bar 21, score 74.45. A Minuette impulse from bar 0 to bar 21 exists, score 48.67 after guidelines, with five children and no grandchildren. The alternate is a double zigzag.

**CleanImpulse** is `100, 120, 110, 160, 145, 175`. On current `main`, depth 1, the primary is a zigzag and the alternate is an impulse. `Analyzer_reads_a_clean_impulse_from_bars` locks that result today.

**DeclineThenCorrection** is:

`400, 340, 370, 280, 310, 240, 280, 255, 300`

Bars 0 through 5 are a bearish impulse: wave 2 ends at 370, wave 3 at 280, wave 4 at 310, wave 5 at 240. Bars 5 through 8 are a bullish zigzag: A at 280, B at 255, C at 300. The impulse ends before the latest swing. The zigzag ends on the latest swing.

**GapImpulse** is CleanImpulse with a two-day gap between bar 2 and bar 3. Channel prices stay the index-based prices. The drawn line is what Q-06 changes.

**SuffixZigzag** is the series in `Textbook_zigzag_outranks_a_weak_impulse_on_the_same_end` and `Pr03_zigzag_still_counts`:

`90, 120, 100, 150, 125, 175`

## Order

Q-01, then Q-02, Q-03, Q-04, Q-05, Q-06, Q-07, Q-08, Q-09, Q-10. Do not start a pull request before its dependency is merged. Do not combine two of these pull requests to save a review.

Branch name: `cursor/q-0N-short-name-7b96`. The pull request title is the heading below, without the section number. The body starts with the pull request id, then copies that section's goal, in-scope list, and out-of-scope list, and ends with the done-when checks marked pass or fail.

---

## Q-01 — Quality locks

Depends on `main` at `fb2b824` or later.

Goal: record the current primary count on the quality fixtures, so a later pull request cannot change that count by accident.

In scope:

- Add `tests/ElliottWave.Core.Tests/QualityLockTests.cs`.
- `Nested_impulse_primary_is_locked` analyzes NestedImpulse at depth 3, anchor Minute, ATR 3 and 0.05. It asserts the primary family, degree, origin bar, end bar, and that the primary has children. It asserts the alternate family. It does not assert the score.
- `Clean_impulse_depth_one_primary_is_locked` analyzes CleanImpulse at depth 1 and asserts the primary family and the alternate family. This duplicates the family assertions already in `Analyzer_reads_a_clean_impulse_from_bars` on purpose: Q-02 must change both, and a missed edit fails the suite.
- `Decline_then_correction_primary_is_locked` analyzes DeclineThenCorrection at depth 1 and records the primary family, origin bar, and end bar that `main` returns. The test asserts those recorded values. The pull request body prints them.
- `Suffix_zigzag_primary_is_locked` analyzes SuffixZigzag through the same scanners `Pr03_zigzag_still_counts` uses and asserts the primary family `main` returns.
- `Depth_three_fallback_still_labels_the_depth_one_count` calls the existing DAY-12 case and asserts the notice text is unchanged. It does not replace `Depth_three_falls_back_to_a_labeled_depth_one_count`.
- `Gap_channel_miss_is_locked` builds the base channel of the CleanImpulse impulse on GapImpulse and asserts the drawn miss at wave 2 is the miss `main` produces, within 0.01. The pull request body prints the miss. If the impulse is not in the returned count, the test builds the channel from `ImpulseScanner.Find` and says so in the body.
- Each lock test's name and the assertion Q-02 or a later pull request is allowed to change are listed in a comment on that test.
- No production code changes. No `rules.md` change. No README change.

Out of scope: any change to ranking, degree, swings, scene, panel, or settings.

Done when:

- `dotnet test` passes, and the new tests pass on the current engine.
- The pull request body prints the locked primary family, degree, origin, and end for each fixture.
- `git diff main -- src` is empty.

Drift lock: a lock that fails is a bug in the test, not a reason to change the engine in this pull request.

---

## Q-02 — Coverage ranking

Depends on Q-01 merged.

Goal: when a valid motive count covers the move and ends on the latest swing, it stays primary over a corrective that is only its tail.

In scope:

- Add COUNT-6 to `docs/rules.md` with this text, status Planned until the tests below pass:

  COUNT-6. Among valid hypotheses that end on the same latest swing, a motive hypothesis ranks ahead of a corrective hypothesis when every pivot of the corrective is a pivot of the motive, the motive origin is earlier, and the motive normalized score is at least `CoverageScoreFloor` (40). Motive means impulse, contracting diagonal, or expanding diagonal. Corrective means every other family. If the motive score is below the floor, COUNT-1 decides. COUNT-6 does not prefer a hypothesis that ends before the latest swing. Ties after COUNT-6 still use the COUNT-1 tie breaks. The alternate is still the best structurally different hypothesis under COUNT-2, chosen after the primary.

- Amend the COUNT-1 row so it says COUNT-6 is applied first when both hypotheses end on the latest swing. The COUNT-1 test name stays `Primary_is_the_best_current_hypothesis`. That test uses hand-built pivots that are not a subset of each other, so its assertions stay.
- `PatternRank.Choose` applies COUNT-6. Both `Choose` overloads use it. Bias selection in `Choose` applies COUNT-6 inside the matching set and inside the opposite set. Bias still never deletes the opposite count.
- `Coverage_prefers_the_motive_that_contains_the_corrective` uses NestedImpulse at depth 3. COUNT-6 removes the Minuette zigzag from bar 8 to bar 21, because every one of its pivots is a pivot of the Minuette impulse from bar 0 to bar 21 and that impulse scores 48.67. The impulse does not become primary. A Minuette double zigzag from bar 0 to bar 21 scores 65.87, and its pivots include bars 3 and 4, which are not pivots of that impulse, so COUNT-6 does not rank the impulse ahead of it. COUNT-1 then selects that double zigzag. The alternate is structurally different from the primary. The Q-01 lock `Nested_impulse_primary_is_locked` is updated to the new family, origin, and end. The pull request body prints the impulse score and shows it is at least 40. The earlier sentence that named the impulse as the primary was wrong: COUNT-6 ranks a motive ahead of a corrective only when every pivot of that corrective is a pivot of the motive.
- `Clean_impulse_is_primary_when_it_covers_the_zigzag` uses CleanImpulse at depth 1. The covering impulse from bar 0 scores at least 40, so COUNT-6 removes the zigzag that is only its tail. The primary family is Impulse. On this fixture the impulse that wins starts at bar 2, because COUNT-6 does not rank one motive ahead of another motive. The pull request body prints the covering impulse score. `Analyzer_reads_a_clean_impulse_from_bars`, `Clean_impulse_depth_one_primary_is_locked`, `Textbook_zigzag_outranks_a_weak_impulse_on_the_same_end`, and `Pr03_zigzag_still_counts` change only if the covering impulse on that fixture scores at least 40. If a covering impulse scores below 40, those tests keep the zigzag primary, and the pull request body says so.
- `Weak_motive_below_the_floor_does_not_use_coverage` builds two hand-made patterns that end on the same swing, the motive containing the corrective's pivots, the motive score 39, the corrective score 70. The primary is the corrective.
- `Corrective_stays_primary_when_no_motive_covers_it` uses `100, 124, 108, 134` at depth 1. The analyzer candidate set, including phases, still contains motive hypotheses that end on the last swing. None of those motives covers the primary zigzag under COUNT-6: a covering motive must start earlier than the corrective, and the motives on this series start on the same bar as the zigzag or score below 40. The primary family is Zigzag. The earlier sentence that the series has only a zigzag was wrong, because phase hypotheses are part of the analyzer set.
- `Decline_then_correction_keeps_the_latest_corrective` analyzes DeclineThenCorrection at depth 1. The primary still ends on the last bar. COUNT-6 does not pull the earlier impulse forward, because that impulse does not end on the latest swing. Update the Q-01 lock only if the family or end bar changes. The expected end bar is the last bar.
- `CoverageScoreFloor` is written in `rules.md` next to the search limits.
- DAY-12 stays. A nested count that exists is still preferred to the depth 1 fallback. After COUNT-6, that nested count is the coverage winner when COUNT-6 applies.

Out of scope: swing detection, degree notices, context labels, channels, targets, panel text, weights, the 64-swing cap.

Files: `docs/rules.md`, `docs/quality-plan.md` only if a fixture expectation in this section is wrong, `src/ElliottWave.Core/Search/PatternRank.cs`, the tests named above.

Done when:

- The tests in this section pass.
- `Primary_is_the_best_current_hypothesis`, `Alternate_is_structurally_different`, `Failed_hard_rule_is_absent`, `Bias_off_keeps_the_opposite_count`, and `Depth_three_falls_back_to_a_labeled_depth_one_count` pass with their current assertions.
- Every hard-rule test still passes.
- COUNT-6 reads Implemented.

Drift lock: do not raise or lower `CoverageScoreFloor` to make one fixture pass. Do not change a guideline weight. Do not make an invalid impulse valid so that coverage can select it.

---

## Q-03 — Degree that was built

Depends on Q-02 merged.

Goal: the chart names the degree the search built, and says when that degree is below the anchor.

In scope:

- Add DEG-6 to `docs/rules.md`:

  DEG-6. The requested anchor is the degree of the top pattern when the nested search assembles that degree. When the search returns a count whose top degree is lower than the anchor, the chart keeps that lower degree and its glyphs. The notice says the anchor was not assembled and names the degree shown. The engine does not relabel the lower degree as the anchor. DAY-12 still applies only when the nested search returns no count.

- NestedImpulse at depth 3 currently returns Minuette patterns, including the double zigzag Q-02 selects. After Q-02 the primary degree is whatever Q-02 left. Q-03 does not change the primary pivots or family. It adds the notice when that degree is not Minute.
- `Anchor_miss_keeps_the_built_degree` asserts the primary degree is the degree on the pattern, the glyphs match that degree, and the notice contains `Anchor Minute was not assembled` and the shown degree name.
- `Anchor_hit_has_no_degree_notice` uses a fixture that does assemble the anchor. If no existing fixture assembles Minute at depth 3, the test uses depth 1, where the anchor is assigned directly, and asserts the notice does not contain `was not assembled`.
- The status line already prints `Counts.Notice`. No new status path. The indicator change is only whatever is required for the notice to appear. If the notice already flows through `Counts.Notice`, the indicator is unchanged.
- `Nested_depth_three_count_is_not_replaced_by_depth_one` still passes: the primary still has children, and the notice still does not say the depth 1 count is shown.

Out of scope: changing which pattern is primary, multi-scale swings, painting context, channels.

Done when DEG-6 reads Implemented, the NestedImpulse primary family and pivots match the Q-02 result, and DAY-12 tests pass.

Drift lock: do not assign the anchor degree to a pattern the search built at a lower degree.

---

## Q-04 — Second swing scale

Depends on Q-03 merged.

Goal: a larger degree can use coarser swings while the smaller degree keeps the swings the current zigzag already finds.

In scope:

- Add SWG-1 to `docs/rules.md`:

  SWG-1. The analyzer builds a minor zigzag with the request ATR length and ATR multiple, and a major zigzag with the same ATR length and `AtrMultiple * 2.5`. Depth 1 uses the minor zigzag only. Depth above 1 uses minor swings for the bottom degree and major swings as candidate endpoints for the top degree. A confirmed swing on either scale keeps its bar time and price when later bars are appended. Each scale keeps at most 64 swings. The minor cap notice stays `Swing cap was hit.` The major cap notice is `Major swing cap was hit.` A pin is resolved on the minor swings, as DAY-8 already does.

- Add the major multiple `2.5` to the search-limits table in `rules.md`.
- Depth 1 results on CleanImpulse, NestedImpulse, DeclineThenCorrection, and SuffixZigzag stay the Q-02 results. The new scale is not consulted at depth 1.
- `Second_scale_does_not_change_depth_one` asserts those four depth 1 primaries.
- `Major_swing_is_stable_when_bars_are_appended` appends bars past the window and asserts the first confirmed major swing keeps its bar time and price.
- `Nested_wave_three_keeps_minor_children` takes DeclineThenCorrection, replaces the single wave-3 leg from 370 to 280 with the point bars `370, 340, 350, 310, 325, 280`, and analyzes at depth 2. On `main` before this pull request, that spliced series at depth 1 returns a BarrierTriangle from bar 5 to bar 12, not an impulse. At depth 2 the primary is a TripleZigzag from bar 4 to bar 12, with children. Ranking is not changed to force an impulse or to make the depth 2 family match depth 1. The test asserts the depth 1 BarrierTriangle, and asserts that the depth 2 primary ends on bar 12 and has children. Wave 3 of a primary impulse, when the primary is that impulse, has children. The spliced series does not return an impulse primary, so that child assertion does not apply. The earlier sentence that the depth 2 family stays the depth 1 family was wrong.
- `Session_sized_window_meets_the_time_budget` still finishes under 250 ms at depth 3. If it does not, the pull request reduces work inside the search. It does not raise the budget.
- The minor swing cap stays 64. This pull request does not keep swings the minor cap dropped, except that a major swing may sit on a bar the minor cap no longer holds. The notice says which cap was hit.

Out of scope: ranking changes, context drawing, channel geometry, a third scale, a user setting for the major multiple.

Done when SWG-1 reads Implemented, depth 1 locks from Q-02 still pass, and DAY-11 passes.

Drift lock: do not change `CoverageScoreFloor`, weights, or the minor ATR defaults. Do not drop the minor zigzag.

---

## Q-05 — Prior waves on the chart

Depends on Q-04 merged.

Goal: the completed waves that lead into the current count stay labeled, without changing the primary or the alternate.

In scope:

- Add DAY-13 to `docs/rules.md`:

  DAY-13. After the primary is chosen, the scene may draw one context pattern. The context pattern is the highest-scoring valid completed pattern whose end bar is the primary origin bar, whose degree is the primary degree or one degree higher, and that is structurally different from the primary. Context labels and context wave lines are drawn. Context fibs, channels, targets, and invalidation are not drawn. The primary invalidation stays the drawn invalidation. Hiding context does not change the primary or the alternate. `Show context` defaults to On. Toggling it does not call `Analyze`.

- `CountSet` gains the context pattern. `Analyze` fills it. `PatternRank.Choose` still returns the same primary and alternate as Q-04 for the same inputs.
- `SceneOptions` gains `ShowContext`, default false, so existing scene tests that count labels keep their counts. The indicator passes true when the setting is on.
- Add the setting `Show context`, default On, to the indicator and to the settings table in this file and in the README, in this pull request.
- DAY-10's test gains the context toggle: flipping it does not call `Analyze`.
- `Context_draws_the_completed_impulse_before_the_correction` analyzes DeclineThenCorrection at depth 1 with `ShowContext` true. The primary ends on the last bar. On this fixture the only completed pattern that ends at the primary origin is a Minute zigzag from bar 0 to bar 3, score 34.07. No impulse ends at that origin, so the context pattern is that zigzag. The scene contains the primary labels and the corrective glyphs of that zigzag. The drawn invalidation is the primary invalidation. The earlier sentence that named an impulse was wrong.
- `Context_off_matches_the_primary_scene` asserts that `ShowContext` false produces the same labels as the scene before this pull request, for CleanImpulse at depth 1.
- `Context_toggle_does_not_rescan` extends the DAY-10 cache test.
- Q-01 and Q-02 primary locks stay. This pull request does not update those locks.

Out of scope: ranking, swing scales, channel geometry, label stacking, panel narrative.

Done when DAY-13 reads Implemented, the DeclineThenCorrection scene shows both the correction labels and the preceding zigzag labels, and the primary locks still pass.

Drift lock: context is a drawing of a pattern the search already accepted. It is not a second ranking, and it does not replace the primary.

---

## Q-06 — Channels through the pivots

Depends on Q-05 merged.

Goal: a drawn channel passes through the pivots it was measured from, including when bar times are uneven.

In scope:

- Add DAY-14 to `docs/rules.md`:

  DAY-14. A channel is measured on bar index. The scene stores the bar index of each channel endpoint with the time and the price. The chart draws the line from the chart position of those bar indexes, so the line passes through the measured pivot even when the clock gap between bars is uneven. A channel whose child degree is visible is drawn when channels are shown. `Show channels` defaults to On.

- `ChartLine` gains the two bar indexes. Existing tests that read time and price stay valid. New assertions read the indexes.
- `SceneBuilder` copies the pivot bar index onto impulse lines and channel lines. The indicator uses the bar index to get the chart X when the index is present.
- `Gap_channel_passes_through_wave_two` uses GapImpulse. The base channel price at the wave-2 bar equals the wave-2 price, within `PriceMath.Epsilon`. The Q-01 miss lock is updated to a miss of 0.
- `Child_channels_are_drawn_when_channels_are_shown` uses the NestedImpulse primary from Q-02, `ShowChannels` true. That primary is a Minuette double zigzag. Its channel list is already the two child corrective channels, so the scene draws each of those channels once. The NestedImpulse alternate at the same settings is a Minuette zigzag whose children own channels the parent does not store. With `ShowChannels` true, that alternate scene contains more channel lines than the parent channel count alone. With `ShowChannels` false, both scenes contain no channel lines. The earlier sentence that the primary scene contains more channel lines than the parent count was wrong, because those child channels are already on the parent.
- `Show channels` default becomes On. README and the indicator default change in this pull request. Existing tests that pass `ShowChannels` explicitly stay unchanged.
- Triangle boundary lines use the same bar-index drawing.
- `Evidence_toggle_does_not_rescan` still passes.

Out of scope: ranking, context selection, label offsets, targets, panel text.

Done when DAY-14 reads Implemented, the gap miss is 0, and a hidden-channel scene still has no channel lines.

Drift lock: do not change how channel deviation is scored. The measurement stays on bar index. Only the drawing changes.

---

## Q-07 — Degree labels that do not overlap

Depends on Q-06 merged.

Goal: labels of different degrees at the same pivot can both be read.

In scope:

- Add DAY-15 to `docs/rules.md`:

  DAY-15. Each chart label carries a stack index. The top visible degree at a pivot has stack 0. Each lower degree at that same pivot and price has the next stack index. The chart offsets the label away from the pivot by the stack index times the font size. A label with stack 0 keeps the current offset. Hidden degrees do not take a stack index.

- `ChartLabel` gains `Stack`, default 0. Existing tests that read label text stay valid.
- `Nested_labels_at_one_pivot_have_different_stacks` builds the NestedImpulse primary scene with every degree the count contains visible. Any two labels with the same time and price have different stack values.
- `Hidden_degree_is_not_painted` still passes.
- The indicator applies the stack offset. No other paint change.

Out of scope: ranking, channels, context selection, panel text.

Done when DAY-15 reads Implemented and the nested scene has no two labels sharing time, price, and stack.

Drift lock: do not drop a child label to avoid an overlap. Stack it.

---

## Q-08 — Targets that stay near the count

Depends on Q-07 merged.

Goal: a target is a zone near the count, or the chart says there is no target zone.

In scope:

- Amend DAY-4 in `docs/rules.md`. Keep the cluster and triangle-thrust sentences. Replace the nearest-guideline sentence with:

  If neither a fib cluster nor a triangle thrust lies ahead of the count end, the chart marks the nearest guideline price level that lies ahead and whose distance from the count end is at most 4 times the latest ATR. If none exists, the scene draws no target. The status says `no target zone` when targets are shown and the scene has no target line. The status sentence already exists. This pull request makes the scene match it.

- `Targets_are_zones` keeps its cluster assertions.
- `Distant_guideline_is_not_a_target` builds a count whose only guideline level ahead is more than 4 ATR from the end. With targets shown, the scene has no target line.
- `Near_guideline_remains_a_target` builds a count whose nearest guideline level ahead is within 4 ATR. The scene has that target.
- The NestedImpulse primary, with targets shown, does not draw a target more than 4 ATR from the count end. The pull request body prints the target prices, or prints that no target was drawn.
- Latest ATR is the same ATR the analyzer already computes for the guideline pass. The scene builder receives it. It does not recompute a different ATR.

Out of scope: ranking, new fib ratios, changing cluster tolerance, panel layout.

Done when the amended DAY-4 test names pass, `Targets_are_zones` passes, and a target farther than 4 ATR is absent.

Drift lock: do not invent a target from a ratio the count did not store. Do not change fib weights.

---

## Q-09 — Reasoning a learner can follow

Depends on Q-08 merged.

Goal: the panel and the chart reasoning say why this count, what the alternate is, what price cancels the count, and what wave is expected next.

In scope:

- Add DAY-16 to `docs/rules.md`:

  DAY-16. The reasoning for the selected count contains four sentences, in this order: the preferred reading, the alternate reading or the statement that no diverse alternate exists, the invalidation price and rule, and the next expected wave. The preferred reading names degree, family, direction, and phase. The next expected wave is the wave after the current phase, or the statement that the pattern is complete and the next structure is a correction in the opposite direction for a motive count, or a motive wave in the direction of the larger trend for a completed corrective count. The panel shows these sentences and the existing rule rows. The panel does not recompute a score or a rule.

- Add `CountNarrative` in `ElliottWave.Core`. It reads `CountSet` and the selected slot. It does not call `Analyze`.
- `SceneBuilder.Describe` keeps its current first line and rule lines, and appends the four sentences when the scene is built from a `CountSet`. Callers that pass a single `Pattern` keep the current text, so existing `Describe` tests stay valid. The cache scene uses the `CountSet` path.
- The panel rows start with the four sentences, then the current checklist.
- `Narrative_names_primary_alternate_invalidation_and_next_wave` uses DeclineThenCorrection. The text contains the primary family, the alternate family or `No diverse alternate`, the invalidation price, and `next`.
- `Panel_matches_the_chart_narrative` feeds the same bars to the cache scene and to `PanelChecklist`. The four sentences match.
- `Panel_matches_the_indicator_result` still passes: same invalidation, same score, same rule ids. The earlier name `Reasoning_panel_matches_the_chart` is not a test in this repository.
- The panel renderer may wrap the longer text. It does not add a second analysis.

Out of scope: ranking, new rules, editing pivots from the panel, a lesson library, screenshots.

Done when DAY-16 reads Implemented, the panel and the chart show the same four sentences, and `Panel_matches_the_indicator_result` passes.

Drift lock: the narrative formats the count the analyzer already chose. It does not pick a different count to make the sentence cleaner.

---

## Q-10 — Live chart check

Depends on Q-09 merged.

Goal: the finished indicator is checked on a real chart, and any paint defect is fixed without changing the count rules.

In scope:

- Re-run `Session_sized_window_meets_the_time_budget`.
- Build the indicator and the panel with `-p:QuantowerBin` when a terminal is present. Record the Quantower version.
- Run this script on one liquid symbol, once on a one-minute chart and once on a daily chart. Write the symbol, the period, and what appeared into the pull request body:
  1. Add the indicator. A primary count shows within one bar close. The status names the degree that was drawn.
  2. The labels include the current count. If a completed wave ends at the current origin, its labels are visible while Show context is on.
  3. Switch to Alternate. A different count shows, or the chart says there is no diverse alternate.
  4. Channels are on by default and pass through the labeled pivots.
  5. Turn channels off. The pivots do not change.
  6. Turn Show context off. The current count stays, and the prior-wave labels leave.
  7. Open the panel. The four narrative sentences match the chart count.
  8. Price through the invalidation fires the alert once.
- If no Quantower terminal is available, the pull request body says so, and the script stays unmarked. The pull request does not claim the live chart passed.
- A paint defect found on the chart is fixed in this pull request only when the fix does not change primary, alternate, pivots, or scores. A counting defect returns to the pull request that owns that rule. This pull request does not add a pattern or a guideline.
- README states the finished defaults: Show channels On, Show context On, Show fibs Off, Show reasoning Off, Show targets Off.

Out of scope: new rules, weight changes, a backtester, broker orders.

Done when DAY-11 passes and the pull request body records either the completed script or the absence of a Quantower terminal.

Drift lock: a live-chart surprise is not fixed by relabeling a degree, by lowering `CoverageScoreFloor`, or by drawing a count that failed a hard rule.

---

## Settings this plan adds or changes

| Setting | Pull request | Default |
| --- | --- | --- |
| Show channels | Q-06 | On |
| Show context | Q-05 | On |

Every other setting keeps the default in `docs/implementation-plan.md`.

## Tests this plan may change

Only these existing tests may change assertions, and only in the pull request named:

| Test | Pull request | Allowed change |
| --- | --- | --- |
| `Nested_impulse_primary_is_locked` | Q-02, then Q-03 for the notice only | Primary family, origin, end, alternate family |
| `Clean_impulse_depth_one_primary_is_locked` | Q-02 | Primary and alternate family, only if the covering impulse scores at least 40 |
| `Analyzer_reads_a_clean_impulse_from_bars` | Q-02 | Same condition |
| `Textbook_zigzag_outranks_a_weak_impulse_on_the_same_end` | Q-02 | Same condition |
| `Pr03_zigzag_still_counts` | Q-02 | Same condition |
| `Decline_then_correction_primary_is_locked` | Q-02 | Only if the recorded primary changes. The end bar stays the last bar |
| `Suffix_zigzag_primary_is_locked` | Q-02 | Same condition as the suffix zigzag tests |
| `Selected_row_emphasizes_the_stored_fib` | Q-02 | The CleanImpulse primary after COUNT-6 is an impulse phase with no channel. The channel emphasis check uses the alternate, which still stores a channel. The fib emphasis assertions stay |
| `Gap_channel_miss_is_locked` | Q-06 | Miss becomes 0 |
| `Evidence_toggle_does_not_rescan` | Q-05 | Adds the context toggle. Existing toggle assertions stay |
| `Targets_are_zones` | Q-08 | Cluster assertions stay. A new case covers the 4 ATR cap |

Every other test keeps its current assertions.

# ELWAVE-quality plan

E-01 through E-22 in this file are the contract for raising the Quantower indicator to ELWAVE Pro’s analytical usefulness. Implement the pull requests in order. A pull request may do only what its section allows. If a section is wrong, edit this file in that pull request before changing code, and say why in the pull request body.

PR-01 through PR-14 in [implementation-plan.md](implementation-plan.md) are complete. Q-01 through Q-10 in [quality-plan.md](quality-plan.md) are complete. D-01 through D-09 in [drawing-plan.md](drawing-plan.md) are complete. L-01 through L-08 in [learner-plan.md](learner-plan.md) are complete. R-01 through R-06 in [readability-plan.md](readability-plan.md) are complete. Do not reopen a finished section in those files to do this work. This plan starts from `main` at `15710ce`, where `dotnet test ElliottWave.sln` passes 253 tests. `Session_sized_window_meets_the_time_budget` is a time budget. A single failure under load is re-run once. A second failure is a defect.

The rule catalog stays [rules.md](rules.md). A pull request that adds or amends a product rule, a search limit, or a product constant copies that text into `rules.md` in the same change, with status Planned until the named test passes, then Implemented. Guideline weights in the weights table do not change in this plan. A new product constant is not a guideline weight. It lives in the search-limits or product-constants section of `rules.md`.

The quality target is ELWAVE Pro’s chart reading: a nested count that covers the move, the other valid counts that still fit, consensus on trend and on price-and-time visit zones, and inspection of why a wave was accepted. The chart host stays Quantower. ELWAVE’s datafeed, studies, proprietary Modern patterns, NEoWave, order entry, and a rebuilt charting application stay out of scope.

## What finished means

A day trader adds **Elliott Wave** to a Quantower chart and gets:

- A preferred nested count that covers the move. On NestedImpulse at depth 3, that preferred count is the nested impulse from bar 0 to bar 21.
- Degrees that follow measured wave size, with the user anchor as a preference. Older structure remains available through degree scales. The last-64 minor cut is no longer the only history the search can see.
- A lattice of the valid counts that still matter, a summary by degree, and a chart that still labels one count at a time.
- Visit zones marked in price and in time. The selected count has its own zone. Consensus clusters come from the lattice. A zone is a likely window. It is not a promised arrival bar.
- A wave tree, the accepted and rejected families for a selected span, and an optional manual pivot check against the catalog.
- Hard rules, position rules, pins, alerts, the Strict profile, session windows, and higher-timeframe bias keep the behavior the current tests lock, except where a section in this plan names the change.

Pixel identity with ELWAVE is the wrong test. ELWAVE’s engine is unpublished. Disagreement on a shared chart is evidence to inspect.

## Invariants

The invariants in `docs/implementation-plan.md` and `docs/quality-plan.md` still hold. These also hold for every pull request in this plan.

1. `dotnet test ElliottWave.sln` passes before the pull request is opened. The pull request body records the test count.
2. A test named in `docs/rules.md` keeps its current assertions unless this plan names that test as one the pull request may change. The pull request body lists every test whose assertions changed, and the old and new expectation.
3. Hard-rule and position-rule fixtures keep the same valid or invalid result. A pull request in this plan does not make a failed impulse, diagonal, zigzag, flat, triangle, or combination valid.
4. `COUNT-3`, `COUNT-4`, `COUNT-5`, `DAY-1`, `DAY-2`, `DAY-5`, `DAY-6`, `DAY-8`, `DAY-9`, `DAY-10`, `DAY-11`, and `DAY-12` keep their current tests. A section that extends one of those rules names the new assertion. The old assertion stays unless that section says otherwise.
5. The same bars and the same settings still return the same primary and the same alternate. From E-13 on, they also return the same lattice, in the same order.
6. A display change does not call `Analyze`. `DAY-10` grows only by the toggles a section adds.
7. The chart and the panel still paint a stored result. They do not decide validity, rank, degree, cluster membership, or summary trend.
8. No new pattern family, no NEoWave, no ELWAVE Modern pattern, no guideline-weight retune, and no LuxAlgo port.
9. A lower degree is never silently relabeled as the requested anchor. The notice names the degree that was built. E-09 may show a measured degree, and when it does, the notice says the measured degree and the requested anchor.
10. Confirmed swings keep their bar time and price. ATR and the zigzag are not reseeded on a sliding window.
11. E-01 lands first and changes no counting or drawing behavior. Later pull requests may change an E-01 lock only when their section says so.
12. A search-limit, ranking-constant, or time-budget change starts in `docs/rules.md`. The pull request body prints the old value, the new value, and the fixture that required the change.
13. Scene locks that count NestedImpulse lines and labels may change only in the pull request that changes the NestedImpulse primary, and only to the new recorded scene. E-10 may add context lines and labels to those counts. E-09 may change degree glyphs and stacks if the measured degree differs. A later drawing pull request that does not change that primary, that degree, or that context leaves the new scene counts alone.
14. Target zones use stored fibs, stored duration ratios, stored triangle thrust, and lattice members already chosen. They do not invent a price or a bar that the catalog did not store.
15. `Show targets` stays Off by default through this plan. Turning visit zones on is a trader choice until E-22 records a live-chart reading.

## Product constants this plan adds

These are product constants. They are not guideline weights. E-01 writes the names. The pull request that first uses a constant writes the value into `rules.md` before the code uses it. A later pull request changes a value only by editing `rules.md` first, and only with a fixture that shows the current value picks the wrong reading or misses the stated budget.

| Constant | First used | Starting value | Role |
| --- | --- | --- | --- |
| `ChildScoreShare` | E-03 | 0.30 | Share of ranking score taken from the average child normalized score |
| `FrequencyPenalty` | E-05 | 4 | Ranking-only penalty on a rare family |
| `ScaleMultiple` | E-08 | 2.5 | ATR multiple from one swing scale to the next. This matches the current major-swing multiple |
| `MinSwingsForScale` | E-08 | 6 | A coarser scale is searched only while it still has this many swings |
| `LatticeCap` | E-13 | 12 | Maximum lattice members stored after ranking |
| `TimeClusterBars` | E-15 | 2 | Minimum time-cluster tolerance, in closed bars of the analyzed series |
| `VisitWindowPad` | E-07 | 1 | Extra closed bars added to the end of a developing time window. The window start stays the last confirmed pivot |

`CoverageScoreFloor` stays 40. This plan does not raise or lower it.

Rare families for `FrequencyPenalty` are TripleZigzag, ExpandingTriangle, ExpandingDiagonal, and TripleThree. Common families are every other catalog family.

## Fixtures

These series are point bars: each price is one bar, open high low and close equal, volume 1, one minute apart, starting at `2026-06-01T14:00:00Z`. ATR length 3 and ATR multiple 0.05 are the analysis settings unless a section says otherwise. Depth and anchor are named by the test. Volume 1 matters: GDE-14 is then in the denominator.

**NestedImpulse** is the existing series:

`100, 130, 110, 170, 140, 190, 170, 180, 150, 180, 160, 250, 200, 300, 270, 285, 240, 280, 250, 360, 310, 400`

On `main` at `15710ce`, depth 3, anchor Minute: the primary is a Minuette double zigzag from bar 0 to bar 21, score 65.87, pivots 0, 3, 4, 5, 8, 13, 16, 21. A nested Minuette impulse from bar 0 to bar 21 exists, score 48.67 after guidelines on volume-1 bars, with five children and pivots 0, 5, 8, 13, 16, 21. The same impulse scores 49.83 when volume is 0, because GDE-14 then leaves the denominator. This plan uses 48.67, the score on the volume-1 fixture bars. The alternate is a Minuette zigzag. The Intraday scene draws 13 impulse lines, 4 channel lines, 9 labels, and no invalidation line. The requested Minute degree is not assembled. The intended reading after E-04 is the nested impulse. E-01 locks the current reading. E-04 changes that lock.

**CleanImpulse** is `100, 120, 110, 160, 145, 175`. Depth 1 primary is an impulse.

**DeclineThenCorrection** is `400, 340, 370, 280, 310, 240, 280, 255, 300`. Depth 1 primary is a barrier triangle ending on the last bar.

**GapImpulse** is CleanImpulse with a two-day gap between bar 2 and bar 3.

**SuffixZigzag** is `90, 120, 100, 150, 125, 175`.

**LongSwing** is the DAY-11 synthetic 2,000-bar window already used by `Session_sized_window_meets_the_time_budget`. Bar `i` has price `100 + sin(i / 3.0) * 8 + (i % 17) * 0.15`. The request is ATR length 14, ATR multiple 1.5, window 2000, max swing step 5, depth 3, anchor Minute. E-01 records the swing count, the primary family, degree, origin, end, and elapsed milliseconds. Later search-limit pull requests reprint those values.

**RareSine** is the 400-bar drifting sine. Bar `i` has price `100 + sin(i / 4.0) * 6 + i * 0.05`, for `i` from 0 through 399. The request is `AnalysisRequest.Default`. E-01 records the primary family and score.

**Corpus readings** are added in E-01. Each corpus file stores the bars and an analyst reading written before the engine runs: family, degree, origin bar, end bar, invalidation, and next wave. NestedImpulse stays in the corpus with the current primary recorded as the baseline and the nested impulse recorded as the intended reading. The intended reading becomes the lock only in the pull request that section names.

## Order

E-01, then E-02, and so on through E-22. Do not start a pull request before its dependency is merged. Do not combine two of these pull requests to save a review.

Branch name: `cursor/e-0N-short-name-c768` while this agent suffix is in use. Later implementers use the branch suffix their environment requires. The pull request title is the heading below, without the section number. The body starts with the pull request id, then copies that section’s goal, in-scope list, and out-of-scope list, and ends with the done-when checks marked pass or fail.

---

## E-01 — Baseline locks, corpus, and CI

Depends on `main` at `15710ce` or later.

Goal: freeze the current readings, add the analyst corpus, and make the 253-test suite the merge gate. Counting and drawing stay as they are.

In scope:

- Add this plan to the repository if it is not already on `main`. Point `README.md` at it as the next contract. Leave the finished plans in place.
- Add `tests/ElliottWave.Core.Tests/ElwaveLockTests.cs`.
- `Nested_impulse_baseline_is_locked` analyzes NestedImpulse at depth 3, anchor Minute. It asserts family DoubleZigzag, degree Minuette, origin 0, end 21, pivots `0, 3, 4, 5, 8, 13, 16, 21`, children present, alternate family Zigzag. It does not assert the score. The existing `Nested_impulse_primary_is_locked` stays.
- `Long_swing_baseline_is_locked` runs LongSwing at depth 3 with default ATR. It records swing count, primary family, degree, origin, end, and whether the swing-cap notice is present. The pull request body prints those values. The test asserts the recorded family, origin, and end.
- `Rare_family_baseline_is_recorded` runs LongSwing and RareSine at the settings named in the fixtures section. It records the primary family and score. It does not fail if the family is a triangle or a diagonal. The pull request body prints family and score. Later ranking pull requests reprint them.
- Add `tests/corpus/` with NestedImpulse, CleanImpulse, DeclineThenCorrection, GapImpulse, and SuffixZigzag, each with a reading file. NestedImpulse’s reading file records both the baseline primary and the intended nested impulse. A test loads each file and asserts the baseline primary family, origin, and end.
- Add `.github/workflows/test.yml` that runs `dotnet test ElliottWave.sln` on pull requests and on `main`. The workflow does not need Quantower DLLs. The core tests are the gate.
- Write the product-constant names from the table above into `docs/rules.md` with value unset, status Planned. Do not use them in code.

Out of scope: ranking changes, scene changes, new settings, Quantower paint changes, guideline-weight edits.

Done when the new locks pass, the corpus files load, CI runs the suite, and NestedImpulse still returns the double zigzag.

Drift lock: E-01 does not “fix” NestedImpulse. A lock that already expects the intended impulse is a defect in this pull request.

---

## E-02 — Live proof of the current plugin

Depends on E-01 merged.

Goal: record whether the current indicator works on a real Quantower chart, before ranking changes.

In scope:

- Build the indicator and the panel with `-p:QuantowerBin` when a terminal is present. Record the Quantower version.
- Run this script on one liquid symbol, once on a one-minute chart and once on a daily chart. Write the symbol, the period, and what appeared into the pull request body:
  1. Add the indicator. A count, status, invalidation, and next-wave sentence appear after a bar close.
  2. Switch Primary and Alternate. Analyze is not required for the switch.
  3. Hover a wave label. The stored ratio appears and leaves with the pointer.
  4. Open the panel with matching symbol and period. Narrative, invalidation, and rule rows match the chart.
  5. Trade through invalidation with the alert on. The alert fires once, including on a tick.
  6. Higher-timeframe bias. The opposite count remains available.
  7. Turn Show targets on. The zone sits to the right of the latest bar. The pull request body records that this zone has no time window.
- If no Quantower terminal is available, the pull request body says so, and the script stays unmarked. The pull request does not claim the live chart passed.
- A paint defect found on the chart is fixed here only when the fix does not change primary, alternate, pivots, or scores. A counting defect is recorded and left for the pull request that owns that rule.

Out of scope: ranking, lattice, visit zones, new rules.

Done when the pull request body records either the completed script or the absence of a Quantower terminal.

Drift lock: a live-chart surprise is not fixed by relabeling a degree, by lowering `CoverageScoreFloor`, or by drawing a count that failed a hard rule.

---

## E-03 — Nested ranking includes child scores

Depends on E-02 merged.

Goal: a nested parent whose legs are well-formed ranks with those legs. The displayed guideline score stays the parent’s normalized score.

In scope:

- Add COUNT-7 to `docs/rules.md`, and amend COUNT-1 in the same change so that “highest normalized score” becomes “highest ranking score from COUNT-7”. Ties stay the COUNT-1 tie breaks.

  COUNT-7. Ranking score equals `(1 - ChildScoreShare) * parent normalized score + ChildScoreShare * average child normalized score`, when the pattern has children. A pattern with no children ranks on its normalized score. `ChildScoreShare` is 0.30. Ranking score is used by `PatternRank.TakeBest`, by nested beam retention, and by `PatternRank.Choose`. The panel and the chart still show the normalized score. Hard-rule validity is unchanged. A child that failed a required rule is handled by COUNT-3 as E-06 later tightens it. E-03 does not change `FailedHard`.

- Write `ChildScoreShare` 0.30 into the product-constants table.
- Store ranking score on the pattern, or compute it in one function used by every ranking call. Do not leave TakeBest on normalized score while Choose uses ranking score.
- `Nested_parent_ranking_includes_child_scores` builds two hand patterns with the same parent normalized score. The parent whose children score higher ranks ahead. The test asserts ranking order. It does not assert NestedImpulse’s primary.
- NestedImpulse at depth 3 is re-run. The pull request body prints the impulse ranking score, the double-zigzag ranking score, and the primary family. If the primary is still the double zigzag, that is an allowed result. E-04 owns the NestedImpulse primary.
- CleanImpulse, DeclineThenCorrection, and SuffixZigzag keep their current primary family, origin, and end.
- `Analysis_is_deterministic` still passes.
- COUNT-7 also applies at depth 1 when a combination already stores children. NestedImpulse at depth 1 changes from Impulse, origin 12, end 21, to the COUNT-7 primary recorded in the pull request body. `Second_scale_does_not_change_depth_one` updates only that NestedImpulse assertion. Depth 1 still builds no major swings. The CleanImpulse, DeclineThenCorrection, and SuffixZigzag assertions in that test stay.
- The coarse fixture in `Major_endpoints_still_assemble_when_the_minor_cap_drops_them` is re-run. If COUNT-7 changes its primary, the pull request body prints the old and new family, origin, and end. The test keeps the nested-count and no-fallback assertions, keeps the depth-2 major-endpoint assertions when they still hold, and replaces the depth-3 origin assertions with the new recorded family, origin, and end.

Out of scope: COUNT-6 amendment, frequency penalty, NestedImpulse scene rewrite, visit zones, weight changes.

Done when COUNT-7 reads Implemented, the hand fixture passes, and the quality fixtures named above keep their primaries unless NestedImpulse itself flipped. If NestedImpulse flipped, E-03 updates the NestedImpulse locks and the scene locks to the new recorded scene, and the pull request body says the child-score term was sufficient. E-04 then becomes a coverage-rule clarification that must keep that impulse primary.

Drift lock: do not raise `ChildScoreShare` to force NestedImpulse. Do not change a guideline weight. Do not change the displayed normalized score formula.

---

## E-04 — Coverage prefers a nested motive on the same span

Depends on E-03 merged.

Goal: NestedImpulse leads with the nested impulse. A completed motive that ends before the latest swing still yields to the later correction.

In scope:

- Amend COUNT-6 in `docs/rules.md` to this text:

  COUNT-6. Among valid hypotheses that end on the same latest swing, a motive hypothesis ranks ahead of a corrective hypothesis when the motive end bar equals the corrective end bar, the motive normalized score is at least `CoverageScoreFloor` (40), and one of these holds: the motive origin is earlier than the corrective origin and every pivot of the corrective is a pivot of the motive, or the motive has children and the corrective origin bar equals the motive origin bar and the corrective end bar equals the motive end bar. When that second clause covers a corrective, the same motive also ranks ahead of every other corrective that ends on that latest swing and starts at or after the motive origin. Motive means impulse, contracting diagonal, or expanding diagonal. Corrective means every other family. If the motive score is below the floor, COUNT-1 decides. COUNT-6 does not prefer a hypothesis that ends before the latest swing. Ties after COUNT-6 still use the COUNT-1 tie breaks. The alternate is still the best structurally different hypothesis under COUNT-2, chosen after the primary. Ranking comparisons that COUNT-1 makes after COUNT-6 use the COUNT-7 ranking score.

- `Coverage_prefers_the_motive_that_contains_the_corrective` keeps the NestedImpulse series. After this change the primary family is Impulse, origin 0, end 21, children present. The test still asserts the covering impulse score is at least 40. The pull request body prints that score and the ranking score.
- Update `Nested_impulse_primary_is_locked`, `Nested_impulse_baseline_is_locked`, `Anchor_miss_keeps_the_built_degree`, `Coverage_prefers_the_motive_that_contains_the_corrective`, `Corpus_baseline_primary_is_locked`, and the NestedImpulse corpus baseline to the impulse primary. DEG-6 still holds: if the built degree is not Minute, the notice still says the anchor was not assembled. E-04 does not relabel Minuette as Minute. The analyzed impulse invalidation is the recorded price, which replaces the earlier corpus note of 100.
- Record the new NestedImpulse Intraday scene: impulse-line count, channel-line count, label count, invalidation presence, line keys, and label stacks. Update `Nested_impulse_scene_is_locked`, `Nested_impulse_default_scene_stays_locked`, `Nested_impulse_scene_stays_locked`, `Nested_impulse_label_stacks_are_locked`, `Impulse_lines_carry_the_pattern_degree`, `Child_channel_lines_carry_the_child_degree`, `Labels_carry_the_pivot_bar`, `Top_channel_degree_draws_the_shown_count_only`, `All_visible_channel_degree_draws_child_channels`, and `Hover_child_wave_selects_the_child_fib` only as far as the new primary requires. The pull request body prints the new counts and keys.
- `Clean_impulse_is_primary_when_it_covers_the_zigzag` stays Impulse.
- `Decline_then_correction_keeps_the_latest_corrective` still ends on the last bar. The family stays the recorded family unless the new primary is still a corrective that ends on bar 8. The pull request body prints family, origin, and end.
- `Corrective_stays_primary_when_no_motive_covers_it` stays Zigzag.
- `Weak_motive_below_the_floor_does_not_use_coverage` stays Zigzag.
- `Textbook_zigzag_outranks_a_weak_impulse_on_the_same_end` and `Pr03_zigzag_still_counts` keep their current primary unless a covering nested motive on that fixture scores at least 40. The pull request body says which case occurred.
- DAY-12 still prefers a nested count the search returned.

Out of scope: frequency penalty, degree-from-size, swing-cap raise, visit zones, weight changes, making an invalid impulse valid.

Done when NestedImpulse primary is the nested impulse from bar 0 to bar 21, DeclineThenCorrection still ends on the last bar, hard-rule fixtures keep their valid or invalid result, and DAY-11 still holds.

Drift lock: do not change `CoverageScoreFloor`. Do not change `ChildScoreShare`. Do not drop the pivot-subset clause. Do not let COUNT-6 pull forward a motive that ends before the latest swing.

---

## E-05 — Rare-family ranking penalty

Depends on E-04 merged.

Goal: a normalized score of 100 on a rare family does not win by default against a common family that also ends on the latest swing.

In scope:

- Add COUNT-8 to `docs/rules.md`:

  COUNT-8. After COUNT-7, a rare family subtracts `FrequencyPenalty` from its ranking score. Rare families are TripleZigzag, ExpandingTriangle, ExpandingDiagonal, and TripleThree. The penalty applies to ranking only. The displayed normalized score is unchanged. COUNT-6 still runs first when it applies. A rare family can still be primary when it is the only valid current hypothesis, or when its ranking score after the penalty still leads.

- Write `FrequencyPenalty` 4 into the product-constants table.
- `Rare_family_penalty_changes_ranking_only` uses two hand patterns that end on the same latest swing: a rare family at ranking score 50 and a common family at ranking score 47. After the penalty the common family is primary. The rare family’s normalized score stays 50.
- Re-run the E-01 rare-family baseline series. The pull request body reprints family and score. If the primary family changes, the body says so. CleanImpulse stays Impulse. NestedImpulse stays the E-04 impulse. DeclineThenCorrection still ends on the last bar.
- If the E-01 baseline never produced a rare-family primary, COUNT-8 still lands. The hand fixture is the lock.
- COUNT-1 still named the COUNT-7 ranking score as the primary comparison, and COUNT-6 still said ranking comparisons after coverage use the COUNT-7 ranking score. Those two sentences now name the ranking score after COUNT-7 and COUNT-8, so the catalog does not rank on the score before the rare-family penalty. The COUNT-7 formula itself does not change.
- The coarse fixture in `Major_endpoints_still_assemble_when_the_minor_cap_drops_them` is re-run. COUNT-8 can change its depth-3 primary because that primary was TripleZigzag. The test keeps the nested-count and no-fallback assertions, keeps the depth-2 major-endpoint assertions, and replaces the depth-3 family, origin, and end with the new recorded values. The pull request body prints the old and new family, origin, and end. This amendment is required because the E-03 lock recorded a rare-family primary, and E-05 is the pull request that penalizes that family.

Out of scope: guideline-weight changes, dropping a rare family from the catalog, Strict-profile changes.

Done when COUNT-8 reads Implemented, the hand fixture passes, and the named quality fixtures keep the primaries E-04 left, except where the pull request body records a rare-family change on the baseline series.

Drift lock: do not raise `FrequencyPenalty` to force a fixture. Do not add Impulse or Zigzag to the rare list. Do not subtract the penalty from the displayed score.

---

## E-06 — Ranking holes

Depends on E-05 merged.

Goal: close the ranking holes that can admit an illegal nested count, ignore a diagonal’s direction, or rank a helper path on the old raw score.

In scope:

- COUNT-3 amendment: a parent fails ranking when any descendant fails a required rule. `Failed_hard_rule_is_absent` gains a nested case: a parent whose child has a required fail is absent from primary and alternate.
- `Trend.Of` treats a contracting diagonal and an expanding diagonal as motive. A bullish diagonal implies Up. A bearish diagonal implies Down. Add `Diagonal_implies_its_own_direction`. Bias tests that used a diagonal as neutral change only if they asserted Neutral. The pull request body lists them.
- `ImpulseScanner.Select` ranks through `PatternRank.Choose`. Tests that call `Select` keep their current primary unless the raw-score path was the only reason for that primary. The pull request body lists every `Select` test whose primary changed, with old and new family.
- Add `Nested_impulse_keeps_the_built_degree_notice`. After E-04, NestedImpulse may still miss Minute. The test asserts the notice still names the built degree when the built degree is not the anchor. E-09 owns assembling Minute.
- Bias still never deletes the opposite count. `Bias_off_keeps_the_opposite_count` stays.

Out of scope: swing scales, lattice, visit zones, depth-cap raise.

Done when the nested hard-fail fixture is absent from the chosen counts, a diagonal has a direction, `Select` uses `PatternRank`, and NestedImpulse remains the E-04 impulse.

Drift lock: do not treat a triangle or a combination as directional. Do not let bias delete a valid opposite count.

---

## E-07 — Selected-count visit zones in price and time

Depends on E-06 merged.

Goal: a day trader can mark the area the selected count is likely to visit, in price and in time. Consensus clusters wait for the lattice.

In scope:

- Amend DAY-4 and add DAY-27 to `docs/rules.md`:

  DAY-4. Targets are zones. A fib cluster is one zone. A triangle thrust is the zone in TRI-8. If neither a fib cluster nor a triangle thrust lies ahead of the count end, the chart marks the nearest guideline price level that lies ahead and whose distance from the count end is at most 4 times the latest ATR. If none exists, the scene draws no target. The status says `no target zone` when targets are shown and the scene has no target line. The price zone is the selected count’s stored prices. E-07 adds the time window in DAY-27. The chart draws the zone across that window when a window exists. When no duration ratio can be projected, the chart still draws the price zone to the right of the latest bar, as it does on `main`.

  DAY-27. A visit zone is a price low, a price high, a start time, and an end time. The price bounds are the DAY-4 zone. The time window uses closed bars of the series the analyzer received, so DAY-6 still applies. For an impulse or a diagonal, the projected duration of the active motive leg uses the stored GDE-13 ratios 0.618, 1, and 1.618 against the duration of wave 1, or against wave 3 when wave 1’s duration is not yet a completed leg the phase can measure. For a zigzag, flat, or combination, the projected duration of the active actionary leg uses the stored Time of A and C ratios, or the stored duration of the previous actionary leg of that combination, against the ratios 0.618, 1, and 1.618 only when those ratios are already stored on the count. For a triangle, the window runs from the latest confirmed pivot through the bar count of the longest completed triangle leg. The window start is the last confirmed pivot of the selected count. The window end is the start plus the longest projected duration, plus `VisitWindowPad` while the end pivot is developing. `VisitWindowPad` is not added to the start. When the count stores no duration that DAY-27 can project, the chart draws the DAY-4 price zone to the right of the latest bar. The label names the price bounds and the start and end bar times. The zone is a likely window. Hover on the developing end shows the same stored zone. `Show targets` stays Off. Toggling it does not call `Analyze`.

- Write `VisitWindowPad` 1 into the product-constants table.
- Extend `ChartLine` with optional end time already present as `Time2`. `SceneBuilder.Zone` sets `Time1` to the window start and `Time2` to the window end. `DrawTarget` converts those times with `GetChartX` and draws a rectangle from the price low to the price high across that time span. When `Time2` equals `Time1`, paint keeps the current right-edge band.
- `Targets_are_zones` keeps the cluster price assertions. It adds that a count with stored duration ratios produces `Time2` after `Time1`.
- `Visit_zone_uses_stored_duration_ratios` uses CleanImpulse or a hand impulse with known bar durations. The test asserts the window uses 0.618, 1, and 1.618 of the measured leg, in bars of that series. It asserts the prices match DAY-4.
- `Visit_zone_widens_while_developing` asserts a developing end adds `VisitWindowPad`.
- `Session_window_does_not_change_a_rule` still passes. A new assertion: the visit window’s bar count uses the session-filtered series.
- `Nested_primary_target_stays_within_four_atr` still holds on the E-04 NestedImpulse primary.
- `Hover_explanation_names_the_stored_ratio` stays. Hover on the developing end draws the visit zone when the pointer is there. Show targets stays Off.
- `Evidence_toggle_does_not_rescan` adds no new analysis call. Show targets remains a scene toggle.
- README reading steps say the visit zone is a likely price-and-time window, and that Show targets stays Off until a zone needs to stay on the chart.

Out of scope: lattice clusters, summary, changing the 4 ATR cap, turning Show targets On by default, inventing ratios other than the stored GDE-13 and Time of A and C ratios.

Done when DAY-4 and DAY-27 read Implemented, a stored-ratio fixture draws a time-bounded zone, a count with no projectable duration still draws the right-edge price zone, and NestedImpulse primary stays the E-04 impulse.

Drift lock: do not add a time ratio the catalog does not store. Do not draw a single arrival bar. Do not use wall-clock minutes across a session gap. Do not compute a target in the indicator that the scene did not store.

---

## E-08 — Degree scales replace the last-64 cut

Depends on E-07 merged.

Goal: older swings remain available on coarser scales. The minor zigzag stays. A confirmed swing still keeps its time and price.

In scope:

- Amend SWG-1, the search-limits section, and DAY-8. SWG-1 keeps the minor zigzag and replaces the single major zigzag with the scale list: scale 0 is the request ATR multiple, and each further scale multiplies the ATR multiple by `ScaleMultiple` 2.5 while that scale still has at least `MinSwingsForScale` 6 swings. Depth 1 uses scale 0 only. Depth above 1 uses scale 0 for the bottom degree and scale 1 for the top degree, which is the major zigzag this section replaces. A further coarser scale is searched when it still holds a swing older than the scale-0 cap, so that older swing can be an endpoint. Requiring the coarsest scale on every short series changed the depth-2 primary of the spliced wave-3 fixture from TripleZigzag to BarrierTriangle, and this section keeps short-fixture primaries. Replace “the live search keeps the last 64 swings” with: each swing scale keeps at most 64 swings of that scale. A pin resolves on scale 0. When a scale is truncated to 64, the notice names that scale. `Search_keeps_the_last_64_swings` becomes a per-scale cap test. The old assertion that a 70-swing series keeps bars 6 through 69 stays for scale 0. `Second_scale_does_not_change_depth_one` still holds.
- Write `ScaleMultiple` and `MinSwingsForScale` into `rules.md`.
- LongSwing is re-run. The pull request body prints swing counts per scale, primary family, degree, origin, end, and elapsed time. A swing older than the last 64 minor swings can appear as an endpoint of a coarser-scale count. Add `Long_series_keeps_a_swing_before_the_minor_cap`.
- Pins older than the scale-0 cap still report outside the cap, unless a coarser scale still contains that swing and the request depth is above 1. If that behavior changes, amend DAY-8 in the same pull request and add the fixture.
- DAY-1 still holds: a confirmed swing does not move.
- DAY-11 is re-run. If 250 ms fails twice, stop and record the measured time. Do not raise beam width in this pull request. A budget change is a `rules.md` edit with the measured time.
- NestedImpulse, CleanImpulse, and DeclineThenCorrection keep the primaries E-06 left. Those series are shorter than the cap.
- Depth 1 results stay the depth 1 results. Coarser scales are not consulted at depth 1.

Out of scope: degree-from-size, depth above 4, lattice, log scale.

Done when a long series can use a swing the old minor cap dropped, the per-scale cap notice exists, short fixtures keep their primaries, and DAY-11 holds or the catalog records a new budget.

Drift lock: do not drop the minor zigzag. Do not change the minor ATR defaults. Do not change `CoverageScoreFloor` or guideline weights. Do not raise the per-scale cap above 64 in this pull request.

---

## E-09 — Degree follows measured wave size

Depends on E-08 merged.

Goal: degree follows the percent travel of the trending legs. The user anchor is a preference and a label starting point.

In scope:

- Amend DEG-1 and DEG-6:

  DEG-1. Degree is relative. The user anchors one degree. The engine measures the top pattern’s degree from the percent travel of its trending legs, using the bands written in `rules.md` in this pull request. The measured degree is the degree shown. Children walk down the orthodox list from that measured degree. The anchor remains the requested preference.

  DEG-6. When the measured degree differs from the requested anchor, the chart shows the measured degree and its glyphs. The notice says the measured degree and the requested anchor. The engine does not silently paint the anchor’s glyphs on a different measured degree. DAY-12 still applies only when the nested search returns no count.

- Write the percent-travel bands into `rules.md` before coding. The bands must be monotone: a larger percent travel maps to a degree that is the same or larger. Intraday fixtures may still measure as Minuette or Minute. The pull request body prints NestedImpulse’s measured percent and degree.
- Glyphs still come from the catalog table.
- `Degree_is_relative_to_the_anchor` changes to the new DEG-1 assertions. The pull request body prints the old and new expectation.
- `Anchor_miss_keeps_the_built_degree` changes to the new notice text. NestedImpulse primary family, origin, and end stay the E-04 impulse. If the measured degree differs from the E-04 degree, E-09 updates the NestedImpulse scene, label-stack, and degree-carrying locks to the new recorded glyphs, and the pull request body prints the old and new degree.
- Add `Measured_degree_follows_percent_travel` with two series of the same shape, one with small percent legs and one with percent legs ten times larger. The larger series measures at least one degree higher.
- Visible-degree settings still hide paint only. DEG-3 stays.
- Linear price remains the measurement scale in this pull request. E-12 adds log.

Out of scope: lattice, visit-zone math, depth-cap raise, log scale.

Done when DEG-1 and DEG-6 read with the new text, the two-scale fixture separates degrees, NestedImpulse stays the nested impulse, and glyphs match the shown degree.

Drift lock: do not assign degree from bar count alone. Do not keep the requested anchor’s glyphs when the measured degree differs. Do not retune fib weights to move a degree.

---

## E-10 — Context chain behind the current count

Depends on E-09 merged.

Goal: completed structure behind the current count stays labeled, at the degrees the scales produced. The current count stays the trading count.

In scope:

- Amend DAY-13. After the primary is chosen, the scene may draw a chain of completed context patterns that cover the searched history, each ending at the next pattern’s origin, at the primary degree or one degree higher. Context labels and context wave lines are drawn in the existing context style. Context fibs, channels, targets, and invalidation stay undrawn. The primary invalidation stays the drawn invalidation. Hiding context does not change the primary or the alternate. `Show context` stays On. Toggling it does not call `Analyze`.
- The chain is stored on `CountSet`. The chart does not search for context.
- `Context_draws_the_completed_impulse_before_the_correction` still finds the DeclineThenCorrection context impulse. The test may also assert that further completed patterns behind that impulse appear when the search built them.
- NestedImpulse Intraday scene counts may change only by added context lines and labels. Current-count line keys stay the E-04 keys. The pull request body prints the new context counts.
- DAY-17 context alpha 110 stays.

Out of scope: drawing every lattice count at once, context targets, changing the primary.

Done when DAY-13 reads with the chain text, DeclineThenCorrection still shows the prior impulse, and hiding context leaves the primary unchanged.

Drift lock: do not paint context channels, context targets, or context invalidation. Do not let context replace the primary.

---

## E-11 — Depth budget and deepen one wave

Depends on E-10 merged.

Goal: raise nesting only with a measured budget, and let an expert deepen one selected wave.

In scope:

- Re-run DAY-11 on 2,000 bars and add a 5,000-bar timing fixture at depth 3 and depth 4. Print elapsed milliseconds. Depth 4 stays the default cap unless both fixtures finish inside the catalog budget.
- If, and only if, depth 4 on 5,000 bars finishes inside the budget, DEG-5 may rise to 5. The `rules.md` edit happens first. `Search_depth_is_capped_at_four` is renamed only if the cap changes, and the pull request body says so. If the budget fails, the cap stays 4.
- Add an expert action `Deepen selected wave`. It rescoring-searches one selected parent one degree deeper, stores the deeper children on that count, and does not deepen the whole chart on every bar close. The action is an analysis request change, so it may call `Analyze`. Display toggles still do not.
- Beam width stays 8 unless a `rules.md` edit and a fixture show the current beam drops the E-04 NestedImpulse impulse. This pull request does not raise beam width to chase speed.

Out of scope: 14-degree marketing depth, lattice, screener.

Done when the timing fixtures are printed, the cap is either still 4 or raised with a catalog edit, and deepening one wave does not change an unrelated count’s pivots.

Drift lock: do not raise depth, beam, and scale count in one unmeasured step. Do not deepen the whole chart on every bar close.

---

## E-12 — Log-price measurement

Depends on E-11 merged.

Goal: long histories can measure wave length, retracement, and extension on a log scale. Linear stays the default.

In scope:

- Add request flag `LogScale`, default false. Add an indicator setting `Log scale`, default Off. Changing it calls `Analyze`, because it changes measurement.
- Hard rules that are about order and overlap stay price-order rules. IMP-4 still uses wick price territory. Fib guidelines GDE-5 through GDE-8, GDE-17, GDE-18, GDE-21, and GDE-22 use log length when the flag is on. Percent-shortest IMP-3 stays a percent rule.
- Add `Log_scale_equates_equal_percent_moves`. A move from 50 to 100 and a later move from 500 to 1000 produce the same log length. Linear length differs. The test asserts that.
- Linear fixtures keep their current valid or invalid hard-rule results. Guideline scores on linear fixtures stay the linear scores.
- The chart stays on Quantower’s price axis. Analysis scale is the part that must match. The status names Log when the flag is on.
- DAY-11 is re-run with log off. Log on is timed and printed. It does not have to beat the linear budget, and it must finish.

Out of scope: changing Quantower’s axis, log spirals, defaulting log on for intraday.

Done when the flag defaults off, the equal-percent fixture passes, and linear NestedImpulse stays the nested impulse.

Drift lock: do not turn log on by default. Do not measure overlap on log values. Do not change linear fixture hard-rule results.

---

## E-13 — Count lattice

Depends on E-12 merged.

Goal: keep the valid counts that still matter. Primary and alternate stay the preferred and the structurally different reading.

In scope:

- Add COUNT-9:

  COUNT-9. After ranking, the result stores a lattice. The lattice contains the primary, the alternate when it exists, other valid hypotheses that end on the latest swing, and the best completed count at each assembled degree, up to `LatticeCap` 12. Each member stores a stable id, family, degree, ranking score, normalized score, invalidation, next wave, and implied trend. The stable id is family, degree, origin bar, end bar, and pivot bars. Primary remains COUNT-1 after COUNT-6, COUNT-7, and COUNT-8. Alternate remains COUNT-2. Switching the shown count reads the cached lattice and does not call `Analyze`. The same bars and the same settings return the same lattice order.

- Write `LatticeCap` 12 into `rules.md`.
- Extend `CountSet` with the lattice. `Choose` for Primary and Alternate stays. Add lookup by lattice id.
- `Lattice_keeps_more_than_two_counts` uses NestedImpulse at depth 3. The test asserts the lattice count is greater than 2 when the search found more than two valid hypotheses, and that primary and alternate ids are in the lattice.
- `Analysis_is_deterministic` also asserts lattice ids and order.
- Bias still reorders primary and alternate and never deletes the opposite count. The lattice still contains the opposite count when the search found it.
- Chart Count setting stays Primary and Alternate in this pull request. E-16 adds the picker.
- DAY-9 extends to lattice selection without rescan. The current primary/alternate assertion stays.

Out of scope: summary rows, cluster drawing, drawing every lattice count on the chart.

Done when COUNT-9 reads Implemented, NestedImpulse lattice has more than two members, primary is still the nested impulse, and switching counts does not rescan.

Drift lock: do not drop primary or alternate to make room in the cap. Do not let the chart invent a lattice member. Do not raise `LatticeCap` without a fixture.

---

## E-14 — Summary by degree

Depends on E-13 merged.

Goal: the panel reads consensus across the lattice, one row per assembled degree.

In scope:

- Add DAY-28:

  DAY-28. The panel adds one summary row per assembled degree in the lattice. Each row names the prevalent current wave, the share of lattice counts of that degree that agree, the consensus trend, the near target, the exit, and reward divided by risk. Trend is Up, Down, or Split. Split means neither Up nor Down has a majority of the directional counts of that degree. Neutral counts do not create a majority. The near target is the median DAY-4 price of lattice counts that share the consensus trend. The exit is the preferred count’s invalidation at that degree. Reward divided by risk is the distance from last price to that target, divided by the distance from last price to that exit, when both distances are finite and the risk distance is greater than zero. The panel formats stored lattice values. It does not rescore and does not call `Analyze`.

- Summary rows sit after the Series row and before the learner rows. Existing Narrative, Hard, Guideline, Channel, Invalidation, Limit, and Target rows keep their current text for the selected count.
- `Summary_trend_matches_the_lattice` builds a lattice with a known majority and asserts the row. A second case asserts Split.
- `Panel_learner_rows_follow_the_narrative` stays. The new rows use kind SummaryDegree, or another kind that does not rename the existing Summary row.
- Binding still does not call `Analyze`.

Out of scope: EASI as a separate product name, screener, chart summary drawing beyond the status line E-16 adds.

Done when DAY-28 reads Implemented, a majority fixture and a split fixture pass, and the selected-count checklist is unchanged.

Drift lock: do not compute trend in the panel from raw bars. Do not hide a Split row. Do not treat Neutral as Up or Down.

---

## E-15 — Consensus price and time clusters

Depends on E-14 merged.

Goal: draw where lattice counts agree, in price and in time. The selected count’s visit zone stays available.

In scope:

- Add DAY-29:

  DAY-29. Consensus clusters use lattice counts whose next wave points the same way. Price targets that fall within the GDE-12 tolerance, the greater of two ticks and 0.1 ATR, merge into one price cluster. Time windows that overlap or whose starts differ by at most the greater of `TimeClusterBars` and 0.1 times the median window length merge into one time cluster. A visit cluster is the overlap of a price cluster and a time cluster that came from the same direction. The chart draws one band per visit cluster, quieter than the selected count’s zone. A second, wider band may hold farther stored extensions. Cluster membership uses stored targets and stored windows only. The selected count’s DAY-27 zone stays available. `Show targets` gains modes Off, Selected, Clusters, and Both. Default stays Off. Changing the mode does not call `Analyze`. The status names the mode.

- Write `TimeClusterBars` 2 into `rules.md`.
- Scene lines for clusters use StrokeKind.Target with a cluster label, or a new stroke kind named in this pull request and painted quieter than the selected zone. Context still draws no targets.
- `Clusters_merge_within_tolerance` uses two hand lattice members whose targets differ by less than the GDE-12 tolerance, and two whose targets differ by more. The first pair is one cluster. The second pair is two.
- `Clusters_use_only_stored_targets` asserts every cluster price equals a stored lattice target or a stored cluster midpoint of stored targets.
- Selected-count DAY-27 tests still pass when the mode is Selected.
- NestedImpulse primary stays the nested impulse.
- Hover may name a cluster. It does not recompute one.

Out of scope: turning clusters on by default, drawing ELWAVE-style arcs, time clusters in a separate indicator pane.

Done when DAY-29 reads Implemented, the tolerance fixture passes, clusters use stored values, and Show targets still defaults Off.

Drift lock: do not invent a cluster price. Do not merge opposite directions into one cluster. Do not widen GDE-12 tolerance to force a merge.

---

## E-16 — Chart count picker and consensus status

Depends on E-15 merged.

Goal: the chart still labels one count, and the trader can pick any lattice member. The status says whether the lattice agrees.

In scope:

- Amend DAY-9 and DAY-20. The Count setting lists Preferred, Alternate, then the other lattice members, named by degree, family, and normalized score. Preferred is the primary. Switching reads the cache and does not call `Analyze`. The status line adds consensus trend and whether the lattice agrees at the shown degree. Agreement means the DAY-28 row is not Split.
- Primary and Alternate remain the first two choices, so a saved workspace that stored those two values still loads.
- `Count_slot_selects_without_rescan` covers a third lattice member.
- The chart still draws one labeled count. Clusters may draw with that count. Other lattice counts are not labeled unless selected.
- Narrative sentences name the selected lattice member. The preferred-reading sentence stays for Preferred.
- Panel binding still matches symbol and period. Selecting a lattice member on the chart publishes that selection.

Out of scope: overlaying every count’s labels, screener.

Done when a third count can be shown without Analyze, old Primary and Alternate settings still work, and the status reports Split when the summary row is Split.

Drift lock: do not rescan on a count switch. Do not draw every lattice count’s labels at once.

---

## E-17 — Wave tree

Depends on E-16 merged.

Goal: the panel shows the selected count as a tree, which is the Quantower form of a wave inspector.

In scope:

- Add DAY-30: the panel lists each wave of the selected count, its child family, phase, and normalized score. Selecting a wave filters the checklist to that wave and asks the chart to emphasize that leg. Hover can open the same wave. The panel does not rescore.
- Tree rows use a new kind. Existing checklist rows keep their text when no wave is selected.
- `Selecting_a_wave_filters_the_checklist` uses NestedImpulse’s nested impulse. Selecting wave 1 shows that child’s rules and hides a sibling’s rules.
- Chart emphasis is paint. It does not call `Analyze`.
- Label hit testing stays DAY-24.

Out of scope: rejected-family list, manual pivot entry.

Done when selecting a wave filters the checklist and emphasizes that leg, and the unselected checklist is unchanged.

Drift lock: do not recompute a child score in the panel.

---

## E-18 — Accepted and rejected alternatives

Depends on E-17 merged.

Goal: for the selected wave span, show the families the search accepted and the families it rejected, with the failed hard rule.

In scope:

- The analyzer stores, for each searched span that produced the selected count, the accepted families and the rejected families with the failed required rule. Storage happens during Analyze. The panel reads it.
- Add DAY-31: the panel lists accepted and rejected families for the selected wave. A rejected family stays off the chart. COUNT-3 stays.
- `Rejected_family_names_the_failed_rule` uses a span where a candidate impulse fails IMP-4 or IMP-1. The panel text names that rule. The chart does not draw the rejected family.
- Lattice members remain valid counts. A rejected family is not a lattice member.

Out of scope: drawing rejected counts as ghost labels, changing hard rules.

Done when a rejected impulse names its failed rule, and the chart still omits it.

Drift lock: do not keep a rejected family in the lattice. Do not soften a hard rule to fill the accepted list.

---

## E-19 — Manual count check

Depends on E-18 merged.

Goal: an analyst can mark the pivots of one pattern, have the catalog check them, and see pass, fail, targets, and invalidation.

In scope:

- Add analyst mode. The user marks pivots that are real swing or bar extremes. The engine checks the catalog for the named family. The panel shows pass, fail, stored targets, and invalidation. Automatic analysis can then start from that origin, which is the existing pin behavior plus the checked family.
- Pins keep their current snap-to-swing behavior. Analyst mode does not drag a wave to an arbitrary price.
- Add `Manual_count_check_rejects_wave4_overlap` and `Manual_count_check_accepts_clean_impulse`.
- A failed manual count is not drawn as the primary. The notice says the check failed and names the rule.
- Automatic ranking stays in charge until the user enters analyst mode.

Out of scope: freehand drawing, NEoWave manual rules, editing a pivot off a bar extreme.

Done when a clean impulse passes, an overlap fails, and a failed check does not become the drawn primary.

Drift lock: do not accept a pivot that is not a bar extreme. Do not skip a hard rule in analyst mode.

---

## E-20 — Analyze a selected span

Depends on E-19 merged.

Goal: search one section of history without treating unrelated bars as the count.

In scope:

- Add optional start and end bar times to the analysis request, defaulting to the current window. Swings inside the span are the search input. ATR may still warm up from earlier bars, matching DAY-1’s “from the first bar” warmup, and the notice says the span. The window still drops hypotheses that end before the span.
- Add `Selected_span_ignores_a_later_unrelated_move`. A series with NestedImpulse followed by extra bars returns the NestedImpulse reading when the span ends at bar 21.
- Default span keeps current fixture results.
- The notice names the span start and end.

Out of scope: multi-span batch, screener.

Done when the default span matches E-19 results, and the NestedImpulse span fixture ignores later bars.

Drift lock: do not reseed ATR at the span start. Do not drop confirmed swings inside the span.

---

## E-21 — Screener panel

Depends on E-20 merged.

Goal: rank symbols the terminal already has, using stored summary fields. This waits until the preferred count and the summary exist.

In scope:

- A Quantower panel lists published symbols and periods. Columns are the DAY-28 fields: degree, trend, current wave, agreement share, target, exit, reward/risk. Sorting reads published values. The screener does not call `Analyze` for a chart that already published. A symbol with no published count shows empty, not a guessed count.
- Add `Screener_reads_published_summary_only`.
- No order entry. No broker action.

Out of scope: a market-wide scan that loads history the terminal has not opened, ELWAVE Monitor feature copy, alerts that place orders.

Done when the panel ranks two published charts from stored summary rows, and an unpublished symbol stays empty.

Drift lock: do not let the screener recompute a count. Do not rank on the pre-E-04 primary.

---

## E-22 — Live chart check of the finished indicator

Depends on E-21 merged.

Goal: the finished indicator is checked on a real chart. Paint defects are fixed without changing count rules.

In scope:

- Re-run DAY-11 and the 5,000-bar timing fixture. Print the times.
- Build with QuantowerBin when a terminal is present. Record the version.
- Run this script on one liquid symbol, once on a one-minute chart and once on a daily chart:
  1. A nested count covers the visible move, or the notice names the degree that was built.
  2. Show targets, mode Selected, draws a price-and-time visit zone. The label names price bounds and the time window.
  3. Show targets, mode Clusters, draws quieter consensus bands when the lattice agrees, or draws no cluster when it does not.
  4. The count picker shows Preferred, Alternate, and any further lattice member. Switching does not wait on a new scan.
  5. The panel summary row matches the status trend, including Split.
  6. Selecting a wave in the tree emphasizes that leg.
  7. Invalidation alert fires once.
  8. Show targets Off restores the default chart.
- If an ELWAVE license is available, record the same symbols and periods in both products. Compare family, degree, invalidation, and next wave. Disagreement is written down. It is not an automatic defect.
- If no Quantower terminal is available, the script stays unmarked. The pull request does not claim the live chart passed.
- A paint defect is fixed here only when primary, lattice, pivots, scores, and zone prices stay the same.
- README states the finished defaults, including Show targets Off, Log scale Off, and the visit-zone reading steps.

Out of scope: new rules, weight changes, a backtester, broker orders.

Done when DAY-11 passes and the pull request body records either the completed script or the absence of a Quantower terminal.

Drift lock: a live-chart surprise is not fixed by relabeling a degree, by lowering `CoverageScoreFloor`, by widening cluster tolerance, or by drawing a count that failed a hard rule.

---

## Settings this plan adds or changes

| Setting | Pull request | Default |
| --- | --- | --- |
| Show targets | E-15 | Off. Modes Off, Selected, Clusters, Both. E-07 may keep a boolean until E-15, and E-15 then maps true to Selected |
| Log scale | E-12 | Off |
| Deepen selected wave | E-11 | Off |
| Count | E-16 | Preferred, which is the current Primary |
| Analyst mode | E-19 | Off |
| Span start / span end | E-20 | Current window |

Every other setting keeps the default in `README.md`.

## Tests this plan may change

Only these existing tests may change assertions, and only in the pull request named. Every other test keeps its current assertions.

| Test | Pull request | Allowed change |
| --- | --- | --- |
| `Nested_impulse_primary_is_locked` | E-03 only if NestedImpulse flips, otherwise E-04. E-09 if the measured degree changes | Primary family Impulse, origin 0, end 21. Alternate family as recorded. E-09 may change degree only |
| `Nested_impulse_baseline_is_locked` | Same as the primary lock | Same |
| `Coverage_prefers_the_motive_that_contains_the_corrective` | E-04 | Primary becomes Impulse |
| `Anchor_miss_keeps_the_built_degree` | E-04 for family, pivots, and glyphs. E-09 for notice text and degree | Family, pivots, and impulse glyphs, then notice and measured degree |
| `Nested_impulse_scene_is_locked` | E-04, then E-09 if the measured degree changes, then E-10 for context counts only | New recorded scene |
| `Nested_impulse_default_scene_stays_locked` | E-04, then E-09 if the measured degree changes, then E-10 for context counts only | New recorded counts |
| `Nested_impulse_scene_stays_locked` | E-04, then E-09 if the measured degree changes, then E-10 for context counts only | New recorded counts |
| `Nested_impulse_label_stacks_are_locked` | E-04, then E-09 if the measured degree changes | New recorded stacks |
| `Impulse_lines_carry_the_pattern_degree` | E-04, then E-09 if the measured degree changes | Degrees of the new primary |
| `Child_channel_lines_carry_the_child_degree` | E-04, then E-09 if the measured degree changes | Channel count and degree of the new primary |
| `Labels_carry_the_pivot_bar` | E-04, then E-09 if the measured degree changes | Labels of the new primary |
| `Top_channel_degree_draws_the_shown_count_only` | E-04, then E-09 if the measured degree changes | Channel counts of the new primary and alternate |
| `All_visible_channel_degree_draws_child_channels` | E-04, then E-09 if the measured degree changes | Channel counts of the new primary |
| `Hover_child_wave_selects_the_child_fib` | E-04, then E-09 if the measured degree changes | Child label of the new primary |
| `Corpus_baseline_primary_is_locked` | E-04 | NestedImpulse baseline becomes the impulse. The intended reading is then the baseline |
| `Child_channels_are_drawn_when_channels_are_shown` | E-04 | Alternate channel count of the new NestedImpulse alternate |
| `Hidden_shown_degree_draws_no_top_channel` | E-04, then E-09 if the measured degree changes | Only if the NestedImpulse alternate degree changes |
| `Decline_then_correction_primary_is_locked` | E-04 | Only if the recorded primary changes. End bar stays the last bar |
| `Textbook_zigzag_outranks_a_weak_impulse_on_the_same_end` | E-04 | Only if a covering nested motive scores at least 40 |
| `Pr03_zigzag_still_counts` | E-04 | Same condition |
| `Search_keeps_the_last_64_swings` | E-08 | Becomes a per-scale cap. Scale 0 still keeps the last 64 |
| `Second_scale_does_not_change_depth_one` | E-03, then E-08 | E-03 may change only the NestedImpulse depth-1 primary that COUNT-7 reorders. Depth 1 still builds no major swings. E-08 may change the scale-list wording |
| `Major_endpoints_still_assemble_when_the_minor_cap_drops_them` | E-03, then E-05 | E-03 may replace the depth-3 primary assertions that fail because COUNT-7 changes that fixture’s primary. E-05 may replace the depth-3 family, origin, and end when COUNT-8 penalizes a TripleZigzag primary. Nested children, the no-fallback notice, and the depth-2 major-endpoint assertions stay |
| `Session_window_does_not_change_a_rule` | E-07 | Adds that the visit window’s bar count uses the session-filtered series. Existing rule assertions stay |
| `Pinned_origin_is_respected` | E-08 | Only if DAY-8’s cap sentence changes |
| `Degree_is_relative_to_the_anchor` | E-09 | Measured degree assertions |
| `Context_draws_the_completed_impulse_before_the_correction` | E-10 | May also assert further chain members |
| `Search_depth_is_capped_at_four` | E-11 | Only if the cap rises, with a catalog edit |
| `Targets_are_zones` | E-07 | Adds time-window assertions. Price assertions stay |
| `Nested_primary_target_stays_within_four_atr` | E-04 if the primary changes, E-07 for time fields | 4 ATR cap stays |
| `Evidence_toggle_does_not_rescan` | E-15, E-16 | Adds new display toggles. Existing toggle assertions stay |
| `Count_slot_selects_without_rescan` | E-13, E-16 | Adds lattice selection |
| `Analysis_is_deterministic` | E-13 | Adds lattice order |
| `Bias_off_keeps_the_opposite_count` | E-06 | Only if a diagonal fixture was Neutral |
| `Failed_hard_rule_is_absent` | E-06 | Adds the nested descendant case |
| `Panel_learner_rows_follow_the_narrative` | E-14 | Row indexes may move because summary rows are inserted. Learner row text stays |
| `Panel_rows_keep_the_checklist` | E-14 | Row indexes may move because summary rows are inserted. Checklist text stays |
| Tests that call `ImpulseScanner.Select` | E-06 | Only if the raw-score path was the reason for that primary |
| Any existing test that asserts the NestedImpulse depth-3 primary family, pivots, glyphs, channel count, or label stacks | E-04 | Only the assertions that fail because the primary changed from the double zigzag to the nested impulse |
| `Primary_is_the_best_current_hypothesis` | E-03 | Only if the hand patterns have children. Patterns with no children still rank on normalized score, which equals ranking score |

## Regression gate for every pull request

Each pull request body includes this checklist, marked pass or fail:

1. `dotnet test ElliottWave.sln` passed, and the test count is printed.
2. Hard-rule fixtures named in `docs/rules.md` kept the same valid or invalid result.
3. NestedImpulse primary is the family this plan expects at that pull request: double zigzag through E-03, unless E-03 itself flipped it; nested impulse from E-04 onward.
4. CleanImpulse depth 1 is still an impulse, unless a named section allowed a change.
5. DeclineThenCorrection still ends on the last bar.
6. DAY-11 passed, or the body records one load re-run and a second pass.
7. No guideline weight changed.
8. `CoverageScoreFloor` is still 40.
9. Every assertion change is in the table above, or is a new test.
10. The same bars and settings still return the same primary and alternate. From E-13, the same lattice.

## Drift controls

- Catalog first. Code second. A rule, limit, or constant that is not in `rules.md` is not implemented.
- One concern per pull request. Ranking, scales, degree, zones, lattice, and inspection do not share a pull request.
- Locks before behavior. E-01 records the baseline. A later pull request that needs a different reading updates the named lock in that same change.
- Intended readings are written in the corpus before the engine is tuned. NestedImpulse’s intended reading is the nested impulse. The baseline lock keeps the double zigzag until E-04.
- Displayed guideline score stays the normalized score. Ranking score, child share, and frequency penalty stay ranking-only.
- Visit zones and clusters read stored evidence. A missing ratio means a missing window, not a guessed window.
- Live-chart disagreement with ELWAVE is recorded. It is not closed by copying an unpublished score.
- If a section is wrong, edit this file first, then change code, and say why in the pull request body.

## Leave out

| Item | Reason |
| --- | --- |
| ELWAVE Modern pattern set | Proprietary, and outside this catalog |
| NEoWave | Already excluded, and a different method |
| Copying ELWAVE’s unpublished score | The public catalog is the standard this repo can defend |
| Rebuilding data, studies, or a charting app | Quantower already hosts those |
| Order entry | The indicator’s job ends at count, invalidation, and visit zone |
| Weight retunes to force one fixture | Catalog rule: weights change only with a documented rule edit |
| Defaulting Show targets On | Visit zones stay a trader choice until the live check |
| Drawing every lattice count at once | The candles stay readable with one labeled count |

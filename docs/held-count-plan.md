# Held-count plan

H-01 through H-15 in this file are the contract for turning the Quantower indicator from a live scanner into a standing Elliott Wave analysis. Implement the pull requests in order. A pull request may do only what its section allows. If a section is wrong, edit this file in that pull request before changing code, and say why in the pull request body.

PR-01 through PR-14, Q-01 through Q-10, D-01 through D-09, L-01 through L-08, R-01 through R-06, and E-01 through E-22 are complete. Do not reopen those sections. This plan starts from `main` at `0d2c65f`, where the Show-targets checkbox fix is merged.

The rule catalog stays [rules.md](rules.md). A pull request that adds or amends a product rule copies that text into `rules.md` in the same change, with status Planned until the named test passes, then Implemented.

An external review of the first draft required these corrections, and this file includes them: the CleanImpulse primary starts at bar 2, not bar 0; a count with no finite invalidation cannot be held; the invalidation price follows the phase table; a completed hold needs its own state; the held count needs a stored pivot tree and an updater; a touch while the workspace was closed must still end the hold; the panel and the chart must name the same held count from the hold pull request onward.

## What finished means

A trader adds **Elliott Wave** to a Quantower chart and can keep one count:

- The chart, the panel, the narrative, and the screener say whether the shown count is a Proposal or a Held count.
- Proposal mode keeps today’s search, ranking, lattice, pin, span, and analyst check. Existing fixtures keep their primary, alternate, origin, and end.
- The trader can hold a shown count that has a finite invalidation. The held count keeps its origin, frozen degree, family, and confirmed pivots while new bars arrive.
- New bars may update only the open end and the subdivision of the open wave.
- The invalidation follows the phase table in `docs/rules.md`. Inside one phase the level does not loosen. A phase change may move the level, and the change log records that move.
- The held count ends when a bar high or low touches its invalidation, including bars that arrived while the workspace was closed. The chart then shows the current proposal primary. It does not silently hold the alternate.
- A completed held count stays visible as Held, complete. The trader may hold the next count. The indicator does not hold that next count by itself.
- A held origin stays in the analysis when the 64-swing cap would otherwise drop it.
- A lower chart can use a saved frame from a higher period of the same symbol. If that frame is missing, the chart says so. A lower count outside the frame stays held and is marked outside the frame.
- The trader can save scenarios, see when the held count changed and why, and correct a held pivot.
- Targets name the held count they belong to.

The engine stays a .NET 10 library with no Quantower reference. Quantower hosts the chart.

## What this plan does not claim

Hard rules remove invalid counts. They do not choose the one correct count. A held count is a standing hypothesis with an origin, a degree, and an invalidation. It is not a forecast. The automatic proposal remains available and is labeled as a proposal until the trader holds it.

## Invariants

1. `dotnet test ElliottWave.sln` passes before the pull request is opened. The pull request body records the test count.
2. Proposal mode keeps the current primary, alternate, lattice order, origin, and end on every existing fixture. A pull request that changes a proposal fixture is a defect unless its section names that fixture.
3. Hard-rule and position-rule fixtures keep the same valid or invalid result.
4. `COUNT-1` through `COUNT-9` stay the proposal ranking. `CountSet.Primary` stays the proposal primary. The held count is a separate field.
5. A confirmed swing keeps its bar time and price. ATR and the zigzag are not reseeded.
6. A display change does not call `Analyze`. Holding, releasing, saving a scenario, and correcting a pivot are analysis changes and may call `Analyze`.
7. The chart and the panel paint a stored result. They do not decide validity.
8. No new pattern family, no NEoWave, no ELWAVE Modern pattern, no guideline-weight retune.
9. The same bars, the same settings, and the same held-count record return the same held count.
10. A search-limit change starts in `docs/rules.md`.
11. Show targets stays Off by default.
12. The default remains Proposal. This plan does not change that default.
13. ATR length, ATR multiple, and depth change proposals. They do not rewrite a held count’s stored pivots. Later bars update the hold with the swing settings stored on that hold. Anchor, span, pins, and Strict switches change proposals. They do not rewrite a held count’s stored pivots.
14. Identity of a hold uses UTC pivot times, pivot kind, and price. Lattice ids use bar indexes and are not hold ids.

## Product constants

| Constant | First used | Starting value | Role |
| --- | --- | --- | --- |
| `ScenarioCap` | H-11 | 6 | Maximum saved scenarios on one chart |
| `ChangeLogCap` | H-12 | 20 | Maximum stored hold events |

## Fixtures

Existing fixtures stay. H-01 records the readings below. A later pull request changes a recorded reading only when its section says so.

**CleanImpulse** is `100, 120, 110, 160, 145, 175`. Depth 1. The locked proposal primary is an impulse from bar 2 to bar 5. The impulse from bar 0 to bar 5 is a lattice member, not the primary. `Clean_impulse_glyphs_are_locked` already asserts origin 2.

**HeldImpulse** is CleanImpulse followed by `168, 182`, so the series is `100, 120, 110, 160, 145, 175, 168, 182`. Depth 1. H-01 records the proposal primary on the six-bar prefix and on the eight-bar series. H-04 holds the lattice impulse whose pivots are bars 0 through 5. A second hold uses the proposal primary, origin bar 2.

**BrokenWave2** is `100, 120, 110, 160, 145, 175, 99`, seven bars. The last bar trades through the origin of the bar-0 impulse.

**CapDrop** is built in the test: a 64-bar prefix whose scale-0 swing count is 64 and whose proposal origin is bar 36, then later bars through bar 109 so scale 0 exceeds 64 swings and that origin is older than the last 64. H-01 records the proposal notice. The 64-bar proposal primary is a DoubleZigzag with no finite invalidation, so HOLD-2 refuses that count. H-08 holds the lattice zigzag whose origin is bar 36 on the 48-bar prefix, then appends the later bars through bar 109.

**OpenChild** is NestedImpulse from `docs/elwave-plan.md`, cut to the first 20 bars, then the remaining NestedImpulse bars. The 20-bar proposal primary is a DoubleZigzag from bar 0 to bar 19. Its phase is Complete and its status is Developing: the first child is confirmed, and the last child is still developing. Shorter NestedImpulse prefixes can still be open impulses with no children. H-01 records the 20-bar proposal and the full-series proposal. The 20-bar lattice has no count with a finite invalidation, so HOLD-2 refuses every count on that cut. H-09 holds the NestedImpulse zigzag on the 16-bar prefix, whose first children are confirmed and whose last child is developing, and it holds the 14-bar lattice zigzag when the open wave must gain a confirmed child.

## Order

H-01, then H-02, and so on through H-15. Do not start a pull request before its dependency is merged. Do not combine two of these pull requests.

---

## H-01 — Baseline locks

Depends on `main` at `0d2c65f` or later.

Goal: freeze proposal readings and record the new fixtures. Counting and drawing stay as they are.

In scope:

- Add this plan to the repository if it is not already on `main`. Point `README.md` at it as the next contract.
- Add `tests/ElliottWave.Core.Tests/HeldCountLockTests.cs`.
- `Proposal_primary_on_clean_impulse_starts_at_bar_two` asserts family Impulse, origin 2, end 5.
- `Held_impulse_fixture_records_both_proposal_readings` records family, origin, and end on the six-bar prefix and on the eight-bar series. It does not require either origin to stay.
- `Broken_wave2_fixture_records_the_proposal` records the seven-bar reading of BrokenWave2. It does not add hold behavior.
- `Cap_drop_fixture_records_the_swing_cap` builds CapDrop, asserts the notice contains `Swing cap was hit.`, and records the proposal origin.
- `Open_child_fixture_records_the_proposal` records family, origin, and end on the cut NestedImpulse series and on the full series.
- Write `ScenarioCap` and `ChangeLogCap` into `docs/rules.md` with status Planned. Do not use them in code.
- The pull request body prints every recorded reading.
- Tests that clear or publish `SharedCounts` share one non-parallel collection. Those tests already raced, and a raced suite cannot satisfy the invariant that `dotnet test ElliottWave.sln` passes. Counting stays unchanged.

Out of scope: hold behavior, new settings, paint changes.

Done when the locks pass and every existing proposal fixture still passes.

---

## H-02 — Held-count record and updater

Depends on H-01 merged.

Goal: the core can store and restore a held count. Chart behavior stays unchanged.

In scope:

- Add `HeldCount`: version, id, symbol, period, family, degree, direction, phase, hold time UTC, and a pivot tree. Each pivot stores time UTC, kind, and price. Children store the same pivot fields.
- Add a pure `HeldCountUpdater` that accepts the stored record and the current bars and returns the same record. H-02 does not advance pivots. Later pull requests extend the updater.
- Round-trip the record through the text form the indicator will save. Add `Held_count_record_round_trips`.
- Add `CountSet.Held`. `Primary` stays the proposal primary. Add `Held_field_does_not_change_the_proposal_primary`.
- Degree on the record is the degree at hold time. A later measured degree does not rewrite it.

Out of scope: indicator settings, pointer actions, invalidation, paint.

Done when the record round-trips and proposal primaries are unchanged.

Drift lock: do not store bar indexes as the hold identity.

---

## H-03 — Proposal label

Depends on H-02 merged.

Goal: the chart and the panel say that the automatic count is a proposal.

In scope:

- Add HOLD-1: while `CountSet.Held` is empty, the status, the panel series row, and the first narrative sentence say `Proposal`. The reading sentences stay. Switching Count does not call `Analyze`.
- Add `Proposal_status_names_the_automatic_count`.
- README adds one reading step: a proposal is a candidate until it is held.

Out of scope: holding, ranking, cap changes.

Done when the status and the panel contain `Proposal` and every H-01 lock still passes.

Drift lock: the label does not change which count is primary.

---

## H-04 — Hold the shown count

Depends on H-03 merged.

Goal: the trader can hold a shown count that has a finite invalidation, and a workspace reload restores that hold.

In scope:

- Add pointer actions Hold shown count and Release hold. The existing Count setting stays Preferred, Alternate, and the lattice choices. Do not add Held to that compile-time list.
- Hold copies the shown count into `CountSet.Held` through the H-02 record. The shown chart count becomes the held count. The proposal primary stays stored and is not painted while a hold is active.
- Add HOLD-2: a count whose invalidation price is not finite cannot be held. The status says `This count has no invalidation.` Families and phases with no drawn invalidation stay in that set: impulse with wave 1 only, open flat, triangle before E, double zigzag, triple zigzag, double three, and triple three.
- Add HOLD-3: in a hold, a bar close keeps the held origin, frozen degree, family, and confirmed pivot times while the invalidation has not been touched. The proposal search may still run. The lattice does not replace the held count.
- Persist the hold text in indicator settings. A workspace without that setting loads as Proposal. The analysis signature includes the hold id and a hold revision. A hold revision change calls `Analyze`.
- Chart, panel, narrative, hover text, and the invalidation alert read the held count while a hold is active.
- Add `Count_without_invalidation_cannot_be_held`.
- Add `Held_lattice_impulse_keeps_origin_bar_zero` on HeldImpulse, holding pivots 0 through 5.
- Add `Held_proposal_primary_keeps_origin_bar_two` on HeldImpulse.
- Add `Proposal_mode_still_reranks`.
- Add `Hold_settings_round_trip_in_core`.
- If a Quantower terminal is available, hold a count, save the workspace, restart, and confirm the hold returns. If no terminal is available, the pull request says the hold restore is unverified on a live chart.

Out of scope: invalidation release, cap exception, subwave search, higher frame.

Done when both HeldImpulse holds keep their origins after the later bars, a count without invalidation is refused, and Proposal mode still matches H-01.

Drift lock: do not hold automatically. Do not change proposal ranking. Do not add a new value to the saved Count enum.

---

## H-05 — Invalidation ends the hold

Depends on H-04 merged.

Goal: a touched invalidation ends the hold, including a touch on a bar that arrived while the workspace was closed.

In scope:

- Add HOLD-4: the held invalidation is the price in the phase table for the held count’s current phase. Inside one phase the stored level does not move to a looser price. When the phase changes, the level becomes the table price for the new phase, and the status names the old price, the new price, and the phase. Completion may move an impulse level from the wave-1 extreme to the wave-1 origin, because that is the complete-phase row. The status names that move. The change log records it in H-12, because the change log does not exist yet.
- On load and on each bar close, test the high and the low of every bar since the hold time against the held count. A touch ends the hold. The tick path still ends the hold when the last price touches. The test uses the held count, not `CountSet.Primary`.
- After the hold ends, the chart shows the current proposal primary and says `Proposal`. The status also says the held count ended and names the touched price. The alternate is not held.
- The invalidation alert fires once per hold id and invalidation price. A later hold at the same price can alert again.
- The wave-complete alert follows the held count while a hold is active.
- Amend DAY-5 so the alert key includes the hold id.
- Add `Touched_invalidation_releases_the_hold` on BrokenWave2 after the bar-0 impulse is held.
- Add `Touch_while_closed_ends_the_hold_on_reload`.
- Add `Phase_change_updates_the_held_invalidation`.
- Add `Alternate_is_not_held_when_the_hold_ends`.

Out of scope: choosing the next held count, scenario promotion.

Done when BrokenWave2 ends the hold, a reload after a missed touch ends the hold, and the status names the price.

Drift lock: do not keep a broken count as Held. Do not loosen the level inside one phase.

---

## H-06 — Update only the open end

Depends on H-05 merged.

Goal: while a count is held and still valid, new bars update the developing end and leave confirmed pivots unchanged.

In scope:

- Extend `HeldCountUpdater`. Add HOLD-5: confirmed pivot times, kinds, and prices of the held count stay. The developing extreme may move. A newly confirmed swing may extend the held count only when the hard rules of its family still pass.
- If the extension fails a hard rule, or price trades through `LimitPrice` where the phase table stores one, the state becomes Held, needs review. The status names the failed rule. Targets of that count are not drawn. The trader can release the hold or correct it in H-13. The last valid pivots stay stored.
- Add `Held_count_keeps_confirmed_pivots_when_a_bar_closes`.
- Add `Failed_extension_marks_the_hold_for_review`.

Out of scope: a new origin, cap changes, higher frame, pivot correction.

Done when later bars on HeldImpulse keep the confirmed pivots of the held impulse, and a hard-rule failure at the open end marks the hold for review.

Drift lock: do not rebuild the held count from a new origin because a later hypothesis scores higher. Do not leave a failed extension labeled as a normal hold.

---

## H-07 — Completed hold

Depends on H-06 merged.

Goal: a held count that completes stays visible as complete, and the next count is not held automatically.

In scope:

- Add HOLD-6: when the held count’s final pivot confirms and the family is complete, the state becomes Held, complete. The confirmed pivots stay. The final pivot may still move to a later extreme only while that extreme remains the end of the same completed wave and the hard rules still pass. The status names the completed family and the next structure from the existing next-wave sentence.
- Pointer action Hold next count is available only from Held, complete. It does nothing until the trader uses it. Using it holds the shown proposal only when that proposal starts at or after the completed count’s end and has a finite invalidation.
- Add `Completed_hold_stays_complete_after_later_bars` on HeldImpulse after the held bar-0 impulse completes.
- Add `Next_count_is_not_held_automatically`.

Out of scope: higher frame, scenarios.

Done when the completed impulse stays the held count after bar 182, and the later proposal is not held until the trader holds it.

Drift lock: do not extend a completed impulse by relabeling it as a new origin.

---

## H-08 — Held origin survives the swing cap

Depends on H-07 merged.

Goal: the 64-swing cap does not drop a held origin.

In scope:

- Amend SWG-1 and DAY-8: proposal search still keeps the last 64 swings per scale. The held count’s stored pivots stay available to the updater even when they are older than the last 64 swings of that scale.
- The swing-cap notice stays on a proposal search that truncates. A hold does not end because its origin is older than that cut.
- If a stored pivot’s bar is absent because history is shorter or the session filter removed it, the state becomes Held, needs review. The status says the pivot bar is missing. The indicator does not invent a replacement pivot and does not drop the hold.
- A hold belongs to one symbol and one period. On another symbol or period the hold is dormant and the chart shows the proposal. Returning to the saved symbol and period restores the hold.
- Add `Held_origin_survives_the_swing_cap` on CapDrop.
- Add `Missing_pivot_bar_marks_the_hold_for_review`.
- Add `Hold_is_dormant_on_another_period`.
- Proposal CapDrop still reports `Swing cap was hit.`

Out of scope: raising the cap, changing ATR multiple, redesigning proposal window bars.

Done when the held zigzag origin at bar 36 remains held after the later bars, and proposal mode still reports the cap. The 64-bar prefix primary cannot be the held count, because that DoubleZigzag has no finite invalidation.

Drift lock: do not raise `DefaultMaxSwings`. Do not drop the cap notice in proposal mode.

---

## H-09 — Subdivide only the open wave

Depends on H-08 merged.

Goal: a held nested count updates subdivision inside the open wave and keeps completed waves.

In scope:

- Add HOLD-7: subdivision of a completed wave of the held count stays. The child search runs on the open wave, from that wave’s stored origin through the latest swing. A child that fails a hard rule is not attached. The parent stays held if its own hard rules still pass.
- Deepen selected wave, when a count is held, deepens the selected wave of the held count and leaves the other waves unchanged.
- Add `Held_nested_count_keeps_a_completed_child` on OpenChild.
- Add `Open_wave_can_gain_a_confirmed_child` on OpenChild.
- Time one held update plus the proposal search on the DAY-11 2,000-bar window at depth 3. The pull request body prints the milliseconds. The budget stays 250 ms unless `docs/rules.md` is edited first with the measured reason.

Out of scope: a new origin, higher frame, manual pivot edits.

Done when a completed child keeps its pivots after later bars, and the open wave may add a child. The 20-bar cut is not the held count, because none of its lattice members has a finite invalidation.

Drift lock: do not resubdivide a completed wave because a different child family scores higher.

---

## H-10 — Higher held count frames the lower chart

Depends on H-09 merged.

Goal: a lower chart can read a saved frame from a higher period of the same symbol.

In scope:

- Publish with each held count: symbol, period duration, chart id, hold revision, and last bar time. `SharedCounts` replaces the previous publication for that chart id. A chart that has not published a hold is not a frame.
- The trader sets Frame period on the lower chart. The frame is the published hold for the same symbol and that period. The indicator does not guess the next period from an unordered period name.
- Add HOLD-8: map each higher pivot to the extreme of the same kind inside that higher bar’s time span on the lower chart. The lower held count must start at or after the mapped higher origin, and its open wave must lie inside the mapped open wave of the frame. Degree labels are not the containment test. If the frame degree is not higher than the lower degree, the status says so.
- A lower hold that falls outside the frame stays held. The status says `Outside higher frame.` The indicator does not release that hold for this reason.
- If Frame period is set and no hold is published for it, Held mode says `Higher frame is missing.` Proposal mode does not show that sentence.
- Save the last frame snapshot on the lower chart so a reload can name the frame before the higher chart paints again. A snapshot older than the higher hold revision is replaced when the higher chart publishes.
- The existing Higher multiple bias stays a proposal ranking input.
- Add `Lower_count_outside_the_mapped_frame_stays_held_and_is_marked`.
- Add `Missing_higher_frame_is_named_only_while_held`.

Out of scope: loading a higher period the terminal has not opened, changing bias deletion rules, multi-symbol frames.

Done when a lower hold outside the mapped frame stays held and is marked, and a missing frame is named only in Held mode.

Drift lock: do not invent a higher count from the lower chart’s own bars and call it the higher frame.

---

## H-11 — Scenarios

Depends on H-10 merged.

Goal: the trader can save more than one count and choose which one is held.

In scope:

- Add HOLD-9: a chart stores up to `ScenarioCap` scenarios. Each scenario stores the H-02 record, its invalidation price, and whether it is held. At most one scenario is held.
- Pointer actions: Save shown count as scenario, Hold saved scenario, Delete scenario.
- Add setting Scenario id, default empty. The panel lists saved scenarios by degree, family, and origin time. Choosing a scenario id shows that scenario and does not call `Analyze`. Holding it calls `Analyze`.
- The Count setting stays unchanged.
- A saved scenario that is not held stays frozen at its saved pivots. Its invalidation is still checked on bar highs and lows. A touch marks that scenario invalidated and does not delete it.
- Saving the alternate stores it. Saving does not hold it. A count with no finite invalidation may be saved and cannot be held. H-04 still refuses to hold a count with no invalidation, and a saved scenario still stores the invalidation price when the count has one.
- Add `Scenario_list_keeps_two_origins`.
- Add `Only_one_scenario_is_held`.
- Add `Unheld_scenario_stays_frozen_until_touched`.

Out of scope: probability numbers, drawing every scenario at once.

Done when two saved origins survive a bar close and only one can be held.

Drift lock: do not assign a probability. Do not add scenario names to the saved Count enum.

---

## H-12 — Change log

Depends on H-11 merged.

Goal: the panel records hold events in market time.

In scope:

- Add HOLD-10: the panel lists the latest `ChangeLogCap` events. Each event stores the bar time UTC, the action, the scenario id, and the price or rule when the action has one. Actions are Hold, Release, Invalidated, Phase changed, Completed, Needs review, Corrected, and Frame marked outside.
- The log is stored with the chart settings. A display toggle does not add an event.
- Add `Invalidation_writes_one_change_log_event`.
- Add `Display_toggle_writes_no_change_log_event`.

Out of scope: exporting the log, rewriting past events.

Done when an invalidation adds one event and a fib toggle adds none.

---

## H-13 — Correct a held count

Depends on H-12 merged.

Goal: the trader can move one pivot of the held count, and the catalog rechecks that count.

In scope:

- Add HOLD-11: pointer action Move held pivot uses two clicks. The first click selects the held pivot. The second click places it on a bar high or low. Pointer Off cancels. The status names the selected pivot while the second click is pending.
- The updater rebuilds only the two waves adjacent to the moved pivot. Confirmed pivots that were not moved stay. The catalog runs for the held family. A pass replaces those pivots and stays held. A fail keeps the previous pivots and names the failed rule.
- A corrected pivot overrides the zigzag for that hold. The change log records Corrected.
- Analyst mode stays the check for a newly marked count. A passing analyst check may be held by Hold shown count when it has a finite invalidation.
- Add `Moved_held_pivot_that_breaks_wave2_is_rejected`.
- Add `Moved_held_pivot_that_passes_stays_held`.

Out of scope: freehand drawing, a new pattern family, changing hard rules.

Done when an illegal wave-2 move is rejected and a legal move stays held.

Drift lock: a failed correction does not become the shown held count.

---

## H-14 — Targets and screener name the held count

Depends on H-13 merged.

Goal: targets and the screener belong to the held count when one is held.

In scope:

- Add HOLD-12: when a count is held, Show targets Selected draws that held count’s stored visit zone. If the hold is Held, needs review, no target is drawn. Clusters use saved scenarios that are still valid and share the next-wave direction. One valid scenario draws no cluster. The cluster label says the bands come from saved scenarios.
- Amend DAY-28, DAY-29, and DAY-34: the panel summary and the screener row say Held or Proposal. When the count is held, target and exit come from the held count.
- Switching Show targets still does not call `Analyze`.
- Add `Held_target_uses_the_held_count`.
- Add `One_scenario_draws_no_cluster`.
- Add `Screener_names_a_held_count`.

Out of scope: defaulting Show targets On, order entry.

Done when a held count’s target stays that count’s zone after a bar close that changes the proposal primary.

Drift lock: do not invent a target the held count did not store.

---

## H-15 — Live chart check

Depends on H-14 merged.

Goal: the finished hold workflow is checked on a real chart. Paint defects are fixed without changing count rules.

In scope:

- Re-run DAY-11 and the H-09 held timing. Print both times.
- On one liquid symbol, on a 30-minute chart:
  1. The status says Proposal before any hold.
  2. A count with no invalidation cannot be held, and the status says so.
  3. Hold a count that has an invalidation. After later bars, the origin and confirmed pivots stay, or the status says the held count ended at its invalidation.
  4. Save the workspace, restart, and confirm the hold returns.
  5. Release returns to Proposal.
  6. A saved scenario can be shown without a new scan.
  7. The panel change log names the hold.
  8. With Frame period set and no higher hold published, Held mode says the higher frame is missing.
- If no Quantower terminal is available, the script stays unmarked. The pull request does not claim the live chart passed.
- README states that the default remains Proposal, and lists the hold reading steps.

Out of scope: changing the default to Held, new rules, weight changes.

Done when the timing checks pass and the pull request body records either the completed script or the absence of a Quantower terminal.

Drift lock: a live-chart surprise is not fixed by moving a held origin, by raising the swing cap, or by drawing a count that failed a hard rule.

## Leave out

| Item | Reason |
| --- | --- |
| Automatic hold of the proposal | The trader chooses the standing count |
| Silent promotion of the alternate | A new origin is a new hypothesis |
| Holding a count with no invalidation | The hold would have no end |
| Raising the 64-swing cap | The held count keeps its own pivots |
| Probability percentages | No calibrated method is in this catalog |
| NEoWave and ELWAVE Modern patterns | Already excluded |
| Order entry | The indicator ends at count, invalidation, and visit zone |

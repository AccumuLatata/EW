# Hold-freeze plan

F-01 through F-03 in this file are the contract for the held-count follow-up. Implement the pull requests in order. A pull request may do only what its section allows. If a section is wrong, edit this file in that pull request before changing code, and say why in the pull request body.

H-01 through H-15 are complete. Do not reopen those sections. This plan starts from `main` at `ce944b9`. PR #87 stays open.

The rule catalog stays [rules.md](rules.md). A pull request that adds or amends a product rule copies that text into `rules.md` in the same change, with status Planned until the named test passes, then Implemented.

## What finished means

A held count keeps the pivots it stored. Changing ATR length, ATR multiple, or depth changes the proposal. It does not move, reopen, or loosen that hold. A held scenario stores the same pivots as the live hold after later bars. An unheld scenario stays frozen.

## Invariants

1. `dotnet test ElliottWave.sln` passes before each pull request is opened. The pull request body records the test count.
2. Proposal mode keeps the current primary, alternate, lattice order, origin, and end on every existing fixture.
3. Every existing hold test keeps its current result, including `Completed_hold_stays_complete_after_later_bars`, which keeps the completed end at bar 5 and price 175 when ATR stays 0.05.
4. `CountSet.Primary` stays the proposal primary. The held count stays a separate field.
5. Later bars with unchanged hold swing settings may still update the open end under HOLD-5 and HOLD-6.
6. A settings change does not call a different hold rule. It leaves the stored hold pivots, phase, and invalidation as they were.
7. An unheld scenario stays frozen. A held scenario follows the live hold.
8. The default remains Proposal. Show targets stays Off.
9. No new pattern family, and no guideline-weight change.
10. If a section is wrong, that pull request edits this plan before changing code and says why.

## Fixtures

Existing fixtures stay.

**HeldImpulse** is `100, 120, 110, 160, 145, 175, 168, 182`. Depth 1. The settings-freeze tests hold the lattice impulse from bar 0 through bar 5 on the six-bar prefix, then append the last two bars.

**OpenHold** is the five-bar prefix `100, 120, 110, 160, 145`. The scenario-sync test holds a count with a finite invalidation on that prefix, then appends the rest of HeldImpulse.

The recorded defect, which the first pull request must lock as the reading to remove: on HeldImpulse, after the completed hold sits at bar 5 price 175 with invalidation 100, changing ATR multiple from 0.05 to 1.5 currently moves the last pivot to bar 7 price 182, changes the phase from Complete to Wave5, and moves invalidation from 100 to 120. Changing ATR multiple back to 0.05 leaves those rewritten pivots in place.

## Order

F-01, then F-02, then F-03. Do not start a pull request before its dependency is merged. Do not combine these pull requests.

---

## F-01 — Settings do not rewrite a hold

Depends on `main` at `ce944b9` or later.

Goal: a held count keeps its stored pivots when the chart’s proposal settings change.

Cause to fix: `HeldCountUpdater` rebuilds the zigzag from the current request ATR. When that zigzag no longer contains the stored last pivot time, `MovedEnd` rebinds the last pivot. On the recorded HeldImpulse reading, that reopens a completed hold and loosens its invalidation.

In scope:

- Store the swing settings the hold uses: ATR length, ATR multiple, and depth. Write them on the hold text as optional lines. Keep version 1. A hold text saved before this pull request still loads.
- `HeldCount.FromPattern` and every hold path that creates a record copy those settings from the request that was active when the count was held.
- `HeldCountUpdater` and the open-wave child search use the hold’s stored swing settings. The proposal search continues to use the chart request.
- A bar close whose bars are unchanged, and whose chart ATR length, ATR multiple, or depth changed, leaves the stored parent pivots, child pivots, phase, degree, family, and held invalidation unchanged. The status stays `Held, complete` when it was already complete.
- Later bars may still move or extend the open end, using the hold’s stored swing settings.
- A legacy hold with no stored swing settings keeps its stored pivots on the first update after load. That update then writes the current chart swing settings onto the record for later bar closes. The load itself does not move a pivot.
- Amend invariant 13 in the hold rules: ATR length, ATR multiple, and depth change proposals. They do not rewrite a held count’s stored pivots. Later bars update the hold with the swing settings stored on that hold.
- Add `Settings_change_keeps_a_completed_hold` on HeldImpulse. Hold the bar-0 impulse, append the later bars, assert end bar 5, price 175, phase Complete, invalidation 100, and label `Held, complete`. Change ATR multiple from 0.05 to 1.5 on the same bars. Assert the same pivots, phase, invalidation, and label. Change ATR multiple back to 0.05 and assert the same reading again.
- Add `Settings_change_keeps_an_open_hold` on the five-bar OpenHold prefix. Hold the bar-0 impulse in Wave4, change ATR multiple, and assert the stored pivots stay.
- Add `Hold_text_round_trips_swing_settings`.
- Add `Legacy_hold_text_keeps_pivots_on_load`.
- `Open_wave_child_keeps_its_wave_number_when_earlier_waves_have_no_child` previously held at depth 1 and then changed the chart depth to 3 on the same bars so the open wave could gain a child. Depth is now a stored hold setting, so that post-hold depth change must leave the child pivots unchanged. The test keeps the same wave-number assertions by holding the depth-3 zigzag, storing only the open-wave child, and updating with the stored depth.
- The pull request body prints the HeldImpulse reading before and after the ATR change.

Out of scope: scenario sync, live chart, changing proposal ATR defaults, raising the swing cap, rewriting HOLD-5 or HOLD-6 for later bars.

Done when the completed HeldImpulse hold stays at bar 5, price 175, invalidation 100, and `Held, complete` after the ATR multiple changes, the open hold keeps its pivots, a legacy hold text still loads, and every existing hold and proposal fixture still passes.

Drift lock: do not fix this by refusing the settings change, by releasing the hold, or by moving the held origin. Do not make the proposal ignore the new ATR.

---

## F-02 — Held scenario follows the live hold

Depends on F-01 merged.

Goal: the scenario marked held stores the same pivots as the live hold after later bars.

Cause to fix: `OnBarClose` updates `storedHold` and does not copy that record back into the held scenario. Correction already copies it. After OpenHold grows from 5 pivots to a completed 6-pivot impulse, the scenario record currently stays at 5 pivots and Wave4.

In scope:

- After a bar close updates a hold, and the hold is still active, copy the live hold record into the scenario whose held flag is set. Match that scenario by its saved scenario id. Do not replace the scenario id with the new hold identity.
- Do the same copy after hold-shown, hold-scenario, and hold-next when the held count is a saved scenario.
- Keep the existing copy after a successful pivot correction.
- An unheld scenario stays at its saved pivots. Its invalidation check stays as it is.
- The panel scenario row and `ScenarioText` show the live held pivots after the bar close. Reloading Hold text and Scenario text returns the same held pivots.
- Amend HOLD-9: the held scenario stores the live hold record. An unheld scenario stays frozen.
- Add `Held_scenario_follows_the_live_hold` on OpenHold. Save and hold the bar-0 count, append HeldImpulse, and assert the scenario pivot times, prices, phase, and held flag match the live hold.
- Add `Unheld_scenario_stays_frozen_after_the_held_scenario_updates`. Save two scenarios, hold one, append later bars, and assert the unheld scenario still has its saved pivots.
- Keep `Unheld_scenario_stays_frozen_until_touched` and `Only_one_scenario_is_held` passing.
- `One_scenario_draws_no_cluster` previously asserted that a held scenario stayed at Wave3 and 4 pivots after later bars moved the live hold to Wave5. That lag is the defect this pull request removes. The test keeps the cluster and selected-target assertions, and now asserts the held scenario matches the live hold. After release, that scenario keeps the last live hold record.

Out of scope: changing which count the chart paints when a scenario is selected, screener wording, live chart.

Done when the held scenario record matches the live hold after later bars, the unheld scenario stays frozen, and F-01’s settings tests still pass.

Drift lock: do not update an unheld scenario because the proposal changed. Do not drop the held flag because the hold identity changed.

---

## F-03 — Live chart check of the freeze

Depends on F-02 merged.

Goal: the freeze is checked on a real chart. Paint defects are fixed without changing count rules.

In scope:

- Re-run DAY-11 and the H-09 held timing. Print both times. The budget stays 250 ms.
- On one liquid symbol, on a 30-minute chart:
  1. Hold a count that has an invalidation. After later bars, the origin and confirmed pivots stay, or the status says the held count ended at its invalidation.
  2. With that hold still active, change ATR multiple. The held pivots, phase, and invalidation stay. The proposal may change.
  3. Save a second count as a scenario, hold the first count, let later bars arrive, and confirm the held scenario row matches the live hold.
  4. Save the workspace, restart, and confirm the hold and the held scenario return with those pivots.
  5. Release returns to Proposal.
- If no Quantower terminal is available, the script stays unmarked. The pull request does not claim the live chart passed.
- README keeps the default Proposal and adds one sentence: changing ATR or depth changes the proposal and leaves a hold’s stored pivots unchanged.

Out of scope: changing the default to Held, new rules, weight changes.

Done when the timing checks pass and the pull request body records either the completed script or the absence of a Quantower terminal.

Drift lock: a live-chart surprise is not fixed by moving a held origin, by raising the swing cap, or by drawing a count that failed a hard rule.

---

## Leave out

| Item | Reason |
| --- | --- |
| Chart and screener while a non-held scenario is selected | The chart may show the saved scenario. The screener still names the hold, which H-14 already requires. |
| Narrative still saying Preferred reading | Label wording. The first sentence already says Held. |
| Screener saying Held for needs review and complete | H-14 asked the screener to say Held or Proposal. |
| Open-wave child ranking | The held parent stays. Child choice after the hard rules is existing search behavior. |
| A tick ending the hold while a scenario is on screen | The hold is still the standing count, and its invalidation still ends it. |
| Automatic hold, alternate promotion, swing-cap raise | Already excluded by the held-count plan. |

# Pine fix plan

This file is the contract for the fixes after the live check on `main` at `62ea2c1`. Implement the pull requests in order. A pull request may do only what its section allows. If a section is wrong, edit this file in that pull request before changing code, and say why in the pull request body.

`docs/pine-plan.md` stays the TV-01 through TV-25 contract. This file does not reopen TV-19 through TV-22. The Quantower engine in `src/ElliottWave.Core` stays the oracle. A Pine pull request does not change C# to make Pine agree.

## Gate

Each pull request is based on `main` after the previous one has merged. Do not stack pull requests. The gate is CI, including `python3 scripts/check_pine.py`, plus review. No browser test runs on a single pull request.

After the last pull request in this file has merged, one bundled run publishes every library version this file names, compiles the indicator once, and then runs the TradingView checks through the TradingView connector. Until that publication, the pull request records the expected import and does not claim the script compiles on TradingView.

A published `/n` is never edited. A library source change publishes `/n+1` from the same path. The indicator pins the new version in the same pull request that changes the library. The publication table in `docs/pine-plan.md` records the new version as pending publication.

Each script stays at or under the checker limit in `scripts/check_pine.py` (95,000 estimated tokens). The pull request body prints the checker line count and token estimate for every Pine file it changes. If a change would pass that limit, the moved code goes to a new library version named in that pull request before the code lands.

Fixture proofs keep the corpus inputs: ATR length 3, ATR multiple 0.05, Window bars 400, Max swing step 5, Anchor degree Minute, Depth 3. Live-default harness tests use ATR length 14, ATR multiple 1.5, Window bars 400, Max swing step 5, Anchor degree Minute, Depth 3, Profile as the section names, and a synthetic series of at least 1,000 bars.

## Current pins on `62ea2c1`

| Library | Import |
| --- | --- |
| ElliottWaveScan | `Accumu_Latata/ElliottWaveScan/1` |
| ElliottWaveNest | `Accumu_Latata/ElliottWaveNest/3` |
| ElliottWaveNestStrict | `Accumu_Latata/ElliottWaveNestStrict/1` |
| ElliottWaveScore | `Accumu_Latata/ElliottWaveScore/3` |
| ElliottWavePhase | `Accumu_Latata/ElliottWavePhase/1` |
| ElliottWaveRead | `Accumu_Latata/ElliottWaveRead/3` |
| ElliottWaveExtras | `Accumu_Latata/ElliottWaveExtras/3` |

Scan `/2` is published. The indicator still imports Scan `/1`. PR-C changes that.

## Findings this plan covers

| Id | Live result | Pull request |
| --- | --- | --- |
| F1 | Strict S-1, S-2, S-3, or S-5 on GOOG 1D and NQ 30m, default inputs: `array.get` index 65 through 74, size 64, at `nestStrict.dropStrict`. S-4 alone is clean. Fixtures are clean. | PR-A |
| F2 | NQ 1D, pin time `2025-04-07`: the count disappears and the notice is `Pinned origin admits no valid count.` | PR-B |
| F3 | Scan `/2` is published. The indicator still imports Scan `/1`. The Scan loop guard needs Scan `/3`. | PR-C |
| F4 | The info table covers the lattice list. The list is clipped on the right, under the legend. | PR-D |
| F5 | A pin on CleanImpulse bar 2 shows Zigzag, score 66.67, and `Nested waves were not found.` | PR-B, C# parity only |
| F6 | Unguarded `for … = 0 to array.size(…) - 1` loops that a live chart can reach. | PR-A for Nest and NestStrict. PR-C for Scan. Read, Score, and Phase stay deferred. |
| F7 | TV-17 primary and alternate swap, TV-18 IMP-4 fail and Deepen, TV-23 once-per-key. | End run only. No code pull request. |

## PR-A — Strict pivot lookup and Nest loop guards

Findings: F1, and the Nest and NestStrict part of F6.

Depends on: this plan merged.

### Cause

The live error is at `pine/ElliottWave.pine` line 774, `nestStrict.dropStrict`. S-4 only reads `nestTrunc`. S-1, S-2, S-3, and S-5 call `nestPrice`, which does `array.get(book.swingPrice, nestPivot(book, n, slot))`.

`extras.keepRecent` caps `swingBar`, `swingPrice`, and `swingKind` at 64. `score.nestIndexOf` then appends a recovery pivot and returns `array.size(swingBar) + recoverIndex`. With a full cap, that index starts at 64. Live indices 65 through 74 against size 64 are recovery indices 1 through 10. Score already resolves that index:

```
index < array.size(swingBar) ? swingPrice[index] : recoverPrice[index - array.size(swingBar)]
```

`ElliottWaveNestStrict/1` `nestPrice` does `array.get(book.swingPrice, nestPivot(book, n, slot))`. `dropStrict` calls `nestPrice` for S-1, S-2, S-3, and S-5. S-4 reads only `nestTrunc`, which is why S-4 alone is clean. Orthodox drawing uses `score.nestBar` and `score.nestSwingPrice`, so the same recovery index does not crash the Orthodox path. Syncing the chain body to Nest `/3` does not fix this lookup.

NestStrict `/1` also still differs from Nest `/3` (about 340 diff lines). PR-A brings the shared chain helpers in NestStrict up to the Nest `/3` behavior, then adds the recovery lookup. Orthodox Nest stays the chain oracle. Strict still drops nodes only inside `dropStrict`.

### Files

- `pine/libraries/ElliottWaveNestStrict.pine`
- `pine/libraries/ElliottWaveNest.pine`
- `pine/ElliottWave.pine`
- `scripts/check_pine.py`
- `docs/pine-plan.md` host table and publication table
- `README.md` import table
- `tests/ElliottWave.Core.Tests/StrictLiveCapTests.cs` (new)

### Exact changes

1. Publish `ElliottWaveNestStrict/2`. Add `recoverBar`, `recoverPrice`, and `recoverKind` to the end of `Book`, after `nestTrunc`. The indicator passes the recovery arrays it already owns. `recoverKind` is filled when a recovery pivot is appended, from the kind of that recovery bar. Score has no `recoverKind` array. NestStrict needs the kind because line 673 reads `swingKind` by pivot index.
2. Replace every NestStrict read of `book.swingBar` and `book.swingPrice` by a pivot index with one helper, matching Score: if the index is below `array.size(book.swingBar)`, read the swing arrays; otherwise read the recovery arrays at `index - array.size(book.swingBar)`. The sites are lines 316, 430, 447, 504, 505, 507, 630, 671, 672, 678, 698, 699, 719, and 740. A `swingKind` read by pivot index uses the same split. An index outside both lists does not call `array.get`. `dropStrict` rejects that node. The indicator notice stays the existing Strict notice.
3. Copy Nest `/3` chain behavior into NestStrict `/2` wherever NestStrict `/1` still differs, except the Strict filter, which stays. The recovery lookup in step 2 is required even after that copy, because Nest `/3` also indexes `swingBar` and `swingPrice` directly. Do not change Orthodox chain results.
4. Guard these Nest `/3` loops so an empty array does not run `for i = 0 to -1`:
   - `pushNest` line 240, `pivots`
   - `findPivotMatch` lines 454 and 464, `bars`
   - `connectorFits` line 475, `actionary`
   - `chainMode` line 788, `families`
   `pushNest` line 245 is already behind `array.size(children) > 0`. Keep that guard. Publish `ElliottWaveNest/4` for the new guards. The guard is `if array.size(name) > 0` immediately above the loop. Do not change which chain is assembled. Nest `/4` does not add the recovery lookup unless the PR-A harness shows Nest itself indexing a recovery pivot. If it does, Nest `/4` gets the same lookup and the pull request body says so.
5. Apply the same empty-loop guards to NestStrict `/2` at lines 241, 446, 457, 679, and 798. Line 246 stays behind its existing size check. Line 631 loops `path`, which the caller fills before the loop; guard it only if that array can be empty.
6. Pin the indicator to `Accumu_Latata/ElliottWaveNest/4` and `Accumu_Latata/ElliottWaveNestStrict/2`. Leave Scan, Score, Phase, Read, and Extras pins unchanged.
7. Extend `check_empty_size_loops` to `ElliottWaveNest.pine` and `ElliottWaveNestStrict.pine`.
8. Update the host table, the publication table, and the README import table. Record Nest `/4` and NestStrict `/2` as pending publication.

### Tests

- `StrictLiveCapTests`: build at least 1,000 bars with live defaults, Profile Strict, S-1 through S-5 on. The C# run returns a primary or the existing empty-count notice. The test reads `ElliottWaveNestStrict.pine` and fails if `nestPrice` still indexes `book.swingPrice` directly, or if `Book` has no `recoverBar`, `recoverPrice`, and `recoverKind`. CI cannot execute Pine. The end run is the live proof that Strict no longer throws `array.get` index 65 through 74.
- Existing `dotnet test` corpus stays green. ImpulseTruncatedFifth at corpus inputs, Strict with S-4, stays Impulse, Micro, Wave 2, invalidation 140.
- `python3 scripts/check_pine.py` passes.

### Done when

CI is green. The pull request body lists Nest `/4` and NestStrict `/2` as the versions to publish. Orthodox NestedImpulse at corpus inputs is unchanged. The Strict live-default harness does not describe a direct `swingPrice` index.

### Drift lock

Do not change which Strict rule rejects a node. Do not change Orthodox results. Do not raise the swing cap above 64.

## PR-B — Pin snap and the before-window notice

Findings: F2, and F5 as a C# parity check.

Depends on: PR-A merged.

### Cause

`pine/ElliottWave.pine` lines 1394 through 1416 find a pin only when `swingTime` or `useTime` equals `pinTime` exactly. A typed daily date such as `2025-04-07` is not the daily bar open time, so `pinBar` stays -1. Lines 1619 through 1622 then clear the count and print `Pinned origin admits no valid count.`

Window bars 400 on NQ 1D reaches back only to about mid-2025. A pin before that window is a different case from a pin that matches no count.

C# `ResolvePin` in `src/ElliottWave.Core/ElliottWaveAnalyzer.cs` also requires an exact swing time or an exact bar time. It then snaps to the nearest swing by bar index. It returns null when the time matches no bar in the analysis window. The analyzer then clears the count and returns `Pinned origin admits no valid count.` PR-B records that C# result. It does not change C#. The Pine behavior below is the live-check contract for this fix, and it differs from current C# on a pin time that is not an exact bar time and on a pin before the window.

### Files

- `pine/ElliottWave.pine`
- `tests/ElliottWave.Core.Tests/PinWindowTests.cs` (new)
- `docs/pine-live-check.md` only if the pin step text must name the new notice

### Exact changes

1. Resolve the pin in this order:
   - If a kept swing time equals `pinTime`, use that swing.
   - Else choose the window bar with the largest `useTime` that is less than or equal to `pinTime`. If that bar exists, snap to the nearest swing by bar index, and keep the existing notice `Pinned origin moved to the swing at …` when the snap moves the click.
   - Else, if `pinTime` is earlier than the first window bar time, do not clear the count. Leave the unpinned primary and alternate. Set the notice to exactly: `Pinned origin is before the analysis window (N bars). Increase Window bars or clear the pin.` `N` is the active window size: `Window bars`, or the chart cap when Window mode is Chart.
   - Else keep `pinBar` at -1 and the existing notice `Pinned origin admits no valid count.`
2. A pin before the window does not call `dropNotAtPin`.
3. Do not change forced-pivot handling.

### F5 parity check

Before any Pine change for F5, run C# on CleanImpulse at the corpus inputs with the pin on bar 2. Record family, score, origin, end, and notice.

- If C# returns the same Zigzag, score 66.67, and nested-waves notice, Pine matches the oracle. PR-B changes no count logic for F5. The pull request body prints both results.
- If C# keeps Impulse, origin 2, end 5, Pine is wrong. That fix is a separate change inside PR-B only when the parity check shows the difference. The fix makes the pinned CleanImpulse primary match C#. It does not change the unpinned CleanImpulse result.

The live-check table currently expects CleanImpulse pin bar 2 to stay origin 2, end 5. The parity check decides whether that expectation or the live reading is the defect.

### Tests

- `PinWindowTests`: run C# CleanImpulse at the corpus inputs with the pin on bar 2, and print family, score, origin, end, and notice. Run C# with a pin time strictly between two bar times, and with a pin time before the first bar. Print whether C# returns null and clears the count. Do not change C# to match the new Pine snap.
- A source check fails if the indicator still requires an exact `useTime` match as the only pin path, if the snap does not choose the latest `useTime` less than or equal to `pinTime`, or if the before-window notice text is missing. The source check also fails if a pin before the window still clears `nestedIndex`.
- Unpinned CleanImpulse at corpus inputs stays Impulse, origin 2, end 5.
- `python3 scripts/check_pine.py` passes.

### Done when

CI is green. The pull request body prints the C# F5 result and the three pin cases. No library version changes in PR-B unless the indicator token estimate would pass the checker limit. If it would, the pin resolver moves to `ElliottWaveExtras/4` and the indicator pins that version.

### Drift lock

A pin that resolves inside the window still discards counts that do not start at the snapped swing. A pin before the window does not hide the unpinned count.

## PR-C — Scan `/2` pin and the Scan loop guard

Findings: F3, and the Scan part of F6.

Depends on: PR-B merged.

### Cause

Scan `/2` is published and keeps the same fixture values as Scan `/1`. The indicator still imports Scan `/1`. Scan `/2` line 237 loops `for f = 0 to array.size(families) - 1` with no empty guard. An empty `families` array makes Pine run `0 to -1` and `array.get(families, 0)` throw.

Pinning Scan `/2` and then changing Scan in the same pull request would publish Scan `/3`. PR-C does both in one pull request: the guard lands in the git source, the new publication is Scan `/3`, and the indicator pins Scan `/3`. Scan `/2` stays importable and unchanged.

### Files

- `pine/libraries/ElliottWaveScan.pine`
- `pine/ElliottWave.pine`
- `scripts/check_pine.py`
- `docs/pine-plan.md` host table and publication table
- `README.md` import table
- `tests/ElliottWave.Core.Tests/ScanPinTests.cs` (new)

### Exact changes

1. In `scanCorrectives`, run the `families` loop at line 237 only when `array.size(families) > 0`. `classifyMonowave` clears `families` and can leave it empty. Do not change which corrective is emitted, or the order.
2. Pin the indicator to `Accumu_Latata/ElliottWaveScan/3`.
3. Extend `check_empty_size_loops` to `ElliottWaveScan.pine`.
4. Record Scan `/2` as published. Record Scan `/3` as pending publication. The publication commit for Scan `/2` is the commit the publisher used. The current Scan source last changed in `ded12c6`. If the published Scan `/2` source is that file, record `ded12c6` or the merge commit that contains it. Do not invent a publication URL.
5. Fixture values stay the Scan `/2` values. The guard does not change a non-empty classification.

### Tests

- `ScanPinTests`: CleanImpulse and NestedImpulse at corpus inputs keep the current C# primary. The test reads the indicator imports and fails unless Scan `/3` is pinned. It reads Scan source and fails unless the `families` loop is guarded.
- `python3 scripts/check_pine.py` passes.

### Done when

CI is green. The pull request body lists Scan `/3` as the version to publish. Scan `/1` and Scan `/2` are no longer imported.

### Drift lock

Do not change Scan combination order. Do not pin ScanStrict.

## PR-D — Table position, font, and width

Findings: F4.

Depends on: PR-C merged.

### Cause

`guideTable` is `table.new(position.bottom_left, 1, 1, …)`. Both `table.cell` calls omit `text_size`, so the Font size input does not apply. The lattice rows are appended to the same `liveText` cell, so the lattice list shares the info table, sits under the legend, and clips on the right.

### Files

- `pine/ElliottWave.pine`
- `pine/libraries/ElliottWaveExtras.pine` only if the indicator estimate would pass the checker limit
- `docs/pine-plan.md` only if Extras `/4` is required
- `tests/ElliottWave.Core.Tests/TableLayoutTests.cs` (new)

### Exact changes

1. Keep the info table at `position.bottom_left`.
2. Put the lattice and alternate list in a second table at `position.bottom_right`. The info cell no longer contains `latticeText` rows.
3. Both cells set `text_size = fontSize`. Pine `table.cell` accepts a positive integer size. The Font size input default is 14. Do not map the input onto `size.small` or `size.normal`.
4. Set `table.cell` `width` on both cells, as a percentage of the chart width. The info cell is at most 40. The lattice cell is at most 40. A lattice id longer than that cell wraps or clips inside the cell. The two tables do not cover each other.
5. Show chart reading Off still hides the info table. The lattice table follows the same toggle.
6. If the indicator estimate would pass 95,000, move the table writes to `ElliottWaveExtras/4` and pin that version.

### Tests

- `TableLayoutTests` reads the indicator and fails unless the lattice table position is `bottom_right`, both cells set `text_size`, and `liveText` no longer appends `latticeRows`.
- NestedImpulse lattice membership is unchanged.
- `python3 scripts/check_pine.py` passes.

### Done when

CI is green. The pull request body names the table positions, `text_size = fontSize`, and the width bound. No library publication is required unless step 6 applies.

### Drift lock

Do not drop lattice members to make the table fit. Do not change the reading text, only where it is drawn.

## Deferred

These stay out of PR-A through PR-D.

F6 Read, Score, and Phase guards, because those libraries do not otherwise need a new version in this plan:

- Read `markPattern` line 427, `bars`
- Read `pushIdeals` line 606, `ratios`
- Read `keptFib` line 821, `names`
- Score `pushNest` line 358, `pivots`
- Score `connectorFits` line 1022, `actionary`
- Phase `findPhaseChild` line 668, `nestFound`
- Phase `monoSide` line 728, `families`
- Phase `buildPhases` line 825, `families`

A later pull request publishes Read `/4`, Score `/4`, and Phase `/2` only when one of those libraries must change for another reason, or when a live chart hits one of these loops.

F7 stays an end-run check:

- TV-17: bias on swaps primary and alternate, and the opposite count stays in the lattice.
- TV-18: analyst IMP-4 fail text, and Deepen on the selected wave.
- TV-23: invalidation and wave-complete alerts fire once per key. Live ticks may leave this check open.

TV-19 through TV-22 stay on hold.

## End run

After PR-D merges, publish in this order, then compile the indicator once:

1. `ElliottWaveNest/4`
2. `ElliottWaveNestStrict/2`
3. `ElliottWaveScan/3`
4. `ElliottWaveExtras/4`, only if PR-B or PR-D required it

Then run the TradingView connector checks:

- GOOG 1D and NQ 30m, default inputs, Profile Strict, S-1 through S-5 on. No `array.get` error. A count or the existing empty notice shows.
- NQ 1D, pin time `2025-04-07`. If that time is before the 400-bar window, the unpinned count stays and the before-window notice shows. If the time is inside the window, the pin snaps to the latest bar at or before that time.
- CleanImpulse pin on bar 2 matches the C# result recorded in PR-B.
- The lattice list is readable and does not sit under the info table.
- F7 checks listed above.

## Out of scope

- TV-19 through TV-22
- Changing C# so Pine agrees
- ScanStrict
- Browser tests on each pull request
- Editing a published library version in place

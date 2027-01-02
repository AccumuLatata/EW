# Pine Script plan

TV-01 through TV-25 in this file are the contract for the TradingView indicator. Implement the pull requests in order. A pull request may do only what its section allows. If a section is wrong, edit this file in that pull request before changing code, and say why in the pull request body.

This plan starts from `main` at `f70cffc`. The Quantower plans stay finished. Do not reopen them to do this work. The rule catalog stays [rules.md](rules.md). A Pine pull request does not flip a Quantower status cell. It records the Pine result of that rule in the pull request body.

The LuxAlgo Pine script is not ported. The Pine code stays original. NEoWave stays out.

## What finished means

A trader pastes the indicator into TradingView, adds it to a chart, and gets the chart reading this repository already defines, inside the limits Pine Script v6 can host:

- A primary count and one structurally different alternate, including a count still in progress. Switching the shown count does not rescan.
- Every orthodox family in `docs/rules.md`: impulse, leading diagonal, ending diagonal, zigzag, double and triple zigzag, regular, expanded, and running flat, contracting, barrier, expanding, and running triangle, double three, and triple three.
- Subdivision down to the depth the last-bar search can finish. The default request is depth 3. The cap stays 5. TV-09 and TV-24 measure that search on TradingView. If a depth misses the 500 ms loop limit, this file lowers the supported depth before that pull request merges. Pine cannot catch a loop timeout and continue, so the running script does not fall back after the error.
- Degree names and glyphs from the catalog. The measured degree is the degree shown.
- Fibs, channels, the written reading, one invalidation price, and target zones, each able to be shown or hidden.
- Swings confirmed on a closed bar. The developing extreme is marked. A tick does not confirm a pivot and does not rescan.
- Optional session window, optional higher-timeframe bias that reorders and never deletes the opposite count, and a pinned origin entered by a chart click.
- A held count, saved scenarios, and a change log, restored from text the trader pastes into settings, because the script cannot write its own inputs.
- Alerts for invalidation and for a newly confirmed pivot. Each fires once per event key.
- A chart table that carries the reading, the rule checklist, the lattice, and the hold state. The table is the Pine form of the panel. It is not a second window.

The Quantower engine in `src/ElliottWave.Core` stays the oracle. The same bars and the same analysis settings must return the same primary family, origin bar, end bar, and invalidation as that engine, on every fixture the pull request names. A Pine result that disagrees is a defect in the Pine port. It is not a reason to change the C# engine.

## What this plan does not claim

These Quantower behaviors have no Pine equivalent. A pull request does not simulate them with a weaker gesture and call the simulation done.

- A separate reasoning panel, a screener, or any read of another chart’s published count. `SharedCounts` is an in-process slot.
- Hover hit-testing. Pine drawings do not receive the pointer.
- Pixel layout: minimum wave pixels, label hit pixels, and line hit pixels. Pine does not expose chart pixel coordinates.
- The Pointer menu and chart-click modes Pin origin, Force pivot, Deepen wave, Mark analyst pivot, and Move held pivot as mouse modes. The Pine forms are settings and chart-click time inputs, named in the pull requests that add them.
- A hold, scenario, or change log that survives a reload without pasted text. `var` state survives new bars in one run. A settings change or a reload resets it.
- Panel commands clicked on a row. A table cell cannot be clicked.
- The Basic-plan calculation budget of 0.5 seconds as a supported host. The supported hosts are plans whose calculation limit is at least 40 seconds. The status says Basic is unsupported. A calculation timeout is a TradingView runtime error. The script cannot recover from it.

## Pine limits the implementation must respect

These are platform limits, from the Pine Script v6 limitations page and the TradingView pricing page. They are not product preferences.

| Limit | Value | Required response |
| --- | --- | --- |
| Loop time | 500 ms on any one bar | The search runs on the last bar only. No loop walks the search once per historical bar. |
| Calculation time | 40 s on Essential, Plus, and Premium; 100 s on Ultimate; 0.5 s on Basic | Collect bars on every bar. Analyze once on the last bar. Do not claim Basic support. |
| Compiled size | 100,256 tokens per script. Imported library tokens do not count against the importing script. All libraries imported by one script together stay at or under 1,000,000 tokens. | Keep each script at or under 85,000 tokens after its pull request. Split before a script would pass that margin. The token budget section names the library that receives the moved code. |
| Recursion | A function cannot call itself | Every scanner walk is an explicit loop with a stack array. |
| Drawings | 500 lines, 500 labels, 500 boxes | Draw the shown count, visible degrees, and enabled evidence. Do not draw every lattice member. |
| Variables | 1,200 per scope | Keep scanner state in arrays and user-defined types. |
| Requests | 40 unique `request.*` calls, or 64 on Ultimate | Higher-timeframe bias aggregates chart bars locally. It does not spend a request per bar. |
| Chart window | 5,000 bars is the Quantower product cap, not a Pine platform cap | Window mode Chart uses the loaded bars and stops at 5,000, matching `SessionWindow.ChartCap`. |

`indicator()` sets `overlay = true`, `max_lines_count = 500`, `max_labels_count = 500`, and `max_boxes_count = 500`. Bar history lives in arrays. `max_bars_back = 5000` is set only if the script uses the history operator that far back.

## Host and files

| Path | Role |
| --- | --- |
| `pine/ElliottWave.pine` | The indicator. Created in TV-02. |
| `pine/libraries/` | Library sources. The git file is the current source. A published TradingView version is a snapshot and is never changed. |
| `pine/fixtures/` | Bar lists copied from `tests/corpus` and from the named C# fixtures. Created in TV-02. |
| `docs/pine-plan.md` | This contract. |
| `docs/rules.md` | The rule oracle. Read only, for this plan. |

The indicator is Pine Script v6. TV-11 is the pull request that first failed the 100,256 compiled-token limit. The scanners live in `pine/libraries/ElliottWaveScan.pine`. Nested chaining lives in `pine/libraries/ElliottWaveNest.pine`. The indicator imports these private publications and pins the exact version:

| Library | File | Import | Publication |
| --- | --- | --- | --- |
| ElliottWaveScan | `pine/libraries/ElliottWaveScan.pine` | `Accumu_Latata/ElliottWaveScan/3` | pending publication |
| ElliottWaveNest | `pine/libraries/ElliottWaveNest.pine` | `Accumu_Latata/ElliottWaveNest/4` | pending publication |
| ElliottWaveNestStrict | `pine/libraries/ElliottWaveNestStrict.pine` | `Accumu_Latata/ElliottWaveNestStrict/2` | pending publication |
| ElliottWaveScore | `pine/libraries/ElliottWaveScore.pine` | `Accumu_Latata/ElliottWaveScore/4` | pending publication |
| ElliottWavePhase | `pine/libraries/ElliottWavePhase.pine` | `Accumu_Latata/ElliottWavePhase/2` | pending publication |
| ElliottWaveRead | `pine/libraries/ElliottWaveRead.pine` | `Accumu_Latata/ElliottWaveRead/4` | pending publication |
| ElliottWaveExtras | `pine/libraries/ElliottWaveExtras.pine` | `Accumu_Latata/ElliottWaveExtras/5` | pending publication |

`ElliottWaveExtras/3` is published from `62ea2c1d035d947f66121ae334e86fa4cd794b91` at https://www.tradingview.com/script/AlOR0p11-ElliottWaveExtras/. The indicator pins `/5` until that publication is confirmed. `/4` stays the previous library source. `/5` keeps the `/4` imports and adds the Strict major-search hold, copy, and remap.

`ElliottWaveNest/3` is published from `0822e1bac35390498d74a4a851930996c9d216a7` at https://www.tradingview.com/script/qdZc1oZJ-ElliottWaveNest/. `ElliottWaveScore/3` is published from `09d54887034653b11b9d29c27dea16024b8bd1fb` at https://www.tradingview.com/script/fNFzBnKZ-ElliottWaveScore/. `ElliottWavePhase/1` is published from `9806770867b20e0b19d105fec40703100f083a1b` at https://www.tradingview.com/script/rQGsOlyi-ElliottWavePhase/. `ElliottWaveRead/3` is published from `56359443631a498c915f4d4fce98628363693427` at https://www.tradingview.com/script/CYy6AGHz-ElliottWaveRead/. The size guards publish Nest `/4`, Score `/4`, Phase `/2`, and Read `/4`. The indicator pins those versions. `ElliottWaveExtras/4` is not published yet, so that library imports Scan `/3`, Score `/4`, Phase `/2`, and Read `/4`, the same versions the indicator imports.

A published version `/n` is never changed. A later pull request that changes a library updates the git file at the same path and publishes `/n+1`. The indicator keeps the old import until the new publication path is confirmed, then pins that exact version. The commit each published version came from is recorded in the token budget section.

TV-14 does not publish `ElliottWaveScan/2`. `ElliottWaveNest/2` is published from `2d5e9b69dab3e99fe87cf29aa4f754a3ff4b7120`. The live default loop needs a faster chain, so the indicator pins `Accumu_Latata/ElliottWaveNest/3`. Nest `/3` is published from `0822e1bac35390498d74a4a851930996c9d216a7`. Nest `/3` keeps the same assembled chains. Orthodox keeps `Accumu_Latata/ElliottWaveScan/1` until `ElliottWaveScan/2` is published. Strict drops assembled nest nodes with `ElliottWaveNestStrict`. Scan does not pre-filter. Log length lives in `ElliottWaveScore/3`. `ElliottWaveScore/3` and `ElliottWaveNestStrict/1` are published from `09d54887034653b11b9d29c27dea16024b8bd1fb`. `ElliottWaveScan/2` indexes combination linking and keeps the same combinations, in the same order. The indicator pins Scan `/2` only after that publication.

## Token budget and library layout

This section is the compiled-size contract for TV-12 through TV-25. A later pull request follows it. If a measurement disagrees with a forecast here, that pull request edits this section before it adds code, and the pull request body prints the measurement.

### What was measured

TradingView reports a compiled-token count only when a script exceeds 100,256. A successful compile does not print the count. `mcp-tv-validate-pine-script` can return success for a script that a full compile later rejects, so a validate success is not a token measurement.

| Script | Tokens | Kind |
| --- | --- | --- |
| `pine/ElliottWave.pine` at TV-12 head `d9591fb` | 146,296 | Measured. Pine Editor compile, CE10117. 46,040 over the 100,256 limit. |
| TV-11 indicator plus 400 called pad lines | 101,183 | Measured. Full compile. The pad lines are `sink := sink + close * N.0` for N from 1 to 400, inside a called `padHeadroom()`. |
| One such pad line | 18 | Estimated. TV-10 full compiles were 108,173 tokens with 500 of those lines and 117,173 with 1,000. The difference is 18 tokens per line. The TV-11 pad was not remeasured at a second length, because the larger full compiles timed out. |
| TV-11 indicator, unpadded | 93,983 | Estimated. 101,183 minus 400 times 18. Headroom about 6,273. |
| TV-12 growth over TV-11 | 52,313 | Estimated. 146,296 minus 93,983. |
| `ElliottWaveScan/1` | under 100,256 | The library compiled and was published. The exact count was not reported. A pad measurement is still pending. |
| `ElliottWaveNest/1` | under 100,256 | Same. Compiled and published. Exact count pending. |

Source size is not the compiled size. The TV-12 indicator is 3,191 lines and 176,508 bytes. `ElliottWaveScan.pine` is 581 lines and 34,886 bytes. `ElliottWaveNest.pine` is 710 lines and 36,160 bytes. Those byte counts do not replace a compile.

### Component forecast for the TV-12 indicator

These rows split the measured 146,296 by where the code sits today. They are estimates, scaled from the measured total and the TV-11 remainder. They are not separate compiles.

| Component | Where it sits at `d9591fb` | Estimated tokens |
| --- | --- | --- |
| Host: inputs, bar arrays, fixtures, ATR, zigzag, last-bar control, plots | Indicator | 22,000 |
| Scoring, guideline fill, nested pool, selection, degree | Indicator, after the TV-11 library split | 38,000 |
| Phase, invalidation, cap, next wave, targets | Indicator | 28,000 |
| Chart reading: glyphs, labels, channels, fibs, context, checklist | Indicator, added in TV-12 | 52,000 |
| Remainder of the measured 146,296, not assigned to a row above | Indicator | 6,296 |
| Scanners | `ElliottWaveScan/1` | under 100,256, exact count pending. Not part of the 146,296. |
| Nested chaining | `ElliottWaveNest/1` | under 100,256, exact count pending. Not part of the 146,296. |

The five indicator rows add to 146,296. The library rows are outside that indicator measurement.

The indicator cannot stay one script. Moving only the TV-12 chart reading would leave the indicator near the estimated TV-11 size, about 94,000, with about 6,000 tokens of room. TV-13 through TV-25 need more room than that.

### Forecast for TV-13 through TV-25

Each row is the compiled growth if that pull request’s new code landed in the indicator. The layout below sends most of that growth to a library instead. The indicator then keeps the inputs, the stored-result calls, and the status text.

| Pull request | Indicator growth if the code stayed in the indicator | Where the tokens go |
| --- | --- | --- |
| TV-13 session, presets, degree visibility | 4,000 to 7,000 | Session filter and the Last N window stay in the indicator, about 2,000. Visibility checks and the price format join `ElliottWaveRead`, published as `/2` from the same path. Read `/1` stays unchanged. |
| TV-14 strict switches, log length, span | 6,000 to 10,000 | Span slice stays in the indicator, about 1,500. Strict and log measurement go to `ElliottWaveScanStrict` and `ElliottWaveNestStrict`. Orthodox keeps Scan `/1`. The live loop pins Nest `/3`. |
| TV-15 lattice table and clusters | 6,000 to 10,000 | The lattice helpers stay in the indicator. `ElliottWaveRead/3` is already published, and a Read `/4` pin would block the lattice until that publication. The indicator still imports Read `/3`. If a later compile measures the indicator above 85,000, the lattice helpers move to Read. |
| TV-16 pins and forced pivots | 3,000 to 5,000 | Zigzag change stays in the indicator unless the indicator measurement passes 85,000. Then the zigzag moves to a new swing library in that pull request. |
| TV-17 higher-timeframe bias | 3,000 to 6,000 | Bar aggregation stays in the indicator, about 1,500. The second analysis calls the existing libraries. |
| TV-18 analyst check and deepen | 4,000 to 8,000 | The family check and the deepen search stay in the indicator. Score `/4` cannot be pinned until it is published, and the static check rejects an unpublished pin. The indicator still imports Score `/3`. |
| TV-19 hold record | 8,000 to 14,000 | `ElliottWaveHold`, created in TV-19. |
| TV-20 hold update | 6,000 to 10,000 | `ElliottWaveHold`. |
| TV-21 scenarios, change log, pivot correction | 8,000 to 14,000 | `ElliottWaveHold`. |
| TV-22 held targets and pasted frame | 4,000 to 7,000 | `ElliottWaveHold` and `ElliottWavePhase`. |
| TV-23 alerts | 800 to 1,500 | Indicator. The check reads the cached invalidation. |
| TV-24 hardening and status sentences | 500 to 1,500 | Indicator. |
| TV-25 README and live chart | 0 | No Pine change unless a manual step fails. |

Indicator growth that this layout still leaves in the indicator is about 12,000 to 18,000 tokens across TV-13 through TV-24. After the TV-12 split, the indicator forecast is 28,000 to 40,000, including the user-defined-type packing the libraries need. Phase always moves to `ElliottWavePhase` in TV-12. If the indicator still measures above 70,000 after Score, Phase, and Read have moved, TV-12 splits again and names the new library file in that pull request.

### Library layout

A library may import an already published library. A library cannot import a library that is not published yet. Each new library below is self-contained, or it imports only `ElliottWaveScan/1` and `ElliottWaveNest/1`. The indicator passes arrays and scalars in an exported user-defined type. Library functions do not read indicator inputs or indicator globals.

The git file at each path below is the current source. A published `/n` is never changed. A later change publishes `/n+1` from the same path. The indicator pins the exact version.

| Library | Version | Commit | Import |
| --- | --- | --- | --- |
| ElliottWaveScan | 1 | `7c623d7d544a0e9b96a4987a86e444d35e6732b9` | `Accumu_Latata/ElliottWaveScan/1` |
| ElliottWaveNest | 1 | `7c623d7d544a0e9b96a4987a86e444d35e6732b9` | `Accumu_Latata/ElliottWaveNest/1` |
| ElliottWaveNest | 2 | `2d5e9b69dab3e99fe87cf29aa4f754a3ff4b7120` | `Accumu_Latata/ElliottWaveNest/2` |
| ElliottWaveScore | 1 | `9806770867b20e0b19d105fec40703100f083a1b` | `Accumu_Latata/ElliottWaveScore/1` |
| ElliottWaveScore | 2 | `2d5e9b69dab3e99fe87cf29aa4f754a3ff4b7120` | `Accumu_Latata/ElliottWaveScore/2` |
| ElliottWavePhase | 1 | `9806770867b20e0b19d105fec40703100f083a1b` | `Accumu_Latata/ElliottWavePhase/1` |
| ElliottWaveRead | 1 | `9806770867b20e0b19d105fec40703100f083a1b` | `Accumu_Latata/ElliottWaveRead/1` |
| ElliottWaveRead | 2 | `89615d4a89ebb6cdf66caefe98f40a562b198290` | `Accumu_Latata/ElliottWaveRead/2` |
| ElliottWaveRead | 3 | `56359443631a498c915f4d4fce98628363693427` | `Accumu_Latata/ElliottWaveRead/3` |
| ElliottWaveScanStrict | 1 | pending publication | `Accumu_Latata/ElliottWaveScanStrict/1` |
| ElliottWaveNestStrict | 1 | `09d54887034653b11b9d29c27dea16024b8bd1fb` | `Accumu_Latata/ElliottWaveNestStrict/1` |
| ElliottWaveNestStrict | 2 | pending publication | `Accumu_Latata/ElliottWaveNestStrict/2` |
| ElliottWaveScore | 3 | `09d54887034653b11b9d29c27dea16024b8bd1fb` | `Accumu_Latata/ElliottWaveScore/3` |
| ElliottWaveNest | 3 | `0822e1bac35390498d74a4a851930996c9d216a7` | `Accumu_Latata/ElliottWaveNest/3` |
| ElliottWaveScan | 2 | `ded12c6f655ee453301a48eb62ffae1842546dea` | `Accumu_Latata/ElliottWaveScan/2` |
| ElliottWaveScan | 3 | pending publication | `Accumu_Latata/ElliottWaveScan/3` |
| ElliottWaveExtras | 1 | pending publication | `Accumu_Latata/ElliottWaveExtras/1` |
| ElliottWaveExtras | 2 | `deebfceb9cb88f77b4b2128b4414e74710877e81` | `Accumu_Latata/ElliottWaveExtras/2` |
| ElliottWaveExtras | 3 | `62ea2c1d035d947f66121ae334e86fa4cd794b91` | https://www.tradingview.com/script/AlOR0p11-ElliottWaveExtras/ |
| ElliottWaveExtras | 4 | pending publication | `Accumu_Latata/ElliottWaveExtras/4` |
| ElliottWaveExtras | 5 | pending publication | `Accumu_Latata/ElliottWaveExtras/5` |
| ElliottWaveNest | 4 | pending publication | `Accumu_Latata/ElliottWaveNest/4` |
| ElliottWaveScore | 4 | pending publication | `Accumu_Latata/ElliottWaveScore/4` |
| ElliottWavePhase | 2 | pending publication | `Accumu_Latata/ElliottWavePhase/2` |
| ElliottWaveRead | 4 | pending publication | `Accumu_Latata/ElliottWaveRead/4` |

The import path is the expected path after a private publication. The publisher confirms the exact path. Until that confirmation, the pull request records the expected path and does not claim the script compiles on TradingView. After publication, this table records the commit the published source came from.

| Library | File | Expected import | Created in | Contents | Forecast tokens |
| --- | --- | --- | --- | --- | --- |
| ElliottWaveScore | `pine/libraries/ElliottWaveScore.pine` | `Accumu_Latata/ElliottWaveScore/1` | TV-12 | Scoring, guideline fill, nested pool, selection, degree, and the price helpers those functions call | 55,000 to 70,000 |
| ElliottWavePhase | `pine/libraries/ElliottWavePhase.pine` | `Accumu_Latata/ElliottWavePhase/1` | TV-12 | Phase, invalidation, cap, next wave, targets, visit window, and the helpers those functions call | 30,000 to 45,000 |
| ElliottWaveRead | `pine/libraries/ElliottWaveRead.pine` | `Accumu_Latata/ElliottWaveRead/1` | TV-12 | Glyphs, labels, wave lines, channels, fibs, context paint, checklist text, wave filter | 50,000 to 60,000. TV-15 leaves Read unchanged. |
| ElliottWaveScanStrict | `pine/libraries/ElliottWaveScanStrict.pine` | `Accumu_Latata/ElliottWaveScanStrict/1` | TV-14 | Copy of the Scan source, plus the Strict impulse filter. Scan `/1` stays imported for Orthodox. Log length lives in Score `/3`. | Scan size plus 4,000 to 8,000 |
| ElliottWaveNestStrict | `pine/libraries/ElliottWaveNestStrict.pine` | `Accumu_Latata/ElliottWaveNestStrict/1` | TV-14 | Copy of the Nest source, plus the nested checks Strict needs. Nest `/3` stays imported for the chain. | Nest size plus 3,000 to 6,000 |
| ElliottWaveHold | `pine/libraries/ElliottWaveHold.pine` | `Accumu_Latata/ElliottWaveHold/1` | TV-19 | Hold text, hold update, scenarios, change log, pivot correction, pasted frame | 30,000 to 50,000 |
| ElliottWaveChecklist | `pine/libraries/ElliottWaveChecklist.pine` | `Accumu_Latata/ElliottWaveChecklist/1` | The pull request that measures Read above 85,000 | Checklist text and fib guideline text moved out of `ElliottWaveRead` | the tokens removed from Read |
| ElliottWaveExtras | `pine/libraries/ElliottWaveExtras.pine` | `Accumu_Latata/ElliottWaveExtras/5` | The token-limit split after TV-25 | Lattice and cluster computation, pin and forced-pivot resolution, coarse recovery, higher-timeframe aggregation and reselect helpers, analyst check and deepen helpers, nested drawing that skips an empty context chain, and the Strict major-search hold, copy, and remap | under 95,000. `/3` is published from `62ea2c1d035d947f66121ae334e86fa4cd794b91`. `/5` is pending publication. |

The Score forecast follows the TV-12 split at `3a7704f`: 1,513 lines, 74,035 bytes, and 107 `export` lines, including helper copies. Exported functions always count toward the library. A helper stays unexported unless the indicator calls it. The Read forecast is source-based on the same split: 1,069 lines and 68,579 bytes. If a Read measurement is above 85,000, the overflow library is `pine/libraries/ElliottWaveChecklist.pine`.

TV-12 indicator imports, after publication:

```
import Accumu_Latata/ElliottWaveScan/1 as scan
import Accumu_Latata/ElliottWaveNest/1 as nest
import Accumu_Latata/ElliottWaveScore/1 as score
import Accumu_Latata/ElliottWavePhase/1 as phase
import Accumu_Latata/ElliottWaveRead/1 as read
```

The indicator keeps bar collection, fixtures, ATR, the zigzag, the call into `scan.scanAll`, the nested loop that calls `nest.chainMode` and `nest.promoteCombos`, invalidation and target drawings, the table cell, and the data-window plots. It does not keep the scoring bodies, the phase bodies, or the chart-reading bodies.

Publish steps, in this order:

1. Publish `ElliottWaveScore.pine` privately. Copy the import path from the publication page.
2. Publish `ElliottWavePhase.pine` privately. Copy the import path.
3. Publish `ElliottWaveRead.pine` privately. Copy the import path.
4. If a copied path differs from the expected path above, the indicator import changes to the copied path. The library source does not change for a username or version spelling.
5. Compile the indicator in the Pine Editor. A token overflow names the script and the count. That script is split again before the pull request is done.
6. A later change to a published library updates the git file at the same path and publishes `/n+1`. The previous `/n` stays importable. The indicator keeps the old import until the new publication path is confirmed, then pins that exact version. The publication table records the commit.

Each library and the indicator stay at or under 85,000 tokens. The 15,256-token gap under 100,256 is the margin for a later fix in the same script. The sum of imported library tokens stays under 1,000,000.

### Whether the full scope still fits

The full scope in this file still fits the Pine compiled-token limits if the code is split as this section says. The limit is per script. The forecast libraries, plus the two published libraries, stay under the 1,000,000 imported-token cap. `ElliottWaveChecklist` is created only if Read measures above 85,000.

The full scope does not fit if TV-12 through TV-25 keep adding analysis, chart reading, and hold text to the indicator. The TV-12 indicator is already 146,296 tokens.

These parts of the finished product still do not fit Pine, and a library split does not create them:

- Hover hit-testing, pixel layout, a separate panel, and a hold that survives a reload without pasted text. This file already excludes them.
- A compiled script above 100,256 tokens. That script must be split. It cannot be saved.
- The 500 ms loop limit and the plan calculation limit. A token split does not make a slow search finish. TV-09 and TV-24 still measure those limits, and this file still lowers the supported depth or window if a measurement fails.
- The Basic plan calculation budget. The supported hosts stay the plans named above.

A forecast in this section is not a compile. TV-12 is not done until the Pine Editor compiles the indicator and each new library, and a pad compile records each count that a successful compile does not print.

TV-13 source estimate, not a compile: `pine/ElliottWave.pine` is 882 lines and 51,791 bytes, up from 735 lines after the TV-12 split. `pine/libraries/ElliottWaveRead.pine` is 1,086 lines and 67,824 bytes, up from 1,069 lines and 68,579 bytes. The indicator estimate stays inside the 4,000 to 7,000 token row. Read stays inside 50,000 to 60,000 until a compile says otherwise. If Read measures above 85,000, the overflow library is `ElliottWaveChecklist`.

## Oracle and proof

TradingView does not run in this repository’s CI. `dotnet test ElliottWave.sln` stays the Quantower gate and must still pass. It does not prove the Pine script.

Each Pine pull request proves its fixtures on a TradingView chart:

1. Set the Fixture input to the fixture name. Fixture mode analyzes the fixture arrays. It does not replace the host chart’s candles. The table prints the reading. Overlay drawings of fixture pivots stay off, because fixture bar indexes are not the host chart’s bar indexes.
2. Set the analysis inputs the fixture names. Corpus fixtures use the settings in the corpus section, not the live-chart defaults.
3. Record family, degree, origin bar, end bar, phase, invalidation, next-wave sentence, normalized score when that pull request scores, and the notice.
4. Compare those fields with `ElliottWaveAnalyzer` on the same bars, with volume 1 and tick size 0.01. The pull request body prints both results. A live chart uses `syminfo.mintick`. A fixture proof does not.

A pull request is not done while a named fixture disagrees. The live-chart pull request repeats the corpus on a real symbol and records the symbol, the period, and what the chart showed.

Corpus files, already in `tests/corpus`:

| Fixture | Bars | Depth | Expected primary |
| --- | --- | --- | --- |
| CleanImpulse | `100,120,110,160,145,175` | 1 | Impulse, Minuette, origin 2, end 5, invalidation 145, next wave 4 |
| GapImpulse | same prices, gap after bar 2 | 1 | Same reading as CleanImpulse |
| SuffixZigzag | `90,120,100,150,125,175` | 1 | Impulse, Minuette, origin 2, end 5, invalidation 125, next wave 4 |
| NestedImpulse | `100,130,110,170,140,190,170,180,150,180,160,250,200,300,270,285,240,280,250,360,310,400` | 3 | Impulse, Minuette, origin 0, end 21, invalidation 190, complete |
| DeclineThenCorrection | `400,340,370,280,310,240,280,255,300` | 1 | Barrier triangle, Subminuette, origin 3, end 8, invalidation 262.5 |

Anchor for every corpus row is Minute. The corpus lock in `ElwaveLockTests` uses ATR length 3, ATR multiple 0.05, window 400, max swing step 5, volume 1, and tick size 0.01. Point bars have open, high, low, and close equal to the listed price, one minute apart, starting at `2026-06-01T14:00:00Z`. Live-chart defaults stay ATR length 14 and ATR multiple 1.5. Those defaults are not the corpus settings. On CleanImpulse, ATR 14 and multiple 1.5 return a Wave 1 impulse from bar 0 to bar 5, which is not the corpus reading.

CleanImpulse at the corpus settings is a developing Wave 3 impulse: origin 2, end 5, pivots 2, 3, 4, 5, invalidation 145, next `wave 4`. The completed impulse from bar 0 to bar 5 is a different lattice member. Pull requests before TV-11 check the completed scan. They do not claim corpus origin 2.

The CleanImpulse prefix `100,120,110,160,145` at the corpus settings is a Wave 4 impulse: origin 0, end 4, invalidation 120, next `wave 5`.

DeclineThenCorrection invalidation 262.5 is the tick-0.01 rounding. Tick size 1 rounds that invalidation to 262.

## Invariants

These hold for every pull request after TV-01.

1. `dotnet test ElliottWave.sln` passes. The pull request body records the test count. A Pine change does not edit C# to make a fixture agree.
2. A hard rule or a position rule sets validity. A guideline only changes the score, unless its Strict switch is on.
3. Position rules live in one Pine function, the port of `Rules/PatternPositions.cs`. Scanners call it. They do not copy it.
4. The chart draws a stored result. Drawing code does not decide whether a count is valid.
5. The same bars and the same settings return the same primary and the same alternate.
6. A confirmed swing does not move. Only the developing extreme can. ATR and the zigzag start at the first loaded bar. They are not reseeded at the window.
7. Historical bars only append to the bar arrays. The search runs on `barstate.islast`. On the realtime bar it runs again only when that last bar confirms. A realtime tick updates the last price and the developing extreme display. It does not call the search.
8. Display inputs listed in TV-13 do not change the stored count.
9. Search limits and guideline weights stay the values in `docs/rules.md`. A pull request that needs a different Pine search limit edits this file first, in the same pull request, and names the fixture and the measured loop time.
10. No new pattern family, no NEoWave, no LuxAlgo port, and no guideline-weight retune.
11. A lower degree is never relabeled as the requested anchor. The notice names the measured degree and the requested anchor when they differ.
12. The chart states each Pine limit that changed the Quantower behavior: pasted hold text, no hover, no pixel cull, no second window, and the supported depth when this file lowered it after a timing measurement.

## Decisions locked for the Pine host

- Analysis settings match the Quantower names and defaults in `README.md`, except the exclusions in this file and the Count default below.
- Count defaults to Preferred. Preferred is the primary. Primary and Alternate remain accepted values. The README table still says Primary because that is the Quantower input. The Pine default is Preferred.
- Show channels defaults to On. Channel degree defaults to Top. Show fibs defaults to Off. Show targets defaults to Off. Show chart reading defaults to On. Show reasoning defaults to Off. Show context defaults to On. Show invalidation defaults to On.
- Window mode defaults to Last N bars. Window bars defaults to 400. Chart mode caps at 5,000.
- Depth defaults to 3. Anchor degree defaults to Minute. Max swing step defaults to 5 and clamps to 1..11.
- Profile defaults to Orthodox. Strict switches default to Off.
- Bias defaults to Off. Higher-timeframe multiple defaults to 15.
- Hold text, scenario text, frame snapshot, pin time, and analyst pivot times default to empty.
- Log scale defaults to Off. Analyst mode defaults to Off.
- Live-chart invalidation rounding uses `syminfo.mintick`. Fixture proofs use tick size 0.01.
- Session defaults are 09:30 to 16:00, America/New_York, and they apply only when window mode is Regular session.
- The developing label has no question mark.
- One drawn invalidation. A directional cap is named in the reading and is not that line.
- Higher-timeframe bias uses `Trend.Of`: an impulse or diagonal implies its own direction, a zigzag, flat, double zigzag, or triple zigzag implies the opposite direction, and a triangle, double three, or triple three is neutral.

## How to open each pull request

- Branch from the previous pull request’s head until that pull request merges, then retarget to `main`. The branch name follows `cursor/<pr-id>-<short-name>-1b2c`.
- The pull request title is the heading below, without the number of this plan’s section.
- The body starts with the PR id, for example `TV-02`, then copies this section’s goal, in-scope list, and out-of-scope list.
- The body ends with the done-when checks, marked pass or fail, and the fixture table with the C# result and the Pine result.
- No extra pattern, setting, or drawing is added because it seems small.

## Order

TV-01, then TV-02 through TV-25 in order. Do not start a pull request before its dependency is merged. Do not combine two of these pull requests to save a review. The token budget amendment lands before the TV-12 library split. TV-13 does not start before that split is merged.

TV-01 is this plan.

---

## TV-01 — Pine plan

Status: this pull request.

Goal: lock the possible scope, the exclusions, the oracle, and the pull request order before any Pine file is added.

In scope:

- This file.
- A README sentence that names this file as the TradingView contract.

Out of scope: any `.pine` file, any engine change, any rule-catalog edit.

Done when this file is on the branch and the README names it.

Drift lock: do not start TV-02 in this pull request.

---

## TV-02 — Indicator scaffold and fixture bars

Depends on TV-01 merged.

Goal: a Pine v6 overlay that loads bars, refuses to search yet, and can show a fixture’s prices on the chart table.

In scope:

- Create `pine/ElliottWave.pine` with `//@version=6` and the `indicator()` limits in this file.
- On every bar, append time, open, high, low, close, and volume to arrays. Keep at most 5,000 bars. Drop the oldest bar when the cap is hit, and set the notice `Chart cap was hit.`
- On the last bar, draw a table at the top right. The table says `Elliott Wave`, the bar count, and `Search not started.`
- Add inputs that later pull requests will read, with the defaults in this file: ATR length, ATR multiple, window bars, max swing step, anchor degree, depth. Window mode waits until TV-13. Do not add display inputs yet.
- Create `pine/fixtures/` with one text file per corpus fixture. Each file contains the bar prices, volume 1, tick 0.01, ATR length 3, ATR multiple 0.05, and the expected reading copied from `tests/corpus`.
- The status table names the loaded fixture only when the input `Fixture` is set. The default is empty, and an empty value uses the chart’s own bars. Fixture mode prints the fixture bar count in the table. It does not draw fixture pivots on the host chart.

Out of scope: zigzag, any pattern, labels, alerts, holds.

Done when the script compiles in the Pine Editor, Fixture CleanImpulse makes the table show bar count 6, and the table says the search has not started. The pull request body includes a screenshot or the table text.

Drift lock: do not scan for waves in this pull request.

---

## TV-03 — ATR zigzag

Depends on TV-02 merged.

Goal: the same confirmed swings the C# zigzag returns, including a developing last extreme.

In scope:

- Port Wilder ATR and the reversal distance `ATR * multiple`, matching `Swings/Atr.cs`.
- Port `Swings/ZigZag.cs` as a loop. A pivot confirms only on a closed bar. The last extreme is developing while the bar is open, and while the last loaded bar is the forming bar.
- Run ATR and the zigzag from the first loaded bar. The window does not reseed them.
- Keep the last 64 swings of scale 0. When older swings are dropped, the notice is `Swing cap was hit.`
- On the last bar, the table lists each kept swing: bar index, time, high or low, price, and confirmed or developing.
- A confirmed swing’s bar index and price stay the same when one later fixture bar is appended. The pull request records CleanImpulse before and after a seventh bar.

Out of scope: pattern search, a second swing scale, forced pivots.

Done when CleanImpulse at ATR length 3 and multiple 0.05 returns swings `0:100, 1:120, 2:110, 3:160, 4:145, 5:175`, the last swing is developing, and appending a bar does not move a confirmed swing. The pull request body prints the C# swing list beside the Pine list. The live default ATR 14 and multiple 1.5 is not this fixture.

Drift lock: do not drop a confirmed swing to make a later count prettier.

---

## TV-04 — Impulse hard rules

Depends on TV-03 merged.

Goal: accept and reject monowave impulses with the same hard rules as the C# impulse checker.

In scope:

- Port `PriceMath` equality, including the epsilon `max(1e-8, abs(scale) * 1e-9)`.
- Port impulse checks IMP-1, IMP-2, IMP-3, IMP-4, IMP-5, IMP-12, and IMP-14. IMP-4 uses wicks from the bar after wave 3’s end through wave 4’s end. A touch invalidates.
- A truncated fifth remains valid. The result records that it is truncated.
- Port the impulse scan as nested loops, not recursion. Max swing step clamps to 1..11. The walk uses odd index steps, as `ImpulseScanner` does. A leg must be the extreme of its span.
- Search both directions. Keep every valid completed impulse whose pivots are in the kept swing list.
- The table lists each valid impulse: direction, pivot bars, and truncated or not. It does not yet choose a primary.

Out of scope: ranking, drawing wave labels, any other family, subdivision, guidelines.

Tests, recorded against the C# checker on the same pivots:

- CleanImpulse yields a valid bullish impulse.
- A wave 2 that touches the origin is invalid.
- A wave 3 that ties for shortest is invalid.
- A wave 3 that is shortest in percent is invalid.
- A wave 4 wick into wave 1 is invalid.
- A wave 3 that does not exceed wave 1 is invalid.
- A truncated fifth that otherwise passes remains valid.
- A pivot sequence that does not alternate is invalid.

Done when those eight checks match the C# result and the CleanImpulse completed scan, at the corpus settings, finds the six-pivot impulse from bar 0 to bar 5. The developing origin-2 count is a phase and stays out of this pull request.

Drift lock: do not add a guideline score to accept or reject an impulse.

---

## TV-05 — Primary, alternate, and impulse drawing

Depends on TV-04 merged.

Goal: one primary impulse, one structurally different alternate, and the first chart labels.

In scope:

- Until TV-10, rank completed valid impulses by latest end, then earlier origin, then bullish before bearish. TV-10 replaces this rank with COUNT-1 after COUNT-6, COUNT-7, and COUNT-8. The pull request body says that this temporary rank is in force.
- Port COUNT-2: the alternate differs in family or in at least two pivots. A one-bar shift is not enough. With only impulses, the alternate is the best impulse that differs in at least two pivots.
- Draw the primary completed impulse as lines between pivot bars and prices. Label the pivots with Intermediate motive glyphs `(1)` through `(5)` until TV-09 assigns degree. Fixture mode prints those pivot bars in the table and does not draw them on the host chart. A live chart draws them.
- The developing end uses a hollow mark. The label text has no question mark.
- The table names primary pivot bars and alternate pivot bars, or says there is no diverse alternate.
- Count options are the constant strings Primary and Alternate. Preferred is added in TV-15. Switching Count redraws from the stored result.

Out of scope: other families, degree names, fibs, channels, invalidation line, nested children, live phases, corpus origin 2.

Done when CleanImpulse at the corpus settings draws, or in fixture mode prints, the completed impulse from bar 0 to bar 5, the labels are Intermediate glyphs, and Count Alternate either draws a second impulse or says there is no diverse alternate. The pull request prints the C# completed-impulse pivot bars beside the Pine pivot bars.

Drift lock: do not label the count with Minute glyphs before degree exists.

---

## TV-06 — Zigzags and flats

Depends on TV-05 merged.

Goal: completed corrective monowaves, ranked against impulses only after TV-10. Until then, a corrective becomes primary only when no impulse ends on the same latest swing.

In scope:

- Zigzag shape: ZIG-4 and ZIG-5. A touch of A’s origin is still a zigzag. A trade beyond it is not. C beyond A is recorded for the later score. It does not invalidate.
- Double zigzag ZIG-6 and triple zigzag ZIG-7, with ZIG-8.
- Flat classifier FLT-2, FLT-3, FLT-4, FLT-5. The flat floor is 90%. Regular, expanded, and running bands do not overlap. C does not decide the regular class.
- Monowave legs are enough. Child patterns stay empty.
- Completed patterns only.
- Draw corrective labels with Intermediate glyphs `(A) (B) (C)` and `(W) (X) (Y)`. The table names the flat kind.
- Until TV-10, selection stays latest end, then the TV-05 impulse rank. A corrective wins only when its end is later than every valid impulse end. When two correctives share that end, origin, and direction, the one with more pivots wins, so a joined zigzag is not replaced by a monowave that skips its internal pivots. If the pivot counts also match, the higher family code wins, so a flat is named ahead of a zigzag on the same pivots. TV-10 replaces this tie break with the score.

Out of scope: triangles, combinations, diagonals, 5-3-5 enforcement, guidelines GDE-11, GDE-17, and GDE-18, partial phases.

Done when a textbook zigzag fixture from the C# zigzag tests is accepted, a B beyond the origin is rejected, the three flat classes match the C# classifier on the C# flat fixtures, and the CleanImpulse completed scan at the corpus settings is still the impulse from bar 0 to bar 5. The pull request body names each C# test whose pivots were replayed.

Drift lock: do not reject a zigzag because its A leg is not subdivided.

---

## TV-07 — Triangles and combinations

Depends on TV-06 merged.

Goal: sideways patterns, and the one position table every later family uses.

In scope:

- TRI-3, TRI-4, TRI-5, TRI-6 on five monowave legs. Boundaries run through A–C and B–D. Running is a flag.
- COM-1, COM-2, COM-4, COM-5. Sideways means the catalog measurement: the price distance from the start of W to the end of the last actionary wave is at most the price length of W.
- Create the position-table function. It lists: triangle in wave 4, wave B, the last actionary component of a combination, or the final X; never in wave 2; at most one triangle in a combination; ending diagonal only in 5 or C; leading diagonal only in 1 or A.
- Enforce the table when the triangle is the whole count or a component of a combination. The live nested search calls the same function in TV-09.
- A directional pair of zigzags stays the double zigzag from TV-06.
- Draw the two triangle boundaries when a later pull request turns channels on. This pull request may draw those two boundaries for the shown triangle so the class can be checked. TV-12 takes over channel drawing.
- The contracting and expanding fixtures keep the C# bar spacing, because the boundary intersection uses the bar index. Bars between those pivots hold a price that leaves the extreme on the C# bar.
- When more than 80 combination components are present, link the latest-ending component of each family from each start. NestedImpulse has 76 components, so that fixture links every component and matches the C# alternate. C# keeps the best-scoring component of each family from each start when more than 40 components are present. Pine uses 80 because the latest-ending cut at 40 drops the NestedImpulse alternate. A live daily chart can exceed 80 components, and linking every component there exceeds the calculation budget.
- DeclineThenCorrection at depth 1 and the corpus settings is the corpus check: barrier triangle, origin 3, end 8, invalidation 262.5. Invalidation itself lands in TV-11. This pull request checks family, origin, and end. Two running barrier triangles end on bar 8, from bar 1 and from bar 3. The earlier-origin tie would return bar 1. Until TV-10 adds the score, two triangles of the same family that share the latest end keep the later origin, so this corpus check returns bar 3.

Out of scope: diagonals, subdivision, thrust targets, E as a triangle.

Done when DeclineThenCorrection at the corpus settings returns a barrier triangle from bar 3 to bar 8, a contracting fixture and an expanding fixture match the C# class, a triangle in a supplied wave-2 slot is rejected by the position table, and the CleanImpulse completed primary stays the impulse from bar 0 to bar 5.

Drift lock: do not special-case “no triangle in wave 2” inside a scanner. Call the position table.

---

## TV-08 — Diagonals

Depends on TV-07 merged.

Goal: pivot overlap is legal only as a diagonal, in the positions the table allows.

In scope:

- DIA-3, DIA-4, DIA-5, DIA-8, DIA-9.
- DIA-3 overlap is the wave-4 pivot inside the price span of the wave-1 pivots. A wick overlap without that pivot overlap stays an invalid impulse and is not a diagonal.
- An overlapping five that meets the diagonal rules is a diagonal. The same five with no pivot overlap remains an impulse when the impulse rules hold.
- When the diagonal is the whole count, record contracting or expanding and leave ending versus leading unassigned. TV-09 assigns the top-level label.
- The contracting proof fixture is pivots `100, 130, 115, 135, 122, 132`.
- Labels use Intermediate motive glyphs. The table says contracting or expanding diagonal.

Out of scope: requiring zigzag legs, the nested search, throw-over scoring, assigning Ending or Leading without a parent slot.

Done when the contracting fixture is invalid as an impulse and valid as a contracting diagonal, and the TV-04 wick-overlap pivots are invalid as an impulse and are not a diagonal. Those pivots are the ones in `Wick_overlap_is_not_a_diagonal`: wave 4 is the low at 130, and the wick to 119 is not a pivot. The zigzag of the TV-04 bars places the swing on that wick, and `DiagonalScanner` on those swings returns an expanding diagonal. The wick check uses the supplied pivots.

Drift lock: do not loosen IMP-4.

---

## TV-09 — Nested degrees

Depends on TV-08 merged.

Goal: a wave is valid only when its required internal pattern exists, down to the depth the search finishes.

In scope:

- Iterative nested assembly. A span parses to a pattern whose children parse to the families the parent leg allows. Beam width 8 per span. Depth default 3, max 5. A request above 5 clamps to 5.
- IMP-6, IMP-7, IMP-8, IMP-9, IMP-10, IMP-11.
- ZIG-1, ZIG-2, ZIG-3, FLT-1, FLT-6, TRI-1, DIA-6, DIA-7, COM-3.
- DEG-1, DEG-2, DEG-4, DEG-5, DEG-6. Degree uses the catalog percent bands. Glyphs come from the catalog table. Children step one degree down from the measured degree.
- A top-level diagonal with zigzag legs is Ending. One with a 5-3-5-3-5 internal form is Leading. One whose legs are monowaves at the bottom degree is Ending.
- At the bottom degree, a leg may be a monowave. Above that, the structure rules apply.
- Swing scales follow SWG-1. Each further scale multiplies the ATR multiple by 2.5 while that scale still has at least 6 swings. Depth 1 uses scale 0 only. Depth above 1 uses scale 0 for the bottom degree and scale 1 for the top degree. A further coarser scale is searched when it still holds a swing older than the scale-0 cap, and that older swing may be an endpoint. Each scale keeps at most 64 swings. When a coarser scale is truncated, the notice names that scale.
- DAY-12: when depth is above 1 and the nested search finishes and returns no count, show the depth 1 count and say nested waves were not found.
- Measure the NestedImpulse depth-3 search on TradingView before this pull request is declared done. If that search exceeds the 500 ms loop limit, stop at the deepest depth that finishes, set the default depth input to that depth, and edit this file to say so. Do not claim the script recovers from the timeout. Do not return a depth 1 count labeled as depth 3.
- NestedImpulse at depth 3 must contain the nested impulse from bar 0 to bar 21, degree Minuette, with children. This pull request does not require that impulse to be the primary. COUNT-6, which makes it primary, lands in TV-10.

Out of scope: guideline scores, COUNT-6, degree visibility inputs, partial phases, context chain, corpus primary lock.

Done when CleanImpulse at depth 1 still finds the completed impulse from bar 0 to bar 5, NestedImpulse at depth 3 contains the nested Minuette impulse from bar 0 to bar 21, a wave-3 child that is not an impulse is rejected, and a triangle in wave 2 is rejected by the live search. The pull request body records the depth that finished, the measured result, and the host plan used for the chart check.

Drift lock: do not raise the depth cap. Do not invent a degree name.

---

## TV-10 — Guideline catalog and normalized score

Depends on TV-09 merged.

Goal: every guideline in the catalog is stored on the pattern, and families rank on the normalized score.

In scope:

- Port the weights table exactly. The numbers do not change.
- IMP-13, DIA-10, TRI-7, TRI-8, COM-6, COM-7.
- GDE-1 through GDE-23, including the measurements TV-06 left unscored.
- Normalized score as `docs/rules.md` defines it. Penalties apply after normalization. The result clamps to 0..100.
- COUNT-6, COUNT-7, and COUNT-8. Child score share 0.30. Frequency penalty 4. Coverage floor 40.
- Volume scoring runs only when a loaded bar has volume greater than zero. Otherwise GDE-14 stays out of the denominator.
- The momentum proxy is the close-to-close slope.
- Tick size for GDE-12 and TRI-8 is 0.01 on fixture proofs and `syminfo.mintick` on a live chart.
- After this pull request, primary selection is COUNT-1 after COUNT-6, COUNT-7, and COUNT-8. Alternate remains COUNT-2. COUNT-6 is required here: on NestedImpulse the nested impulse ranking score is 43.85 and the Minute double zigzag ranking score is 66.93, and the impulse is primary only because COUNT-6 prefers the covering motive.
- The table lists each stored guideline: id, measured ratio, ideal, and points.

Out of scope: drawing fibs and channels, Strict switches, partial phases, log scale, corpus origin 2.

Done when NestedImpulse at depth 3 and the corpus settings has primary Impulse, Minuette, origin 0, end 21, normalized score 48.67 within 0.1. DeclineThenCorrection has primary BarrierTriangle, origin 3, end 8. CleanImpulse completed-scan scores match C# within 0.1. The CleanImpulse proposal primary, origin 2, waits for TV-11. A deep wave 4 remains valid and scores lower. The pull request body prints both scores.

Drift lock: do not make a guideline into a hard rule.

---

## TV-11 — Live phase, invalidation, and targets

Depends on TV-10 merged.

Goal: the count a trader acts on has a phase in progress, one invalidation, and a target zone.

In scope:

- Phases for each family, as the catalog count-selection section describes. The last pivot of an incomplete phase is developing.
- Invalidation and the directional cap follow the invalidation table. A bullish invalidation rounds down to the tick. A bearish invalidation rounds up. A touch invalidates. Fixture proofs use tick 0.01.
- DAY-3: at most one drawn invalidation price. The reading names the rule.
- DAY-4 targets: a fib cluster is one zone. A triangle thrust is the TRI-8 zone. If neither lies ahead, mark the nearest guideline price ahead whose distance is at most 4 times the latest ATR. If none exists, draw no target and say `no target zone` when targets are shown.
- DAY-27 visit window, using stored duration ratios. When no duration can be projected, the price zone stays to the right of the latest bar, within the 500-bar forward drawing limit.
- Corpus invalidation and next-wave checks: CleanImpulse invalidation 145 and next `wave 4`. NestedImpulse invalidation 190 and the complete next-wave sentence. DeclineThenCorrection invalidation 262.5.
- Show invalidation defaults to On. Show targets defaults to Off. This pull request adds Off and Selected. TV-15 adds Clusters and Both.

Out of scope: alerts, holds, session window, hover.

This pull request also splits the compiled script. The single indicator exceeded 100,256 compiled tokens once phases were added. Scanners moved to `ElliottWaveScan` and nested chaining moved to `ElliottWaveNest`. The published import paths are in the host table above.

Done when CleanImpulse at the corpus settings is Impulse, origin 2, end 5, phase Wave 3, invalidation 145, next `wave 4`. NestedImpulse invalidation is 190. DeclineThenCorrection invalidation is 262.5 at tick 0.01. The prefix `100,120,110,160,145` is Impulse, origin 0, end 4, phase Wave 4, invalidation 120, next `wave 5`. A tick does not change the stored invalidation price. The pull request body prints the C# phase beside the Pine phase.

Drift lock: do not draw a second invalidation line.

---

## TV-12 — Chart reading and evidence

Depends on TV-11 merged.

Goal: the chart can be read without a separate panel.

In scope:

- Degree colors and glyph sizes follow the catalog tables. Pine line width is an integer, so the highest painted degree uses width 3, the next uses 2, and each lower painted degree uses 1.
- Label plates use `color.rgb(28, 28, 30, 10)`. Pine transparency 10 is the Pine form of Quantower alpha 230. Label text uses `color.rgb(245, 245, 245)`. Font size defaults to 14. A lower degree is 2 pixels smaller, with a floor of 10, or the font size when the font size is below 10.
- A label may set `tooltip` to the wave name. That tooltip is not the Quantower hover overlay, and this pull request does not add hover drawings.
- Label stack cap 3. The status says `labels capped` when paint omits one.
- Show wave lines defaults to On. There is no minimum-pixel cull. The status says pixel culling is unavailable.
- Channels: measured on bar index, drawn from those bar indexes. Show channels defaults to On. Channel degree defaults to Top. Top draws a stored channel only when no child of the shown pattern owns that channel.
- Fibs: Show fibs defaults to Off. When on, each fib line shows its stored ratio. Overlapping ratio labels keep one label, using the catalog order: emphasized first, then nearer the latest close, then the earlier line.
- Context chain, DAY-13. Show context defaults to On. Context lines use the degree color at alpha 110. Context fibs, channels, targets, and invalidation stay undrawn.
- Show chart reading defaults to On. The table shows the selected reading, the invalidation, and the next wave. Show reasoning defaults to Off. When it is on, the table also shows the alternate reading.
- The table lists the shown count’s hard rules with pass or fail, and the guidelines with the measured ratio. It does not recompute a score.
- A Wave input selects one wave of the shown count by label. The table then filters the checklist to that wave. This is the Pine form of selecting a wave. It is not hover.

Out of scope: hover, pixel density, panel window, degree visibility inputs.

This pull request also splits the compiled script. Head `d9591fb` compiled to 146,296 tokens. The chart reading moves to `ElliottWaveRead`. Scoring and selection move to `ElliottWaveScore`. Phase, invalidation, and targets move to `ElliottWavePhase`. The indicator keeps `Accumu_Latata/ElliottWaveScan/1` and `Accumu_Latata/ElliottWaveNest/1`. The expected imports and the publish order are in the token budget section.

Done when NestedImpulse at depth 3 shows nested labels, the context chain does not change the primary, turning fibs on draws the stored ratios, and the table’s invalidation price equals the drawn line. The pull request body records the NestedImpulse label count and channel count from Pine. The indicator and each new library compile, and each stays at or under 85,000 tokens.

Drift lock: do not add hover. Do not change the primary to make the drawing cleaner.

---

## TV-13 — Session, presets, and display toggles

Depends on TV-12 merged.

Goal: a one-minute chart stays usable, and display choices do not change the count.

In scope:

- Window mode: Chart, Last N bars, Regular session. Chart uses loaded bars, capped at 5,000. Regular session defaults are 09:30 to 16:00, America/New_York. Bars outside the session are not passed to ATR, swings, or time ratios.
- Presets: Intraday sets anchor Minute and visible degrees Subminuette, Minuette, Minute. Swing sets anchor Minor and visible Minuette, Minute, Minor. All shows every degree the search produced. Custom leaves the degree inputs alone. Changing anchor or depth after a preset sets the preset to Custom.
- Visible-degree inputs, one per catalog degree. Hiding a degree removes its labels and lines. It does not remove the degree from the stored result.
- Show counted degrees defaults to On. While it is on, the shown count’s degrees are painted even when the preset boxes differ. Turning a degree box off switches it off.
- Display inputs that redraw and do not change the stored count: Count, Wave, Show fibs, Show channels, Channel degree, Show wave lines, Show context, Show chart reading, Show reasoning, Show invalidation, Show targets, visible degrees, font size, label plate, label text.
- Analysis inputs that rebuild the count: ATR length, ATR multiple, window bars, window mode, session start, session end, session time zone, max swing step, anchor degree, depth, preset.
- Price labels use the symbol’s price format.
- Drawings outside the loaded window are not created.

Out of scope: Strict switches, pins, bias, holds, alerts.

TV-13 changes `pine/libraries/ElliottWaveRead.pine`. `ElliottWaveRead/2` is published from `89615d4a89ebb6cdf66caefe98f40a562b198290` at https://www.tradingview.com/script/CYy6AGHz-ElliottWaveRead/. The published `/1` stays importable. TV-13 also changes `pine/libraries/ElliottWaveNest.pine` and `pine/libraries/ElliottWaveScore.pine`. `ElliottWaveNest/2` is published from `2d5e9b69dab3e99fe87cf29aa4f754a3ff4b7120` at https://www.tradingview.com/script/qdZc1oZJ-ElliottWaveNest/. `ElliottWaveScore/2` is published from the same commit at https://www.tradingview.com/script/fNFzBnKZ-ElliottWaveScore/. The published Nest `/1` and Score `/1` stay importable. Phase and Scan stay on `/1`. The indicator pins `Accumu_Latata/ElliottWaveNest/2`, `Accumu_Latata/ElliottWaveScore/2`, and `Accumu_Latata/ElliottWaveRead/2`.

Done when toggling Show fibs leaves NestedImpulse pivot bars unchanged, Regular session on a fixture that includes an overnight gap changes duration only when the C# session window does, and Intraday hides a degree the shown count does not use only when Show counted degrees is off. The pull request body records pivot bars before and after the fib toggle.

Drift lock: do not add a trading signal, arrow, or entry marker.

---

## TV-14 — Strict profile, log scale, and span

Depends on TV-13 merged.

Goal: the optional strict rules, log measurement, and a selected span, without changing the Orthodox default.

In scope:

- Profile Orthodox ignores the Strict switches. Profile Strict honors each switch that is on. Strict with every switch off matches Orthodox.
- S-1 drops an impulse whose wave 4 retraces more than 50% of wave 3.
- S-2 drops an impulse whose wave 2 retrace is outside 38.2% to 78.6% of wave 1.
- S-3 drops a zigzag whose wave C does not pass the end of wave A.
- S-4 drops a truncated fifth that IMP-12 allows.
- S-5 drops an impulse whose wave 3 is under 1.618 times wave 1.
- Log scale, default Off. When on, GDE-5, GDE-6, GDE-7, GDE-8, GDE-17, GDE-18, GDE-21, and GDE-22 use log length. Hard rules that are about order and overlap stay price-order rules. IMP-3 stays a percent rule. A non-positive price keeps the linear length.
- Span start and span end, as chart-click time inputs. Empty means the current window. A span end matches the bar time exactly, and a missing end uses the last bar. A span start matches the bar time exactly, and a missing start uses the window start. ATR still warms up from the first loaded bar. The notice names the span.
- Each of these inputs rebuilds the count.
- Imports: Orthodox keeps `Accumu_Latata/ElliottWaveScan/1` and pins `Accumu_Latata/ElliottWaveNest/3`. The indicator imports `Accumu_Latata/ElliottWaveNestStrict/1`, `Accumu_Latata/ElliottWaveScore/3`, `Accumu_Latata/ElliottWavePhase/1`, and `Accumu_Latata/ElliottWaveRead/3`, and it keeps Scan `/1`. Strict drops nest nodes with `NestStrict.dropStrict` after assembly and scoring. Scan does not pre-filter. `ElliottWaveNest/3` is published from `0822e1bac35390498d74a4a851930996c9d216a7`. `ElliottWaveScan/2` is pending publication. The indicator stays on Scan `/1` until that publication. `ElliottWaveScanStrict/1` is pending publication and is not imported. The span slice stays in the indicator. `ElliottWaveRead/3` is published from `56359443631a498c915f4d4fce98628363693427`. `ElliottWaveScore/3` and `ElliottWaveNestStrict/1` are published from `09d54887034653b11b9d29c27dea16024b8bd1fb`.

Out of scope: pins, bias, holds, analyst mode.

Done when Orthodox CleanImpulse at the corpus settings is still Impulse, origin 2, end 5, S-4 removes a truncated fifth that Orthodox keeps, log scale on CleanImpulse keeps the same hard-rule validity, and a span that ends before the last bar ignores a later unrelated move the way the C# span test does. ImpulseTruncatedFifth at those settings has the same primary on Orthodox and on Strict with S-4: Impulse Micro Wave 2, score 100, invalidation 140. The S-4 proof series is `100,110,104,140,130,136,140`. Orthodox keeps the truncated complete impulse. Strict with S-4 drops that complete impulse and shows the developing Wave 5 on the same pivots. Log scale on CleanImpulse changes the primary to the complete impulse, score 59.18, invalidation 120, and the hard rules stay valid. The pull request body names the C# fixtures replayed.

Drift lock: do not turn a Strict switch on by default.

---

## TV-15 — Lattice and count picker

Depends on TV-14 merged.

Goal: the other valid counts stay available, and the chart still draws one count.

In scope:

- COUNT-9. Lattice cap 12. Each member stores a stable id: family, degree, origin bar, end bar, and pivot bars.
- Count options are the constant strings Preferred, Primary, and Alternate. Preferred is the primary. A Pine dropdown cannot list live lattice ids, because `input.string` options must be constant strings.
- Lattice count is a text input. Empty means the Count choice. A non-empty value selects the lattice member whose stable id equals that text. The table lists each live member and its stable id so the trader can copy it.
- Switching the shown count reads the stored lattice. The pivot bars of the primary do not change.
- The table lists each lattice member: id, family, degree, normalized score, invalidation, next wave, implied trend.
- DAY-28 summary rows, one per assembled degree: prevalent wave, agreement share, consensus trend, near target, exit, and reward divided by risk. Split means neither Up nor Down has a majority. The table formats stored values. It does not rescore.
- Consensus clusters, DAY-29, drawn only when Show targets is Clusters or Both. Show targets modes are Off, Selected, Clusters, and Both. Default stays Off. Cluster windows for a combination use the last confirmed child span. `ElliottWavePhase/1` stays frozen, so that combination window is computed in the indicator.
- NestedImpulse at depth 3 keeps the nested impulse as primary. The lattice has more than two members when the C# lattice does.

Out of scope: drawing every lattice count at once, screener, bias reorder.

Done when NestedImpulse primary is still the nested impulse from bar 0 to bar 21, the lattice count matches the C# lattice count, and switching to Alternate leaves the stored primary pivots unchanged.

Drift lock: do not drop the primary or the alternate to make room in the cap.

---

## TV-16 — Pins and forced pivots

Depends on TV-15 merged.

Goal: the trader can anchor the count to a swing, using a chart click.

In scope:

- Pin time is an `input.time` with `confirm = true`. Empty means no pin. A click sets the time. The search snaps that time to the nearest scale-0 swing. The notice says the origin is pinned, and says when the snap moved the click.
- A pinned origin discards hypotheses that do not start at that swing. If none remain, the count is empty and the notice is `Pinned origin admits no valid count.`
- A pin older than the scale-0 cap returns no count, and the notice says the pin is outside the cap, unless depth is above 1 and a coarser kept scale still contains that swing.
- Forced pivot times are a text input of UTC timestamps, plus one confirm-click time for the next forced pivot. A forced pivot is inserted at that bar even when the reversal is short of the threshold. Its kind restores alternation with the previous pivot. A force that then breaks alternation is rejected, and the notice says so.
- Clear pin and Clear forced pivots are boolean inputs, default Off. While Clear pin is On, the search ignores Pin time. While Clear forced pivots is On, the search ignores the forced-pivot times. Turning the boolean Off restores the pin or the forced pivots still stored in those inputs. The script cannot clear an input. The status says the pin returns when Clear pin is turned Off, and that a lasting removal means the trader also sets Pin time back to empty.
- An unpinned CleanImpulse run is unchanged.

Out of scope: mouse-mode menus, dragging a pivot to an arbitrary price, holds.

Done when an unpinned CleanImpulse primary stays origin 2 end 5, a pin on bar 2 keeps that origin, a pin that admits no valid count returns the empty notice, and a forced pivot creates a swing the ATR threshold would not have created. The pull request body records the snapped bar.

Drift lock: a pin is an input to the search. It is not a label painted on an illegal count.

---

## TV-17 — Higher-timeframe bias

Depends on TV-16 merged.

Goal: a lower-chart count can be preferred in the direction implied by a higher-timeframe count, without hiding the other count.

In scope:

- Higher-timeframe multiple, default 15. The script builds higher-timeframe bars by aggregating chart bars in order. Bucket `n` contains chart bars whose index divided by the multiple, integer division, equals `n`. The bucket open is the first chart open, the high is the highest high, the low is the lowest low, and the close is the last chart close. The forming bucket is dropped. Session gaps stay inside the chart bars that were loaded. This series is the Pine oracle. It is not a Quantower `GetHistory` request.
- Those aggregated bars are passed to `ElliottWaveAnalyzer` at depth 2 for the C# comparison, and analyzed by the Pine engine at depth 2.
- Bias: Off, With higher timeframe, Against higher timeframe. Off is the default.
- With bias on, the primary is the best hypothesis whose implied trend matches the preferred direction and whose last pivot is the latest swing. The best hypothesis in the other non-neutral direction becomes the alternate when it exists. A neutral hypothesis becomes primary only when no directional hypothesis exists.
- Bias off restores the TV-15 selection.
- The reading names the bias, the higher-timeframe family, and the implied trend.
- The opposite count stays in the lattice.

Out of scope: a third count, more than one higher timeframe, reading a hold from another chart.

Done when bias Off matches the TV-15 NestedImpulse primary, and a fixture where both directions exist swaps primary and alternate when bias turns on, matching the C# bias test. The pull request body prints both orders.

Drift lock: do not delete the opposite count.

---

## TV-18 — Analyst check and deepen one wave

Depends on TV-17 merged.

Goal: a marked count can be checked against the catalog, and one wave can be searched one degree deeper.

In scope:

- Analyst mode defaults Off. Analyst family defaults to Impulse. Analyst pivot times are a text input of UTC timestamps, plus one confirm-click time to append the next pivot. A pivot that is not a bar high or low is rejected.
- The engine checks the marked pivots against the named family. The table shows pass, fail, stored targets, and invalidation. A failed check stays off the drawn primary, and the notice names the rule. A passing check may be drawn. Automatic ranking stays in charge until analyst mode is on.
- Deepen selected wave defaults Off. The selected wave is the Wave input from TV-12. Deepening searches that wave one degree deeper and leaves the other waves unchanged. It rebuilds the count.
- Analyst pivots on CleanImpulse bars 0 through 5, the six-pivot impulse in `Manual_count_check_accepts_clean_impulse`, pass. Those bars are not the proposal primary, which starts at bar 2. A marked wave 4 that overlaps wave 1 fails and names IMP-4. The failure notice uses the C# sentence `Wave 4 does not enter wave 1 price territory`.
- Deepen searches the selected wave with no major-endpoint filter. C# `DeepenParent` calls `NestedSearch.Complete` with `majorEndpointBars: null`. Fixture `DeepenMinorLegs` uses the NestedImpulse prices at ATR multiple 0.25. Chart majors skip bars 14 and 15. Deepening the alternate still gives wave 2 children whose pivots include those bars.
- The higher-timeframe path runs the coarse recovery from TV-16. C# `HigherPrimary` calls the full `Run`, including recovery when a coarser scale reaches past the minor swing cap.

Out of scope: holds, hover, panel buttons.

Done when analyst mode Off leaves NestedImpulse unchanged, a clean impulse mark passes, an overlapping wave 4 fails, and deepening one NestedImpulse wave leaves an unrelated count’s pivots unchanged. The pull request body records the deepened wave’s child count before and after.

Drift lock: a failed manual count is not drawn as the primary.

---

## TV-19 — Hold record and proposal label

Depends on TV-18 merged.

Goal: the chart can say Proposal or Held, and a hold can be stored as text.

In scope:

- While Hold text is empty, the status and the first reading sentence say `Proposal`.
- Hold text is a text-area input. The table prints the current shown count as hold text, and `log.info` writes the same text, because a table cell is a poor copy surface. The script cannot write the input. The printed text must stay within the 40,960-character text-area limit. NestedImpulse hold text in the C# record is under that limit.
- Hold shown count is a boolean input, default Off. Turning it On holds the shown count for this run. The trader still copies the printed text if the hold must survive a reload.
- A count whose invalidation is not finite cannot be held. The notice is `This count has no invalidation.`
- Pasting a valid hold record, or turning Hold shown count On, sets the shown count to that hold. The record uses the `HeldCount.ToText` fields: version, id, symbol, period, family, degree, direction, phase, hold time, the child wave tree with pivot times, kinds, and prices, corrected times, visit time, visit ATR, and the ATR length, ATR multiple, and depth used at hold time.
- The hold id is `HeldCount.Identity`: family, then every wave’s family, pivot times, kinds, and prices, including children.
- Proposal search still runs. The lattice does not replace a valid hold.
- The status says the hold lasts for this run, and that a reload needs the pasted text.

Out of scope: updating the open end, scenarios, pivot correction, alerts.

Done when CleanImpulse with empty hold text says Proposal, the printed hold text parses back to the same pivots, a pasted CleanImpulse hold keeps origin bar 2 after the table redraws, and a double-zigzag count with no finite invalidation is refused. The pull request body includes the printed hold text.

Drift lock: do not hold a count with no invalidation.

---

## TV-20 — Hold update, invalidation, and completion

Depends on TV-19 merged.

Goal: later bars update only what the hold rules allow, and a touch ends the hold.

In scope:

- On a bar close, a hold keeps its origin, frozen degree, family, and confirmed pivot times while the invalidation has not been touched.
- The developing extreme may move. A newly confirmed swing may extend the hold only when the hard rules of its family still pass. A failed extension sets `Held, needs review` and names the rule. Targets of that count are not drawn. The last valid pivots stay stored.
- The held invalidation follows the phase table. Inside one phase the level does not loosen. A phase change may move the level, and the notice names the old price, the new price, and the phase.
- A touch of the held invalidation ends the hold. The chart returns to Proposal. It does not hold the alternate.
- Release hold is a boolean input, default Off. Turning it On returns to Proposal for this run. A reload with Hold text still pasted holds again, so a lasting release also clears Hold text.
- A completed hold stays `Held, complete`. The final pivot may move to a later extreme only while that extreme remains the end of the same completed wave and the hard rules still pass. Hold next count is a boolean input, default Off, and it holds the shown proposal only from `Held, complete`, and only when that proposal starts at or after the completed count’s end and has a finite invalidation. The next count is not held automatically.
- Subdivision of a completed held wave stays. The child search runs on the open wave.
- A held origin stays available even when the 64-swing cap would drop it.
- Changing ATR length, ATR multiple, or depth changes the proposal. It does not rewrite the held pivots, phase, or invalidation. The hold uses the swing settings stored in the hold text.
- Replay the HeldImpulse fixture from the hold tests: `100, 120, 110, 160, 145, 175, 168, 182`, depth 1, the multiple that test uses.

Out of scope: scenarios, change log, pivot correction, higher frame.

Done when the lattice impulse held on CleanImpulse, origin bar 0, end bar 5, stays complete after the HeldImpulse bars are appended, a touch of the invalidation releases the hold, a settings change leaves the held pivots unchanged, and HeldImpulse matches the C# hold test’s end bar and invalidation. The proposal primary on those later bars is a double zigzag and is not the held count. The pull request body prints both results.

Drift lock: do not move a confirmed held pivot to follow a new proposal.

---

## TV-21 — Scenarios, change log, and pivot correction

Depends on TV-20 merged.

Goal: the trader can save more than one count, see why a hold changed, and correct a held pivot from settings.

In scope:

- Scenario cap 6. Scenario text is a text-area input. The table and `log.info` print scenario text to copy. At most one scenario is held.
- Save shown count as scenario, Hold saved scenario, and Delete scenario are boolean inputs, default Off. Turning Save On appends the shown count to the printed scenario text. The trader pastes that text back to keep it across a reload. Saving does not hold the count.
- An unheld scenario stays frozen at its saved pivots. Its invalidation is still checked on bar highs and lows. A touch marks that scenario invalidated and does not delete it.
- Scenario id selects which saved scenario the chart shows.
- Change log cap 20. Events are Hold, Release, Invalidated, Phase changed, Completed, Needs review, Corrected, and Frame marked outside. The table shows the log. A display toggle does not add an event. The log is part of the text the trader pastes back after a reload.
- Correcting a held pivot uses two time inputs: the held pivot time, and the replacement bar time. The replacement must be a bar high or low. The catalog runs for the held family. A pass replaces the pivot and stays held. A fail keeps the previous pivots and names the rule.
- A corrected pivot overrides the zigzag for that hold.

Out of scope: panel clicks, hover, screener.

Done when two saved scenarios keep two origins, only one can be held, an unheld scenario stays frozen after a later bar, a display toggle writes no log event, and a moved pivot that breaks wave 2 is rejected. The pull request body records the rejected rule name.

Drift lock: do not delete an invalidated scenario.

---

## TV-22 — Held targets and pasted frame

Depends on TV-21 merged.

Goal: targets name the held count, and a lower chart can read a higher hold the trader pastes in.

In scope:

- When a count is held, Show targets Selected draws that held count’s stored visit zone. If the hold needs review, no target is drawn.
- Clusters use saved scenarios that are still valid and share the next-wave direction. One valid scenario draws no cluster. The cluster label says the bands come from saved scenarios.
- Frame snapshot is a text-area input. The trader pastes the higher chart’s hold text. Empty means no frame.
- The lower held count must start at or after the mapped higher origin, and its open wave must lie inside the mapped open wave. Mapping uses the extreme of the same kind inside the higher bar’s time span.
- If the frame degree is not higher than the lower degree, the status says so. If a hold is active and the frame snapshot is empty, the status says the higher frame is missing.
- A lower count outside the frame stays held and is marked outside the frame.
- The chart says the frame came from pasted text. It does not claim to read the other chart.

Out of scope: screener columns, automatic frame publish.

Done when a held CleanImpulse target uses the held invalidation, one scenario draws no cluster, a missing frame is named only while a count is held, and a lower count outside a pasted frame stays held and is marked. The pull request body records the frame notice text.

Drift lock: do not release a hold only because the frame is missing.

---

## TV-23 — Alerts

Depends on TV-22 merged.

Goal: invalidation and wave completion can alert once, without a rescan on the tick.

In scope:

- Alert on invalidation and Alert on wave complete, both default Off.
- The indicator calls `alert()` when the matching input is on. Invalidation is checked on each realtime tick against the cached price. Wave complete is set when a pivot changes from developing to confirmed.
- Each event fires once per key: symbol, period, hold id, hold time, event type, and pivot time or invalidation price. A later hold can alert again at the same invalidation price. The hold time distinguishes that later hold when the structural hold id is unchanged.
- The alert message names the symbol, the event, and the price or the pivot time.
- The README section added in TV-25 tells the trader to create a TradingView alert on this indicator. The script cannot create that alert by itself.
- A historical bar does not fire an alert.

Out of scope: broker orders, webhook formatting beyond the alert message.

Done when a realtime touch of the CleanImpulse invalidation produces one alert call, a second tick at the same price produces none, and a display toggle produces none. The pull request body records the alert message. If the chart check cannot receive a live tick, the body says so and records the once-per-key guard from a replayed realtime bar.

Fixture note: CleanImpulse at the corpus settings invalidates at 145. The tick check compares that cached price, from the previous confirmed or new-bar calculation, with the realtime high or low. It does not rescan. A new-bar run stores the developing pivot times. Wave complete fires on the confirming execution when that pivot time is confirmed, then stores the developing times again. Alerts stay disarmed until the end of the first confirmed realtime last-bar run, so a settings restart does not call `alert()` on that run or on the forming ticks before it. C# `AnalysisCache.OnTick` checks the cached invalidation without another analyze, and `CollectProposalWaveComplete` fires when a developing pivot time becomes confirmed.

Drift lock: do not rescan in order to decide an invalidation alert.

---

## TV-24 — Release hardening

Depends on TV-23 merged.

Goal: the indicator stays inside Pine limits on the supported plans, and an empty chart does not throw.

In scope:

- Empty bars, a window with no valid count, and a pin that admits no count each draw the status and do not raise a runtime error.
- Drawing counts stay within 500 lines, 500 labels, and 500 boxes on NestedImpulse at depth 3 with context, channels, fibs, and targets on. If a cap is hit, the status says which drawing was capped.
- Record the last-bar loop result on NestedImpulse at depth 3 and on a 400-bar chart window. If either exceeds the loop limit, edit this plan with the depth or window that passed, and make the chart say that supported depth. Do not claim the script recovers from the timeout.
- Confirm the compiled script saves in the Pine Editor. Keep the import paths in the token budget section. If a later change would pass 85,000 tokens, move more code into the library that section names, or into a new library file, and record the new import path after it is published. A published `/n` stays unchanged. A library change publishes `/n+1` from the same git path.
- The status names the Pine limits that apply: no hover, no pixel cull, hold text must be pasted, Basic plan is unsupported.
- Tick-size formatting on the invalidation label.

Out of scope: new rules, new families, weight changes.

Done when NestedImpulse still matches the corpus primary, the empty-chart path draws the status, the drawing counts are recorded, and the script compiles. The pull request body records the plan name used for the chart check.

Fixture note: NestedImpulse at the corpus settings and depth 3 stays Impulse, origin 0, end 21. An empty window says `No bars in the window.` A window with no swings says `No valid count in this window.` A pin that admits no count says `Pinned origin admits no valid count.` The status names no hover, no pixel cull, pasted hold text, and that the Basic plan is unsupported. The invalidation label uses the tick-size price format. TradingView line, label, and box counts, the last-bar loop time, and the Pine Editor save stay on the bulk chart check.

Drift lock: do not hide a limit failure by dropping a hard rule.

---

## TV-25 — Live chart check and README

Depends on TV-24 merged.

Goal: a trader can add the indicator from the README and repeat the chart check.

In scope:

- README section for TradingView: where the script lives, the supported plans, how to paste it, the default inputs, how to paste hold text, and how to create the alerts.
- Manual script, executed on a chart and written in the pull request body with the symbol, the period, and what appeared:
  1. Add the indicator to a one-minute chart. A count or the no-count status shows after the last bar calculates.
  2. Switch to Alternate. Either a different count shows, or Count Alternate shows the primary. Pine does not print `no diverse alternate`.
  3. Turn on fibs and channels. The invalidation price on the line matches the table.
  4. Turn fibs off. The primary pivot bars do not change.
  5. Replay CleanImpulse at the corpus settings and confirm Impulse, origin 2, end 5, invalidation 145, next wave 4.
  6. Replay NestedImpulse at depth 3 and the corpus settings. Confirm Impulse, Minuette, origin 0, end 21, invalidation 190.
  7. Pin the CleanImpulse origin. The count uses that swing.
  8. Paste the printed hold text, reload, and confirm the hold returns.
  9. Set Profile Strict and Strict S-4 on fixture ImpulseTruncatedFifth. The primary stays Impulse, Micro, Wave 2, invalidation 140, the same reading Orthodox shows. The S-4 effect on the series `100,110,104,140,130,136,140` is proven only in C#.
  10. Confirm the status names the Pine limits.
- The Quantower README sections stay. This pull request adds the TradingView section. It does not remove the Quantower build instructions.

Out of scope: new rules, publishing a public TradingView script unless the user asks, broker orders.

Done when the manual script is in the pull request body with each step marked done, and the README names `pine/ElliottWave.pine`. The checklist also lives in `docs/pine-live-check.md`. Each step stays unmarked until the chart check is run.

Drift lock: a failure in the manual script is fixed inside the owning pull request’s rules. It is not papered over with a new guideline.

## Settings the finished Pine indicator exposes

| Setting | PR | Default |
| --- | --- | --- |
| Count | TV-15 | Preferred. TV-05 offers Primary and Alternate only |
| Lattice count | TV-15 | empty |
| Wave | TV-12 | empty |
| Show fibs | TV-12 | Off |
| Show channels | TV-12 | On |
| Channel degree | TV-12 | Top |
| Show wave lines | TV-12 | On |
| Show context | TV-12 | On |
| Show chart reading | TV-12 | On |
| Show reasoning | TV-12 | Off |
| Show invalidation | TV-11 | On |
| Show targets | TV-15 | Off. TV-11 adds Off and Selected. TV-15 adds Clusters and Both |
| ATR length | TV-02 | 14 |
| ATR multiple | TV-02 | 1.5 |
| Window bars | TV-02 | 400 |
| Window mode | TV-13 | Last N bars. TV-02 does not add this input |
| Session start | TV-13 | 09:30 |
| Session end | TV-13 | 16:00 |
| Session time zone | TV-13 | America/New_York |
| Max swing step | TV-02 | 5 |
| Anchor degree | TV-02 | Minute |
| Depth | TV-02 | 3 |
| Preset | TV-13 | Intraday |
| Visible degrees | TV-13 | Subminuette, Minuette, Minute |
| Show counted degrees | TV-13 | On |
| Font size | TV-12 | 14 |
| Label plate | TV-12 | charcoal |
| Label text | TV-12 | light |
| Profile | TV-14 | Orthodox |
| Strict S-1 through S-5 | TV-14 | Off |
| Log scale | TV-14 | Off |
| Span start | TV-14 | empty |
| Span end | TV-14 | empty |
| Pin time | TV-16 | empty |
| Forced pivot times | TV-16 | empty |
| Clear pin | TV-16 | Off |
| Clear forced pivots | TV-16 | Off |
| Higher-timeframe multiple | TV-17 | 15 |
| Bias | TV-17 | Off |
| Analyst mode | TV-18 | Off |
| Analyst family | TV-18 | Impulse |
| Analyst pivot times | TV-18 | empty |
| Deepen selected wave | TV-18 | Off |
| Hold text | TV-19 | empty |
| Hold shown count | TV-19 | Off |
| Release hold | TV-20 | Off |
| Hold next count | TV-20 | Off |
| Scenario text | TV-21 | empty |
| Scenario id | TV-21 | empty |
| Save shown count as scenario | TV-21 | Off |
| Hold saved scenario | TV-21 | Off |
| Delete scenario | TV-21 | Off |
| Change log text | TV-21 | empty |
| Held pivot time | TV-21 | empty |
| Replacement pivot time | TV-21 | empty |
| Frame snapshot | TV-22 | empty |
| Alert on invalidation | TV-23 | Off |
| Alert on wave complete | TV-23 | Off |
| Fixture | TV-02 | empty |

Settings named in the Quantower README and absent here are absent because Pine cannot host them: Hover evidence, Minimum wave pixels, Pointer, the Hold menu, the Scenario menu, the Clear menu, panel font, panel background, panel text, and the screener. The boolean inputs above are the Pine form of the hold, scenario, and clear commands.

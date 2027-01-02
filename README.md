# EW

Elliott Wave indicator for Quantower (.NET 10, Quantower 1.146.1 or later). The finished build contract is [docs/implementation-plan.md](docs/implementation-plan.md). Count quality is [docs/quality-plan.md](docs/quality-plan.md). Chart drawing is [docs/drawing-plan.md](docs/drawing-plan.md). Learner use is [docs/learner-plan.md](docs/learner-plan.md). Label and panel readability is [docs/readability-plan.md](docs/readability-plan.md). Chart reading toward ELWAVE Pro is [docs/elwave-plan.md](docs/elwave-plan.md). The standing held count contract is [docs/held-count-plan.md](docs/held-count-plan.md). The next contract, which keeps a hold’s stored pivots when chart settings change, is [docs/hold-freeze-plan.md](docs/hold-freeze-plan.md). The TradingView contract is [docs/pine-plan.md](docs/pine-plan.md). The TradingView live check is [docs/pine-live-check.md](docs/pine-live-check.md). The rule catalog is [docs/rules.md](docs/rules.md).

## TradingView

The Pine indicator is `pine/ElliottWave.pine`. The live-check checklist is [docs/pine-live-check.md](docs/pine-live-check.md). The chart check itself stays unmarked until that checklist is run on a chart.

Supported plans are Essential, Plus, Premium, and Ultimate. The Basic plan is unsupported. The status names the Pine limits: no hover, no pixel cull, hold text must be pasted, and the Basic plan is unsupported.

Paste the indicator only after these private publications are available to the TradingView account that compiles it. Open the Pine Editor, paste `pine/ElliottWave.pine`, save it, and add Elliott Wave to the chart. A library source change needs a new private publication. The indicator keeps the import version in this table until that publication exists.

| Library | Source | Import |
| --- | --- | --- |
| ElliottWaveScan | `pine/libraries/ElliottWaveScan.pine` | `Accumu_Latata/ElliottWaveScan/3` |
| ElliottWaveNest | `pine/libraries/ElliottWaveNest.pine` | `Accumu_Latata/ElliottWaveNest/4` |
| ElliottWaveNestStrict | `pine/libraries/ElliottWaveNestStrict.pine` | `Accumu_Latata/ElliottWaveNestStrict/2` |
| ElliottWaveScore | `pine/libraries/ElliottWaveScore.pine` | `Accumu_Latata/ElliottWaveScore/4` |
| ElliottWavePhase | `pine/libraries/ElliottWavePhase.pine` | `Accumu_Latata/ElliottWavePhase/2` |
| ElliottWaveRead | `pine/libraries/ElliottWaveRead.pine` | `Accumu_Latata/ElliottWaveRead/4` |
| ElliottWaveExtras | `pine/libraries/ElliottWaveExtras.pine` | `Accumu_Latata/ElliottWaveExtras/5` |

Default inputs: Count Preferred, Lattice count empty, Wave empty, ATR length 14, ATR multiple 1.5, Window bars 400, Window mode Last N bars, Session start 09:30, Session end 16:00, Session time zone America/New_York, Max swing step 5, Anchor degree Minute, Depth 3, Preset Intraday, Show counted degrees On, Degree Subminuette On, Degree Minuette On, Degree Minute On, the other degree boxes Off, Profile Orthodox, Strict S-1 through Strict S-5 Off, Log scale Off, Span start empty, Span end empty, Pin time empty, Forced pivot times empty, Next forced pivot empty, Clear pin Off, Clear forced pivots Off, Higher-timeframe multiple 15, Bias Off, Analyst mode Off, Analyst family Impulse, Analyst pivot times empty, Next analyst pivot empty, Deepen selected wave Off, Show fibs Off, Show channels On, Channel degree Top, Show wave lines On, Show context On, Show chart reading On, Show reasoning Off, Show invalidation On, Show targets Off, Font size 14, Label plate charcoal at alpha 230, Label text (245, 245, 245), Alert on invalidation Off, Alert on wave complete Off, Fixture empty. Fixture replay uses the corpus inputs: ATR length 3, ATR multiple 0.05, Window bars 400, Max swing step 5, Anchor degree Minute, Depth 3.

Hold text is pasted into the Hold text input. That input is not on the indicator while the hold pull requests stay on hold. The status still says hold text must be pasted.

To create an alert, turn on Alert on invalidation or Alert on wave complete, then create a TradingView alert on this indicator. The script cannot create that alert by itself. The invalidation message is the symbol, then `Invalidation touched at`, then the price. The wave-complete message is the symbol, then `Wave complete at`, then the pivot time.

The counting engine is in `src/ElliottWave.Core`. It has no Quantower reference, so the rules can be tested on their own. `src/ElliottWave.Quantower` is the chart indicator. `src/ElliottWave.Quantower.Panel` is the reasoning panel. Both read the same cached count. The panel reads the chart whose symbol and period match its settings. One published chart needs no typing. The Elliott Wave screener lists published symbols and periods from the stored DAY-28 summary. It does not call Analyze. A symbol with no published count stays empty.

```bash
dotnet test ElliottWave.sln
```

Wall-clock budget tests (H-09, DAY-11) are `[Trait("Category","Perf")]` and skipped in CI. Locally: `dotnet test -c Release --filter Category=Perf`.

The indicator and the panel compile their Quantower types only when they can see the API assemblies:

```powershell
dotnet build src\ElliottWave.Quantower\ElliottWave.Quantower.csproj -p:QuantowerBin="C:\Quantower\TradingPlatform\v1.147.14\bin"
dotnet build src\ElliottWave.Quantower.Panel\ElliottWave.Quantower.Panel.csproj -p:QuantowerBin="C:\Quantower\TradingPlatform\v1.147.14\bin"
```

`QuantowerBin` is the folder that contains `TradingPlatform.BusinessLayer.dll`. The panel also needs `TradingPlatform.PresentationLayer.Plugins.dll` in that folder. Copy the built indicator DLL, panel DLL, and `ElliottWave.Core.dll` into Quantower's scripts folders, or build from Visual Studio with the Quantower Algo extension and that hint path.

## Settings

| Setting | Default |
| --- | --- |
| Count | Primary |
| Show fibs | Off |
| Show channels | On |
| Channel degree | Top |
| Show wave lines | On |
| Minimum wave pixels | 28 |
| Show context | On |
| Hover evidence | On |
| Show chart reading | On |
| Show reasoning | Off |
| ATR length | 14 |
| ATR multiple | 1.5 |
| Window bars | 400 |
| Max swing step | 5 |
| Anchor degree | Minute |
| Depth | 3 |
| Deepen selected wave | Off |
| Log scale | Off |
| Analyst mode | Off |
| Analyst family | Impulse |
| Analyst pivots UTC | empty |
| Span start UTC | empty, current window |
| Span end UTC | empty, current window |
| Show invalidation | On |
| Show targets | Off. Modes Off, Selected, Clusters, Both. A saved checkbox still loads: Off stays Off, On becomes Selected |
| Font size | 14 |
| Label plate | (28, 28, 30) alpha 230 |
| Label text | (245, 245, 245) |
| Alert on invalidation | Off |
| Alert on wave complete | Off |
| Preset | Intraday |
| Window mode | Last N bars |
| Session start | 09:30 |
| Session end | 16:00 |
| Session time zone | America/New_York |
| Show counted degrees | On. On a chart whose degree boxes and Visible degrees are still the Intraday default, the shown count’s degrees turn on. A saved Visible degrees list that differs from that default stays as saved, and Show counted degrees turns off. Turning a degree box off switches this off |
| Degree Submicro through Degree Grand Supercycle | Intraday checks Subminuette, Minuette, Minute |
| Visible degrees | Subminuette, Minuette, Minute. Stored list. The degree boxes write this line |
| Profile | Orthodox |
| Strict S-1 through S-5 | Off |
| Higher-timeframe multiple | 15 |
| Bias | Off |
| Pointer | Off |
| Hold | Off |
| Scenario | Off |
| Clear | Off |
| Hold text | empty |
| Frame period | empty. The higher chart period name, as that chart publishes it |
| Frame snapshot | empty |
| Scenario id | empty |
| Scenario text | empty |
| Change log | empty |
| Panel Font size | 12 |
| Panel Background | (28, 28, 30) |
| Panel Text | (245, 245, 245) |

Finished defaults: Show channels On, Channel degree Top, Show wave lines On, Minimum wave pixels 28, Show context On, Show fibs Off, Show chart reading On, Show reasoning Off, Show targets Off, Log scale Off, Analyst mode Off, Hover evidence On, Label plate charcoal at alpha 230, Label text `(245, 245, 245)`, panel Font size 12, panel Background `(28, 28, 30)`, panel Text `(245, 245, 245)`. The default reading remains Proposal. Hold text stays empty until a count is held. The wave-label plate stays. While Show chart reading is On, the chart shows the selected reading, the invalidation, and the next wave. Turn Show chart reading Off to hide the status, the legend, and those sentences. The status, the legend, the reading, and the hover explanation use the label plate and the label text color. The live chart script in the learner plan stays unmarked until a Quantower terminal is available. The readability check script stays unmarked for the same reason. The ELWAVE live chart script stays unmarked until a Quantower terminal is available. The held-count live chart script stays unmarked until a Quantower terminal is available. The hold-freeze live chart script stays unmarked until a Quantower terminal is available.

## Reading the chart

These are the reading steps the finished indicator supports. They do not change a setting default except Hover evidence, which defaults to On.

- Leave the Intraday preset. Read the three sentences on the chart: the selected reading, the invalidation, and the next wave. The status says Proposal until a count is held. A proposal is a candidate until it is held.
- Hold reading steps: Hold shown count keeps the shown reading when that count has an invalidation. A count with no invalidation cannot be held, and the status says so. After later bars, the held origin and confirmed pivots stay, or the status says the held count ended at its invalidation. Save the workspace and restart to confirm the hold returns. Release hold returns to Proposal. Save shown count as scenario stores the shown count. Choosing Scenario id shows that scenario without a new scan. Hold saved scenario holds it. Hold shown count, Release hold, Save shown count as scenario, and Hold saved scenario are also on the panel, after the Series row. A click on a scenario row chooses that scenario and does not hold it. The panel change log names the hold. With Frame period set and no higher hold published, Held mode says the higher frame is missing. When a count is held, Show targets Selected draws that held count’s visit zone. Changing ATR or depth changes the proposal and leaves a hold’s stored pivots unchanged.
- Treat the invalidation price as the end of the idea. When price trades through it, the count is finished.
- Switch to Alternate only when the primary no longer fits the bars. The alternate sentence stays in the panel, and on the chart when Show reasoning is on.
- Hover the wave being judged to see its stored ratio. Hover the developing end to see the target zone. The visit zone is a likely price-and-time window. Leave Show fibs and Show targets off until a ratio or a zone needs to stay on the chart after the pointer leaves. Show targets modes are Off, Selected, Clusters, and Both. Selected draws the selected count’s visit zone. Clusters draws quieter consensus bands. Both draws the selected zone and the clusters.
- Leave Pointer off unless the origin is known. A pin is a chart click, and hover does not pin. A pin still snaps to the nearest swing. While Pointer waits for a chart click, the status names the mode and the next click. The chart redraws after that click. A placed pin, forced pivot, deepened span, analyst pivot, or selected held pivot stays marked on the chart. Hold shown count, Release hold, and Hold next count are on the Hold menu. Save shown count as scenario, Hold saved scenario, and Delete scenario are on the Scenario menu. Unpin, Clear forced pivots, and Clear analyst pivots are on the Clear menu. Those commands do not need a chart click. Use one menu at a time. Move held pivot uses two clicks: the first selects the held pivot, and the second places it on a bar high or low. Pointer Off cancels. A failed move keeps the previous pivots and names the rule. Mark analyst pivot stays armed after each mark.
- Leave Analyst mode Off unless a marked count needs a catalog check. Mark analyst pivot records a bar high or low. The panel shows pass, fail, stored targets, and invalidation. A failed check stays off the drawn primary, and the notice names the rule.
- Leave Deepen selected wave Off unless one wave needs one more nested degree. The action searches that wave on the shown count and leaves the other count unchanged.
- Open the panel for the alternate sentence and the rule checklist. Match the panel symbol and period to the chart, or leave both blank when only one chart is published. After the Series row, click Hold shown count, Release hold, Save shown count as scenario, or Hold saved scenario. A click on a scenario row chooses that scenario. The command runs on the next chart paint. The panel lists each wave of the selected count. Click or hover a wave to filter the checklist to that wave and emphasize that leg on the chart.
- Open the Elliott Wave screener to rank published charts by the stored summary. Sort reads those published values. An unpublished symbol stays empty.

Window mode is Chart, Last N bars, or Regular session. Chart is capped at 5,000 bars. Preset is Intraday, Swing, All, or Custom. A preset change sets the degree boxes and turns Show counted degrees on. Reloading a saved chart does not reapply the preset. Show counted degrees stays On until a degree box is turned off. Visible degrees stays the stored list and follows the boxes. Profile Orthodox ignores the Strict switches. Profile Strict drops a count that fails a switch that is on.

On the chart, switch **Count** between Primary, Preferred, and Alternate. **Lattice count** names another lattice member by its stable id or by degree, family, and normalized score. **Show fibs** and **Show channels** draw the guideline evidence for the selected count. **Show chart reading** stays On. While it is on, the chart shows the selected reading, the invalidation, and the next wave. Turn it Off to hide the status, the legend, and those sentences. **Show reasoning** stays Off. When it is on, the chart also shows the alternate reading, so the chart then shows the four narrative sentences. **Show context** draws the completed wave that ends at the primary origin. **Show targets** defaults to Off. Selected draws the visit zone. Clusters draws quieter consensus bands from the lattice. Both draws the selected zone and the clusters. When the count stores a duration the catalog can project, the zone spans that price-and-time window. When it does not, the price zone stays to the right of the latest bar. Show targets stays Off until a zone needs to stay on the chart. Fibs, reasoning, and targets stay off until those settings are turned on. Channels start on. Counts update when a bar closes. A tick can fire the invalidation alert without a new scan. The chart always shows an Elliott Wave status line at the top right. **Font size** sets the label and status text. When the window has no count, that line says so. Depth 3 still prefers a nested count. If nested waves cannot be assembled, the chart shows the depth 1 count and the status says that nested waves were not found. **Pin origin** snaps to the nearest swing and says so. The search still keeps the last 64 swings. A pin older than that window is reported as outside the cap. The status also says when the selected count ends before the latest swing.

# Drawing plan

D-01 through D-09 in this file are complete. Learner use is [learner-plan.md](learner-plan.md). The next contract is [readability-plan.md](readability-plan.md). Do not reopen a finished section here to do that work.

This file is the contract for the chart drawing of the Elliott Wave indicator. Implement the pull requests in order. A pull request may do only what its section allows. If a section is wrong, edit this file in that pull request before changing code, and say why in the pull request body.

PR-01 through PR-14 in [implementation-plan.md](implementation-plan.md) are complete. Q-01 through Q-10 in [quality-plan.md](quality-plan.md) are complete. This plan starts from `main` at `94268e1`, where `dotnet test ElliottWave.sln` passes 194 tests. `Session_sized_window_meets_the_time_budget` is a time budget. A single failure under load is re-run once. A second failure is a defect.

The rule catalog stays [rules.md](rules.md). A pull request that adds or amends a product rule copies that rule's row into `rules.md` in the same change, with status Planned until the named test passes, then Implemented. Guideline weights, search limits, ranking, and glyph strings do not change in this plan.

## What finished means

A trader adds **Elliott Wave** to a chart and can read the count without the drawings covering the candles:

- Each painted degree has its own line weight, color, and label size. The context wave uses that degree's style at lower opacity.
- Labels sit off the pivot, centered on the pivot bar, with a contrast plate. The developing mark sits on the pivot. Stack order stays the order DAY-15 already locks.
- Channels of the shown count are on by default. Child-degree channels stay available and stay off until Channel degree is All visible.
- A fib line shows its ratio. The invalidation line shows its price. The target zone keeps its current price label.
- Zooming out hides a lower painted-degree wave that is too narrow to read. The highest painted degree stays. The scene still contains the hidden lines.
- The status line and a short legend stay readable on the candles. Show reasoning, when on, draws the four narrative sentences. The rule dump stays in the panel and in `ChartScene.Reasoning`.

The count does not change. Primary, alternate, pivots, prices, scores, invalidation, channel measurements, and fib ratios stay the values `main` returns.

## Findings

The scene already stores the geometry a readable chart needs. The clutter is in paint, and in one display default.

- Wave lines for every visible degree, and for the context wave, are one DeepSkyBlue stroke of width 2. Labels have degree colors. Minute and Minuette are nearly the same blue. Every label uses one font size.
- A label is drawn with its left edge at the pivot time. Channel and wave lines use the bar index when the scene stores one. On a session gap, the label and the line end can land on different x positions.
- Labels have no contrast plate. The developing hollow circle is drawn at the label offset, not on the pivot.
- `Show channels` defaults to On, and DAY-14 draws a channel for every visible child degree. A combination parent already stores its children's channels, so those child channels are drawn with the parent even before the child patterns are walked. On NestedImpulse at depth 3, anchor Minute, the primary is a Minuette double zigzag and the Intraday scene draws 4 channel lines, all from the two Subminuette corrective channels. Minute is visible and unused on that count.
- Fib lines are painted. The ratio text `SceneBuilder` already writes on the line is not painted. The invalidation line has no price on it.
- The count status in `PaintCount` is DeepSkyBlue with no plate. Error and not-ready status already use `DrawStatus`, which draws a gold plate and black text. Show reasoning paints `ChartScene.Reasoning`, which includes the rule lines and the four narrative sentences, over the chart. The panel already shows that reading.
- Glyph strings in `docs/rules.md` are locked by tests, including `((i))` and `(X)`. This plan does not change them.
- MotiveWave separates each degree by font, color, and line, hides a wave below a minimum pixel width, caps label stacks, and can draw labels without wave lines. ELWAVE treats a channel as confirmation for the wave being judged. Those practices are the source of the display rules below. They are not a reason to change the count.

## Invariants

The invariants in `docs/implementation-plan.md` still hold. Quality-plan invariant 2 continues to apply to count-quality work. Drawing pull requests follow invariant 2 below and the table in Tests this plan may change. These also hold for every pull request in this plan.

1. `dotnet test ElliottWave.sln` passes before the pull request is opened. The pull request body records the test count.
2. A test named in `docs/rules.md` keeps its current assertions unless this plan names that test as one the pull request may change. The pull request body lists every test whose assertions changed, and the old and new expectation.
3. `QualityLockTests` keep their current assertions. A drawing pull request does not edit those tests.
4. The same bars and the same settings still return the same primary and the same alternate.
5. A display change does not call `Analyze`. DAY-10 grows only by the toggles a section adds.
6. The chart and the panel paint a scene. They do not decide validity or rank. A line or label omitted from paint stays in the scene. D-05 may drop a child channel line from the scene. The pattern still stores that channel, and the score stays the same.
7. Glyph strings, channel endpoint prices, channel bar indexes, fib prices, invalidation prices, and target prices stay the values the current tests lock.
8. `ElliottWave.Core` does not reference Quantower or `System.Drawing`. Pixel layout that needs a measured text size takes that size as an argument.
9. No new pattern family, no weight retune, no depth change, and no glyph change.
10. D-01 lands first and changes no counting or drawing behavior. Later pull requests may change a D-01 lock only when their section says so.
11. Primary and Alternate stay a switch. This plan does not draw both full counts at once.

## Style constants

These are product constants, not guideline weights. D-03 writes them into `docs/rules.md`. A later pull request changes one only by editing `rules.md` first.

Degree colors, used for the wave line and the label of that degree:

| Degree | Red | Green | Blue |
| --- | --- | --- | --- |
| Submicro | 120 | 120 | 120 |
| Micro | 150 | 150 | 150 |
| Subminuette | 70 | 130 | 140 |
| Minuette | 30 | 144 | 180 |
| Minute | 40 | 90 | 200 |
| Minor | 120 | 80 | 180 |
| Intermediate | 200 | 120 | 40 |
| Primary | 190 | 70 | 50 |
| Cycle | 160 | 50 | 50 |
| Supercycle | 130 | 45 | 40 |
| Grand Supercycle | 100 | 30 | 40 |

Wave-line alpha is 255. Context wave-line and context label alpha is 110. Channel lines use the degree color, dashed, alpha 180, width 1. Fib lines stay goldenrod, alpha 170, width 1. Invalidation stays orange red, alpha 160, dotted, width 1. Targets stay sea green.

The highest painted degree is the highest degree that has an impulse line or a label in the scene being painted. A degree that is only named in Visible degrees, and has no line or label in that scene, does not set the width or the font size. The highest painted degree uses line width 2.5. Each lower painted degree is 0.5 narrower, with a floor of 1.0. An emphasized evidence line stays width 3.

The highest painted degree uses the Font size setting. Each lower painted degree is 2 pixels smaller, with a floor of 10, or with a floor equal to Font size when Font size is below 10.

`MinimumWavePixels` is 28. `MaxPaintedStack` is 3. Stack 0 stays the label nearest the pivot.

## Fixtures

The quality-plan fixtures stay. Drawing locks use the same bars and the same analysis settings: ATR length 3, ATR multiple 0.05, unless a section says otherwise.

**NestedImpulse**, **CleanImpulse**, **DeclineThenCorrection**, and **GapImpulse** are the series named in `docs/quality-plan.md`.

Intraday visible degrees are Subminuette, Minuette, and Minute. A NestedImpulse lock that says "Intraday scene" builds the scene with those three degrees visible, Show context on, Show channels on, Show fibs off, Show invalidation on, and Show targets off, unless the section says otherwise. NestedImpulse currently has no context pattern, so Show context on does not add a line to that scene. On `main`, that Intraday scene draws 13 impulse lines, 4 channel lines, 9 labels, and no invalidation line. The primary invalidation is not finite.

`SceneOptions` channel drawing stays the current behavior when Channel degree is omitted. D-05 names that omitted value All visible. The indicator default Top is a separate setting and is not the `SceneOptions` default.

## Order

D-01, then D-02, D-03, D-04, D-05, D-06, D-07, D-08, D-09. Do not start a pull request before its dependency is merged. Do not combine two of these pull requests to save a review.

Branch name: `cursor/d-0N-short-name-7b96`. The pull request title is the heading below, without the section number. The body starts with the pull request id, then copies that section's goal, in-scope list, and out-of-scope list, and ends with the done-when checks marked pass or fail.

---

## D-01 — Drawing locks

Depends on `main` at `94268e1` or later.

Goal: record the current scene geometry on the drawing fixtures, so a later pull request cannot move a line, a label, or a count by accident.

In scope:

- Add `tests/ElliottWave.Core.Tests/DrawingLockTests.cs`.
- `Nested_impulse_scene_is_locked` analyzes NestedImpulse at depth 3, anchor Minute. It asserts the primary family, degree, origin bar, and end bar that `Nested_impulse_primary_is_locked` already asserts. It builds the Intraday scene with Channel degree omitted, and asserts 13 impulse lines, 4 channel lines, 9 labels, and no invalidation line. The pull request body prints those four values.
- `Nested_impulse_label_stacks_are_locked` builds the same scene and asserts, for every pivot that holds more than one label, the stack index of each degree. The pull request body prints those stacks.
- `Clean_impulse_glyphs_are_locked` analyzes CleanImpulse at depth 1 and builds the analyzer primary with `SceneOptions.LabelsOnly`. On `main` that primary is the impulse from bar 2 to bar 5, and the labels are `((i))`, `((ii))`, `((iii))`. The test asserts those three strings. It does not use the completed scanner impulse from bar 0 to bar 5. The pull request body prints the strings.
- `Gap_channel_geometry_is_locked` repeats the bar-index and wave-2 price assertions of `Gap_channel_passes_through_wave_two`. It does not replace that test.
- `Context_scene_is_locked` analyzes DeclineThenCorrection at depth 1. It builds one scene with Show fibs on, Show channels on, Show invalidation on, Show targets on, and Show context off, and one scene with the same flags and Show context on. It asserts the context family, origin bar, and end bar that `Context_draws_the_completed_impulse_before_the_correction` already asserts. It asserts that the context scene has more impulse lines than the scene with context off, the same fib-line count, the same channel-line count, and the same invalidation price. On `main` that invalidation price is 262.5. The pull request body prints the invalidation price.
- `Fib_lines_carry_ratio_text` analyzes CleanImpulse at depth 1 and builds the analyzer primary with Show fibs on. On `main` that scene draws 2 fib lines, labeled `Wave 2 of wave 1 0.382` and `Wave 3 extension of wave 1 0.618`. The test asserts every fib line label is non-empty and equals the label `main` writes. The pull request body prints those labels.
- `Decline_invalidation_is_locked` analyzes DeclineThenCorrection at depth 1, builds the scene with Show invalidation on, and asserts one invalidation line at 262.5.
- Each lock test's name and the assertion a later pull request is allowed to change are listed in a comment on that test.
- No production code changes. No `rules.md` change. No README change.

Out of scope: any change to ranking, degree, swings, scene, panel, paint, or settings.

Done when:

- `dotnet test` passes, and the new tests pass on the current scene.
- The pull request body prints the locked line counts, label count, the absence of a NestedImpulse invalidation line, the DeclineThenCorrection invalidation price, glyph strings, fib labels, and stacks.
- `git diff main -- src` is empty.

Drift lock: a lock that fails is a bug in the test, not a reason to change the scene in this pull request.

---

## D-02 — Scene display fields

Depends on D-01 merged.

Goal: the scene names the degree, the context flag, and the label bar index that paint will need, and the drawn geometry stays the geometry D-01 locked.

In scope:

- Append these fields. Do not insert them ahead of an existing field. Existing constructors stay valid.
  - `ChartLine`: `string Degree = ""`, `bool Context = false`.
  - `ChartLabel`: `int BarIndex = -1`, `bool Context = false`.
- `SceneBuilder` sets `Degree` on every impulse line, fib line, invalidation line, and target line to the degree of the pattern that produced it. A channel line takes the degree of the child whose stored channel has the same name and bar indexes. When no child owns that channel, the line takes the degree of the pattern being walked. A combination parent stores its children's channels, so those lines take the child degree. It sets `Context` true only on lines and labels drawn for the context pattern. It sets each label `BarIndex` to the pivot bar index.
- Paint does not read the new fields. The chart looks the same as on `main`.
- `Impulse_lines_carry_the_pattern_degree` builds the NestedImpulse Intraday scene and asserts every impulse line degree is one of the visible degrees of the pattern that owns that segment, and no current-count line has `Context` true.
- `Context_lines_are_marked` builds the DeclineThenCorrection scene with Show context on, Show fibs off, Show channels off, and Show invalidation on, and asserts the extra impulse lines have `Context` true, and the primary invalidation has `Context` false.
- `Child_channel_lines_carry_the_child_degree` builds the NestedImpulse Intraday scene and asserts each of the 4 channel lines has degree Subminuette.
- `Labels_carry_the_pivot_bar` builds the NestedImpulse Intraday scene and asserts every label `BarIndex` is the bar whose time and price match that label.
- D-01 locks keep their assertions. Line prices, line bar indexes, label text, label price, and stack indexes stay.

Out of scope: paint, colors, new settings, channel filtering, label movement.

Done when the four new tests pass, the D-01 locks pass, and the indicator paint methods are unchanged.

Drift lock: a new field is metadata. It does not add, drop, or move a line or a label.

---

## D-03 — Degree style

Depends on D-02 merged.

Goal: a nested chart shows degree by line weight, color, and label size, and the context wave is quieter than the current count.

In scope:

- Add DAY-17 to `docs/rules.md`:

  DAY-17. Each degree has one color, used for its wave lines and its labels. The highest painted degree is the highest degree that has an impulse line or a label in the scene. That degree uses line width 2.5 and the Font size setting. Each lower painted degree is 0.5 narrower, with a floor of 1.0, and 2 pixels smaller, with a floor of 10, or with a floor equal to Font size when Font size is below 10. A context line and a context label use that degree's color at alpha 110. Channel lines use the degree color, dashed, width 1. Fib, invalidation, and target colors stay the evidence colors. The color table and these widths live in `docs/rules.md`.

- Add the style constants section of this plan to `docs/rules.md`.
- Add `DegreeStyle` in `ElliottWave.Core`. It returns the color components, alpha, line width, and label size for a degree, given the painted degrees, the Font size, and whether the mark is context. It does not reference `System.Drawing`.
- The indicator paint uses `DegreeStyle` for impulse lines and labels. Evidence lines keep their current pens, except a channel pen takes the degree color of that channel line. Emphasized evidence stays width 3.
- `Degree_style_separates_painted_degrees` asserts that Minute, Minuette, and Subminuette, when those three are the painted degrees and Font size is 14, receive three different colors, widths 2.5, 2.0, and 1.5, and label sizes 14, 12, and 10.
- `Context_style_keeps_the_degree_and_lowers_alpha` asserts a context Minute mark keeps the Minute color and width and uses alpha 110.
- `Font_size_eight_does_not_shrink_below_eight` asserts a lower degree stays size 8 when Font size is 8.
- README names the degree colors only if it already describes chart colors. It does not gain a new settings row in this pull request.

Out of scope: label position, contrast plates, channel filtering, fib text, zoom hiding, status layout.

Done when DAY-17 reads Implemented and the three style tests pass, including `Degree_style_separates_painted_degrees`. D-01 geometry locks still pass.

Drift lock: style changes the pen and the font. It does not change which lines and labels the scene contains.

---

## D-04 — Label placement

Depends on D-03 merged.

Goal: labels are readable on the candles, centered on the pivot bar, and stacked in the order DAY-15 already uses.

In scope:

- Amend DAY-15 in `docs/rules.md` to this text:

  DAY-15. Each chart label carries a stack index. The top visible degree at a pivot has stack 0. Each lower degree at that same pivot and price has the next stack index. Hidden degrees do not take a stack index. The chart places the label from the pivot bar index, centers it on that bar, and offsets it away from the pivot. Stack 0 is the label nearest the pivot. Each higher stack index sits beyond the previous label. A contrast plate is drawn behind the text. The developing mark is drawn on the pivot. At most `MaxPaintedStack` labels, stack 0 through stack 2, are painted at one pivot. A further label stays in the scene. The status says `labels capped` when paint omits one.

- Add `MaxPaintedStack` to the style constants in `docs/rules.md`, value 3.
- Add a layout helper in `ElliottWave.Core` that takes the pivot x and y, whether the label is above the pivot, the measured text width and height, and the outer edge of the previous plate. Stack 0 passes the pivot y as that edge and starts 8 pixels from the pivot. Each later stack starts 2 pixels beyond the previous plate. The helper returns a numeric text rectangle and plate rectangle. It does not reference `System.Drawing`.
- The indicator measures each label, including its own degree size, calls the helper, and draws the plate in the chart background color. If the chart does not expose a background color, the plate is white. The text is drawn centered in the plate, in the degree color. Label x comes from the label bar index through the same bar-time path the channel lines use. A label whose bar index is missing keeps the current time-based x.
- The developing hollow mark is drawn at the pivot x and y.
- Paint draws stack 0, 1, and 2. It does not draw stack 3 or higher. The scene still contains those labels, and their stack indexes stay.
- `Label_stack_zero_is_nearest_the_pivot` calls the helper for a high pivot and asserts stack 0 is closer to the pivot y than stack 1, and both rectangles are centered on the pivot x.
- `Low_pivot_labels_sit_below_the_price` asserts the same order below a low pivot.
- `Nested_labels_at_one_pivot_have_different_stacks` keeps its assertions.
- The indicator display signature does not gain a setting in this pull request. Placement is not a toggle.

Out of scope: changing stack order, changing glyph strings, hiding a degree, channel filtering, fib text.

Done when DAY-15 reads with the amended text, the two layout tests pass, and `LabelStackTests` passes.

Drift lock: a label omitted by the stack cap stays in the scene. Paint does not renumber stacks.

---

## D-05 — Channel degree

Depends on D-04 merged.

Goal: the default chart draws the channels of the shown count, and the child-degree channels remain available.

In scope:

- Amend DAY-14 in `docs/rules.md` to this text:

  DAY-14. A channel is measured on bar index. The scene stores the bar index of each channel endpoint with the time and the price. The chart draws the line from the chart position of those bar indexes, so the line passes through the measured pivot even when the clock gap between bars is uneven. `Show channels` defaults to On. `Channel degree` defaults to Top. When channels are shown and Channel degree is Top, the scene draws a stored channel only when no child of the shown pattern owns that channel. Ownership means a child stores a channel with the same name and the same bar indexes. A channel of a descendant is not drawn. Pivot-bar membership is not the test: a combination's pivot list includes its children's pivots. The shown pattern's degree must be visible, as it is on `main`. When Channel degree is All visible, the scene draws every channel it draws on `main` before this rule: the shown pattern's stored channels, and a channel whose child degree is visible. Context channels are not drawn. Scoring still uses every measured channel. `SceneOptions` defaults Channel degree to All visible, so a caller that omits it keeps the `main` scene. The panel still lists the pattern's stored channels. Selecting a channel that Top does not draw does not add that line to the chart.

- Add DAY-10's toggle list the Channel degree setting. Toggling it does not call `Analyze`.
- Add `ChannelDegree` to the indicator, variants Top and All visible, default Top. Pass it through `SceneOptions`. The display signature includes it. `SceneOptions` defaults the omitted value to All visible.
- `SceneBuilder` applies the filter. The pattern's stored channels do not change.
- `Top_channel_degree_draws_the_shown_count_only` analyzes NestedImpulse at depth 3 and builds the primary Intraday scene with channels on and Channel degree Top. The primary stores two corrective channels, and each is owned by a Subminuette child. The scene draws no channel line. The same test builds the alternate scene with Channel degree Top. The alternate is the Minuette zigzag from bar 8 to bar 21 and stores one corrective channel of its own. That scene draws 2 channel lines and no child channel.
- `All_visible_channel_degree_draws_child_channels` builds the alternate scene with Channel degree All visible and asserts the channel-line count is greater than 2. It also builds the NestedImpulse primary Intraday scene with Channel degree omitted and asserts 4 channel lines, the count D-01 locked.
- `Hidden_shown_degree_draws_no_top_channel` builds the NestedImpulse alternate with Channel degree Top and Visible degrees that omit Minuette. The scene draws no channel line.
- `Gap_channel_passes_through_wave_two` keeps its assertions. That test omits Channel degree, so it still sees the parent channel. `Child_channels_are_drawn_when_channels_are_shown` keeps its assertions for the same reason.
- `Evidence_toggle_does_not_rescan` adds a scene build that changes only Channel degree and asserts `AnalyzeCalls` stays put. Existing toggle assertions stay.
- README sets Channel degree to Top and says Show channels stays On.

Out of scope: channel measurement, channel prices, scoring, label placement, fib text.

Done when DAY-14 reads with the amended text, the three channel-degree tests pass, and the gap channel test and `Child_channels_are_drawn_when_channels_are_shown` pass.

Drift lock: hiding a child channel does not remove that channel from the pattern and does not change its score.

---

## D-06 — Evidence labels

Depends on D-05 merged.

Goal: a fib line and the invalidation line can be read on the chart.

In scope:

- Add DAY-18 to `docs/rules.md`:

  DAY-18. When fibs are shown, the chart draws each fib line's stored label at the right end of that line. The fib label size is 2 pixels smaller than the lowest painted wave label, with a floor of 8. Two label rectangles overlap when they intersect, including a shared edge. When labels overlap, the chart keeps one label from that group: an emphasized label first, then the label whose line is nearer the latest close, then the earlier line in the scene. The other labels in the group are omitted. The omitted lines stay drawn. The invalidation line shows the invalidation price at its right end, in the symbol price format. Target labels stay as they are.

- The indicator paints those labels. It uses the label text already stored on the fib line. It formats the invalidation price with the same price format the target label uses.
- Add a helper in `ElliottWave.Core` that takes measured fib-label rectangles, the emphasized flags, the distance of each line from the latest close, and the scene order, and returns which labels to paint. It does not reference `System.Drawing`.
- `Overlapping_fib_labels_keep_the_emphasized_ratio` passes two overlapping rectangles, one emphasized, and asserts only the emphasized label is kept.
- `Separate_fib_labels_are_both_kept` passes two rectangles that do not overlap and asserts both are kept.
- `Three_overlapping_fib_labels_keep_one` passes three rectangles that all intersect, none emphasized, and asserts the label nearer the latest close is kept. A second case gives the two nearer lines the same distance and asserts the earlier scene order is kept.
- `Fib_lines_carry_ratio_text` keeps its assertion. The scene text does not change.
- Invalidation price tests keep their assertions.

Out of scope: which fibs the scene selects, the 0.12 deviation filter, target prices, channel labels other than the fib and invalidation text this section names.

Done when DAY-18 reads Implemented and the three overlap tests pass.

Drift lock: omitting a fib label does not omit the fib line and does not change the ratio.

---

## D-07 — Zoom density

Depends on D-06 merged.

Goal: a zoomed-out chart keeps the top degree readable, and wave lines can be hidden without hiding the count.

In scope:

- Add DAY-19 to `docs/rules.md`:

  DAY-19. `Show wave lines` defaults to On. When it is off, the chart paints labels and does not paint impulse lines. `Minimum wave pixels` defaults to 28. Pixel length is the distance between the segment's two chart points. When wave lines are shown, the chart omits a lower painted-degree impulse segment whose pixel length is below that minimum. A context segment follows the same minimum. The highest painted degree is not omitted by this minimum. A label is omitted only when every impulse segment that ends at that label's pivot and degree is omitted. A label that also belongs to a segment that stays painted stays painted. An omitted line and an omitted label stay in the scene. Changing either setting does not call `Analyze`.

- Add `MinimumWavePixels` to the style constants in `docs/rules.md`, value 28.
- Add both settings to DAY-10. Toggling either one does not call `Analyze`.
- Add both settings to the indicator. Include both in the display signature. Neither setting is part of `AnalysisSignature`.
- Add a helper in `ElliottWave.Core` that takes the pixel length, whether the segment is the highest painted degree, whether wave lines are shown, and the minimum. It returns whether the segment is painted. A second helper takes the labels and the segments that stayed painted, and returns which labels stay painted. Neither helper references `System.Drawing`.
- The indicator computes pixel length as the distance between the chart coordinates of the segment's bar indexes.
- `Short_lower_degree_wave_is_omitted_from_paint` asserts a Minuette segment of 20 pixels is omitted when Minute is also a painted degree and the minimum is 28.
- `Top_degree_wave_stays_when_short` asserts a Minute segment of 20 pixels stays when Minute is the highest painted degree.
- `Wave_lines_off_omits_impulse_segments` asserts the helper omits an impulse segment when wave lines are off, including a top-degree segment.
- `Shared_pivot_label_stays_when_one_segment_stays` asserts a label stays painted when one adjoining segment is omitted and the other adjoining segment stays painted.
- The NestedImpulse scene lock still sees the same impulse-line count. Zoom hiding is paint, and the scene test does not apply it.
- README adds Show wave lines On and Minimum wave pixels 28.

Out of scope: changing Visible degrees, changing Depth, dropping lines from the scene, panel changes.

Done when DAY-19 reads Implemented and the four density tests pass.

Drift lock: a wave hidden by zoom is still in the scene and still in the panel. The helper does not call `Analyze`.

---

## D-08 — Chart chrome

Depends on D-07 merged.

Goal: the status, the legend, and the optional chart reasoning stay readable, and the long rule text stays in the scene and the panel.

In scope:

- Add DAY-20 to `docs/rules.md`:

  DAY-20. The chart status is drawn on a contrast plate. The status names the degree, the family, and whether fibs, channels, and targets are on. The notice stays on the status. When paint omitted a label under DAY-15 or DAY-19, the status says so. A legend sits under the status, on the same kind of plate, and shows the color of each degree currently painted and a sample of each evidence layer that is on. When Show reasoning is on, the chart draws the four narrative sentences under the legend. It does not draw the describe line, the rule lines, the invalidation line, or the limit line on the chart. `ChartScene.Reasoning` keeps those lines and the four sentences. The panel keeps the full checklist.

- The indicator draws the status plate, the legend under it, and, when Show reasoning is on, the four sentences from `CountNarrative`. It does not draw the rule lines on the chart. The notice stays on the status plate.
- `ChartScene.Reasoning` is unchanged. `Narrative_names_primary_alternate_invalidation_and_next_wave` and the tests that read rule text from `scene.Reasoning` keep their assertions.
- `Panel_matches_the_indicator_result` keeps its assertions.
- The catalog requires each Implemented row to name a unique test. `Chart_reasoning_stays_in_the_scene` asserts the scene reasoning still contains the full describe text, including the invalidation line, and the four sentences, and that the indicator paints those four sentences and does not paint `scene.Reasoning`.
- The legend is paint. It adds no scene line.
- README says Show reasoning stays Off, and that the chart reasoning is the four sentences.

Out of scope: narrative wording, panel layout, new analysis, moving the status to a separate window.

Done when DAY-20 reads Implemented, `Chart_reasoning_stays_in_the_scene` passes, the narrative tests pass, and the panel match test passes.

Drift lock: shortening the chart text does not shorten `ChartScene.Reasoning` and does not change the four sentences.

---

## D-09 — Live chart check

Depends on D-08 merged.

Goal: the finished drawing is checked on a real chart, and any paint defect is fixed without changing the count or the scene geometry.

In scope:

- Re-run `Session_sized_window_meets_the_time_budget`.
- Build the indicator and the panel with `-p:QuantowerBin` when a terminal is present. Record the Quantower version.
- Run this script on one liquid symbol, once on a one-minute chart and once on a daily chart. Write the symbol, the period, and what appeared into the pull request body:
  1. Add the indicator. A primary count shows within one bar close. The status names the degree. The visible degrees use different line weights.
  2. Labels are readable on the candles. A developing end is marked on the pivot.
  3. Channels are on, and the default chart shows the shown count's channels. Child channels are absent until Channel degree is All visible.
  4. Turn Channel degree to All visible. Child channels appear. The pivots do not change. Turn it back to Top.
  5. Turn Show fibs on. Each fib line shows its ratio. Turn fibs off.
  6. The invalidation line shows its price.
  7. Zoom out. Short lower-degree waves leave the chart. The top degree stays. Zoom back in. Those waves return.
  8. Turn Show wave lines off. Labels stay. Turn it back on.
  9. Turn Show context off. The current count stays. Turn it back on. The context wave is quieter than the current count.
  10. Open the panel. The four narrative sentences match the chart count. Turn Show reasoning on. The chart shows those four sentences.
- If no Quantower terminal is available, the pull request body says so, and the script stays unmarked. The pull request does not claim the live chart passed.
- A paint defect found on the chart is fixed in this pull request only when the fix does not change primary, alternate, pivots, scores, or the D-01 geometry locks. A counting defect returns to the quality plan. This pull request does not add a pattern or a guideline.
- README states the finished drawing defaults: Show channels On, Channel degree Top, Show wave lines On, Minimum wave pixels 28, Show context On, Show fibs Off, Show reasoning Off, Show targets Off.

Out of scope: new rules, weight changes, a backtester, broker orders.

Done when DAY-11 passes and the pull request body records either the completed script or the absence of a Quantower terminal.

Drift lock: a live-chart surprise is not fixed by moving a pivot, by changing a glyph, or by dropping a line from the scene.

---

## Settings this plan adds or changes

| Setting | Pull request | Default |
| --- | --- | --- |
| Channel degree | D-05 | Top |
| Show wave lines | D-07 | On |
| Minimum wave pixels | D-07 | 28 |

Show channels stays On. The channels drawn by that default become the shown count's channels when D-05 lands. Every other setting keeps its current default.

## Tests this plan may change

Only these existing tests may change assertions, and only in the pull request named:

| Test | Pull request | Allowed change |
| --- | --- | --- |
| `Evidence_toggle_does_not_rescan` | D-05 | Adds a Channel degree scene build. Existing toggle assertions stay |
| `Gap_channel_passes_through_wave_two` | none | No assertion change. D-05 must leave the parent channel drawn |
| `Child_channels_are_drawn_when_channels_are_shown` | none | No assertion change. The test omits Channel degree, and the omitted value stays All visible |

Every other test keeps its current assertions. D-01 locks may change only where a later section says so. No later section in this plan allows a D-01 geometry assertion to change. D-05 keeps the NestedImpulse primary channel-line count at 4 when Channel degree is omitted.

## Left out

- Circled or bracketed Frost and Prechter glyphs. The catalog and the tests lock the current strings.
- Drawing Primary and Alternate on the same chart.
- Per-degree color pickers. The default style table is the fix.
- A change to swing detection, ranking, or guideline weights.

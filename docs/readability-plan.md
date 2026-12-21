# Readability plan

This file is the contract for making the Elliott Wave chart labels and the reasoning panel readable. Implement the pull requests in order. A pull request may do only what its section allows. If a section is wrong, edit this file in that pull request before changing code, and say why in the pull request body.

PR-01 through PR-14 in [implementation-plan.md](implementation-plan.md) are complete. Q-01 through Q-10 in [quality-plan.md](quality-plan.md) are complete. D-01 through D-09 in [drawing-plan.md](drawing-plan.md) are complete. L-01 through L-08 in [learner-plan.md](learner-plan.md) are complete. This plan starts from `main` at `45415dd`, where `dotnet test ElliottWave.sln` passes 241 tests. `Session_sized_window_meets_the_time_budget` is a time budget. A single failure under load is re-run once. A second failure is a defect.

The rule catalog stays [rules.md](rules.md). A pull request that adds or amends a product rule copies that rule's row into `rules.md` in the same change, with status Planned until the named test passes, then Implemented. Guideline weights, search limits, ranking, glyph strings, fib ratios, channel endpoints, and target prices do not change in this plan.

## What finished means

A trader can read the wave labels and the panel on a light chart or a dark chart:

- Each wave label keeps its contrast plate. The plate is no longer paired with a light degree color.
- `Label plate` defaults to white. `Label text` defaults to black. The trader can change both colors in the indicator settings. Quantower shows those settings as color pickers. The public chart API does not return the chart background color, so the indicator does not read the Quantower theme.
- The degree color stays on the wave line and on the legend swatch. The label text uses `Label text`.
- A context label uses `Label text` at full opacity. A context wave line stays at alpha 110.
- Fib text, the invalidation price, the target text, and a hover fib label use the same plate and the same text color.
- The status, the legend, the reading sentences, and the hover explanation keep the gold plate and the black text.
- The panel has its own `Font size`, `Background`, and `Text` settings. Those settings do not change a panel row's text.

The count does not change. Primary, alternate, pivots, prices, scores, invalidation, channel measurements, fib ratios, target prices, glyph strings, and label positions stay the values `main` returns.

## Findings

The label plate is white, and the label text is the degree color. Several degree colors are light on white. Micro is about 3.0:1, Intermediate about 3.4:1, and Minuette about 3.7:1. A context label is drawn at alpha 110, and every degree then falls between about 1.5:1 and 2.5:1 on that white plate.

Fib text, the invalidation price, and the target text have no plate. Goldenrod at alpha 170 is about 1.7:1 on white. The invalidation price at alpha 160 is about 2.3:1.

The status, the legend, the reading sentences, and the hover explanation already use a gold plate and black text, about 15:1.

The panel paints a white background, black text, and a 9 pixel font. Its settings are Symbol and Period only.

`IChart` and `IChartWindow` do not expose the chart background color or the chart text color. Quantower Window colors and the Themes editor change Quantower's own panels. A custom indicator paints the colors in its own code. An indicator `Color` input, and a panel `SettingItemColor` or `SettingItemInteger`, are the settings Quantower can show.

Removing the plate would put the glyph back on the candles. This plan keeps the plate.

## Invariants

The invariants in `docs/implementation-plan.md`, `docs/quality-plan.md`, `docs/drawing-plan.md`, and `docs/learner-plan.md` still hold. These also hold for every pull request in this plan.

1. `dotnet test ElliottWave.sln` passes before the pull request is opened. The pull request body records the test count.
2. A test named in `docs/rules.md` keeps its current assertions unless this plan names that test as one the pull request may change. The pull request body lists every test whose assertions changed, and the old and new expectation.
3. `QualityLockTests`, `DrawingLockTests`, and `LearnerLockTests` keep their current assertions. A readability pull request does not edit those tests.
4. The same bars and the same settings still return the same primary and the same alternate.
5. A display change does not call `Analyze`. DAY-10 grows only by the settings a section adds.
6. The chart and the panel paint a scene or a stored count. They do not decide validity or rank.
7. Glyph strings, label positions, stack order, channel endpoint prices, channel bar indexes, fib prices, invalidation prices, and target prices stay the values the current tests lock.
8. `ElliottWave.Core` does not reference Quantower or `System.Drawing`. Degree colors, line widths, and label sizes stay in `DegreeStyle`.
9. No new pattern family, no weight retune, no depth change, no glyph change, and no new fib ratio.
10. R-01 lands first and changes no counting, drawing, panel, or hover behavior. Later pull requests may change an R-01 lock only when their section says so.
11. The wave-label plate stays. A later pull request in this plan does not remove it.
12. Show fibs, Show targets, Show reasoning, Show channels, Channel degree, and Hover evidence keep their current defaults.

## Fixtures

The quality-plan, drawing-plan, and learner-plan fixtures stay. Readability locks use the same bars and the same analysis settings.

- CleanImpulse at depth 1: the primary is the impulse from bar 2 to bar 5. Labels are `((i))`, `((ii))`, `((iii))`.
- NestedImpulse at depth 3, anchor Minute, Intraday scene with Channel degree omitted: 13 impulse lines, 4 channel lines, 9 labels, no invalidation line.
- DeclineThenCorrection at depth 1: the primary is a BarrierTriangle from bar 3 to bar 8. Invalidation is 262.5.

## Order

R-01, then R-02, R-03, R-04, R-05. Do not start a pull request before its dependency is merged. Do not combine two of these pull requests to save a review.

Branch name: `cursor/r-0N-short-name-7b96`. The pull request title is the heading below, without the section number. The body starts with the pull request id, then copies that section's goal, in-scope list, and out-of-scope list, and ends with the done-when checks marked pass or fail.

---

## R-01 — Readability locks

Depends on `main` at `45415dd` or later.

Goal: record the current label plate, label text color, evidence text, and panel paint, so a later pull request cannot change the count or the scene by accident.

In scope:

- Add `tests/ElliottWave.Core.Tests/ReadabilityLockTests.cs`.
- `Label_plate_is_white_and_label_text_uses_the_degree_color` reads `src/ElliottWave.Quantower/ElliottWaveIndicator.cs` and asserts the label paint fills the plate with `Color.White` and draws the label with the degree color from `DegreeStyle`.
- `Context_label_uses_degree_alpha` asserts that same label paint uses `style.Alpha`.
- `Evidence_text_has_no_plate` asserts the fib label, the invalidation price, and the target text are drawn with no `FillRectangle` in those paint paths.
- `Panel_paint_is_white_black_and_nine_pixels` reads `src/ElliottWave.Quantower.Panel/ElliottWaveRenderer.cs` and asserts the font size is 9, the background is `Color.White`, and the text is `Color.Black`.
- `Degree_colors_stay_locked` asserts Minute is `(40, 90, 200)`, Minuette is `(30, 144, 180)`, and Subminuette is `(70, 130, 140)`.
- `Nested_impulse_scene_stays_locked` builds the NestedImpulse Intraday scene and asserts 13 impulse lines, 4 channel lines, 9 labels, and no invalidation line.
- `Label_stack_zero_is_nearest_the_pivot` and `Degree_style_separates_painted_degrees` keep their assertions.
- No `src` change.

Out of scope: changing a color, a plate, a font size, a rule, or a panel row.

Done when the new lock tests pass and `dotnet test ElliottWave.sln` passes.

Drift lock: this pull request records paint. It does not change paint.

---

## R-02 — Label contrast

Depends on R-01 merged.

Goal: a wave label stays on its plate, and the text contrasts with that plate.

In scope:

- Amend DAY-15 in `docs/rules.md` so the contrast plate uses `Label plate`, and the label text uses `Label text`. The plate stays. Placement, stack order, and `MaxPaintedStack` stay.
- Amend DAY-17 in `docs/rules.md` so the degree color stays on the wave line and the legend swatch. The label text uses `Label text`. A context wave line stays at alpha 110. A context label uses `Label text` at full opacity.
- Amend DAY-10 in `docs/rules.md` so `Label plate` and `Label text` change the chart only and do not call `Analyze`.
- Add DAY-25:

  DAY-25. `Label plate` defaults to white. `Label text` defaults to black. Each wave label is drawn on a plate of `Label plate`, and the glyph uses `Label text`. A context label uses the same two colors at full opacity. Changing either color does not call `Analyze`. The degree color stays on the wave line and the legend swatch.

- Add the two indicator settings. Include both in the display signature. Neither is part of `AnalysisSignature`.
- The label paint fills the plate with `Label plate` and draws the glyph with `Label text`. It does not use the degree color or `style.Alpha` for that text.
- `Label_text_defaults_to_black_on_a_white_plate` asserts the two defaults, and asserts the label paint uses those two settings.
- `Context_label_uses_the_label_text_color` asserts the context label paint uses `Label text` and does not use `style.Alpha`.
- `Evidence_toggle_does_not_rescan` may add that the two color settings are outside `AnalysisSignature`. Its current assertions stay.
- `Label_plate_is_white_and_label_text_uses_the_degree_color` and `Context_label_uses_degree_alpha` may change to the new paint. The R-01 scene, degree-color, and panel locks stay.
- `Degree_style_separates_painted_degrees`, `Context_style_keeps_the_degree_and_lowers_alpha`, and `Label_stack_zero_is_nearest_the_pivot` keep their assertions. `DegreeStyle` still returns the degree color and context alpha 110 for the wave line.
- README adds `Label plate` white and `Label text` black.

Out of scope: fib text, invalidation text, target text, hover fib text, the gold status plates, panel settings, removing the plate, changing a degree color.

Done when DAY-25 reads Implemented and the two label-contrast tests pass.

Drift lock: the plate stays, and the label position stays. Only the plate color and the label text color change.

---

## R-03 — Evidence text contrast

Depends on R-02 merged.

Goal: fib text, the invalidation price, the target text, and a hover fib label use the same plate and the same text color as the wave label.

In scope:

- Amend DAY-25 so those four texts are drawn on `Label plate` and use `Label text`. The fib line, the invalidation line, and the target zone keep their current colors.
- The indicator draws that plate behind each of those texts. The text uses `Label text` at full opacity.
- `Evidence_text_uses_the_label_plate` asserts the fib label, the invalidation price, the target text, and the hover fib label each fill a plate and draw with `Label text`.
- `Evidence_text_has_no_plate` may change to the new paint. The R-01 scene and degree-color locks stay.
- `Fib_lines_carry_ratio_text` keeps its assertions. The fib label string stays.
- `Default_scene_omits_fibs_and_targets` keeps its assertions. The default scene still has no fib line and no target line.

Out of scope: changing a fib ratio, an invalidation price, a target price, the gold status plates, panel settings, removing the plate.

Done when the evidence-text test passes and the default scene still omits fibs and targets.

Drift lock: the evidence line colors and the stored prices stay. Only the text plate and the text color change.

---

## R-04 — Panel text

Depends on R-03 merged.

Goal: the panel font size, background, and text color can be set without changing a panel row.

In scope:

- Add DAY-26:

  DAY-26. The panel `Font size` defaults to 9. The panel `Background` defaults to white. The panel `Text` defaults to black. Changing any of these three settings repaints the panel and does not call `Analyze`. The panel rows keep their current text.

- Add the three panel settings. `Font size` is an integer from 8 to 32. `Background` and `Text` are colors.
- The panel paints with those three settings. Row order, row text, and the row click stay.
- `Panel_settings_default_to_nine_white_and_black` asserts the three defaults, and asserts the panel paint uses those settings.
- `Panel_paint_is_white_black_and_nine_pixels` may change to the new settings paint. The default values stay 9, white, and black.
- `Panel_matches_the_indicator_result`, `Panel_matches_the_chart_narrative`, `Panel_rows_keep_the_checklist`, and `Blank_panel_lists_published_charts` keep their assertions.
- README adds the three panel defaults.

Out of scope: changing a panel row, the chart label paint, the gold status plates, removing the plate.

Done when DAY-26 reads Implemented and the panel-settings test passes.

Drift lock: the panel checklist stays. Only the panel font size and the two panel colors can change, and their defaults stay the current paint.

---

## R-05 — Readability check

Depends on R-04 merged.

Goal: the finished readability paint is checked, and any paint defect is fixed without changing the count or the scene geometry.

In scope:

- Re-run `Session_sized_window_meets_the_time_budget`.
- Build the indicator and the panel with `-p:QuantowerBin` when a terminal is present. Record the Quantower version.
- Run this script on one liquid symbol, once on a one-minute chart and once on a daily chart. Write the symbol, the period, and what appeared into the pull request body:
  1. Add the indicator. A wave label sits on a white plate, and the glyph is black.
  2. The wave line still uses the degree color. The legend swatch still uses the degree color.
  3. A context label uses the same black text at full opacity. The context line stays quieter than the current count.
  4. Turn Show fibs on. Each fib label sits on the label plate and uses the label text color. Turn fibs off.
  5. The invalidation price sits on the label plate and uses the label text color.
  6. Set `Label plate` to a dark color and `Label text` to a light color. The labels stay readable. Set both back to the defaults.
  7. Open the panel. The rows match the chart count. Set the panel font size to 14. The row text stays. Set it back to 9.
  8. Hover a wave label. The hover explanation stays on the gold plate with black text.
- If no Quantower terminal is available, the pull request body says so, and the script stays unmarked. The pull request does not claim the live chart passed.
- A paint defect found on the chart is fixed in this pull request only when the fix does not change primary, alternate, pivots, scores, or the D-01, L-01, and R-01 locks. A counting defect returns to the quality plan. This pull request does not add a pattern or a guideline.
- README states the finished defaults: Label plate white, Label text black, panel Font size 9, panel Background white, panel Text black. The wave-label plate stays.

Out of scope: new rules, weight changes, a backtester, broker orders.

Done when DAY-11 passes and the pull request body records either the completed script or the absence of a Quantower terminal.

Drift lock: a live-chart surprise is not fixed by moving a pivot, by changing a glyph, by removing the plate, or by adding a hover line to the default scene.

---

## Settings this plan adds or changes

| Setting | Pull request | Default |
| --- | --- | --- |
| Label plate | R-02 | White |
| Label text | R-02 | Black |
| Panel Font size | R-04 | 9 |
| Panel Background | R-04 | White |
| Panel Text | R-04 | Black |

Show fibs stays Off. Show targets stays Off. Show reasoning stays Off. Show channels stays On. Hover evidence stays On. Chart Font size stays 14. Every other setting keeps its current default.

## Tests this plan may change

Only these existing tests may change assertions, and only in the pull request named:

| Test | Pull request | Allowed change |
| --- | --- | --- |
| `Label_plate_is_white_and_label_text_uses_the_degree_color` | R-02 | The label paint uses `Label plate` and `Label text`. The plate stays |
| `Context_label_uses_degree_alpha` | R-02 | The context label uses `Label text` at full opacity |
| `Evidence_toggle_does_not_rescan` | R-02 | May add that the two label color settings are outside `AnalysisSignature`. Current assertions stay |
| `Evidence_text_has_no_plate` | R-03 | Those texts gain the label plate and `Label text` |
| `Panel_paint_is_white_black_and_nine_pixels` | R-04 | The panel paint uses the three panel settings. The defaults stay 9, white, and black |
| `Degree_style_separates_painted_degrees` | none | No assertion change |
| `Context_style_keeps_the_degree_and_lowers_alpha` | none | No assertion change. `DegreeStyle` still returns context alpha 110 |
| `Label_stack_zero_is_nearest_the_pivot` | none | No assertion change |
| `Fib_lines_carry_ratio_text` | none | No assertion change |
| `Default_scene_omits_fibs_and_targets` | none | No assertion change |
| `Nested_impulse_scene_is_locked` | none | No assertion change |
| `Panel_matches_the_indicator_result` | none | No assertion change |
| `Narrative_sentences_are_locked` | none | No assertion change |

Every other test keeps its current assertions. R-01 locks may change only where a later section says so. No later section in this plan allows an R-01 scene, degree-color, or count assertion to change.

## Left out

- Removing the wave-label plate.
- Reading the Quantower theme or the chart Window colors. The public chart API does not return those colors.
- Changing a degree color, a line width, or a label size.
- Changing the gold plate on the status, the legend, the reading sentences, or the hover explanation. Black on gold is already readable.
- Changing chart Font size, glyph strings, or label positions.
- A new pattern, a weight change, or a narrative rewrite.

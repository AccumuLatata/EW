# Elliott Wave rule catalog

This is the contract for which rules the Quantower plugin implements. A pull request that adds or changes a rule updates the status and the test name in the same change. A guideline never invalidates a count while the Orthodox profile is selected.

Status values:

- **Partial** — the behavior is already in PR-01, covered by the existing engine tests under different method names, or by a narrower measurement the later pull request replaces. The test column is the name required before the row can become Implemented.
- **Planned** — specified, not implemented.
- **Implemented** — a test with the name in this table passes. No row is Implemented until that test exists. PR-02 adds the names for the impulse rows it preserves, including the fixtures PR-01 does not isolate.

Profiles:

- **Orthodox** — default. Hard and position rules invalidate. Guidelines only score.
- **Strict** — opt-in. S-1, S-2, S-3, and S-5 promote the guideline named in the last table. S-4 drops a truncation that IMP-12 allows. Each switch is independent and off by default. Profile Strict with every switch off matches Orthodox.

NEoWave is not a profile. It is a separate method, and this plugin does not implement it.

## Exclusions

These are decisions, not unimplemented rows. The catalog audit does not look for them.

- The second retrace after an extended fifth is not scored. GDE-20 scores only the corrective that follows that fifth.
- A brief overlap of intraday extremes, including on futures, does not get an exception. IMP-4 applies to wicks.
- There is no 80%–90% band in which a flat and a zigzag share a hard classification. The flat floor is 90%.
- A touch of an invalidation price invalidates. "Through" includes the touch.

## Impulse

| ID | Rule | Class | Profile | PR | Status | Test |
| --- | --- | --- | --- | --- | --- | --- |
| IMP-1 | Wave 2 does not retrace 100% or more of wave 1. A wick or a pivot that touches the origin invalidates, including a double bottom at the origin. | Hard | Orthodox | PR-02 | Implemented | `Wave2_through_the_origin_is_invalid` |
| IMP-2 | Wave 3 is never the shortest of waves 1, 3, and 5 in price. Lengths that compare equal under `PriceMath.Epsilon` count as a tie, and a tie is shortest. | Hard | Orthodox | PR-02 | Implemented | `Wave3_tie_for_shortest_price_is_invalid` |
| IMP-3 | This plugin also rejects a wave 3 that is the shortest of waves 1, 3, and 5 in percent of each leg's starting price. A tie under `PriceMath.Epsilon` fails. | Hard | Orthodox | PR-02 | Implemented | `Wave3_shortest_in_percent_is_invalid` |
| IMP-4 | In an impulse, wave 4 does not enter the price territory of wave 1. Measured on wicks from the bar after wave 3's end through wave 4's end. A wick touch invalidates. | Hard | Orthodox | PR-02 | Implemented | `Wave4_wick_into_wave1_is_invalid` |
| IMP-5 | Wave 3's extreme exceeds wave 1's extreme. | Hard | Orthodox | PR-02 | Implemented | `Wave3_must_exceed_wave1` |
| IMP-6 | Wave 1 subdivides as an impulse or a leading diagonal. | Hard | Orthodox | PR-06 | Implemented | `Wave1_subdivision_is_motive` |
| IMP-7 | Wave 3 subdivides as an impulse and never as a diagonal. | Hard | Orthodox | PR-06 | Implemented | `Wave3_subdivision_is_impulse` |
| IMP-8 | Wave 5 subdivides as an impulse or an ending diagonal. | Hard | Orthodox | PR-06 | Implemented | `Wave5_subdivision_is_motive` |
| IMP-9 | Wave 2 subdivides as a corrective pattern. | Hard | Orthodox | PR-06 | Implemented | `Wave2_subdivision_is_corrective` |
| IMP-10 | Wave 4 subdivides as a corrective pattern. | Hard | Orthodox | PR-06 | Implemented | `Wave4_subdivision_is_corrective` |
| IMP-11 | The live search rejects a triangle in wave 2 of an impulse. The position table is TRI-2. | Position | Orthodox | PR-06 | Implemented | `Wave2_triangle_is_invalid` |
| IMP-12 | A fifth-wave truncation is valid when wave 5 fails to exceed wave 3 and the other impulse rules hold. The label says truncated. This row permits the pattern. It does not reject it. | Hard | Orthodox | PR-02 | Implemented | `Truncated_fifth_remains_valid` |
| IMP-13 | The score is higher when exactly one of waves 1, 3, and 5 is extended, meaning its price length is at least 1.618 times the shortest of the other two. When wave 1 and wave 3 are within the fib full-credit band of each other, the extended wave is expected to be wave 5, and that case takes the same points rather than a second award. | Guideline | Orthodox | PR-07 | Implemented | `Extension_raises_the_guideline_score` |
| IMP-14 | The six pivots alternate in kind and move forward in time. | Hard | Orthodox | PR-02 | Implemented | `Pivot_sequence_alternates` |

## Diagonals

| ID | Rule | Class | Profile | PR | Status | Test |
| --- | --- | --- | --- | --- | --- | --- |
| DIA-1 | An ending diagonal occurs only as wave 5 or wave C. A top-level diagonal with no parent is assigned in PR-06: zigzag legs make it Ending, a 5-3-5-3-5 internal form makes it Leading, and monowave legs at the bottom degree make it Ending. | Position | Orthodox | PR-05 | Implemented | `Ending_diagonal_only_in_wave5_or_c` |
| DIA-2 | A leading diagonal occurs only as wave 1 or wave A. | Position | Orthodox | PR-05 | Implemented | `Leading_diagonal_only_in_wave1_or_a` |
| DIA-3 | Wave 4's pivot enters the price span of wave 1, measured from the origin pivot to the wave-1 pivot. Wicks do not satisfy this rule. Without that pivot overlap the pattern is not a diagonal. A wick overlap that fails IMP-4 is an invalid impulse and is not promoted to a diagonal. | Hard | Orthodox | PR-05 | Implemented | `Diagonal_requires_overlap` |
| DIA-4 | A contracting diagonal has converging boundaries through waves 1–3 and 2–4. Wave 3 is shorter than wave 1 in price, wave 5 is shorter than wave 3, wave 4 is shorter than wave 2, and wave 3's extreme still exceeds wave 1's extreme. | Hard | Orthodox | PR-05 | Implemented | `Contracting_diagonal_boundaries_converge` |
| DIA-5 | An expanding diagonal has diverging boundaries and the mirror length rules: each actionary wave is longer than the previous, and each corrective wave is longer than the previous. The classification is hard. The score penalty is the weight in the weights table. | Hard | Orthodox | PR-05 | Implemented | `Expanding_diagonal_boundaries_diverge` |
| DIA-6 | Each leg of an ending diagonal subdivides as a zigzag. | Hard | Orthodox | PR-06 | Implemented | `Ending_diagonal_legs_are_zigzags` |
| DIA-7 | A leading diagonal's legs are either 5-3-5-3-5 or 3-3-3-3-3. Both are valid. | Hard | Orthodox | PR-06 | Implemented | `Leading_diagonal_accepts_both_internal_forms` |
| DIA-8 | Wave 2 of a diagonal does not pass the start of wave 1. A touch invalidates. | Hard | Orthodox | PR-05 | Implemented | `Diagonal_wave2_holds_the_origin` |
| DIA-9 | Wave 3 of a diagonal is never the shortest of waves 1, 3, and 5, in price and in percent, with the same tie rule as IMP-2 and IMP-3. | Hard | Orthodox | PR-05 | Implemented | `Diagonal_wave3_is_not_shortest` |
| DIA-10 | A throw-over of the 1–3 boundary raises the guideline score. It is not required. | Guideline | Orthodox | PR-07 | Implemented | `Diagonal_throwover_is_a_guideline` |

## Zigzags

| ID | Rule | Class | Profile | PR | Status | Test |
| --- | --- | --- | --- | --- | --- | --- |
| ZIG-1 | Wave A subdivides as an impulse or a leading diagonal. | Hard | Orthodox | PR-06 | Implemented | `Zigzag_a_is_motive` |
| ZIG-2 | Wave B subdivides as a corrective pattern. | Hard | Orthodox | PR-06 | Implemented | `Zigzag_b_is_corrective` |
| ZIG-3 | Wave C subdivides as an impulse or an ending diagonal. | Hard | Orthodox | PR-06 | Implemented | `Zigzag_c_is_motive` |
| ZIG-4 | Wave B does not pass the start of wave A. A touch of the origin is still a zigzag. A trade beyond the origin is not a zigzag. | Hard | Orthodox | PR-03 | Implemented | `Zigzag_b_beyond_the_origin_is_invalid` |
| ZIG-5 | Wave C ends beyond wave A. Falling short lowers the guideline score and leaves the zigzag valid. | Guideline | Orthodox | PR-03 | Implemented | `Zigzag_c_beyond_a_scores_higher` |
| ZIG-6 | A double zigzag is two zigzags joined by one corrective X, labeled W-X-Y. Y ends beyond the end of W in W's direction. | Hard | Orthodox | PR-03 | Implemented | `Double_zigzag_is_wxy` |
| ZIG-7 | A triple zigzag is three zigzags joined by two corrective X waves, labeled W-X-Y-X-Z. Each actionary wave ends beyond the previous actionary wave in W's direction. | Hard | Orthodox | PR-03 | Implemented | `Triple_zigzag_is_wxyxz` |
| ZIG-8 | Wave X of a double or triple zigzag does not pass the origin of W. A touch holds. | Hard | Orthodox | PR-03 | Implemented | `Zigzag_x_holds_the_origin_of_w` |

## Flats

B bands are disjoint. "Beyond" means `PriceMath.Greater` than the origin. A touch of the origin stays on the regular side.

| ID | Rule | Class | Profile | PR | Status | Test |
| --- | --- | --- | --- | --- | --- | --- |
| FLT-1 | A flat subdivides 3-3-5. | Hard | Orthodox | PR-06 | Implemented | `Flat_subdivides_335` |
| FLT-2 | A flat requires wave B to retrace at least 90% of wave A. Below 90% the pattern is not a flat. From 90% up to a touch of A's origin, a zigzag candidate and a regular-flat candidate may both exist, and the score ranks them. | Hard | Orthodox | PR-03 | Implemented | `Flat_b_retraces_at_least_90_percent` |
| FLT-3 | Regular flat: B retraces at least 90% of A and does not trade beyond the start of A. C's relation to A is GDE-18, not a class requirement. | Hard | Orthodox | PR-03 | Implemented | `Regular_flat_shape` |
| FLT-4 | Expanded flat: B trades beyond the start of A, and C trades beyond the end of A. | Hard | Orthodox | PR-03 | Implemented | `Expanded_flat_shape` |
| FLT-5 | Running flat: B trades beyond the start of A, and C fails to reach the end of A. A C that touches the end of A is expanded, not running. | Hard | Orthodox | PR-03 | Implemented | `Running_flat_shape` |
| FLT-6 | Wave C of a flat subdivides as an impulse or an ending diagonal. | Hard | Orthodox | PR-06 | Implemented | `Flat_c_is_motive` |

## Triangles

The boundary class is one of contracting, barrier, or expanding. Running is an additional flag, not a fourth boundary class.

| ID | Rule | Class | Profile | PR | Status | Test |
| --- | --- | --- | --- | --- | --- | --- |
| TRI-1 | A triangle has five corrective legs, 3-3-3-3-3. Wave E may itself be a triangle. The other four legs are not triangles. | Hard | Orthodox | PR-06 | Implemented | `Triangle_legs_are_threes` |
| TRI-2 | A triangle occurs only as wave 4, wave B, the last actionary component of a combination (Y or Z), or the final X of a double or triple zigzag or combination. It never occurs as wave 2. PR-04 tests this with a parent slot. IMP-11 tests the live search. | Position | Orthodox | PR-04 | Implemented | `Triangle_position_matches_the_table` |
| TRI-3 | Contracting triangle: boundaries through A–C and B–D converge. E is not a point on the boundary. C does not pass the end of A, D does not pass the end of B, and E does not pass the end of C. | Hard | Orthodox | PR-04 | Implemented | `Contracting_triangle_converges` |
| TRI-4 | Barrier triangle: one boundary changes by at most 25% of the triangle's height, and the other side converges. Height is the highest pivot minus the lowest pivot among A through E. Barrier wins over contracting when exactly one side is horizontal. When both sides are inside the band, the class is contracting. | Hard | Orthodox | PR-04 | Implemented | `Barrier_triangle_has_one_horizontal_side` |
| TRI-5 | Expanding triangle: the two boundaries diverge. C passes the end of A, D passes the end of B, and E passes the end of C. | Hard | Orthodox | PR-04 | Implemented | `Expanding_triangle_diverges` |
| TRI-6 | Running is a flag: wave B exceeds the start of wave A, and the boundary class still holds. | Hard | Orthodox | PR-04 | Implemented | `Running_triangle_b_exceeds_the_origin` |
| TRI-7 | Wave E may undershoot or overthrow the A–C boundary. That does not relax the leg-length rule against C's end. | Guideline | Orthodox | PR-07 | Implemented | `Triangle_e_overshoot_is_a_guideline` |
| TRI-8 | The thrust after a triangle is a zone centered on the width of the widest part of the triangle. The half-width is the greater of two ticks and 0.1 ATR. | Guideline | Orthodox | PR-07 | Implemented | `Triangle_thrust_target` |

## Combinations

Sideways means the price distance from the start of W to the end of the last actionary wave is at most the price length of W. A wider structure whose actionary waves are zigzags and whose later actionary wave ends beyond the previous one is a double or triple zigzag, not a combination.

| ID | Rule | Class | Profile | PR | Status | Test |
| --- | --- | --- | --- | --- | --- | --- |
| COM-1 | A double three is a sideways W-X-Y. | Hard | Orthodox | PR-04 | Implemented | `Double_three_is_sideways_wxy` |
| COM-2 | A triple three is a sideways W-X-Y-X-Z. | Hard | Orthodox | PR-04 | Implemented | `Triple_three_is_wxyxz` |
| COM-3 | W, Y, Z, and X are corrective patterns. | Hard | Orthodox | PR-06 | Implemented | `Combination_components_are_corrective` |
| COM-4 | A combination contains at most one triangle, and it is the last actionary component or the final X. | Position | Orthodox | PR-04 | Implemented | `Combination_has_at_most_one_triangle` |
| COM-5 | Two zigzags joined by X whose Y ends beyond W are the double zigzag from ZIG-6, not a double three. | Hard | Orthodox | PR-04 | Implemented | `Directional_two_zigzags_are_not_a_double_three` |
| COM-6 | X is shorter in price than both neighboring actionary waves. A longer X lowers the guideline score and stays valid. | Guideline | Orthodox | PR-07 | Implemented | `Combination_x_is_not_the_extended_leg` |
| COM-7 | A double three scores higher when exactly one of W and Y is a zigzag. | Guideline | Orthodox | PR-07 | Implemented | `Double_three_prefers_one_zigzag` |

## Degrees

The measured degree is the degree of the top-level pattern. The requested anchor is a preference. Depth counts the top pattern. Depth 1 is a monowave. Depth 3 is the top pattern plus two nested degrees. At the bottom degree a leg is a monowave. Above the bottom degree the structure rules apply. Children step one degree down from the measured degree. The swing cap counts zigzag pivots, not nested leaves.

Degree uses the largest trending-leg percent travel, `abs(end - start) / abs(start) * 100`, on linear price. Impulse and diagonal legs are waves 1, 3, and 5. Zigzag and flat legs are waves A and C. Triangle legs are waves A, C, and E. A combination uses each actionary child from its origin to its end. A larger percent maps to the same degree or a larger degree.

| Largest trending-leg percent | Degree |
| --- | --- |
| under 4 | Submicro |
| under 10 | Micro |
| under 25 | Subminuette |
| under 150 | Minuette |
| under 400 | Minute |
| under 1000 | Minor |
| under 2500 | Intermediate |
| under 6000 | Primary |
| under 15000 | Cycle |
| under 40000 | Supercycle |
| otherwise | Grand Supercycle |

| ID | Rule | Class | Profile | PR | Status | Test |
| --- | --- | --- | --- | --- | --- | --- |
| DEG-1 | Degree is relative. The user anchors one degree. The engine measures the top pattern’s degree from the percent travel of its trending legs, using the bands in this section. The measured degree is the degree shown. Children walk down the orthodox list from that measured degree. The anchor remains the requested preference. | Hard | Orthodox | E-09 | Implemented | `Degree_is_relative_to_the_anchor` |
| DEG-2 | The names, from the smallest, are Submicro, Micro, Subminuette, Minuette, Minute, Minor, Intermediate, Primary, Cycle, Supercycle, Grand Supercycle. | Hard | Orthodox | PR-06 | Implemented | `Degree_names_match_the_orthodox_list` |
| DEG-3 | The chart paints only the degrees the user enables. Hiding a degree does not remove it from the result. | Product | Orthodox | PR-09 | Implemented | `Hidden_degree_is_not_painted` |
| DEG-4 | A subwave's time range lies inside its parent leg. The price range of waves 1, 3, 5, A, C, E, W, Y, and Z lies inside the parent leg. Waves B and X may trade beyond the parent's origin when the parent is an expanded flat, a running flat, a running triangle, or a zigzag or combination whose own rules allow that leg beyond the origin. | Hard | Orthodox | PR-06 | Implemented | `Subwave_is_contained_by_its_parent` |
| DEG-5 | Default search depth is 3. The maximum is 5. A request above 5 is clamped to 5. | Product | Orthodox | E-11 | Implemented | `Search_depth_is_capped_at_five` |
| DEG-6 | When the measured degree differs from the requested anchor, the chart shows the measured degree and its glyphs. The notice says the measured degree and the requested anchor. The engine does not silently paint the anchor’s glyphs on a different measured degree. DAY-12 still applies only when the nested search returns no count. | Product | Orthodox | E-09 | Implemented | `Anchor_miss_keeps_the_built_degree` |

## Swings

| ID | Rule | Class | Profile | PR | Status | Test |
| --- | --- | --- | --- | --- | --- | --- |
| SWG-1 | The analyzer builds scale 0, the minor zigzag, with the request ATR length and ATR multiple. Each further scale multiplies the ATR multiple by `ScaleMultiple` 2.5 while that scale still has at least `MinSwingsForScale` 6 swings. Depth 1 uses scale 0 only. Depth above 1 uses scale 0 for the bottom degree and scale 1 for the top degree. A further coarser scale is searched when it still holds a swing older than the scale-0 cap, and that older swing may be an endpoint. A confirmed swing on any scale keeps its bar time and price when later bars are appended. Proposal search keeps at most 64 swings of each scale. The held count’s stored pivots stay available to the updater even when they are older than the last 64 swings of that scale. When scale 0 is truncated, the notice stays `Swing cap was hit.` When a coarser scale is truncated, the notice names that scale. A pin resolves on scale 0. | Product | Orthodox | H-08 | Implemented | `Second_scale_does_not_change_depth_one`, `Held_origin_survives_the_swing_cap` |

Chart glyphs. A pattern whose degree is still Unassigned keeps the Intermediate glyphs. PR-06 assigns the anchor degree and uses that row.

| Degree | Motive glyphs | Corrective glyphs |
| --- | --- | --- |
| Grand Supercycle, Supercycle, Cycle | ((I)) ((II)) ((III)) ((IV)) ((V)) | ((a)) ((b)) ((c)) ((d)) ((e)) |
| Primary | (I) (II) (III) (IV) (V) | (a) (b) (c) (d) (e) |
| Intermediate | (1) (2) (3) (4) (5) | (A) (B) (C) (D) (E) |
| Minor | 1 2 3 4 5 | A B C D E |
| Minute | ((i)) ((ii)) ((iii)) ((iv)) ((v)) | ((a)) ((b)) ((c)) ((d)) ((e)) |
| Minuette | (i) (ii) (iii) (iv) (v) | (a) (b) (c) (d) (e) |
| Subminuette | i ii iii iv v | a b c d e |
| Micro, Submicro | Subminuette glyphs plus the degree name, for example `i Micro` | `a Micro` |

Degree colors, used for the wave line of that degree:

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

Wave-line alpha is 255. Context wave-line alpha is 110. The label uses Label text at full opacity. Channel lines use the degree color, dashed, alpha 180, width 1. Fib lines stay goldenrod, alpha 170, width 1. Invalidation stays orange red, alpha 160, dotted, width 1. Targets stay sea green.

The highest painted degree uses line width 2.5. Each lower painted degree is 0.5 narrower, with a floor of 1.0. An emphasized evidence line stays width 3. The highest painted degree uses the Font size setting. Each lower painted degree is 2 pixels smaller, with a floor of 10, or with a floor equal to Font size when Font size is below 10.

`MaxPaintedStack` is 3. Stack 0 stays the label nearest the pivot. `MinimumWavePixels` is 28. `LabelHitPixels` is 8. `LineHitPixels` is 6.

## Guidelines

These score a count. In the Orthodox profile none of them invalidate it.

The selection score is normalized. Earned points are the sum of weight times proximity for each evidence item the pattern evaluates. The denominator is the sum of those weights. The normalized score is `100 * earned / denominator`, then the penalties in the weights table are subtracted, then the result is clamped to 0..100. An item is evaluated when the pattern has the pivots that measurement needs. Volume is evaluated only when a bar in the series has volume greater than zero; otherwise GDE-14 is left out of the denominator. A thrust target (TRI-8) is not evidence and is not in the denominator.

Until PR-03, impulses rank on the raw PR-01 score. From PR-03 on, every family uses the normalized score. Every complete impulse evaluates the same PR-01 items, so the rank order among those impulses stays the same when normalization starts.

Proximity for price fibs is the PR-01 function: full credit at an absolute ratio gap of 0.03 or less, none at 0.12 or more, linear between. Channel proximity is full at 0.02 of the channel scale and none at 0.15. These bands stay absolute. A large ideal such as 4.236 is a tighter relative fit than a small ideal such as 0.382, and the catalog accepts that.

`Log scale` defaults Off. When it is on, wave length is `abs(log(end) - log(start))` for a positive start and end. A non-positive price keeps the linear length. GDE-5, GDE-6, GDE-7, GDE-8, GDE-17, GDE-18, GDE-21, and GDE-22 use that length, and their stored fib prices use the matching log projection. Hard rules that are about order and overlap stay price-order rules. IMP-4 still uses wick price territory. IMP-3 stays a percent rule. Linear fixtures keep their linear guideline scores. Changing Log scale calls `Analyze`. The status names Log when the flag is on. `Log_scale_equates_equal_percent_moves` covers the length lock.

| ID | Rule | Class | Profile | PR | Status | Test |
| --- | --- | --- | --- | --- | --- | --- |
| GDE-1 | If wave 2 is a zigzag, wave 4 scores higher as a flat, triangle, or combination, and the reverse. | Guideline | Orthodox | PR-07 | Implemented | `Alternation_of_corrective_mode_scores` |
| GDE-2 | Wave 2 and wave 4 alternate in depth. PR-01 already adds its weight from the absolute gap between the two retracements. | Guideline | Orthodox | PR-07 | Implemented | `Alternation_of_depth_scores` |
| GDE-3 | When wave 3 is extended, waves 1 and 5 are scored toward equality in price. | Guideline | Orthodox | PR-07 | Implemented | `Equality_of_wave1_and_wave5_when_wave3_extends` |
| GDE-4 | When wave 1 is extended, waves 3 and 5 are scored toward equality in price. | Guideline | Orthodox | PR-07 | Implemented | `Equality_of_wave3_and_wave5_when_wave1_extends` |
| GDE-5 | Wave 2 depth is scored against 38.2%, 50%, 61.8%, and 78.6% of wave 1. PR-01 scores 50%, 61.8%, and 78.6%. PR-07 adds 38.2% to the same weight. When Log scale is on, the depth uses log length. | Guideline | Orthodox | PR-07 | Implemented | `Wave2_fib_is_evidence` |
| GDE-6 | Wave 4 depth is scored against 23.6% and 38.2% of wave 3. A retrace past 50% lowers the score and does not invalidate. When Log scale is on, the depth and the 50% penalty use log length. | Guideline | Orthodox | PR-07 | Implemented | `Wave4_past_50_percent_is_penalized_not_invalid` |
| GDE-7 | Wave 3 is scored against 1.618, 2.618, and 4.236 times wave 1. When Log scale is on, the multiple uses log length. | Guideline | Orthodox | PR-07 | Implemented | `Wave3_extension_is_evidence` |
| GDE-8 | Wave 5 is scored against equality with wave 1, 0.618 of wave 1, 1.618 of wave 1, and 0.618 of the net travel from the origin through the end of wave 3. The nearest ideal takes the single weight. PR-01 scores only the three multiples of wave 1. PR-07 adds the net-travel ideal. When Log scale is on, those lengths are log lengths. | Guideline | Orthodox | PR-07 | Implemented | `Wave5_relations_are_evidence` |
| GDE-9 | The wave-3 base channel is the trendline from the origin through wave 2, with a parallel through wave 1. It frames wave 3. Wave 4 is scored against a separate line from wave 1 through wave 3, with a parallel through wave 2. PR-01 scores wave 4 against the 0–2 line. PR-07 replaces that measurement. | Guideline | Orthodox | PR-07 | Implemented | `Base_channel_is_evidence` |
| GDE-10 | Elliott channel: trendline from wave 2 through wave 4, parallel through wave 3. Wave 5 is scored against the parallel. When wave 3's slope is at least twice the slope of wave 1, a second parallel through wave 1 is also scored, and the better of the two takes the single channel weight. | Guideline | Orthodox | PR-07 | Implemented | `Elliott_channel_is_evidence` |
| GDE-11 | Zigzag or flat channel: trendline from the origin through B, parallel through A. C is scored against the parallel. | Guideline | Orthodox | PR-03 | Implemented | `Zigzag_channel_is_evidence` |
| GDE-12 | A fib cluster is two or more ratios that use different pivot pairs and whose prices differ by at most the greater of two ticks and 0.1 ATR. It adds score and draws one zone. The request carries the tick size. | Guideline | Orthodox | PR-07 | Implemented | `Fib_cluster_is_one_zone` |
| GDE-13 | Duration of waves 1 and 3, waves 1 and 5, and waves A and C, measured in closed bars of the series the analyzer received, is scored against 0.618, 1, and 1.618. The weight stays below the price-fib weights. | Guideline | Orthodox | PR-07 | Implemented | `Time_ratio_weight_is_below_price` |
| GDE-14 | When volume exists, an impulse scores higher when the summed volume of wave 3 is the greatest of waves 1, 3, and 5. A leg's volume is the sum from the bar after its start pivot through its end pivot. | Guideline | Orthodox | PR-07 | Implemented | `Wave3_volume_peak_scores` |
| GDE-15 | The close-to-close slope of wave 5 is compared with the slope of wave 3. A new price extreme on a smaller slope scores. A wave with fewer than 3 bars omits this item from the denominator. | Guideline | Orthodox | PR-07 | Implemented | `Wave5_momentum_divergence_scores` |
| GDE-16 | A leg whose price length is more than 2.618 times the median actionary leg in that pattern, and which is not the longest actionary leg, takes the right-look penalty, up to the cap. | Guideline | Orthodox | PR-07 | Implemented | `Right_look_penalty_has_a_cap` |
| GDE-17 | Zigzag C is scored against 0.618, 1, and 1.618 of A. When Log scale is on, the multiple uses log length. | Guideline | Orthodox | PR-03 | Implemented | `Zigzag_c_fib_is_evidence` |
| GDE-18 | Flat C is scored against 1 and 1.618 of A. When Log scale is on, the multiple uses log length. | Guideline | Orthodox | PR-03 | Implemented | `Flat_c_fib_is_evidence` |
| GDE-19 | A fourth wave scores higher when it ends inside the price span of wave 4 of the previous impulse of one lesser degree, when that lesser fourth exists. | Guideline | Orthodox | PR-07 | Implemented | `Fourth_wave_inside_prior_fourth_scores` |
| GDE-20 | When wave 5 is extended under IMP-13, the following corrective scores higher if its price range reaches the price span of wave 2 of that impulse. | Guideline | Orthodox | PR-07 | Implemented | `Extended_fifth_retrace_reaches_wave2_span` |
| GDE-21 | Expanded-flat B is scored against 1.236 and 1.382 of A. When Log scale is on, the multiple uses log length. | Guideline | Orthodox | PR-07 | Implemented | `Expanded_flat_b_fib_is_evidence` |
| GDE-22 | In a double zigzag, Y is scored against 0.618 and 1 times W, in price. When Log scale is on, the multiple uses log length. | Guideline | Orthodox | PR-07 | Implemented | `Double_zigzag_y_relates_to_w` |
| GDE-23 | When A and B are both subdivided, a flat A with a zigzag B, or a zigzag A with a flat B, scores corrective alternation. | Guideline | Orthodox | PR-07 | Implemented | `Corrective_mode_alternation_scores` |

## Invalidation

DAY-3 draws one price. That price is the adverse hard level for the active phase. A touch invalidates. The bullish level is rounded down to the symbol tick, and the bearish level is rounded up, so the drawn price is the first traded price that fails the rule. A cap in the direction of the expected leg is stored as `LimitPrice`, named in the reasoning, and is not the drawn line.

| Phase | Drawn invalidation | LimitPrice, when it exists |
| --- | --- | --- |
| Impulse, wave 1 only | none | none |
| Impulse, wave 2 developing | origin of wave 1 | none |
| Impulse, wave 3 developing | end of wave 2 | none |
| Impulse, wave 4 or wave 5 developing | extreme of wave 1 | the price at which wave 5's length makes wave 3 the shortest |
| Impulse, complete | origin of wave 1 | none |
| Diagonal, wave 2 developing | origin of wave 1 | none |
| Diagonal, later phase or complete | origin of wave 1 | the price at which a contracting wave 5 becomes longer than wave 3 |
| Zigzag, any phase or complete | origin of A | none |
| Flat, B or C developing | none | none |
| Regular flat, complete | origin of A | none |
| Expanded or running flat, complete | extreme of B | none |
| Triangle, before E completes | the B–D boundary price at the latest bar | none |
| Triangle, complete | origin of A, or the extreme of B when TRI-6 is set | none |

## Count selection and day-trading behavior

These are product rules. They do not change the Elliott grammar.

A hypothesis is a completed pattern or a phase that has printed its pivots so far and passes the hard rules that apply to those pivots. Wave 3 shortest is applied only once wave 5 exists. Impulse overlap is applied only once wave 4 exists. Diagonal overlap is required only once wave 4 exists.

| ID | Rule | Class | Profile | PR | Status | Test |
| --- | --- | --- | --- | --- | --- | --- |
| DAY-1 | ATR and the zigzag run on the whole series given to the analyzer, from the first bar, and are not reseeded at the window. A swing confirmed on a closed bar keeps its bar time and price when later bars are appended. The window only drops hypotheses whose end is before the window. The forming bar may move the developing extreme and may not confirm a pivot. | Product | Orthodox | PR-08 | Implemented | `Closed_swing_does_not_move` |
| DAY-2 | A tick updates the last price used for the invalidation comparison and does not call `Analyze`. The catalog test is on `AnalysisCache`. | Product | Orthodox | PR-08 | Implemented | `New_tick_does_not_mark_the_count_dirty` |
| DAY-3 | The active hypothesis draws at most one invalidation price, rounded as the invalidation section says. The reasoning names the rule. | Product | Orthodox | PR-08 | Implemented | `Active_count_has_one_invalidation` |
| DAY-4 | Targets are zones. A fib cluster is one zone. A triangle thrust is the zone in TRI-8. If neither a fib cluster nor a triangle thrust lies ahead of the count end, the chart marks the nearest guideline price level that lies ahead and whose distance from the count end is at most 4 times the latest ATR. If none exists, the scene draws no target. The status says `no target zone` when the selected zone is shown and the scene has no selected target line. The status names the Show targets mode. The price zone is the selected count’s stored prices. E-07 adds the time window in DAY-27. The chart draws the zone across that window when a window exists. When no duration ratio can be projected, the chart still draws the price zone to the right of the latest bar, as it does on `main`. | Product | Orthodox | E-07 | Implemented | `Targets_are_zones` |
| DAY-5 | `InvalidationTouched` is evaluated on each tick against the cached price and does not rescan. `WaveCompleted` is set when a pivot changes from Developing to Confirmed. Each event fires once per key: symbol, period, hold id, event type, and pivot time or invalidation price. A later hold can alert again at the same invalidation price. The hold time distinguishes that later hold when the structural hold id is unchanged. | Product | Orthodox | H-05 | Implemented | `Alert_fires_once_per_event` |
| DAY-6 | Regular session limits which bars are passed in. ATR, swings, and time ratios see that filtered series only, so an overnight gap is not duration. The core does not know the exchange. | Product | Orthodox | PR-09 | Implemented | `Session_window_does_not_change_a_rule` |
| DAY-7 | Higher-timeframe bias reorders the primary and the alternate. It never deletes a valid opposite count. The higher-timeframe series excludes its forming bar. | Product | Orthodox | PR-12 | Implemented | `Bias_off_keeps_the_opposite_count` |
| DAY-8 | A pinned origin, and any forced pivot, is honored by the search. Pins are keyed by bar time in UTC. A pin on a bar that is not a swing moves to the nearest swing, and the notice says so. A pin resolves on scale 0. Proposal search keeps at most 64 swings of each scale. The held count’s stored pivots stay available to the updater even when they are older than the last 64 swings of that scale. A pin older than the scale-0 cap returns no count, and the notice says the pin is outside the cap, unless the request depth is above 1 and a coarser kept scale still contains that swing. | Product | Orthodox | H-08 | Implemented | `Pinned_origin_is_respected`, `Held_origin_survives_the_swing_cap` |
| DAY-9 | The Count setting lists Preferred, Alternate, then the other lattice members, named by degree, family, and normalized score. Preferred is the primary. Primary and Alternate remain the first two choices, so a saved workspace that stored those two values still loads. Switching reads the cached result and does not call `Analyze`. Looking up a lattice member by its stable id also reads the cached lattice and does not call `Analyze`. | Product | Orthodox | E-16 | Implemented | `Count_slot_selects_without_rescan` |
| DAY-10 | Fib, channel, Channel degree, reasoning, invalidation, target, degree-visibility, and context toggles change the scene only. Show targets modes Off, Selected, Clusters, and Both change the scene only. Show wave lines, Minimum wave pixels, Hover evidence, Label plate, Label text, and Show chart reading change the chart only. None of these settings call `Analyze`. | Product | Orthodox | R-02 | Implemented | `Evidence_toggle_does_not_rescan` |
| DAY-13 | After the primary is chosen, the scene may draw a chain of completed context patterns that cover the searched history, each ending at the next pattern’s origin, at the primary degree or one degree higher. Each link is the highest-scoring valid completed pattern whose end bar is the next pattern’s origin bar, whose measured degree is the primary measured degree or one degree higher, and that is structurally different from that next pattern. Context labels and context wave lines are drawn in the existing context style. Context fibs, channels, targets, and invalidation stay undrawn. The primary invalidation stays the drawn invalidation. Hiding context does not change the primary or the alternate. `Show context` stays On. Toggling it does not call `Analyze`. The chain is stored on `CountSet`. The chart does not search for context. | Product | Orthodox | E-10 | Implemented | `Context_draws_the_completed_impulse_before_the_correction` |
| DAY-14 | A channel is measured on bar index. The scene stores the bar index of each channel endpoint with the time and the price. The chart draws the line from the chart position of those bar indexes, so the line passes through the measured pivot even when the clock gap between bars is uneven. `Show channels` defaults to On. `Channel degree` defaults to Top. When channels are shown and Channel degree is Top, the scene draws a stored channel only when no child of the shown pattern owns that channel. Ownership means a child stores a channel with the same name and the same bar indexes. A channel of a descendant is not drawn. Pivot-bar membership is not the test: a combination's pivot list includes its children's pivots. The shown pattern's degree must be visible, as it is on `main`. When Channel degree is All visible, the scene draws every channel it draws on `main` before this rule: the shown pattern's stored channels, and a channel whose child degree is visible. Context channels are not drawn. Scoring still uses every measured channel. `SceneOptions` defaults Channel degree to All visible, so a caller that omits it keeps the `main` scene. The panel still lists the pattern's stored channels. Selecting a channel that Top does not draw does not add that line to the chart. | Product | Orthodox | D-05 | Implemented | `Top_channel_degree_draws_the_shown_count_only` |
| DAY-15 | Each chart label carries a stack index. The top visible degree at a pivot has stack 0. Each lower degree at that same pivot and price has the next stack index. Hidden degrees do not take a stack index. The chart places the label from the pivot bar index, centers it on that bar, and offsets it away from the pivot. Stack 0 is the label nearest the pivot. Each higher stack index sits beyond the previous label. A contrast plate of Label plate is drawn behind the text, and the label text uses Label text. The plate stays. Placement, stack order, and MaxPaintedStack stay. The developing mark is drawn on the pivot. At most `MaxPaintedStack` labels, stack 0 through stack 2, are painted at one pivot. A further label stays in the scene. The status says `labels capped` when paint omits one. | Product | Orthodox | R-02 | Implemented | `Label_stack_zero_is_nearest_the_pivot` |
| DAY-16 | The reasoning for the selected count contains four sentences, in this order: the preferred reading, the alternate reading or the statement that no diverse alternate exists, the invalidation price and rule, and the next expected wave. The preferred reading names degree, family, direction, and phase. The next expected wave is the wave after the current phase, or the statement that the pattern is complete and the next structure is a correction in the opposite direction for a motive count, or a motive wave in the direction of the larger trend for a completed corrective count. The panel shows these sentences and the existing rule rows. The panel does not recompute a score or a rule. | Product | Orthodox | Q-09 | Implemented | `Narrative_names_primary_alternate_invalidation_and_next_wave` |
| DAY-17 | Each degree has one color, used for its wave lines and its legend swatch. The label text uses Label text. The highest painted degree is the highest degree that has an impulse line or a label in the scene. That degree uses line width 2.5 and the Font size setting. Each lower painted degree is 0.5 narrower, with a floor of 1.0, and 2 pixels smaller, with a floor of 10, or with a floor equal to Font size when Font size is below 10. A context wave line uses that degree's color at alpha 110. A context label uses Label text at full opacity. Channel lines use the degree color, dashed, width 1. Fib, invalidation, and target colors stay the evidence colors. The color table and these widths live in `docs/rules.md`. | Product | Orthodox | R-02 | Implemented | `Degree_style_separates_painted_degrees` |
| DAY-18 | When fibs are shown, the chart draws each fib line's stored label at the right end of that line. The fib label size is 2 pixels smaller than the lowest painted wave label, with a floor of 8. Two label rectangles overlap when they intersect, including a shared edge. When labels overlap, the chart keeps one label from that group: an emphasized label first, then the label whose line is nearer the latest close, then the earlier line in the scene. The other labels in the group are omitted. The omitted lines stay drawn. The invalidation line shows the invalidation price at its right end, in the symbol price format. Target labels stay as they are. | Product | Orthodox | D-06 | Implemented | `Overlapping_fib_labels_keep_the_emphasized_ratio` |
| DAY-19 | `Show wave lines` defaults to On. When it is off, the chart paints labels and does not paint impulse lines. `Minimum wave pixels` defaults to 28. Pixel length is the distance between the segment's two chart points. When wave lines are shown, the chart omits a lower painted-degree impulse segment whose pixel length is below that minimum. A context segment follows the same minimum. The highest painted degree is not omitted by this minimum. A label is omitted only when every impulse segment that ends at that label's pivot and degree is omitted. A label that also belongs to a segment that stays painted stays painted. An omitted line and an omitted label stay in the scene. Changing either setting does not call `Analyze`. | Product | Orthodox | D-07 | Implemented | `Short_lower_degree_wave_is_omitted_from_paint` |
| DAY-20 | The chart status is drawn on Label plate, and the status text uses Label text. The status names the degree, the family, and whether fibs, channels, and targets are on. The status also names the consensus trend and whether the lattice agrees at the shown degree. Agreement means the DAY-28 row is not Split. The notice stays on the status. When paint omitted a label under DAY-15 or DAY-19, the status says so. A legend sits under the status, on Label plate, and shows the color of each degree currently painted and a sample of each evidence layer that is on. The legend text uses Label text. The legend swatch keeps the degree color or the evidence color. `Show chart reading` defaults to On. When it is on, the chart draws the selected reading, the invalidation, and the next wave under the legend. When it is off, the chart omits the status, the legend, and those sentences. When Show reasoning is on and Show chart reading is on, the chart also draws the alternate reading. It does not draw the describe line, the rule lines, the invalidation line, or the limit line on the chart. `ChartScene.Reasoning` keeps those lines and the four sentences. The panel keeps the full checklist. | Product | Orthodox | E-16 | Implemented | `Chart_reasoning_stays_in_the_scene` |
| DAY-21 | When `Show chart reading` is on, the chart draws three narrative sentences under the legend, on Label plate, and those sentences use Label text: the selected reading, the invalidation price and rule, and the next expected wave. `Show chart reading` defaults to On. When it is off, the chart omits the status, the legend, and those sentences. Those are the first, third, and fourth sentences `CountNarrative` already returns. The alternate reading stays in the panel. When Show reasoning is on, the chart also draws the alternate reading, so the chart then shows the same four sentences the panel starts with. The chart still does not draw the describe line, the rule lines, or the limit line. `ChartScene.Reasoning` keeps those lines and the four sentences. Show reasoning stays Off. Drawing these sentences does not call `Analyze`. | Product | Orthodox | R-04 | Implemented | `Chart_always_shows_reading_invalidation_and_next` |
| DAY-22 | After the Series row and the DAY-28 summary rows, the panel adds three learner rows, in this order: the current phase, the invalidation, and the next wave. The phase row names the family, the degree, and the phase. The invalidation row uses the same price format as the narrative and names the stored rule, or says that no invalidation is stored. The next-wave row is the fourth narrative sentence. These rows use kinds other than Narrative. The Narrative, Series, Summary, Hard, Guideline, Channel, Invalidation, Limit, and Target rows keep their current text. The panel does not recompute a score or a rule. | Product | Orthodox | L-03 | Implemented | `Panel_learner_rows_follow_the_narrative` |
| DAY-23 | When the panel is bound to a published count, the Series row names that symbol and period. When the symbol and period fields are blank and more than one chart is published, the panel lists each published symbol and period. Binding still does not call `Analyze`. A blank panel with exactly one published chart still reads that chart. | Product | Orthodox | L-04 | Implemented | `Blank_panel_lists_published_charts` |
| DAY-24 | `Hover evidence` defaults to On. When it is on, the chart hit-tests the pointer against the labels and lines it painted. A hit on a wave label, or on the impulse segment that ends at that label's pivot and degree, draws the stored fib lines that measure that wave, and draws one explanation plate of Label plate with Label text. The owning pattern is the shown count or a descendant with the hit degree and a pivot on the hit bar. When more than one pattern matches, the shown count wins, then the higher degree. The fib filter is the filter `SceneBuilder` uses when Show fibs is on. A hit on the shown count's developing end also draws the target zone DAY-4 would draw when Show targets is on, and the explanation includes the next-wave sentence and the invalidation sentence. A hit on a channel draws an explanation that names the stored channel. A hit on the context wave says it is the completed wave before the current count, and draws no context fib, channel, or target. A miss draws no hover fib, no hover target, and no explanation. Hover drawings are paint. They do not change the default scene, and they do not call `Analyze`. Show fibs and Show targets keep their defaults. A fib or target line already painted is not drawn a second time. | Product | Orthodox | R-04 | Implemented | `Hover_explanation_names_the_stored_ratio` |
| DAY-25 | `Label plate` defaults to `(28, 28, 30)` at alpha 230. `Label text` defaults to `(245, 245, 245)`. Each wave label is drawn on a plate of `Label plate`, and the glyph uses `Label text`. A context label uses the same two colors at full opacity. The fib label, the invalidation price, the target text, and a hover fib label are drawn on `Label plate` and use `Label text`. The fib line, the invalidation line, and the target zone keep their current colors. Changing either color does not call `Analyze`. The degree color stays on the wave line and the legend swatch. | Product | Orthodox | R-03 | Implemented | `Label_text_defaults_to_light_on_a_charcoal_plate` |
| DAY-26 | The panel `Font size` defaults to 12. The panel `Background` defaults to `(28, 28, 30)`. The panel `Text` defaults to `(245, 245, 245)`. Changing any of these three settings repaints the panel and does not call `Analyze`. The panel rows keep their current text. | Product | Orthodox | R-05 | Implemented | `Panel_settings_default_to_twelve_charcoal_and_light_text` |
| DAY-27 | A visit zone is a price low, a price high, a start time, and an end time. The price bounds are the DAY-4 zone. The time window uses closed bars of the series the analyzer received, so DAY-6 still applies. For an impulse or a diagonal, the projected duration of the active motive leg uses the stored GDE-13 ratios 0.618, 1, and 1.618 against the duration of wave 1, or against wave 3 when wave 1’s duration is not yet a completed leg the phase can measure. For a zigzag, flat, or combination, the projected duration of the active actionary leg uses the stored Time of A and C ratios, or the stored duration of the previous actionary leg of that combination, against the ratios 0.618, 1, and 1.618 only when those ratios are already stored on the count. For a triangle, the window runs from the latest confirmed pivot through the bar count of the longest completed triangle leg. The window start is the last confirmed pivot of the selected count. The window end is the start plus the longest projected duration, plus `VisitWindowPad` while the end pivot is developing. `VisitWindowPad` is not added to the start. When the count stores no duration that DAY-27 can project, the chart draws the DAY-4 price zone to the right of the latest bar. The label names the price bounds and the start and end bar times. The zone is a likely window. Hover on the developing end shows the same stored zone. `Show targets` stays Off. Toggling it does not call `Analyze`. | Product | Orthodox | E-07 | Implemented | `Visit_zone_uses_stored_duration_ratios` |
| HOLD-12 | When a count is held, Show targets Selected draws that held count’s stored visit zone. If the hold is Held, needs review, no target is drawn. Clusters use saved scenarios that are still valid and share the next-wave direction. One valid scenario draws no cluster. The cluster label says the bands come from saved scenarios. | Product | Orthodox | H-14 | Implemented | `Held_target_uses_the_held_count`, `One_scenario_draws_no_cluster`, `Screener_names_a_held_count` |
| HOLD-13 | A hold stores the ATR length, ATR multiple, and depth used when the count was held. Later bars update that hold with those stored swing settings. Changing the chart ATR length, ATR multiple, or depth changes the proposal. It does not rewrite the held count’s stored pivots, phase, or invalidation. A hold text saved without those settings still loads, keeps its stored pivots on the first update after load, and then stores the current chart swing settings. | Product | Orthodox | F-01 | Implemented | `Settings_change_keeps_a_completed_hold`, `Settings_change_keeps_an_open_hold`, `Hold_text_round_trips_swing_settings`, `Legacy_hold_text_keeps_pivots_on_load` |
| DAY-28 | The panel summary says Held or Proposal. When the count is held, target and exit come from the held count. The panel adds one summary row per assembled degree in the lattice. Each row names the prevalent current wave, the share of lattice counts of that degree that agree, the consensus trend, the near target, the exit, and reward divided by risk. Trend is Up, Down, or Split. Split means neither Up nor Down has a majority of the directional counts of that degree. Neutral counts do not create a majority. The near target is the median DAY-4 price of lattice counts that share the consensus trend. The exit is the preferred count’s invalidation at that degree. Reward divided by risk is the distance from last price to that target, divided by the distance from last price to that exit, when both distances are finite and the risk distance is greater than zero. The panel formats stored lattice values. It does not rescore and does not call `Analyze`. | Product | Orthodox | E-14 | Implemented | `Summary_trend_matches_the_lattice` |
| DAY-29 | When scenarios are saved, clusters use those saved scenarios. Otherwise consensus clusters use lattice counts whose next wave points the same way. Price targets that fall within the GDE-12 tolerance, the greater of two ticks and 0.1 ATR, merge into one price cluster. Time windows that overlap or whose starts differ by at most the greater of `TimeClusterBars` and 0.1 times the median window length merge into one time cluster. A visit cluster is the overlap of a price cluster and a time cluster that came from the same direction. The chart draws one band per visit cluster, quieter than the selected count’s zone. A second, wider band may hold farther stored extensions. Cluster membership uses stored targets and stored windows only. The selected count’s DAY-27 zone stays available. `Show targets` gains modes Off, Selected, Clusters, and Both. Default stays Off. A saved checkbox still loads: false maps to Off, and true maps to Selected. Changing the mode does not call `Analyze`. The status names the mode. | Product | Orthodox | E-15 | Implemented | `Clusters_merge_within_tolerance` |
| DAY-30 | The panel lists each wave of the selected count, its child family, phase, and normalized score. Selecting a wave filters the checklist to that wave and asks the chart to emphasize that leg. Hover can open the same wave. The panel does not rescore. Tree rows use kind WaveTree. Existing checklist rows keep their text when no wave is selected. | Product | Orthodox | E-17 | Implemented | `Selecting_a_wave_filters_the_checklist` |
| DAY-31 | The panel lists accepted and rejected families for the selected wave. The analyzer stores those families during Analyze for each searched span that produced the selected count. A rejected family names the failed required rule. A rejected family stays off the chart. COUNT-3 stays. Lattice members remain valid counts. A rejected family is not a lattice member. | Product | Orthodox | E-18 | Implemented | `Rejected_family_names_the_failed_rule` |
| DAY-32 | Analyst mode defaults Off. The user marks pivots that are bar extremes. The engine checks the catalog for the named family. The panel shows pass, fail, stored targets, and invalidation. A pivot that is not a bar extreme is rejected. A failed manual count is not drawn as the primary. The notice says the check failed and names the rule. A passing check may be drawn, and automatic analysis can start from that origin. Pins keep snap-to-swing behavior. Automatic ranking stays in charge until analyst mode is on. | Product | Orthodox | E-19 | Implemented | `Manual_count_check_accepts_clean_impulse` |
| DAY-33 | Span start and span end default to the current window. When a span is set, swings inside the span are the search input. ATR still warms up from the first bar. The window drops hypotheses that end before the span. The notice names the span start and end. A default span keeps the current fixture results. | Product | Orthodox | E-20 | Implemented | `Selected_span_ignores_a_later_unrelated_move` |
| DAY-34 | The screener lists published symbols and periods. Each row says Held or Proposal. When the count is held, target and exit come from the held count. Columns are the DAY-28 fields: degree, trend, current wave, agreement share, target, exit, and reward/risk. Sorting reads published values. The screener does not call `Analyze` for a chart that already published. A symbol with no published count shows empty. | Product | Orthodox | E-21 | Implemented | `Screener_reads_published_summary_only` |
| DAY-35 | When the panel is bound to a published count, it shows the commands Hold shown count, Release hold, Save shown count as scenario, and Hold saved scenario after the Series row. A click stores the command for that symbol and period. The indicator runs it on the same path as the menu. A click on a scenario row sets Scenario id and does not hold. The panel does not write Hold text and does not call `Analyze`. Hover does not run a command. | Product | Orthodox | P-01 | Implemented | `Panel_commands_follow_the_series_row` |
| DAY-36 | While Pointer is Pin origin, Force pivot, Deepen wave, Mark analyst pivot, or Move held pivot, and Show chart reading is on, the chart status names that mode and the next click. Pointer Off removes the sentence. Choose one action. suppresses it. A handled chart click redraws the chart. A deepen click that hits no wave says No wave at that bar. A move click that finds no held pivot says No held count. Those two sentences stay until the next chart click or until Pointer changes to another mode. A menu conflict clears them. The mode sentence does not call `Analyze`. Show chart reading Off hides it with the status. | Product | Orthodox | V-01 | Implemented | `Pointer_mode_names_the_waiting_click` |
| DAY-37 | After a pointer action is placed, the chart marks it on Label plate with Label text. A pin mark appears only when Pinned origin is set and the notice says Origin pinned at, at the resolved swing. An accepted forced pivot is marked from the run swings. A rejected forced pivot is not marked. Analyst marks stay visible when Analyst mode is Off. A deepened span is marked at its origin and end while Deepen selected wave is on. A selected held pivot is marked while the second move click is pending. The marks stay when Show chart reading is Off. They are not hover targets and they do not call `Analyze`. | Product | Orthodox | V-02 | Implemented | `Chart_marks_the_pointer_action` |
| DAY-11 | A synthetic 2,000-bar window at depth 3 finishes in under 250 ms in the unit test. PR-06 must already pass this test. PR-14 runs it again. E-11 also times a synthetic 5,000-bar window at depth 3 and at depth 4 against the same 250 ms budget. | Product | Orthodox | E-11 | Implemented | `Session_sized_window_meets_the_time_budget` |
| DAY-12 | When the requested depth is above 1 and that nested search returns no count, the chart may show the depth 1 count. The notice says nested waves were not found and that the shown count is depth 1. A nested count that the search did return stays ahead of this fallback. Among the counts that are shown, COUNT-6 is applied first when it applies, and COUNT-1 decides otherwise. | Product | Orthodox | count fallback | Implemented | `Depth_three_falls_back_to_a_labeled_depth_one_count` |
| COUNT-1 | COUNT-6 is applied first when both hypotheses end on the latest swing. Among valid hypotheses whose last pivot is the latest swing, the highest ranking score after COUNT-7 and COUNT-8 is primary. The last pivot may be Developing. Ties break toward the earlier origin, then toward this family order: impulse, diagonal, zigzag, double zigzag, triple zigzag, regular flat, expanded flat, running flat, triangle, double three, triple three. If none use the latest swing, the primary is the valid hypothesis with the latest end that the latest price has not invalidated, then the same tie breaks. | Product | Orthodox | PR-08 | Implemented | `Primary_is_the_best_current_hypothesis` |
| COUNT-2 | The alternate differs in pattern family or in at least two pivots, and is the best such hypothesis. A one-bar shift of the same family is not enough. | Product | Orthodox | PR-08 | Implemented | `Alternate_is_structurally_different` |
| COUNT-3 | A hypothesis that fails a hard rule is not drawn. A parent fails ranking when any descendant fails a required rule. A parent whose child has a required fail is absent from primary and alternate. | Product | Orthodox | E-06 | Implemented | `Failed_hard_rule_is_absent` |
| COUNT-4 | The same bars and the same settings always produce the same primary and alternate. | Product | Orthodox | PR-13 | Implemented | `Analysis_is_deterministic` |
| COUNT-5 | Orthodox is the default profile. | Product | Orthodox | PR-13 | Implemented | `Default_profile_is_orthodox` |
| COUNT-6 | Among valid hypotheses that end on the same latest swing, a motive hypothesis ranks ahead of a corrective hypothesis when the motive end bar equals the corrective end bar, the motive normalized score is at least `CoverageScoreFloor` (40), and one of these holds: the motive origin is earlier than the corrective origin and every pivot of the corrective is a pivot of the motive, or the motive has children and the corrective origin bar equals the motive origin bar and the corrective end bar equals the motive end bar. When that second clause covers a corrective, the same motive also ranks ahead of every other corrective that ends on that latest swing and starts at or after the motive origin. Motive means impulse, contracting diagonal, or expanding diagonal. Corrective means every other family. If the motive score is below the floor, COUNT-1 decides. COUNT-6 does not prefer a hypothesis that ends before the latest swing. Ties after COUNT-6 still use the COUNT-1 tie breaks. The alternate is still the best structurally different hypothesis under COUNT-2, chosen after the primary. Ranking comparisons that COUNT-1 makes after COUNT-6 use the ranking score after COUNT-7 and COUNT-8. | Product | Orthodox | E-04 | Implemented | `Coverage_prefers_the_motive_that_contains_the_corrective` |
| COUNT-7 | Ranking score equals `(1 - ChildScoreShare) * parent normalized score + ChildScoreShare * average child normalized score`, when the pattern has children. A pattern with no children ranks on its normalized score. `ChildScoreShare` is 0.30. Ranking score is used by `PatternRank.TakeBest`, by nested beam retention, and by `PatternRank.Choose`. The panel and the chart still show the normalized score. Hard-rule validity is unchanged. A child that failed a required rule makes the parent fail ranking under COUNT-3. | Product | Orthodox | E-03 | Implemented | `Nested_parent_ranking_includes_child_scores` |
| COUNT-8 | After COUNT-7, a rare family subtracts `FrequencyPenalty` from its ranking score. Rare families are TripleZigzag, ExpandingTriangle, ExpandingDiagonal, and TripleThree. The penalty applies to ranking only. The displayed normalized score is unchanged. COUNT-6 still runs first when it applies. A rare family can still be primary when it is the only valid current hypothesis, or when its ranking score after the penalty still leads. | Product | Orthodox | E-05 | Implemented | `Rare_family_penalty_changes_ranking_only` |
| HOLD-1 | While `CountSet.Held` is empty, the status, the panel series row, and the first narrative sentence say `Proposal`. The reading sentences stay. Switching Count does not call `Analyze`. | Product | Orthodox | H-03 | Implemented | `Proposal_status_names_the_automatic_count` |
| HOLD-2 | A count whose invalidation price is not finite cannot be held. The status says `This count has no invalidation.` Families and phases with no drawn invalidation stay in that set: impulse with wave 1 only, open flat, triangle before E, double zigzag, triple zigzag, double three, and triple three. | Product | Orthodox | H-04 | Implemented | `Count_without_invalidation_cannot_be_held` |
| HOLD-3 | In a hold, a bar close keeps the held origin, frozen degree, family, and confirmed pivot times while the invalidation has not been touched. The proposal search may still run. The lattice does not replace the held count. | Product | Orthodox | H-04 | Implemented | `Held_lattice_impulse_keeps_origin_bar_zero`, `Held_proposal_primary_keeps_origin_bar_two` |
| HOLD-4 | The held invalidation is the price in the phase table for the held count’s current phase. Inside one phase the stored level does not move to a looser price. When the phase changes, the level becomes the table price for the new phase, and the status names the old price, the new price, and the phase. Completion may move an impulse level from the wave-1 extreme to the wave-1 origin, because that is the complete-phase row. A touch of that held invalidation ends the hold. | Product | Orthodox | H-05 | Implemented | `Phase_change_updates_the_held_invalidation`, `Touched_invalidation_releases_the_hold` |
| HOLD-5 | Confirmed pivot times, kinds, and prices of the held count stay. The developing extreme may move. A newly confirmed swing may extend the held count only when the hard rules of its family still pass. If the extension fails a hard rule, or price trades through `LimitPrice` where the phase table stores one, the state becomes Held, needs review. The status names the failed rule. Targets of that count are not drawn. The last valid pivots stay stored. | Product | Orthodox | H-06 | Implemented | `Held_count_keeps_confirmed_pivots_when_a_bar_closes`, `Failed_extension_marks_the_hold_for_review` |
| HOLD-6 | When the held count’s final pivot confirms and the family is complete, the state becomes Held, complete. The confirmed pivots stay. The final pivot may still move to a later extreme only while that extreme remains the end of the same completed wave and the hard rules still pass. The status names the completed family and the next structure from the existing next-wave sentence. Hold next count is available only from Held, complete, and it holds the shown proposal only when that proposal starts at or after the completed count’s end and has a finite invalidation. | Product | Orthodox | H-07 | Implemented | `Completed_hold_stays_complete_after_later_bars`, `Next_count_is_not_held_automatically` |
| HOLD-7 | Subdivision of a completed wave of the held count stays. The child search runs on the open wave, from that wave’s stored origin through the latest swing. A child that fails a hard rule is not attached. The parent stays held if its own hard rules still pass. Deepen selected wave, when a count is held, deepens the selected wave of the held count and leaves the other waves unchanged. | Product | Orthodox | H-09 | Implemented | `Held_nested_count_keeps_a_completed_child`, `Open_wave_can_gain_a_confirmed_child` |
| HOLD-8 | Map each higher pivot to the extreme of the same kind inside that higher bar’s time span on the lower chart. The lower held count must start at or after the mapped higher origin, and its open wave must lie inside the mapped open wave of the frame. Degree labels are not the containment test. If the frame degree is not higher than the lower degree, the status says so. | Product | Orthodox | H-10 | Implemented | `Lower_count_outside_the_mapped_frame_stays_held_and_is_marked`, `Missing_higher_frame_is_named_only_while_held` |
| HOLD-9 | A chart stores up to ScenarioCap scenarios. Each scenario stores the H-02 record, its invalidation price, and whether it is held. At most one scenario is held. The held scenario stores the live hold record. An unheld scenario stays frozen at its saved pivots. Its invalidation is still checked on bar highs and lows. A touch marks that scenario invalidated and does not delete it. Saving does not hold the count. | Product | Orthodox | F-02 | Implemented | `Scenario_list_keeps_two_origins`, `Only_one_scenario_is_held`, `Unheld_scenario_stays_frozen_until_touched`, `Held_scenario_follows_the_live_hold`, `Unheld_scenario_stays_frozen_after_the_held_scenario_updates` |
| HOLD-10 | The panel lists the latest ChangeLogCap events. Each event stores the bar time UTC, the action, the scenario id, and the price or rule when the action has one. Actions are Hold, Release, Invalidated, Phase changed, Completed, Needs review, Corrected, and Frame marked outside. The log is stored with the chart settings. A display toggle does not add an event. | Product | Orthodox | H-12 | Implemented | `Invalidation_writes_one_change_log_event`, `Display_toggle_writes_no_change_log_event` |
| HOLD-11 | Pointer action Move held pivot uses two clicks. The first click selects the held pivot. The second click places it on a bar high or low. Pointer Off cancels. The status names the selected pivot while the second click is pending. The catalog runs for the held family. A pass replaces the pivot and stays held. A fail keeps the previous pivots and names the failed rule. A corrected pivot overrides the zigzag for that hold. The change log records Corrected. | Product | Orthodox | H-13 | Implemented | `Moved_held_pivot_that_breaks_wave2_is_rejected`, `Moved_held_pivot_that_passes_stays_held` |
| COUNT-9 | After ranking, the result stores a lattice. The lattice contains the primary, the alternate when it exists, other valid hypotheses that end on the latest swing, and the best completed count at each assembled degree, up to `LatticeCap` 12. Each member stores a stable id, family, degree, ranking score, normalized score, invalidation, next wave, and implied trend. The stable id is family, degree, origin bar, end bar, and pivot bars. Primary remains COUNT-1 after COUNT-6, COUNT-7, and COUNT-8. Alternate remains COUNT-2. Switching the shown count reads the cached lattice and does not call `Analyze`. The same bars and the same settings return the same lattice order. | Product | Orthodox | E-13 | Implemented | `Lattice_keeps_more_than_two_counts` |

## Strict profile

Each switch is off by default. Turning one on drops counts that fail that switch. The Orthodox profile ignores the switch.

| ID | Switch | Promotes | PR | Status | Test |
| --- | --- | --- | --- | --- | --- |
| S-1 | Drop an impulse whose wave 4 retraces more than 50% of wave 3. | GDE-6 | PR-13 | Implemented | `Strict_s1_drops_a_deep_wave4` |
| S-2 | Drop an impulse whose wave 2 retrace is outside 38.2% to 78.6% of wave 1. | GDE-5 | PR-13 | Implemented | `Strict_s2_drops_an_odd_wave2` |
| S-3 | Drop a zigzag whose wave C does not pass the end of wave A. | ZIG-5 | PR-13 | Implemented | `Strict_s3_drops_a_short_c` |
| S-4 | Drop a truncated fifth that IMP-12 allows. | IMP-12 | PR-13 | Implemented | `Strict_s4_drops_a_truncation` |
| S-5 | Drop an impulse whose wave 3 is under 1.618 times wave 1. | GDE-7 | PR-13 | Implemented | `Strict_s5_drops_a_short_wave3` |

## Weights

Guideline weights live in `Guidelines/Weights.cs` from PR-07. PR-03 uses the rows it implements, with the same numbers. PR-07 copies these numbers rather than retuning them.

| Evidence | Weight |
| --- | --- |
| Wave 2 price fib (GDE-5) | 30 |
| Wave 4 price fib (GDE-6) | 25 |
| Wave 3 extension (GDE-7) | 20 |
| Wave 5 price relation (GDE-8) | 15 |
| Alternation of depth (GDE-2) | 10 |
| Alternation of mode (GDE-1) | 10 |
| Each channel (GDE-9, GDE-10, GDE-11) | 15 |
| Equality (GDE-3, GDE-4) | 15 |
| Fib cluster (GDE-12) | 10 |
| Zigzag or flat C relation (GDE-17, GDE-18) | 15 |
| C beyond A (ZIG-5) | 10 |
| Time ratio (GDE-13) | 5 |
| Volume (GDE-14) | 5 |
| Momentum (GDE-15) | 5 |
| Exactly one extension (IMP-13) | 10 |
| Throw-over (DIA-10) | 10 |
| Triangle E boundary miss (TRI-7) | 5 |
| Expanded-flat B fib (GDE-21) | 10 |
| Y versus W (GDE-22) | 10 |
| Prior fourth span (GDE-19) | 10 |
| Extended-fifth retrace (GDE-20) | 5 |
| Corrective alternation (GDE-23) | 10 |
| One zigzag in a double three (COM-7) | 5 |
| Truncation penalty | 8 |
| Wave 4 deeper than 50% of wave 3 | up to 15 |
| Right-look penalty (GDE-16) | up to 15 |
| Expanding diagonal penalty (DIA-5) | 10 |

## Search limits

Each swing scale keeps at most 64 swings of that scale. `Search_keeps_the_last_64_swings` covers that per-scale cap. Scale 0 still keeps the last 64 of a 70-swing series, bars 6 through 69. Raising the cap from the PR-01 cap of 48 did not change the winner of any PR-01 fixture. Nested patterns assign groups of those pivots to children. When scale 0 drops an older pivot, the reasoning says the swing cap was hit. When a coarser scale is truncated, the notice names that scale. A pinned origin does not raise the cap. A swing older than the scale-0 cap can still be an endpoint of a coarser-scale count.

| Limit | Value |
| --- | --- |
| Swings in one search, from PR-06 | 64 |
| Swings in PR-01 | 48 |
| Default max swing step | 5 |
| Maximum max swing step | 11 |
| Default degree depth | 3 |
| Maximum degree depth | 5 |
| Beam width per span | 8 |
| Default window | 400 bars |
| Maximum window | 5,000 bars |
| CoverageScoreFloor | 40 |
| ScaleMultiple | 2.5 |
| MinSwingsForScale | 6 |
| LatticeCap | 12 |

Max swing step is clamped to the inclusive range 1..11 inside the analyzer from PR-02. The chart control accepts every integer in that range, including 5. The scanner still walks odd index steps, as PR-01 does.

`Deepen selected wave` defaults Off. When it is on, the analyzer rescoring-searches one selected parent one degree deeper and stores the deeper children on that count. The selected parent is identified by count slot, family, origin, and end. It does not deepen the whole chart on every bar close. The action is an analysis request change, so it may call `Analyze`. Display toggles still do not. Deepening one wave leaves an unrelated count unchanged. Rescoring removes the previous guideline-pass credits and applies that pass once, so the stored normalized score and Fib cluster stay a single reading. `Deepen_selected_wave_keeps_unrelated_pivots` covers that lock.

`Log scale` defaults Off. When it is on, the analyzer measures GDE-5 through GDE-8, GDE-17, GDE-18, GDE-21, and GDE-22 on log length. The action is an analysis request change, so it may call `Analyze`. Display toggles still do not.

`Analyst mode` defaults Off. When it is on, the analyzer checks the marked bar-extreme pivots against the named family. A failed check keeps the automatic primary and names the failed rule. A passing check may be drawn. Pins still snap to the nearest swing. The action is an analysis request change, so it may call `Analyze`. Display toggles still do not. `Manual_count_check_accepts_clean_impulse` and `Manual_count_check_rejects_wave4_overlap` cover that lock.

`Span start` and `Span end` default to the current window. When either is set, swings inside the span are the search input. ATR still warms up from the first bar and is not reseeded at the span start. Confirmed swings inside the span stay. The notice names the span start and end. The action is an analysis request change, so it may call `Analyze`. Display toggles still do not. `Selected_span_ignores_a_later_unrelated_move` covers that lock.

## Product constants

These names are reserved by `docs/elwave-plan.md`. E-01 records the names. The pull request that first uses a constant writes its value. Until then the value is unset and the status is Planned. A product constant is not a guideline weight.

| Constant | Value | Status | First used |
| --- | --- | --- | --- |
| ChildScoreShare | 0.30 | Implemented | E-03 |
| FrequencyPenalty | 4 | Implemented | E-05 |
| ScaleMultiple | 2.5 | Implemented | E-08 |
| MinSwingsForScale | 6 | Implemented | E-08 |
| LatticeCap | 12 | Implemented | E-13 |
| TimeClusterBars | 2 | Implemented | E-15 |
| VisitWindowPad | 1 | Implemented | E-07 |
| ScenarioCap | 6 | Implemented | H-11 |
| ChangeLogCap | 20 | Implemented | H-12 |

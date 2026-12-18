# Elliott Wave rule catalog

This is the contract for which rules the Quantower plugin implements. A pull request that adds or changes a rule updates the status and the test name in the same change. A guideline never invalidates a count while the Orthodox profile is selected.

Status values:

- **Partial** — the behavior is already in PR-01, covered by the existing engine tests under different method names. The test column is the name required before the row can become Implemented.
- **Planned** — specified, not implemented.
- **Implemented** — a test with the name in this table passes. No row is Implemented until that test exists. PR-02 adds the names for the impulse rows it preserves.

Profiles:

- **Orthodox** — default. Hard and position rules invalidate. Guidelines only score.
- **Strict** — opt-in, each switch independent, all off by default. Promoting a guideline is allowed only for the S-rules in the last table.

NEoWave is not a profile. It is a separate method, and this plugin does not implement it.

## Impulse

| ID | Rule | Class | Profile | PR | Status | Test |
| --- | --- | --- | --- | --- | --- | --- |
| IMP-1 | Wave 2 does not retrace 100% or more of wave 1. A wick through the origin invalidates. | Hard | Orthodox | PR-01 | Partial | `Wave2_through_the_origin_is_invalid` |
| IMP-2 | Wave 3 is never the shortest of waves 1, 3, and 5 in price. A tie counts as shortest. | Hard | Orthodox | PR-01 | Partial | `Wave3_tie_for_shortest_price_is_invalid` |
| IMP-3 | Wave 3 is never the shortest of waves 1, 3, and 5 in percent of each leg's starting price. | Hard | Orthodox | PR-01 | Partial | `Wave3_shortest_in_percent_is_invalid` |
| IMP-4 | In an impulse, wave 4 does not enter the price territory of wave 1. Measured on wicks from the bar after wave 3's end through wave 4's end. | Hard | Orthodox | PR-01 | Partial | `Wave4_wick_into_wave1_is_invalid` |
| IMP-5 | Wave 3's extreme exceeds wave 1's extreme. This distinguishes an impulse from a diagonal. | Hard | Orthodox | PR-01 | Partial | `Wave3_must_exceed_wave1` |
| IMP-6 | Wave 1 subdivides as an impulse or a leading diagonal. | Hard | Orthodox | PR-06 | Planned | `Wave1_subdivision_is_motive` |
| IMP-7 | Wave 3 subdivides as an impulse and never as a diagonal. | Hard | Orthodox | PR-06 | Planned | `Wave3_subdivision_is_impulse` |
| IMP-8 | Wave 5 subdivides as an impulse or an ending diagonal. | Hard | Orthodox | PR-06 | Planned | `Wave5_subdivision_is_motive` |
| IMP-9 | Wave 2 subdivides as a corrective pattern. | Hard | Orthodox | PR-06 | Planned | `Wave2_subdivision_is_corrective` |
| IMP-10 | Wave 4 subdivides as a corrective pattern. | Hard | Orthodox | PR-06 | Planned | `Wave4_subdivision_is_corrective` |
| IMP-11 | Wave 2 of an impulse is never a triangle. | Position | Orthodox | PR-06 | Planned | `Wave2_triangle_is_invalid` |
| IMP-12 | A fifth-wave truncation is valid when wave 5 fails to exceed wave 3 and the other impulse rules hold. The label says truncated. | Hard | Orthodox | PR-01 | Partial | `Truncated_fifth_remains_valid` |
| IMP-13 | One of waves 1, 3, and 5 is typically extended, most often wave 3. | Guideline | Orthodox | PR-07 | Planned | `Extension_raises_the_guideline_score` |
| IMP-14 | The six pivots alternate and move forward in time. | Hard | Orthodox | PR-01 | Partial | `Pivot_sequence_alternates` |

## Diagonals

| ID | Rule | Class | Profile | PR | Status | Test |
| --- | --- | --- | --- | --- | --- | --- |
| DIA-1 | An ending diagonal occurs only as wave 5 or wave C. | Position | Orthodox | PR-05 | Planned | `Ending_diagonal_only_in_wave5_or_c` |
| DIA-2 | A leading diagonal occurs only as wave 1 or wave A. | Position | Orthodox | PR-05 | Planned | `Leading_diagonal_only_in_wave1_or_a` |
| DIA-3 | Wave 4 overlaps the price territory of wave 1. Without overlap the pattern is an impulse, not a diagonal. | Hard | Orthodox | PR-05 | Planned | `Diagonal_requires_overlap` |
| DIA-4 | A contracting diagonal has converging boundaries through waves 1–3 and 2–4. | Hard | Orthodox | PR-05 | Planned | `Contracting_diagonal_boundaries_converge` |
| DIA-5 | An expanding diagonal has diverging boundaries. It stays valid and scores below a clean contracting diagonal. | Hard | Orthodox | PR-05 | Planned | `Expanding_diagonal_boundaries_diverge` |
| DIA-6 | Each leg of an ending diagonal subdivides as a zigzag. | Hard | Orthodox | PR-06 | Planned | `Ending_diagonal_legs_are_zigzags` |
| DIA-7 | A leading diagonal's legs are either 5-3-5-3-5 or 3-3-3-3-3. Both are valid. | Hard | Orthodox | PR-06 | Planned | `Leading_diagonal_accepts_both_internal_forms` |
| DIA-8 | Wave 2 of a diagonal does not pass the start of wave 1. | Hard | Orthodox | PR-05 | Planned | `Diagonal_wave2_holds_the_origin` |
| DIA-9 | Wave 3 of a diagonal is never the shortest of waves 1, 3, and 5. | Hard | Orthodox | PR-05 | Planned | `Diagonal_wave3_is_not_shortest` |
| DIA-10 | A throw-over of the 1–3 boundary raises the guideline score. It is not required. | Guideline | Orthodox | PR-07 | Planned | `Diagonal_throwover_is_a_guideline` |

## Zigzags

| ID | Rule | Class | Profile | PR | Status | Test |
| --- | --- | --- | --- | --- | --- | --- |
| ZIG-1 | Wave A subdivides as an impulse or a leading diagonal. | Hard | Orthodox | PR-06 | Planned | `Zigzag_a_is_motive` |
| ZIG-2 | Wave B subdivides as a corrective pattern. | Hard | Orthodox | PR-06 | Planned | `Zigzag_b_is_corrective` |
| ZIG-3 | Wave C subdivides as an impulse or an ending diagonal. | Hard | Orthodox | PR-06 | Planned | `Zigzag_c_is_motive` |
| ZIG-4 | Wave B does not pass the start of wave A. If it does, the pattern is not a zigzag. | Hard | Orthodox | PR-03 | Planned | `Zigzag_b_beyond_the_origin_is_invalid` |
| ZIG-5 | Wave C ends beyond wave A. | Guideline | Orthodox | PR-03 | Planned | `Zigzag_c_beyond_a_scores_higher` |
| ZIG-6 | A double zigzag is two zigzags joined by one corrective X, labeled W-X-Y. | Hard | Orthodox | PR-03 | Planned | `Double_zigzag_is_wxy` |
| ZIG-7 | A triple zigzag is three zigzags joined by two corrective X waves, labeled W-X-Y-X-Z. | Hard | Orthodox | PR-03 | Planned | `Triple_zigzag_is_wxyxz` |
| ZIG-8 | Wave X of a double or triple zigzag does not pass the origin of W. | Hard | Orthodox | PR-03 | Planned | `Zigzag_x_holds_the_origin_of_w` |

## Flats

| ID | Rule | Class | Profile | PR | Status | Test |
| --- | --- | --- | --- | --- | --- | --- |
| FLT-1 | A flat subdivides 3-3-5. | Hard | Orthodox | PR-06 | Planned | `Flat_subdivides_335` |
| FLT-2 | The flat family requires wave B to retrace at least 90% of wave A. From 80% to 90%, zigzag and flat both compete and the score decides. | Hard | Orthodox | PR-03 | Planned | `Flat_b_retraces_at_least_90_percent` |
| FLT-3 | Regular flat: B ends between 90% and 105% of A, and C ends at or beyond A. | Hard | Orthodox | PR-03 | Planned | `Regular_flat_shape` |
| FLT-4 | Expanded flat: B ends beyond the start of A, and C ends beyond the end of A. | Hard | Orthodox | PR-03 | Planned | `Expanded_flat_shape` |
| FLT-5 | Running flat: B ends beyond the start of A, and C fails to reach the end of A. | Hard | Orthodox | PR-03 | Planned | `Running_flat_shape` |
| FLT-6 | Wave C of a flat subdivides as a motive wave. | Hard | Orthodox | PR-06 | Planned | `Flat_c_is_motive` |

## Triangles

| ID | Rule | Class | Profile | PR | Status | Test |
| --- | --- | --- | --- | --- | --- | --- |
| TRI-1 | A triangle has five corrective legs, 3-3-3-3-3. | Hard | Orthodox | PR-06 | Planned | `Triangle_legs_are_threes` |
| TRI-2 | A triangle occurs only as wave 4, wave B, or the last component of a combination. It never occurs as wave 2. | Position | Orthodox | PR-04 | Planned | `Triangle_position_is_before_the_final_wave` |
| TRI-3 | Contracting triangle: boundaries through A-C-E and B-D converge. | Hard | Orthodox | PR-04 | Planned | `Contracting_triangle_converges` |
| TRI-4 | Barrier triangle: one boundary is horizontal within a quarter of the triangle's height. | Hard | Orthodox | PR-04 | Planned | `Barrier_triangle_has_one_horizontal_side` |
| TRI-5 | Expanding triangle: the two boundaries diverge. | Hard | Orthodox | PR-04 | Planned | `Expanding_triangle_diverges` |
| TRI-6 | Running triangle: wave B exceeds the start of wave A, and the boundaries still form a triangle. | Hard | Orthodox | PR-04 | Planned | `Running_triangle_b_exceeds_the_origin` |
| TRI-7 | Wave E may undershoot or overthrow its boundary. | Guideline | Orthodox | PR-07 | Planned | `Triangle_e_overshoot_is_a_guideline` |
| TRI-8 | The thrust after a triangle targets the width of the widest part of the triangle. | Guideline | Orthodox | PR-07 | Planned | `Triangle_thrust_target` |

## Combinations

| ID | Rule | Class | Profile | PR | Status | Test |
| --- | --- | --- | --- | --- | --- | --- |
| COM-1 | A double three is W-X-Y and is a sideways structure. | Hard | Orthodox | PR-04 | Planned | `Double_three_is_sideways_wxy` |
| COM-2 | A triple three is W-X-Y-X-Z. | Hard | Orthodox | PR-04 | Planned | `Triple_three_is_wxyxz` |
| COM-3 | W, Y, Z, and X are corrective patterns. | Hard | Orthodox | PR-06 | Planned | `Combination_components_are_corrective` |
| COM-4 | A triangle appears only as the last component of a combination. | Position | Orthodox | PR-04 | Planned | `Triangle_only_ends_a_combination` |
| COM-5 | Two zigzags joined by X in a directional move are a double zigzag, not a double three. | Hard | Orthodox | PR-04 | Planned | `Directional_two_zigzags_are_not_a_double_three` |
| COM-6 | Wave X does not itself become the extended motive wave of the larger trend. | Guideline | Orthodox | PR-07 | Planned | `Combination_x_is_not_the_extended_leg` |

## Degrees

| ID | Rule | Class | Profile | PR | Status | Test |
| --- | --- | --- | --- | --- | --- | --- |
| DEG-1 | Degree is relative. The user anchors one degree and the engine assigns parents and children from that anchor. | Hard | Orthodox | PR-06 | Planned | `Degree_is_relative_to_the_anchor` |
| DEG-2 | The orthodox names are used, from Submicro through Supercycle. | Hard | Orthodox | PR-06 | Planned | `Degree_names_match_the_orthodox_list` |
| DEG-3 | The chart paints only the degrees the user enables. | Hard | Orthodox | PR-09 | Planned | `Hidden_degree_is_not_painted` |
| DEG-4 | A subwave's price and time range lie inside its parent leg. | Hard | Orthodox | PR-06 | Planned | `Subwave_is_contained_by_its_parent` |
| DEG-5 | Default search depth is 3 degrees. The maximum is 4. | Hard | Orthodox | PR-06 | Planned | `Search_depth_is_capped_at_four` |

## Guidelines

These score a count. In the Orthodox profile none of them invalidate it.

| ID | Rule | Class | Profile | PR | Status | Test |
| --- | --- | --- | --- | --- | --- | --- |
| GDE-1 | If wave 2 is sharp, wave 4 tends to be sideways, and the reverse. | Guideline | Orthodox | PR-07 | Planned | `Alternation_of_corrective_mode_scores` |
| GDE-2 | Wave 2 and wave 4 tend to alternate in depth. | Guideline | Orthodox | PR-07 | Planned | `Alternation_of_depth_scores` |
| GDE-3 | When wave 3 is extended, waves 1 and 5 tend toward equality in price. | Guideline | Orthodox | PR-07 | Planned | `Equality_of_wave1_and_wave5_when_wave3_extends` |
| GDE-4 | When wave 1 is extended, waves 3 and 5 tend toward equality. | Guideline | Orthodox | PR-07 | Planned | `Equality_of_wave3_and_wave5_when_wave1_extends` |
| GDE-5 | Wave 2 depth is scored against 50%, 61.8%, and 78.6% of wave 1. | Guideline | Orthodox | PR-01 | Partial | `Wave2_fib_is_evidence` |
| GDE-6 | Wave 4 depth is scored against 23.6% and 38.2% of wave 3. A retrace past 50% lowers the score and does not invalidate. | Guideline | Orthodox | PR-01 | Partial | `Wave4_past_50_percent_is_penalized_not_invalid` |
| GDE-7 | Wave 3 is scored against 1.618, 2.618, and 4.236 times wave 1. | Guideline | Orthodox | PR-01 | Partial | `Wave3_extension_is_evidence` |
| GDE-8 | Wave 5 is scored against equality with wave 1, 0.618 of the net travel of waves 1 through 3, and 1.618 of wave 1. | Guideline | Orthodox | PR-07 | Planned | `Wave5_relations_are_evidence` |
| GDE-9 | Base channel: trendline from the origin through wave 2, parallel through wave 1. Wave 4 is scored against the trendline. | Guideline | Orthodox | PR-01 | Partial | `Base_channel_is_evidence` |
| GDE-10 | Elliott channel: trendline from wave 2 through wave 4, parallel through wave 3. Wave 5 is scored against the parallel. | Guideline | Orthodox | PR-01 | Partial | `Elliott_channel_is_evidence` |
| GDE-11 | Zigzag channel: trendline from the origin through B, parallel through A. C is scored against the parallel. | Guideline | Orthodox | PR-07 | Planned | `Zigzag_channel_is_evidence` |
| GDE-12 | A fib cluster is two or more independent ratios landing within one price tolerance. It adds score and draws one zone. | Guideline | Orthodox | PR-07 | Planned | `Fib_cluster_is_one_zone` |
| GDE-13 | Duration ratios of 0.618, 1, and 1.618 score with a lower weight than price ratios. | Guideline | Orthodox | PR-07 | Planned | `Time_ratio_weight_is_below_price` |
| GDE-14 | When volume exists, an impulse scores higher when wave 3 has the greatest volume of waves 1, 3, and 5. | Guideline | Orthodox | PR-07 | Planned | `Wave3_volume_peak_scores` |
| GDE-15 | A close-to-close momentum proxy may diverge into wave 5. It scores, and it is omitted when the series is too short. | Guideline | Orthodox | PR-07 | Planned | `Wave5_momentum_divergence_scores` |
| GDE-16 | A leg whose price is beyond a wide proportion of its siblings, and which is not the extended wave, lowers the score. | Guideline | Orthodox | PR-07 | Planned | `Right_look_penalty_has_a_cap` |
| GDE-17 | Zigzag C is scored against 0.618, 1, and 1.618 of A. | Guideline | Orthodox | PR-07 | Planned | `Zigzag_c_fib_is_evidence` |
| GDE-18 | Flat C is scored against 1 and 1.618 of A. | Guideline | Orthodox | PR-07 | Planned | `Flat_c_fib_is_evidence` |

## Count selection and day-trading behavior

These are product rules. They do not change the Elliott grammar.

| ID | Rule | Class | Profile | PR | Status | Test |
| --- | --- | --- | --- | --- | --- | --- |
| DAY-1 | A swing confirmed by the reversal threshold on a closed bar does not move. Only the developing extreme may. | Product | Orthodox | PR-08 | Planned | `Closed_swing_does_not_move` |
| DAY-2 | The count recalculates when a bar closes, not on each tick. The indicator already ignores a tick. The catalog test lands with the cache. | Product | Orthodox | PR-09 | Partial | `New_tick_does_not_mark_the_count_dirty` |
| DAY-3 | The active hypothesis exposes one invalidation price, rounded to the symbol tick. | Product | Orthodox | PR-08 | Planned | `Active_count_has_one_invalidation` |
| DAY-4 | Targets are zones built from fib clusters, not a single price. | Product | Orthodox | PR-08 | Planned | `Targets_are_zones` |
| DAY-5 | An invalidation alert and a wave-complete alert each fire once per event. | Product | Orthodox | PR-08 | Planned | `Alert_fires_once_per_event` |
| DAY-6 | A regular-session window limits which bars are counted. It does not change a rule. | Product | Orthodox | PR-09 | Planned | `Session_window_does_not_change_a_rule` |
| DAY-7 | Higher-timeframe bias prefers a direction. It does not delete a valid opposite count unless the user selects that bias. | Product | Orthodox | PR-12 | Planned | `Bias_off_keeps_the_opposite_count` |
| DAY-8 | A pinned origin, and any forced pivot, is honored by the search. | Product | Orthodox | PR-11 | Planned | `Pinned_origin_is_respected` |
| DAY-9 | Switching primary and alternate selects a stored result and does not rescan. The PR-01 indicator still rebuilds when the slot changes. | Product | Orthodox | PR-09 | Planned | `Count_slot_selects_without_rescan` |
| DAY-10 | Fib, channel, and reasoning toggles change the scene only. They do not rescan. | Product | Orthodox | PR-09 | Planned | `Evidence_toggle_does_not_rescan` |
| DAY-11 | A synthetic 2,000-bar window at depth 3 finishes in under 250 ms in the unit test. | Product | Orthodox | PR-14 | Planned | `Session_sized_window_meets_the_time_budget` |
| COUNT-1 | Among valid hypotheses that end on the latest swing, the highest score is primary. Ties break toward the earlier origin. | Product | Orthodox | PR-08 | Planned | `Primary_is_the_best_current_hypothesis` |
| COUNT-2 | The alternate differs in pattern family or in at least two pivots, and is the best such hypothesis. | Product | Orthodox | PR-08 | Planned | `Alternate_is_structurally_different` |
| COUNT-3 | A hypothesis that fails a hard rule is not drawn. | Product | Orthodox | PR-08 | Planned | `Failed_hard_rule_is_absent` |
| COUNT-4 | The same bars and the same settings always produce the same primary and alternate. | Product | Orthodox | PR-13 | Planned | `Analysis_is_deterministic` |
| COUNT-5 | Orthodox is the default profile. | Product | Orthodox | PR-13 | Planned | `Default_profile_is_orthodox` |

## Strict profile

Each switch is off by default. Turning one on drops counts that fail that switch. The Orthodox profile ignores the switch.

| ID | Switch | PR | Status | Test |
| --- | --- | --- | --- | --- |
| S-1 | Drop an impulse whose wave 4 retraces more than 50% of wave 3. | PR-13 | Planned | `Strict_s1_drops_a_deep_wave4` |
| S-2 | Drop an impulse whose wave 2 retrace is outside 38.2% to 78.6% of wave 1. | PR-13 | Planned | `Strict_s2_drops_an_odd_wave2` |
| S-3 | Drop a zigzag whose wave C does not pass the end of wave A. | PR-13 | Planned | `Strict_s3_drops_a_short_c` |
| S-4 | Drop a truncated fifth. | PR-13 | Planned | `Strict_s4_drops_a_truncation` |
| S-5 | Drop an impulse whose wave 3 is under 1.618 times wave 1. | PR-13 | Planned | `Strict_s5_drops_a_short_wave3` |

## Weights

Guideline weights live in one file, `Guidelines/Weights.cs`, from PR-07. PR-01's weights stay as they are until that file exists, and PR-07 copies these numbers rather than retuning them.

| Evidence | Weight |
| --- | --- |
| Wave 2 price fib | 30 |
| Wave 4 price fib | 25 |
| Wave 3 extension | 20 |
| Wave 5 price relation | 15 |
| Alternation | 10 |
| Each channel | 15 |
| Equality | 15 |
| Fib cluster | 10 |
| Zigzag or flat C relation | 15 |
| Time ratio | 5 |
| Volume | 5 |
| Truncation penalty | 8 |
| Wave 4 deeper than 50% of wave 3 | up to 15 |
| Right-look penalty | up to 15 |

## Search limits

| Limit | Value |
| --- | --- |
| Swings in one search | 64 |
| Default max swing step | 5 |
| Maximum max swing step | 11 |
| Default degree depth | 3 |
| Maximum degree depth | 4 |
| Beam width per span | 8 |
| Default window | 400 bars |
| Maximum window | 5,000 bars |

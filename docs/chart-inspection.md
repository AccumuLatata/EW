# Chart inspection

Inspection of the Elliott Wave engine and chart drawing on `main` at `3a7b068`. This note records what the code and the core tests do. It does not change counting or drawing.

The core suite passed: 153 tests. The Quantower indicator was read from source. This Linux environment has no Quantower install, so the chart checks below use the same core scene the indicator paints, plus the channel and label paths in `ElliottWaveIndicator`.

## What holds

- Settings variants, paint guards, hidden line series, top-right status, and the font-size setting are on `main`.
- A clean monowave impulse at depth 1 can be the primary count. Prices `100, 120, 110, 150, 142, 162` returned a Minute impulse, score 70.83, labels `((i))` through `((v))`, and 4 channels.
- Depth 1 still finds impulses on the nested fixture. The scanner returned 31 impulses.
- Fib and channel toggles only change the scene. They do not rescan.

## Impulse moves are labeled with letters

The chart labels the selected count. Impulse and diagonal labels are numbers. Zigzag, flat, triangle, and combination labels are letters. A lettered chart means the selected count is corrective.

Default depth is 3 and default anchor is Minute. Depth 3 keeps a pattern only when its legs subdivide. The six prices `100, 120, 110, 160, 145, 175` are a valid depth-1 impulse. At depth 3 the analyzer returned no count.

The nested fixture in `NestedDegreeTests` is an impulse that does subdivide:

`100, 130, 110, 170, 140, 190, 170, 180, 150, 180, 160, 250, 200, 300, 270, 285, 240, 280, 250, 360, 310, 400`

At depth 3, anchor Minute:

- The nested pool contained one impulse, Minuette, origin bar 0, end bar 21, score 47.02, five children, three channels.
- The primary count was a Minuette zigzag, score 74.45, pivots 150, 300, 240, 400, labels `(a) (b) (c)`.
- The alternate was a Minuette double zigzag, score 65.87, labels `(w) (x) (y)`.
- The impulse was neither primary nor alternate.

The same fixture at depth 1 also chose the zigzag, score 74.45. The best impulse score in that pool was 64.16.

A shorter textbook impulse, `100, 120, 110, 160, 145, 175`, at depth 1 chose a zigzag primary, score 66.67, labels `((a)) ((b)) ((c))`. The alternate was an impulse phase in wave 3, score 65.33. The completed impulse score from the scanner was 45.16.

`PatternRank.Choose` keeps the valid count that ends on the latest swing and has the highest normalized score. Family order, where impulse comes first, is only the last tie break. A corrective with a higher score becomes the primary count, and the chart draws its letters on a move that also has a valid impulse.

The nested search asks for the anchor degree. On the nested fixture, depth 3 returned Minuette, one degree below the Minute anchor. `NestedSearch.Complete` keeps the last level that assembled at least one pattern. When the Minute level assembles nothing, the chart shows the lower degree. The live charts that reported Minuette counts match that result.

`Monowave_impulse_at_depth_1_still_counts` checks that a depth-3 nested run returns some primary with children. It does not check that the primary is an impulse. The 153 passing tests do not catch this labeling result.

## Channels are not always drawn on the pivots

Channel prices are measured with `Swing.X`, which is the bar index. The chart line stores the pivot times and those prices. `ElliottWaveIndicator` draws a straight line between the two times.

On evenly spaced bars, the base channel of the impulse `100, 120, 110, 160, 145, 175` passes through wave 2 at price 110.

With a two-day gap after wave 2, the same channel still stores the index-based prices. The straight line between the endpoint times is at 100.02 when it reaches wave 2. The miss is 9.98. A session gap or a weekend gap produces the same kind of miss. Triangle boundaries use the same index-to-time drawing, so they can miss wave C or wave D across a gap.

The chart also draws every channel stored on the count, including a poor fit. On the short impulse series, the primary zigzag channel had deviation 0.4. Its parallel ended at 195, while the count ended at 175. `Show channels` does not hide a channel that misses.

An in-progress impulse phase stores no channels. `PhaseScore.Partial` writes fibs and a score, and leaves `Channels` empty. The depth-1 alternate on the short impulse series was a wave 3 impulse with 0 channels.

## Targets

`Show targets` draws a zone only when the count has a fib cluster ahead of its end, or a completed triangle with a thrust zone. A double zigzag built from the engine fixture had no fib cluster, and the scene had no target line. The nested-fixture primary zigzag also had no cluster and no target line.

When a zone exists, the scene stores it as a vertical segment at the count's end time. A triangle thrust zone is twice the greater of two ticks and 0.1 ATR. On a wide price scale that segment is only a few pixels tall, and it sits on the historical end of the count.

## Other limits that showed up on the chart

- The live search keeps the last 64 swings. The live charts printed `Swing cap was hit.`, so older swings were left out of the count.
- The alternate only has to be a different structure from the primary. A completed triangle can stay the alternate after later swings, and its labels stop at wave E.
- Counts update from closed bars. The last pivot can stay unconfirmed while price continues.

## Suggested fix order

1. Rank a valid impulse ahead of a corrective when both end on the same swing, or otherwise stop a higher corrective score from replacing an impulse that covers the same move. Add a test that the nested impulse fixture returns an impulse primary.
2. Draw channels in bar-index space, or convert the line so it still passes through the measured pivots when bar times are uneven.
3. Draw a target zone as a labeled band from the count end to the right edge, and say on the status line when the selected count has no zone.
4. Keep the Minute anchor result when depth 3 cannot assemble that degree, or state on the chart that the shown degree is lower than the anchor.

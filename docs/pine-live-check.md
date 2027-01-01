# TradingView live check

This checklist is the TV-25 chart script. Each step stays unmarked until the chart check is run. Record the symbol, the period, and what appeared.

Corpus inputs: ATR length 3, ATR multiple 0.05, Window bars 400, Max swing step 5, Anchor degree Minute, Depth 3.

1. Add the indicator to a one-minute chart. A count or the no-count status shows after the last bar calculates.
2. Switch to Alternate. Either a different count shows, or Count Alternate shows the primary. Pine does not print `no diverse alternate`.
3. Turn on fibs and channels. The invalidation price on the line matches the table.
4. Turn fibs off. The primary pivot bars do not change.
5. Replay CleanImpulse at the corpus inputs and confirm Impulse, Wave 3, origin 2, end 5, invalidation 145, next wave 4, score 65.33.
6. Replay NestedImpulse at depth 3 and the corpus inputs. Confirm Impulse, Complete, Minuette, origin 0, end 21, invalidation 190, score 48.67 within 0.1.
7. Pin the CleanImpulse origin at bar 2. The count stays origin 2, end 5.
8. Paste the printed hold text, reload, and confirm the hold returns. The Hold text input is absent while the hold pull requests stay on hold.
9. Set Profile Strict and Strict S-4 on fixture ImpulseTruncatedFifth. The primary stays Impulse, Micro, Wave 2, invalidation 140, the same reading Orthodox shows. The S-4 effect on the series `100,110,104,140,130,136,140` is proven only in C#: Orthodox keeps the truncated complete impulse, and Strict with S-4 drops that complete impulse.
10. Confirm the status names the Pine limits: no hover, no pixel cull, hold text must be pasted, and the Basic plan is unsupported.

Expected readings at the corpus inputs:

| Check | Expected |
| --- | --- |
| CleanImpulse | Impulse, Wave 3, origin 2, end 5, invalidation 145, next wave 4, score 65.33 |
| CleanImpulsePrefix | Impulse, origin 0, end 4, invalidation 120, next wave 5 |
| SuffixZigzag | Impulse, origin 2, end 5, invalidation 125 |
| NestedImpulse, depth 3 | Impulse, Complete, Minuette, origin 0, end 21, invalidation 190, score 48.67 within 0.1 |
| DeclineThenCorrection, depth 1 | BarrierTriangle, origin 3, end 8, invalidation 262.5 |
| DeclineThenCorrection, depth 3 | DoubleZigzag, score 27.58, no invalidation |
| CleanImpulse, Log scale On | Complete, score 59.18 within 0.02, invalidation 120 |
| CleanImpulse, pin bar 2 | origin 2, end 5 |
| ImpulseTruncatedFifth, Orthodox and Strict with S-4 | Impulse, Micro, Wave 2, invalidation 140 |
| SessionGap, Window mode Regular session | Zigzag, Complete, Minuette, score 23.21, invalidation 100 |
| Empty window | `No bars in the window.` |
| Window with no swings | `No valid count in this window.` |

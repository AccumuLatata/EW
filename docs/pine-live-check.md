# TradingView live check

This checklist is the TV-25 chart script. Each step stays unmarked until the chart check is run. Record the symbol, the period, and what appeared.

Corpus settings for the fixture steps: ATR length 3, ATR multiple 0.05, window 400, max swing step 5, anchor Minute, depth 3.

1. Add the indicator to a one-minute chart. A count or the no-count status shows after the last bar calculates.
2. Switch to Alternate. Either a different count shows, or the chart says there is no diverse alternate.
3. Turn on fibs and channels. The invalidation price on the line matches the table.
4. Turn fibs off. The primary pivot bars do not change.
5. Replay CleanImpulse at the corpus settings and confirm Impulse, origin 2, end 5, invalidation 145, next wave 4.
6. Replay NestedImpulse at depth 3 and the corpus settings. Confirm Impulse, Minuette, origin 0, end 21, invalidation 190.
7. Pin the CleanImpulse origin. The count uses that swing.
8. Paste the printed hold text, reload, and confirm the hold returns. The Hold text input is absent while the hold pull requests stay on hold.
9. Enable Strict S-4 on a truncated-fifth fixture. The truncation disappears, and it returns when S-4 is off.
10. Confirm the status names the Pine limits: no hover, no pixel cull, hold text must be pasted, and the Basic plan is unsupported.

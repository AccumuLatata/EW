namespace ElliottWave;

public sealed record AlertFlag(string EventType, string Key, string Message);

/// <summary>
/// Holds the last count. A bar close or a settings change runs Analyze.
/// A tick writes the last price and evaluates invalidation without Analyze.
/// </summary>
public sealed class AnalysisCache
{
    private readonly HashSet<string> fired = new(StringComparer.Ordinal);
    private readonly HashSet<DateTime> developing = [];
    private readonly List<Swing> confirmed = [];
    private IReadOnlyList<Swing> runSwings = [];
    private HeldCount? storedHold;
    private string chartSymbol = "";
    private string chartPeriod = "";
    private AnalysisRequest lastRequest = AnalysisRequest.Default;
    private double heldInvalidation = double.NaN;
    private string heldInvalidationRule = "";
    private PatternPhase? heldPhase;
    private bool heldOpen;
    private readonly HashSet<DateTime> heldDeveloping = [];
    private readonly List<Scenario> scenarios = [];
    private string selectedScenarioId = "";
    private string heldScenarioId = "";
    private readonly List<ChangeEvent> changeLog = [];
    private string loggedHoldState = "";
    private bool frameOutsideLogged;
    private string loggedPhaseNotice = "";
    private DateTime? reviewBarTime;
    private bool suppressInitialState;
    private DateTime lastBarTimeUtc = DateTime.UnixEpoch;
    private bool legacyHoldPending;

    public int AnalyzeCalls { get; private set; }

    public bool Dirty { get; private set; } = true;

    public double LastPrice { get; private set; } = double.NaN;

    public double DrawnInvalidation { get; private set; } = double.NaN;

    public CountSet Counts { get; private set; } = CountSet.Empty;

    public double LastAtr { get; private set; }

    public double LastTick { get; private set; } = 0.01;

    public IReadOnlyList<Bar> Bars { get; private set; } = [];

    public IReadOnlyList<Swing> ConfirmedPivots => confirmed;

    public IReadOnlyList<Swing> RunSwings => runSwings;

    public IReadOnlyList<AlertFlag> Pending { get; private set; } = [];

    public int HoldRevision { get; private set; }

    public string HoldNotice { get; private set; } = "";

    public string CorrectionNotice { get; private set; } = "";

    public DateTime? SelectedHeldPivot { get; private set; }

    public string HoldText => storedHold?.ToText() ?? "";

    public string ScenarioText => ScenarioBook.Format(scenarios);

    public IReadOnlyList<Scenario> Scenarios => scenarios;

    public IReadOnlyList<ChangeEvent> Events => changeLog.ToArray();

    public string ChangeLogText => ChangeLog.Format(changeLog);

    public string HoldId => storedHold?.Id ?? "";

    public bool HoldEnded { get; private set; }

    public void ReplaceNotice(string notice) => Counts = Counts with { Notice = notice };

    public void LoadScenarios(string? text)
    {
        scenarios.Clear();
        scenarios.AddRange(ScenarioBook.Parse(text));
        heldScenarioId = scenarios.FirstOrDefault(item => item.Held)?.Id ?? "";
        AttachScenarios();
    }

    public void SelectScenario(string? id)
    {
        selectedScenarioId = id ?? "";
        AttachScenarios();
    }

    public bool TrySaveScenario(string? choice, string symbol, string period, DateTime savedAtUtc)
    {
        Pattern? shown = Counts.ScenarioPattern ?? (Counts.Held is not null ? Counts.HeldPattern : Counts.Choose(choice));
        if (shown is null)
        {
            HoldNotice = HoldAction.NoInvalidation;
            return false;
        }

        HeldCount saved = HeldCount.FromPattern(shown, symbol, period, savedAtUtc, LastAtr, lastRequest);
        HeldCount? source = Counts.ScenarioPattern is not null
            ? FindScenario(selectedScenarioId)?.Count
            : Counts.Held is not null ? storedHold : null;
        if (source is not null)
        {
            DateTime visitTime = (source.VisitTimeUtc ?? source.HoldTimeUtc).ToUniversalTime();
            if (saved.Tree.Pivots.All(pivot => pivot.TimeUtc.ToUniversalTime() <= visitTime))
            {
                saved = saved with
                {
                    VisitTimeUtc = visitTime,
                    VisitAtr = source.VisitAtr ?? saved.VisitAtr,
                };
            }
        }

        string id = ScenarioBook.IdOf(saved);
        if (scenarios.Any(item => item.Id == id))
        {
            HoldNotice = "That scenario is already saved.";
            return false;
        }

        if (scenarios.Count >= ScenarioBook.ScenarioCap)
        {
            HoldNotice = "The scenario list is full.";
            return false;
        }

        scenarios.Add(new Scenario(id, saved, shown.InvalidationPrice, false, false));
        HoldNotice = "";
        SyncScenarioHold();
        AttachScenarios();
        return true;
    }

    public bool TryHoldScenario(string? id, DateTime holdTimeUtc)
    {
        Scenario? scenario = FindScenario(id);
        if (scenario is null || scenario.Invalidated || !double.IsFinite(scenario.InvalidationPrice))
        {
            HoldNotice = scenario is null
                ? "No saved scenario matches Scenario id."
                : scenario.Invalidated ? "That scenario is invalidated." : HoldAction.NoInvalidation;
            return false;
        }

        storedHold = StampSwing(scenario.Count with
        {
            HoldTimeUtc = holdTimeUtc,
            VisitTimeUtc = scenario.Count.VisitTimeUtc ?? scenario.Count.HoldTimeUtc,
        });
        heldScenarioId = scenario.Id;
        HoldNotice = "";
        HoldEnded = false;
        HoldRevision++;
        ClearHeldLevel();
        for (int i = 0; i < scenarios.Count; i++)
            scenarios[i] = scenarios[i] with { Held = scenarios[i].Id == scenario.Id };
        ApplyHold();
        CopyHeldScenario();
        AttachScenarios();
        if (Counts.Held is not null)
        {
            Write(holdTimeUtc, ChangeLog.Hold, HoldPrice());
            loggedHoldState = HoldLabel.Name(Counts) ?? "";
        }

        return Counts.Held is not null;
    }

    public bool TryDeleteScenario(string? id)
    {
        Scenario? found = FindScenario(id);
        int removed = found is null ? 0 : scenarios.RemoveAll(item => item.Id == found.Id);
        if (removed == 0)
            return false;
        if (selectedScenarioId == id)
            selectedScenarioId = "";
        AttachScenarios();
        return true;
    }

    private void MarkScenarios()
    {
        for (int i = 0; i < scenarios.Count; i++)
        {
            Scenario scenario = scenarios[i];
            if (scenario.Held || scenario.Invalidated)
                continue;
            Pattern? pattern = HeldPattern.Restore(scenario.Count, Bars, LastTick, LastAtr);
            if (pattern is null)
                continue;
            if (!double.IsFinite(scenario.InvalidationPrice))
                continue;
            pattern = pattern with { InvalidationPrice = scenario.InvalidationPrice };
            foreach (Bar bar in Bars)
            {
                if (bar.TimeUtc.ToUniversalTime() < scenario.Count.HoldTimeUtc.ToUniversalTime())
                    continue;
                if (!HeldInvalidation.BarTouched(pattern, bar))
                    continue;
                scenarios[i] = scenario with { Invalidated = true };
                break;
            }
        }
    }

    private Scenario? FindScenario(string? id)
    {
        if (string.IsNullOrWhiteSpace(id))
            return null;
        return scenarios.FirstOrDefault(item => item.Id == id || id.StartsWith(item.Id + " ", StringComparison.Ordinal));
    }

    private void RecordHoldState(DateTime? touchBar)
    {
        string state = HoldLabel.Name(Counts with { ScenarioPattern = null, ScenarioHeld = false }) ?? "";
        DateTime time = MarketTime();
        if (Counts.Held is not null && state != loggedHoldState)
        {
            DateTime eventTime = state == HoldLabel.Complete ? ConfirmationBar() : ReviewTime();
            if (!suppressInitialState && (touchBar is null || eventTime < touchBar))
            {
                if (state == HoldLabel.Complete)
                    Write(eventTime, ChangeLog.Completed, Counts.Held.Family.ToString());
                else if (state == HoldLabel.NeedsReview)
                    Write(eventTime, ChangeLog.NeedsReview, Counts.HoldReviewRule ?? "");
            }

            loggedHoldState = state;
            suppressInitialState = false;
        }

        if (Counts.Held is not null
            && HoldNotice.Contains("invalidation moved", StringComparison.Ordinal)
            && HoldNotice != loggedPhaseNotice)
        {
            DateTime eventTime = ConfirmationBar();
            if (touchBar is null || eventTime < touchBar)
            {
                loggedPhaseNotice = HoldNotice;
                Write(eventTime, ChangeLog.PhaseChanged, HoldNotice);
            }
        }
    }

    private DateTime? TouchBar()
    {
        if (storedHold is null || Counts.HeldPattern is not Pattern held)
            return null;
        DateTime holdTime = storedHold.HoldTimeUtc.ToUniversalTime();
        foreach (Bar bar in Bars)
        {
            if (bar.TimeUtc.ToUniversalTime() < holdTime)
                continue;
            if (HeldInvalidation.BarTouched(held, bar))
                return bar.TimeUtc;
        }

        return null;
    }

    private DateTime ConfirmationBar()
    {
        if (Counts.HeldPattern is not Pattern held)
            return MarketTime();
        foreach (Bar bar in Bars)
        {
            if (bar.TimeUtc > held.End.TimeUtc)
                return bar.TimeUtc;
        }

        return held.End.TimeUtc;
    }

    private static bool TryPrice(string detail, out double price)
    {
        price = double.NaN;
        int moved = detail.IndexOf(" to ", StringComparison.Ordinal);
        string text = moved >= 0 ? detail[(moved + 4)..].Split(' ')[0] : detail;
        return double.TryParse(text, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out price);
    }

    private DateTime MarketTime() => Bars.Count == 0 ? lastBarTimeUtc : Bars[^1].TimeUtc;

    private DateTime ReviewTime()
    {
        if (reviewBarTime is DateTime stamped)
            return stamped;
        if (Counts.HeldPattern is Pattern held && held.LimitPrice is double level)
        {
            DateTime holdTime = storedHold?.HoldTimeUtc.ToUniversalTime() ?? DateTime.MinValue;
            foreach (Bar bar in Bars)
            {
                if (bar.TimeUtc.ToUniversalTime() < holdTime)
                    continue;
                if (held.Direction == WaveDirection.Bullish && bar.High >= level - PriceMath.Epsilon(level))
                    return bar.TimeUtc;
                if (held.Direction == WaveDirection.Bearish && bar.Low <= level + PriceMath.Epsilon(level))
                    return bar.TimeUtc;
            }
        }

        return MarketTime();
    }

    private string HoldPrice() =>
        Counts.HeldPattern is Pattern held && double.IsFinite(held.InvalidationPrice)
            ? held.InvalidationPrice.ToString("0.########", System.Globalization.CultureInfo.InvariantCulture)
            : "";

    private void Write(DateTime barTimeUtc, string action, string detail)
    {
        ChangeEvent[] next = ChangeLog.Append(changeLog, new ChangeEvent(barTimeUtc, action, heldScenarioId, detail)).ToArray();
        changeLog.Clear();
        changeLog.AddRange(next);
    }

    private void ClearScenarioHold()
    {
        heldScenarioId = "";
        for (int i = 0; i < scenarios.Count; i++)
            scenarios[i] = scenarios[i] with { Held = false };
    }

    private void CopyHeldScenario()
    {
        if (storedHold is null || Counts.Held is null)
            return;

        if (heldScenarioId.Length == 0 || scenarios.All(item => item.Id != heldScenarioId))
            heldScenarioId = scenarios.FirstOrDefault(item => item.Held)?.Id ?? "";
        if (heldScenarioId.Length == 0)
            return;

        for (int i = 0; i < scenarios.Count; i++)
        {
            if (scenarios[i].Id != heldScenarioId)
                continue;
            double invalidation = Counts.HeldPattern is Pattern held && double.IsFinite(held.InvalidationPrice)
                ? held.InvalidationPrice
                : scenarios[i].InvalidationPrice;
            scenarios[i] = scenarios[i] with
            {
                Count = storedHold,
                InvalidationPrice = invalidation,
                Held = true,
            };
        }
    }

    private void SyncScenarioHold()
    {
        if (storedHold is null)
        {
            ClearScenarioHold();
            return;
        }

        if (heldScenarioId.Length == 0 || scenarios.All(item => item.Id != heldScenarioId))
            heldScenarioId = scenarios.FirstOrDefault(item => item.Count.Id == storedHold.Id)?.Id ?? "";
        for (int i = 0; i < scenarios.Count; i++)
            scenarios[i] = scenarios[i] with { Held = scenarios[i].Id == heldScenarioId && heldScenarioId.Length > 0 };
    }

    private void AttachScenarios()
    {
        Pattern? shown = null;
        bool scenarioHeld = false;
        string? selectedId = null;
        if (!string.IsNullOrEmpty(selectedScenarioId))
        {
            Scenario? scenario = FindScenario(selectedScenarioId);
            if (scenario is not null)
            {
                selectedId = scenario.Id;
                scenarioHeld = scenario.Held && Counts.Held is not null;
                shown = scenarioHeld ? Counts.HeldPattern : HeldPattern.Restore(scenario.Count, Bars, LastTick, LastAtr);
            }
        }

        Counts = Counts with
        {
            Scenarios = scenarios.ToArray(),
            ScenarioPattern = shown,
            ScenarioHeld = scenarioHeld,
            SelectedScenarioId = selectedId,
        };
    }

    public void LoadHoldText(string? text)
    {
        HeldCount? next = HeldCount.TryParse(text, out HeldCount? held) ? held : null;
        string previousId = storedHold?.Id ?? "";
        string nextId = next?.Id ?? "";
        if (!string.Equals(previousId, nextId, StringComparison.Ordinal))
            HoldRevision++;
        storedHold = next;
        HoldEnded = false;
        legacyHoldPending = storedHold is not null && !storedHold.HasSwingSettings;
        if (storedHold is null)
            ClearHeldLevel();
    }

    public bool TryHoldShown(string? choice, string symbol, string period, DateTime holdTimeUtc)
    {
        Pattern? shown = Counts.Shown(choice);
        HeldCount? held = HoldAction.TryHold(shown, symbol, period, holdTimeUtc, out string notice, LastAtr, lastRequest);
        if (held is null)
        {
            HoldNotice = notice;
            return false;
        }

        Scenario? selected = FindScenario(selectedScenarioId);
        if (selected is not null && Counts.ScenarioPattern is not null && selected.Invalidated)
        {
            HoldNotice = "That scenario is invalidated.";
            return false;
        }

        bool holdingSelected = selected is not null && Counts.ScenarioPattern is not null && !selected.Held;
        if (holdingSelected)
        {
            held = StampSwing(selected!.Count with
            {
                HoldTimeUtc = holdTimeUtc,
                VisitTimeUtc = selected.Count.VisitTimeUtc ?? selected.Count.HoldTimeUtc,
                Symbol = symbol,
                Period = period,
            });
        }

        storedHold = held;
        HoldNotice = "";
        HoldEnded = false;
        HoldRevision++;
        ClearHeldLevel();
        ApplyHold();
        heldScenarioId = holdingSelected ? selected!.Id : "";
        SyncScenarioHold();
        CopyHeldScenario();
        AttachScenarios();
        Write(holdTimeUtc, ChangeLog.Hold, HoldPrice());
        loggedHoldState = HoldLabel.Name(Counts) ?? "";
        return true;
    }

    public bool TryHoldNext(string? choice, string symbol, string period, DateTime holdTimeUtc)
    {
        if (HoldLabel.Name(Counts) != HoldLabel.Complete || Counts.HeldPattern is not Pattern completed)
        {
            HoldNotice = "Hold next count is available only from Held, complete.";
            return false;
        }

        Pattern? proposal = Counts.Choose(choice);
        if (proposal is null || proposal.Origin.TimeUtc.ToUniversalTime() < completed.End.TimeUtc.ToUniversalTime())
        {
            HoldNotice = "The next count must start at or after the completed count.";
            return false;
        }

        HeldCount? held = HoldAction.TryHold(proposal, symbol, period, holdTimeUtc, out string notice, LastAtr, lastRequest);
        if (held is null)
        {
            HoldNotice = notice;
            return false;
        }

        storedHold = held;
        HoldNotice = "";
        HoldEnded = false;
        HoldRevision++;
        ClearHeldLevel();
        ApplyHold();
        heldScenarioId = "";
        SyncScenarioHold();
        CopyHeldScenario();
        AttachScenarios();
        Write(holdTimeUtc, ChangeLog.Hold, HoldPrice());
        loggedHoldState = HoldLabel.Name(Counts) ?? "";
        return true;
    }

    public void SelectHeldPivot(DateTime pivotTimeUtc)
    {
        if (storedHold is null || HeldCountUpdater.AllPivots(storedHold.Tree).All(pivot => pivot.TimeUtc != pivotTimeUtc))
        {
            SelectedHeldPivot = null;
            CorrectionNotice = "";
            return;
        }

        SelectedHeldPivot = pivotTimeUtc;
        CorrectionNotice = "Selected pivot " + pivotTimeUtc.ToString("o", System.Globalization.CultureInfo.InvariantCulture);
    }

    public void CancelCorrection()
    {
        SelectedHeldPivot = null;
        CorrectionNotice = "";
    }

    public bool TryMoveHeldPivot(DateTime pivotTimeUtc, DateTime barTimeUtc, SwingKind kind, double price)
    {
        if (storedHold is null)
            return false;
        if (HeldCountUpdater.AllPivots(storedHold.Tree).All(pivot => pivot.TimeUtc != pivotTimeUtc))
            return false;

        Bar? bar = Bars.FirstOrDefault(item => item.TimeUtc == barTimeUtc);
        if (bar is not Bar found || !ManualCount.IsBarExtreme(found, kind, price))
        {
            HoldNotice = "Pivot is not a bar extreme.";
            CancelCorrection();
            return false;
        }

        double extreme = kind == SwingKind.High ? found.High : found.Low;
        HeldPivot moved = new(barTimeUtc, kind, extreme);
        if (!HeldCountUpdater.TryCorrect(storedHold, pivotTimeUtc, moved, Bars, lastRequest, out HeldCount corrected, out string failed))
        {
            HoldNotice = failed;
            CancelCorrection();
            return false;
        }

        storedHold = corrected;
        HoldNotice = "";
        CancelCorrection();
        HoldRevision++;
        ApplyHold();
        CopyHeldScenario();

        AttachScenarios();
        Write(barTimeUtc, ChangeLog.Corrected, extreme.ToString("0.########", System.Globalization.CultureInfo.InvariantCulture));
        return Counts.Held is not null;
    }

    public void ReleaseHold()
    {
        if (storedHold is null && Counts.Held is null)
            return;

        storedHold = null;
        HoldNotice = "";
        HoldEnded = false;
        HoldRevision++;
        ClearHeldLevel();
        Write(MarketTime(), ChangeLog.Release, "");
        ClearScenarioHold();
        Counts = Counts with { Held = null, HeldPattern = null, HoldNeedsReview = false, HoldReviewRule = null };
        AttachScenarios();
        loggedHoldState = "";
        DrawnInvalidation = Counts.Primary is null ? double.NaN : Counts.Primary.InvalidationPrice;
    }

    public ChartScene Scene(CountSlot slot, SceneOptions options, string? emptyReason = null, EvidenceSelection? emphasis = null) =>
        Scene(slot == CountSlot.Alternate ? "Alternate" : "Primary", options, emptyReason, emphasis);

    public ChartScene Scene(string choice, SceneOptions options, string? emptyReason = null, EvidenceSelection? emphasis = null)
    {
        if (Counts.HoldNeedsReview)
            options = options with { ShowTargets = false, Targets = TargetMode.Off };
        Pattern? count = Counts.Shown(choice);
        CountSlot slot = Counts.SlotOf(choice);
        string? empty = choice == "Alternate" && count is null && Counts.Held is null
            ? emptyReason ?? "No diverse alternate in this window."
            : null;
        bool primary = Counts.Held is null && Counts.ScenarioPattern is null && (choice is "Primary" or "Preferred" || string.IsNullOrWhiteSpace(choice));
        Pattern? context = primary ? Counts.Context : null;
        CountSet? sceneCounts = primary ? Counts : Counts with { Context = null, ContextChain = null };
        return SceneBuilder.Build(count, options, empty, Counts.Notice, emphasis, context, LastAtr, sceneCounts, slot, Bars, LastTick, choice);
    }

    public void OnTick(double price, string symbol, string period)
    {
        LastPrice = price;
        var alerts = new List<AlertFlag>();
        Pattern? shown = Counts.Held is not null ? Counts.HeldPattern : Counts.Primary;
        if (shown is not null && HeldInvalidation.Touched(shown, price))
        {
            string id = shown.InvalidationPrice.ToString("0.########", System.Globalization.CultureInfo.InvariantCulture);
            AlertFlag? alert = Raise("InvalidationTouched", symbol, period, id, $"Invalidation touched at {id}");
            if (alert is not null)
                alerts.Add(alert);
            if (Counts.Held is not null)
                EndHold(price, MarketTime());
        }

        Pending = alerts;
    }

    public void OnBarClose(IReadOnlyList<Bar> bars, AnalysisRequest request, string symbol, string period)
    {
        ArgumentNullException.ThrowIfNull(bars);
        ArgumentNullException.ThrowIfNull(request);

        chartSymbol = symbol;
        chartPeriod = period;
        lastRequest = request;
        HoldEnded = false;
        AnalysisRun run = ElliottWaveAnalyzer.Run(bars, request);
        AnalyzeCalls++;
        Dirty = false;
        Counts = run.Counts;
        runSwings = run.Swings;
        LastAtr = run.LastAtr;
        LastTick = request.TickSize;
        Bars = bars;
        if (bars.Count > 0)
            lastBarTimeUtc = bars[^1].TimeUtc;
        LastPrice = bars.Count == 0 ? LastPrice : bars[^1].Close;
        DrawnInvalidation = run.Counts.Primary is null ? double.NaN : run.Counts.Primary.InvalidationPrice;
        ApplyHold();
        RecordHoldState(TouchBar());
        var alerts = new List<AlertFlag>();
        EndHoldIfTouched(alerts);
        if (Counts.Held is not null && Counts.HeldPattern is Pattern heldPattern)
            CollectHeldWaveComplete(heldPattern, symbol, period, alerts);
        else if (!HoldEnded)
            CollectProposalWaveComplete(run.Swings, symbol, period, alerts);

        CopyHeldScenario();
        MarkScenarios();
        AttachScenarios();
        Pending = alerts;
    }

    public void LoadChangeLog(string? text)
    {
        changeLog.Clear();
        changeLog.AddRange(ChangeLog.Parse(text));
        suppressInitialState = changeLog.Count == 0 && storedHold is not null;
        int lastHold = changeLog.FindLastIndex(item => item.Action is ChangeLog.Hold or ChangeLog.Release);
        int lastOutside = changeLog.FindLastIndex(item => item.Action == ChangeLog.FrameOutside);
        frameOutsideLogged = lastOutside > lastHold;
        ChangeEvent? lastState = changeLog.LastOrDefault(item => item.Action is ChangeLog.Completed or ChangeLog.NeedsReview or ChangeLog.Hold);
        loggedHoldState = lastState?.Action switch
        {
            ChangeLog.Completed => HoldLabel.Complete,
            ChangeLog.NeedsReview => HoldLabel.NeedsReview,
            ChangeLog.Hold => HoldLabel.Held,
            _ => loggedHoldState,
        };
        loggedPhaseNotice = changeLog.LastOrDefault(item => item.Action == ChangeLog.PhaseChanged)?.Detail ?? "";
        ChangeEvent? priced = changeLog.LastOrDefault(item => item.Action is ChangeLog.PhaseChanged or ChangeLog.Hold);
        if (priced is not null && TryPrice(priced.Detail, out double price))
            heldInvalidation = price;
    }

    public void RecordFrameOutside(DateTime barTimeUtc, bool outside)
    {
        if (!outside)
        {
            frameOutsideLogged = false;
            return;
        }

        if (frameOutsideLogged)
            return;
        frameOutsideLogged = true;
        Write(barTimeUtc, ChangeLog.FrameOutside, "");
    }

    private HeldCount StampSwing(HeldCount held) =>
        held.HasSwingSettings ? held : held.WithSwing(lastRequest);

    private void ApplyHold()
    {
        if (storedHold is null || !SameChart(storedHold))
        {
            if (Counts.Held is not null || Counts.HeldPattern is not null || Counts.HoldNeedsReview)
                Counts = Counts with { Held = null, HeldPattern = null, HoldNeedsReview = false, HoldReviewRule = null };
            if (storedHold is not null)
            {
                HoldNotice = "";
                DrawnInvalidation = Counts.Primary is null ? double.NaN : Counts.Primary.InvalidationPrice;
            }

            return;
        }

        if (!double.IsFinite(heldInvalidation))
        {
            Pattern? before = HeldPattern.Restore(storedHold, Bars, LastTick, LastAtr);
            if (before is not null && double.IsFinite(before.InvalidationPrice))
                heldInvalidation = before.InvalidationPrice;
        }

        if (legacyHoldPending && !storedHold.HasSwingSettings)
        {
            // The first update after a legacy load keeps the stored pivots. Chart ATR must not
            // decide review or rebinding on that pass. Later closes use the stamped settings.
            storedHold = storedHold.WithSwing(lastRequest);
            legacyHoldPending = false;
            Pattern? frozen = HeldPattern.Restore(storedHold, Bars, LastTick, LastAtr);
            if (frozen is null)
            {
                Counts = Counts with
                {
                    Held = storedHold,
                    HeldPattern = null,
                    HoldNeedsReview = true,
                    HoldReviewRule = "The pivot bar is missing.",
                };
                HoldNotice = "Held, needs review: The pivot bar is missing.";
                DrawnInvalidation = double.NaN;
                return;
            }

            frozen = ApplyHeldLevel(frozen, storedHold.Phase);
            Counts = Counts with { Held = storedHold, HeldPattern = frozen, HoldNeedsReview = false, HoldReviewRule = null };
            DrawnInvalidation = frozen.InvalidationPrice;
            return;
        }

        legacyHoldPending = false;
        HeldUpdate update = HeldCountUpdater.Update(storedHold, Bars, lastRequest);
        if (update.NeedsReview)
        {
            Pattern? kept = HeldPattern.Restore(storedHold, Bars, LastTick, LastAtr);
            if (kept is not null)
                kept = ApplyHeldLevel(kept, storedHold.Phase);
            Counts = Counts with
            {
                Held = storedHold,
                HeldPattern = kept,
                HoldNeedsReview = true,
                HoldReviewRule = update.FailedRule,
            };
            HoldNotice = "Held, needs review: " + update.FailedRule;
            DrawnInvalidation = kept is null ? double.NaN : kept.InvalidationPrice;
            return;
        }

        if (HoldNotice.StartsWith("Held, needs review", StringComparison.Ordinal))
            HoldNotice = "";
        HeldCount previous = storedHold;
        HeldCount updated = update.Count;
        storedHold = updated;
        Pattern? restored = HeldPattern.Restore(updated, Bars, LastTick, LastAtr);
        if (restored is not null)
            restored = ApplyHeldLevel(restored, previous.Phase);
        if (restored is not null && lastRequest.DeepenOriginUtc is not null && lastRequest.DeepenEndUtc is not null)
        {
            AnalysisRequest holdRequest = updated.HoldRequest(lastRequest);
            IReadOnlyList<Swing> swings = ZigZag.Detect(Bars, Atr.Reversal(Bars, holdRequest.AtrLength, holdRequest.AtrMultiple));
            Pattern deepened = ElliottWaveAnalyzer.DeepenHeld(restored, Bars, swings, holdRequest, LastAtr);
            if (Deepened(restored, deepened))
            {
                HeldWave tree = HeldCount.TreeFrom(deepened) with { Degree = updated.Degree, Family = updated.Family };
                updated = updated with { Tree = tree, Id = HeldCount.Identity(updated.Family, tree) };
                storedHold = updated;
                restored = deepened with { Degree = updated.Degree };
                restored = ApplyHeldLevel(restored, previous.Phase);
            }
        }

        if (restored?.LimitPrice is double limit && LimitTouched(restored, limit))
        {
            reviewBarTime = FirstLimitBar(restored, limit);
            storedHold = previous;
            Pattern? kept = HeldPattern.Restore(previous, Bars, LastTick, LastAtr);
            if (kept is not null)
                kept = ApplyHeldLevel(kept, previous.Phase);
            Counts = Counts with
            {
                Held = previous,
                HeldPattern = kept,
                HoldNeedsReview = true,
                HoldReviewRule = restored.LimitRule,
            };
            HoldNotice = "Held, needs review: " + restored.LimitRule;
            DrawnInvalidation = kept is null ? double.NaN : kept.InvalidationPrice;
            return;
        }

        Counts = Counts with { Held = updated, HeldPattern = restored, HoldNeedsReview = false, HoldReviewRule = null };
        DrawnInvalidation = restored is null ? double.NaN : restored.InvalidationPrice;
    }

    private static bool Deepened(Pattern before, Pattern after)
    {
        if (before.Family != after.Family
            || before.Children.Count != after.Children.Count
            || !before.Pivots.Select(pivot => pivot.TimeUtc).SequenceEqual(after.Pivots.Select(pivot => pivot.TimeUtc)))
            return before.Children.Count > 0 || after.Children.Count > 0 || before.Family != after.Family;
        for (int i = 0; i < before.Children.Count; i++)
        {
            if (Deepened(before.Children[i], after.Children[i]))
                return true;
        }

        return false;
    }

    private DateTime FirstLimitBar(Pattern pattern, double limit)
    {
        DateTime holdTime = storedHold?.HoldTimeUtc.ToUniversalTime() ?? DateTime.MinValue;
        foreach (Bar bar in Bars)
        {
            if (bar.TimeUtc.ToUniversalTime() < holdTime)
                continue;
            if (pattern.Direction == WaveDirection.Bullish && bar.High >= limit - PriceMath.Epsilon(limit))
                return bar.TimeUtc;
            if (pattern.Direction == WaveDirection.Bearish && bar.Low <= limit + PriceMath.Epsilon(limit))
                return bar.TimeUtc;
        }

        return MarketTime();
    }

    private bool LimitTouched(Pattern pattern, double limit)
    {
        DateTime holdTime = storedHold?.HoldTimeUtc.ToUniversalTime() ?? DateTime.MinValue;
        foreach (Bar bar in Bars)
        {
            if (bar.TimeUtc.ToUniversalTime() < holdTime)
                continue;
            if (pattern.Direction == WaveDirection.Bullish && bar.High >= limit - PriceMath.Epsilon(limit))
                return true;
            if (pattern.Direction == WaveDirection.Bearish && bar.Low <= limit + PriceMath.Epsilon(limit))
                return true;
        }

        return false;
    }

    private Pattern ApplyHeldLevel(Pattern restored, PatternPhase storedPhase)
    {
        bool open = HeldInvalidation.IsOpen(restored);
        bool phaseChanged = heldPhase is PatternPhase previous
            && (previous != restored.Phase || heldOpen != open);
        double table = restored.InvalidationPrice;
        Pattern kept = HeldInvalidation.KeepOrReplace(restored, heldInvalidation, heldInvalidationRule, phaseChanged || heldPhase is null);
        bool moved = double.IsFinite(heldInvalidation) && double.IsFinite(kept.InvalidationPrice)
            && Math.Abs(heldInvalidation - kept.InvalidationPrice) > PriceMath.Epsilon(heldInvalidation);
        if (moved && (phaseChanged || heldPhase is null || storedPhase != restored.Phase || !HeldInvalidation.IsOpen(restored)))
            HoldNotice = HeldInvalidation.PhaseMove(heldInvalidation, kept.InvalidationPrice, restored.Phase);

        heldPhase = restored.Phase;
        heldOpen = open;
        heldInvalidation = kept.InvalidationPrice;
        heldInvalidationRule = kept.InvalidationRule;
        return kept;
    }

    private void EndHoldIfTouched(List<AlertFlag> alerts)
    {
        if (storedHold is null || Counts.HeldPattern is not Pattern held)
            return;

        DateTime holdTime = storedHold.HoldTimeUtc.ToUniversalTime();
        foreach (Bar bar in Bars)
        {
            if (bar.TimeUtc.ToUniversalTime() < holdTime)
                continue;
            if (!HeldInvalidation.BarTouched(held, bar))
                continue;

            double touched = HeldInvalidation.BarTouchPrice(held, bar);
            string id = held.InvalidationPrice.ToString("0.########", System.Globalization.CultureInfo.InvariantCulture);
            AlertFlag? alert = Raise("InvalidationTouched", chartSymbol, chartPeriod, id, $"Invalidation touched at {id}");
            if (alert is not null)
                alerts.Add(alert);
            EndHold(touched, bar.TimeUtc);
            return;
        }
    }

    private void EndHold(double touchedPrice, DateTime barTimeUtc)
    {
        storedHold = null;
        HoldEnded = true;
        HoldRevision++;
        HoldNotice = HeldInvalidation.Ended(touchedPrice);
        ClearHeldLevel();
        Write(barTimeUtc, ChangeLog.Invalidated, touchedPrice.ToString("0.########", System.Globalization.CultureInfo.InvariantCulture));
        ClearScenarioHold();
        loggedHoldState = "";
        Counts = Counts with { Held = null, HeldPattern = null, HoldNeedsReview = false, HoldReviewRule = null };
        AttachScenarios();
        DrawnInvalidation = Counts.Primary is null ? double.NaN : Counts.Primary.InvalidationPrice;
    }

    private void ClearHeldLevel()
    {
        heldInvalidation = double.NaN;
        heldInvalidationRule = "";
        heldPhase = null;
        heldOpen = false;
        heldDeveloping.Clear();
    }

    private void CollectProposalWaveComplete(IReadOnlyList<Swing> swings, string symbol, string period, List<AlertFlag> alerts)
    {
        confirmed.Clear();
        var nowDeveloping = new HashSet<DateTime>();
        foreach (Swing swing in swings)
        {
            if (swing.IsDeveloping)
                nowDeveloping.Add(swing.TimeUtc);
            else
                confirmed.Add(swing);
        }

        foreach (DateTime time in developing)
        {
            if (!confirmed.Any(swing => swing.TimeUtc == time))
                continue;

            string id = time.ToString("o");
            AlertFlag? alert = Raise("WaveCompleted", symbol, period, id, $"Wave complete at {id}");
            if (alert is not null)
                alerts.Add(alert);
        }

        developing.Clear();
        foreach (DateTime time in nowDeveloping)
            developing.Add(time);
    }

    private void CollectHeldWaveComplete(Pattern held, string symbol, string period, List<AlertFlag> alerts)
    {
        var nowDeveloping = new HashSet<DateTime>();
        var nowConfirmed = new HashSet<DateTime>();
        foreach (Swing pivot in held.Pivots)
        {
            if (pivot.IsDeveloping)
                nowDeveloping.Add(pivot.TimeUtc);
            else
                nowConfirmed.Add(pivot.TimeUtc);
        }

        foreach (DateTime time in heldDeveloping)
        {
            if (!nowConfirmed.Contains(time))
                continue;

            string id = time.ToString("o");
            AlertFlag? alert = Raise("WaveCompleted", symbol, period, id, $"Wave complete at {id}");
            if (alert is not null)
                alerts.Add(alert);
        }

        heldDeveloping.Clear();
        foreach (DateTime time in nowDeveloping)
            heldDeveloping.Add(time);
    }

    private bool SameChart(HeldCount held) =>
        (held.Symbol.Length == 0 || chartSymbol.Length == 0 || string.Equals(held.Symbol, chartSymbol, StringComparison.Ordinal))
        && (held.Period.Length == 0 || chartPeriod.Length == 0 || string.Equals(held.Period, chartPeriod, StringComparison.Ordinal));

    private AlertFlag? Raise(string eventType, string symbol, string period, string id, string message)
    {
        string episode = storedHold is null ? "" : storedHold.HoldTimeUtc.ToUniversalTime().ToString("o");
        string key = $"{symbol}|{period}|{HoldId}|{episode}|{eventType}|{id}";
        if (!fired.Add(key))
            return null;

        return new AlertFlag(eventType, key, message);
    }
}

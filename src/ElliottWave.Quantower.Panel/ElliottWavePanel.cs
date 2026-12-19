using System.Drawing;
using TradingPlatform.BusinessLayer;
using TradingPlatform.PresentationLayer.Plugins;

namespace ElliottWave.Quantower.Panel;

/// <summary>
/// Reads the indicator's shared count. It does not request history and does not call Analyze.
/// </summary>
public sealed class ElliottWavePanel : Plugin
{
    private ElliottWaveRenderer? renderer;
    private System.Threading.Timer? timer;
    private string symbol = "";
    private string period = "";

    public static PluginInfo GetInfo()
    {
        NativeWindowParameters windowParameters = NativeWindowParameters.Panel;
        windowParameters.AllowDrop = true;
        windowParameters.BrowserUsageType = BrowserUsageType.None;
        return new PluginInfo()
        {
            Name = "ElliottWavePanel",
            Title = "Elliott Wave",
            Group = PluginGroup.Informational,
            ShortName = "EW",
            SortIndex = 35,
            AllowSettings = true,
            WindowParameters = windowParameters,
            CustomProperties = new Dictionary<string, object>()
            {
                { PluginInfo.Const.ALLOW_MANUAL_CREATION, true },
            },
        };
    }

    public override Size DefaultSize => new Size(UnitSize.Width * 2, UnitSize.Height * 2);

    public override void Initialize()
    {
        base.Initialize();
        renderer = new ElliottWaveRenderer(Window.CreateRenderingControl("GDIRenderer"));
        timer = new System.Threading.Timer(_ => renderer?.RedrawBufferedGraphic(), null, 250, 250);
    }

    public override void Populate(PluginParameters? args = null)
    {
        base.Populate(args);
        renderer?.SetSeries(symbol, period);
        renderer?.RedrawBufferedGraphic();
    }

    public override void Dispose()
    {
        timer?.Dispose();
        timer = null;
        renderer?.Dispose();
        renderer = null;
        base.Dispose();
    }

    public override IList<SettingItem> Settings
    {
        get
        {
            IList<SettingItem> result = base.Settings;
            result.Add(new SettingItemString("Symbol", symbol));
            result.Add(new SettingItemString("Period", period));
            return result;
        }
        set
        {
            base.Settings = value;
            if (value.GetItemByPath("Symbol") is SettingItemString symbolItem)
                symbol = symbolItem.Value?.ToString() ?? "";
            if (value.GetItemByPath("Period") is SettingItemString periodItem)
                period = periodItem.Value?.ToString() ?? "";
            renderer?.SetSeries(symbol, period);
            renderer?.RedrawBufferedGraphic();
        }
    }

    protected override void OnLayoutUpdated()
    {
        base.OnLayoutUpdated();
        if (renderer is not null)
            renderer.Layout.Margin = NonClientMargin;
    }
}

using System.Drawing;
using TradingPlatform.BusinessLayer;
using TradingPlatform.PresentationLayer.Plugins;

namespace ElliottWave.Quantower.Panel;

/// <summary>
/// Lists published charts from stored DAY-28 summary fields. It does not call Analyze.
/// </summary>
public sealed class ElliottWaveScreener : Plugin
{
    private ScreenerRenderer? renderer;
    private System.Threading.Timer? timer;
    private string sort = "RewardRisk";
    private int fontSize = 12;
    private Color background = Color.FromArgb(28, 28, 30);
    private Color text = Color.FromArgb(245, 245, 245);

    public static PluginInfo GetInfo()
    {
        NativeWindowParameters windowParameters = NativeWindowParameters.Panel;
        windowParameters.AllowDrop = true;
        windowParameters.BrowserUsageType = BrowserUsageType.None;
        return new PluginInfo()
        {
            Name = "ElliottWaveScreener",
            Title = "Elliott Wave screener",
            Group = PluginGroup.Informational,
            ShortName = "EWS",
            SortIndex = 36,
            AllowSettings = true,
            WindowParameters = windowParameters,
            CustomProperties = new Dictionary<string, object>()
            {
                { PluginInfo.Const.ALLOW_MANUAL_CREATION, true },
            },
        };
    }

    public override Size DefaultSize => new Size(UnitSize.Width * 3, UnitSize.Height * 2);

    public override void Initialize()
    {
        base.Initialize();
        renderer = new ScreenerRenderer(Window.CreateRenderingControl("GDIRenderer"));
        timer = new System.Threading.Timer(_ => renderer?.RedrawBufferedGraphic(), null, 250, 250);
    }

    public override void Populate(PluginParameters? args = null)
    {
        base.Populate(args);
        renderer?.SetSort(sort);
        renderer?.SetAppearance(fontSize, background, text);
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
            result.Add(new SettingItemString("Sort", sort));
            result.Add(new SettingItemInteger("Font size", fontSize));
            result.Add(new SettingItemColor("Background", background));
            result.Add(new SettingItemColor("Text", text));
            return result;
        }
        set
        {
            base.Settings = value;
            if (value.GetItemByPath("Sort") is SettingItemString sortItem)
                sort = sortItem.Value?.ToString() ?? "RewardRisk";
            if (value.GetItemByPath("Font size") is SettingItemInteger fontItem)
                fontSize = Math.Clamp(Convert.ToInt32(fontItem.Value), 8, 32);
            if (value.GetItemByPath("Background") is SettingItemColor backgroundItem && backgroundItem.Value is Color backgroundColor)
                background = backgroundColor;
            if (value.GetItemByPath("Text") is SettingItemColor textItem && textItem.Value is Color textColor)
                text = textColor;
            renderer?.SetSort(sort);
            renderer?.SetAppearance(fontSize, background, text);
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

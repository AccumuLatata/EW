namespace ElliottWave.Quantower;

/// <summary>
/// The indicator source stays in this project on every machine.
/// It is compiled only when QuantowerBin (or QUANTOWER_BIN) points at the
/// Quantower TradingPlatform bin folder that contains TradingPlatform.BusinessLayer.dll.
/// Quantower 1.146.1 and later hosts that assembly on .NET 10.
/// </summary>
internal static class QuantowerBuild
{
    internal const string CompileHint =
        "dotnet build src/ElliottWave.Quantower -p:QuantowerBin=\"C:\\Quantower\\TradingPlatform\\v1.147.14\\bin\"";
}

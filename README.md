# EW

Elliott Wave indicator for Quantower (.NET 10, Quantower 1.146.1 or later). The build contract is [docs/implementation-plan.md](docs/implementation-plan.md).

The counting engine is in `src/ElliottWave.Core`. It has no Quantower reference, so the rules can be tested on their own. `src/ElliottWave.Quantower` is the chart indicator: it reads the chart bars, runs the engine, and paints the count.

```bash
dotnet test ElliottWave.sln
```

The indicator project compiles its Quantower types only when it can see the API assembly:

```bash
dotnet build src/ElliottWave.Quantower/ElliottWave.Quantower.csproj -p:QuantowerBin="C:\Quantower\TradingPlatform\v1.xxx\bin"
```

`QuantowerBin` is the folder that contains `TradingPlatform.BusinessLayer.dll`. Copy the built `ElliottWave.Quantower.dll` and `ElliottWave.Core.dll` into Quantower's `Indicators` scripts folder, or build from Visual Studio with the Quantower Algo extension and that hint path.

On the chart, switch **Count** between Primary and Alternate. **Show fibs**, **Show channels**, and **Show reasoning** draw the guideline evidence for the selected count. Counts update when a bar closes.

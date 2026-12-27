using Xunit;

namespace ElliottWave.Tests;

/// <summary>
/// SharedCounts is process-wide. Tests that clear or publish it must not run together.
/// </summary>
[CollectionDefinition("SharedCounts", DisableParallelization = true)]
public class SharedCountsCollection;

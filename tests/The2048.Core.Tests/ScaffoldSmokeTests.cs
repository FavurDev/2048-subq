using Xunit;

namespace The2048.Core.Tests;

/// <summary>
/// Toolchain runner probe proving that the VSTest test host discovers and executes
/// tests in this solution. This is not a product acceptance test.
/// </summary>
public class ScaffoldSmokeTests
{
    [Fact]
    public void RunnerProbe_ExecutesAndPasses()
    {
        Assert.Equal(expected: 4, actual: 2 + 2);
    }
}

namespace VirtualArboretum.Plant.Core.Tests;

public class CoreReferencesTests
{
    // The architecture guard rail: no adapter, package, database or network library in the core.
    [Fact]
    public void CoreReferencesOnlyTheRuntime()
    {
        var references = typeof(IEnvironment).Assembly.GetReferencedAssemblies().Select(reference => reference.Name!);

        Assert.All(references, name =>
        {
            Assert.StartsWith("System.", name);
            Assert.False(name.StartsWith("System.Data", StringComparison.Ordinal), name);
            Assert.False(name.StartsWith("System.Net", StringComparison.Ordinal), name);
        });
    }
}

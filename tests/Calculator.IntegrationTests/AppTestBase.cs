using NUnit.Framework;

namespace Calculator.IntegrationTests;

/// <summary>Gives every test its own application and database.</summary>
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
public abstract class AppTestBase : IDisposable
{
    private protected TestApp App { get; } = new();

    [TearDown]
    public void Dispose()
    {
        App.Dispose();
        GC.SuppressFinalize(this);
    }
}

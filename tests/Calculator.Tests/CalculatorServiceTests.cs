using Calculator.Core;
using NUnit.Framework;

namespace Calculator.Tests;

[TestFixture]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
public class CalculatorServiceTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 2, 3, 4, 5, TimeSpan.Zero);
    private readonly FakeHistory history = new();

    private CalculatorService Service() => new(TestData.Evaluator(), history, new FixedClock(Now));

    [Test]
    public async Task SavesSuccessfulCalculation()
    {
        var calculation = await Service().CalculateAsync("alice", "5 + 3 * 2");

        var expected = new Calculation("alice", "5 + 3 * 2", 11, Now.UtcDateTime);
        Assert.That(calculation, Is.EqualTo(expected));
        Assert.That(history.Items, Is.EqualTo(new[] { expected }));
    }

    [Test]
    public async Task PassesTheAngleUnitOn()
    {
        var calculation = await Service().CalculateAsync("alice", "cos(0)", AngleUnit.Radians);

        Assert.That(calculation.Result, Is.EqualTo(1));
        Assert.That(calculation.FromCache, Is.False);
    }

    [Test]
    public void DoesNotSaveFailure()
    {
        Assert.ThrowsAsync<DivideByZeroException>(() => Service().CalculateAsync("alice", "1 / 0"));
        Assert.That(history.Items, Is.Empty);
    }

    [Test]
    public void RejectsMissingUser()
    {
        Assert.ThrowsAsync<ArgumentException>(() => Service().CalculateAsync(" ", "1 + 2"));
        Assert.That(history.Items, Is.Empty);
    }

    private sealed class FixedClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    private sealed class FakeHistory : IHistoryRepository
    {
        public List<Calculation> Items { get; } = [];

        public Task AddAsync(Calculation calculation, CancellationToken ct)
        {
            Items.Add(calculation);
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<Calculation>> ListAsync(string userId, CancellationToken ct) =>
            throw new NotSupportedException();

        public Task ClearAsync(string userId, CancellationToken ct) => throw new NotSupportedException();
    }
}

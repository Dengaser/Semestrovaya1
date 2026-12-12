namespace MyHttpServer.Tests.TestSupport;

/// <summary>Часы, которые двигаются только вручную: позволяют проверить истечение сеанса без ожидания.</summary>
public sealed class ManualTimeProvider : TimeProvider
{
    private DateTimeOffset _now = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);

    public override DateTimeOffset GetUtcNow() => _now;

    public void Advance(TimeSpan delta) => _now += delta;
}

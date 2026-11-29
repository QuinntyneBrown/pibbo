using Pibbo.Application.Abstractions;

namespace Pibbo.Api.AcceptanceTests.Support;

/// <summary>Counts every call to the release store, so a test can show that none was made.</summary>
public sealed class CountingReleaseStore(IReleaseStore inner, CountingReleaseStore.Counter counter) : IReleaseStore
{
    public Task<ReleaseSummary?> CurrentAsync(CancellationToken cancellationToken)
    {
        counter.Count();
        return inner.CurrentAsync(cancellationToken);
    }

    public Task<Release?> ReadAsync(int number, CancellationToken cancellationToken)
    {
        counter.Count();
        return inner.ReadAsync(number, cancellationToken);
    }

    public Task<IReadOnlyList<ReleaseSummary>> ListAsync(int? before, int limit, CancellationToken cancellationToken)
    {
        counter.Count();
        return inner.ListAsync(before, limit, cancellationToken);
    }

    public Task<ReleaseSummary?> TryAddAsync(int expectedNumber, Release release, CancellationToken cancellationToken)
    {
        counter.Count();
        return inner.TryAddAsync(expectedNumber, release, cancellationToken);
    }

    public sealed class Counter
    {
        private int _lookups;

        public int Lookups => _lookups;

        public void Count() => Interlocked.Increment(ref _lookups);
    }
}

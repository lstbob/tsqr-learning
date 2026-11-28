using TSQR.Common.Events;

namespace TSQR.Learning.Tests;

internal sealed class RecordingDomainEventDispatcher : IDomainEventDispatcher
{
    public List<IDomainEvent> Dispatched { get; } = [];

    public List<IDomainEvent> PostCommitDispatched { get; } = [];

    public ValueTask DispatchAsync(
        IReadOnlyCollection<IDomainEvent> domainEvents,
        CancellationToken cancellationToken = default)
    {
        Dispatched.AddRange(domainEvents);
        return ValueTask.CompletedTask;
    }

    public ValueTask DispatchPostCommitAsync(
        IReadOnlyCollection<IDomainEvent> domainEvents,
        CancellationToken cancellationToken = default)
    {
        PostCommitDispatched.AddRange(domainEvents);
        return ValueTask.CompletedTask;
    }
}

using Application.Abstractions;
using Application.Events;

namespace IntegrationTests.Fakes;

public sealed class NoOpEventPublisher : IEventPublisher
{
    public Task PublishAsync(ClaimDecidedEvent message, CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }
}
using Application.Events;

namespace Application.Abstractions;

public interface IEventPublisher
{
    Task PublishAsync(ClaimDecidedEvent message, CancellationToken cancellationToken);
}
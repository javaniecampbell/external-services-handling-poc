namespace SharedServices.Email.Abstractions;

public interface IEventPublisher
{
    Task PublishAsync<T>(T eventData, string eventType, CancellationToken cancellationToken = default) where T : class;
    Task PublishManyAsync<T>(IEnumerable<T> events, string eventType, CancellationToken cancellationToken = default) where T : class;
}

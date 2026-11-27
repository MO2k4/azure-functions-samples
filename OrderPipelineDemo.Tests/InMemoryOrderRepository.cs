namespace OrderPipelineDemo.Tests;

public sealed class InMemoryOrderRepository : IOrderRepository
{
    private readonly Dictionary<string, Order> _orders = [];

    public Task SaveAsync(Order order, CancellationToken cancellationToken)
    {
        _orders[order.Id] = order;
        return Task.CompletedTask;
    }

    public Task<Order?> GetAsync(string id, string customerId, CancellationToken cancellationToken) =>
        Task.FromResult(_orders.GetValueOrDefault(id));
}

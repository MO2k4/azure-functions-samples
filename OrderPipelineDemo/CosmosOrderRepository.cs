using System.Net;
using System.Text.Json;
using Microsoft.Azure.Cosmos;

namespace OrderPipelineDemo;

public interface IOrderRepository
{
    Task SaveAsync(Order order, CancellationToken cancellationToken);
    Task<Order?> GetAsync(string id, string customerId, CancellationToken cancellationToken);
}

public sealed class CosmosOrderRepository(Container orders) : IOrderRepository
{
    public const string DatabaseName = "shop";
    public const string ContainerName = "orders";
    public const string PartitionKeyPath = "/customerId";

    // Web defaults write "id" and "customerId": the property Cosmos requires and the one the key path names.
    public static CosmosClientOptions ClientOptions() => new()
    {
        UseSystemTextJsonSerializerWithOptions = new JsonSerializerOptions(JsonSerializerDefaults.Web),
    };

    public Task SaveAsync(Order order, CancellationToken cancellationToken) =>
        orders.UpsertItemAsync(order, new PartitionKey(order.CustomerId), cancellationToken: cancellationToken);

    public async Task<Order?> GetAsync(string id, string customerId, CancellationToken cancellationToken)
    {
        try
        {
            var response = await orders.ReadItemAsync<Order>(
                id, new PartitionKey(customerId), cancellationToken: cancellationToken);
            return response.Resource;
        }
        catch (CosmosException e) when (e.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }
    }
}

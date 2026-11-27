using System.Net;
using Microsoft.Azure.Cosmos;

namespace OrderPipelineDemo.Tests;

public class CosmosOrderRepositoryTests(EmulatorsFixture emulators)
{
    private static Order NewPaidOrder() => new($"A-{Guid.NewGuid():N}", "c-7", 99.50m, OrderStatus.Paid);

    [Fact]
    public async Task SaveAsync_then_GetAsync_returns_the_order()
    {
        var ct = TestContext.Current.CancellationToken;
        var repository = new CosmosOrderRepository(emulators.Orders);
        var order = NewPaidOrder();

        await repository.SaveAsync(order, ct);

        Assert.Equal(order, await repository.GetAsync(order.Id, order.CustomerId, ct));
    }

    [Fact]
    public async Task A_write_with_the_order_id_as_partition_key_is_rejected()
    {
        var order = NewPaidOrder();

        var error = await Assert.ThrowsAsync<CosmosException>(() => emulators.Orders.UpsertItemAsync(
            order, new PartitionKey(order.Id), cancellationToken: TestContext.Current.CancellationToken));

        Assert.Equal(HttpStatusCode.BadRequest, error.StatusCode);
    }

    [Fact]
    public async Task A_read_with_the_order_id_as_partition_key_finds_nothing()
    {
        var ct = TestContext.Current.CancellationToken;
        var repository = new CosmosOrderRepository(emulators.Orders);
        var order = NewPaidOrder();
        await repository.SaveAsync(order, ct);

        Assert.Null(await repository.GetAsync(order.Id, order.Id, ct));
    }
}

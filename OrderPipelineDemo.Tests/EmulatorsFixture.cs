using Azure.Messaging.ServiceBus;
using Microsoft.Azure.Cosmos;
using OrderPipelineDemo.Tests;
using Testcontainers.CosmosDb;
using Testcontainers.ServiceBus;

[assembly: AssemblyFixture(typeof(EmulatorsFixture))]

namespace OrderPipelineDemo.Tests;

public sealed class EmulatorsFixture : IAsyncLifetime
{
    private readonly CosmosDbContainer _cosmos =
        new CosmosDbBuilder("mcr.microsoft.com/cosmosdb/linux/azure-cosmos-emulator:vnext-EN20261123").Build();

    private readonly ServiceBusContainer _serviceBus =
        new ServiceBusBuilder("mcr.microsoft.com/azure-messaging/servicebus-emulator:2.0.1")
            .WithAcceptLicenseAgreement(true)
            .WithConfig(Path.Combine(AppContext.BaseDirectory, "servicebus-config.json"))
            .Build();

    private CosmosClient? _cosmosClient;

    public Container Orders { get; private set; } = null!;

    public ServiceBusClient ServiceBus { get; private set; } = null!;

    public async ValueTask InitializeAsync()
    {
        await Task.WhenAll(_cosmos.StartAsync(), _serviceBus.StartAsync());

        var options = CosmosOrderRepository.ClientOptions();
        // The vNext emulator only serves gateway mode; the SDK's default (direct) fails on the first call.
        options.ConnectionMode = ConnectionMode.Gateway;
        _cosmosClient = new CosmosClient(_cosmos.GetConnectionString(), options);

        Database database = await _cosmosClient.CreateDatabaseIfNotExistsAsync(CosmosOrderRepository.DatabaseName);
        Orders = await database.CreateContainerIfNotExistsAsync(
            CosmosOrderRepository.ContainerName, CosmosOrderRepository.PartitionKeyPath);

        ServiceBus = new ServiceBusClient(_serviceBus.GetConnectionString());
    }

    public async ValueTask DisposeAsync()
    {
        _cosmosClient?.Dispose();
        if (ServiceBus is not null)
            await ServiceBus.DisposeAsync();

        await Task.WhenAll(_cosmos.DisposeAsync().AsTask(), _serviceBus.DisposeAsync().AsTask());
    }
}

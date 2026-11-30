using Azure.Storage.Blobs;
using Microsoft.Extensions.DependencyInjection;
using OrderPipeline.Application;

namespace OrderPipeline.Infrastructure;

public static class InfrastructureServices
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string storageConnection) =>
        services.AddSingleton<IInvoiceStore>(_ =>
            new BlobInvoiceStore(new BlobContainerClient(storageConnection, "invoices")));
}

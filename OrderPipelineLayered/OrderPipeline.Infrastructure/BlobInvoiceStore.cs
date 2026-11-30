using Azure.Storage.Blobs;
using OrderPipeline.Application;
using OrderPipeline.Domain;

namespace OrderPipeline.Infrastructure;

public sealed class BlobInvoiceStore(BlobContainerClient invoices) : IInvoiceStore
{
    public async Task SaveAsync(Invoice invoice, CancellationToken cancellationToken)
    {
        await invoices.CreateIfNotExistsAsync(cancellationToken: cancellationToken);

        await invoices.GetBlobClient($"order-{invoice.OrderId}.json")
            .UploadAsync(BinaryData.FromObjectAsJson(invoice), overwrite: true, cancellationToken);
    }
}

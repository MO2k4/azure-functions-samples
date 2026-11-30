using OrderPipeline.Domain;

namespace OrderPipeline.Application;

public interface IInvoiceStore
{
    Task SaveAsync(Invoice invoice, CancellationToken cancellationToken);
}

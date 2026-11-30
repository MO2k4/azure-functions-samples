using OrderPipeline.Domain;

namespace OrderPipeline.Application;

public sealed class IssueInvoice(IInvoiceStore invoices)
{
    public async Task<Invoice?> HandleAsync(Order order, CancellationToken cancellationToken)
    {
        if (order.Status != OrderStatus.Paid)
            return null;

        var invoice = new Invoice(order.Id, order.CustomerId, order.Total);
        await invoices.SaveAsync(invoice, cancellationToken);
        return invoice;
    }
}

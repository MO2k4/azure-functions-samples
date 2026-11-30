using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using OrderPipeline.Application;
using OrderPipeline.Domain;

namespace OrderPipeline.Functions;

public sealed class OrderProcessor(IssueInvoice issueInvoice, ILogger<OrderProcessor> logger)
{
    [Function(nameof(OrderProcessor))]
    public async Task Run([QueueTrigger("orders")] Order order, CancellationToken cancellationToken)
    {
        var invoice = await issueInvoice.HandleAsync(order, cancellationToken);

        if (invoice is not null)
            logger.LogInformation("Invoice written for order {OrderId}", order.Id);
    }
}

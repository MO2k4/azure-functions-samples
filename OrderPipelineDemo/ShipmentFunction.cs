using Azure.Messaging.ServiceBus;
using Microsoft.Azure.Functions.Worker;

namespace OrderPipelineDemo;

// The trigger renews the lock and completes the message when Run returns; host.json sets the renewal window.
public sealed class ShipmentFunction(ShipmentHandler handler)
{
    [Function(nameof(ShipmentFunction))]
    public Task Run(
        [ServiceBusTrigger(ShippingRequests.QueueName, Connection = "ServiceBusConnection")] ServiceBusReceivedMessage message,
        CancellationToken cancellationToken) =>
        handler.ShipAsync(message, cancellationToken);
}

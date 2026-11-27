using System.Net.Http.Json;
using Azure.Messaging.ServiceBus;

namespace OrderPipelineDemo;

public interface ICarrier
{
    Task BookAsync(Order order, CancellationToken cancellationToken);
}

public sealed class HttpCarrier(HttpClient http) : ICarrier
{
    public async Task BookAsync(Order order, CancellationToken cancellationToken)
    {
        using var response = await http.PostAsJsonAsync("bookings", order, cancellationToken);
        response.EnsureSuccessStatusCode();
    }
}

public sealed class ShippingRequests(ServiceBusSender sender)
{
    public const string QueueName = "order-paid";

    public Task RequestAsync(Order order, CancellationToken cancellationToken) =>
        sender.SendMessageAsync(
            new ServiceBusMessage(BinaryData.FromObjectAsJson(order)) { MessageId = order.Id }, cancellationToken);
}

public sealed class ShipmentHandler(ICarrier carrier)
{
    // Same knob as maxAutoLockRenewalDuration in host.json for the Functions trigger: it has to outlast
    // the slowest carrier call, or the lock expires while the booking is still running.
    public static ServiceBusProcessorOptions ProcessorOptions(TimeSpan maxAutoLockRenewal) => new()
    {
        AutoCompleteMessages = false,
        MaxConcurrentCalls = 1,
        MaxAutoLockRenewalDuration = maxAutoLockRenewal,
    };

    public Task ShipAsync(ServiceBusReceivedMessage message, CancellationToken cancellationToken) =>
        carrier.BookAsync(message.Body.ToObjectFromJson<Order>()!, cancellationToken);

    public async Task HandleAsync(ProcessMessageEventArgs args)
    {
        await ShipAsync(args.Message, args.CancellationToken);
        await args.CompleteMessageAsync(args.Message, args.CancellationToken);
    }
}

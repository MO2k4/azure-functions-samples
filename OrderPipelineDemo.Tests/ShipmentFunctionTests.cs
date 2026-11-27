using Azure.Messaging.ServiceBus;
using NSubstitute;

namespace OrderPipelineDemo.Tests;

public class ShipmentFunctionTests(EmulatorsFixture emulators)
{
    [Fact]
    public async Task Run_books_the_order_that_ShippingRequests_sent()
    {
        var ct = TestContext.Current.CancellationToken;
        var order = new Order($"A-{Guid.NewGuid():N}", "c-7", 99.50m, OrderStatus.Paid);
        var carrier = Substitute.For<ICarrier>();
        await using var sender = emulators.ServiceBus.CreateSender("order-paid-function");
        await using var receiver = emulators.ServiceBus.CreateReceiver(
            "order-paid-function", new ServiceBusReceiverOptions { ReceiveMode = ServiceBusReceiveMode.ReceiveAndDelete });

        await new ShippingRequests(sender).RequestAsync(order, ct);
        var message = await receiver.ReceiveMessageAsync(TimeSpan.FromSeconds(10), ct);
        await new ShipmentFunction(new ShipmentHandler(carrier)).Run(message, ct);

        await carrier.Received(1).BookAsync(order, Arg.Any<CancellationToken>());
    }
}

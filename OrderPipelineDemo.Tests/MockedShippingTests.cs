using Azure.Messaging.ServiceBus;
using NSubstitute;

namespace OrderPipelineDemo.Tests;

// All three pass with the wrong partition key and with a lock that expires mid-booking.
public class MockedShippingTests
{
    private static readonly Order PaidOrder = new("A-42", "c-7", 99.50m, OrderStatus.Paid);

    [Fact]
    public async Task SaveAsync_then_GetAsync_returns_the_order()
    {
        var ct = TestContext.Current.CancellationToken;
        var repository = new InMemoryOrderRepository();

        await repository.SaveAsync(PaidOrder, ct);

        Assert.Equal(PaidOrder, await repository.GetAsync("A-42", "c-7", ct));
    }

    [Fact]
    public async Task RequestAsync_sends_the_order()
    {
        var sender = Substitute.For<ServiceBusSender>();

        await new ShippingRequests(sender).RequestAsync(PaidOrder, TestContext.Current.CancellationToken);

        await sender.Received().SendMessageAsync(Arg.Any<ServiceBusMessage>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task HandleAsync_books_the_carrier_and_completes_the_message()
    {
        var carrier = Substitute.For<ICarrier>();
        var receiver = Substitute.For<ServiceBusReceiver>();
        var message = ServiceBusModelFactory.ServiceBusReceivedMessage(body: BinaryData.FromObjectAsJson(PaidOrder));
        var args = new ProcessMessageEventArgs(message, receiver, TestContext.Current.CancellationToken);

        await new ShipmentHandler(carrier).HandleAsync(args);

        await carrier.Received(1).BookAsync(PaidOrder, Arg.Any<CancellationToken>());
        await receiver.Received().CompleteMessageAsync(message, Arg.Any<CancellationToken>());
    }
}

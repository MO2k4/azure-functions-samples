using System.Collections.Concurrent;
using Azure.Messaging.ServiceBus;

namespace OrderPipelineDemo.Tests;

// Every queue in servicebus-config.json has a 5 s lock; the first booking takes 7 s.
public class ShipmentHandlerTests(EmulatorsFixture emulators)
{
    private static readonly TimeSpan SlowBooking = TimeSpan.FromSeconds(7);

    [Fact]
    public async Task A_booking_slower_than_the_lock_ships_once_while_the_lock_is_renewed()
    {
        var run = await ShipOneOrderAsync("order-paid", maxAutoLockRenewal: TimeSpan.FromMinutes(5));

        Assert.Equal(1, run.Carrier.Bookings);
        Assert.Empty(run.Errors);
    }

    [Fact]
    public async Task A_booking_slower_than_the_lock_ships_twice_without_renewal()
    {
        var run = await ShipOneOrderAsync("order-paid-no-renewal", maxAutoLockRenewal: TimeSpan.Zero);

        Assert.Equal(2, run.Carrier.Bookings);
        var lockLost = Assert.IsType<ServiceBusException>(Assert.Single(run.Errors));
        Assert.Equal(ServiceBusFailureReason.MessageLockLost, lockLost.Reason);
        Assert.Equal(2, run.LastDeliveryCount);
    }

    [Fact]
    public async Task A_carrier_that_keeps_failing_dead_letters_the_order_after_max_delivery_count()
    {
        var ct = TestContext.Current.CancellationToken;
        var order = NewPaidOrder();
        await using var sender = emulators.ServiceBus.CreateSender("order-paid-failing");
        await using var processor = emulators.ServiceBus.CreateProcessor(
            "order-paid-failing", ShipmentHandler.ProcessorOptions(TimeSpan.FromMinutes(5)));
        processor.ProcessMessageAsync += new ShipmentHandler(new FailingCarrier()).HandleAsync;
        processor.ProcessErrorAsync += _ => Task.CompletedTask;

        await new ShippingRequests(sender).RequestAsync(order, ct);
        await processor.StartProcessingAsync(ct);

        await using var deadLetters = emulators.ServiceBus.CreateReceiver(
            "order-paid-failing", new ServiceBusReceiverOptions { SubQueue = SubQueue.DeadLetter });
        var deadLetter = await deadLetters.ReceiveMessageAsync(TimeSpan.FromSeconds(20), ct);
        await processor.StopProcessingAsync(ct);

        Assert.NotNull(deadLetter);
        Assert.Equal(order.Id, deadLetter.MessageId);
        Assert.Equal("MaxDeliveryCountExceeded", deadLetter.DeadLetterReason);
    }

    private async Task<ShipmentRun> ShipOneOrderAsync(string queue, TimeSpan maxAutoLockRenewal)
    {
        var ct = TestContext.Current.CancellationToken;
        var run = new ShipmentRun(new SlowFirstBookingCarrier(SlowBooking));
        var handler = new ShipmentHandler(run.Carrier);
        await using var sender = emulators.ServiceBus.CreateSender(queue);
        await using var processor = emulators.ServiceBus.CreateProcessor(
            queue, ShipmentHandler.ProcessorOptions(maxAutoLockRenewal));
        processor.ProcessMessageAsync += async args =>
        {
            run.LastDeliveryCount = args.Message.DeliveryCount;
            await handler.HandleAsync(args);
            run.Completed = true;
        };
        processor.ProcessErrorAsync += args =>
        {
            run.Errors.Enqueue(args.Exception);
            return Task.CompletedTask;
        };

        await new ShippingRequests(sender).RequestAsync(NewPaidOrder(), ct);
        await processor.StartProcessingAsync(ct);
        await WaitUntilAsync(() => Task.FromResult(run.Completed), TimeSpan.FromSeconds(30));
        await processor.StopProcessingAsync(ct);

        return run;
    }

    private static Order NewPaidOrder() => new($"A-{Guid.NewGuid():N}", "c-7", 99.50m, OrderStatus.Paid);

    private sealed class ShipmentRun(SlowFirstBookingCarrier carrier)
    {
        public SlowFirstBookingCarrier Carrier { get; } = carrier;
        public ConcurrentQueue<Exception> Errors { get; } = [];
        public int LastDeliveryCount { get; set; }
        public volatile bool Completed;
    }

    private sealed class SlowFirstBookingCarrier(TimeSpan firstBookingTakes) : ICarrier
    {
        private int _bookings;

        public int Bookings => _bookings;

        public async Task BookAsync(Order order, CancellationToken cancellationToken)
        {
            if (Interlocked.Increment(ref _bookings) == 1)
                await Task.Delay(firstBookingTakes, cancellationToken);
        }
    }

    private sealed class FailingCarrier : ICarrier
    {
        public Task BookAsync(Order order, CancellationToken cancellationToken) =>
            throw new HttpRequestException("Carrier API returned 503");
    }
}

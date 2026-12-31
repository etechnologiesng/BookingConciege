namespace BookingConcierge.Api.Infrastructure;

public sealed class BookingRequestGate
{
    public SemaphoreSlim Semaphore { get; } = new(1, 1);
}

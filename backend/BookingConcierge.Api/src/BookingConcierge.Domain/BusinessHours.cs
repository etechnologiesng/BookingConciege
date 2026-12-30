namespace BookingConcierge.Domain;

public sealed record BusinessHours(DayOfWeek Day, string? OpensAt, string? ClosesAt)
{
    public bool IsClosed => OpensAt is null || ClosesAt is null;
}
